using UnityEngine;

namespace CoreBrawl
{
    public sealed partial class TrainingRoom
    {
        [Header("Taek / Azure Dragon")]
        [SerializeField] Texture2D taekDragonPoses;
        [SerializeField] Texture2D taekDragonFx;
        [SerializeField] Texture2D taekDragonSpirit;
        [SerializeField] Texture2D taekDragonRush;
        [SerializeField] Texture2D taekDragonMoon;

        // Rows are dash, summoning and release. The last two rows share the staff's ground pivot.
        void DragonPose(int frame,Vector2 feet,int face,float outline=0,float ghost=0)
        {
            var uv = new Rect(frame%4*.25f,(2-frame/4)/3f,.25f,1f/3);
            if (ghost>0)
            {
                if (coreArt.taekDragon!=null)
                    WarriorSprite.DrawCell(coreArt.taekDragon,uv,feet.x,feet.y,TaekFighterSize,face,Fade(taekBlue,ghost));
                return;
            }
            if (outline>0 && coreArt.taekDragon!=null)
            {
                for (int i=0;i<6;i++)
                {
                    float a = i*(Mathf.PI/3);
                    WarriorSprite.DrawCell(coreArt.taekDragon,uv,feet.x+1.4f*Mathf.Cos(a),
                        feet.y+1.4f*Mathf.Sin(a),TaekFighterSize,face,Fade(paper,outline));
                }
            }
            WarriorSprite.DrawCell(taekDragonPoses,uv,feet.x,feet.y,TaekFighterSize,face,Color.white);
        }

        void DragonInk(int cell,Vector2 center,float w,float h,int face,float angle,float alpha)
        {
            var uv = new Rect(cell%2*.5f,cell<2 ? .5f : 0,.5f,.5f);
            KainCombatArt.Texture(taekDragonFx,center,w,h,face,face*angle,alpha,uv);
        }

        void DrawTaekDash(Fighter p)
        {
            float t = p.actionAge/ArenaSimulation.TaekDashDuration;
            float wake = Ramp(0,.25f,t)*(1-Ramp(.59f,1,t));
            var start = World(p.originX,p.originY-.65f);
            var feet = World(p.x,p.y-.65f);
            var mid = (feet+start)*.5f;
            float width = Mathf.Abs(feet.x-start.x)+92;
            DragonInk(0,mid+new Vector2(-p.face*15,-39),width,110,p.face,0,wake);
            DragonInk(0,mid+new Vector2(-p.face*3,-6),width+18,26,p.face,-2,wake*.87f);
            for (int i=3;i>0;i--)
            {
                float past = t-.15f*i;
                if (past<=0) continue;
                var pivot = Vector2.Lerp(start,feet,Ramp(0,1,past)/Ramp(0,1,t));
                DragonPose(past<.18f ? 0 : 1,pivot,p.face,ghost:wake*(4-i)*.19f);
            }
            DragonPose(t<.2f ? 0 : t<.46f ? 1 : t<.79f ? 2 : 3,feet,p.face,wake*.72f);
        }

        static float DragonFocus(Fighter p)
        {
            float end = p.ultimateConnected ? ArenaSimulation.TaekDragonEnd : ArenaSimulation.TaekDragonMiss;
            return Ramp(0,.22f,p.actionAge)*(1-Ramp(end-.25f,end,p.actionAge));
        }

        void TaekDragonCamera(Fighter p,ref Vector2 center,ref float zoom)
        {
            float age = p.actionAge, t = age-ArenaSimulation.TaekDragonFinish;
            float focus = DragonFocus(p);
            float open = Ramp(.21f,.68f,age);
            float brace = p.ultimateConnected ? Ramp(-.28f,-.06f,t)*(1-Ramp(-.06f,.12f,t)) : 0;
            float follow = Ramp(.015f,.4f,t);
            var origin = World(p.originX,p.originY-.65f);
            var shot = origin+new Vector2(p.face*(36+16*open+104*follow),-61-55*open-27*follow);
            zoom = Mathf.Lerp(zoom,3.45f-1.31f*open+.11f*brace-.55f*follow,focus);
            center = Vector2.Lerp(center,shot,focus);
            if (p.actionHit)
                center += new Vector2(p.face*Mathf.Cos(t*89),Mathf.Sin(t*117))*(5.2f*(1-Ramp(0,.16f,t)));
        }

        void DrawDragonBackdrop(Fighter p)
        {
            float age = p.actionAge, t = age-ArenaSimulation.TaekDragonFinish;
            float focus = DragonFocus(p);
            float open = p.ultimateConnected ? Ramp(ArenaSimulation.TaekDragonGrab,.62f,age) : 0;
            Box(0,0,1280,720,Fade(taekHover,.49f*focus));
            if (open<=0) return;
            float surge = Ramp(-.11f,.22f,t);
            var old = GUI.color;
            GUI.color = Fade(Color.white,open*focus);
            float extra = 100*(1-open)+32*surge;
            GUI.DrawTexture(new Rect(-extra,-extra*.5625f,1280+2*extra,720+1.125f*extra),taekDragonMoon);
            GUI.color = old;
            float hush = Ramp(-.29f,-.09f,t)*(1-Ramp(-.09f,0,t));
            Box(0,0,1280,720,Fade(taekHover,.73f*hush));
            if (t>=0) Box(0,0,1280,720,Fade(paper,.88f*(1-Ramp(.01f,.15f,t))));
            // A continuous flow of spray on the action clock keeps hit-stop and pause still.
            for (int i=0;i<36;i++)
            {
                float speed = 45+(i%5)*22;
                float x = Mathf.Repeat(i*471+p.face*(age*speed+surge*335),1600)-160;
                float y = Mathf.Repeat(i*227-age*(31+i%7*14),740);
                float length = 2+i%9+surge*(i%6==0 ? 137 : 8);
                var point = new Vector2(x,y);
                Stroke(point,point+new Vector2(p.face*length,-length*.26f),1+i%3,
                    Fade(i%3==0 ? taekBlue : paper,.82f*focus*open));
            }
        }

        void DrawDragonBars(Fighter p)
        {
            float h = 42*DragonFocus(p);
            Box(0,0,1280,h,ink);
            Box(0,720-h,1280,h,ink);
            Box(0,h,1280,2,taekBlue);
            Box(0,718-h,1280,2,taekBlue);
        }

        // Pose changes and recoil reference the simulation's hit index, including the short rests.
        static readonly int[] dragonStrikes = { 6,8,9,10,8,6,9,10 };
        static readonly float[] dragonAngles = { 12,73,-35,38,86,-24,28,69 };

        void DrawTaekDragon(Fighter p,Fighter victim)
        {
            float age = p.actionAge, stomp = age-ArenaSimulation.TaekDragonGrab;
            float t = age-ArenaSimulation.TaekDragonFinish;
            var feet = World(p.x,p.y-.65f);
            int face = p.face;
            var staff = feet+new Vector2(face*12,-2);
            var mark = World(p.ultimateX,p.ultimateY)-new Vector2(0,13);
            float power = Ramp(0,ArenaSimulation.TaekDragonGrab,age);
            float seal = 92+88*power+148*Ramp(0,.32f,stomp);
            DragonInk(1,feet-new Vector2(0,49),seal*1.25f,seal,face,age*173,power*(1-Ramp(0,.26f,stomp)));
            if (stomp>=0)
            {
                float spread = Ramp(0,.15f,stomp), fade = 1-Ramp(.13f,.46f,stomp);
                float length = ArenaSimulation.TaekDragonReach*InkArenaLayout.ScaleX;
                TaekStamp(2,staff,203+126*spread,155*fade,face,fade);
                DragonInk(0,staff+new Vector2(face*length*.45f,-22),length*(1.12f+.36f*spread),104,face,1,fade);
            }
            if (p.ultimateConnected)
            {
                DrawDragonSpirit(p,mark,t);
                float foam = Ramp(.08f,.31f,stomp)*DragonFocus(p);
                DragonInk(0,feet+new Vector2(face*13,-3),227,48,face,0,foam);
                DragonInk(0,feet+new Vector2(-face*21,0),175,32,-face,0,.88f*foam);
                if (t>=0)
                {
                    // Keep the body legible against the broad impact, then draw only its core in front.
                    float wave = Ramp(0,.31f,t);
                    var tip = feet+new Vector2(face*68,-74);
                    DragonInk(0,(mark+tip)*.5f,196,83,face,24,1-Ramp(.06f,.22f,t));
                    DragonInk(1,mark,177+401*wave,143+338*wave,face,64*wave,1-Ramp(.05f,.27f,t));
                    DragonInk(3,mark,238+200*wave,174+142*wave,face,-8,1-Ramp(.038f,.19f,t));
                }
            }
            if (victim!=null)
            {
                if (p.ultimateTarget>=0 || p.actionHit) DrawSummonCaptive(p,victim,p.actionHit ? ink : taekBlue);
                else DrawLabDummy(victim);
            }

            int count = p.ultimateHits;
            float since = count==0 ? stomp : age-ArenaSimulation.TaekDragonHit(count-1);
            int frame = age<.1f ? 7 : stomp<0 ? 4 : stomp<.14f ? 5 : 6;
            if (!p.ultimateConnected && stomp>.29f) frame = 11;
            if (p.ultimateConnected && count>0)
            {
                if (t>=0) frame = t<.27f ? 10 : 11;
                else if (since<.084f) frame = dragonStrikes[count-1];
                else if (count==ArenaSimulation.TaekDragonHitCount) frame = t<-.105f ? 7 : 9;
                else frame = count%2==0 ? 4 : 7;
            }
            DragonPose(frame,feet,face,DragonFocus(p));
            if (!p.ultimateConnected) return;
            if (count==0)
            {
                if (victim!=null) DragonInk(3,World(victim.x,victim.y),94,78,face,7,1-Ramp(.03f,.16f,stomp));
                return;
            }

            if (t<0)
            {
                int i = count-1;
                bool heavy = count%4==0;
                float trail = Ramp(0,heavy ? .18f : .12f,since);
                int side = i%2==0 ? face : -face;
                float w = (heavy ? 146 : 114)+trail*34;
                var point = mark+new Vector2(side*(trail-.4f)*20,trail*10);
                DragonInk(2,point,w,w*.91f,side,dragonAngles[i],1-trail);
                if (heavy) DragonInk(2,mark,w*.85f,w*.69f,-side,dragonAngles[i]-45,.74f*(1-trail));
                DragonInk(3,mark,w*.66f,w*.58f,side,dragonAngles[i],1-Ramp(.012f,.091f,since));
                return;
            }

            DragonInk(3,mark,77,57,face,-8,1-Ramp(.015f,.10f,t));
        }

        void DrawDragonSpirit(Fighter p,Vector2 mark,float t)
        {
            float age = p.actionAge;
            float rise = Ramp(.37f,ArenaSimulation.TaekDragonLock+.1f,age);
            float recoil = p.ultimateHits==0 ? 0 : 1-Ramp(0,.115f,age-ArenaSimulation.TaekDragonHit(p.ultimateHits-1));
            float pull = Ramp(-.26f,-.09f,t);
            int face = p.face;
            float beat = Mathf.Sin((age-.67f)*6.1f);
            // The coils rise out of the seal and draw back before the final straight charge.
            var jaw = mark+new Vector2(face*(-115*(1-rise)-24-32*pull+10*recoil),84*(1-rise)-44-7*beat+5*pull);
            float width = 251+178*rise+8*beat;
            var center = jaw+new Vector2(-face*.4f*width,.075f*width);
            var full = new Rect(0,0,1,1);
            float charge = Ramp(-.108f,-.008f,t);
            KainCombatArt.Texture(taekDragonSpirit,center,width,width*.563f,face,
                face*(17*(1-rise)+beat*2+pull*2),rise*(1-charge),full);
            if (t<-.12f) return;

            float sprint = Ramp(0,.37f,t);
            float alpha = charge*(1-Ramp(.105f,.365f,t));
            float size = 510+63*charge;
            var strike = mark+new Vector2(face*(-162*(1-charge)+313*sprint),-42*(1-charge)-113*sprint);
            // Mouth center on the straight dragon is at (90%,58%) of its own sheet.
            var body = strike-new Vector2(face*.4f*size,.045f*size);
            KainCombatArt.Texture(taekDragonRush,body,size,size*.563f,face,face*5*sprint,alpha,full);
        }
    }
}
