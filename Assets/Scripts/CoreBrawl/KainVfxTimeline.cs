using UnityEngine;

namespace CoreBrawl
{
    // Both renderers sample the same local geometry; arena projection only places its origin.
    public static class KainVfxTimeline
    {
        public struct Sample
        {
            public Vector2 offset, size;
            public float angle, alpha;
        }
        public static float KainHitStart(int hit) => hit == 0 ? 0 : hit == 1 ? .24f : hit == 2 ? .45f : .66f;
        public static int KainActiveHit(float time) => time < .24f ? 0 : time < .45f ? 1 : time < .66f ? 2 : 3;
        public static int KainAttackFrame(int hit, float time)
        {
            if (hit == 6) return time < .09f ? 14 : time < .28f ? 16 : 17;
            if (hit == 4) return time < .03f ? 13 : time < .07f ? 14 : time < .16f ? 15 : time < .33f ? 16 : 17;
            if (hit == 5) return time < .12f ? 16 : time < .21f ? 15 : time < .46f ? 14 : 5;
            time /= 1.2f;
            // Reuse the sword poses without returning to idle between combo hits.
            if (hit == 0) return time < .02f ? 12 : time < .04f ? 13 : time < .07f ? 14 : time < .13f ? 15 : 16;
            if (hit == 1) return time < .015f ? 16 : time < .04f ? 14 : time < .10f ? 15 : 16;
            if (hit == 2) return time < .02f ? 16 : time < .09f ? 15 : 14;
            return time < .03f ? 14 : time < .10f ? 15 : time < .21f ? 16 : 17;
        }
        public static float KainRushAlpha(float elapsed) => elapsed < 0 || elapsed >= .12f ? 0 : 1 - Mathf.SmoothStep(0, 1, elapsed / .12f);
        public static float KainRushAngle(int hit) => hit % 4 == 0 ? 30 : hit % 4 == 1 ? -30 : hit % 4 == 2 ? 65 : -65;
        public static int KainAttackPose(int hit, bool contact)
        {
            switch (hit % 4)
            {
                case 0: return contact ? 15 : 13;
                case 1: return contact ? 14 : 16;
                case 2: return contact ? 16 : 14;
                default: return contact ? 20 : 18;
            }
        }
        public static int KainFighterPose(float time, bool connected)
        {
            const float rushStart = .65f, rushInterval = .19f;
            int rushHit = Mathf.Clamp(Mathf.FloorToInt((time - rushStart) / rushInterval), 0, 7);
            float beatAge = time - (rushStart + rushHit * rushInterval);
            bool contact = beatAge >= 0 && beatAge < .125f;
            int pose = KainAttackPose(contact ? rushHit : Mathf.Min(rushHit + 1, 7), contact);
            return time < .18f ? 14 : !connected ? 15 : time < .6f ? 15 : time < 2.15f ? pose : time < 2.4f ? 14 : 16;
        }

        public static Sample Dash(float progress)
        {
            float length = 1.45f+2.96f*Ease(0,.7f,progress);
            return new Sample
            {
                offset = new Vector2(-length*.43f,.84f),
                size = new Vector2(length,1.1f+.83f*Mathf.Sin(Mathf.Clamp01(progress)*Mathf.PI)),
                alpha = .92f * (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,1,progress)))
            };
        }

        static float Ease(float start,float end,float age) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,age));

        // Local Y is measured up from the feet. Each stroke crosses its contact pose once.
        public static Sample Slash(int hit,float age)
        {
            float t = age-ArenaSimulation.KainContact(hit);
            float lead = hit==6 ? 0 : Mathf.Min(hit<4 ? .052f : .065f,ArenaSimulation.KainContact(hit));
            float end = ArenaSimulation.KainHitDuration(hit)-ArenaSimulation.KainContact(hit);
            if (t < -lead || t>=end) return default;
            float drive = Ease(-lead,.013f,t);
            float follow = Ease(0,hit<3 ? .091f : .15f,t);
            float trail = Ease(end*(hit<4 ? .39f : .47f),end,t);
            float alpha = drive*(1-trail);
            float x, y, angle, w, h;
            switch (hit)
            {
                case 0: // Outside crescent. Turn down through the extended-arm pose.
                    x = -.06f+.63f*drive+.22f*follow;
                    y = 1.55f-.32f*drive-.35f*follow;
                    angle = 62-52*drive-44*follow;
                    w = (1.6f+2.95f*drive+.3f*follow)*(1-.14f*trail);
                    h = 1.35f+2.1f*drive-.35f*trail;
                    break;
                case 1: // A short diagonal return, narrow on entry.
                    x = .54f+.46f*drive+.12f*follow;
                    y = 1.37f-.26f*follow;
                    angle = 43-21*drive-22*follow;
                    w = 1.1f+3.22f*drive+.52f*follow;
                    h = .85f+2.44f*drive-1.05f*trail;
                    break;
                case 2: // Cut upward from the low guard.
                    x = .56f+.21f*drive-.22f*follow;
                    y = .48f+.60f*drive+.71f*follow;
                    angle = -38+25*drive+44*follow;
                    w = 2.5f+1.94f*drive;
                    h = (1.22f+2.38f*drive+.63f*follow)*(1-.28f*trail);
                    break;
                case 3: // The end of the downward slash lands at the feet.
                    x = .33f+.51f*drive+.29f*follow;
                    y = 2.13f-.55f*drive-.22f*follow;
                    angle = 38-25*drive-16*follow;
                    w = 1.9f+2.56f*drive+.91f*follow;
                    h = 1.7f+2.54f*drive-1.12f*trail;
                    break;
                case 4:
                    // The head leads the lunge; its wake stays behind as the fighter catches up.
                    float travel = ArenaSimulation.KainSideSmashTravel(0,age);
                    x = 1.32f-.37f*travel;
                    y = 1.24f-.25f*follow;
                    angle = 10-14*follow;
                    w = 2.65f+3.51f*drive+.84f*travel;
                    h = 1.1f+2.67f*drive-1.43f*trail;
                    break;
                case 5:
                    // Extend back to the takeoff point during ascent, then peel away.
                    float flight = Mathf.Max(0,t);
                    float rise = Mathf.Max(0,flight*(13-14*flight))*(1-trail);
                    h = 1+3.16f*drive+rise;
                    x = .57f-.26f*follow;
                    y = 2.09f-.5f*rise;
                    angle = -15+16*drive+8*follow;
                    w = (2.03f+2.33f*drive)*(1-.38f*trail);
                    break;
                default: // Contact is delayed by the simulation until landing.
                    float spread = Ease(0,.098f,t);
                    alpha = 1-trail;
                    x = angle = 0;
                    h = (1.83f+1.57f*spread)*(1-.63f*trail);
                    y = .37f*h;
                    w = 5.5f+3.65f*spread+1.23f*follow;
                    break;
            }
            return new Sample { offset=new Vector2(x,y), size=new Vector2(w,h), angle=angle, alpha=alpha };
        }
        public static Vector2 RushRecoil(float age,int hits,int face)
        {
            if(hits<=0) return Vector2.zero;
            int hit=hits-1;
            float recoil=KainRushAlpha(age-(.65f+hit*.19f));
            return new Vector2(face*.3f,hit%4==1?.3f:hit%4==2?-.22f:.06f)*recoil;
        }
        public static Sample Ultimate(int layer,float age,int hits,bool connected,int face)
        {
            if (layer==0)
            {
                if (age<.088f || age>=.42f) return default;
                float swing=Ease(.088f,.191f,age), carry=Ease(.18f,.34f,age), release=Ease(.235f,.42f,age);
                return new Sample {
                    offset=new Vector2(face*(.45f+1.03f*swing+.48f*carry),1.69f-.3f*swing+.08f*carry),
                    size=new Vector2(2.7f+5.38f*swing+1.85f*carry,1.46f+2.64f*swing-1.5f*release),
                    angle=(-25+23*swing+22*carry)*face, alpha=swing*(1-release)
                };
            }
            if (!connected) return default;
            if (layer==3)
            {
                float t=age-2.4f;
                if (t<0 || t>=.37f) return default;
                float burst=1-Mathf.Pow(1-Mathf.Clamp01(t/.16f),3);
                return new Sample {offset=new Vector2(0,1.2f),size=new Vector2(8.6f+5*burst,4.4f+3.45f*burst),
                    angle=face*(5-8*burst),alpha=1-Ease(.092f,.37f,t)};
            }
            if (hits<=0 || age<.65f || age>=2.15f) return default;
            int hit=hits-1;
            bool echo=layer==2;
            float elapsed=age-(.65f+hit*.19f)-(echo ? .027f : 0);
            float sweep=Ease(0,.082f,elapsed);
            bool heavy=hits%4==0;
            float force=heavy ? 1.18f : 1;
            float alpha=elapsed<0 ? 0 : 1-Ease(.018f,heavy ? .155f : .126f,elapsed);
            // The delayed trace opens across the same chest, including the target's recoil.
            return new Sample {
                offset=new Vector2(0,1.2f)+RushRecoil(age,hits,face),
                size=new Vector2((5.1f+2.8f*sweep)*force,(echo ? 1.84f : 3.16f)*force*(1-.5f*sweep)),
                angle=(KainRushAngle(hit)+(echo ? (hit%2==0 ? -14 : 14) : 0))*face,
                alpha=alpha*(echo ? .58f : 1)
            };
        }
        public static Vector2 UltimatePosition(Vector2 origin,Vector2 anchor,int face,float age)
        {
            if(age<.6f) return Vector2.Lerp(origin,anchor-new Vector2(face*1.2f,0),Mathf.SmoothStep(0,1,Mathf.InverseLerp(.22f,.6f,age)));
            if(age<2.15f)
            {
                float thrust=1-Mathf.SmoothStep(0,1,Mathf.Repeat(age-.65f,.19f)/.13f);
                return anchor+new Vector2(face*(-1.55f+.28f*thrust),0);
            }
            return Vector2.Lerp(anchor+new Vector2(-face*1.4f,1),origin,Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.5f,2.9f,age)));
        }
        public static Vector2 UltimateFocus(Vector2 origin,Vector2 anchor,int face,float age,bool connected)
        {
            var opening=origin+new Vector2(face*1.6f,1.6f);
            return connected?Vector2.Lerp(opening,anchor+Vector2.up*.8f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.22f,.65f,age))):opening;
        }
        // Background art also plays in a full arena. Blade cut-ins start on hit, while
        // the well, tiger and dragon have their own wind-up and miss fades.
        public static Fighter BackdropCaster(MatchState state)
        {
            if (state.phase!=2) return null;
            foreach (var p in state.players)
            {
                if (p.stocks<=0 || p.respawning || !CastingUltimate(p)) continue;
                if ((p.job==0 || p.job==ArenaSimulation.VesperJob) && !p.ultimateConnected) continue;
                return p;
            }
            return null;
        }

        // A third fighter can still move and ring out while the other two are locked.
        public static Fighter DuelCaster(MatchState state)
        {
            if(!IsDuel(state)) return null;
            foreach(var p in state.players)
                if(p.stocks>0 && !p.respawning && (p.job==0 || p.job==ArenaSimulation.VesperJob) && CastingUltimate(p)) return p;
            return null;
        }
        // Close-up cinematics only fit a duel: a third fighter keeps moving while the camera locks on two.
        public static bool IsDuel(MatchState state)
        {
            if(state.phase!=2) return false;
            int alive=0;
            foreach(var p in state.players) if(p.stocks>0) alive++;
            return alive==2;
        }

        public static bool CastingUltimate(Fighter p) => ArenaSimulation.IsCastingUltimate(p);
        public static bool KeepsArenaDim(Fighter p) =>
            CastingUltimate(p) || p.ultimate && (p.job==0 || p.job==ArenaSimulation.VesperJob ||
                p.job==ArenaSimulation.OrinJob || p.job==ArenaSimulation.RuanJob || p.job==ArenaSimulation.TaekJob);
        public static float FinishFlash(float age,bool connected) => connected && age>=2.4f && age<2.48f?.22f*(1-Mathf.InverseLerp(2.4f,2.48f,age)):0;
    }
}
