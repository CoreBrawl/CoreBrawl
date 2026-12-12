using System;
using CoreBrawl;
using UnityEditor;
using UnityEngine;

public static class VesperTrainingChecks
{
    const float Dt = 1f/60;
    static void Check(bool passed,string context)
    {
        if (!passed) throw new Exception("Vesper training: "+context);
    }
    static ArenaSimulation Match(float distance)
    {
        var sim = new ArenaSimulation { training = true, kainCombat = true };
        sim.state.map = InkArenaLayout.MapId;
        sim.state.players[0].job = ArenaSimulation.VesperJob;
        sim.StartMatch();
        sim.state.phase = 2;
        sim.state.coreTimer = 999;
        for (int i=0;i<2;i++)
        {
            var fighter = sim.state.players[i];
            fighter.x = i*distance;
            fighter.y = -1.35f;
            fighter.grounded = true;
            fighter.invincible = 0;
        }
        return sim;
    }
    static void Frames(ArenaSimulation sim,int count,int player=0,int other=0)
    {
        for (int i=0;i<count;i++) sim.Tick(Dt,new Controls(0,player),new Controls(0,other));
    }
    static void CheckEclipse()
    {
        foreach (int direction in new[] { -1, 1 })
        foreach (int facing in new[] { -1, 1 })
        {
            var sim = Match(3*direction);
            sim.vesperFourHitPreview = true;
            sim.state.map = ArenaSimulation.VesperLabMap;
            var caster = sim.state.players[0];
            var victim = sim.state.players[1];
            caster.face = direction;
            caster.ultimate = true;
            victim.face = facing;
            Frames(sim,1,ArenaSimulation.Ultimate);
            Frames(sim,10);
            Check(!caster.ultimate && victim.capturedBy<0 && caster.x==0,"blade must travel before capture");
            Frames(sim,26);
            Check(victim.capturedBy==0 && victim.damage==12 && (caster.x-victim.x)*facing<0,"blink behind captured opponent");
            Check(Mathf.Abs(victim.x)<3 && victim.x==caster.ultimateX,"seal follows the pull");
            Frames(sim,30,0,ArenaSimulation.Attack);
            Check(Mathf.Abs(victim.x)<.001f && victim.x==caster.ultimateX && victim.y==caster.ultimateY,
                "victim and cuts centered on stage");
            Check(victim.action==0 && victim.capturedBy==0 && victim.damage>12,"locked during cuts");
            int hits = caster.ultimateHits;
            for (int tick=0; tick<150 && victim.capturedBy==0; tick++)
            {
                Frames(sim,1);
                if (caster.ultimateHits == hits) continue;
                hits++;
                Check(caster.ultimateHits==hits && victim.capturedBy==0 && victim.x==0 && caster.invincible>0,
                    "each eclipse strike keeps the target centered and grabbed");
            }
            Check(hits==8 && caster.actionAge>=ArenaSimulation.EclipseFinish,"eight cuts before release");
            Check(Mathf.Abs(caster.ultimateX)<.001f,"finish stays centered after launch");
            Check(victim.capturedBy<0 && victim.damage==68 && victim.vx*facing>0 && victim.vy>0,"one directional launch");
            Frames(sim,36);
            Check(caster.action==0 && caster.invincible<=0 && victim.damage==68,"release and recovery");
        }
        foreach (bool guard in new[] { false,true })
        {
            var sim = Match(guard ? 2 : -3);
            sim.vesperFourHitPreview = true;
            var caster = sim.state.players[0];
            var victim = sim.state.players[1];
            caster.ultimate = true;
            victim.face = -1;
            int defense = guard ? ArenaSimulation.Shield : 0;
            Frames(sim,1,ArenaSimulation.Ultimate,defense);
            Frames(sim,45,0,defense);
            Check(caster.action==0 && !caster.ultimate && caster.x==0 && victim.capturedBy<0 && victim.damage==0,
                "blocked or missed throw consumes ultimate without teleport");
        }
    }

    [MenuItem("Core Brawl/Check Vesper Training")]
    public static void RunChecks()
    {
        CheckEclipse();
        Check(new BattleHudArt().VesperReady,"Vesper HUD plate and printed name load");
        var art = new WarriorSprite("Vesper/Sprite_Vesper");
        Check(art.IsValid && art.FrameAt("Slash",.101f,false)==14,"Aseprite export and contact frame");
        var sim = Match(1);
        var opponent = sim.state.players[1];
        Frames(sim,1,ArenaSimulation.Attack);
        Frames(sim,6);
        Frames(sim,1,ArenaSimulation.Attack);
        Frames(sim,28);
        Check(opponent.damage==18,"two taps link for 7 + 11 on one opponent");

        foreach (float distance in new[] { 2.4f, 8f })
        {
            bool lands = distance < 3;
            var preview = Match(distance);
            preview.vesperFourHitPreview = true;
            preview.state.map = ArenaSimulation.VesperLabMap;
            var attacker = preview.state.players[0];
            var victim = preview.state.players[1];
            Frames(preview,1,ArenaSimulation.Attack);
            for (int step = 1; step <= 4; step++)
            {
                Check(attacker.comboStep == step,"preview combo reaches step "+step);
                for (int i=0; i<8 && attacker.actionAge < ArenaSimulation.KainContact(step-1); i++) Frames(preview,1);
                Check(preview.state.hitStop == 0,"combo uses Kain contact timing");
                Check(victim.damage == (lands ? (step == 4 ? 42 : 8 * step) : 0),"one contact per stroke");
                while (preview.state.hitStop > 0) Frames(preview,1);
                Frames(preview,1,ArenaSimulation.Attack);
                for (int i=0; i<30 && attacker.action==ArenaSimulation.SlashAction && attacker.comboStep==step; i++)
                    Frames(preview,1);
            }
            Check(attacker.action != ArenaSimulation.SlashAction,"fourth hit ends the combo");
        }

        foreach (int button in new[] { ArenaSimulation.Special, ArenaSimulation.UpSmash, ArenaSimulation.DownSmash })
        {
            var lab = Match(1);
            lab.vesperFourHitPreview = true;
            lab.state.map = ArenaSimulation.VesperLabMap;
            var fighter = lab.state.players[0];
            if (button == ArenaSimulation.DownSmash) { fighter.y = 3; fighter.grounded = false; }
            Frames(lab,1,button);
            Frames(lab,9);
            if (button == ArenaSimulation.UpSmash) Check(fighter.vy>0,"rising recovery");
            if (button == ArenaSimulation.DownSmash) Check(fighter.diving && lab.state.players[1].damage==0,"wait for landing");
            Frames(lab,40);
            if (button == ArenaSimulation.Special) Check(fighter.x>2.5f,"side dash");
            float expected = button == ArenaSimulation.Special ? 22 : button == ArenaSimulation.UpSmash ? 20 : 24;
            Check(lab.state.players[1].damage==expected,"one smash hit "+button);
        }

        var kain = Match(8);
        kain.state.players[0].job = 0;
        var vesper = Match(8);
        vesper.vesperFourHitPreview = true;
        // Early triple-buffer, held button, late continuation inside grace, then restart after expiry.
        for (int tick=0; tick<170; tick++)
        {
            bool press = tick==0 || tick==2 || tick==4 || tick==6 || (tick>=68 && tick<85)
                || tick==92 || tick==143;
            Frames(kain,1,press ? ArenaSimulation.Attack : 0);
            Frames(vesper,1,press ? ArenaSimulation.Attack : 0);
            var k = kain.state.players[0];
            var v = vesper.state.players[0];
            Check(k.action==v.action && k.comboStep==v.comboStep && k.queuedHits==v.queuedHits &&
                k.actionAge==v.actionAge && k.comboWindow==v.comboWindow && k.actionHit==v.actionHit,
                "Kain and Vesper combo state on tick "+tick);
        }

        sim = Match(3);
        var player = sim.state.players[0];
        opponent = sim.state.players[1];
        Frames(sim,1,ArenaSimulation.Special);
        Frames(sim,21);
        Check(opponent.vesperMark>0 && opponent.damage==5,"a landed dagger marks its victim");
        Frames(sim,1,ArenaSimulation.Special);
        Frames(sim,9);
        Check(player.x>opponent.x && player.face==-1 && opponent.vesperMark==0 && opponent.damage==19,
            "recast crosses behind, faces back, consumes the mark and hits once");

        sim = Match(4);
        player = sim.state.players[0];
        opponent = sim.state.players[1];
        player.ultimate = true;
        opponent.vesperMark = 2;
        Frames(sim,1,ArenaSimulation.Ultimate);
        Frames(sim,8);
        Check(!player.ultimate && opponent.vesperMark==0 && opponent.damage==0,"seal telegraphs before the strike");
        Frames(sim,18);
        Check(opponent.damage==40,"marked target takes the empowered seal once");

        sim = Match(4);
        player = sim.state.players[0];
        opponent = sim.state.players[1];
        player.ultimate=true;
        opponent.vesperMark=2;
        Frames(sim,1,ArenaSimulation.Ultimate);
        opponent.x=8;
        Frames(sim,35);
        Check(opponent.damage==0,"enemy can dodge the fixed seal");

        sim=Match(3);
        opponent=sim.state.players[1];
        Frames(sim,1,ArenaSimulation.Special,ArenaSimulation.Shield);
        Frames(sim,30,0,ArenaSimulation.Shield);
        Check(opponent.damage==0 && opponent.vesperMark==0,"shield blocks marking");

        sim=Match(8);
        player=sim.state.players[0];
        opponent=sim.state.players[1];
        opponent.vesperMark=.1f;
        player.specialCD=3;
        Frames(sim,1,ArenaSimulation.Special);
        Frames(sim,8);
        Check(opponent.vesperMark==0 && player.x==0,"distant mark cannot be used to teleport, and expires");
        Debug.Log("Core Brawl: Vesper combat and art checks passed.");
    }

    public static void PrepareAndBuild()
    {
        AssetDatabase.Refresh();
        var importer = (TextureImporter)AssetImporter.GetAtPath("Assets/Resources/Vesper/Sprite_Vesper.png");
        importer.textureType = TextureImporterType.Default;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 2048;
        importer.SaveAndReimport();
        CoreBrawlBuild.BuildAt("Builds/Vesper");
    }
}
