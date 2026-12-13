using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        static int OrinActionFrame(Fighter p)
        {
            float t = p.actionAge;
            switch (p.action)
            {
                case ArenaSimulation.ArcSparkAction: return OrinCastFrame(p);
                case ArenaSimulation.GravityWellAction: return OrinWellPose(t);
                case ArenaSimulation.RushAction:
                    t -= ArenaSimulation.OrinSideContact;
                    return t < -.09f ? 18 : t < -.045f ? 19 : t < -.012f ? 15 : t < .21f ? 16 : t < .27f ? 21 : 17;
                case ArenaSimulation.UpSmashAction:
                    return t < .05f ? 18 : t < .11f ? 19 : t < .25f ? 20 : t < .42f ? 5 : 4;
                case ArenaSimulation.DownSmashAction:
                    if (p.diving) return t < .085f ? 14 : 18;
                    t -= ArenaSimulation.OrinDownContact;
                    return t < -.085f ? 13 : t < -.03f ? 14 : t < .14f ? 18 : t < .27f ? 12 : 17;
                default: return -1;
            }
        }

        static float Ramp(float start,float end,float t) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,t));

        // Rotate the ink in the plane of the seal before foreshortening the plane.
        void OrinSeal(Vector2 pos,float width,float height,float spin,float alpha,float tilt=0)
        {
            if (alpha<=0 || width<=0 || height<=0) return;
            var matrix = GUI.matrix;
            GUI.matrix = matrix * Matrix4x4.TRS(pos,Quaternion.Euler(0,0,tilt),new Vector3(width,height,1));
            Sigil(0,Vector2.zero,1,spin,alpha);
            KainCombatArt.Texture(orinArt.smashes,new Vector2(.025f,.005f),1.23f,1.23f,1,-spin*.65f,alpha,OrinCell(3));
            GUI.matrix = matrix;
        }

        void DrawOrinSmash(Fighter p)
        {
            switch (p.action)
            {
                case ArenaSimulation.RushAction: DrawOrinBeam(p); break;
                case ArenaSimulation.UpSmashAction: DrawOrinSpiral(p); break;
                case ArenaSimulation.DownSmashAction: DrawOrinCrystals(p); break;
            }
        }

        void DrawOrinBeam(Fighter p)
        {
            float t = p.actionAge-ArenaSimulation.OrinSideContact;
            int face = p.face;
            var tip = t < 0 ? World(p.x,p.y) : World(p.originX,p.originY);
            tip += new Vector2(51*face,-24);
            float charge = Ramp(-.15f,0,t);
            float fade = 1-Ramp(.11f,.31f,t);
            var gate = tip+new Vector2(9*face,0);
            OrinSeal(gate,35*charge,117*charge,face*t*380,fade);
            if (t>=0)
            {
                // The head reaches its target on the contact frame. The tail then clears the gate.
                float length = (ArenaSimulation.OrinSideReach-1.24f)*InkArenaLayout.ScaleX;
                float pulse = Ramp(0,.045f,t)*(1-Ramp(.085f,.28f,t));
                float tail = Ramp(.10f,.29f,t);
                float height = (73+107*pulse)*(1-tail);
                float width = length*(1-tail);
                var uv = OrinCell(0);
                uv.x += uv.width*(.06f+.9f*tail);
                uv.width *= .9f*(1-tail);
                var pos = gate+new Vector2(face*(length-width*.5f),-.05f*height);
                if (width>0) KainCombatArt.Texture(orinArt.smashes,pos,width,height,face,0,fade,uv);
            }
            Sigil(3,gate,charge*(35+43*(1-Ramp(0,.1f,t))),t*165,fade);
        }

        void DrawOrinSpiral(Fighter p)
        {
            float t = p.actionAge-ArenaSimulation.OrinUpContact;
            var floor = t<0 ? World(p.x,p.y-.65f) : World(p.originX,p.originY-.65f);
            float radius = ArenaSimulation.OrinUpRadius*InkArenaLayout.ScaleX;
            float fade = 1-Ramp(.26f,.45f,t);
            float lift = Ramp(0,.28f,t);
            OrinSeal(floor,radius*2.35f*Ramp(-.10f,.03f,t),34,t*480*p.face,fade);
            if (t<0) return;
            // Stretch from the takeoff seal to just past the raised staff, following the actual jump.
            float height = floor.y-World(p.x,p.y).y+80;
            float width = radius*(2.05f+.38f*Mathf.Sin(t*17));
            float trail = Ramp(.29f,.45f,t);
            var center = floor+new Vector2(p.face*width*.032f,-height*(.46f+.5f*trail));
            KainCombatArt.Texture(orinArt.smashes,center,width,height*(1-trail),p.face,0,fade,OrinCell(1));
            Sigil(3,floor,69+55*lift,0,1-Ramp(0,.19f,t));
        }

        void DrawOrinCrystals(Fighter p)
        {
            float t = p.actionAge-ArenaSimulation.OrinDownContact;
            if (p.diving)
            {
                var pos = World(p.x,p.y);
                KainCombatArt.Texture(orinArt.projectiles,pos+Vector2.up*78,158,78,1,-90,Ramp(-.09f,0,t),OrinCell(3));
                return;
            }
            var floor = t<0 ? World(p.x,p.y-.65f) : World(p.originX,p.originY-.65f);
            float radius = ArenaSimulation.OrinDownRadius*InkArenaLayout.ScaleX;
            float charge = Ramp(-.14f,0,t);
            float fade = 1-Ramp(.18f,.37f,t);
            OrinSeal(floor,radius*(.5f+charge),31,t*290*p.face,charge*fade);
            KainCombatArt.Texture(orinArt.smashes,floor+Vector2.down*61,132,131,1,t*135,charge*fade,OrinCell(3));
            if (t<0) return;
            // Each cluster grows outwards from the contact plane, not from its bounding-box center.
            for (int face=-1; face<=1; face+=2)
            {
                float rise = Ramp(0,face==p.face ? .062f : .08f,t);
                float width = radius*(.93f+.33f*rise);
                float height = (78+83*rise)*(1-.2f*Ramp(.09f,.21f,t));
                var center = floor+new Vector2(face*(20+.31f*width),-.43f*height);
                KainCombatArt.Texture(orinArt.smashes,center,width,height,face,0,fade,OrinCell(2));
            }
            Sigil(3,floor,63+52*Ramp(0,.13f,t),0,1-Ramp(.015f,.19f,t));
        }
    }
}
