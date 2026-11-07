using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Reflection;
using CoreBrawl;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class CoreBrawlNetworkSetup
{
    const string BootstrapPath = "Assets/Scenes/Bootstrap.unity";
    const string TitlePath = "Assets/Scenes/Title.unity";
    const string LobbyPath = "Assets/Scenes/Lobby.unity";
    const string GamePath = "Assets/Scenes/Game.unity";
    const string PrefabsPath = "Assets/DefaultNetworkPrefabs.asset";
    const string PlayerPrefabPath = "Assets/Prefabs/Network/Player_Warrior.prefab";
    const string PlaceholderSpritePath = "Assets/Art/Placeholder/Placeholder_Square.png";
    const int TickRate = 60;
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

    // Safe to run again: existing scenes, the player prefab and a populated Game scene are kept as they are.
    [MenuItem("Core Brawl/Setup Network Scenes")]
    public static void Setup()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit play mode first.");
        foreach (var path in new[] { BootstrapPath, LobbyPath, GamePath }) EnsureScene(path);
        var sprite = EnsurePlaceholderSprite();
        var player = EnsurePlayerPrefab(sprite);
        var prefabs = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(PrefabsPath);
        if (prefabs == null) throw new FileNotFoundException("Missing network prefab list.", PrefabsPath);
        if (!prefabs.Contains(player))
        {
            prefabs.Add(new NetworkPrefab { Prefab = player });
            EditorUtility.SetDirty(prefabs);
        }
        EditScene(BootstrapPath, scene => ConfigureNetworkRoot(scene, prefabs));
        EditScene(GamePath, scene => PopulateGame(scene, player, sprite));
        EditScene(GamePath, AddMatchObjects);
        // A second pass, because new objects only get the file IDs their network ID is hashed from once saved.
        EditScene(GamePath, RefreshNetworkIds);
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

    static Sprite EnsurePlaceholderSprite()
    {
        if (!File.Exists(PlaceholderSpritePath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PlaceholderSpritePath));
            var texture = new Texture2D(4, 4);
            texture.SetPixels32(Enumerable.Repeat(new Color32(255, 255, 255, 255), 16).ToArray());
            File.WriteAllBytes(PlaceholderSpritePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(PlaceholderSpritePath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(PlaceholderSpritePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 4;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderSpritePath);
    }

    static GameObject EnsurePlayerPrefab(Sprite sprite)
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        if (existing != null) return existing;
        Directory.CreateDirectory(Path.GetDirectoryName(PlayerPrefabPath));
        var root = new GameObject("Player_Warrior");
        try
        {
            root.AddComponent<NetworkObject>();
            var body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 3;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            root.AddComponent<CapsuleCollider2D>().size = new Vector2(.8f, 1.6f);
            var sync = root.AddComponent<NetworkTransform>();
            sync.AuthorityMode = NetworkTransform.AuthorityModes.Owner;
            sync.SyncPositionZ = false;
            sync.SyncRotAngleX = sync.SyncRotAngleY = sync.SyncRotAngleZ = false;
            sync.SyncScaleX = sync.SyncScaleY = sync.SyncScaleZ = false;
            root.AddComponent<NetworkRigidbody2D>();
            root.AddComponent<PlayerNetworkState>();
            var view = root.AddComponent<PlayerView>();
            view.body = SpriteChild("Body", root.transform, sprite, Vector3.zero, new Vector2(.8f, 1.6f), 0);
            view.face = SpriteChild("Face", root.transform, sprite, new Vector3(.22f, .45f, 0), new Vector2(.22f, .22f), 1).transform;
            view.face.GetComponent<SpriteRenderer>().color = new Color(.05f, .07f, .12f);
            root.AddComponent<TemporaryPlayerMover>();
            return PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
        }
        finally { Object.DestroyImmediate(root); }
    }

    static SpriteRenderer SpriteChild(string name, Transform parent, Sprite sprite, Vector3 position, Vector2 size, int order)
    {
        var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(parent, false);
        renderer.transform.localPosition = position;
        renderer.transform.localScale = new Vector3(size.x, size.y, 1);
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        return renderer;
    }

    // Placeholder arena: the prototype's main platform and spawn points. Team member 3 replaces it with map prefabs.
    static void PopulateGame(Scene scene, GameObject player, Sprite sprite)
    {
        if (scene.GetRootGameObjects().Any(go => go.GetComponent<PlayerSpawner>() != null)) return;
        var camera = new GameObject("Main Camera").AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.orthographic = true;
        camera.orthographicSize = 7;
        camera.transform.position = new Vector3(0, 1, -10);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.035f, .05f, .09f);
        camera.gameObject.AddComponent<AudioListener>();

        var ground = new GameObject("Ground").AddComponent<SpriteRenderer>();
        ground.sprite = sprite;
        ground.color = new Color(.2f, .3f, .4f);
        ground.transform.position = new Vector3(0, -2.5f, 0);
        ground.transform.localScale = new Vector3(15, 1, 1);
        ground.gameObject.AddComponent<BoxCollider2D>();

        var spawner = new GameObject("PlayerSpawner").AddComponent<PlayerSpawner>();
        spawner.playerPrefab = player.GetComponent<NetworkObject>();
        spawner.spawnPoints = new[] { -4f, 4f }.Select((x, slot) =>
        {
            var point = new GameObject("Spawn P" + (slot + 1)).transform;
            point.SetParent(spawner.transform, false);
            point.position = new Vector3(x, 0, 0);
            return point;
        }).ToArray();
    }

    // Separate from PopulateGame so a Game scene populated in M2 also receives them.
    static void AddMatchObjects(Scene scene)
    {
        var roots = scene.GetRootGameObjects();
        if (roots.Any(go => go.GetComponent<GameManager>() != null)) return;
        var game = new GameObject("GameManager");
        game.AddComponent<NetworkObject>();
        game.AddComponent<GameManager>().spawner = roots.Select(go => go.GetComponent<PlayerSpawner>()).First(spawner => spawner != null);
        new GameObject("TemporaryMatchHud").AddComponent<TemporaryMatchHud>();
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

        var match = new MatchRules();
        match.Start(10);
        check(match.Phase == MatchPhase.Countdown && match.Stocks.All(stocks => stocks == PlayerNetworkState.StartingStocks), "match starts with a countdown and full stocks");
        check(!match.RingOut(0, 11) && match.Stocks[0] == 3, "ring-out during the countdown is ignored");
        check(!match.Tick(12.9) && match.Tick(13) && match.Phase == MatchPhase.Fighting, "countdown ends after three seconds");
        check(match.RingOut(0, 14) && match.Stocks[0] == 2, "ring-out costs a stock");
        check(!match.RingOut(0, 14.5) && match.Stocks[0] == 2, "repeat report while respawning is ignored");
        check(match.RingOut(1, 14.5) && match.Stocks[1] == 2, "the guard only covers the respawning player");
        check(match.RingOut(0, 15) && match.RingOut(0, 16) && match.Phase == MatchPhase.MatchOver && match.Winner == 1, "last stock ends the match");
        check(!match.RingOut(1, 20) && match.Stocks[1] == 2, "ring-out after the match is ignored");
        check(!match.RingOut(7, 20) && !match.VoteRematch(-1), "unknown slots are rejected");
        check(!match.VoteRematch(0) && !match.VoteRematch(0) && match.VoteRematch(1), "rematch needs both players");
        match.Start(30);
        check(match.Phase == MatchPhase.Countdown && match.Winner == -1 && match.Stocks.All(stocks => stocks == 3), "rematch resets stocks and winner");
        check(match.Tick(33) && match.RingOut(0, 33) && match.Stocks[0] == 2, "rematch plays like a fresh match");
        check(!new MatchRules().VoteRematch(0), "no rematch vote before a match ends");

        var enabled = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
        check(enabled.SequenceEqual(SceneOrder), "build scene order");

        var player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        check(player != null, "player prefab exists");
        check(player.GetComponent<NetworkTransform>().AuthorityMode == NetworkTransform.AuthorityModes.Owner, "owner moves the player");
        check(player.GetComponent<NetworkRigidbody2D>() != null && player.GetComponent<PlayerNetworkState>() != null, "player network components");
        check(AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(PrefabsPath).Contains(player), "player prefab is registered");

        Directory.CreateDirectory("Builds");
        File.WriteAllText("Builds/network-checks.txt", checks + " checks passed");
        Debug.Log("Core Brawl: " + checks + " network checks passed.");
    }
}
