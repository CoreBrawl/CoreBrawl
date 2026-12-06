using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        WarriorSprite vesperSprite;
        static readonly Color jade = new Color(.22f,.92f,.7f);
        public bool VesperReady => vesperSprite != null && vesperSprite.IsValid;
        public Sprite CreateVesperPortrait() => vesperSprite.CreatePortrait();
        WarriorSprite FighterSprite(Fighter p) => p.job == ArenaSimulation.VesperJob ? vesperSprite : sprite;

        void DrawVesperFighter(Fighter p,Vector2 pos,Color tint)
        {
            string pose = vesperSprite.Animation(p);
            float age = p.action == 0 ? Simulation.state.time : p.actionAge;
            switch (p.action)
            {
                case ArenaSimulation.MarkCastAction:
                case ArenaSimulation.ShadeStepAction:
                    pose = "DashSlash";
                    break;
                case ArenaSimulation.CrossSealAction:
                    pose = "Slash";
                    age *= .42f;
                    break;
            }
            vesperSprite.Draw(pos.x,pos.y+33.8f,InkArenaLayout.FighterSize,p.face,pose,age,tint);
        }

        void JadeStroke(Vector2 from,Vector2 to,float width,float alpha)
        {
            Stroke(from,to,width*2.8f,Fade(jade,alpha*.26f));
            Stroke(from,to,width,Fade(new Color(.77f,1,.91f),alpha));
        }

        void JadeLoop(Vector2 center,float horizontal,float vertical,float alpha)
        {
            for (int i=0;i<24;i++)
            {
                float a=i*Mathf.PI/12, b=(i+1)*Mathf.PI/12;
                var from=center+new Vector2(Mathf.Cos(a)*horizontal,Mathf.Sin(a)*vertical);
                var to=center+new Vector2(Mathf.Cos(b)*horizontal,Mathf.Sin(b)*vertical);
                JadeStroke(from,to,2.5f,alpha);
            }
        }

        void DrawVesperBlade(Shot shot)
        {
            var pos=World(shot.x,shot.y);
            int face=shot.vx>0?1:-1;
            JadeStroke(pos-new Vector2(face*38,0),pos+new Vector2(face*14,0),3,.85f);
            JadeStroke(pos+new Vector2(-face*7,-7),pos+new Vector2(face*14,0),4,1);
            JadeStroke(pos+new Vector2(-face*7,7),pos+new Vector2(face*14,0),4,1);
        }

        void DrawVesperMark(Fighter p,Vector2 pos)
        {
            if (p.vesperMark<=0) return;
            var anchor=pos+new Vector2(2,-94);
            float fade=Mathf.Clamp01(p.vesperMark*4);
            for (int i=0;i<4;i++)
            {
                float a=i*Mathf.PI/2, b=(i+1)*Mathf.PI/2;
                JadeStroke(anchor+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*12,
                    anchor+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*12,2,fade);
            }
        }

        void DrawVesperEffects(Fighter p)
        {
            if (p.stocks<=0 || p.respawning) return;
            var pos=World(p.x,p.y);
            if (p.action == ArenaSimulation.CrossSealAction)
            {
                var center=World(p.ultimateX,p.ultimateY);
                float radius=p.ultimateConnected?2.6f:2.15f;
                float x=radius*InkArenaLayout.ScaleX, y=radius*InkArenaLayout.ScaleY;
                float progress=Mathf.Clamp01(p.actionAge/ArenaSimulation.SealContact);
                if (p.actionAge < ArenaSimulation.SealContact)
                {
                    JadeLoop(center,x,y,.45f+.4f*progress);
                    JadeLoop(center,x*(1-.4f*progress),y*(1-.4f*progress),.3f);
                }
                else
                {
                    float fade=1-Mathf.InverseLerp(ArenaSimulation.SealContact,.56f,p.actionAge);
                    JadeStroke(center+new Vector2(-x,-y*.8f),center+new Vector2(x,y*.8f),10,fade);
                    JadeStroke(center+new Vector2(-x,y*.8f),center+new Vector2(x,-y*.8f),10,fade);
                }
            }
            else if (p.action == ArenaSimulation.SlashAction && p.actionAge>=.055f && p.actionAge<.22f)
            {
                float t=Mathf.InverseLerp(.055f,.22f,p.actionAge);
                float reverse=p.comboStep==2?-1:1, reach=ArenaSimulation.BasicReach*InkArenaLayout.ScaleX;
                for (int i=0;i<18;i++)
                {
                    float a=reverse*(t*1.75f-1.6f+i*.10f);
                    float b=a+reverse*.10f;
                    var from=pos+new Vector2(p.face*(12+Mathf.Cos(a)*reach*.8f),Mathf.Sin(a)*43);
                    var to=pos+new Vector2(p.face*(12+Mathf.Cos(b)*reach*.8f),Mathf.Sin(b)*43);
                    JadeStroke(from,to,5*Mathf.Sin(Mathf.PI*(i+.5f)/18),Mathf.Sin(t*Mathf.PI));
                }
            }
            else if (p.action == ArenaSimulation.DodgeAction)
            {
                float fade=1-Mathf.Clamp01(p.actionAge/.14f);
                for (int i=0;i<3;i++)
                    JadeStroke(pos+new Vector2(-p.face*(60+i*13),i*15-15),pos+new Vector2(-p.face*12,i*15-15),2,fade);
            }
        }

        void DrawShadeBurst(Pulse pulse)
        {
            var pos=World(pulse.x,pulse.y);
            float age=1-pulse.life/.3f;
            JadeLoop(pos,16+age*42,10+age*28,1-age);
            for (int i=0;i<10;i++)
            {
                float a=i*Mathf.PI/5;
                var dir=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                JadeStroke(pos+dir*(12+age*32),pos+dir*(22+age*45),2,1-age);
            }
        }

        void DrawVesperHud(Fighter p,Fighter target)
        {
            Box(24,556,352,144,new Color(.05f,.11f,.10f,.96f));
            Box(24,556,5,144,jade);
            vesperSprite.Draw(81,688,150,1,"Idle",0,Color.white);
            Text("VESPER",130,570,210,27,jade,true);
            string mark=target.vesperMark>0 ? "표식 " + target.vesperMark.ToString("0.0") + "초" :
                p.specialCD>0 ? "K " + p.specialCD.ToString("0.0") + "초" : "K 투척 준비";
            Text(mark+"   ·   "+(p.ultimate?"I 준비":"I 코어 필요"),132,615,234,15,paper,true);
            Text(p.damage.ToString("0")+"%   ·   STOCK "+p.stocks,132,650,230,20,paper,true);
        }
    }
}
