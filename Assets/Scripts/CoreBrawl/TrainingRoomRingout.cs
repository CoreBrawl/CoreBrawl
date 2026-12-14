using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        Texture2D ringoutPillar;
        void DrawRingouts()
        {
            if(ringoutPillar==null) ringoutPillar=Resources.Load<Texture2D>("BattleEffects/Sprite_RingoutPillar");
            if(ringoutPillar==null) return;
            var matrix=GUI.matrix; var color=GUI.color;
            try
            {
                foreach(var burst in Simulation.state.ringouts)
                {
                    var projected=TrainingArenaCamera.Matrix(cameraCenter,cameraZoom).MultiplyPoint3x4(World(burst.x,burst.y));
                    bool side=Mathf.Abs(burst.x)>InkArenaLayout.RingoutX;
                    bool top=burst.y>Simulation.RingoutTop;
                    Vector2 origin=side ? new Vector2(burst.x<0?0:1280,Mathf.Clamp(projected.y,120,550))
                        : new Vector2(Mathf.Clamp(projected.x,100,1180),top?0:720);
                    float angle=side ? (burst.x<0?90:-90) : top?180:0;
                    float growth=1-Mathf.Pow(1-Mathf.Clamp01(burst.age/.12f),3);
                    float height=Mathf.Lerp(120,610,growth),width=Mathf.Lerp(65,225,growth);
                    GUI.matrix=matrix*Matrix4x4.TRS(origin,Quaternion.Euler(0,0,angle),Vector3.one);
                    GUI.color=new Color(1,1,1,Mathf.Clamp01((.65f-burst.age)/.35f));
                    GUI.DrawTexture(new Rect(-width/2,-height,width,height),ringoutPillar);
                }
            }
            finally { GUI.matrix=matrix; GUI.color=color; }
        }
    }
}
