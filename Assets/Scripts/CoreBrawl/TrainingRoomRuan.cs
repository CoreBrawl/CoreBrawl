using System.Globalization;
using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        WarriorSprite ruanSprite;
        static readonly Color scarlet = new Color(1,.23f,.31f);
        public bool RuanReady => ruanSprite != null && ruanSprite.IsValid && battleHud != null && battleHud.RuanReady;

        string RuanPose(Fighter p)
        {
            if (p.action == ArenaSimulation.RuanComboAction) return "Slash";
            if (p.action == ArenaSimulation.RuanGuardAction || p.action == ArenaSimulation.RuanCounterAction
                || p.action == ArenaSimulation.RuanStompAction) return "DashSlash";
            return ruanSprite.Animation(p);
        }

        void DrawRuanFighter(Fighter p,Vector2 pos,Color tint)
        {
            float elapsed = p.action == 0 ? Simulation.state.time : p.actionAge;
            int frame = -1;
            if (p.action == ArenaSimulation.RuanComboAction)
            {
                if (p.comboStep == 3) frame = elapsed < .14f ? 13 : elapsed < .29f ? 16 : 17;
                else if (p.comboStep == 2) frame = elapsed < .095f ? 13 : elapsed < .18f ? 15 : 17;
            }
            else if (p.action == ArenaSimulation.RuanGuardAction) frame = elapsed < .06f ? 18 : 19;
            else if (p.action == ArenaSimulation.RuanCounterAction) frame = elapsed < .11f ? 19 : elapsed < .22f ? 20 : 21;
            else if (p.action == ArenaSimulation.RuanStompAction) frame = elapsed < ArenaSimulation.RuanStompContact ? 18 : 20;
            ruanSprite.Draw(pos.x,pos.y+33.8f,InkArenaLayout.FighterSize,p.face,RuanPose(p),elapsed,tint,null,frame);
        }

        void ImpactLine(Vector2 from,Vector2 to,float width,float alpha)
        {
            Stroke(from,to,width*2.4f,Fade(scarlet,.6f*alpha));
            Stroke(from,to,width,Fade(paper,alpha));
        }

        void DrawRuanEffects(Fighter p)
        {
            if (p.stocks<=0 || p.respawning) return;
            var pos=World(p.x,p.y);
            if (p.action==ArenaSimulation.RuanGuardAction && p.actionAge>=ArenaSimulation.RuanCounterOpen
                && p.actionAge<ArenaSimulation.RuanCounterClose)
            {
                var hand=pos+new Vector2(p.face*32,-14);
                ImpactLine(hand+new Vector2(-p.face*14,-32),hand+new Vector2(p.face*11,0),3,.88f);
                ImpactLine(hand+new Vector2(p.face*11,0),hand+new Vector2(-p.face*14,30),3,.88f);
            }
            if (p.action==ArenaSimulation.RuanStompAction && !p.actionHit)
            {
                float width=InkArenaLayout.ScaleX*ArenaSimulation.RuanStompRange;
                var feet=pos+new Vector2(0,34);
                Stroke(feet-new Vector2(width,0),feet+new Vector2(width,0),4,Fade(scarlet,.55f));
                ImpactLine(feet-new Vector2(width,0),feet-new Vector2(width,14),2,.7f);
                ImpactLine(feet+new Vector2(width,0),feet+new Vector2(width,-14),2,.7f);
            }
        }

        void DrawRuanImpact(Pulse pulse)
        {
            var pos=World(pulse.x,pulse.y);
            float t=1-Mathf.Clamp01(pulse.life/.3f);
            float alpha=(1-t)*(1-t);
            bool stomp=pulse.radius>ArenaSimulation.RuanStompRange-.1f;
            if(stomp)
            {
                var feet=pos+new Vector2(0,13);
                float width=InkArenaLayout.ScaleX*pulse.radius;
                for(int dir=-1;dir<=1;dir+=2)
                for(int i=0;i<5;i++)
                {
                    float x=width*Mathf.Min(1,t*(1.7f+i*.13f));
                    var crest=feet+new Vector2(dir*x,-6-i*5);
                    ImpactLine(crest-new Vector2(dir*(28+i*6),i),crest,4,alpha);
                }
                return;
            }
            for(int i=0;i<8;i++)
            {
                float a=i*Mathf.PI/4+.18f;
                var ray=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                float radius=(12+t*19)*(i%2==0?1:.63f);
                if(pulse.style==ArenaSimulation.RuanImpactStyle) radius*=1.55f;
                ImpactLine(pos+ray*radius*.37f,pos+ray*radius,i%2==0?5:2.5f,alpha);
            }
        }

        void DrawRuanHud(float x,Fighter p)
        {
            battleHud.RuanFighter(x,p);
            string counter=p.action==ArenaSimulation.RuanCounterAction ? "K  반격 성공" :
                p.specialCD>0 ? "K  "+p.specialCD.ToString("0.0",CultureInfo.InvariantCulture)+"초" : "K  받아치기 준비";
            Text(counter,x+280,591,115,13,p.specialCD<=0 || p.action==ArenaSimulation.RuanCounterAction ? scarlet : paper,true);
            Text(p.ultimate ? "I  진각 준비" : "I  코어 필요",x+280,614,106,13,p.ultimate ? scarlet : paper,true);
        }
    }
}
