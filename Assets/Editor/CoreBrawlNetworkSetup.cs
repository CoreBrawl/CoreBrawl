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
    const string MapPrefabPath = "Assets/Prefabs/Maps/Map_Basic.prefab";
    // index = LobbyRules job id. Variants of the warrior that only differ in the face colour until team member 2's characters arrive.
    static readonly (string name, Color face)[] Jobs =
    {
        ("Player_Warrior", new Color(.05f, .07f, .12f)), ("Player_Ninja", new Color(.55f, .2f, .85f)),
        ("Player_Mage", new Color(.2f, .85f, .45f)), ("Player_Gunner", new Color(1f, .8f, .15f)),
    };
    // index = slot. P1 and P2 keep the M2 positions; P3 and P4 stand nearer the centre on the 15-unit ground.
    static readonly float[] SpawnX = { -4f, 4f, -1.5f, 1.5f };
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
        var jobPrefabs = EnsureJobPrefabs(player);
        var prefabs = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(PrefabsPath);
        if (prefabs == null) throw new FileNotFoundException("Missing network prefab list.", PrefabsPath);
        foreach (var job in jobPrefabs.Where(job => !prefabs.Contains(job)))
        {
            prefabs.Add(new NetworkPrefab { Prefab = job });
            EditorUtility.SetDirty(prefabs);
        }
        EditScene(BootstrapPath, scene => ConfigureNetworkRoot(scene, prefabs));
        EditScene(LobbyPath, PopulateLobby);
        EditScene(GamePath, scene => PopulateGame(scene, sprite));
        EditScene(GamePath, AddMatchObjects);
        EditScene(GamePath, scene => ConnectGamePrefabs(scene, jobPrefabs));
        // A second pass, because new objects only get the file IDs their network ID is hashed from once saved.
        EditScene(LobbyPath, RefreshNetworkIds);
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

    // Built in a preview scene: an instance in a build-list scene would be flagged as in-scene placed and saved that way.
    static GameObject[] EnsureJobPrefabs(GameObject warrior)
    {
        var validate = typeof(NetworkObject).GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.NonPublic);
        return Jobs.Select((job, id) =>
        {
            if (id == 0) return warrior;
            string path = JobPrefabPath(id);
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;
            var stage = EditorSceneManager.NewPreviewScene();
            try
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(warrior, stage);
                instance.name = job.name;
                instance.GetComponent<PlayerView>().face.GetComponent<SpriteRenderer>().color = job.face;
                var variant = PrefabUtility.SaveAsPrefabAsset(instance, path);
                // The variant inherits the warrior's network ID until it is hashed again from its own asset ID.
                validate.Invoke(variant.GetComponent<NetworkObject>(), null);
                EditorUtility.SetDirty(variant);
                AssetDatabase.SaveAssetIfDirty(variant);
                return variant;
            }
            finally { EditorSceneManager.ClosePreviewScene(stage); }
        }).ToArray();
    }

    static string JobPrefabPath(int id) => Path.GetDirectoryName(PlayerPrefabPath).Replace('\\', '/') + "/" + Jobs[id].name + ".prefab";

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
    static void PopulateGame(Scene scene, Sprite sprite)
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

        new GameObject("PlayerSpawner").AddComponent<PlayerSpawner>().spawnPoints = new Transform[0];
    }

    // Separate from PopulateGame so a two-point Game scene from M2 grows to one point per slot.
    static void EnsureSpawnPoints(PlayerSpawner spawner)
    {
        var points = (spawner.spawnPoints ?? new Transform[0]).ToList();
        for (int slot = points.Count; slot < MatchRules.Players; slot++)
        {
            var point = new GameObject("Spawn P" + (slot + 1)).transform;
            point.SetParent(spawner.transform, false);
            point.position = new Vector3(SpawnX[slot], 0, 0);
            points.Add(point);
        }
        spawner.spawnPoints = points.ToArray();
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

    // Ground moves out of the scene into the first map prefab; GameManager instantiates the chosen map.
    static void ConnectGamePrefabs(Scene scene, GameObject[] jobPrefabs)
    {
        var roots = scene.GetRootGameObjects();
        var ground = roots.FirstOrDefault(go => go.name == "Ground");
        var map = AssetDatabase.LoadAssetAtPath<GameObject>(MapPrefabPath);
        if (map == null)
        {
            if (ground == null) throw new InvalidOperationException("Game scene has no Ground to turn into " + MapPrefabPath);
            Directory.CreateDirectory(Path.GetDirectoryName(MapPrefabPath));
            map = PrefabUtility.SaveAsPrefabAsset(ground, MapPrefabPath);
        }
        var game = roots.Select(go => go.GetComponent<GameManager>()).First(component => component != null);
        if (ground != null) Object.DestroyImmediate(ground);
        // Team member 3 appends maps 2 and 3 here, so an existing list is left alone.
        if (game.mapPrefabs == null || game.mapPrefabs.Length == 0) game.mapPrefabs = new[] { map };
        game.spawner.jobPrefabs = jobPrefabs.Select(job => job.GetComponent<NetworkObject>()).ToArray();
        EnsureSpawnPoints(game.spawner);
        EditorUtility.SetDirty(game);
        EditorUtility.SetDirty(game.spawner);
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

        int[] duel = { 0, 1, -1, -1 };
        var match = new MatchRules();
        match.Start(10, duel);
        check(match.Phase == MatchPhase.Countdown && match.Stocks[0] == 3 && match.Stocks[1] == 3 && match.Stocks[2] == 0, "match starts with a countdown and full stocks for seated players");
        check(!match.RingOut(0, 11) && match.Stocks[0] == 3, "ring-out during the countdown is ignored");
        check(!match.Tick(12.9) && match.Tick(13) && match.Phase == MatchPhase.Fighting, "countdown ends after three seconds");
        check(match.RingOut(0, 14) && match.Stocks[0] == 2, "ring-out costs a stock");
        check(!match.RingOut(0, 14.5) && match.Stocks[0] == 2, "repeat report while respawning is ignored");
        check(match.RingOut(1, 14.5) && match.Stocks[1] == 2, "the guard only covers the respawning player");
        check(match.RingOut(0, 15) && match.RingOut(0, 16) && match.Phase == MatchPhase.MatchOver && match.Winner == 1, "last stock ends the match");
        check(!match.RingOut(1, 20) && match.Stocks[1] == 2, "ring-out after the match is ignored");
        check(!match.RingOut(7, 20) && !match.VoteRematch(-1) && !match.VoteRematch(2), "unknown and empty slots are rejected");
        check(!match.VoteRematch(0) && !match.VoteRematch(0) && match.VoteRematch(1), "rematch needs every player");
        match.Start(30, duel);
        check(match.Phase == MatchPhase.Countdown && match.Winner == -1 && match.Stocks[0] == 3 && match.Stocks[1] == 3, "rematch resets stocks and winner");
        check(match.Tick(33) && match.RingOut(0, 33) && match.Stocks[0] == 2, "rematch plays like a fresh match");
        check(!new MatchRules().VoteRematch(0), "no rematch vote before a match ends");

        var combat = new MatchRules();
        combat.Start(0, duel);
        check(!combat.TryAttack(0, 1) && combat.CoreHp == 0, "no attacks and no core during the countdown");
        combat.Tick(3);
        check(combat.TryAttack(0, 3) && !combat.TryAttack(0, 3.2) && combat.TryAttack(1, 3.2) && combat.TryAttack(0, 3 + CombatRules.AttackCooldown), "the attack cooldown is per player");
        check(!combat.TryAttack(2, 4) && !combat.TryAttack(-1, 4), "empty and unknown slots cannot attack");
        check(!combat.HitCore(50, 4) && !combat.Tick(14.9) && combat.Tick(15) && combat.CoreHp == CombatRules.CoreMaxHp, "the core comes online 12 s into the fight");
        check(!combat.HitCore(60, 16) && combat.CoreHp == 40 && combat.HitCore(60, 17) && combat.CoreHp == 0, "only the hit that empties the core claims it");
        check(!combat.HitCore(10, 18) && !combat.Tick(38.9) && combat.Tick(39) && combat.CoreHp == CombatRules.CoreMaxHp, "the next core forms 22 s after one breaks");
        combat.RingOut(1, 40);
        check(combat.Guarded(1, 40.5) && !combat.Guarded(1, 41) && !combat.Guarded(0, 40.5), "only the respawning player is guarded from hits");
        combat.Start(50, duel);
        check(combat.CoreHp == 0 && !combat.TryAttack(0, 51), "a rematch takes the core down again");
        check(CombatRules.InReach(Vector2.zero, 1, new Vector2(2, 1), CombatRules.Range, CombatRules.Height), "a target in front is hit");
        check(!CombatRules.InReach(Vector2.zero, -1, new Vector2(2, 0), CombatRules.Range, CombatRules.Height), "a target behind is missed");
        check(!CombatRules.InReach(Vector2.zero, 1, new Vector2(2.2f, 0), CombatRules.Range, CombatRules.Height)
            && !CombatRules.InReach(Vector2.zero, 1, new Vector2(1, 1.6f), CombatRules.Range, CombatRules.Height), "targets out of range or height are missed");
        var standing = new Vector2(0, -1.2f);
        check(!CombatRules.InReach(standing, 1, CombatRules.CorePosition, CombatRules.Range + .3f, CombatRules.CoreHeight)
            && CombatRules.InReach(standing + Vector2.up * 1.5f, 1, CombatRules.CorePosition, CombatRules.Range + .3f, CombatRules.CoreHeight), "the core takes a jump to reach");
        var weak = ArenaSimulation.TrainingLaunch(CombatRules.Damage, CombatRules.Force, 1, false);
        var strong = ArenaSimulation.TrainingLaunch(120, CombatRules.Force, -1, false);
        check(weak.x > 0 && strong.x < -weak.x && strong.y > weak.y && CombatRules.Stun(strong) > CombatRules.Stun(weak), "higher damage launches farther and stuns longer");

        // Ring-outs one second apart, past the respawn guard.
        Action<MatchRules, int, double> knockOut = (rules, slot, from) => { for (int fall = 0; fall < 3; fall++) rules.RingOut(slot, from + fall); };
        var ffa = new MatchRules();
        ffa.Start(0, new[] { 0, 1, 2, 3 });
        check(ffa.Stocks.All(stocks => stocks == 3), "four players start with full stocks");
        ffa.Tick(3);
        knockOut(ffa, 0, 4);
        check(ffa.Phase == MatchPhase.Fighting && ffa.Stocks[0] == 0, "free-for-all goes on after the first player is out");
        check(!ffa.RingOut(0, 10) && ffa.Stocks[0] == 0, "a player out of stocks is ignored");
        knockOut(ffa, 1, 10);
        check(ffa.Phase == MatchPhase.Fighting, "free-for-all goes on with two left");
        knockOut(ffa, 3, 20);
        check(ffa.Phase == MatchPhase.MatchOver && ffa.Winner == 2, "last survivor wins free-for-all");
        check(!ffa.VoteRematch(0) && !ffa.VoteRematch(1) && !ffa.VoteRematch(2) && ffa.VoteRematch(3), "rematch needs every seated player, out or not");

        var uneven = new MatchRules();
        uneven.Start(0, new[] { 0, 1, 0, -1 });
        uneven.Tick(3);
        knockOut(uneven, 0, 4);
        check(uneven.Phase == MatchPhase.Fighting, "a team fights on while a teammate survives");
        knockOut(uneven, 1, 10);
        check(uneven.Phase == MatchPhase.MatchOver && uneven.Winner == 0, "the team with a survivor wins 2 v 1");
        var solo = new MatchRules();
        solo.Start(0, new[] { 0, 1, 0, -1 });
        solo.Tick(3);
        knockOut(solo, 1, 4);
        check(solo.Phase == MatchPhase.MatchOver && solo.Winner == 0, "the lone player losing ends 2 v 1");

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
        // shortcut: with one map only "same map keeps ready" runs; add "map change clears all ready" once MapCount > 1.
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

        var player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        check(player != null, "player prefab exists");
        check(player.GetComponent<NetworkTransform>().AuthorityMode == NetworkTransform.AuthorityModes.Owner, "owner moves the player");
        check(player.GetComponent<NetworkRigidbody2D>() != null && player.GetComponent<PlayerNetworkState>() != null, "player network components");
        var registered = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(PrefabsPath);
        var jobs = Jobs.Select((_, id) => AssetDatabase.LoadAssetAtPath<GameObject>(JobPrefabPath(id))).ToArray();
        check(jobs.All(job => job != null && registered.Contains(job)), "job prefabs are registered");
        var hashes = jobs.Select(job => new SerializedObject(job.GetComponent<NetworkObject>()).FindProperty("GlobalObjectIdHash").uintValue).ToArray();
        check(hashes.All(hash => hash != 0) && hashes.Distinct().Count() == hashes.Length, "job prefabs have their own network IDs");
        check(ReadScene(GamePath, scene =>
        {
            var game = scene.GetRootGameObjects().Select(go => go.GetComponent<GameManager>()).First(component => component != null);
            return game.mapPrefabs.Length == LobbyRules.MapCount && game.mapPrefabs.All(map => map != null)
                && game.spawner.jobPrefabs.Length == LobbyRules.JobCount && game.spawner.jobPrefabs.All(job => job != null)
                && game.spawner.spawnPoints.Length == MatchRules.Players && game.spawner.spawnPoints.All(point => point != null);
        }), "Game scene has one map per MapCount, one prefab per job and one spawn point per slot");
        check(ReadScene(LobbyPath, scene => scene.GetRootGameObjects().Any(go => go.GetComponent<LobbyManager>() != null
            && new SerializedObject(go.GetComponent<NetworkObject>()).FindProperty("GlobalObjectIdHash").uintValue != 0)), "Lobby scene has a LobbyManager with a network ID");

        Directory.CreateDirectory("Builds");
        File.WriteAllText("Builds/network-checks.txt", checks + " checks passed");
        Debug.Log("Core Brawl: " + checks + " network checks passed.");
    }
}
