using System;
using System.IO;
using System.Linq;
using CoreBrawl;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// The marker lets an already-open Editor build without closing the user's session.
[InitializeOnLoad]
public static class CoreBrawlBuild
{
    static CoreBrawlBuild() { EditorApplication.update += Poll; }
    static void Poll()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!File.Exists("Temp/CoreBrawl.build-request")) return;
        File.Delete("Temp/CoreBrawl.build-request"); Build();
    }
    [MenuItem("Core Brawl/Build Windows Prototype")]
    public static void Build() => BuildAt("Builds/Windows");
    [MenuItem("Core Brawl/Build Windows Prototype (Development)")]
    public static void BuildDevelopment() => BuildAt("Builds/Windows", development: true);
    public static void BuildAt(string folder, bool development = false)
    {
        try
        {
            RunChecks();
            WarriorTrainingChecks.RunChecks();
            InkArenaChecks.RunChecks();
            VesperTrainingChecks.RunChecks();
            GameAudioChecks.RunChecks();
            OrinTrainingChecks.RunChecks();
            RuanTrainingChecks.RunChecks();
            TaekTrainingChecks.RunChecks();
            LanGameIntegrationSetup.CheckSelection();
            OwnerMovementChecks.Run();
            TitleIntroChecks.RunChecks();
            CoreBrawlNetworkSetup.RunChecks();
            PlayerSettings.productName = "Core Brawl";
            PlayerSettings.companyName = "Core Brawl Team";
            PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.runInBackground = true;
            Directory.CreateDirectory(folder);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                locationPathName = folder+"/CoreBrawl.exe", target = BuildTarget.StandaloneWindows64,
                options = development ? BuildOptions.Development : BuildOptions.None
            });
            File.WriteAllText("Builds/build-result.txt", report.summary.result + "\nErrors: " + report.summary.totalErrors + "\nSize: " + report.summary.totalSize);
            if (report.summary.result != BuildResult.Succeeded) throw new Exception("Build failed: " + report.summary.result);
        }
        catch (Exception e)
        {
            Directory.CreateDirectory("Builds");
            File.WriteAllText("Builds/build-result.txt", e.ToString());
            Debug.LogException(e);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
    [MenuItem("Core Brawl/Run Simulation Checks")]
    public static void RunChecks()
    {
        int checks = 0;
        Action<bool,string> check = (ok,name) => { if (!ok) throw new Exception("Simulation check failed: " + name); checks++; };
        var sim = new ArenaSimulation { training = true, kainCombat = true };
        sim.state.map = InkArenaLayout.MapId;
        sim.StartMatch();
        for (int i=0;i<200;i++) sim.Tick(1f/60,default,default);
        check(sim.state.phase == 2,"countdown begins combat");
        sim.state.players[0].x = -1; sim.state.players[0].y = -1.35f; sim.state.players[0].grounded = true; sim.state.players[0].invincible = 0;
        sim.state.players[1].x = .5f; sim.state.players[1].y = -1.35f; sim.state.players[1].grounded = true; sim.state.players[1].invincible = 0;
        sim.Tick(1f/60,new Controls(0,ArenaSimulation.Attack),default);
        for (int i=0;i<16;i++) sim.Tick(1f/60,default,default);
        check(sim.state.players[1].damage > 0 && sim.state.players[1].vx > 0,"attack damages and knocks back");
        sim.state.players[1].x=InkArenaLayout.RingoutX+1; sim.Tick(1f/60,default,default);
        check(sim.state.players[1].stocks == 2 && sim.state.players[1].damage == 0,"ring-out consumes stock and resets damage");
        check(sim.state.players[1].invincible>0,"respawn protection");
        sim.state.coreHP=5; sim.state.coreX=0; sim.state.coreY=-1.35f;
        sim.state.players[0].x=-1; sim.state.players[0].y=-1.35f; sim.state.players[0].vy=0; sim.state.players[0].face=1; sim.state.players[0].action=0;
        sim.Tick(1f/60,new Controls(0,ArenaSimulation.Attack),default);
        for (int i=0;i<20;i++) sim.Tick(1f/60,default,default);
        check(sim.state.coreHP==0 && sim.state.players[0].ultimate,"core final hit grants ultimate");
        sim.Tick(1f/60,new Controls(0,ArenaSimulation.Ultimate),default);
        check(!sim.state.players[0].ultimate && sim.state.players[0].action==ArenaSimulation.UltimateAction,"ultimate is consumed");
        sim.state.players[1].stocks=1; sim.state.players[1].x=InkArenaLayout.RingoutX+1; sim.Tick(1f/60,default,default);
        check(sim.state.phase==3 && sim.state.winner==0,"last stock ends match");
        check(sim.state.players[0].placement==1 && sim.state.players[1].placement==2,"duel placements");
        var ranked = new ArenaSimulation { training = true, kainCombat = true };
        ranked.state.map = InkArenaLayout.MapId;
        ranked.StartMatch(4);
        ranked.state.phase=2;
        for(int slot=3;slot>=1;slot--)
        {
            ranked.state.players[slot].stocks=1;
            ranked.state.players[slot].x=InkArenaLayout.RingoutX+1;
            ranked.Tick(1f/60,default,default);
            check(ranked.state.players[slot].placement==slot+1,"four-player elimination order");
        }
        ranked.StartMatch(4);
        ranked.state.phase=2;
        ranked.state.players[2].stocks=ranked.state.players[3].stocks=0;
        for(int slot=0;slot<2;slot++) { ranked.state.players[slot].stocks=1; ranked.state.players[slot].x=InkArenaLayout.RingoutX+1; }
        ranked.Tick(1f/60,default,default);
        check(ranked.state.winner==-1 && ranked.state.players[0].placement==1 && ranked.state.players[1].placement==1
            && ranked.state.players[2].placement==0,"draw excludes unused seats");
        check(Resources.Load<Texture2D>("Victory/Image_GameSet")!=null && Shader.Find("CoreBrawl/UI/PaperTear")!=null,"victory assets");
        foreach (var hero in new[] { "Kain", "Vesper", "Orin", "Ruan", "Taek" })
        {
            var clip = Resources.Load<UnityEngine.Video.VideoClip>($"Victory/Clip_{hero}Victory");
            check(clip != null && clip.frameCount > 1, hero + " victory clip");
            foreach (var pose in new[] { "Opening", "Final" })
            {
                var image = Resources.Load<Texture2D>($"Victory/Image_{hero}{pose}");
                check(image != null && image.width * clip.height == image.height * clip.width, hero + " victory " + pose);
            }
            check(Resources.Load<Texture2D>($"Victory/Poster/Image_{hero}") != null, hero + " victory name");

            // Kain's original portraits have no character prefix.
            string prefix = hero == "Kain" ? "" : hero;
            for (int place = 2; place <= 4; place++)
            {
                var portrait = Resources.Load<Texture2D>($"Victory/Poster/Image_{prefix}Portrait{place}");
                check(portrait != null && UnityEngine.Experimental.Rendering.GraphicsFormatUtility.HasAlphaChannel(portrait.graphicsFormat),
                    hero + " transparent portrait " + place);
            }
        }
        foreach (var part in new[] { "Hero", "TornResults", "Rule", "Winner", "HostMark", "Return",
            "Rank1", "Rank2", "Rank3", "Rank4", "Player1", "Player2", "Player3", "Player4", "Com", "Dummy",
            "WinnerPlayer2", "WinnerPlayer3", "WinnerPlayer4", "WinnerCom", "WinnerDummy", "Draw", "Rematch", "Select" })
            check(Resources.Load<Texture2D>("Victory/Poster/Image_" + part) != null, "victory poster " + part);
        sim.Lobby(); check(sim.state.phase==0 && !sim.state.players[0].ready,"rematch resets readiness");
        foreach (int job in new[] { 0, ArenaSimulation.VesperJob, ArenaSimulation.OrinJob, ArenaSimulation.RuanJob, ArenaSimulation.TaekJob })
        {
            sim = new ArenaSimulation { training = true, kainCombat = true };
            sim.state.map = InkArenaLayout.MapId;
            sim.state.players[0].job = job;
            sim.StartMatch(); sim.state.phase = 2;
            sim.state.players[0].invincible = 0; sim.state.players[1].invincible = 0;
            for (int t = 0; t < 1800 && sim.state.phase == 2; t++) sim.Tick(1f / 60, sim.Bot(0), sim.Bot(1));
            check(!float.IsNaN(sim.state.players[0].x) && sim.state.eventId > 0, "bot match fighter " + job);
        }
        Directory.CreateDirectory("Builds"); File.WriteAllText("Builds/simulation-checks.txt",checks + " checks passed");
        Debug.Log("Core Brawl: " + checks + " simulation checks passed.");
    }
}
