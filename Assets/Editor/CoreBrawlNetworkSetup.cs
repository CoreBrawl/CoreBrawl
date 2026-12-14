using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Reflection;
using CoreBrawl;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class CoreBrawlNetworkSetup
{
    const string BootstrapPath = "Assets/Scenes/Bootstrap.unity";
    const string TitlePath = "Assets/Scenes/Title.unity";
    const string LobbyPath = "Assets/Scenes/Lobby.unity";
    const string PrefabsPath = "Assets/DefaultNetworkPrefabs.asset";
    const int TickRate = 60;
    static readonly string[] SceneOrder = { BootstrapPath, TitlePath, LobbyPath };

    static CoreBrawlNetworkSetup()
    {
        EditorApplication.update += Poll;
        EditorSceneManager.activeSceneChangedInEditMode += (_, active) => UseBootstrapForTitle(active);
        EditorApplication.delayCall += () => UseBootstrapForTitle(SceneManager.GetActiveScene());
    }

    static void Poll()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!File.Exists("Temp/CoreBrawl.network-setup-request")) return;
        File.Delete("Temp/CoreBrawl.network-setup-request");
        try { Setup(); }
        catch (Exception e) { Debug.LogException(e); }
    }

    // Title needs the ConnectionManager from Bootstrap, so Play from Title starts there.
    static void UseBootstrapForTitle(Scene active)
    {
        EditorSceneManager.playModeStartScene = active.path == TitlePath
            ? AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapPath)
            : null;
    }

    [MenuItem("Core Brawl/Setup Network Scenes")]
    public static void Setup()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit play mode first.");
        foreach (var path in new[] { BootstrapPath, LobbyPath }) EnsureScene(path);
        var prefabs = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(PrefabsPath);
        if (prefabs == null) throw new FileNotFoundException("Missing network prefab list.", PrefabsPath);
        EditScene(BootstrapPath, scene => ConfigureNetworkRoot(scene, prefabs));
        EditScene(LobbyPath, PopulateLobby);
        // A second pass, because new objects only get the file IDs their network ID is hashed from once saved.
        EditScene(LobbyPath, RefreshNetworkIds);
        var others = EditorBuildSettings.scenes.Where(scene => !SceneOrder.Contains(scene.path));
        EditorBuildSettings.scenes = SceneOrder.Select(path => new EditorBuildSettingsScene(path, true)).Concat(others).ToArray();
        AssetDatabase.SaveAssets();
        RunChecks();
        Debug.Log("Network scenes ready: " + string.Join(", ", SceneOrder));
    }

    static void EnsureScene(string path)
    {
        if (File.Exists(path)) return;
        var previous = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        if (!EditorSceneManager.SaveScene(scene, path)) throw new IOException("Could not save " + path);
        SceneManager.SetActiveScene(previous);
        EditorSceneManager.CloseScene(scene, true);
    }

    // Opens the scene additively, so the scene the user has open and any unsaved work in it stay untouched.
    static void EditScene(string path, Action<Scene> edit)
    {
        var previous = SceneManager.GetActiveScene();
        var scene = SceneManager.GetSceneByPath(path);
        bool wasOpen = scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        try
        {
            edit(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save " + path);
        }
        finally
        {
            if (previous.IsValid() && previous != scene) SceneManager.SetActiveScene(previous);
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }
    }

    static void ConfigureNetworkRoot(Scene scene, NetworkPrefabsList prefabs)
    {
        var root = scene.GetRootGameObjects().FirstOrDefault(go => go.GetComponent<NetworkManager>() != null);
        if (root == null)
        {
            root = new GameObject("NetworkManager");
            root.AddComponent<NetworkManager>();
            root.AddComponent<UnityTransport>();
            root.AddComponent<ConnectionManager>();
            root.AddComponent<Bootstrap>();
        }
        var network = root.GetComponent<NetworkManager>();
        if (network.NetworkConfig == null) network.NetworkConfig = new NetworkConfig();
        var config = network.NetworkConfig;
        config.NetworkTransport = root.GetComponent<UnityTransport>();
        config.ConnectionApproval = true;
        config.EnableSceneManagement = true;
        config.TickRate = TickRate;
        if (!config.Prefabs.NetworkPrefabsLists.Contains(prefabs)) config.Prefabs.NetworkPrefabsLists.Add(prefabs);
        EditorUtility.SetDirty(network);
    }

    static void PopulateLobby(Scene scene)
    {
        if (scene.GetRootGameObjects().Any(go => go.GetComponent<LobbyManager>() != null)) return;
        var camera = new GameObject("Main Camera").AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.orthographic = true;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.035f, .05f, .09f);
        camera.gameObject.AddComponent<AudioListener>();
        var lobby = new GameObject("LobbyManager");
        lobby.AddComponent<NetworkObject>();
        lobby.AddComponent<LobbyManager>();
        new GameObject("TemporaryLobbyHud").AddComponent<TemporaryLobbyHud>();
    }

    // NGO computes the in-scene network ID in its internal OnValidate; an ID of 0 would break scene object spawning.
    static void RefreshNetworkIds(Scene scene)
    {
        var validate = typeof(NetworkObject).GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.NonPublic);
        foreach (var networkObject in scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<NetworkObject>(true)))
        {
            validate.Invoke(networkObject, null);
            if (new SerializedObject(networkObject).FindProperty("GlobalObjectIdHash").uintValue == 0)
                throw new InvalidOperationException(networkObject.name + " in " + scene.path + " has no network ID.");
        }
    }

    static bool ReadScene(string path, Func<Scene, bool> read)
    {
        var scene = SceneManager.GetSceneByPath(path);
        bool wasOpen = scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try { return read(scene); }
        finally { if (!wasOpen) EditorSceneManager.CloseScene(scene, true); }
    }

    [MenuItem("Core Brawl/Run Network Checks")]
    public static void RunChecks()
    {
        int checks = 0;
        Action<bool, string> check = (ok, name) => { if (!ok) throw new Exception("Network check failed: " + name); checks++; };

        check(ConnectionRules.Evaluate("1", "1", 0, false) == null, "host is admitted");
        check(ConnectionRules.Evaluate("1", "1", 1, false) == null, "second player is admitted");
        check(ConnectionRules.Evaluate("1", "1", 3, false) == null, "fourth player is admitted");
        check(ConnectionRules.Evaluate("1", "1", 4, false) == ConnectionRules.RoomFull, "fifth player is rejected");
        check(ConnectionRules.Evaluate("1", "1", 1, true) == ConnectionRules.MatchInProgress, "joining a running match is rejected");
        check(ConnectionRules.Evaluate("1", "2", 1, false) == ConnectionRules.VersionMismatch, "other versions are rejected");
        check(ConnectionRules.Describe(ConnectionRules.RoomFull, false) == "방이 가득 찼습니다", "room full message");
        check(ConnectionRules.Describe("[Disconnect Event] timeout", false).StartsWith("접속할 수 없습니다"), "failed connection message");
        check(ConnectionRules.Describe("[Disconnect Event] timeout", true) == "방장과 연결이 끊겼습니다", "lost connection message");

        check(LocalAddressProvider.IsLanInterface(OperationalStatus.Up, NetworkInterfaceType.Ethernet), "ethernet is listed");
        check(LocalAddressProvider.IsLanInterface(OperationalStatus.Up, NetworkInterfaceType.Wireless80211), "wi-fi is listed");
        check(!LocalAddressProvider.IsLanInterface(OperationalStatus.Down, NetworkInterfaceType.Ethernet), "inactive adapter is hidden");
        check(!LocalAddressProvider.IsLanInterface(OperationalStatus.Up, NetworkInterfaceType.Ppp), "vpn adapter is hidden");
        check(!LocalAddressProvider.IsLanInterface(OperationalStatus.Up, NetworkInterfaceType.Loopback), "loopback adapter is hidden");
        check(LocalAddressProvider.IsUsableIPv4(IPAddress.Parse("192.168.0.10")), "private address is usable");
        check(!LocalAddressProvider.IsUsableIPv4(IPAddress.Parse("127.0.0.1")), "loopback address is hidden");
        check(!LocalAddressProvider.IsUsableIPv4(IPAddress.Parse("169.254.1.1")), "link-local address is hidden");
        check(!LocalAddressProvider.IsUsableIPv4(IPAddress.Parse("0.0.0.0")), "unset gateway is hidden");
        check(!LocalAddressProvider.IsUsableIPv4(IPAddress.IPv6Loopback), "IPv6 is hidden");

        var lobbyRules = new LobbyRules();
        lobbyRules.Join(0);
        check(lobbyRules.SetReady(0, true) && !lobbyRules.AllReady, "one player alone is never all ready");
        check(!lobbyRules.SetReady(1, true) && !lobbyRules.SetJob(1, 2), "empty slot is rejected");
        lobbyRules.Join(1);
        check(lobbyRules.SetReady(1, true) && lobbyRules.AllReady, "two ready players start");
        lobbyRules.Join(2);
        check(!lobbyRules.AllReady, "a new player has to ready too");
        check(lobbyRules.SetReady(2, true) && lobbyRules.AllReady, "three ready players start");
        check(lobbyRules.SetJob(1, 1) && !lobbyRules.Ready[1] && lobbyRules.Ready[0], "changing job clears only own ready");
        lobbyRules.SetReady(1, true);
        check(lobbyRules.SetJob(0, 0) && lobbyRules.Ready[0], "picking the same job keeps ready");
        check(!lobbyRules.SetJob(0, -1) && !lobbyRules.SetJob(0, LobbyRules.JobCount) && lobbyRules.Jobs[0] == 0, "unknown job is rejected");
        check(!lobbyRules.SetMap(-1) && !lobbyRules.SetMap(LobbyRules.MapCount) && lobbyRules.Map == 0, "unknown map is rejected");
        check(lobbyRules.SetMap(0) && lobbyRules.AllReady, "same map keeps ready");
        check(!lobbyRules.SetTeam(0, 1), "teams are only chosen in team mode");
        check(!lobbyRules.SetMode((MatchMode)5), "unknown mode is rejected");
        check(lobbyRules.SetMode(MatchMode.Teams) && !lobbyRules.Ready.Any(ready => ready), "changing mode clears every ready");
        check(lobbyRules.Teams[0] == 0 && lobbyRules.Teams[1] == 1 && lobbyRules.Teams[2] == 0, "players start on alternating teams");
        for (int slot = 0; slot < 3; slot++) lobbyRules.SetReady(slot, true);
        check(lobbyRules.AllReady, "uneven teams (2 v 1) can start");
        check(lobbyRules.SetTeam(1, 0) && !lobbyRules.Ready[1] && lobbyRules.Ready[0], "changing team clears only own ready");
        lobbyRules.SetReady(1, true);
        check(!lobbyRules.AllReady, "one team alone cannot start");
        check(!lobbyRules.SetTeam(1, -1) && !lobbyRules.SetTeam(1, LobbyRules.TeamCount), "unknown team is rejected");
        lobbyRules.Leave(1);
        check(!lobbyRules.Filled[1] && !lobbyRules.Ready[0] && !lobbyRules.AllReady, "leaving clears the remaining ready");
        lobbyRules.Join(1);
        check(lobbyRules.Jobs[1] == 0 && !lobbyRules.Ready[1] && lobbyRules.Teams[1] == 1, "new player starts fresh");
        lobbyRules.Join(3);
        check(lobbyRules.Filled.All(filled => filled) && lobbyRules.Teams[3] == 1, "four players fill the lobby");

        var enabled = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
        check(enabled.SequenceEqual(SceneOrder), "build scene order");

        check(ReadScene(LobbyPath, scene => scene.GetRootGameObjects().Any(go => go.GetComponent<LobbyManager>() != null
            && new SerializedObject(go.GetComponent<NetworkObject>()).FindProperty("GlobalObjectIdHash").uintValue != 0)), "Lobby scene has a LobbyManager with a network ID");

        Directory.CreateDirectory("Builds");
        File.WriteAllText("Builds/network-checks.txt", checks + " checks passed");
        Debug.Log("Core Brawl: " + checks + " network checks passed.");
    }
}
