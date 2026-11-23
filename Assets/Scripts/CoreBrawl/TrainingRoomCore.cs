using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        UltimateCoreArt coreArt;
        void DrawCore()
        {
            if(coreArt==null || !coreArt.IsReady) return;
            var s=Simulation.state;
            var machine=World(0,-.7f);
            if(s.coreWindup>0)
            {
                float progress=1-s.coreWindup/ArenaSimulation.CoreWindup;
                for(int i=0;i<12;i++)
                {
                    float angle=i*Mathf.PI/6+s.time*1.4f;
                    float radius=65*(1-progress)+12;
                    var edge=machine+new Vector2(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius*.5f);
                    Beam(edge,Vector2.Lerp(edge,machine,.35f),2,progress);
                }
                Beam(machine,World(0,.4f),3,progress*.8f);
            }
            if(s.coreHP>0)
            {
                var pos=World(s.coreX,s.coreY);
                float size=92*(1+s.coreHitFlash*.5f);
                var old=GUI.color;
                GUI.color=s.coreHitFlash>0 ? new Color(1,1,.75f) : Color.white;
                GUI.DrawTexture(new Rect(pos.x-size/2,pos.y-size/2,size,size),coreArt.Core(s.coreHP));
                GUI.color=old;
                for(int i=0;i<3;i++)
                {
                    float angle=s.time*.8f+i*2.1f;
                    var shard=pos+new Vector2(Mathf.Cos(angle)*36,Mathf.Sin(angle)*38);
                    Stroke(shard,shard+new Vector2(3,-5),2,Fade(orange,.7f));
                }
            }
            if(s.coreBurst>0)
            {
                float progress=1-s.coreBurst/.65f;
                var origin=World(s.coreX,s.coreY);
                var owner=s.coreOwner>=0?s.players[s.coreOwner]:null;
                var destination=owner==null?origin:World(owner.x,owner.y);
                for(int i=0;i<14;i++)
                {
                    float angle=i*2.4f;
                    var scatter=origin+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*95*Mathf.Sin(progress*Mathf.PI);
                    var pos=Vector2.Lerp(scatter,destination,progress*progress);
                    Stroke(pos,pos+new Vector2(6,-9)*(1-progress),3,Fade(i%2==0?orange:paper,1-progress));
                }
            }
        }
        void DrawUltimateOutline(Fighter p,Vector2 pos,string animation,float elapsed)
        {
            if(coreArt?.warrior==null || !p.ultimate) return;
            float strength=.7f+.2f*Mathf.Sin(Simulation.state.time*3);
            for(int k=0;k<8;k++)
            {
                float a=k*Mathf.PI/4;
                sprite.Draw(pos.x+Mathf.Cos(a)*2.3f,pos.y+33.8f+Mathf.Sin(a)*2.3f,
                    InkArenaLayout.FighterSize,p.face,animation,elapsed,Fade(orange,strength),coreArt.warrior);
            }
            for(int k=0;k<4;k++)
            {
                float age=Mathf.Repeat(Simulation.state.time*.7f+k*.25f,1);
                var spark=pos+new Vector2(Mathf.Sin(k*9+age*3)*29,28-age*105);
                Stroke(spark,spark+new Vector2(2,-5),2,Fade(orange,(1-age)*.8f));
            }
        }
        void DrawUltimatePanel(float x,Fighter p,bool opponent)
        {
            if(!p.ultimate || coreArt==null) return;
            var texture=opponent?coreArt.opponentPanel:coreArt.panel;
            if(texture==null) return;
            var old=GUI.color;
            GUI.color=Fade(orange,.65f+.25f*Mathf.Sin(Simulation.state.time*3));
            for(int i=0;i<8;i++)
            {
                float a=i*Mathf.PI/4;
                GUI.DrawTexture(new Rect(x+Mathf.Cos(a)*3,550+Mathf.Sin(a)*3,420,140),texture);
            }
            GUI.color=old;
        }
    }
}
