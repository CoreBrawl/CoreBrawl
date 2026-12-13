using System;
using CoreBrawl;
using UnityEditor;
using UnityEngine;

public static class TaekTrainingChecks
{
    const float Step = 1f/60;

    static ArenaSimulation Match(float opponentX)
    {
        var sim = new ArenaSimulation { training = true, kainCombat = true };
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

        var sim = Match(2);
        int seen = 0;
        for (int i = 0; i < 67; i++)
        {
            Tick(sim,1,i == 0 || i == 6 ? ArenaSimulation.Attack : 0);
            int frame = TrainingRoom.TaekActionFrame(sim.state.players[0]);
            if (frame < 0) continue;
            Check(frame >= 12 && frame <= 17,"thrust stays within Slash");
            seen |= 1 << (frame-12);
            if (frame == 14 || frame == 17)
                Check(sim.state.players[1].damage == (frame == 14 ? 7 : 19),"contact pose matches damage");
        }
        Check(seen == 0b111111,"both thrusts show all six frames");
        Check(sim.state.players[1].damage == 19,"buffered thrusts connect for 7 + 12");

        sim = Match(2.8f);
        Tick(sim,1,ArenaSimulation.Attack);
        Tick(sim,30);
        Check(sim.state.players[1].damage == 0,"first thrust cannot hit beyond the tip");

        sim = Match(-2.5f);
        var player = sim.state.players[0];
        player.face = -1;
        Tick(sim,1,ArenaSimulation.Attack);
        Tick(sim,11);
        var mirrored = sim.state.players[1];
        Check(mirrored.damage == 7 && mirrored.x < -2.5f,$"mirrored thrust moves the target left (damage {mirrored.damage}, x {mirrored.x})");

        sim = Match(-2.5f);
        Tick(sim,1,ArenaSimulation.Special);
        Tick(sim,35);
        Check(sim.state.players[1].damage == 0,"sweep does not reach behind Taek");

        sim = Match(3);
        Tick(sim,1,ArenaSimulation.Special);
        Tick(sim,35);
        Check(sim.state.players[1].damage == 16 && sim.state.players[0].specialCD > 0,"sweep reaches the far end of the staff once");

        sim = Match(2.5f);
        Tick(sim,1,ArenaSimulation.Special,ArenaSimulation.Jump);
        Tick(sim,36);
        Check(sim.state.players[1].damage == 0,"low sweep can be jumped");

        sim = Match(2.5f);
        player = sim.state.players[0];
        player.ultimate = true;
        Tick(sim,1,ArenaSimulation.Ultimate);
        Tick(sim,17);
        Check(!player.ultimate && sim.state.players[1].damage == 0,"overhead uses the core and has a visible windup");
        Tick(sim,45);
        Check(sim.state.players[1].damage == 34,"overhead hits only once");

        sim = Match(1.15f);
        player = sim.state.players[0];
        player.ultimate = true;
        sim.state.players[1].job = 1;
        Tick(sim,1,ArenaSimulation.Ultimate);
        Tick(sim,7);
        Tick(sim,1,0,ArenaSimulation.Attack);
        Tick(sim,50);
        Check(player.damage > 0 && sim.state.players[1].damage == 0,"a close hit interrupts the overhead windup");
        Debug.Log("Core Brawl: Taek thrust reach, combo, sweep, overhead and art checks passed.");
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
