using System;
using Unity.Netcode;

namespace CoreBrawl
{
    public struct LobbySlot : INetworkSerializable, IEquatable<LobbySlot>
    {
        public int Slot;          // 0 = host, P1~P4 = Slot + 1. Slots can have gaps after someone leaves
        public ulong ClientId;
        public int JobId;
        public int Team;          // only meaningful in MatchMode.Teams
        public bool Ready;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Slot);
            serializer.SerializeValue(ref ClientId);
            serializer.SerializeValue(ref JobId);
            serializer.SerializeValue(ref Team);
            serializer.SerializeValue(ref Ready);
        }

        public bool Equals(LobbySlot other) =>
            Slot == other.Slot && ClientId == other.ClientId && JobId == other.JobId && Team == other.Team && Ready == other.Ready;
    }

    // Placed in the Lobby scene. The host runs LobbyRules and publishes the result; screens subscribe to
    // Slots.OnListChanged, MapId.OnValueChanged and Mode.OnValueChanged.
    public sealed class LobbyManager : NetworkBehaviour
    {
        public static LobbyManager Instance { get; private set; }

        // Seated players in slot order. Read LobbySlot.Slot for the slot; the list index skips empty slots.
        public NetworkList<LobbySlot> Slots { get; private set; }
        public readonly NetworkVariable<int> MapId = new NetworkVariable<int>();
        public readonly NetworkVariable<MatchMode> Mode = new NetworkVariable<MatchMode>();

        readonly LobbyRules rules = new LobbyRules();
        readonly ulong[] clients = new ulong[MatchRules.Players];
        NetworkManager network;
        bool starting;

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
            if (!IsServer) return;
            network = NetworkManager;
            // Mode first: teams are only accepted in team mode.
            if (MatchConfig.HasValue)
            {
                rules.SetMode(MatchConfig.Mode);
                rules.SetMap(MatchConfig.MapId);
            }
            // Coming back from Game brings no connect callbacks, so the slots come from who is already here.
            foreach (ulong clientId in network.ConnectedClientsIds)
            {
                int slot = Join(clientId);
                int previous = MatchConfig.HasValue ? MatchConfig.SlotOf(clientId) : -1;
                if (slot < 0 || previous != slot) continue;
                rules.SetJob(slot, MatchConfig.Jobs[slot]);
                rules.SetTeam(slot, MatchConfig.Teams[slot]);
            }
            network.OnClientConnectedCallback += OnConnected;
            network.OnClientDisconnectCallback += OnDisconnected;
            Publish();
        }

        public override void OnNetworkDespawn()
        {
            if (network == null) return;
            network.OnClientConnectedCallback -= OnConnected;
            network.OnClientDisconnectCallback -= OnDisconnected;
            network = null;
        }

        [Rpc(SendTo.Server)]
        public void RequestJobRpc(int jobId, RpcParams rpcParams = default)
        {
            if (!starting && rules.SetJob(SlotOf(rpcParams.Receive.SenderClientId), jobId)) Publish();
        }

        [Rpc(SendTo.Server)]
        public void RequestTeamRpc(int team, RpcParams rpcParams = default)
        {
            if (!starting && rules.SetTeam(SlotOf(rpcParams.Receive.SenderClientId), team)) Publish();
        }

        [Rpc(SendTo.Server)]
        public void RequestReadyRpc(bool ready, RpcParams rpcParams = default)
        {
            if (starting || !rules.SetReady(SlotOf(rpcParams.Receive.SenderClientId), ready)) return;
            Publish();
            if (!rules.AllReady) return;
            // Two Ready requests in the same frame would otherwise load Game twice.
            starting = true;
            MatchConfig.Save(rules, clients);
            if (!ConnectionManager.Instance.LoadScene(SceneFlow.Game)) starting = false;
        }

        // Only the host picks the map and the mode.
        [Rpc(SendTo.Server)]
        public void RequestMapRpc(int mapId, RpcParams rpcParams = default)
        {
            if (!starting && rpcParams.Receive.SenderClientId == NetworkManager.ServerClientId && rules.SetMap(mapId)) Publish();
        }

        [Rpc(SendTo.Server)]
        public void RequestModeRpc(MatchMode mode, RpcParams rpcParams = default)
        {
            if (!starting && rpcParams.Receive.SenderClientId == NetworkManager.ServerClientId && rules.SetMode(mode)) Publish();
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
        }

        // A player back from Game keeps their slot; anyone else takes the first free one. The host is always slot 0.
        int Join(ulong clientId)
        {
            int slot = SlotOf(clientId);
            if (slot >= 0) return slot;
            int previous = MatchConfig.HasValue ? MatchConfig.SlotOf(clientId) : -1;
            slot = clientId == NetworkManager.ServerClientId ? 0
                : previous > 0 && !rules.Filled[previous] ? previous
                : Array.IndexOf(rules.Filled, false, 1);
            if (slot < 0) return -1;
            clients[slot] = clientId;
            rules.Join(slot);
            return slot;
        }

        int SlotOf(ulong clientId)
        {
            for (int slot = 0; slot < MatchRules.Players; slot++)
                if (rules.Filled[slot] && clients[slot] == clientId) return slot;
            return -1;
        }

        void Publish()
        {
            int count = 0;
            for (int slot = 0; slot < MatchRules.Players; slot++)
            {
                if (!rules.Filled[slot]) continue;
                var value = new LobbySlot { Slot = slot, ClientId = clients[slot], JobId = rules.Jobs[slot], Team = rules.Teams[slot], Ready = rules.Ready[slot] };
                if (count < Slots.Count) { if (!Slots[count].Equals(value)) Slots[count] = value; }
                else Slots.Add(value);
                count++;
            }
            while (Slots.Count > count) Slots.RemoveAt(Slots.Count - 1);
            MapId.Value = rules.Map;
            Mode.Value = rules.Mode;
        }
    }
}
