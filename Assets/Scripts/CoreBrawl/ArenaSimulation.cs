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
        public static readonly string[] Names = { "WARRIOR", "NINJA", "MAGE", "GUNNER" };
        public static readonly string[] MapNames = { "SKYLINE", "DRIFT STATION", "FRACTURE" };
        public MatchState state = new MatchState();
        public float RingoutTop => state.map == InkArenaLayout.MapId ? InkArenaLayout.RingoutTop : 11f;
        public bool training, kainCombat;
        // LAN owners integrate ordinary locomotion; combat and forced movement stay on the host.
        public bool[] ownerMovement;
        public const int SlashAction = 1, RushAction = 2, DodgeAction = 3, UltimateAction = 4, UpSmashAction = 5, DownSmashAction = 6;
        public const float SlashImpact = .24f, RushImpact = .20f, UltimateImpact = .24f;
        public const float SlashRange = 2.1f, RushRange = 3.4f, MeleeHeight = 1.5f;
        public static float SlashContact(Fighter p) => p.comboStep==2 ? .16f : p.comboStep==3 ? .20f : SlashImpact;
        public static float SlashDuration(Fighter p) => p.comboStep==2 ? .42f : p.comboStep==3 ? .55f : .5f;
        public static float SlashFrameTime(Fighter p) => p.actionAge<SlashContact(p)
            ? p.actionAge/SlashContact(p)*SlashImpact
            : SlashImpact+(p.actionAge-SlashContact(p))/(SlashDuration(p)-SlashContact(p))*(.5f-SlashImpact);
        static void ClearCombo(Fighter p) { p.comboStep=0; p.comboWindow=0; p.comboQueued=false; }
        static readonly float[] Speeds = { 6.7f, 8.9f, 6.1f, 7.2f };

        public static List<Platform> Platforms(int map, float time)
        {
            if (map == VesperLabMap) return new List<Platform> { new Platform(0,-2,12), new Platform(0,-.6f,4) };
            if (map == InkArenaLayout.MapId) return InkArenaLayout.Platforms();
            var p = new List<Platform> { new Platform(0, -2, map == 2 ? 11 : 15) };
            if (map == 0) { p.Add(new Platform(-4.8f, .5f, 4)); p.Add(new Platform(4.8f, .5f, 4)); p.Add(new Platform(0, 3, 3.5f)); }
            if (map == 1) { p.Add(new Platform(Mathf.Sin(time * .65f) * 5, .7f, 4)); p.Add(new Platform(-6, 2.5f + Mathf.Sin(time) * 1.2f, 3)); p.Add(new Platform(6, 2.5f - Mathf.Sin(time) * 1.2f, 3)); }
            if (map == 2)
            {
                float cycle = time % 8;
                if (cycle < 6) { p.Add(new Platform(-6.5f, .4f, 4, true, cycle > 4.5f)); p.Add(new Platform(6.5f, .4f, 4, true, cycle > 4.5f)); }
                p.Add(new Platform(0, 2, 3));
            }
            return p;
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
            var p = state.players[i]; var e = state.players[1 - i];
            if(p.respawning) return default;
            float tx = state.coreHP > 0 ? state.coreX : e.x;
            float ty = state.coreHP > 0 ? state.coreY : e.y;
            if (p.job == 0) return kainCombat ? KainBot(i,tx,ty) : WarriorBot(i, tx, ty);
            float dx = tx - p.x;
            int buttons = 0;
            float range = p.job >= 2 ? 4 : 1.2f;
            float move = Mathf.Abs(dx) > range ? Mathf.Sign(dx) : 0;
            if (p.x > 7) move = -1; if (p.x < -7) move = 1;
            // Pulse jump to allow both grounded jumps and airborne recovery.
            if ((ty > p.y + 1 || p.y < -2.5f || Mathf.Abs(p.x) > 7) && ((int)(state.time * 4) % 3 == 0)) buttons |= Jump;
            if (Mathf.Abs(dx) < (p.job >= 2 ? 11 : 2.5f)) buttons |= Attack;
            if (Mathf.Abs(dx) < 5) buttons |= Special;
            if (p.ultimate && Mathf.Abs(dx) < 7) buttons |= Ultimate;
            if (move != 0 && p.stun <= 0) p.face = dx < 0 ? -1 : 1;
            return new Controls(move, buttons);
        }
        Controls WarriorBot(int i, float tx, float ty)
        {
            var p = state.players[i]; var target = state.players[1-i];
            // Never turn during an active attack: the drawn blade and hit direction stay together.
            if (p.stun > 0) return default;
            if (p.action != 0)
            {
                bool chain=p.action==SlashAction && p.comboStep<3 && p.actionAge>.12f && !p.comboQueued
                    && (tx-p.x)*p.face>=0 && Mathf.Abs(tx-p.x)<SlashRange-.15f && Mathf.Abs(ty-p.y)<1.1f;
                return new Controls(0,chain ? Attack : 0);
            }
            float dx = tx-p.x, dy = ty-p.y, distance = Mathf.Abs(dx);
            float edge = Platforms(state.map,state.time)[0].w*.5f-.35f;
            float move = distance>1.15f ? Mathf.Sign(dx) : 0;
            int buttons = 0;
            bool recovering = Mathf.Abs(p.x)>edge || p.y<-2.5f;
            if (recovering) move = -Mathf.Sign(p.x);
            if (distance>.05f) p.face = dx<0 ? -1 : 1;
            if ((dy>1 || recovering) && ((int)(state.time*4)%3==0)) buttons |= Jump;
            if (recovering) return new Controls(move,buttons);
            bool core = state.coreHP>0;
            float predictedDx = dx + (core ? 0 : Mathf.Clamp(target.vx,-9,9)*SlashImpact);
            float predictedDy = dy + (core || target.grounded ? 0 : target.vy*SlashImpact-14*SlashImpact*SlashImpact);
            bool level = Mathf.Abs(dy)<1.1f && Mathf.Abs(predictedDy)<MeleeHeight-.15f;
            // Keep a margin inside the true hit volume; otherwise keep approaching.
            if (level && distance<SlashRange-.3f && Mathf.Abs(predictedDx)<SlashRange-.1f && p.attackCD<=0)
                buttons |= Attack;
            else if (level && p.grounded && distance>SlashRange && distance<4.4f && p.specialCD<=0
                && Mathf.Abs(p.x+p.face*3.5f)<edge && Mathf.Abs(predictedDx-p.face*1.6f)<RushRange-.2f)
                buttons |= Special;
            if (p.ultimate && level && distance>2.5f && distance<10) buttons |= Ultimate;
            return new Controls(move,buttons);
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
                    state.ringouts.Add(new RingoutBurst {x=p.x,y=p.y});
                    p.stocks--;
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
            p.stocks=0; p.placement=-1; p.ultimate=false; p.action=0; p.capturedBy=-1;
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
            if(kainCombat && p.job==0 && !p.respawning) { MoveKain(i,c,dt); return; }
            if(p.respawning)
            {
                p.invincible=Mathf.Max(0,p.invincible-dt);
                float progress=Mathf.Clamp01((RespawnDuration-p.invincible)/1.5f);
                p.y=Mathf.Lerp(8.5f,4.5f,progress*progress*(3-2*progress));
                p.vx=p.vy=0; p.grounded=p.invincible>0; p.previous=c.buttons;
                if(p.invincible<=0) p.respawning=false;
                return;
            }
            if (training && (p.job == VesperJob || p.job == OrinJob || p.job == RuanJob || p.job == TaekJob)) { MoveTrainingFighter(i,c,dt); return; }
            p.attackCD -= dt; p.specialCD -= dt; p.dashCD -= dt; p.invincible -= dt; p.stun -= dt; p.animation -= dt; p.dropTimer = Mathf.Max(0,p.dropTimer-dt);
            int pressed = c.buttons & ~p.previous; p.previous = c.buttons;
            if (p.action==0 && p.comboWindow>0)
            { p.comboWindow=Mathf.Max(0,p.comboWindow-dt); if(p.comboWindow<=0) ClearCombo(p); }
            if (p.action==SlashAction && p.comboStep<3 && p.actionAge>=.06f && (pressed&Attack)!=0) p.comboQueued=true;
            if (p.job == 0 && p.action != 0) AdvanceWarrior(i, dt);
            if (p.stun <= 0 && p.action == 0)
            {
                p.vx = Mathf.MoveTowards(p.vx, c.move * Speeds[p.job], dt * (p.grounded ? 55 : 22));
                if (c.move != 0) p.face = c.move > 0 ? 1 : -1;
                if ((pressed & Drop) != 0 && p.grounded && p.y-.65f>-1.9f)
                { p.dropTimer=.23f; p.y-=.2f; p.vy=-2; p.grounded=false; p.jumps=1; }
                if ((pressed & Jump) != 0 && p.jumps < 2) { p.vy = 11.8f; p.jumps++; p.grounded = false; }
                if (p.job == 0)
                {
                    // One action per tick. Ultimate/special take priority over a held basic attack.
                    if ((pressed & Ultimate) != 0 && p.ultimate) { p.ultimate = false; BeginWarrior(p, UltimateAction); p.invincible = .6f; }
                    else if ((c.buttons & Dash) != 0 && p.dashCD <= 0) { BeginWarrior(p, DodgeAction); p.dashCD = 1.2f; p.invincible = .18f; p.vy = Mathf.Max(0, p.vy); }
                    else if ((c.buttons & Special) != 0 && p.specialCD <= 0) { BeginWarrior(p, RushAction); p.specialCD = 3.5f; }
                    else if ((pressed & Attack) != 0 && p.attackCD <= 0) BeginSlash(p, p.comboWindow>0 ? p.comboStep+1 : 1);
                }
                else
                {
                    if ((c.buttons & Dash) != 0 && p.dashCD <= 0) { p.vx = p.face * 22; p.vy = Mathf.Max(0, p.vy); p.invincible = .18f; p.stun = .15f; p.dashCD = 1.2f; Flash(p.x, p.y, 1, i); }
                    if ((c.buttons & Attack) != 0 && p.attackCD <= 0) AttackWith(i, false);
                    if ((c.buttons & Special) != 0 && p.specialCD <= 0) AttackWith(i, true);
                    if ((pressed & Ultimate) != 0 && p.ultimate) UltimateWith(i);
                }
            }
            ApplyGravity(p,dt);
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
        static void BeginSlash(Fighter p, int step)
        {
            p.comboStep=Mathf.Clamp(step,1,3); p.comboQueued=false; p.comboWindow=0;
            p.action=SlashAction; p.actionAge=0; p.actionHit=false;
            p.animation=p.attackCD=SlashDuration(p); p.vx=0;
        }
        void AdvanceWarrior(int i, float dt)
        {
            var p = state.players[i]; p.actionAge += dt;
            float duration = p.action == DodgeAction ? .18f : p.action == UltimateAction ? .6f : p.action==SlashAction ? SlashDuration(p) : .5f;
            if (p.action == RushAction) p.vx = p.actionAge >= .12f && p.actionAge < .30f ? p.face * 19 : 0;
            if (p.action == SlashAction || p.action == UltimateAction) p.vx = Mathf.MoveTowards(p.vx, 0, dt * 55);
            if(p.action==SlashAction && p.comboStep>1 && p.grounded && p.actionAge<.12f) p.vx=p.face*3.5f;
            float impact = p.action == RushAction ? RushImpact : p.action==SlashAction ? SlashContact(p) : UltimateImpact;
            if (!p.actionHit && p.action != DodgeAction && p.actionAge >= impact)
            {
                p.actionHit = true;
                if (p.action == UltimateAction)
                {
                    Projectile(i, p.x + p.face, p.y, p.face * 19, 0, 1.1f, 42, 17, 0);
                    Event("WARRIOR / CORE BREAKER");
                }
                else Melee(i, p.action == RushAction ? RushRange : SlashRange, p.action == RushAction ? 22 : p.comboStep==3 ? 18 : 13, p.action == RushAction ? 11 : p.comboStep==3 ? 10 : 8);
            }
            if(p.action==SlashAction && p.comboQueued && p.actionHit && p.actionAge>=(p.comboStep==1 ? .32f : .28f))
            { BeginSlash(p,p.comboStep+1); return; }
            if (p.actionAge >= duration)
            {
                if(p.action==SlashAction)
                {
                    if(p.comboStep<3) p.comboWindow=.22f;
                    else { ClearCombo(p); p.attackCD=.18f; }
                }
                p.action = 0; p.actionAge = 0; p.vx *= .3f;
            }
        }
        void AttackWith(int i, bool special)
        {
            var p = state.players[i]; p.animation = .2f;
            if (special) p.specialCD = p.job == 1 ? 2.4f : 3.5f;
            else p.attackCD = new[] { .45f, .22f, .52f, .2f }[p.job];
            switch (p.job)
            {
                case 0:
                    if (special) { p.vx = p.face * 19; p.stun = .16f; }
                    Melee(i, special ? 3.4f : 2.1f, special ? 22 : 13, special ? 11 : 8); break;
                case 1:
                    if (special) { p.x += p.face * 2.7f; p.invincible = .2f; }
                    Melee(i, special ? 3.2f : 1.7f, special ? 15 : 7, special ? 8 : 5.5f); break;
                case 2:
                    if (special) Area(i, p.x + p.face * 2.2f, p.y, 3, 22, 9);
                    else Projectile(i, p.x + p.face * .7f, p.y, p.face * 12, 0, .32f, 11, 6, 2); break;
                case 3:
                    if (special) for (int k = -1; k <= 1; k++) Projectile(i, p.x + p.face * .7f, p.y, p.face * 17, k * 4, .2f, 9, 7, 3);
                    else Projectile(i, p.x + p.face * .7f, p.y, p.face * 22, 0, .12f, 5, 4.5f, 3); break;
            }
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
        void UltimateWith(int i)
        {
            var p = state.players[i]; var target = state.players[1 - i]; p.ultimate = false;
            p.invincible = .6f; Event(Names[p.job] + "  /  ULTIMATE");
            if (p.job == 0) { Projectile(i, p.x + p.face, p.y, p.face * 19, 0, 1.5f, 42, 17, 0); }
            if (p.job == 1) { p.x = target.x - target.face; p.y = target.y; Area(i, target.x, target.y, 2.8f, 38, 16); }
            if (p.job == 2) { for (int k = -1; k <= 1; k++) Projectile(i, target.x + k * 2.2f, 8 + Mathf.Abs(k), 0, -14, .9f, 32, 14, 2); }
            if (p.job == 3) { for (int k = -2; k <= 2; k++) Projectile(i, target.x + k * 1.8f, 8 + Mathf.Abs(k), 0, -17, .55f, 23, 12, 3); }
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
                bool linking = training && (linkingSpell ||
                    attacking.action == SlashAction && attacking.comboStep < (kainCombat || attacking.job == VesperJob ? 4 : 3)
                    || IsMeleeCombo(attacking) && attacking.comboStep < 4);
                if (training)
                {
                    var launch=TrainingLaunch(p.damage,force,direction,linking);
                    p.vx=launch.x; p.vy=launch.y;
                }
                else
                {
                    float power = force * (1 + p.damage / 65);
                    p.vx = (direction == 0 ? 1 : direction) * power; p.vy = power * .62f + 3;
                }
                p.stun = linking ? .30f : training ? Mathf.Clamp(.14f+Mathf.Abs(p.vx)*.018f,.18f,.85f)
                    : Mathf.Min(.65f, .14f + p.damage / 450);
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
