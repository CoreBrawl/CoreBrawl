using System;
using System.Collections.Generic;
using System.IO;
using CoreBrawl;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class WarriorTrainingChecks
{
    static WarriorTrainingChecks() { EditorApplication.update += Poll; }
    static void Poll()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!File.Exists("Temp/Warrior.check-request")) return;
        File.Delete("Temp/Warrior.check-request");
        try { PrepareAndCheck(); File.WriteAllText("Builds/warrior-result.txt","PASS"); }
        catch(Exception e) { Directory.CreateDirectory("Builds"); File.WriteAllText("Builds/warrior-result.txt",e.ToString()); Debug.LogException(e); }
    }
    const float dt = 1f / 60;
    static readonly List<string> passed = new List<string>();
    static void Check(bool ok,string name) { if (!ok) throw new Exception("Warrior check failed: "+name); passed.Add(name); }
    static ArenaSimulation Fresh(float targetX=1)
    {
        var sim = new ArenaSimulation { training=true }; sim.StartMatch(); sim.state.phase=2; sim.state.coreTimer=99999;
        for (int i=0;i<2;i++) { var p=sim.state.players[i]; p.x=i==0?0:targetX; p.y=-1.35f; p.grounded=true; p.invincible=0; }
        return sim;
    }
    static void Wait(ArenaSimulation sim,int frames) { for(int i=0;i<frames;i++) sim.Tick(dt,default,default); }

    [MenuItem("Core Brawl/Check Warrior Training")]
    public static void RunChecks()
    {
        passed.Clear();
        var sprite=new WarriorSprite();
        Check(sprite.IsValid,"24 exported frames and 7 Aseprite tags load");
        Check(sprite.FrameAt("Slash",.245f,false)==15,"slash impact matches fourth slash frame");
        Check(sprite.FrameAt("DashSlash",.205f,false)==20,"rush impact matches extended sword frame");
        Check(sprite.FrameAt("Run",.49f,true)==6,"run loops with exported timing");
        var sim=Fresh(); sim.Tick(dt,new Controls(0,ArenaSimulation.Attack),default);
        Check(sim.state.players[1].damage==0,"slash anticipation does not hit immediately");
        Wait(sim,15); Check(sim.state.players[1].damage==13,"slash damages on impact");
        Check(sim.state.players[1].vx>0,"slash knocks target forward");
        Wait(sim,17); Check(sim.state.players[1].damage==13,"slash hits only once");
        sim=Fresh(-1); sim.Tick(dt,new Controls(0,ArenaSimulation.Attack),default); Wait(sim,16);
        Check(sim.state.players[1].damage==0,"slash misses target behind the attacker");
        sim=Fresh(-1); sim.state.players[0].face=-1; sim.Tick(dt,new Controls(0,ArenaSimulation.Attack),default); Wait(sim,16);
        Check(sim.state.players[1].damage==13 && sim.state.players[1].vx<0,"left-facing slash mirrors damage direction");
        sim=Fresh(5); sim.Tick(dt,new Controls(0,ArenaSimulation.Attack),default); Wait(sim,16);
        Check(sim.state.players[1].damage==0,"slash respects range");
        sim=Fresh(3); sim.Tick(dt,new Controls(0,ArenaSimulation.Special),default); Wait(sim,14);
        Check(sim.state.players[0].x>1 && sim.state.players[1].damage==22,"rush moves before dealing 22 damage");
        Wait(sim,20); sim.Tick(dt,new Controls(0,ArenaSimulation.Special),default);
        Check(sim.state.players[0].action==0 && sim.state.players[0].specialCD>2,"special cannot bypass cooldown");
        sim=Fresh(); sim.state.players[1].job=1;
        sim.Tick(dt,new Controls(0,ArenaSimulation.Attack),new Controls(0,ArenaSimulation.Attack)); Wait(sim,16);
        Check(sim.state.players[0].damage>0 && sim.state.players[1].damage==0,"enemy hit cancels slash during anticipation");
        sim=Fresh(); sim.state.players[1].job=1;
        sim.Tick(dt,new Controls(0,ArenaSimulation.Dash),new Controls(0,ArenaSimulation.Attack));
        Check(sim.state.players[0].damage==0 && sim.state.players[0].invincible>0,"dodge grants invulnerability");
        sim=Fresh(8); sim.state.players[0].ultimate=true;
        sim.Tick(dt,new Controls(0,ArenaSimulation.Ultimate|ArenaSimulation.Special|ArenaSimulation.Attack),default);
        Check(!sim.state.players[0].ultimate && sim.state.players[0].action==ArenaSimulation.UltimateAction,"one action wins simultaneous inputs and consumes ultimate");
        Check(sim.state.shots.Count==0,"ultimate waits for windup");
        Wait(sim,15); Check(sim.state.shots.Count==1,"ultimate releases one wave at impact");
        sim=Fresh(); sim.Tick(dt,new Controls(0,ArenaSimulation.Jump),default); Wait(sim,1); sim.Tick(dt,new Controls(0,ArenaSimulation.Jump),default);
        Check(sim.state.players[0].jumps==2,"double jump is available");
        Wait(sim,1); sim.Tick(dt,new Controls(0,ArenaSimulation.Jump),default);
        Check(sim.state.players[0].jumps==2,"third airborne jump is rejected");
        sim=Fresh(); for(int i=0;i<5;i++) { sim.state.players[0].x=20; sim.Tick(dt,default,default); }
        Check(sim.state.phase==2 && sim.state.players[0].stocks==3,"training allows unlimited ring-outs");
        Check(sim.state.players[0].action==0,"respawn clears pending attacks");
        sim=Fresh(); sim.training=false; sim.state.players[0].stocks=1; sim.state.players[0].x=20; sim.Tick(dt,default,default);
        Check(sim.state.phase==3,"stock rules remain intact outside training");
        Directory.CreateDirectory("Builds"); File.WriteAllLines("Builds/warrior-checks.txt",passed);
        Debug.Log("Warrior training: "+passed.Count+" checks passed.");
    }

    // Batch entry: import settings are explicit so nearest-neighbor sprites never get compressed.
    public static void PrepareAndCheck()
    {
        AssetDatabase.Refresh();
        var texture=AssetImporter.GetAtPath("Assets/Resources/Training/Sprite_Warrior.png") as TextureImporter;
        texture.textureType=TextureImporterType.Default; texture.filterMode=FilterMode.Point;
        texture.mipmapEnabled=false; texture.alphaIsTransparency=true; texture.npotScale=TextureImporterNPOTScale.None;
        texture.textureCompression=TextureImporterCompression.Uncompressed; texture.maxTextureSize=2048; texture.SaveAndReimport();
        var paper=AssetImporter.GetAtPath("Assets/Resources/Training/Texture_TrainingPaper.png") as TextureImporter;
        paper.mipmapEnabled=false; paper.SaveAndReimport();
        RunChecks(); CoreBrawlBuild.RunChecks(); CoreBrawlNetworkSetup.RunChecks();
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Core Brawl/Play Warrior Training")]
    public static void PlayTraining()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene("Assets/Scenes/Title.unity");
        EditorApplication.isPlaying=true;
    }
}
