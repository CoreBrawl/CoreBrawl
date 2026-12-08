using System.Globalization;
using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        WarriorSprite taekSprite;
        static readonly Color taekAmber = new Color(1,.49f,.15f);
        public bool TaekReady => taekSprite != null && taekSprite.IsValid && battleHud != null && battleHud.TaekReady;

        string TaekPose(Fighter fighter) => fighter.action switch
        {
            ArenaSimulation.TaekThrustAction => "Slash",
            ArenaSimulation.TaekSweepAction or ArenaSimulation.TaekOverheadAction => "DashSlash",
            _ => taekSprite.Animation(fighter)
        };

        void DrawTaekFighter(Fighter fighter,Vector2 position,Color tint)
        {
            float age = fighter.action == 0 ? Simulation.state.time : fighter.actionAge;
            int frame = fighter.action switch
            {
                ArenaSimulation.TaekThrustAction => TaekThrustFrame(fighter),
                ArenaSimulation.TaekSweepAction => !fighter.actionHit ? 12 : age < .36f ? 13 : 12,
                ArenaSimulation.TaekOverheadAction => !fighter.actionHit ? 14 : age < .64f ? 15 : 1,
                ArenaSimulation.DodgeAction => 7,
                _ => -1
            };
            taekSprite.Draw(position.x,position.y+33.8f,178,fighter.face,TaekPose(fighter),age,tint,null,frame);
        }

        static int TaekThrustFrame(Fighter fighter)
        {
            if (!fighter.actionHit) return fighter.comboStep == 1 ? 8 : 10;
            if (fighter.actionAge >= ArenaSimulation.TaekThrustContact(fighter.comboStep)+.11f) return 10;
            return fighter.comboStep == 1 ? 9 : 11;
        }

        void DrawTaekEffects(Fighter fighter)
        {
            if (fighter.stocks <= 0 || fighter.respawning) return;
            Vector2 stance = World(fighter.x,fighter.y);
            switch (fighter.action)
            {
                case ArenaSimulation.TaekThrustAction when fighter.actionHit:
                {
                    float contact = ArenaSimulation.TaekThrustContact(fighter.comboStep);
                    float opacity = 1-Mathf.Clamp01((fighter.actionAge-contact)/.16f);
                    Vector2 shoulder = stance+new Vector2(fighter.face*18,-15);
                    Vector2 tip = stance+new Vector2(fighter.face*InkArenaLayout.ScaleX*ArenaSimulation.TaekThrustReach(fighter.comboStep),-15);
                    TaekTrail(shoulder,tip,4,opacity);
                    TaekTrail(shoulder+new Vector2(fighter.face*20,8),tip-new Vector2(fighter.face*13,5),2,opacity*.7f);
                    break;
                }
                case ArenaSimulation.TaekSweepAction when fighter.actionHit:
                {
                    float opacity = 1-Mathf.Clamp01((fighter.actionAge-ArenaSimulation.TaekSweepContact)/.22f);
                    float width = fighter.face*InkArenaLayout.ScaleX*ArenaSimulation.TaekSweepReach;
                    Vector2 feet = stance+new Vector2(0,28);
                    Vector2 turn = feet+new Vector2(width*.53f,5);
                    Vector2 tip = feet+new Vector2(width,-15);
                    TaekTrail(feet,turn,4,opacity);
                    TaekTrail(turn,tip,5,opacity);
                    TaekTrail(feet+new Vector2(width*.28f,10),tip+new Vector2(-width*.12f,14),2,opacity*.65f);
                    break;
                }
                case ArenaSimulation.TaekOverheadAction:
                {
                    float width = fighter.face*InkArenaLayout.ScaleX*ArenaSimulation.TaekOverheadReach;
                    Vector2 tip = stance+new Vector2(width,30);
                    if (!fighter.actionHit)
                    {
                        float warning = Mathf.InverseLerp(.12f,ArenaSimulation.TaekOverheadContact,fighter.actionAge);
                        Stroke(stance+new Vector2(fighter.face*14,30),tip,3,Fade(taekAmber,warning*.65f));
                        break;
                    }
                    float opacity = 1-Mathf.Clamp01((fighter.actionAge-ArenaSimulation.TaekOverheadContact)/.25f);
                    Vector2 shoulder = stance+new Vector2(-fighter.face*15,-80);
                    Vector2 turn = stance+new Vector2(width*.72f,-56);
                    TaekTrail(shoulder,turn,5,opacity);
                    TaekTrail(turn,tip,8,opacity);
                    for (int i = 0; i < 5; i++)
                        TaekTrail(tip,tip+new Vector2((i-2)*16,-10-(i%2)*19),2,opacity);
                    break;
                }
            }
        }

        void TaekTrail(Vector2 from,Vector2 to,float width,float opacity)
        {
            if (opacity <= 0) return;
            Stroke(from,to,width*3.2f,Fade(ink,opacity*.84f));
            Stroke(from,to,width*1.85f,Fade(taekAmber,opacity*.88f));
            Stroke(from,to,width*.55f,Fade(paper,opacity));
        }

        void DrawTaekHud(float x,Fighter fighter)
        {
            battleHud.TaekFighter(x,fighter);
            string sweep = fighter.specialCD > 0
                ? "K  "+fighter.specialCD.ToString("0.0",CultureInfo.InvariantCulture)+"초"
                : "K  하단 쓸기 준비";
            Text(sweep,x+280,591,115,13,fighter.specialCD <= 0 ? taekAmber : paper,true);
            Text(fighter.ultimate ? "I  내려찍기 준비" : "I  코어 필요",x+280,614,118,13,fighter.ultimate ? taekAmber : paper,true);
        }
    }
}
