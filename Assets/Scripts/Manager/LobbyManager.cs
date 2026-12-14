using System;
using System.Collections.Generic;
using Unity.Netcode;

namespace CoreBrawl
{
    public struct LobbySlot : INetworkSerializable, IEquatable<LobbySlot>
    {
        public int Slot;          // 0 = host, P1~P4 = Slot + 1. Slots can have gaps after someone leaves
        public ulong ClientId;
        public int JobId;
        public bool Ready;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Slot);
            serializer.SerializeValue(ref ClientId);
            serializer.SerializeValue(ref JobId);
            serializer.SerializeValue(ref Ready);
        }

        public bool Equals(LobbySlot other) =>
            Slot == other.Slot && ClientId == other.ClientId && JobId == other.JobId && Ready == other.Ready;
    }

    // Placed in the Lobby scene. The host runs LobbyRules and publishes the result; screens subscribe to Slots.OnListChanged.
    public sealed class LobbyManager : NetworkBehaviour
    {
        public static LobbyManager Instance { get; private set; }

        // Seated players in slot order. Read LobbySlot.Slot for the slot; the list index skips empty slots.
        public NetworkList<LobbySlot> Slots { get; private set; }

        readonly LobbyRules rules = new LobbyRules();
        readonly ulong[] clients = new ulong[ConnectionRules.MaxPlayers];
        readonly Dictionary<ulong, int> clientSlots = new Dictionary<ulong, int>(ConnectionRules.MaxPlayers);
        readonly bool[] slotFilled = new bool[ConnectionRules.MaxPlayers];
        readonly LobbySlot[] seatsBySlot = new LobbySlot[ConnectionRules.MaxPlayers];
        int localSlot = -1;
        NetworkManager network;
        bool starting;
        public readonly NetworkVariable<bool> MatchRunning = new NetworkVariable<bool>();
        public LanArenaSession Arena { get; private set; }
        public bool CanStart => IsServer && !starting && rules.AllReady;
        public int LocalSlot => localSlot;
        public int FindSlot(ulong id) => clientSlots.TryGetValue(id, out int slot) ? slot : -1;
        public bool HasSlot(int slot) => slot >= 0 && slot < slotFilled.Length && slotFilled[slot];
        public bool TryGetSlot(int slot, out LobbySlot seat)
        {
            if (HasSlot(slot)) { seat = seatsBySlot[slot]; return true; }
            seat = default;
            return false;
        }

        // A NetworkList created in OnNetworkSpawn would not synchronize.
        void Awake()
        {
            Instance = this;
            Slots = new NetworkList<LobbySlot>();
        }

        public override void OnDestroy()
        {
            if (Instance == this) Instance = null;
            base.OnDestroy();
        }

        public override void OnNetworkSpawn()
        {
            Slots.OnListChanged += OnSlotsChanged;
            RebuildSlotCache();
            Arena = gameObject.AddComponent<LanArenaSession>();
            Arena.Initialize(this);
            MatchRunning.OnValueChanged += OnMatchChanged;
            if (MatchRunning.Value) Arena.Open();
            if (!IsServer) return;
            network = NetworkManager;
            foreach (ulong clientId in network.ConnectedClientsIds) Join(clientId);
            network.OnClientConnectedCallback += OnConnected;
            network.OnClientDisconnectCallback += OnDisconnected;
            Publish();
        }

        public override void OnNetworkDespawn()
        {
            Slots.OnListChanged -= OnSlotsChanged;
            MatchRunning.OnValueChanged -= OnMatchChanged;
            if (Arena != null) Destroy(Arena);
            ClearSlotCache();
            if (network == null) return;
            network.OnClientConnectedCallback -= OnConnected;
            network.OnClientDisconnectCallback -= OnDisconnected;
            network = null;
        }

        void OnSlotsChanged(NetworkListEvent<LobbySlot> _) => RebuildSlotCache();

        void ClearSlotCache()
        {
            clientSlots.Clear();
            Array.Clear(slotFilled, 0, slotFilled.Length);
            Array.Clear(seatsBySlot, 0, seatsBySlot.Length);
            localSlot = -1;
        }

        void RebuildSlotCache()
        {
            ClearSlotCache();
            if (Slots == null) return;
            ulong localId = NetworkManager != null ? NetworkManager.LocalClientId : ulong.MaxValue;
            foreach (var seat in Slots)
            {
                if (seat.Slot < 0 || seat.Slot >= ConnectionRules.MaxPlayers) continue;
                clientSlots[seat.ClientId] = seat.Slot;
                slotFilled[seat.Slot] = true;
                seatsBySlot[seat.Slot] = seat;
                if (seat.ClientId == localId) localSlot = seat.Slot;
            }
        }

        [Rpc(SendTo.Server)]
        public void RequestJobRpc(int jobId, RpcParams rpcParams = default)
        {
            if (!starting && rules.SetJob(SlotOf(rpcParams.Receive.SenderClientId), jobId)) Publish();
        }

        [Rpc(SendTo.Server)]
        public void RequestReadyRpc(bool ready, RpcParams rpcParams = default)
        {
            if (starting || !rules.SetReady(SlotOf(rpcParams.Receive.SenderClientId), ready)) return;
            Publish();
        }

        void OnMatchChanged(bool before, bool running) { if (running) Arena.Open(); else Arena.Close(); }

        [Rpc(SendTo.Server)]
        public void RequestSelectFighterRpc(int job, bool selected, RpcParams rpcParams = default)
        {
            int slot = SlotOf(rpcParams.Receive.SenderClientId);
            if (starting || !rules.SetJob(slot, job)) return;
            rules.SetReady(slot, selected); Publish();
        }

        [Rpc(SendTo.Server)]
        public void RequestStartRpc(RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != NetworkManager.ServerClientId || !CanStart) return;
            starting = true;
            ConnectionManager.Instance.MatchInProgress = true;
            MatchRunning.Value = true;
        }
        [Rpc(SendTo.Server)]
        public void ArenaLoadedRpc(RpcParams rpcParams = default) { if (starting) Arena.MarkLoaded(rpcParams.Receive.SenderClientId); }
        [Rpc(SendTo.Server)]
        public void ArenaInputRpc(float move, int pressed, int held, string motionJson, RpcParams rpcParams = default)
        { if (starting) Arena.ReceiveInput(rpcParams.Receive.SenderClientId, move, pressed, held, motionJson); }
        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server)]
        public void ArenaSnapshotRpc(byte[] snapshot) { if (Arena != null && MatchRunning.Value) Arena.ReceiveSnapshot(snapshot); }
        [Rpc(SendTo.Server)]
        public void RequestLobbyRpc(RpcParams rpcParams = default)
        { if (starting && Arena.Simulation.state.phase == 3 && SlotOf(rpcParams.Receive.SenderClientId) >= 0) EndArena(); }
        public void EndArena()
        {
            if (!IsServer) return;
            starting = false; ConnectionManager.Instance.MatchInProgress = false;
            for (int i = 0; i < ConnectionRules.MaxPlayers; i++) rules.SetReady(i, false);
            Publish(); MatchRunning.Value = false;
        }

        void OnConnected(ulong clientId)
        {
            Join(clientId);
            Publish();
        }

        void OnDisconnected(ulong clientId)
        {
            int slot = SlotOf(clientId);
            if (slot < 0) return;
            rules.Leave(slot);
            Publish();
            if (!starting) return;
            // With two still playing the leaver is out like a last ring-out; a host left alone goes back to the Lobby.
            if (Slots.Count >= 2) Arena.Drop(slot, clientId);
            else EndArena();
        }

        // The host is always slot 0; guests take the first free slot.
        int Join(ulong clientId)
        {
            int slot = SlotOf(clientId);
            if (slot >= 0) return slot;
            slot = clientId == NetworkManager.ServerClientId ? 0 : Array.IndexOf(rules.Filled, false, 1);
            if (slot < 0) return -1;
            clients[slot] = clientId;
            rules.Join(slot);
            return slot;
        }

        int SlotOf(ulong clientId)
        {
            for (int slot = 0; slot < ConnectionRules.MaxPlayers; slot++)
                if (rules.Filled[slot] && clients[slot] == clientId) return slot;
            return -1;
        }

        void Publish()
        {
            int count = 0;
            for (int slot = 0; slot < ConnectionRules.MaxPlayers; slot++)
            {
                if (!rules.Filled[slot]) continue;
                var value = new LobbySlot { Slot = slot, ClientId = clients[slot], JobId = rules.Jobs[slot], Ready = rules.Ready[slot] };
                if (count < Slots.Count) { if (!Slots[count].Equals(value)) Slots[count] = value; }
                else Slots.Add(value);
                count++;
            }
            while (Slots.Count > count) Slots.RemoveAt(Slots.Count - 1);
            RebuildSlotCache();
        }
    }
}
