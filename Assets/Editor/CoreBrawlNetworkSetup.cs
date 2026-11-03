using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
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
    const string GamePath = "Assets/Scenes/Game.unity";
    const string PrefabsPath = "Assets/DefaultNetworkPrefabs.asset";
    static readonly string[] SceneOrder = { BootstrapPath, TitlePath, LobbyPath, GamePath, CoreBrawlSceneSetup.ScenePath };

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
        CreateScene(BootstrapPath, AddNetworkRoot);
        CreateScene(LobbyPath, null);
        CreateScene(GamePath, null);
        var others = EditorBuildSettings.scenes.Where(scene => !SceneOrder.Contains(scene.path));
        EditorBuildSettings.scenes = SceneOrder.Select(path => new EditorBuildSettingsScene(path, true)).Concat(others).ToArray();
        AssetDatabase.SaveAssets();
        RunChecks();
        Debug.Log("Network scenes ready: " + string.Join(", ", SceneOrder));
    }

    // Additive so the scene the user has open, and any unsaved work in it, stays untouched.
    static void CreateScene(string path, Action populate)
    {
        if (File.Exists(path)) return;
        var previous = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        populate?.Invoke();
        if (!EditorSceneManager.SaveScene(scene, path)) throw new IOException("Could not save " + path);
        SceneManager.SetActiveScene(previous);
        EditorSceneManager.CloseScene(scene, true);
    }

    static void AddNetworkRoot()
    {
        var root = new GameObject("NetworkManager");
        var network = root.AddComponent<NetworkManager>();
        var transport = root.AddComponent<UnityTransport>();
        root.AddComponent<ConnectionManager>();
        root.AddComponent<Bootstrap>();
        if (network.NetworkConfig == null) network.NetworkConfig = new NetworkConfig();
        var config = network.NetworkConfig;
        config.NetworkTransport = transport;
        config.ConnectionApproval = true;
        config.EnableSceneManagement = false;
        config.TickRate = 30;
        var prefabs = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(PrefabsPath);
        if (prefabs == null) throw new FileNotFoundException("Missing network prefab list.", PrefabsPath);
        if (!config.Prefabs.NetworkPrefabsLists.Contains(prefabs)) config.Prefabs.NetworkPrefabsLists.Add(prefabs);
        EditorUtility.SetDirty(network);
    }

    [MenuItem("Core Brawl/Run Network Checks")]
    public static void RunChecks()
    {
        int checks = 0;
        Action<bool, string> check = (ok, name) => { if (!ok) throw new Exception("Network check failed: " + name); checks++; };

        check(ConnectionRules.Evaluate("1", "1", 0, false) == null, "host is admitted");
        check(ConnectionRules.Evaluate("1", "1", 1, false) == null, "second player is admitted");
        check(ConnectionRules.Evaluate("1", "1", 2, false) == ConnectionRules.RoomFull, "third player is rejected");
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

        var enabled = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
        check(enabled.SequenceEqual(SceneOrder), "build scene order");

        Directory.CreateDirectory("Builds");
        File.WriteAllText("Builds/network-checks.txt", checks + " checks passed");
        Debug.Log("Core Brawl: " + checks + " network checks passed.");
    }
}
