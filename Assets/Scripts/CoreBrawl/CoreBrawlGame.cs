using System;
using System.IO;
using System.Linq;
using System.Net;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CoreBrawl
{
    [Serializable] public class ClientCommand
    { public int kind, job, buttons; public float move; public bool ready; }

    public partial class CoreBrawlGame : MonoBehaviour
    {
        ArenaSimulation simulation = new ArenaSimulation();
        MatchState State => simulation.state;
        NetworkManager network;
        UnityTransport transport;
        Controls remoteInput;
        bool practice, connected, menu = true, connecting, help;
        int localPlayer, choice, chosenMap;
        float snapshotTimer, inputAge, connectAge;
        string address = "127.0.0.1", status = "", localIP = "127.0.0.1";
        bool automaticTest;
        float testAge;
        string testReport;
        AudioSource audioSource;
        AudioClip tickSound;
        int lastSoundEvent;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindFirstObjectByType<TitleScreen>() != null) return;
            if (FindFirstObjectByType<CoreBrawlGame>() == null)
                new GameObject("Core Brawl • Runtime").AddComponent<CoreBrawlGame>();
        }
        void Awake()
        {
            if (!Application.isPlaying || (gameObject.hideFlags & HideFlags.DontSave) != 0) return;
            Application.runInBackground = true; Application.targetFrameRate = 60;
            Time.fixedDeltaTime = 1f / 60;
            if (Camera.main != null) Camera.main.backgroundColor = new Color(.035f, .05f, .09f);
            try { localIP = string.Join(" / ", Dns.GetHostAddresses(Dns.GetHostName()).Where(a => a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork).Select(a => a.ToString())); } catch { }
            var go = new GameObject("Core Brawl • Network");
            network = go.AddComponent<NetworkManager>(); transport = go.AddComponent<UnityTransport>();
            network.NetworkConfig = new NetworkConfig { NetworkTransport = transport, EnableSceneManagement = false, ConnectionApproval = true, TickRate = 30 };
            network.ConnectionApprovalCallback = (request, response) =>
            {
                response.Approved = network.ConnectedClientsIds.Count < 2 && State.phase == 0;
                response.CreatePlayerObject = false; response.Pending = false;
                if (!response.Approved) response.Reason = "Room full or match already started.";
            };
            network.OnClientConnectedCallback += OnConnected;
            network.OnClientDisconnectCallback += OnDisconnected;
            audioSource = gameObject.AddComponent<AudioSource>();
            tickSound = AudioClip.Create("Synth impact", 4410, 1, 44100, false);
            float[] data = new float[4410];
            for (int n = 0; n < data.Length; n++) { float t = n / 44100f; data[n] = Mathf.Sin(t * (190 - 900 * t) * Mathf.PI * 2) * Mathf.Exp(-t * 45) * .22f; }
            tickSound.SetData(data, 0);
            var args = Environment.GetCommandLineArgs();
            automaticTest = args.Contains("-coreSmoke");
            testReport = Argument(args, "-coreReport");
            if (args.Contains("-coreHost")) { StartNetwork(true); }
            else if (args.Contains("-coreJoin")) { address = Argument(args, "-coreJoin"); StartNetwork(false); }
            else if (automaticTest) { StartPractice(); SetReady(); }
        }
        static string Argument(string[] args, string flag) { int i = Array.IndexOf(args, flag); return i >= 0 && i + 1 < args.Length ? args[i + 1] : ""; }
        void StartPractice()
        {
            practice = true; connected = true; localPlayer = 0; menu = false;
            simulation = new ArenaSimulation(); State.map = chosenMap; State.players[0].job = choice;
            State.players[1].job = (choice + 2) % 4; State.players[1].ready = true;
            status = "PRACTICE  /  ADAPTIVE BOT";
        }
        void StartNetwork(bool host)
        {
            if (!host && !IPAddress.TryParse(address.Trim(), out _)) { status = "Enter a valid IPv4 address."; return; }
            simulation = new ArenaSimulation(); State.map = chosenMap; practice = false;
            transport.SetConnectionData(address.Trim(), 7777, "0.0.0.0");
            localPlayer = host ? 0 : 1; connecting = true; connectAge = 0;
            try
            {
                bool ok = host ? network.StartHost() : network.StartClient();
                if (!ok) { connecting = false; status = "Could not start. Check UDP port 7777."; return; }
                network.CustomMessagingManager.RegisterNamedMessageHandler("cb.command", ReceiveCommand);
                network.CustomMessagingManager.RegisterNamedMessageHandler("cb.state", ReceiveState);
                menu = false; status = host ? "ROOM OPEN  /  WAITING FOR P2" : "CONNECTING TO " + address;
                State.players[localPlayer].job = choice;
            }
            catch (Exception e) { status = e.Message; Leave(); }
        }
        void OnConnected(ulong id)
        {
            if (network.IsHost)
            { connecting = false; connected = network.ConnectedClientsIds.Count == 2; if (connected) status = "LAN CONNECTED  /  UDP 7777"; }
            else if (id == network.LocalClientId) { connecting = false; connected = true; status = "LAN CONNECTED  /  " + address; SendCommand(new ClientCommand { kind = 1, job = choice }); }
        }
        void OnDisconnected(ulong id)
        {
            if (menu) return;
            connected = false; connecting = false; remoteInput = default;
            if (network.IsHost) { simulation.Lobby(); status = "P2 DISCONNECTED  /  WAITING FOR RECONNECT"; }
            else { status = "Disconnected. " + network.DisconnectReason; menu = true; network.Shutdown(); }
        }
        void Leave()
        {
            menu = true; connected = connecting = practice = false; remoteInput = default;
            if (network != null && network.IsListening) network.Shutdown();
            simulation = new ArenaSimulation();
        }
        void SendJSON(string name, ulong target, string json, NetworkDelivery delivery)
        {
            using (var writer = new FastBufferWriter(32768, Allocator.Temp))
            { writer.WriteValueSafe(json); network.CustomMessagingManager.SendNamedMessage(name, target, writer, delivery); }
        }
        void SendCommand(ClientCommand c)
        { if (network.IsConnectedClient && !network.IsHost) SendJSON("cb.command", NetworkManager.ServerClientId, JsonUtility.ToJson(c), NetworkDelivery.ReliableSequenced); }
        void ReceiveCommand(ulong sender, FastBufferReader reader)
        {
            if (!network.IsHost || sender == NetworkManager.ServerClientId || !network.ConnectedClients.ContainsKey(sender)) return;
            reader.ReadValueSafe(out string json); var c = JsonUtility.FromJson<ClientCommand>(json);
            if (c.kind == 0) { remoteInput = new Controls(float.IsNaN(c.move) ? 0 : Mathf.Clamp(c.move, -1, 1), c.buttons & 31); inputAge = 0; }
            if (c.kind == 1 && State.phase == 0) { State.players[1].job = Mathf.Clamp(c.job, 0, 3); State.players[1].ready = false; }
            if (c.kind == 2 && State.phase == 0) State.players[1].ready = c.ready;
            // Each player must agree again after a match; only host changes lobby/map.
        }
        void ReceiveState(ulong sender, FastBufferReader reader)
        {
            if (network.IsHost || sender != NetworkManager.ServerClientId) return;
            reader.ReadValueSafe(out string json); simulation.state = JsonUtility.FromJson<MatchState>(json);
        }
        void SelectJob(int job)
        {
            choice = job;
            if (practice || network.IsHost) { State.players[localPlayer].job = job; State.players[localPlayer].ready = false; }
            else SendCommand(new ClientCommand { kind = 1, job = job });
        }
        void SetReady()
        {
            bool ready = !State.players[localPlayer].ready;
            if (practice || network.IsHost) State.players[localPlayer].ready = ready;
            else SendCommand(new ClientCommand { kind = 2, ready = ready });
        }
        Controls ReadInput()
        {
            var k = Keyboard.current; if (k == null || help || !Application.isFocused) return default;
            int b = (k.spaceKey.isPressed ? 1 : 0) | (k.jKey.isPressed ? 2 : 0) | (k.kKey.isPressed ? 4 : 0) | (k.lKey.isPressed ? 8 : 0) | (k.iKey.isPressed ? 16 : 0);
            return new Controls((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), b);
        }
        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame) help = !help;
            if (State.eventId != lastSoundEvent) { lastSoundEvent = State.eventId; audioSource.pitch = UnityEngine.Random.Range(.8f, 1.3f); audioSource.PlayOneShot(tickSound); }
            if (connecting) { connectAge += Time.unscaledDeltaTime; if (connectAge > 10) { Leave(); status = "Connection timed out. Check host IP, LAN and UDP 7777."; } }
            if (automaticTest)
            {
                testAge += Time.unscaledDeltaTime;
                if (!menu && State.phase == 0 && connected && !State.players[localPlayer].ready) SetReady();
                if (testAge > 16)
                {
                    if (!string.IsNullOrEmpty(testReport)) File.WriteAllText(testReport, JsonUtility.ToJson(new SmokeReport { connected = connected, phase = State.phase, seconds = State.time, p1damage = State.players[0].damage, p2damage = State.players[1].damage, coreHP = State.coreHP, events = State.eventId }, true));
                    Application.Quit(); automaticTest = false;
                }
            }
        }
        [Serializable] class SmokeReport { public bool connected; public int phase, events; public float seconds, p1damage, p2damage, coreHP; }
        void FixedUpdate()
        {
            if (menu) return;
            var input = automaticTest ? simulation.Bot(localPlayer) : ReadInput();
            if (practice || network.IsHost)
            {
                if (connected && State.phase == 0 && State.players.All(p => p.ready)) simulation.StartMatch();
                inputAge += Time.fixedDeltaTime; if (inputAge > .5f) remoteInput = default;
                simulation.Tick(Time.fixedDeltaTime, input, practice ? simulation.Bot(1) : remoteInput);
                snapshotTimer += Time.fixedDeltaTime;
                if (!practice && connected && snapshotTimer >= .05f)
                {
                    snapshotTimer = 0;
                    foreach (ulong id in network.ConnectedClientsIds)
                        if (id != NetworkManager.ServerClientId) SendJSON("cb.state", id, JsonUtility.ToJson(State), NetworkDelivery.ReliableFragmentedSequenced);
                }
            }
            else if (network.IsConnectedClient) SendCommand(new ClientCommand { kind = 0, move = input.move, buttons = input.buttons });
        }
        void OnDestroy()
        {
            if (network != null) { network.OnClientConnectedCallback -= OnConnected; network.OnClientDisconnectCallback -= OnDisconnected; network.Shutdown(); Destroy(network.gameObject); }
            if (tickSound != null) Destroy(tickSound);
            if (disc != null) { if (Application.isPlaying) Destroy(disc); else DestroyImmediate(disc); }
        }
    }
}
