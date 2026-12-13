using System;
using System.IO;
using CoreBrawl;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class KainCombatIntegrationChecks
{
    static KainCombatIntegrationChecks() { EditorApplication.update+=Poll; }
    static void Poll()
    {
        if(EditorApplication.isPlaying && File.Exists("Temp/KainCombat.preview-request"))
        {
            string mode;
            try { mode=File.ReadAllText("Temp/KainCombat.preview-request").Trim(); File.Delete("Temp/KainCombat.preview-request"); }
            catch(IOException) { return; }
            PreviewUltimate();
            if(mode=="rush" && TrainingRoom.Instance!=null)
            {
                var room=TrainingRoom.Instance;
                for(int i=0;i<90 && room.Simulation.state.players[0].actionAge<.85f;i++) room.Step(default,1f/60);
                EditorApplication.isPaused=true;
            }
        }
        if(EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists("Temp/KainCombat.request")) return;
        File.Delete("Temp/KainCombat.request");
        try { Run(); File.WriteAllText("Temp/KainCombat.result","PASS"); }
        catch(Exception e) { File.WriteAllText("Temp/KainCombat.result",e.ToString()); Debug.LogException(e); }
    }
    [MenuItem("Core Brawl/Preview Ultimate In Playing Training Room")]
    public static void PreviewUltimate()
    {
        if(!EditorApplication.isPlaying) return;
        var room=TrainingRoom.Instance;
        if(room==null)
        {
            foreach(var owner in Resources.FindObjectsOfTypeAll<ModeSelectionScreen>())
                if(owner.gameObject.scene.IsValid()) { room=TrainingRoom.Open(owner); break; }
        }
        if(room==null) return;
        if(!room.WarriorSelected) room.ToggleWarriorSelection();
        if(!room.InArena) room.EnterRoom();
        room.SetBot(false);
        var state=room.Simulation.state; state.phase=2;
        state.players[0].x=0; state.players[1].x=2;
        state.players[0].ultimate=true;
        room.Step(new Controls(0,ArenaSimulation.Ultimate),1f/60);
    }
    [MenuItem("Core Brawl/Check Kain Combat Integration")]
    public static void Run()
    {
        const string folder="Assets/Resources/KainCombat";
        if(!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Resources","KainCombat");
        string path=folder+"/Art_KainCombat.asset";
        var art=AssetDatabase.LoadAssetAtPath<KainCombatArt>(path);
        if(art==null) { art=ScriptableObject.CreateInstance<KainCombatArt>(); AssetDatabase.CreateAsset(art,path); }
        string[] names={"ComboSlash","ComboSecond","ComboRise","ComboFinish","SideSmash","UpSmash","DownSmash","UltimateOpening","UltimateRush","UltimateFinish"};
        art.effects=new Texture2D[names.Length];
        for(int i=0;i<names.Length;i++) art.effects[i]=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/KainComboFX/Sprite_"+names[i]+".png");
        art.roll=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/KainComboFX/Sprite_KainDoubleJump.png");
        art.hurt=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/KainComboFX/Sprite_KainUltimateHurt.png");
        var inkFx=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/KainComboFX/Sprite_KainInkFX.png");
        var backdrop=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/KainComboFX/Image_KainSunderedSun.png");
        Check(inkFx!=null && inkFx.width==2*768 && inkFx.height==2*512 &&
            UnityEngine.Experimental.Rendering.GraphicsFormatUtility.HasAlphaChannel(inkFx.graphicsFormat),
            "Kain ink sheet needs four transparent 768x512 cells");
        Check(backdrop!=null && Mathf.Abs(backdrop.width-backdrop.height*16f/9f)<=2f,"Sundered Sun 16:9 backdrop");
        art.inkFx=inkFx;
        art.ultimateBackdrop=backdrop;
        EditorUtility.SetDirty(art); AssetDatabase.SaveAssets();
        Check(art.IsReady,"All ten effects and both pose sheets referenced for builds");
        foreach(int job in new[]{0,ArenaSimulation.VesperJob})
        {
            var caster=new Fighter { job=job, action=job==0 ? ArenaSimulation.UltimateAction : ArenaSimulation.CrossSealAction, ultimateConnected=true };
            var match=new MatchState { phase=2, players=new[]{new Fighter(),new Fighter(),new Fighter(),caster} };
            Check(KainVfxTimeline.DuelCaster(match)==null,"Four active fighters retain the arena camera and HUD");
            match.players[0].stocks=0;
            match.players[1].respawning=true;
            Check(KainVfxTimeline.DuelCaster(match)==null,"A third fighter respawning still needs the arena");
            match.players[1].stocks=0;
            Check(KainVfxTimeline.DuelCaster(match)==caster,"The last two fighters can use the cinematic camera");
            match.phase=3;
            Check(KainVfxTimeline.DuelCaster(match)==null,"Results must release the cinematic camera");
        }
        for(int hit=0;hit<4;hit++)
        {
            var previous=KainVfxTimeline.Slash(hit,0);
            for(int ms=1;ms<310;ms++)
            {
                var current=KainVfxTimeline.Slash(hit,ms*.001f);
                if(previous.alpha>0 && current.alpha>0)
                {
                    Check(Vector2.Distance(previous.offset,current.offset)<.12f,"Combo trail has no pose-boundary teleport");
                    Check(Mathf.Abs(previous.angle-current.angle)<6,"Combo trail angle changes continuously");
                }
                previous=current;
            }
        }
        for(int layer=0;layer<4;layer++)
        {
            float age=layer==0?.2f:layer==3?2.41f:.69f;
            var right=KainVfxTimeline.Ultimate(layer,age,1,true,1);
            var left=KainVfxTimeline.Ultimate(layer,age,1,true,-1);
            Check(right.alpha>0 && right.size==left.size && right.angle==-left.angle,"Shared ultimate layers mirror consistently");
        }
        for(int direction=-1;direction<=1;direction+=2)
        for(int hit=1;hit<=8;hit++)
        for(int ms=0;ms<=130;ms++)
        {
            float age=.65f+(hit-1)*.19f+ms*.001f;
            var main=KainVfxTimeline.Ultimate(1,age,hit,true,direction);
            var echo=KainVfxTimeline.Ultimate(2,age,hit,true,direction);
            if(main.alpha>0 || echo.alpha>0)
            {
                var chest=new Vector2(0,1.2f)+KainVfxTimeline.RushRecoil(age,hit,direction);
                Check(Vector2.Distance(main.offset,chest)<.0001f && main.offset==echo.offset,"Every rush angle and echo stays on the victim chest");
            }
        }
        var sim=Fresh(); var p=sim.state.players[0]; var t=sim.state.players[1];
        Tick(sim,ArenaSimulation.Attack); Check(t.damage==0,"No anticipation damage");
        Tick(sim,0,3); Tick(sim,ArenaSimulation.Attack); Tick(sim,0); Tick(sim,ArenaSimulation.Attack); Tick(sim,0); Tick(sim,ArenaSimulation.Attack);
        Tick(sim,0,90);
        Check(t.damage==42 && p.action==0,"Four queued hits land once each and finish");
        sim=Fresh(); p=sim.state.players[0]; t=sim.state.players[1];
        Tick(sim,ArenaSimulation.Jump); Tick(sim,0,2); Tick(sim,ArenaSimulation.Jump);
        Check(p.jumps==2 && p.rollAge>=0,"Second jump uses roll");
        Tick(sim,0); Tick(sim,ArenaSimulation.Jump); Check(p.jumps==2,"Third jump rejected");
        sim=Fresh(); p=sim.state.players[0];
        Tick(sim,ArenaSimulation.UpSmash); Tick(sim,0,12); Check(p.vy>0 && p.recoveryUsed,"Up smash launches");
        Tick(sim,0,28); p.specialCD=0; Tick(sim,ArenaSimulation.UpSmash);
        Check(p.action!=ArenaSimulation.UpSmashAction,"Recovery cannot repeat before landing");
        Tick(sim,0,180); Check(!p.recoveryUsed,"Landing restores recovery");
        sim=Fresh(); p=sim.state.players[0]; t=sim.state.players[1]; p.y=3; p.grounded=false;
        Tick(sim,ArenaSimulation.DownSmash); Tick(sim,0,8); Check(t.damage==0 && p.diving,"Air down smash waits for ground");
        Tick(sim,0,80); Check(t.damage==24 && !p.diving,"Landing triggers one down smash");
        sim=Fresh(); p=sim.state.players[0]; t=sim.state.players[1];
        Tick(sim,ArenaSimulation.Ultimate); Check(p.action==0,"Ultimate requires core");
        Tick(sim,0); p.ultimate=true; Tick(sim,ArenaSimulation.Ultimate);
        Check(!p.ultimate && p.action==ArenaSimulation.UltimateAction,"Core consumed on activation");
        Check(KainVfxTimeline.KeepsArenaDim(p),"Dark map remains during ultimate after core consumption");
        Tick(sim,0,16); Check(t.capturedBy==0 && t.damage==12,"First hit captures");
        string snapshot=JsonUtility.ToJson(sim.state);
        Check(JsonUtility.FromJson<MatchState>(snapshot).players[1].capturedBy==0,"Capture survives snapshot serialization");
        Tick(sim,0,230); Check(t.capturedBy<0 && t.damage==68 && p.action==0,"Eight hits finish and release target");
        sim=Fresh(8); p=sim.state.players[0]; p.ultimate=true;
        Tick(sim,ArenaSimulation.Ultimate); Tick(sim,0,60);
        Check(!p.ultimate && p.action==0 && sim.state.players[1].damage==0,"Miss consumes core and ends without capture");
        Check(!KainVfxTimeline.KeepsArenaDim(p),"Dark map releases after miss ends");
        sim=Fresh(-2); p=sim.state.players[0]; p.face=-1; p.ultimate=true;
        Tick(sim,ArenaSimulation.Ultimate); Tick(sim,0,190);
        Check(sim.state.players[1].damage==68 && sim.state.players[1].vx<0,"Left-facing finisher launches left");
        sim=Fresh(); p=sim.state.players[0]; t=sim.state.players[1]; t.invincible=1; p.ultimate=true;
        Tick(sim,ArenaSimulation.Ultimate); Tick(sim,0,60); Check(t.damage==0 && t.capturedBy<0,"Invulnerable target cannot be captured");
        sim=Fresh(); p=sim.state.players[0]; t=sim.state.players[1]; t.face=-1;
        for(int i=0;i<20;i++) sim.Tick(1f/60,new Controls(0,i==0?ArenaSimulation.Attack:0),new Controls(0,ArenaSimulation.Shield));
        Check(t.damage==0,"Front shield blocks melee");
        sim=Fresh(); sim.floatingCore=true; sim.state.coreTimer=0; sim.state.players[0].ultimate=true;
        Tick(sim,0,60); Check(sim.state.coreHP==0 && sim.state.coreWindup==0,"Held ultimate suppresses core spawn");
        sim=Fresh(); p=sim.state.players[0]; p.ultimate=true;
        Tick(sim,ArenaSimulation.Ultimate);
        var rushPoses=new System.Collections.Generic.HashSet<int>();
        for(int frame=0;frame<240;frame++)
        {
            float age=p.actionAge;
            int pose=KainCombatArt.Pose(p);
            bool frozen=sim.state.hitStop>1f/60;
            Tick(sim,0);
            if(frozen && p.action==ArenaSimulation.UltimateAction)
                Check(p.actionAge==age && KainCombatArt.Pose(p)==pose,"Hit-stop holds attack pose and effect clock together");
            if(p.action==ArenaSimulation.UltimateAction && p.actionAge>=.65f && p.actionAge<2.15f)
            {
                Check(p.x<p.ultimateX && sim.state.players[1].capturedBy==0,"Rush stays on one side of the captured victim");
                rushPoses.Add(KainCombatArt.Pose(p));
            }
        }
        Check(rushPoses.Contains(14) && rushPoses.Contains(15) && rushPoses.Contains(16) && rushPoses.Contains(20),"All four rush contact silhouettes appear in live simulation");
        // Existing suites keep the legacy simulation and arena/core rules covered.
        KainComboFxPreview.CheckManualSimulation(); KainUltimatePreview.CheckSimulation();
        WarriorTrainingChecks.RunChecks(); InkArenaChecks.RunChecks(); UltimateCoreChecks.RunChecks();
        Debug.Log("Kain combat integration PASS: controls, combo, recovery, landing, capture, serialization, shield and legacy checks");
    }
    static ArenaSimulation Fresh(float targetX=2)
    {
        var sim=new ArenaSimulation {training=true,kainCombat=true};
        sim.state.phase=2; sim.state.map=InkArenaLayout.MapId; sim.state.coreTimer=999;
        sim.state.players[0].x=0; sim.state.players[1].x=targetX;
        foreach(var p in sim.state.players) { p.y=-1.35f; p.grounded=true; p.invincible=0; p.stocks=99; }
        return sim;
    }
    static void Tick(ArenaSimulation sim,int buttons,int count=1)
    { for(int i=0;i<count;i++) sim.Tick(1f/60,new Controls(0,buttons),default); }
    static void Check(bool condition,string message) { if(!condition) throw new Exception("Kain integration: "+message); }
}
