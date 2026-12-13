using System;
using CoreBrawl;
using UnityEditor;
using UnityEngine;

public static class TaekTrainingChecks
{
    const float Step = 1f/60;

    static ArenaSimulation Match(float opponentX)
    {
        var sim = new ArenaSimulation { training = true, kainCombat = true, floatingCore = true };
        sim.state.map = InkArenaLayout.MapId;
        sim.state.players[0].job = ArenaSimulation.TaekJob;
        sim.StartMatch();
        sim.state.phase = 2;
        sim.state.coreTimer = 900;
        for (int i = 0; i < 2; i++)
        {
            var fighter = sim.state.players[i];
            fighter.x = i == 0 ? 0 : opponentX;
            fighter.y = -1.35f;
            fighter.grounded = true;
            fighter.invincible = 0;
        }
        return sim;
    }

    static void Tick(ArenaSimulation sim,int frames,int input = 0,int opponent = 0)
    {
        for (int i = 0; i < frames; i++)
            sim.Tick(Step,new Controls(0,input),new Controls(0,opponent));
    }

    static void Check(bool valid,string description)
    {
        if (!valid) throw new Exception("Taek training: "+description);
    }

    [MenuItem("Core Brawl/Check Taek Training")]
    public static void RunChecks()
    {
        const string path = "Taek/Sprite_Taek";
        var atlas = Resources.Load<Texture2D>(path);
        Check(atlas != null && atlas.width == 2304 && atlas.height == 1536,"full resolution 6x4 sheet");
        var sprite = new WarriorSprite(path);
        Check(sprite.IsValid && sprite.FrameAt("Idle",.68f,true) == 3
            && sprite.FrameAt("Run",.1f,true) == 7 && sprite.FrameAt("Run",.42f,true) == 11
            && sprite.FrameAt("Slash",.16f,false) == 14 && sprite.FrameAt("Slash",.5f,false) == 17,
            "24 Aseprite poses and timing load");
        Check(new BattleHudArt().TaekReady,"name and HUD portrait are available");
        var roll = Resources.Load<Texture2D>("Taek/Sprite_TaekDoubleJump");
        var hurt = Resources.Load<Texture2D>("Taek/Sprite_TaekUltimateHurt");
        Check(roll != null && roll.width == 1152 && roll.height == 768,"six air jump frames");
        Check(hurt != null && hurt.width == 1536 && hurt.height == 384,"four capture frames");

        var jump = Match(3);
        var taek = jump.state.players[0];
        Tick(jump,1,ArenaSimulation.Jump);
        Check(taek.jumps == 1 && taek.rollAge < 0,"first jump keeps the normal pose");
        Tick(jump,2);
        Tick(jump,1,ArenaSimulation.Jump);
        Check(taek.jumps == 2 && taek.rollAge == 0,"second jump starts the roll");
        Tick(jump,12);
        Check(!taek.grounded && taek.rollAge < 0,"roll ends before landing");

        Check(Resources.Load<TaekCombatArt>("Taek/Art_TaekCombat")?.IsReady == true,
            "all nine textures are shared by the lab and game");
        TaekComboLabChecks.CheckMainCombat();
        CheckCoreAndDragon();
        Debug.Log("Core Brawl: Taek training, core ownership, Azure Dragon and release passed.");
    }

    static void CheckCoreAndDragon()
    {
        var sim = Match(8);
        var state = sim.state;
        var caster = state.players[0];
        var target = state.players[1];
        Tick(sim,1,ArenaSimulation.Ultimate);
        Check(!caster.ultimate && caster.action==0,"main game requires a core");
        state.coreX=1.5f;
        state.coreY=-.5f;
        state.coreHP=1;
        Tick(sim,1,ArenaSimulation.Attack);
        for (int i=0; i<20 && state.coreHP>0; i++) Tick(sim,1);
        Check(state.coreOwner==0 && caster.ultimate && state.coreHP==0 && KainVfxTimeline.KeepsArenaDim(caster),
            "staff claims the core independently of fighter contact");
        for (int i=0; i<30 && caster.action!=0; i++) Tick(sim,1);

        target.job=ArenaSimulation.TaekJob;
        target.x=3.4f;
        Tick(sim,1,ArenaSimulation.Ultimate);
        Check(!caster.ultimate && caster.action==ArenaSimulation.TaekDragonAction,"cast consumes the core");
        int impacts=0;
        for (int i=0; i<240 && caster.action!=0; i++)
        {
            Check(state.coreOwner==0 && state.coreHP==0 && state.coreWindup==0 && KainVfxTimeline.KeepsArenaDim(caster),
                "dragon keeps the arena dim and blocks new cores");
            float before=target.damage;
            Tick(sim,1);
            if (target.damage==before) continue;
            impacts++;
            if (impacts<10) Check(target.capturedBy==0 && caster.ultimateTarget==1,"mirror match grab");
            else Check(target.capturedBy<0 && caster.ultimateTarget<0 && target.vx>0 && target.vy>0,"finish releases target");
        }
        Check(impacts==10 && target.damage==60 && caster.action==0 && !KainVfxTimeline.KeepsArenaDim(caster),
            "ten hits and recovery");
        Tick(sim,1);
        Check(state.coreOwner==-1 && state.coreTimer>=15 && state.coreTimer<=25,"new core delay after recovery");
        Tick(sim,1,ArenaSimulation.Ultimate);
        Check(caster.action==0,"no repeat without another core");

        var miss=Match(8);
        caster=miss.state.players[0];
        caster.ultimate=true;
        Tick(miss,1,ArenaSimulation.Ultimate);
        Check(!caster.ultimate && caster.action==ArenaSimulation.TaekDragonAction,"miss still consumes charge");
        Tick(miss,70);
        Check(caster.action==0 && miss.state.players[1].damage==0,"miss recovers without hitting a distant fighter");
    }

    public static void PrepareAndBuild()
    {
        AssetDatabase.Refresh();
        var importer = (TextureImporter)AssetImporter.GetAtPath("Assets/Resources/Taek/Sprite_Taek.png");
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 4096;
        importer.SaveAndReimport();
        TrainingCharacterSelectSetup.Build();
        CoreBrawlBuild.BuildAt("Builds/Taek");
    }
}
