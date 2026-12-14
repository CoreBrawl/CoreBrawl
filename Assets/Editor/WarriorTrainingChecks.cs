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
        var sim = new ArenaSimulation { training=true }; sim.state.map=InkArenaLayout.MapId; sim.StartMatch(); sim.state.phase=2; sim.state.coreTimer=99999;
        for (int i=0;i<2;i++) { var p=sim.state.players[i]; p.x=i==0?0:targetX; p.y=-1.35f; p.grounded=true; p.invincible=0; }
        return sim;
    }
    static void Wait(ArenaSimulation sim,int frames) { for(int i=0;i<frames;i++) sim.Tick(dt,default,default); }

    static void CheckUpperRingout()
    {
        var sim=Fresh();
        var fighter=sim.state.players[1];
        fighter.y=InkArenaLayout.RingoutTop; fighter.vy=28*dt;
        sim.Tick(dt,default,default);
        Check(fighter.stocks==3 && sim.state.ringouts.Count==0,"ceiling is inclusive");
        fighter.vy=8;
        sim.Tick(dt,default,default);
        Check(fighter.stocks==2 && fighter.respawning && sim.state.ringouts.Count==1 &&
            sim.state.ringouts[0].y>sim.RingoutTop && sim.state.pulses[0].y==sim.RingoutTop,
            "crossing ceiling triggers one top burst and respawn");
        foreach(int job in new[]{ArenaSimulation.OrinJob,ArenaSimulation.RuanJob,ArenaSimulation.TaekJob})
        {
            sim=Fresh(); sim.kainCombat=true;
            var attacker=sim.state.players[0];
            attacker.job=job;
            fighter=sim.state.players[1];
            attacker.y=fighter.y=3.2f; // Center platform.
            fighter.damage=60;
            sim.Tick(dt,new Controls(0,ArenaSimulation.UpSmash),default);
            float peak=fighter.y;
            for(int i=0;i<180;i++)
            {
                sim.Tick(dt,default,default);
                peak=Mathf.Max(peak,fighter.y);
            }
            Check(peak>11 && peak<sim.RingoutTop && fighter.stocks==3 && fighter.grounded,
                $"job {job}: up smash clears old limit and lands (peak {peak:F2})");
        }
    }

    // Issue #34: four seats must start and respawn apart, each facing the center.
    static void CheckFourPlayerSeats()
    {
        var sim = new ArenaSimulation { training=true, kainCombat=true }; sim.state.map=InkArenaLayout.MapId; sim.StartMatch(4);
        void CheckSeats(string moment)
        {
            var seen = new HashSet<float>();
            foreach (var p in sim.state.players)
            {
                seen.Add(p.x);
                Check(p.face == (p.x < 0 ? 1 : -1), moment+": every fighter faces the center");
            }
            Check(seen.Count == 4, moment+": four distinct positions");
        }
        CheckSeats("four-player start");
        sim.state.phase=2;
        foreach (var p in sim.state.players) p.x=InkArenaLayout.RingoutX+1;
        sim.Tick(dt,new Controls[4]);
        Check(Array.TrueForAll(sim.state.players,p => p.stocks==2 && p.respawning),"all four ring out once");
        CheckSeats("four-player respawn");

        // A LAN leaver is knocked out like a last ring-out: ranked last, and the match ends once one fighter is left.
        var duel = new ArenaSimulation { training=true, kainCombat=true }; duel.state.map=InkArenaLayout.MapId; duel.StartMatch(3); duel.state.phase=2;
        duel.Eliminate(2);
        duel.Tick(dt,new Controls[3]);
        Check(duel.state.phase==2 && duel.state.players[2].placement==3,"a leaver drops to last place and the match goes on");
        duel.Eliminate(1);
        duel.Tick(dt,new Controls[3]);
        Check(duel.state.phase==3 && duel.state.winner==0 && duel.state.players[1].placement==2,"the last fighter standing wins after leaves");
    }

    [MenuItem("Core Brawl/Check Warrior Training")]
    public static void RunChecks()
    {
        passed.Clear();
        CheckUpperRingout();
        CheckFourPlayerSeats();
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
        for(int player=0;player<2;player++)
        {
            sim=Fresh();
            Check(sim.state.players[player].stocks==3,"training starts with three stocks");
            for(int remaining=2;remaining>=0;remaining--)
            {
                sim.state.players[player].x=InkArenaLayout.RingoutX+1; sim.Tick(dt,default,default);
                Check(sim.state.players[player].stocks==remaining,"ring-out consumes exactly one stock");
                Check(sim.state.phase==(remaining>0 ? 2 : 3),"last stock ends the match");
                if(remaining>0) Check(sim.state.players[player].action==0 && sim.state.players[player].damage==0,"respawn clears attacks and damage");
            }
            Check(sim.state.winner==1-player,"surviving fighter wins");
            float endTime=sim.state.time;
            sim.Tick(dt,new Controls(1,ArenaSimulation.Attack),default);
            Check(sim.state.players[player].stocks==0 && sim.state.time==endTime,"finished match cannot consume more stocks or advance time");
            sim.StartMatch();
            Check(sim.state.players[0].stocks==3 && sim.state.players[1].stocks==3 && sim.state.phase==1,"restart restores three stocks and countdown");
        }
        sim=Fresh(); sim.training=false; sim.state.players[0].stocks=1; sim.state.players[0].x=InkArenaLayout.RingoutX+1; sim.Tick(dt,default,default);
        Check(sim.state.phase==3,"stock rules remain intact outside training");
        // Regression: the old bot attacked at 2.5 while its actual reach was only 2.1.
        sim=Fresh(2.3f); sim.state.players[0].specialCD=99;
        var bot=sim.Bot(0);
        Check(bot.move>0 && (bot.buttons&ArenaSimulation.Attack)==0,"bot approaches from outside slash range instead of freezing to swing");
        for(int f=0;f<90;f++) sim.Tick(dt,sim.Bot(0),default);
        Check(sim.state.players[1].damage>0,"bot closes the former dead zone and lands an attack");
        sim=Fresh(1); sim.state.players[1].y=2; sim.state.players[0].ultimate=true;
        bot=sim.Bot(0);
        Check((bot.buttons&(ArenaSimulation.Attack|ArenaSimulation.Special|ArenaSimulation.Ultimate))==0,"bot rejects attacks on a different floor");
        sim=Fresh(-1); sim.state.players[0].face=1;
        bot=sim.Bot(0);
        Check(sim.state.players[0].face==-1 && (bot.buttons&ArenaSimulation.Attack)!=0,"bot faces a nearby opponent before attacking");
        sim=Fresh(1.7f); sim.state.players[1].vx=8; sim.state.players[0].specialCD=99;
        Check((sim.Bot(0).buttons&ArenaSimulation.Attack)==0,"bot accounts for a target leaving range during windup");
        sim=Fresh(10); sim.state.players[0].x=9; sim.state.players[0].face=1;
        Check(sim.Bot(0).move>=0,"bot can fight on the expanded outer floor");
        sim=Fresh(); sim.state.players[0].x=14; sim.Tick(dt,default,default);
        Check(sim.state.players[0].x>13,"expanded arena does not use the old horizontal ring-out boundary");
        sim=Fresh(); sim.Tick(dt,new Controls(0,ArenaSimulation.Attack),default); Wait(sim,60);
        Check(sim.state.players[1].x<2.2f,"basic hit stays close enough for follow-up combat");
        sim=Fresh(); sim.state.players[1].damage=500;
        sim.Tick(dt,new Controls(0,ArenaSimulation.Attack),default); Wait(sim,60);
        Check(sim.state.players[1].x>2.3f && sim.state.players[1].damage==513,"high percent increases training knockback");
        float previousSpeed=0,previousDistance=0;
        foreach(float percent in new[]{0f,50f,100f,200f})
        {
            var launch=ArenaSimulation.TrainingLaunch(percent,10,1,false);
            Check(launch.x>previousSpeed,"finisher launch grows with percent"); previousSpeed=launch.x;
            Check(ArenaSimulation.TrainingLaunch(percent,10,-1,false).x==-launch.x,"launch direction mirrors");
            sim=Fresh(0); sim.state.players[0].x=-10; sim.state.players[1].damage=percent;
            sim.state.shots.Add(new Shot {owner=0,x=0,y=-1.35f,radius=.3f,damage=18,force=10,vx=1,life=1});
            sim.Tick(dt,default,default); Wait(sim,20);
            Check(sim.state.players[1].x>previousDistance,"actual travel distance grows with percent");
            previousDistance=sim.state.players[1].x;
        }
        sim=Fresh(); sim.state.players[1].stocks=1; sim.state.players[1].y=-8;
        sim.Tick(dt,default,default);
        Check(sim.state.phase==3 && sim.state.ringouts.Count==1,"final stock creates a knockout burst");
        float finishedTime=sim.state.time;
        Wait(sim,24);
        Check(sim.state.ringouts.Count==1 && sim.state.ringouts[0].age<.2f,"final knockout slows the burst");
        Wait(sim,120);
        Check(sim.state.ringouts.Count==0 && sim.state.time==finishedTime,"knockout effect expires even after match ends");
        foreach(float side in new[]{-1f,1f})
        {
            sim=Fresh();
            var fighter=sim.state.players[0];
            fighter.x=side*(InkArenaLayout.RingoutX-.1f);
            sim.Tick(dt,default,default);
            Check(fighter.stocks==3 && !fighter.respawning,"fighter can recover inside the side boundary");
            fighter.x=side*(InkArenaLayout.RingoutX+.1f);
            sim.Tick(dt,default,default);
            Check(fighter.stocks==2 && sim.state.ringouts.Count==1 && sim.state.pulses.Count==1 &&
                sim.state.pulses[0].x==side*InkArenaLayout.RingoutX,"side knockout flashes at the correct arena boundary");
        }
        sim=Fresh(); sim.state.players[0].x=InkArenaLayout.RingoutX+1; sim.Tick(dt,default,default);
        var returning=sim.state.players[0];
        Check(returning.respawning && returning.y==8.5f && returning.stocks==2,"respawn starts above arena on platform");
        float lastY=returning.y;
        for(int f=0;f<120;f++)
        {
            sim.Tick(dt,new Controls(1,ArenaSimulation.Attack|ArenaSimulation.Jump|ArenaSimulation.Special),default);
            Check(returning.y<=lastY+.001f && returning.y>=4.5f,"platform descends monotonically"); lastY=returning.y;
        }
        Check(returning.respawning && returning.invincible>0 && returning.x==-4 && returning.action==0 && returning.grounded,"platform locks movement and attacks throughout immunity");
        // A projectile must not damage a protected returning fighter.
        sim.state.shots.Add(new Shot {owner=1,x=returning.x,y=returning.y,radius=.5f,damage=20,force=10,life=.1f});
        sim.Tick(dt,default,default); Check(returning.damage==0,"respawn immunity rejects hits");
        for(int f=0;f<20;f++) sim.Tick(dt,default,default);
        Check(!returning.respawning && returning.invincible<=0 && returning.y<4.5f,"platform disappears and gravity resumes when immunity ends");
        sim.StartMatch(); Check(!sim.state.players[0].respawning,"new match has no respawn platform");
        sim=Fresh(); sim.training=false;
        sim.Tick(dt,new Controls(0,ArenaSimulation.Attack),default); Wait(sim,15);
        Check(sim.state.players[1].vx>8,"normal match knockback remains unchanged");
        sim=Fresh(8); var ledge=InkArenaLayout.Platforms()[1];
        sim.state.players[0].x=ledge.x; sim.state.players[0].y=ledge.y+.65f;
        sim.Tick(dt,new Controls(0,ArenaSimulation.Drop),default); Wait(sim,12);
        Check(sim.state.players[0].y<ledge.y && !sim.state.players[0].grounded,"drop input passes through an upper platform");
        Wait(sim,90);
        Check(sim.state.players[0].grounded && Mathf.Abs(sim.state.players[0].y+1.35f)<.01f,"dropping lands safely on the main floor");
        sim=Fresh(); sim.Tick(dt,new Controls(0,ArenaSimulation.Drop),default); Wait(sim,20);
        Check(sim.state.players[0].grounded,"drop input never passes through the main floor");
        sim=Fresh(); sim.Tick(dt,new Controls(0,ArenaSimulation.Jump),default);
        Check(sim.state.players[0].jumps==1 && sim.state.pulses.Count==0,"jump keeps movement without creating visual pulses");
        Wait(sim,1); sim.Tick(dt,new Controls(0,ArenaSimulation.Jump),default);
        Check(sim.state.players[0].jumps==2 && sim.state.pulses.Count==0,"double jump also creates no effect");
        sim=Fresh(); sim.Tick(dt,new Controls(0,ArenaSimulation.Attack),default);
        int lastQueued=0, maxStage=1;
        for(int f=0;f<100;f++)
        {
            var p=sim.state.players[0]; int buttons=0;
            if(p.action==ArenaSimulation.SlashAction && p.comboStep<3 && p.actionAge>=.1f && lastQueued!=p.comboStep)
            { buttons=ArenaSimulation.Attack; lastQueued=p.comboStep; }
            sim.Tick(dt,new Controls(0,buttons),default); maxStage=Mathf.Max(maxStage,p.comboStep);
        }
        Check(maxStage==3 && sim.state.players[1].damage==44,"three buffered presses connect for 13 + 13 + 18 damage");
        Check(sim.state.players[0].comboStep==0 && !sim.state.players[0].comboQueued,"finisher clears the chain and buffered input");
        sim=Fresh(); for(int f=0;f<100;f++) sim.Tick(dt,new Controls(0,ArenaSimulation.Attack),default);
        Check(sim.state.players[1].damage==13,"holding J does not automatically loop attacks or skip combo stages");
        sim=Fresh(); sim.Tick(dt,new Controls(0,ArenaSimulation.Attack),default); Wait(sim,33);
        sim.Tick(dt,new Controls(0,ArenaSimulation.Attack),default);
        Check(sim.state.players[0].comboStep==2,"short post-swing grace window accepts the next combo press");
        sim=Fresh(); sim.Tick(dt,new Controls(0,ArenaSimulation.Attack),default); Wait(sim,50);
        sim.Tick(dt,new Controls(0,ArenaSimulation.Attack),default);
        Check(sim.state.players[0].comboStep==1,"late input starts a fresh first slash");
        sim=Fresh(); sim.Tick(dt,new Controls(0,ArenaSimulation.Attack),default); Wait(sim,7);
        sim.Tick(dt,new Controls(0,ArenaSimulation.Attack),default);
        sim.state.players[1].job=1; sim.Tick(dt,default,new Controls(0,ArenaSimulation.Attack));
        Check(sim.state.players[0].comboStep==0 && !sim.state.players[0].comboQueued,"incoming hit cancels a queued combo");
        sim=Fresh(); sim.Tick(dt,new Controls(0,ArenaSimulation.Attack),default); Wait(sim,32);
        sim.Tick(dt,new Controls(0,ArenaSimulation.Special),default);
        Check(sim.state.players[0].action==ArenaSimulation.RushAction && sim.state.players[0].comboStep==0,"switching skills clears the basic combo");
        sim=Fresh(6); sim.Tick(dt,new Controls(0,ArenaSimulation.Attack),default);
        lastQueued=0;
        for(int f=0;f<95;f++)
        {
            var p=sim.state.players[0]; int buttons=0;
            if(p.action==ArenaSimulation.SlashAction && p.comboStep<3 && p.actionAge>=.1f && lastQueued!=p.comboStep)
            { buttons=ArenaSimulation.Attack; lastQueued=p.comboStep; }
            sim.Tick(dt,new Controls(0,buttons),default);
        }
        Check(sim.state.players[1].damage==0,"combo effects never bypass melee range");
        var pose=new Fighter {action=ArenaSimulation.SlashAction,comboStep=2,actionAge=.165f};
        Check(sprite.FrameAt("Slash",ArenaSimulation.SlashFrameTime(pose),false)==15,"second slash sprite contact matches its faster hit timing");
        Directory.CreateDirectory("Builds"); File.WriteAllLines("Builds/warrior-checks.txt",passed);
        Debug.Log("Warrior training: "+passed.Count+" checks passed.");
    }

    // Batch entry: keep the ink art import settings consistent with the build.
    public static void PrepareAndCheck()
    {
        AssetDatabase.Refresh();
        InkArenaChecks.PrepareTextures();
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
