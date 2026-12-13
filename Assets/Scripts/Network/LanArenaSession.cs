using System.Collections.Generic;
using UnityEngine;

namespace CoreBrawl
{
    // Owners advance free movement; the host advances attacks, forced movement, core and stocks.
    public sealed class LanArenaSession : MonoBehaviour
    {
        const int heldMask=ArenaSimulation.Drop|ArenaSimulation.Shield;
        const int pressedMask=ArenaSimulation.Jump|ArenaSimulation.Attack|ArenaSimulation.Special|ArenaSimulation.Dash|ArenaSimulation.Ultimate|ArenaSimulation.UpSmash|ArenaSimulation.DownSmash;
        public ArenaSimulation Simulation { get; private set; }
        public int LocalSlot => lobby.LocalSlot;
        public bool IsHost => lobby.IsServer;
        LobbyManager lobby;
        TrainingRoom view;
        readonly FighterSfx fighterSfx = new FighterSfx();
        readonly HashSet<ulong> loaded=new HashSet<ulong>();
        readonly Controls[] inputs=new Controls[4];
        readonly float[] receivedAt=new float[4];
        readonly Vector2[] from=new Vector2[4], to=new Vector2[4];
        float snapshotAt;
        bool hasSnapshot;
        float snapshotClock, loadAge;
        bool active;
        int sequence;
        readonly int[] receivedSequence=new int[4];
        readonly bool[] movable=new bool[4];

        public void Initialize(LobbyManager owner) { lobby=owner; Application.runInBackground=true; }
        // Lobby IDs follow the card order, while the combat roster has its own IDs.
        public static int FighterJob(int jobId) => jobId switch
        {
            LobbyRules.Vesper => ArenaSimulation.VesperJob,
            LobbyRules.Orin => ArenaSimulation.OrinJob,
            LobbyRules.Ruan => ArenaSimulation.RuanJob,
            LobbyRules.Taek => ArenaSimulation.TaekJob,
            _ => 0
        };
        public void Open()
        {
            if(active) return;
            active=true; sequence=0; System.Array.Clear(receivedSequence,0,4); System.Array.Clear(movable,0,4); hasSnapshot=false; loaded.Clear(); loadAge=snapshotClock=0;
            System.Array.Clear(inputs,0,inputs.Length);
            Simulation=new ArenaSimulation {training=true,kainCombat=true,floatingCore=true,ownerMovement=IsHost?new bool[4]:null};
            Simulation.state.map=InkArenaLayout.MapId;
            Simulation.StartMatch(4);
            foreach(var fighter in Simulation.state.players) fighter.stocks=0;
            foreach(var seat in lobby.Slots)
            {
                var fighter=Simulation.state.players[seat.Slot];
                fighter.stocks=3;
                fighter.job=FighterJob(seat.JobId);
            }
            fighterSfx.Reset(Simulation.state);
            view=TrainingRoom.OpenNetwork(this);
            lobby.ArenaLoadedRpc();
        }
        public void Close()
        {
            active=false;
            if(view!=null) { view.Close(); view=null; }
            loaded.Clear();
        }
        void OnDestroy() { Close(); }
        public void MarkLoaded(ulong client)
        { if(IsHost && lobby.FindSlot(client)>=0) loaded.Add(client); }
        public static Controls Sanitize(float move,int pressed,int held)
        { return new Controls(float.IsNaN(move)||float.IsInfinity(move)?0:Mathf.Clamp(move,-1,1),(pressed&pressedMask)|(held&heldMask)); }
        public static Controls RemainingInput(Controls input,Fighter fighter,bool wasFrozen)
        {
            if(!wasFrozen) return new Controls(input.move,input.buttons&heldMask);
            // BufferMeleeCombos reads attack edges even on frozen ticks. Do not replay a queued tap.
            if(ArenaSimulation.IsMeleeCombo(fighter))
                input.buttons&=~ArenaSimulation.Attack;
            return input;
        }
        public void ReceiveInput(ulong client,float move,int pressed,int held,string motionJson)
        {
            int slot=lobby.FindSlot(client);
            if(!IsHost || !active || slot<0 || Simulation.state.phase!=2) return;
            if(slot!=LocalSlot && !string.IsNullOrEmpty(motionJson) && motionJson.Length<1024)
            {
                OwnerMotion motion;
                try { motion=JsonUtility.FromJson<OwnerMotion>(motionJson); } catch(System.ArgumentException) { return; }
                if(motion!=null && motion.sequence>receivedSequence[slot])
                {
                    receivedSequence[slot]=motion.sequence;
                    var p=Simulation.state.players[slot];
                    if(OwnerMotion.CanMove(Simulation.state,slot) && motion.epoch==p.motionEpoch)
                    {
                        if(motion.Valid(p,Time.unscaledTime-receivedAt[slot])) motion.Apply(p);
                        else p.motionEpoch++;
                    }
                }
            }
            var input=Sanitize(move,pressed,held);
            inputs[slot]=new Controls(input.move,(inputs[slot].buttons&pressedMask)|input.buttons);
            receivedAt[slot]=Time.unscaledTime;
        }
        public void Submit(Controls input)
        {
            if(!active || LocalSlot<0) return;
            string motion="";
            if(!IsHost && hasSnapshot && OwnerMotion.CanMove(Simulation.state,LocalSlot))
            {
                Simulation.StepOwnerMovement(LocalSlot,input,Time.fixedDeltaTime);
                motion=JsonUtility.ToJson(OwnerMotion.Capture(Simulation.state.players[LocalSlot],++sequence));
            }
            lobby.ArenaInputRpc(input.move,input.buttons&pressedMask,input.buttons&heldMask,motion);
        }
        public void ReceiveSnapshot(string json)
        {
            if(IsHost || !active) return;
            var next=JsonUtility.FromJson<MatchState>(json);
            for(int i=0;i<4;i++)
            {
                var previous=Simulation.state.players[i]; var current=next.players[i];
                bool preserved=i==LocalSlot && hasSnapshot && OwnerMotion.Preserve(Simulation.state,next,i);
                to[i]=new Vector2(current.x,current.y);
                from[i]=i!=LocalSlot && !preserved && hasSnapshot && previous.stocks==current.stocks && previous.respawning==current.respawning
                    ?new Vector2(previous.x,previous.y):to[i];
            }
            Simulation.state=next; snapshotAt=Time.unscaledTime; hasSnapshot=true;
            view.PlayBattleSounds(next.fighterSounds);
        }
        public void Interpolate()
        {
            if(IsHost || !hasSnapshot) return;
            float t=Mathf.Clamp01((Time.unscaledTime-snapshotAt)*30);
            for(int i=0;i<4;i++)
            {
                if(i==LocalSlot && OwnerMotion.CanMove(Simulation.state,i)) continue;
                var position=Vector2.Lerp(from[i],to[i],t);
                Simulation.state.players[i].x=position.x; Simulation.state.players[i].y=position.y;
            }
        }
        public void ReturnToLobby() { lobby.RequestLobbyRpc(); }
        void FixedUpdate()
        {
            if(!active || !IsHost) return;
            if(loaded.Count<lobby.Slots.Count)
            {
                loadAge+=Time.fixedDeltaTime;
                if(loadAge>15) lobby.EndArena();
                return;
            }
            bool wasFrozen=Simulation.state.hitStop>0;
            for(int i=0;i<4;i++)
            {
                if(Time.unscaledTime-receivedAt[i]>.3f) inputs[i]=default;
                // Edge buttons are events, not held keys; consecutive taps may arrive on adjacent ticks.
                Simulation.state.players[i].previous&=heldMask;
                Simulation.ownerMovement[i]=i!=LocalSlot && Time.unscaledTime-receivedAt[i]<=.3f;
                if(movable[i]!=OwnerMotion.CanMove(Simulation.state,i))
                { Simulation.state.players[i].motionEpoch++; movable[i]=OwnerMotion.CanMove(Simulation.state,i); }
            }
            bool wasFighting = Simulation.state.phase == 2;
            Simulation.Tick(Time.fixedDeltaTime,inputs);
            // A move can start and be interrupted between two 30 Hz snapshots.
            fighterSfx.Observe(Simulation.state, Simulation.state.fighterSounds);
            for(int i=0;i<4;i++)
                if(movable[i]!=OwnerMotion.CanMove(Simulation.state,i))
                { Simulation.state.players[i].motionEpoch++; movable[i]=OwnerMotion.CanMove(Simulation.state,i); }
            for(int i=0;i<4;i++) inputs[i]=RemainingInput(inputs[i],Simulation.state.players[i],wasFrozen);
            snapshotClock+=Time.fixedDeltaTime;
            // Flush the last hit and ring-out before the host starts victory music in Update.
            if(snapshotClock>=1f/30 || (wasFighting && Simulation.state.phase==3))
            {
                snapshotClock=0;
                lobby.ArenaSnapshotRpc(JsonUtility.ToJson(Simulation.state));
                view.PlayBattleSounds(Simulation.state.fighterSounds);
                Simulation.state.fighterSounds.Clear();
            }
        }
    }
}
