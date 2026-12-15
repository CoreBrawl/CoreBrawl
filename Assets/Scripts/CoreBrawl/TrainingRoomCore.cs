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
        static Color UltimateAccent(Fighter p) => p.job switch
        {
            ArenaSimulation.TaekJob => BattleHudArt.TaekAccent,
            ArenaSimulation.RuanJob => ruanRed,
            ArenaSimulation.OrinJob => amethyst,
            ArenaSimulation.VesperJob => jade,
            _ => orange
        };

        void DrawUltimateOutline(Fighter p,Vector2 pos,string animation,float elapsed,int frame=-1,Rect? rollUv=null,Texture poseMask=null)
        {
            if(coreArt==null || !p.ultimate) return;
            bool vesper = p.job==ArenaSimulation.VesperJob;
            bool orin = p.job==ArenaSimulation.OrinJob;
            bool ruan = p.job==ArenaSimulation.RuanJob;
            bool taek = p.job==ArenaSimulation.TaekJob;
            float size = taek ? TaekFighterSize : InkArenaLayout.FighterSize;
            var sheet = taek ? taekSprite : ruan ? ruanSprite : orin ? orinSprite : vesper ? vesperSprite : sprite;
            var mask = poseMask!=null ? poseMask
                : taek ? (rollUv.HasValue ? coreArt.taekRoll : coreArt.taek)
                : ruan ? (rollUv.HasValue ? coreArt.ruanRoll : coreArt.ruan)
                : orin ? (rollUv.HasValue ? coreArt.orinRoll : coreArt.orin)
                : vesper ? (rollUv.HasValue ? coreArt.vesperRoll : coreArt.vesper) : coreArt.warrior;
            if(mask==null) return;
            if(p.job==0) frame=KainCombatArt.Pose(p);
            Color accent=UltimateAccent(p);
            float time=Simulation.state.time;
            float strength=.7f+.2f*Mathf.Sin(time*3);
            // A broad dim aura, colored edge, and fine hot edge share the exact animation frame.
            for(int layer=0;layer<3;layer++)
            for(int k=0;k<8;k++)
            {
                float a=k*Mathf.PI/4;
                float radius=layer==0 ? 6 : layer==1 ? 3.3f : 1.3f;
                Color color=layer==2 ? bladeLight : accent;
                float alpha=layer==0 ? .09f : layer==1 ? strength*.8f : .75f;
                float x=pos.x+Mathf.Cos(a)*radius, feet=pos.y+33.8f+Mathf.Sin(a)*radius;
                if (rollUv.HasValue)
                    WarriorSprite.DrawCell(mask,rollUv.Value,x,feet,size,p.face,Fade(color,alpha));
                else
                    sheet.Draw(x,feet,size,p.face,animation,elapsed,Fade(color,alpha),mask,frame);
            }
            // Short tapered tongues of ink rise beside the body, behind the fighter.
            for(int k=0;k<6;k++)
            {
                float age=Mathf.Repeat(time*.55f+k/6f,1);
                float side=k%2==0 ? -1 : 1;
                var root=pos+new Vector2(side*(22+Mathf.Sin(k*7+age*5)*7),30-age*78);
                float opacity=Mathf.Sin(age*Mathf.PI)*.65f;
                for(int n=0;n<4;n++)
                {
                    float t=n/4f, next=(n+1)/4f;
                    var from=root+new Vector2(side*Mathf.Sin(t*4+time*4+k)*6,-t*30);
                    var to=root+new Vector2(side*Mathf.Sin(next*4+time*4+k)*6,-next*30);
                    AuraStroke(p,from,to,2.5f*(1-t),opacity*(1-t));
                }
                var spark=root+new Vector2(side*8,-34);
                Stroke(spark,spark+new Vector2(side*2,-4),1.5f,Fade(bladeLight,opacity));
            }
        }
        void AuraStroke(Fighter p,Vector2 from,Vector2 to,float width,float alpha)
        {
            if (p.job==ArenaSimulation.VesperJob) JadeStroke(from,to,width,alpha);
            else if (p.job==ArenaSimulation.OrinJob || p.job==ArenaSimulation.RuanJob || p.job==ArenaSimulation.TaekJob)
            {
                Stroke(from,to,width*2.8f,Fade(UltimateAccent(p),alpha*.3f));
                Stroke(from,to,width,Fade(p.job==ArenaSimulation.TaekJob ? paper : amber,alpha));
            }
            else Beam(from,to,width,alpha);
        }

        void DrawUltimatePanel(float x,Fighter p,bool opponent)
        {
            if(!p.ultimate || coreArt==null) return;
            var texture=p.job switch
            {
                ArenaSimulation.TaekJob => coreArt.taekPanel,
                ArenaSimulation.RuanJob => coreArt.ruanPanel,
                ArenaSimulation.OrinJob => coreArt.orinPanel,
                ArenaSimulation.VesperJob => coreArt.vesperPanel,
                _ => opponent ? coreArt.opponentPanel : coreArt.panel
            };
            if(texture==null) return;
            float time=Simulation.state.time;
            var old=GUI.color;
            try
            {
                for(int layer=0;layer<2;layer++)
                {
                    GUI.color=Fade(UltimateAccent(p),layer==0 ? .12f : .7f+.18f*Mathf.Sin(time*3));
                    for(int i=0;i<8;i++)
                    {
                        float a=i*Mathf.PI/4, radius=layer==0?7:3;
                        GUI.DrawTexture(new Rect(x+Mathf.Cos(a)*radius,550+Mathf.Sin(a)*radius,420,140),texture);
                    }
                }
                // Two narrow highlights sweep across the real alpha silhouette, never across the text.
                for(int runner=0;runner<2;runner++)
                {
                    float progress=Mathf.Repeat(time*.28f+runner*.5f,1);
                    float width=36, offset=progress*(420-width);
                    GUI.color=Fade(bladeLight,.9f*Mathf.Sin(progress*Mathf.PI));
                    for(int i=0;i<8;i++)
                    {
                        float a=i*Mathf.PI/4;
                        GUI.DrawTextureWithTexCoords(new Rect(x+offset+Mathf.Cos(a)*4,550+Mathf.Sin(a)*4,width,140),
                            texture,new Rect(offset/420,0,width/420,1),true);
                    }
                }
            }
            finally { GUI.color=old; }
            // Corner embers stay outside the number/name area.
            for(int k=0;k<6;k++)
            {
                float age=Mathf.Repeat(time*.65f+k/6f,1);
                float side=k%2==0 ? 14 : 398;
                var point=new Vector2(x+side+Mathf.Sin(k*7+age*4)*8,675-age*52);
                AuraStroke(p,point,point+new Vector2(k%2==0?-3:3,-7),1.5f,Mathf.Sin(age*Mathf.PI)*.7f);
            }
        }
    }
}
