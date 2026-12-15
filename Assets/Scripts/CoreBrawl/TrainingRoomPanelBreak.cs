using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        Material panelBreakMaterial;

        void DrawBrokenPanel(float x,Fighter player,bool opponent,float age)
        {
            const float duration = .58f;
            if (Event.current.type != EventType.Repaint || age >= duration) return;
            var plate = battleHud.Plate(player.job,opponent);
            if (plate == null) return;
            if (panelBreakMaterial == null)
                panelBreakMaterial = new Material(Resources.Load<Shader>("BattleHud/Shader_PanelBreak"));

            float t = age/duration;
            var center = new Vector2(x+185,616);
            BladeInk.Stamp(kainArt.inkFx,2,center,410+150*t,172+100*t,1,-6,Mathf.Clamp01(1-t*2.2f));
            // Use the same GUI transform as the live card, including the smaller 3/4-player layout.
            var buffer = RenderTexture.GetTemporary(680,400,0,RenderTextureFormat.ARGB32);
            try
            {
                RenderPanelPieces(buffer,plate,UltimateAccent(player),t);
                GUI.DrawTexture(new Rect(x-130,550-140,680,400),buffer);
            }
            finally { RenderTexture.ReleaseTemporary(buffer); }
            BladeInk.Stamp(kainArt.inkFx,1,center,258+410*t,122+210*t,1,-8,Mathf.Clamp01(1-t*4));
        }

        void RenderPanelPieces(RenderTexture buffer,Texture2D plate,Color accent,float t)
        {
            var previous = RenderTexture.active;
            GL.PushMatrix();
            try
            {
                RenderTexture.active = buffer;
                GL.Clear(false,true,Color.clear);
                GL.LoadPixelMatrix(0,buffer.width,buffer.height,0);
                panelBreakMaterial.mainTexture = plate;
                panelBreakMaterial.SetColor("_Accent",accent);
                panelBreakMaterial.SetFloat("_Progress",t);
                panelBreakMaterial.SetPass(0);
                GL.Begin(GL.TRIANGLES);
                int n = 0;
                for (int row=0; row<2; row++)
                for (int col=0; col<6; col++)
                {
                    Vector2 a = TearPoint(col,row), b = TearPoint(col+1,row);
                    Vector2 c = TearPoint(col,row+1), d = TearPoint(col+1,row+1);
                    if ((col+row)%2==0)
                    {
                        DrawShard(a,b,c,n++,t);
                        DrawShard(c,b,d,n++,t);
                    }
                    else
                    {
                        DrawShard(a,b,d,n++,t);
                        DrawShard(a,d,c,n++,t);
                    }
                }
                GL.End();
            }
            finally { GL.PopMatrix(); RenderTexture.active = previous; }
        }

        // Adjacent triangles share a ragged seam. No combat RNG is consumed.
        static Vector2 TearPoint(int col,int row)
        {
            float x = col*70, y = row*70;
            if (col>0 && col<6) x += (col*37+row*19)%47-23;
            if (row==1) y += (col*31)%53-26;
            return new Vector2(x,y);
        }

        static void DrawShard(Vector2 a,Vector2 b,Vector2 c,int index,float t)
        {
            var pivot = (a+b+c)/3;
            float spin = (index*31%23-11)*17;
            float vx = (pivot.x-185)*.72f + (index*53%127-63);
            float vy = (pivot.y-70)*1.8f - (120+index*37%156);
            var offset = new Vector2(130+vx*t,140+(vy+425*t)*t);
            var rotation = Quaternion.Euler(0,0,spin*t);
            void Corner(Vector2 point,Color barycentric)
            {
                GL.Color(barycentric);
                GL.TexCoord2(point.x/420,1-point.y/140);
                Vector2 pos = pivot + offset + (Vector2)(rotation*(point-pivot))*(.985f-.25f*t);
                GL.Vertex3(pos.x,pos.y,0);
            }
            Corner(a,Color.red);
            Corner(b,Color.green);
            Corner(c,Color.blue);
        }
    }
}
