using System;
using System.Collections.Generic;
using UnityEngine;

namespace CoreBrawl
{
    [Serializable] public class Fighter
    {
        public int placement;
        public int job, stocks = 3, face = 1, jumps;
        public float x, y, vx, vy, damage, specialCD, dashCD, invincible, stun;
        [NonSerialized] public float attackCD, animation;
        public bool ultimate, grounded, respawning;
        [NonSerialized] public bool ready;
        public int motionEpoch;
        [NonSerialized] public int previous;
        // Host-owned action clock drives both hit timing and the sprite timeline.
        public int action;
        public float actionAge, dropTimer;
        public bool actionHit;
        [NonSerialized] public bool comboQueued;
        public int comboStep;
        [NonSerialized] public float comboWindow;
        public int capturedBy = -1, ultimateHits, ultimateTarget = -1;
        [NonSerialized] public int queuedHits;
        public float rollAge = -1, ultimateX, ultimateY, originX, originY;
        // Snapshot the impact before the target moves. A zero age means no contact this strike.
        public float ruanContactX, ruanContactY, ruanContactAge;
        // Local to a simulation tick. LAN sends the resulting cues, not these markers.
        [NonSerialized] public int comboContactMask, smashContactAction;
        public int ruanLaunchTarget = -1;
        public bool shielding, recoveryUsed, diving, ultimateConnected;
    }
    [Serializable] public class Shot
    {
        public int owner, style;
        public float x, y, vx, vy, radius, damage, force, life;
    }
    [Serializable] public class Pulse
    {
        public float x, y, radius, life;
        public int style;
    }
    [Serializable] public class MatchState
    {
        public Fighter[] players = { new Fighter(), new Fighter { face = -1 } };
        public List<Shot> shots = new List<Shot>();
        public List<OrinSpell> orinSpells = new List<OrinSpell>();
        public List<Pulse> pulses = new List<Pulse>();
        public List<RingoutBurst> ringouts = new List<RingoutBurst>();
        // LAN only. Each reliable snapshot carries the cues since the previous send.
        public List<FighterSfx.Cue> fighterSounds = new List<FighterSfx.Cue>();
        public int phase, map, winner = -1, eventId;
        public float hitStop;
        public float time, countdown, coreHP;
        [NonSerialized] public float coreTimer = 12;
        [NonSerialized] internal bool coreHitThisTick;
        public float coreX, coreY = 1.3f, coreVX, coreVY, coreWindup, coreHitFlash, coreBurst;
        public int coreOwner = -1;
        [NonSerialized] public string notice = "CHOOSE YOUR FIGHTER";
    }
    public struct Platform
    {
        public float x, y, w;
        public bool fragile, warning;
        public Platform(float x, float y, float w, bool fragile = false, bool warning = false)
        { this.x = x; this.y = y; this.w = w; this.fragile = fragile; this.warning = warning; }
    }
    public struct Controls
    {
        public float move;
        public int buttons;
        public Controls(float move, int buttons) { this.move = move; this.buttons = buttons; }
    }

    // Combat is simulated by the host; LAN owners may supply ordinary locomotion.
    public partial class ArenaSimulation
    {
        public const float RespawnDuration = 2.2f;
        public const int Jump = 1, Attack = 2, Special = 4, Dash = 8, Ultimate = 16, Drop = 32, UpSmash = 64, DownSmash = 128, Shield = 256;
        public MatchState state = new MatchState();
        public float RingoutTop => state.map == InkArenaLayout.MapId ? InkArenaLayout.RingoutTop : 11f;
        public bool training = true, kainCombat = true;
        // LAN owners integrate ordinary locomotion; combat and forced movement stay on the host.
        public bool[] ownerMovement;
        public const int SlashAction = 1, RushAction = 2, DodgeAction = 3, UltimateAction = 4, UpSmashAction = 5, DownSmashAction = 6;
        public const float MeleeHeight = 1.5f;
        static void ClearCombo(Fighter p) { p.comboStep=0; p.comboWindow=0; p.comboQueued=false; }

        public static List<Platform> Platforms(int map, float time)
        {
            if (map == VesperLabMap) return new List<Platform> { new Platform(0,-2,12), new Platform(0,-.6f,4) };
            return InkArenaLayout.Platforms();
        }

        public void StartMatch(int playerCount = 2)
        {
            var previous=state.players;
            state = new MatchState { map=state.map, phase=1, countdown=3, notice="GET READY", players=new Fighter[playerCount] };
            for(int i=0;i<playerCount;i++)
            {
                state.players[i]=new Fighter {job=i<previous.Length?previous[i].job:0};
                Respawn(i);
                state.players[i].x=(i%2==0?-1:1)*(playerCount==2?4:i<2?6:2);
            }
            if(floatingCore) state.coreTimer=NextCoreDelay();
        }
        public void Lobby()
        {
            state.orinSpells.Clear();
            CheckUltimateGrabs(true);
            state.phase = 0; foreach(var player in state.players) player.ready=false;
            state.shots.Clear(); state.pulses.Clear(); state.notice = "CHOOSE YOUR FIGHTER";
        }
        void Event(string text) { state.notice = text; state.eventId++; }
        void Respawn(int i)
        {
            // P1/P3 on the left, P2/P4 on the right; a duel keeps the original -4/+4.
            var p = state.players[i]; p.x = (i % 2 == 0 ? -1 : 1) * (i < 2 ? 4 : 2); p.y = 4.5f;
            p.vx = p.vy = p.damage = p.stun = p.animation = 0; p.jumps = 0;
            p.respawning=training && state.phase==2;
            if(p.respawning) p.y=8.5f;
            p.face = i % 2 == 0 ? 1 : -1; p.invincible = RespawnDuration; p.ultimate = false;
            p.grounded = false; p.attackCD = p.specialCD = p.dashCD = 0; p.previous = 0;
            p.action = 0; p.actionAge = 0; p.actionHit = false; p.dropTimer = 0; ClearCombo(p);
            p.ruanContactAge = 0;
            p.capturedBy=-1; p.queuedHits=0; p.rollAge=-1; p.shielding=p.recoveryUsed=p.diving=p.ultimateConnected=false;
        }
        public Controls Bot(int i)
        {
            var p = state.players[i];
            if (p.respawning) return default;
            Fighter target = null;
            float nearest = float.MaxValue;
            for (int other = 0; other < state.players.Length; other++)
            {
                if (other == i || state.players[other].stocks <= 0) continue;
                float distance = Mathf.Abs(state.players[other].x - p.x);
                if (distance < nearest) { nearest = distance; target = state.players[other]; }
            }
            if (target == null) return default;
            float tx = state.coreHP > 0 ? state.coreX : target.x;
            float ty = state.coreHP > 0 ? state.coreY : target.y;
            return KainBot(i, tx, ty);
        }
        public void Tick(float dt, Controls a, Controls b) => Tick(dt,new[]{a,b});
        public void Tick(float dt, Controls[] inputs)
        {
            state.coreHitThisTick = false;
            foreach (var p in state.players) p.comboContactMask = p.smashContactAction = 0;
            if (state.phase == 1) { state.countdown -= dt; if (state.countdown <= 0) { state.phase = 2; Event("BRAWL!"); } return; }
            if (state.phase==2 || state.phase==3) AgeRingouts(state.phase==3 ? dt*.32f : dt);
            if (state.phase != 2) return;
            CheckUltimateGrabs();
            if (training) BufferMeleeCombos(inputs,dt);
            if(state.hitStop>0) { state.hitStop=Mathf.Max(0,state.hitStop-dt); return; }
            state.time += dt;
            for (int n = state.pulses.Count - 1; n >= 0; n--) { state.pulses[n].life -= dt; if (state.pulses[n].life <= 0) state.pulses.RemoveAt(n); }
            if (floatingCore) TickCore(dt);
            else if (state.coreHP <= 0) { state.coreTimer -= dt; if (state.coreTimer <= 0) { state.coreHP = 100; Event("CORE ONLINE  /  LAST HIT CLAIMS IT"); } }
            for(int i=0;i<state.players.Length;i++)
                if(state.players[i].stocks>0) Move(i,i<inputs.Length?inputs[i]:default,dt);
            if (state.orinSpells.Count != 0) TickOrinSpells(dt);
            for (int n = state.shots.Count - 1; n >= 0; n--)
            {
                var s = state.shots[n]; float ox = s.x, oy = s.y;
                s.x += s.vx * dt; s.y += s.vy * dt; s.life -= dt;
                for(int victim=0;victim<state.players.Length;victim++)
                {
                    if(victim==s.owner || state.players[victim].stocks<=0) continue;
                    var target=state.players[victim];
                    if(SegmentDistance(target.x,target.y,ox,oy,s.x,s.y)<s.radius+.6f && target.invincible<=0)
                    {
                        Hit(s.owner,victim,s.damage,s.force,s.vx==0?Mathf.Sign(target.x-ox):Mathf.Sign(s.vx));
                        s.life=0;
                        break;
                    }
                }
                if(s.life>0 && state.coreHP>0 && SegmentDistance(state.coreX,state.coreY,ox,oy,s.x,s.y)<s.radius+.65f)
                { CoreHit(s.owner,s.damage,new Vector2(s.vx,s.vy)); s.life=0; }
                if (s.life <= 0) { Flash(s.x, s.y, s.radius + .3f, s.style); state.shots.RemoveAt(n); }
            }
            for (int i = 0; i < state.players.Length; i++)
            {
                var p = state.players[i];
                if(p.stocks<=0) continue;
                if (Mathf.Abs(p.x) > (state.map == InkArenaLayout.MapId ? InkArenaLayout.RingoutX : 13.8f) || p.y < -7.5f || p.y > RingoutTop)
                {
                    float flashEdge = state.map == InkArenaLayout.MapId ? InkArenaLayout.RingoutX : 12;
                    Flash(Mathf.Clamp(p.x, -flashEdge, flashEdge), p.y>RingoutTop ? RingoutTop : Mathf.Clamp(p.y, -6, 8), 2.5f, i);
                    p.stocks--;
                    state.ringouts.Add(new RingoutBurst {x=p.x,y=p.y,eliminatedSeat=p.stocks==0 ? i+1 : 0});
                    Event("P" + (i + 1) + " RING OUT");
                    if(p.stocks>0) Respawn(i);
                    else Eliminate(i);
                }
            }
            int alive=0, survivor=-1;
            for(int i=0;i<state.players.Length;i++) if(state.players[i].stocks>0) { alive++; survivor=i; }
            foreach(var fighter in state.players)
                if(fighter.placement==-1) fighter.placement=alive+1;
            if(alive==1) state.players[survivor].placement=1;
            if(alive<=1) { state.winner=survivor; state.phase=3; Event(survivor<0?"DRAW":"P"+(survivor+1)+" WINS"); }
            // Hits or a ring-out can break the link before the next LAN snapshot.
            CheckUltimateGrabs(alive<=1);
        }
        // Out of the match, after a last ring-out or a LAN leave; the next fighting tick ranks it and checks for a winner.
        public void Eliminate(int i)
        {
            var p = state.players[i];
            // A spectator can disconnect after their placement has already been assigned.
            if (p.placement!=0) return;
            if (p.capturedBy>=0) CancelGrab(p.capturedBy,i);
            if (p.ultimateTarget>=0) CancelGrab(i,p.ultimateTarget);
            p.stocks=0; p.placement=-1; p.ultimate=false; p.action=0; p.capturedBy=-1;
        }

        void CancelGrab(int casterSlot,int targetSlot)
        {
            var caster=state.players[casterSlot];
            var target=state.players[targetSlot];
            // The finisher keeps the target index for rendering, even after the launch.
            if (caster.ultimateTarget!=targetSlot || target.capturedBy!=casterSlot) return;
            target.capturedBy=-1;
            if (IsCastingUltimate(caster))
            {
                if (caster.job is 0 or VesperJob) caster.invincible=0;
                ClearGrabAction(caster,caster.action);
            }
        }
        static float SegmentDistance(float x, float y, float ax, float ay, float bx, float by)
        {
            var a = new Vector2(ax, ay); var b = new Vector2(bx, by); var p = new Vector2(x, y);
            var v = b - a; float t = v.sqrMagnitude < .0001f ? 0 : Mathf.Clamp01(Vector2.Dot(p - a, v) / v.sqrMagnitude);
            return Vector2.Distance(p, a + t * v);
        }
        void Move(int i, Controls c, float dt)
        {
            var p = state.players[i];
            if (p.respawning)
            {
                p.invincible = Mathf.Max(0, p.invincible - dt);
                float progress = Mathf.Clamp01((RespawnDuration - p.invincible) / 1.5f);
                p.y = Mathf.Lerp(8.5f, 4.5f, progress * progress * (3 - 2 * progress));
                p.vx = p.vy = 0; p.grounded = p.invincible > 0; p.previous = c.buttons;
                if (p.invincible <= 0) p.respawning = false;
                return;
            }
            if (p.job == VesperJob || p.job == OrinJob || p.job == RuanJob || p.job == TaekJob) { MoveTrainingFighter(i, c, dt); return; }
            MoveKain(i, c, dt);
        }
        void ApplyGravity(Fighter p,float dt)
        {
            float bottom = p.y - .65f;
            p.vy -= 28 * dt; p.x += p.vx * dt; p.y += p.vy * dt; p.grounded = false;
            foreach (var platform in Platforms(state.map, state.time))
            {
                if (p.dropTimer>0 && platform.y>-1.9f) continue;
                if (p.vy <= 0 && bottom >= platform.y - .15f && p.y - .65f <= platform.y && Mathf.Abs(p.x - platform.x) < platform.w / 2 + .25f)
                { p.y = platform.y + .65f; p.vy = 0; p.grounded = true; p.jumps = 0; break; }
            }
        }
        static void BeginWarrior(Fighter p, int action)
        {
            ClearCombo(p);
            p.action = action; p.actionAge = 0; p.actionHit = false; p.animation = .5f;
            p.ruanContactAge = 0;
            p.vx = action == DodgeAction ? p.face * 22 : 0;
        }
        void Melee(int i, float range, float damage, float force)
        {
            var p = state.players[i];
            if (p.job != RuanJob) Flash(p.x + p.face * range * .55f, p.y, range * .7f, p.job + 2);
            for(int victim=0;victim<state.players.Length;victim++)
            {
                if(victim==i) continue;
                var t=state.players[victim];
                if((t.x-p.x)*p.face>=-.4f && Mathf.Abs(t.x-p.x)<range && Mathf.Abs(t.y-p.y)<MeleeHeight) Hit(i,victim,damage,force,p.face);
            }
            if (state.coreHP > 0 && (state.coreX-p.x) * p.face >= -.4f && Mathf.Abs(state.coreX-p.x) < range + .3f && Mathf.Abs(p.y - state.coreY) < 1.6f) CoreHit(i, damage, new Vector2(p.face,.15f));
        }
        void Area(int i, float x, float y, float r, float damage, float force)
        {
            Flash(x, y, r, state.players[i].job + 2);
            for(int victim=0;victim<state.players.Length;victim++)
            {
                if(victim==i) continue;
                var t=state.players[victim];
                if(Vector2.Distance(new Vector2(t.x,t.y),new Vector2(x,y))<r+.5f) Hit(i,victim,damage,force,t.x>=x?1:-1);
            }
            if (state.coreHP > 0 && Vector2.Distance(new Vector2(state.coreX, state.coreY), new Vector2(x, y)) < r + .5f) CoreHit(i, damage, new Vector2(state.coreX-x,state.coreY-y));
        }
        void Projectile(int owner, float x, float y, float vx, float vy, float radius, float damage, float force, int style)
        { state.shots.Add(new Shot { owner = owner, x = x, y = y, vx = vx, vy = vy, radius = radius, damage = damage, force = force, style = style, life = 2.4f }); }
        // Protection follows the current move, not core ownership or a successful grab.
        public static bool IsCastingUltimate(Fighter p) =>
            p.job==0 && p.action==UltimateAction ||
            p.job==VesperJob && p.action==CrossSealAction ||
            p.job==OrinJob && p.action==GravityWellAction ||
            p.job==RuanJob && p.action==RuanStompAction ||
            p.job==TaekJob && p.action==TaekDragonAction;

        static bool CanGrab(Fighter target) =>
            target.stocks>0 && !target.respawning && target.invincible<=0 &&
            target.capturedBy<0 && !IsCastingUltimate(target);

        static void RecordContact(Fighter source, int spellStep)
        {
            // A spell can land during a later cast. Collapse simultaneous hits from the same
            // strike, but keep different steps and successive lance contacts independent.
            bool combo = source.action == SlashAction || IsMeleeCombo(source);
            int step = spellStep != 0 ? spellStep : combo ? source.comboStep : 0;
            if (step > 0) source.comboContactMask |= 1 << (step - 1);
            else if (source.action is RushAction or UpSmashAction or DownSmashAction)
                source.smashContactAction = source.action;
        }

        void Hit(int owner, int victim, float damage, float force, float direction, bool linkingSpell = false, int spellStep = 0)
        {
            var p = state.players[victim]; if (p.stocks<=0 || p.invincible > 0 || p.respawning || p.capturedBy>=0) return;
            if(p.shielding && (state.players[owner].x-p.x)*p.face>=0)
            { p.vx=direction*2; Flash(p.x,p.y,.6f,victim); state.hitStop=.025f; return; }
            p.damage += damage;
            var attacking = state.players[owner];
            RecordContact(attacking, spellStep);
            // Super armor keeps the caster's motion and captive while preserving damage and hit feedback.
            if (!IsCastingUltimate(p))
            {
                bool linking = linkingSpell ||
                    attacking.action == SlashAction && attacking.comboStep < 4
                    || IsMeleeCombo(attacking) && attacking.comboStep < 4;
                var launch = TrainingLaunch(p.damage, force, direction, linking);
                p.vx = launch.x; p.vy = launch.y;
                p.stun = linking ? .30f : Mathf.Clamp(.14f + Mathf.Abs(p.vx) * .018f, .18f, .85f);
                p.action = 0; p.actionAge = 0; p.animation = 0; ClearCombo(p); p.queuedHits=0; p.shielding=false; p.rollAge=-1; p.diving=false;
            }
            // Each missile expires on contact. Paired orbs and successive lances may land together.
            p.invincible = linkingSpell ? 0 : .12f;
            // Store the impact before knockback moves the target away from the strike.
            if (attacking.job is RuanJob or TaekJob)
            {
                if (attacking.action!=RuanStompAction && attacking.action!=TaekDragonAction)
                    RecordMeleeContact(attacking,p.x,p.y);
            }
            else if (attacking.job != OrinJob) Flash(p.x,p.y,.9f,owner);
            state.eventId++;
        }
        void CoreHit(int i, float damage, Vector2 direction)
        {
            if (state.coreHP<=0) return;
            var attacker=state.players[i];
            if (damage > 0) state.coreHitThisTick = true;
            if ((attacker.job==RuanJob || attacker.job==TaekJob) && attacker.ruanContactAge==0)
                RecordMeleeContact(attacker,state.coreX,state.coreY);
            state.coreHP = Mathf.Max(0, state.coreHP - damage); Flash(state.coreX, state.coreY, .9f, 4);
            if (floatingCore)
            {
                var push=Vector2.ClampMagnitude(new Vector2(state.coreVX,state.coreVY)+direction.normalized*2.8f,5);
                state.coreVX=push.x; state.coreVY=push.y; state.coreHitFlash=.16f;
                if(state.coreHP==0) { state.coreOwner=i; state.coreBurst=.65f; }
            }
            if (state.coreHP == 0) { state.players[i].ultimate = true; state.coreTimer = 22; Event("P" + (i + 1) + " CLAIMED THE CORE  /  PRESS I"); }
        }
        void Flash(float x, float y, float r, int style)
        { if (state.pulses.Count < 50) state.pulses.Add(new Pulse { x = x, y = y, radius = r, life = .3f, style = style }); }
    }
}
