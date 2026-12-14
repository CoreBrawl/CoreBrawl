using System;
using System.Collections.Generic;
using System.Text;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CoreBrawl
{
    public enum ConnectionState { Offline, StartingHost, Hosting, Connecting, Connected, ShuttingDown }

    [RequireComponent(typeof(NetworkManager), typeof(UnityTransport))]
    public sealed class ConnectionManager : MonoBehaviour
    {
        static string LanVersion => Application.version+"-lan-kain-vesper-orin-ruan-taek-5";
        public const ushort Port = 7777;
        // Nine attempts keep a failed join under the 10 seconds promised on the join dialog.
        const int ConnectTimeoutMS = 1000, MaxConnectAttempts = 9, DisconnectTimeoutMS = 5000, PacketQueueSize = 4096;

        // Approved clients stay out of ConnectedClientsIds until the next update, so two
        // simultaneous requests would both see a free slot if that list were counted.
        readonly HashSet<ulong> admitted = new HashSet<ulong>();
        NetworkManager network;
        UnityTransport transport;
        string stopReason, notice;
        bool lobbyRequested, returnToLanMenu;

        public static ConnectionManager Instance { get; private set; }
        public ConnectionState State { get; private set; }
        public bool MatchInProgress { get; set; }
        public event Action<ConnectionState, string> StateChanged;
        public IReadOnlyList<string> LocalAddresses => LocalAddressProvider.GetAddresses();

        void Awake()
        {
            Instance = this;
            network = GetComponent<NetworkManager>();
            transport = GetComponent<UnityTransport>();
            transport.ConnectTimeoutMS = ConnectTimeoutMS;
            transport.MaxConnectAttempts = MaxConnectAttempts;
            transport.DisconnectTimeoutMS = DisconnectTimeoutMS;
            // shortcut: UTP 2.7.4 never frees a receive buffer whose request failed, and Windows fails one for every
            // ICMP "port unreachable" from a killed peer until the 5 s timeout drops it. 128 buffers ran out in ~1 s and
            // left the host deaf to everyone (#33); this many outlast one timeout. Upgrade UTP once ReceiveJob releases them.
            transport.MaxPacketQueueSize = PacketQueueSize;
            network.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes(LanVersion);
            network.ConnectionApprovalCallback = Approve;
            network.OnClientConnectedCallback += OnClientConnected;
            network.OnClientDisconnectCallback += OnClientDisconnected;
            network.OnClientStopped += OnStopped;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (network == null) return;
            network.ConnectionApprovalCallback = null;
            network.OnClientConnectedCallback -= OnClientConnected;
            network.OnClientDisconnectCallback -= OnClientDisconnected;
            network.OnClientStopped -= OnStopped;
        }

        void Update()
        {
            // Bootstrap loads Title after starting an automated host; wait until that load has finished.
            if(State==ConnectionState.Hosting && !lobbyRequested && SceneManager.GetActiveScene().name==SceneFlow.Title)
                lobbyRequested=LoadScene(SceneFlow.Lobby);
        }

        public void CreateRoom()
        {
            if (!EnsureOffline()) return;
            SetState(ConnectionState.StartingHost);
            transport.SetConnectionData("127.0.0.1", Port, "0.0.0.0");
            if (network.StartHost()) SetState(ConnectionState.Hosting);
            else SetState(ConnectionState.Offline, "방을 만들 수 없습니다. UDP 7777을 다른 프로그램이 쓰고 있는지 확인하세요");
        }

        public void Join(string ipv4)
        {
            if (!EnsureOffline()) return;
            SetState(ConnectionState.Connecting);
            transport.SetConnectionData(ipv4, Port);
            if (!network.StartClient())
                SetState(ConnectionState.Offline, "접속을 시작할 수 없습니다. IP 주소를 확인하세요");
        }

        public void Leave()
        {
            if (State == ConnectionState.Offline || State == ConnectionState.ShuttingDown) return;
            string scene = SceneManager.GetActiveScene().name;
            returnToLanMenu = scene == SceneFlow.Lobby || scene == SceneFlow.Game;
            SetState(ConnectionState.ShuttingDown);
            network.Shutdown();
        }

        // Host only. Joining is refused while Game is loaded or loading, and allowed again in the Lobby.
        public bool LoadScene(string scene)
        {
            if (!SceneFlow.Load(network, scene)) return false;
            MatchInProgress = scene == SceneFlow.Game;
            return true;
        }

        // Why the last session ended, kept for the Title screen after a return from the Game scene.
        public string TakeNotice()
        {
            string text = notice;
            notice = null;
            return text;
        }

        public bool TakeLanMenuReturn()
        {
            bool requested = returnToLanMenu;
            returnToLanMenu = false;
            return requested;
        }

        bool EnsureOffline()
        {
            if (State == ConnectionState.Offline) return true;
            SetState(State, State == ConnectionState.ShuttingDown
                ? "이전 연결을 정리하는 중입니다. 잠시 후 다시 시도하세요"
                : "이미 연결되어 있습니다. 뒤로가기로 나간 뒤 다시 시도하세요");
            return false;
        }

        void Approve(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            string clientVersion = Encoding.UTF8.GetString(request.Payload ?? Array.Empty<byte>());
            string rejection = ConnectionRules.Evaluate(LanVersion, clientVersion, admitted.Count, MatchInProgress);
            response.Approved = rejection == null;
            response.Reason = rejection;
            response.CreatePlayerObject = false;
            response.Pending = false;
            if (response.Approved) admitted.Add(request.ClientNetworkId);
        }

        void OnClientConnected(ulong clientId)
        {
            if (network.IsServer)
            {
                if (clientId == network.LocalClientId) return;
                // A host already waiting in the Lobby keeps it; LobbyManager seats the new player.
                bool inLobby = SceneManager.GetActiveScene().name == SceneFlow.Lobby;
                bool enough = network.ConnectedClientsIds.Count >= ConnectionRules.MinPlayers;
                SetState(ConnectionState.Hosting, inLobby || !enough ? "새 플레이어 접속 완료" : "새 플레이어 접속 완료 · 로비로 이동합니다");
                // Update opens the lobby even when the host is alone.
            }
            else if (clientId == network.LocalClientId) SetState(ConnectionState.Connected);
        }

        void OnClientDisconnected(ulong clientId)
        {
            if (network.IsServer)
            {
                if (!admitted.Remove(clientId) || clientId == network.LocalClientId || State != ConnectionState.Hosting) return;
                SetState(ConnectionState.Hosting, "플레이어가 나갔습니다 · 다시 접속을 기다립니다");
                // LobbyManager drops a leaver out of a LAN arena match. If Game is still loading this load is refused, and PlayerSpawner sends the host back once it finishes.
                if(MatchInProgress && LobbyManager.Instance==null) LoadScene(SceneFlow.Lobby);
            }
            else if (State == ConnectionState.Connecting || State == ConnectionState.Connected)
            {
                // NGO shuts the client down right after this callback; the reason is reported once that finishes.
                stopReason = ConnectionRules.Describe(network.DisconnectReason, State == ConnectionState.Connected);
                SetState(ConnectionState.ShuttingDown);
            }
        }

        void OnStopped(bool wasHost)
        {
            string reason = stopReason ?? (State == ConnectionState.ShuttingDown ? null : "네트워크 오류로 연결이 종료되었습니다");
            stopReason = null;
            MatchInProgress = false; lobbyRequested=false;
            MatchConfig.Clear();
            admitted.Clear();
            SetState(ConnectionState.Offline, reason);
            if (SceneFlow.ReturnToTitle()) notice = reason;
            else returnToLanMenu = false;
        }

        void SetState(ConnectionState state, string reason = null)
        {
            State = state;
            StateChanged?.Invoke(state, reason);
        }
    }
}
