using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        const float TaekFighterSize = 158;
        WarriorSprite taekSprite;
        TaekCombatArt taekArt;
        Texture2D taekRoll, taekHurt;
        public bool TaekReady => taekSprite != null && taekSprite.IsValid && taekRoll != null && taekHurt != null
            && taekArt != null && taekArt.IsReady && battleHud != null && battleHud.TaekReady;

        string TaekPose(Fighter fighter)
        {
            if (fighter.action == ArenaSimulation.TaekThrustAction) return "Slash";
            if (fighter.action == ArenaSimulation.TaekDragonAction || LabSmashPreview(fighter)!=0) return "DashSlash";
            return taekSprite.Animation(fighter);
        }

        void DrawTaekFighter(Fighter fighter,Vector2 position,Color tint)
        {
            int roll = KainComboFxPreview.DoubleJumpFrame(fighter.rollAge);
            if (fighter.ultimate && roll>=0 && fighter.action==0 && fighter.capturedBy<0)
                DrawUltimateOutline(fighter,position,"Jump",fighter.rollAge,rollUv:new Rect(roll%3/3f,(1-roll/3)*.5f,1f/3,.5f));
            if (KainCombatArt.DrawSpecialPose(fighter,Simulation.state,position,taekRoll,taekHurt,tint,TaekFighterSize)) return;
            if (fighter.action == ArenaSimulation.DodgeAction) DrawTaekDash(fighter,tint);
            else if (fighter.action == ArenaSimulation.TaekThrustAction) DrawTaekCombo(fighter,position,tint);
            else if (LabSmashPreview(fighter)!=0) DrawTaekSmash(fighter,position,tint);
            else
            {
                string pose = TaekPose(fighter);
                float age = fighter.action == 0 ? Simulation.state.time : fighter.actionAge;
                DrawUltimateOutline(fighter,position,pose,age);
                taekSprite.Draw(position.x,position.y+33.8f,TaekFighterSize,fighter.face,pose,age,tint);
            }
        }
    }
}
