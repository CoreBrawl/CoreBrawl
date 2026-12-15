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
        sim.unlimitedOrinUltimate=lab;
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

    static void CheckCore()
    {
        var sim=Match(6);
        var p=sim.state.players[0];
        sim.floatingCore=true;
        Tick(sim,1,ArenaSimulation.Ultimate);
        Check(p.action==0,"training requires a core");
        Tick(sim,1,ArenaSimulation.Attack);
        Tick(sim,4);
        // Put a weakened core in front of the staff just as the projectile is released.
        sim.state.coreHP=1;
        sim.state.coreX=1.4f;
        sim.state.coreY=-.5f;
        Tick(sim,20);
        Check(sim.state.coreHP==0 && sim.state.coreOwner==0 && p.ultimate,"arc breaks a floating core");
        Check(sim.state.players[1].damage==0,"a projectile consumed by the core cannot hit another target");
        Tick(sim,1,ArenaSimulation.Ultimate);
        Check(p.action==ArenaSimulation.GravityWellAction && !p.ultimate,"casting consumes the core immediately");
        for (int i=0;i<250 && p.action!=0;i++)
        {
            Tick(sim,1);
            Check(sim.state.coreWindup==0 && sim.state.coreHP==0,"no new core during a gravity well");
        }
        Tick(sim,1);
        Check(p.action==0 && sim.state.coreOwner==-1 && sim.state.coreTimer>=15 && sim.state.coreTimer<=25,"core respawn timer restarts");
    }

    static ArenaSimulation FourPlayers()
    {
        var sim=new ArenaSimulation { training=true, kainCombat=true, floatingCore=true };
        sim.state.map=InkArenaLayout.MapId;
        sim.StartMatch(4);
        sim.state.phase=2;
        var players=sim.state.players;
        for (int i=0;i<players.Length;i++)
        {
            var p=players[i];
            p.face=i%2==0?1:-1;
            p.x=-(i<2?18:3)*p.face;
            p.y=-1.35f;
            p.grounded=true;
            p.invincible=0;
            if (i>=2) p.job=ArenaSimulation.OrinJob;
        }
        return sim;
    }

    static void CheckFourPlayers()
    {
        var sim=FourPlayers();
        var inputs=new Controls[4];
        for (int i=0;i<120;i++)
        {
            inputs[2]=i<8 && i%2==0 ? new Controls(0,ArenaSimulation.Attack) : default;
            sim.Tick(Dt,inputs);
            if (i!=8) continue;
            var snapshot=JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(sim.state));
            Check(snapshot.orinSpells.Count==1 && snapshot.orinSpells[0].owner==2 &&
                snapshot.orinSpells[0].kind==OrinSpellKind.Arc && snapshot.orinSpells[0].Position==sim.orinSpells[0].Position,
                "P3 projectile survives a match snapshot at the same position");
        }
        Check(sim.state.players[3].damage==40 && sim.state.eventId==7,"P3 can land all four casts on P4");

        sim=FourPlayers();
        var players=sim.state.players;
        players[2].x=0;
        players[0].x=-2;
        inputs[2]=new Controls(0,ArenaSimulation.DownSmash);
        sim.Tick(Dt,inputs);
        Tick(sim,40);
        Check(players[0].damage==24 && players[3].damage==24 && players[1].damage==0 && players[2].damage==0,
            "P3 crystals hit both nearby fighters once and spare the caster and distant fighter");

        sim=FourPlayers();
        players=sim.state.players;
        players[3].ultimate=true;
        sim.ownerMovement=new[] { false,false,true,true };
        inputs[2]=default;
        inputs[3]=new Controls(0,ArenaSimulation.Ultimate);
        sim.Tick(Dt,inputs);
        Tick(sim,48);
        Check(players[2].capturedBy==3 && players[3].ultimateTarget==2 && !players[3].ultimate,"P4 captures P3");
        Check(!OwnerMotion.CanMove(players[2]) && !OwnerMotion.CanMove(players[3]),"the host owns both fighters during the grab");
        var held=JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(sim.state));
        Check(held.players[2].capturedBy==3 && held.players[3].ultimateTarget==2,"P4 grab survives a match snapshot");
        Tick(sim,200);
        Check(players[2].damage==50 && players[2].capturedBy<0 && players[3].ultimateTarget<0
            && players[0].damage==0 && players[1].damage==0,"P4 finishes and releases only P3");
    }

    [MenuItem("Core Brawl/Check Orin Training")]
    public static void RunChecks()
    {
        var sprite=new WarriorSprite("Orin/Sprite_Orin");
        Check(sprite.IsValid && sprite.FrameAt("Slash",.16f,false)==15,"Aseprite sheet and spark release pose");
        Check(new BattleHudArt().OrinReady,"Orin illustrated HUD and name load");
        Check(Resources.Load<OrinCombatArt>("Orin/Art_OrinCombat")?.IsReady==true,"shared Orin combat art loads");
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
        Tick(sim,4);
        Check(sim.orinSpells.Count==0,"spark respects cast windup");
        Tick(sim,2);
        Check(sim.orinSpells.Count==1 && sim.orinSpells[0].kind==OrinSpellKind.Arc,"first cast releases a traveling arc");
        Tick(sim,16);
        Check(sim.state.players[1].damage==7 && sim.state.pulses.Count==0 &&
            sim.orinSpells.Count==1 && sim.orinSpells[0].kind==OrinSpellKind.Impact,"one magic impact without an extra sword flash");
        Tick(sim,26);
        Check(sim.state.players[1].damage==7 && sim.orinSpells.Count==0,"spark hits once and expires");
        sim=Match(12);
        Tick(sim,1,ArenaSimulation.Attack);
        Tick(sim,60);
        Check(sim.state.players[1].damage==0 && sim.orinSpells.Count==0,"spark expires before reaching distant targets");
        Tick(sim,1,ArenaSimulation.Attack);
        Tick(sim,8);
        Check(sim.orinSpells.Count>0,"a fresh projectile is in flight");
        sim.Lobby();
        Check(sim.orinSpells.Count==0,"leaving combat clears projectiles");
        CheckCore();
        CheckFourPlayers();
        OrinComboLabChecks.RunChecks();
        OrinUltimateLabChecks.RunChecks();
        Debug.Log("Core Brawl: Orin casting, core ownership, four-player snapshots, movement and art checks passed.");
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
