using System;
using CoreBrawl;
using UnityEditor;
using UnityEngine;

public static class RuanTrainingChecks
{
    const float Dt=1f/60;
    static void Check(bool valid,string detail)
    {
        if (!valid) throw new Exception("Ruan training: "+detail);
    }

    static ArenaSimulation Match(float targetX=1)
    {
        var simulation = new ArenaSimulation { training=true, kainCombat=true };
        simulation.state.map=InkArenaLayout.MapId;
        simulation.state.players[0].job=ArenaSimulation.RuanJob;
        simulation.StartMatch();
        simulation.state.phase=2;
        simulation.state.coreTimer=900;
        for(int i=0;i<2;i++)
        {
            var fighter=simulation.state.players[i];
            fighter.x=i==0?0:targetX;
            fighter.y=-1.35f;
            fighter.grounded=true;
            fighter.invincible=0;
        }
        return simulation;
    }

    static void Tick(ArenaSimulation sim,int frames,int input=0,int other=0)
    {
        for(int n=0;n<frames;n++) sim.Tick(Dt,new Controls(0,input),new Controls(0,other));
    }

    [MenuItem("Core Brawl/Check Ruan Training")]
    public static void RunChecks()
    {
        var sprite=new WarriorSprite("Ruan/Sprite_Ruan");
        Check(sprite.IsValid && sprite.FrameAt("Slash",.101f,false)==14,"Aseprite sprites load and punch lines up with impact");
        Check(new BattleHudArt().RuanReady,"illustrated HUD and name load");

        var roll=Resources.Load<Texture2D>("Ruan/Sprite_RuanDoubleJump");
        var hurt=Resources.Load<Texture2D>("Ruan/Sprite_RuanUltimateHurt");
        Check(roll!=null && roll.width==960 && roll.height==640,"six air jump frames");
        Check(hurt!=null && hurt.width==1280 && hurt.height==320,"four capture frames");
        var jump=Match(6);
        var ruan=jump.state.players[0];
        Tick(jump,1,ArenaSimulation.Jump);
        Check(ruan.jumps==1 && ruan.rollAge<0,"first jump keeps the normal pose");
        Tick(jump,2);
        Tick(jump,1,ArenaSimulation.Jump);
        Check(ruan.jumps==2 && ruan.rollAge==0,"second jump starts the roll");
        Tick(jump,12);
        Check(ruan.rollAge<0 && !ruan.grounded,"roll finishes in the air");

        var sim=Match();
        var fighter=sim.state.players[0];
        var target=sim.state.players[1];
        Tick(sim,1,ArenaSimulation.Attack);
        int lastQueued=0;
        for(int n=0;n<60;n++)
        {
            int input=0;
            if(fighter.action==ArenaSimulation.RuanComboAction && fighter.comboStep<3
                && fighter.actionAge>.08f && fighter.comboStep!=lastQueued)
            { input=ArenaSimulation.Attack; lastQueued=fighter.comboStep; }
            Tick(sim,1,input);
        }
        Check(target.damage==27 && fighter.comboStep==0,"three inputs connect once each for 6 + 8 + 13");
        sim=Match(4);
        Tick(sim,1,ArenaSimulation.Attack);
        Tick(sim,40);
        Check(sim.state.players[1].damage==0,"basic strike stays in its melee range");

        sim=Match();
        fighter=sim.state.players[0];
        target=sim.state.players[1];
        target.job=1;
        Tick(sim,1,ArenaSimulation.Special);
        Tick(sim,5);
        Tick(sim,1,0,ArenaSimulation.Attack);
        Check(fighter.damage==0 && fighter.action==ArenaSimulation.RuanCounterAction && target.damage==0,
            "counter catches a close frontal hit and has its own windup");
        Tick(sim,25);
        Check(target.damage==20 && fighter.damage==0,"counter retaliates once");

        sim=Match();
        fighter=sim.state.players[0];
        sim.state.players[1].job=1;
        fighter.face=-1;
        Tick(sim,1,ArenaSimulation.Special);
        Tick(sim,6);
        Tick(sim,1,0,ArenaSimulation.Attack);
        Check(fighter.damage>0 && fighter.action!=ArenaSimulation.RuanCounterAction,
            "a hit from behind beats the counter");

        sim=Match();
        fighter=sim.state.players[0];
        sim.state.players[1].job=1;
        Tick(sim,1,ArenaSimulation.Special);
        Tick(sim,18);
        Tick(sim,1,0,ArenaSimulation.Attack);
        Check(fighter.damage>0,"empty counter leaves a punishable recovery");

        sim=Match(-2.5f);
        sim.state.players[0].ultimate=true;
        Tick(sim,1,ArenaSimulation.Ultimate);
        Tick(sim,11);
        Check(!sim.state.players[0].ultimate && sim.state.players[1].damage==0,"stomp has a tell before impact");
        Tick(sim,29);
        Check(sim.state.players[1].damage==36,"ground wave can hit behind Ruan once");
        sim=Match(2.5f);
        sim.state.players[0].ultimate=true;
        Tick(sim,1,ArenaSimulation.Ultimate,ArenaSimulation.Jump);
        Tick(sim,37);
        Check(sim.state.players[1].damage==0,"jumping over the wave avoids it");
        Debug.Log("Core Brawl: Ruan combo, counter, stomp and art checks passed.");
    }

    public static void PrepareAndBuild()
    {
        AssetDatabase.Refresh();
        var importer=(TextureImporter)AssetImporter.GetAtPath("Assets/Resources/Ruan/Sprite_Ruan.png");
        importer.textureType=TextureImporterType.Default;
        importer.npotScale=TextureImporterNPOTScale.None;
        importer.filterMode=FilterMode.Bilinear;
        importer.wrapMode=TextureWrapMode.Clamp;
        importer.mipmapEnabled=false;
        importer.alphaIsTransparency=true;
        importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.maxTextureSize=2048;
        importer.SaveAndReimport();
        TrainingCharacterSelectSetup.Build();
        BuildWindows();
    }

    public static void BuildWindows() => CoreBrawlBuild.BuildAt("Builds/Ruan");
}
