using System;
using System.IO;
using CoreBrawl;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class UltimateCoreChecks
{
    static UltimateCoreChecks() { EditorApplication.update+=Poll; }
    static void Poll()
    {
        if(EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists("Temp/Core.request")) return;
        File.Delete("Temp/Core.request");
        try { RunChecks(); File.WriteAllText("Temp/Core.result","PASS"); }
        catch(Exception e) { File.WriteAllText("Temp/Core.result",e.ToString()); Debug.LogException(e); }
    }
    static void Check(bool condition,string message) { if(!condition) throw new Exception(message); }
    static ArenaSimulation Fresh()
    {
        var sim=new ArenaSimulation {training=true,floatingCore=true};
        sim.state.map=InkArenaLayout.MapId; sim.StartMatch(); sim.state.phase=2;
        sim.state.players[0].x=-10; sim.state.players[1].x=10;
        return sim;
    }
    static void Shot(ArenaSimulation sim,int owner,float damage,float direction)
    {
        sim.state.shots.Add(new Shot {owner=owner,x=sim.state.coreX-direction*.1f,y=sim.state.coreY,vx=direction,radius=.2f,damage=damage,life=1});
        sim.Tick(.01f,default,default);
    }
    static void CheckCoreSounds()
    {
        const string folder="UltimateCore/Audio/SFX_Core";
        var sim=Fresh();
        var state=sim.state;
        var sfx=new FighterSfx();
        sfx.Reset(state);
        void QuietTick()
        {
            sim.Tick(.01f,default,default);
            sfx.Observe(state,state.fighterSounds);
            Check(state.fighterSounds.Count==0,"No core sound on spawn, idle or lingering effects");
        }
        void Hit(float hp,string name,float volume,float extraDamage=0)
        {
            int count=state.fighterSounds.Count;
            if(extraDamage>0)
                state.shots.Add(new Shot {owner=1,x=state.coreX,y=state.coreY,radius=.2f,damage=extraDamage,life=1});
            Shot(sim,0,state.coreHP-hp-extraDamage,1);
            sfx.Observe(state,state.fighterSounds);
            Check(state.coreHP==hp && state.fighterSounds.Count==count+1,"One core sound per hit tick: "+name);
            var cue=state.fighterSounds[count];
            Check(cue.clip==folder+name && Mathf.Approximately(cue.volume,volume),"Core sound and gain: "+name);
            Check(FighterSfx.IsSequencedClip(cue.clip) && cue.pitch==1,"Keep the host's exact take: "+name);
            Check(Resources.Load<AudioClip>(cue.clip)!=null,"Missing core clip: "+cue.clip);
        }
        void Stage(string name,float volume,float first,float second,float third,float fourth)
        {
            Hit(first,name,volume);
            Hit(second,name+"_2",volume);
            var packet=JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(state));
            var cues=packet.fighterSounds;
            Check(cues.Count==2 && cues[0].clip==folder+name && cues[1].clip==folder+name+"_2"
                && Mathf.Approximately(cues[1].volume,volume),"Two successive hits in one LAN packet: "+name);
            state.fighterSounds.Clear();
            Hit(third,name+"_3",volume);
            Hit(fourth,name,volume);
            state.fighterSounds.Clear();
            QuietTick();
        }
        state.coreWindup=.005f;
        QuietTick();
        Check(state.coreHP==100,"Core sound check starts at full health");
        Stage("HitNormal",.78f,90,80,76,66);
        Stage("HitDamaged",.82f,65,55,45,31);
        Stage("HitCritical",.87f,30,20,10,3);
        // Both projectiles land in the same tick. Only the final break should be heard.
        Hit(0,"Break",1,extraDamage:2);
        Check(state.coreHP==0 && state.coreBurst>0,"Both projectiles broke the core");
        state.fighterSounds.Clear();
        QuietTick();
    }
    static void CheckSimultaneousContacts(bool hitBoth)
    {
        var sim=new ArenaSimulation {training=true,kainCombat=true,floatingCore=true};
        sim.state.map=InkArenaLayout.MapId;
        sim.StartMatch(4);
        var state=sim.state;
        state.phase=2; state.coreHP=100; state.coreX=1.25f; state.coreY=-.45f;
        var p=state.players;
        foreach(var fighter in p)
        {
            fighter.y=-1.35f; fighter.grounded=true; fighter.invincible=0; fighter.face=1;
        }
        // Vesper strikes P3 while Kain strikes the core, with P4 optionally in his reach.
        p[0].x=0; p[1].job=ArenaSimulation.VesperJob; p[1].x=12; p[2].x=14; p[3].x=hitBoth?2:-12;
        var sounds=new FighterSfx();
        sounds.Reset(state);
        var inputs=new Controls[4];
        inputs[0]=inputs[1]=new Controls(0,ArenaSimulation.Attack);
        for(int i=0;i<18;i++)
        {
            sim.Tick(1f/60,inputs);
            sounds.Observe(state,state.fighterSounds);
        }
        var cues=state.fighterSounds;
        Check(cues.Exists(c=>c.clip=="UltimateCore/Audio/SFX_CoreHitNormal"),"Missing simultaneous core hit");
        Check(cues.Exists(c=>c.clip==FighterSfx.Vesper.Clip(FighterSfx.Hit)),"Missing independent fighter hit");
        Check(cues.Exists(c=>c.clip==FighterSfx.Kain.Clip(FighterSfx.Hit))==hitBoth,"Only play a fighter hit on contact");
    }
    static ArenaSimulation ThreePlayers(int job)
    {
        var sim=new ArenaSimulation {training=true,kainCombat=true,floatingCore=true};
        sim.state.map=InkArenaLayout.MapId; sim.StartMatch(3); sim.state.phase=2;
        foreach(var player in sim.state.players)
        {
            player.y=-1.35f; player.grounded=true; player.invincible=0;
        }
        var caster=sim.state.players[0];
        caster.job=job; caster.ultimate=true; caster.x=0;
        sim.state.players[1].x=job==ArenaSimulation.OrinJob ? 4 : 2;
        sim.state.players[2].x=-12;
        return sim;
    }
    static void CheckCast(int job,float dealt,bool invulnerable)
    {
        const float dt=1f/60;
        var sim=ThreePlayers(job);
        var p=sim.state.players[0]; var victim=sim.state.players[1];
        var inputs=new Controls[3];
        void Shoot() => sim.state.shots.Add(new Shot {owner=2,x=p.x,y=p.y,radius=.4f,damage=9,force=11,vx=1,life=.1f});

        inputs[0]=new Controls(0,ArenaSimulation.Ultimate);
        Shoot(); sim.Tick(dt,inputs); inputs[0]=default;
        Check(ArenaSimulation.IsCastingUltimate(p) && !p.ultimate,"startup survives a hit, job "+job);
        bool flurry=false,recovery=false;
        for(int frame=0;frame<300 && p.action!=0;frame++)
        {
            if(sim.state.hitStop<=0 && !flurry && victim.capturedBy==0 && p.ultimateHits>0)
            { Shoot(); flurry=true; }
            if(sim.state.hitStop<=0 && flurry && !recovery && victim.capturedBy<0)
            { Shoot(); recovery=true; }
            sim.Tick(dt,inputs);
            Check(p.stun<=0 && p.vx==0,"hit cannot stun or launch the caster, job "+job);
        }
        Check(flurry && recovery && p.action==0 && victim.capturedBy<0 && victim.damage==dealt,
            "one complete ultimate and release, job "+job);
        Check(p.damage==(invulnerable ? 0 : 27),"preserve damage and existing invulnerability, job "+job);
        p.ultimate=true; Shoot(); sim.Tick(dt,inputs);
        Check(p.stun>0 && p.vx>0,"holding a core after recovery provides no armor, job "+job);
    }
    static void CheckUpSmash(int attacker)
    {
        var sim=ThreePlayers(ArenaSimulation.RuanJob);
        var p=sim.state.players[0]; var other=sim.state.players[2];
        other.job=attacker; other.x=-.8f; other.face=1;
        var inputs=new Controls[]{new Controls(0,ArenaSimulation.Ultimate),default,new Controls(0,ArenaSimulation.UpSmash)};
        sim.Tick(1f/60,inputs);
        for(int i=0;i<16 && p.damage==0;i++) sim.Tick(1f/60,default,default);
        Check(p.damage>0 && p.action==ArenaSimulation.RuanStompAction && p.vx==0 && p.vy==0 && p.stun<=0,
            "up smash damages without overriding armor, attacker "+attacker);
    }
    [MenuItem("Core Brawl/Check Ultimate Core")]
    public static void RunChecks()
    {
        CheckCoreSounds();
        CheckSimultaneousContacts(false);
        CheckSimultaneousContacts(true);
        CheckCast(0,68,true);
        CheckCast(ArenaSimulation.VesperJob,68,true);
        CheckCast(ArenaSimulation.OrinJob,50,false);
        CheckCast(ArenaSimulation.RuanJob,60,false);
        CheckCast(ArenaSimulation.TaekJob,60,false);
        foreach(int attackerJob in new[]{ArenaSimulation.OrinJob,ArenaSimulation.RuanJob,ArenaSimulation.TaekJob})
            CheckUpSmash(attackerJob);
        var sim=Fresh();
        Check(sim.state.coreTimer>=15 && sim.state.coreTimer<=25,"Initial randomized delay");
        Check(!sim.state.players[0].ultimate && !sim.state.players[1].ultimate,"No starting ultimate");
        sim.state.phase=1; sim.state.countdown=3; float timer=sim.state.coreTimer;
        sim.Tick(1,default,default); Check(sim.state.coreTimer==timer,"Countdown freezes core timer");
        sim.state.phase=2; sim.state.coreTimer=.01f; sim.Tick(.02f,default,default);
        Check(sim.state.coreHP==0 && sim.state.coreWindup==1.5f,"Windup before spawn");
        for(int i=0;i<151;i++) sim.Tick(.01f,default,default);
        Check(sim.state.coreHP==100,"Core spawns after windup");
        Shot(sim,0,13,1); Check(sim.state.coreHP==87 && sim.state.coreVX>0,"Right hit damages and pushes right");
        sim.state.coreVX=0; Shot(sim,1,13,-1);
        Check(sim.state.coreHP==74 && sim.state.coreVX<0,"Left hit pushes left");
        const float coreLimit=InkArenaLayout.Width*.5f-1;
        sim.state.coreX=coreLimit; sim.state.coreY=7.5f; sim.state.coreVX=5; sim.state.coreVY=5;
        sim.Tick(.1f,default,default);
        Check(sim.state.coreX==coreLimit && sim.state.coreY==7.5f,"Core remains reachable inside arena");
        Check(sim.state.coreVX<5,"Hit motion decays");
        sim.state.coreX=0; sim.state.coreY=0;
        Shot(sim,1,100,-1);
        Check(sim.state.coreHP==0 && sim.state.players[1].ultimate && !sim.state.players[0].ultimate,"Last hitter alone owns ultimate");
        sim.state.coreTimer=.01f;
        for(int i=0;i<3000;i++) sim.Tick(.01f,default,default);
        Check(sim.state.coreHP==0 && sim.state.coreWindup==0 && sim.state.players[1].ultimate,"No core during ownership");
        sim.state.players[1].action=0; sim.state.players[1].stun=0;
        sim.Tick(.01f,default,new Controls(0,ArenaSimulation.Ultimate));
        sim.Tick(.01f,default,default);
        Check(!sim.state.players[1].ultimate && sim.state.coreOwner==-1 && sim.state.coreTimer>=15 && sim.state.coreTimer<=25,"Consumption starts a fresh random delay");
        sim=Fresh(); sim.state.coreHP=1; sim.state.coreY=0; Shot(sim,0,2,1);
        sim.state.players[0].x=InkArenaLayout.RingoutX+1; sim.Tick(.01f,default,default); sim.Tick(.01f,default,default);
        Check(!sim.state.players[0].ultimate && sim.state.coreOwner==-1 && sim.state.coreTimer>=15,"Ring-out clears ownership and restarts delay");
        sim.StartMatch(); Check(sim.state.coreOwner==-1 && sim.state.coreHP==0 && sim.state.coreBurst==0,"Reset clears core state");
        sim=Fresh(); sim.state.coreHP=100; sim.state.coreX=6; sim.state.coreY=0;
        var attacker=sim.state.players[0]; attacker.x=5; attacker.y=0; attacker.face=1;
        attacker.action=ArenaSimulation.SlashAction; attacker.comboStep=1; attacker.actionAge=.24f;
        sim.Tick(.01f,default,default);
        Check(sim.state.coreHP==87 && sim.state.coreVX>0,"Melee hits the moving core position, away from map center");
        sim=Fresh(); sim.state.coreHP=5; sim.state.coreY=0;
        for(int owner=0;owner<2;owner++)
            sim.state.shots.Add(new Shot {owner=owner,x=0,y=0,vx=1,radius=.2f,damage=10,life=1});
        sim.Tick(.01f,default,default);
        Check(sim.state.coreHP==0 && (sim.state.players[0].ultimate ^ sim.state.players[1].ultimate),"Two same-tick hits cannot grant two ultimates");
        Check(UltimateCoreArt.DamageStage(100)==0 && UltimateCoreArt.DamageStage(65)==1 && UltimateCoreArt.DamageStage(30)==2,"Damage art thresholds");
        using(var art=new UltimateCoreArt()) Check(art.IsReady,"Core textures and silhouette shader load");
        sim=Fresh(); sim.state.map=0; sim.state.coreHP=100; sim.state.coreX=20; sim.state.coreVX=5;
        sim.Tick(.1f,default,default);
        Check(sim.state.coreX==20,"Legacy map keeps its original core limit");
        // Fixed destinations make wide traversal coverage independent of random target selection.
        foreach(float side in new[] {-1f,1f})
        {
            sim=Fresh(); sim.state.coreHP=100;
            var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            typeof(ArenaSimulation).GetField("coreTargetX",flags).SetValue(sim,(coreLimit-1)*side);
            typeof(ArenaSimulation).GetField("coreTargetY",flags).SetValue(sim,6.8f);
            typeof(ArenaSimulation).GetField("coreTargetAge",flags).SetValue(sim,20f);
            for(int i=0;i<900 && sim.state.coreX*side<=coreLimit-3;i++) sim.Tick(1f/60,default,default);
            Check(sim.state.coreX*side>coreLimit-3 && sim.state.coreY>5.5f,"Core travels to outer upper arena before changing destination");
            for(int i=0;i<3600;i++)
            {
                sim.Tick(1f/60,default,default);
                Check(Mathf.Abs(sim.state.coreX)<=coreLimit && sim.state.coreY>=-.5f && sim.state.coreY<=7.5f,"Wandering stays inside bounds");
            }
        }
        BattleHudSetup.RunChecks();
        Debug.Log("Ultimate core checks PASS");
    }
}

public sealed class UltimateCoreImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith("Assets/Resources/UltimateCore/")) return;
        var importer=(TextureImporter)assetImporter;
        importer.textureType=TextureImporterType.Sprite; importer.spriteImportMode=SpriteImportMode.Single;
        importer.alphaIsTransparency=true; importer.mipmapEnabled=false;
        importer.npotScale=TextureImporterNPOTScale.None; importer.maxTextureSize=2048;
        importer.textureCompression=TextureImporterCompression.Uncompressed;
    }
}
