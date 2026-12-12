using System;
using CoreBrawl;
using UnityEditor;
using UnityEngine;

public static class OrinTrainingChecks
{
    const float Dt=1f/60;
    static void Check(bool valid,string detail)
    {
        if (!valid) throw new Exception("Orin training: "+detail);
    }

    static ArenaSimulation Match(float targetX)
    {
        var simulation = new ArenaSimulation { training=true, kainCombat=true };
        simulation.state.map=InkArenaLayout.MapId;
        simulation.state.players[0].job=ArenaSimulation.OrinJob;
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

    static void Tick(ArenaSimulation sim,int frames,int input=0,int opponent=0)
    {
        for(int n=0;n<frames;n++) sim.Tick(Dt,new Controls(0,input),new Controls(0,opponent));
    }

    static void CheckDash(bool lab,int direction)
    {
        var sim=Match(4);
        sim.orinComboLab=lab;
        if (lab) sim.state.map=ArenaSimulation.VesperLabMap;
        var p=sim.state.players[0];
        p.face=-direction;
        sim.Tick(Dt,new Controls(direction,ArenaSimulation.Dash),default);
        Check(p.action==ArenaSimulation.DodgeAction && p.face==direction && p.vx*direction==15,"dash follows input");
        Tick(sim,7);
        Check(p.action==ArenaSimulation.DodgeAction && Mathf.Approximately(p.actionAge,8*Dt) && p.x*direction>1.9f,"dash moves through frame 8");
        Tick(sim,1);
        Check(p.action==0 && p.actionAge==0 && p.dashCD>0,"dash ends at 0.15s");
        Tick(sim,1,ArenaSimulation.Dash);
        Check(p.action==0,"cooldown blocks a second dash");
        Tick(sim,54,ArenaSimulation.Dash);
        Check(p.action==0 && p.dashCD<=0,"held dash does not retrigger");
        Tick(sim,1);
        Tick(sim,1,ArenaSimulation.Dash);
        Check(p.action==ArenaSimulation.DodgeAction,"new press starts a fresh dash");
    }

    [MenuItem("Core Brawl/Check Orin Training")]
    public static void RunChecks()
    {
        var sprite=new WarriorSprite("Orin/Sprite_Orin");
        Check(sprite.IsValid && sprite.FrameAt("Slash",.16f,false)==15,"Aseprite sheet and spark release pose");
        Check(new BattleHudArt().OrinReady,"Orin illustrated HUD and name load");
        var dash=Resources.Load<Texture2D>("TrainingInk/Sprite_OrinDash");
        Check(dash!=null && UnityEngine.Experimental.Rendering.GraphicsFormatUtility.HasAlphaChannel(dash.graphicsFormat),"transparent dash art");
        foreach (int direction in new[] { -1,1 })
        {
            CheckDash(false,direction);
            CheckDash(true,direction);
        }

        var roll=Resources.Load<Texture2D>("Orin/Sprite_OrinDoubleJump");
        var hurt=Resources.Load<Texture2D>("Orin/Sprite_OrinUltimateHurt");
        Check(roll!=null && roll.width==960 && roll.height==640,"six air jump frames");
        Check(hurt!=null && hurt.width==1280 && hurt.height==320,"four capture frames");
        var jump=Match(6);
        var orin=jump.state.players[0];
        Tick(jump,1,ArenaSimulation.Jump);
        Check(orin.jumps==1 && orin.rollAge<0,"normal jump pose");
        Tick(jump,2);
        Tick(jump,1,ArenaSimulation.Jump);
        Check(orin.jumps==2 && orin.rollAge==0,"air jump starts the roll");
        Tick(jump,12);
        Check(orin.rollAge<0 && !orin.grounded,"roll finishes in the air");

        var sim=Match(6);
        Tick(sim,1,ArenaSimulation.Attack);
        Tick(sim,6);
        Check(sim.state.shots.Count==0,"spark respects cast windup");
        Tick(sim,42);
        Check(sim.state.players[1].damage==8,"spark hits across the arena once");
        sim=Match(12);
        Tick(sim,1,ArenaSimulation.Attack);
        Tick(sim,60);
        Check(sim.state.players[1].damage==0,"spark expires before reaching distant targets");

        sim=Match(8);
        Tick(sim,1,ArenaSimulation.Special);
        Tick(sim,38);
        Check(sim.state.orinZones.Count==1 && !sim.state.orinZones[0].triggered,"rune waits when armed and empty");
        sim.state.players[1].x=4.5f;
        Tick(sim,18);
        Check(sim.state.players[1].damage==18 && sim.state.orinZones[0].triggered,"armed rune hits on entry");
        Tick(sim,65);
        Check(sim.state.players[1].damage==18 && sim.state.orinZones.Count==0,"rune cannot hit twice and expires");

        sim=Match(4.5f);
        Tick(sim,1,ArenaSimulation.UpSmash);
        Tick(sim,17);
        Check(sim.state.orinZones.Count==1 && sim.state.orinZones[0].y>.5f,"up input places an elevated rune");
        Tick(sim,45);
        Check(sim.state.players[1].damage==0,"an elevated rune misses a grounded opponent outside its radius");

        sim=Match(7.5f);
        sim.state.players[0].ultimate=true;
        Tick(sim,1,ArenaSimulation.Ultimate);
        Tick(sim,40);
        var target=sim.state.players[1];
        Check(!sim.state.players[0].ultimate && target.x<7.5f && target.damage==0,"gravity well pulls before bursting");
        Tick(sim,24);
        Check(target.damage==34,"gravity well bursts once and deals 34 damage");

        sim=Match(6);
        sim.state.players[0].ultimate=true;
        Tick(sim,1,ArenaSimulation.Ultimate);
        Tick(sim,21);
        sim.state.players[1].x=11;
        Tick(sim,68);
        Check(sim.state.players[1].damage==0 && sim.state.orinZones.Count==0,"leaving the fixed zone avoids the well");

        sim=Match(4.5f);
        Tick(sim,1,ArenaSimulation.Special,ArenaSimulation.Shield);
        Tick(sim,55,0,ArenaSimulation.Shield);
        Check(sim.state.players[1].damage==0,"facing shield blocks a rune hit");
        Debug.Log("Core Brawl: Orin casting, counterplay, and art checks passed.");
    }

    public static void PrepareAndBuild()
    {
        AssetDatabase.Refresh();
        var importer=(TextureImporter)AssetImporter.GetAtPath("Assets/Resources/Orin/Sprite_Orin.png");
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

    public static void BuildWindows() => CoreBrawlBuild.BuildAt("Builds/Orin");
}
