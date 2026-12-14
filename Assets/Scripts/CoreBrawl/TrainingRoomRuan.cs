using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        WarriorSprite ruanSprite;
        RuanCombatArt ruanArt;
        Texture2D ruanRoll, ruanHurt;
        public bool RuanReady => ruanSprite != null && ruanSprite.IsValid && ruanRoll != null && ruanHurt != null
            && ruanArt != null && ruanArt.IsReady && battleHud != null && battleHud.RuanReady;

        string RuanPose(Fighter p)
        {
            if (p.action == ArenaSimulation.RuanComboAction) return "Slash";
            if (p.action == ArenaSimulation.RuanStompAction || LabSmashPreview(p)!=0) return "DashSlash";
            return ruanSprite.Animation(p);
        }

        void DrawRuanFighter(Fighter p,Vector2 pos,Color tint)
        {
            int roll = KainComboFxPreview.DoubleJumpFrame(p.rollAge);
            if (p.ultimate && roll>=0 && p.action==0 && p.capturedBy<0)
                DrawUltimateOutline(p,pos,"Jump",p.rollAge,rollUv:new Rect(roll%3/3f,(1-roll/3)*.5f,1f/3,.5f));
            if (KainCombatArt.DrawSpecialPose(p,Simulation.state,pos,ruanRoll,ruanHurt,tint)) return;
            if (p.action==ArenaSimulation.DodgeAction) DrawRuanDash(p,tint);
            else if (p.action==ArenaSimulation.RuanComboAction) DrawRuanCombo(p,tint);
            else if (LabSmashPreview(p)!=0) DrawRuanSmash(p,tint);
            else
            {
                string pose = RuanPose(p);
                float elapsed = p.action==0 ? Simulation.state.time : p.actionAge;
                DrawUltimateOutline(p,pos,pose,elapsed);
                ruanSprite.Draw(pos.x,pos.y+33.8f,InkArenaLayout.FighterSize,p.face,pose,elapsed,tint);
            }
        }

        // While the fist winds up, size the trail to the opponents in reach. After contact use
        // the hit location stored by the simulation so launch motion and LAN interpolation cannot pull it.
        float RuanTrailReach(Fighter p)
        {
            float reach = ArenaSimulation.RuanComboReach(p.comboStep);
            if (p.ruanContactAge>0) return Mathf.Clamp((p.ruanContactX-p.x)*p.face,0,reach);
            float distance = 0;
            var state = Simulation.state;
            foreach (var other in state.players)
            {
                if (other==p || other.stocks<=0 || other.respawning || other.capturedBy>=0 ||
                    other.invincible>0 || Mathf.Abs(other.y-p.y)>=ArenaSimulation.MeleeHeight) continue;
                float gap = (other.x-p.x)*p.face;
                if (gap>distance && gap<reach) distance=gap;
            }
            if (distance==0 && state.coreHP>0 && Mathf.Abs(state.coreY-p.y)<1.6f)
                distance = Mathf.Clamp((state.coreX-p.x)*p.face,0,reach);
            return distance>0 ? distance : reach;
        }

        Fighter SummonCaster()
        {
            if (!KainVfxTimeline.IsDuel(Simulation.state)) return null;
            foreach (var p in Simulation.state.players)
                if (p.stocks>0 && (p.job==ArenaSimulation.RuanJob || p.job==ArenaSimulation.TaekJob)
                    && KainVfxTimeline.CastingUltimate(p))
                    return p;
            return null;
        }
    }
}
