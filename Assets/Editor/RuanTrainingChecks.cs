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

    static ArenaSimulation Match(int count=2)
    {
        var sim=new ArenaSimulation { training=true, kainCombat=true, floatingCore=true };
        sim.state.map=InkArenaLayout.MapId;
        sim.StartMatch(count);
        sim.state.phase=2;
        for (int i=0;i<count;i++)
        {
            var fighter=sim.state.players[i];
            fighter.x=i==count-1 ? 0 : 8+i;
            fighter.y=-1.35f;
            fighter.grounded=true;
            fighter.invincible=0;
        }
        sim.state.players[count-1].job=ArenaSimulation.RuanJob;
        sim.state.players[count-1].face=-1;
        return sim;
    }

    static void CheckCoreCast(int count)
    {
        var sim=Match(count);
        var state=sim.state;
        int caster=count-1, victim=count-2;
        var ruan=state.players[caster];
        var target=state.players[victim];
        var inputs=new Controls[count];
        if (count==4) sim.ownerMovement=new[] {false,false,true,true};
        void Tick(int buttons=0)
        {
            inputs[caster]=new Controls(0,buttons);
            sim.Tick(Dt,inputs);
        }

        Tick(ArenaSimulation.Ultimate);
        Check(!ruan.ultimate && ruan.action==0,"no ultimate at spawn");
        // The jab must hit the wandering core even when no opponent is in reach.
        state.coreX=-1.5f;
        state.coreY=-.5f;
        state.coreHP=1;
        Tick(ArenaSimulation.Attack);
        for (int i=0;i<20 && state.coreHP>0;i++) Tick();
        Check(state.coreOwner==caster && ruan.ultimate && state.coreHP==0 && KainVfxTimeline.KeepsArenaDim(ruan),
            $"P{count} claims a floating core");
        Check(ruan.ruanContactAge>0 && Mathf.Abs(ruan.ruanContactX-state.coreX)<.01f &&
            Mathf.Abs(ruan.ruanContactY-state.coreY)<.01f,"jab art follows the core contact");
        for (int i=0;i<30 && ruan.action!=0;i++) Tick();

        target.x=-2.9f;
        if (count==4)
        {
            state.players[0].x=-4.8f; // A farther valid target, checked before P3.
            state.players[1].x=1;     // A closer target behind the caster.
        }
        state.coreTimer=.01f;
        Tick(ArenaSimulation.Ultimate);
        Check(!ruan.ultimate && ruan.action==ArenaSimulation.RuanStompAction,"ground cast consumes the core");
        int impacts=0;
        for (int i=0;i<240 && ruan.action!=0;i++)
        {
            Check(state.coreOwner==caster && state.coreHP==0 && state.coreWindup==0 &&
                KainVfxTimeline.KeepsArenaDim(ruan),"cast retains the dim and blocks the next core");
            float before=target.damage;
            Tick();
            if (target.damage==before) continue;
            impacts++;
            if (impacts<10)
                Check(target.capturedBy==caster && ruan.ultimateTarget==victim && !OwnerMotion.CanMove(target) &&
                    !OwnerMotion.CanMove(ruan),"only the host can move the captured pair");
            else
                Check(target.capturedBy<0 && ruan.ultimateTarget<0 && ruan.ruanLaunchTarget==victim && target.vx<0 && target.vy>0,
                    "roar releases the opponent toward the left");
        }
        Check(impacts==10 && target.damage==60 && ruan.action==0 && ruan.ruanLaunchTarget==-1 && !KainVfxTimeline.KeepsArenaDim(ruan),
            $"P{count} finishes all ten hits");
        foreach (var player in state.players)
            Check(player.capturedBy<0 && (player==target || player.damage==0),"all released, only nearest forward target hit");

        Tick();
        Check(state.coreOwner==-1 && state.coreTimer>=15 && state.coreTimer<=25,"new random delay after recovery");
        Tick(ArenaSimulation.Ultimate);
        Check(ruan.action==0,"no repeat without a second core");
    }

    static void CheckGroupContact()
    {
        var sim=Match(4);
        var players=sim.state.players;
        var ruan=players[3];
        players[0].x=-3;
        players[2].x=-1.5f;
        var inputs=new Controls[4];
        for (int i=0;i<30 && ruan.comboStep<2;i++)
        {
            inputs[3]=i==0 || i==2 ? new Controls(0,ArenaSimulation.Attack) : default;
            sim.Tick(Dt,inputs);
            if (ruan.actionHit)
                Check(Mathf.Abs(ruan.ruanContactX+3)<.01f && ruan.ruanContactAge>0,"jab reaches the farthest hit fighter");
        }
        Check(players[0].damage==5 && players[2].damage==5 && players[1].damage==0 && ruan.damage==0,
            "P4 jab hits both opponents in front once");
        Check(ruan.comboStep==2 && ruan.ruanContactAge==0,"elbow windup clears the previous impact");
    }

    [MenuItem("Core Brawl/Check Ruan Training")]
    public static void RunChecks()
    {
        var sprite=new WarriorSprite("Ruan/Sprite_Ruan");
        Check(sprite.IsValid && sprite.FrameAt("Slash",.101f,false)==14,"Aseprite sprites load and punch lines up with impact");
        Check(new BattleHudArt().RuanReady,"illustrated HUD and name load");
        Check(Resources.Load<Texture2D>("CharacterSelect/Image_RuanIllustration") != null &&
            Resources.Load<Texture2D>("CharacterSelect/Image_RuanName") != null,"Ruan results artwork");
        Check(Resources.Load<RuanCombatArt>("Ruan/Art_RuanCombat")?.IsReady==true,
            "shared combo, smash, dash and tiger art loads outside the lab");

        var roll=Resources.Load<Texture2D>("Ruan/Sprite_RuanDoubleJump");
        var hurt=Resources.Load<Texture2D>("Ruan/Sprite_RuanUltimateHurt");
        Check(roll!=null && roll.width==960 && roll.height==640,"six air jump frames");
        Check(hurt!=null && hurt.width==1280 && hurt.height==320,"four capture frames");
        var jump=Match();
        var ruan=jump.state.players[1];
        jump.Tick(Dt,default,new Controls(0,ArenaSimulation.Jump));
        Check(ruan.jumps==1 && ruan.rollAge<0,"first jump keeps the normal pose");
        for (int i=0;i<2;i++) jump.Tick(Dt,default,default);
        jump.Tick(Dt,default,new Controls(0,ArenaSimulation.Jump));
        Check(ruan.jumps==2 && ruan.rollAge==0,"second jump starts the roll");
        for (int i=0;i<12;i++) jump.Tick(Dt,default,default);
        Check(ruan.rollAge<0 && !ruan.grounded,"roll finishes in the air");

        RuanComboLabChecks.RunChecks();
        RuanSmashLabChecks.RunChecks();
        RuanTigerLabChecks.RunChecks();
        CheckGroupContact();
        CheckCoreCast(2);
        CheckCoreCast(4);
        Debug.Log("Core Brawl: Ruan training, group contacts, floating core, capture and release passed.");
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
