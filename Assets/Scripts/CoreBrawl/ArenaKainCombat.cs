using UnityEngine;

namespace CoreBrawl
{
    public partial class ArenaSimulation
    {
        public const float DoubleJumpRollDuration = .18f;
        public static int DoubleJumpFrame(float time) => time<0 || time>=DoubleJumpRollDuration ? -1 : Mathf.Min(5,(int)(time/DoubleJumpRollDuration*6));
        public static float KainHitDuration(int hit) => hit == 6 ? .38f : hit == 4 ? .38f : hit == 5 ? .65f : hit == 0 ? .24f : hit == 1 ? .21f : hit == 2 ? .21f : .30f;
        public static float KainSideSmashTravel(float from, float to)
            => 2.66f*(Mathf.SmoothStep(0,1,Mathf.InverseLerp(.07f,.33f,to))-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.07f,.33f,from)));
        public static bool KainInOpeningRange(Vector3 source, int direction, Vector3 target)
        {
            float forward=(target.x-source.x)*direction;
            return forward>=-.2f && forward<=4.6f && Mathf.Abs(target.y-source.y)<=1.5f;
        }
        public static Vector2 KainFinishVelocity(float percent, int direction)
            => new Vector2(direction*(14+percent*.1f),10+percent*.04f);
        public static int KainAttackIndex(Fighter p) => p.action==SlashAction?p.comboStep-1:p.action==RushAction?4:p.action==UpSmashAction?5:6;
        public static float KainContact(int index) => index==0?.084f:index==1?.048f:index==2?.024f:index==3?.036f:index==4?.07f:index==5?.12f:.09f;
        void StartKain(Fighter p,int action)
        {
            BeginWarrior(p,action); p.queuedHits=0; p.rollAge=-1; p.shielding=false;
            if(action==SlashAction) p.comboStep=1;
            if(action==RushAction || action==UpSmashAction || action==DownSmashAction) p.specialCD=.45f;
            if(action==UpSmashAction) p.recoveryUsed=true;
            if(action==DownSmashAction) { p.diving=!p.grounded; p.dropTimer=0; }
            if(action==UltimateAction)
            {
                p.ultimate=false; p.ultimateTarget=-1; p.ultimateConnected=false; p.ultimateHits=0;
                p.originX=p.x; p.originY=p.y;
                float edge=Platforms(state.map,state.time)[0].w*.5f-2;
                p.ultimateX=Mathf.Clamp(p.x+p.face*2.3f,-edge,edge);
                p.ultimateY=Mathf.Clamp(p.y+3,1,6);
                p.invincible=3.2f; p.vx=p.vy=0;
            }
        }
        static void BufferKainCombo(Fighter p,int pressed,float dt)
        {
            if(p.action==0 && p.comboWindow>0)
            { p.comboWindow=Mathf.Max(0,p.comboWindow-dt); if(p.comboWindow==0) ClearCombo(p); }
            if(p.action==SlashAction && (pressed&Attack)!=0) p.queuedHits=Mathf.Min(p.queuedHits+1,4-p.comboStep);
        }

        void BeginKainCombo(Fighter p)
        {
            int next = p.comboWindow > 0 ? Mathf.Min(4,p.comboStep+1) : 1;
            StartKain(p,SlashAction);
            p.comboStep = next;
        }

        void AdvanceKainCombo(int slot,Fighter p)
        {
            int hit = p.comboStep-1;
            p.vx = 0;
            if (!p.actionHit && p.actionAge >= KainContact(hit))
            {
                p.actionHit = true;
                Melee(slot,3.2f,hit == 3 ? 18 : 8,hit == 3 ? 10 : 4);
            }
            if (p.actionAge < KainHitDuration(hit)) return;
            p.actionAge = 0;
            if (hit < 3 && p.queuedHits > 0)
            {
                p.comboStep++;
                p.queuedHits--;
                p.actionHit = false;
                return;
            }
            p.comboWindow = hit < 3 ? .25f : 0;
            p.action = 0;
        }

        void AdvanceSmash(int i,Fighter p,float old)
        {
            int index=KainAttackIndex(p); float contact=KainContact(index);
            p.vx=0;
            if(p.action==RushAction) p.x+=p.face*KainSideSmashTravel(old,p.actionAge);
            if(p.action==UpSmashAction && old<contact && p.actionAge>=contact) { p.vy=13; p.grounded=false; }
            if(p.action==DownSmashAction && p.diving && p.actionAge>=contact)
            { p.actionAge=contact; p.vy=-18; }
            if(!p.actionHit && !p.diving && p.actionAge>=contact)
            {
                p.actionHit=true;
                if(p.action==DownSmashAction) Area(i,p.x,p.y,4.5f,24,12);
                else if(p.action==UpSmashAction) Area(i,p.x+p.face*.5f,p.y+1.4f,2.4f,20,10);
                else Melee(i,4.4f,22,11);
            }
            if(p.actionAge>=KainHitDuration(index))
            {
                p.comboWindow=0; p.action=0; p.actionAge=0; p.vx=0;
            }
        }

        void MoveKain(int i,Controls c,float dt)
        {
            var p=state.players[i];
            bool remoteMotion=ownerMovement!=null && ownerMovement[i] && OwnerMotion.CanMove(p);
            int pressed=c.buttons & ~p.previous; p.previous=c.buttons;
            p.attackCD-=dt; p.specialCD-=dt; p.dashCD-=dt; p.invincible-=dt; p.stun-=dt;
            p.dropTimer=Mathf.Max(0,p.dropTimer-dt);
            if(p.rollAge>=0) { p.rollAge+=dt; if(p.rollAge>=.18f) p.rollAge=-1; }
            if(p.capturedBy>=0) { p.vx=p.vy=0; p.shielding=false; return; }
            if(p.action==UltimateAction) { TickKainUltimate(i,dt); return; }
            BufferKainCombo(p,pressed,dt);
            p.shielding=p.stun<=0 && p.action==0 && p.grounded && (c.buttons&Shield)!=0;
            if(p.stun<=0 && p.action==0 && !p.shielding)
            {
                if(!remoteMotion)
                {
                    p.vx=Mathf.MoveTowards(p.vx,c.move*6.7f,dt*(p.grounded?55:22));
                    if(c.move!=0) p.face=c.move>0?1:-1;
                }
                if((pressed&Ultimate)!=0 && p.ultimate) { StartKain(p,UltimateAction); return; }
                if((pressed&DownSmash)!=0 && p.specialCD<=0) StartKain(p,DownSmashAction);
                else if((pressed&UpSmash)!=0 && p.specialCD<=0 && !p.recoveryUsed) StartKain(p,UpSmashAction);
                else if((pressed&Special)!=0 && p.specialCD<=0) StartKain(p,RushAction);
                else if((pressed&Attack)!=0)
                {
                    BeginKainCombo(p);
                }
                else if((pressed&Dash)!=0 && p.dashCD<=0)
                { StartKain(p,DodgeAction); p.dashCD=.4f; p.invincible=.12f; }
                if(!remoteMotion && p.action==0 && (pressed&Jump)!=0 && p.jumps<2)
                { if(!p.grounded) p.rollAge=0; p.jumps++; p.vy=11.8f; p.grounded=false; }
                if(!remoteMotion && p.action==0 && (c.buttons&Drop)!=0 && p.grounded && p.y-.65f>-1.9f)
                { p.dropTimer=.23f; p.y-=.2f; p.vy=-2; p.grounded=false; p.jumps=Mathf.Max(1,p.jumps); }
            }
            if(p.shielding) p.vx=Mathf.MoveTowards(p.vx,0,dt*55);
            if(p.action!=0)
            {
                float old=p.actionAge; p.actionAge+=dt;
                if(p.action==DodgeAction)
                { p.vx=p.face*18; if(p.actionAge>=.16f) { p.action=0; p.vx*=.3f; } }
                else if(p.action==SlashAction) AdvanceKainCombo(i,p);
                else AdvanceSmash(i,p,old);
            }
            if(remoteMotion && OwnerMotion.CanMove(p))
            {
                if(p.grounded) { p.rollAge=-1; p.recoveryUsed=false; }
                return;
            }
            bool wasGrounded=p.grounded;
            ApplyGravity(p,dt);
            if(wasGrounded && !p.grounded && p.jumps==0) p.jumps=1;
            if(p.grounded)
            {
                p.rollAge=-1;
                if(p.action!=UpSmashAction) p.recoveryUsed=false;
                if(p.diving) { p.diving=false; p.actionAge=.09f; }
            }
        }
        // These dashes sample their full path from the host's attack origin.
        public static bool HasHostDash(Fighter p) => p.job is RuanJob or TaekJob;

        public void StepOwnerMovement(int slot,Controls input,float dt)
        {
            var p=state.players[slot];
            if(state.phase!=2 || state.hitStop>0 || !OwnerMotion.CanMove(p)) return;
            p.previous&=Drop|Shield;
            int buttons=input.buttons&(Jump|Drop|Dash|Shield);
            bool startsAttack=(input.buttons&Attack)!=0 || ((input.buttons&Ultimate)!=0 && p.ultimate)
                || (HasHostDash(p) && (input.buttons&Dash)!=0 && p.dashCD<=dt)
                || (p.specialCD<=dt && ((input.buttons&(Special|DownSmash))!=0 || ((input.buttons&UpSmash)!=0 && !p.recoveryUsed)));
            if(p.action==0 && startsAttack) buttons&=~(Jump|Drop|Dash);
            var movement = new Controls(input.move,buttons);
            if (p.job is VesperJob or OrinJob or RuanJob or TaekJob) MoveTrainingFighter(slot,movement,dt);
            else MoveKain(slot,movement,dt);
        }

        static float RushHitStop(int hits) => hits%4==0 ? .055f : .04f;

        static void BindUltimateTarget(int i,Fighter p,Fighter target)
        {
            target.capturedBy=i; target.action=0; target.diving=false; ClearCombo(target); target.queuedHits=0; target.shielding=false;
            target.originX=target.x; target.originY=target.y;
            target.vx=target.vy=0; p.ultimateConnected=true;
        }

        void CaptureUltimate(int i,Fighter p,Fighter target)
        {
            BindUltimateTarget(i,p,target);
            target.damage+=12;
            state.hitStop=.055f; state.eventId++;
        }

        void ReleaseUltimate(int i,Fighter p,Fighter target,float damage)
        {
            target.capturedBy=-1; target.damage+=damage;
            var launch=KainFinishVelocity(target.damage,p.face);
            target.vx=launch.x; target.vy=launch.y; target.stun=.85f; target.invincible=.15f; target.grounded=false;
            state.hitStop=.11f; state.eventId++; Flash(target.x,target.y,2,i);
        }

        void TickKainUltimate(int i,float dt)
        {
            const float finish=2.4f;
            var p=state.players[i];
            Fighter target=p.ultimateTarget>=0?state.players[p.ultimateTarget]:null;
            // Validate the hold before advancing across the last hit into the launch.
            if(p.ultimateConnected && p.actionAge<finish &&
               (target==null || target.stocks<=0 || target.respawning || target.capturedBy!=i))
            {
                ClearGrabAction(p,UltimateAction);
                p.invincible=0;
                return;
            }
            p.actionAge+=dt; float age=p.actionAge; p.vx=p.vy=0;
            if(!p.actionHit && age>=.18f)
            {
                p.actionHit=true;
                float nearest=float.MaxValue;
                for(int victim=0;victim<state.players.Length;victim++)
                {
                    var candidate=state.players[victim];
                    if(victim==i || !CanGrab(candidate)) continue;
                    if(!KainInOpeningRange(new Vector3(p.x,p.y,0),p.face,new Vector3(candidate.x,candidate.y,0))) continue;
                    float distance=Mathf.Abs(candidate.x-p.x);
                    if(distance<nearest) { nearest=distance; p.ultimateTarget=victim; target=candidate; }
                }
                if(target!=null && CanGrab(target) &&
                    KainInOpeningRange(new Vector3(p.x,p.y,0),p.face,new Vector3(target.x,target.y,0)))
                {
                    CaptureUltimate(i,p,target);
                }
            }
            if(!p.ultimateConnected || target==null)
            { if(age>=.5f) { p.action=0; p.actionAge=0; p.invincible=0; } return; }
            var position=KainVfxTimeline.UltimatePosition(new Vector2(p.originX,p.originY),new Vector2(p.ultimateX,p.ultimateY),p.face,age);
            p.x=position.x; p.y=position.y;
            if(age<finish)
            {
                float rise=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.2f,.6f,age));
                target.x=Mathf.Lerp(target.originX,p.ultimateX,rise); target.y=Mathf.Lerp(target.originY,p.ultimateY,rise);
                while(p.ultimateHits<8 && age>=.65f+p.ultimateHits*.19f)
                { target.damage+=4; p.ultimateHits++; state.eventId++; state.hitStop=RushHitStop(p.ultimateHits); }
            }
            else
            {
                if(target.capturedBy==i)
                {
                    ReleaseUltimate(i,p,target,24);
                }
                if(age>=2.9f) { p.action=0; p.actionAge=0; p.invincible=0; }
            }
        }
        Controls KainBot(int i,float tx,float ty)
        {
            var p=state.players[i]; float dx=tx-p.x,dy=ty-p.y;
            if(p.stun>0 || p.capturedBy>=0) return default;
            if (p.action != 0)
            {
                bool combo = p.action == SlashAction || p.action == ArcSparkAction || IsMeleeCombo(p);
                return new Controls(0,combo && p.comboStep<4 && p.actionAge>.08f && (p.previous&Attack)==0 ? Attack : 0);
            }
            float move=Mathf.Abs(dx)>1.5f || dx*p.face<-.1f ? Mathf.Sign(dx) : 0;
            int buttons=0;
            float edge=Platforms(state.map,state.time)[0].w*.5f-1;
            if(Mathf.Abs(p.x)>edge || p.y<-2.5f)
            { move=-Mathf.Sign(p.x); buttons=(int)(state.time*6)%2==0?Jump:0; if(p.jumps>=2 && !p.recoveryUsed) buttons|=UpSmash; }
            else if(state.map==InkArenaLayout.MapId && dy<-1.4f && p.grounded && p.y>-.9f) buttons=Drop;
            else if(state.map==InkArenaLayout.MapId && dy>1.4f && Mathf.Abs(dx)<7)
            {
                // Jump again at the apex to reach the center deck from the ring.
                if(p.grounded || (p.jumps==1 && p.vy<=.5f)) buttons=Jump;
            }
            else if(Mathf.Abs(dx)<3 && Mathf.Abs(dy)<1.4f)
            {
                bool canSummon = p.grounded || (p.job != RuanJob && p.job != TaekJob);
                if (p.ultimate && canSummon) buttons = Ultimate;
                else if ((p.previous & Attack) == 0) buttons = Attack;
            }
            else if(dy>1 && (int)(state.time*4)%3==0) buttons=Jump;
            else if(Mathf.Abs(dx)<5 && Mathf.Abs(dy)<1 && p.specialCD<=0) buttons=Special;
            return new Controls(move,buttons);
        }
    }
}
