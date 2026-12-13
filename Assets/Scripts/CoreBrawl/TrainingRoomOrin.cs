using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        WarriorSprite orinSprite;
        Texture2D orinRoll, orinHurt, orinDash;
        const float orinDashPose = .1f;
        static readonly Color amethyst = new Color(.79f,.55f,1);
        static readonly Color amber = new Color(1,.79f,.43f);
        public bool OrinReady => orinSprite != null && orinSprite.IsValid && orinRoll != null && orinHurt != null
            && orinDash != null && orinArt != null && orinArt.IsReady && battleHud != null && battleHud.OrinReady;

        string OrinPose(Fighter p)
        {
            switch (p.action)
            {
                case ArenaSimulation.ArcSparkAction: return "Slash";
                case ArenaSimulation.GravityWellAction:
                case ArenaSimulation.DodgeAction: return "DashSlash";
                default: return orinSprite.Animation(p);
            }
        }

        void DrawOrinFighter(Fighter p,Vector2 pos,Color tint)
        {
            int roll = KainComboFxPreview.DoubleJumpFrame(p.rollAge);
            if (p.ultimate && roll >= 0 && p.action == 0 && p.capturedBy < 0)
                DrawUltimateOutline(p,pos,"Jump",p.rollAge,rollUv:new Rect(roll%3/3f,(1-roll/3)*.5f,1f/3,.5f));
            if (KainCombatArt.DrawSpecialPose(p,Simulation.state,pos,orinRoll,orinHurt,tint)) return;
            float elapsed = p.action == 0 ? Simulation.state.time : p.actionAge;
            if (p.action == ArenaSimulation.DodgeAction)
            {
                DrawOrinDash(p,pos);
                elapsed = orinDashPose;
            }
            int frame = OrinActionFrame(p);
            string pose = OrinPose(p);
            if (p.ultimate) DrawUltimateOutline(p,pos,pose,elapsed,frame);
            orinSprite.Draw(pos.x,pos.y+33.8f,InkArenaLayout.FighterSize,p.face,pose,elapsed,tint,frameOverride:frame);
        }

        void DrawOrinDash(Fighter p,Vector2 pos)
        {
            float t = p.actionAge / ArenaSimulation.OrinDashDuration;
            float fade = 1 - Ramp(.6f,1,t);
            // Anchor the wide end at the cloak, including when rising or falling.
            var direction = new Vector2(p.face*Mathf.Abs(p.vx)*InkArenaLayout.ScaleX,-p.vy*InkArenaLayout.ScaleY).normalized;
            float angle = Mathf.Atan2(-direction.y,Mathf.Abs(direction.x))*Mathf.Rad2Deg*p.face;
            float length = Mathf.Lerp(70,184,Ramp(0,.65f,t));
            var center = pos + Vector2.down*7 - direction*(length*.5f-4);
            KainCombatArt.Texture(orinDash,center,length,38+27*fade,p.face,angle,fade,new Rect(0,0,1,1));
        }

        void DrawOrinEcho(SwordEcho echo,Vector2 pos)
        {
            float t = echo.age/.25f;
            orinSprite.Draw(pos.x,pos.y+33.8f,InkArenaLayout.FighterSize,echo.face,"DashSlash",orinDashPose,
                Fade(amethyst,.4f*(1-Ramp(0,.7f,t))));
            // The glints stay on the path after the brush trail has cleared.
            float light = Ramp(.08f,.32f,t)*(1-Ramp(.35f,1,t));
            if (light <= 0) return;
            float phase = echo.frame*68;
            var spark = pos + new Vector2(-echo.face*13,Mathf.Sin(phase)*17-8-t*9);
            float size = (19+Mathf.Cos(phase)*5)*light;
            // Sample the isolated four-point star below the left stroke of Sprite_OrinDash.
            var star = new Rect(.203f,.174f,.046f,.08f);
            KainCombatArt.Texture(orinDash,spark,size*.8f,size,echo.face,echo.face*(58+24*t),light,star);
        }
    }
}
