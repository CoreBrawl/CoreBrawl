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
        foreach (int map in new[] { InkArenaLayout.MapId,ArenaSimulation.VesperLabMap })
        foreach (int direction in new[] { -1, 1 })
        foreach (int facing in new[] { -1, 1 })
        {
            var sim = Match(3*direction);
            sim.state.map = map;
            var caster = sim.state.players[0];
            var victim = sim.state.players[1];
            caster.face = direction;
            caster.ultimate = true;
            victim.face = facing;
            Check(KainVfxTimeline.KeepsArenaDim(caster),"core dims stage");
            Frames(sim,1,ArenaSimulation.Ultimate);
            Check(KainVfxTimeline.KeepsArenaDim(caster),"cast keeps stage dim after spending core");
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
                Check(sim.state.hitStop==(hits%4==0 ? .055f : .04f),"rush pause matches Kain");
                Check(caster.ultimateHits==hits && victim.capturedBy==0 && victim.x==0 && caster.invincible>0,
                    "each eclipse strike keeps the target centered and grabbed");
            }
            Check(sim.state.hitStop==.11f && KainVfxTimeline.KeepsArenaDim(caster),"finish pause and dim");
            Check(hits==8 && caster.actionAge>=ArenaSimulation.EclipseFinish,"eight cuts before release");
            Check(Mathf.Abs(caster.ultimateX)<.001f,"finish stays centered after launch");
            Check(victim.capturedBy<0 && victim.damage==68 && victim.vx*facing>0 && victim.vy>0,"one directional launch");
            Frames(sim,36);
            Check(!KainVfxTimeline.KeepsArenaDim(caster),"restore light after recovery");
            Check(caster.action==0 && caster.invincible<=0 && victim.damage==68,"release and recovery");
        }
        foreach (bool guard in new[] { false,true })
        {
            var sim = Match(guard ? 2 : -3);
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

    static void CheckDoubleJump()
    {
        var atlas = Resources.Load<Texture2D>("Vesper/Sprite_VesperDoubleJump");
        Check(atlas != null && atlas.width == 960 && atlas.height == 640,"six roll cells");
        var sim = Match(8);
        var fighter = sim.state.players[0];
        Frames(sim,1,ArenaSimulation.Jump);
        Check(fighter.jumps == 1 && fighter.rollAge < 0,"first jump stays upright");
        Frames(sim,2);
        Frames(sim,1,ArenaSimulation.Jump);
        Check(fighter.jumps == 2 && fighter.rollAge == 0,"air jump starts roll");
        int seen = 0;
        for (int tick=0; tick<12; tick++)
        {
            int frame = KainComboFxPreview.DoubleJumpFrame(fighter.rollAge);
            if (frame >= 0) seen |= 1 << frame;
            Frames(sim,1,tick == 1 ? ArenaSimulation.Jump : 0);
        }
        Check(seen == 63 && fighter.rollAge < 0 && fighter.jumps == 2,"six roll frames, no third jump");
        fighter.rollAge = .04f;
        Frames(sim,1,ArenaSimulation.Attack);
        Check(fighter.rollAge < 0 && fighter.action == ArenaSimulation.SlashAction,"attack interrupts roll");

        sim = Match(8);
        fighter = sim.state.players[0];
        sim.StepOwnerMovement(0,new Controls(0,ArenaSimulation.Jump),Dt);
        sim.StepOwnerMovement(0,new Controls(0,ArenaSimulation.Jump),Dt);
        Check(fighter.rollAge == 0 && OwnerMotion.Capture(fighter).Valid(fighter,Dt),"owner roll accepted");
        fighter.y = -1.35f;
        fighter.vy = -1;
        Frames(sim,1);
        Check(fighter.grounded && fighter.rollAge < 0 && fighter.jumps == 0,"landing clears roll");
    }

    [MenuItem("Core Brawl/Check Vesper Training")]
    static void CheckSfx()
    {
        var kit = FighterSfx.Vesper;
        foreach (string clip in kit.Clips)
            Check(Resources.Load<AudioClip>(kit.Clip(clip))!=null,"sound clip "+clip);
        var heard = new System.Collections.Generic.HashSet<string>();
        var cues = new System.Collections.Generic.List<FighterSfx.Cue>();
        void Run(ArenaSimulation sim,int ticks,int buttons,int every=1)
        {
            var sfx = new FighterSfx();
            sfx.Observe(sim.state,cues);
            for (int i=0;i<ticks;i++)
            {
                Frames(sim,1,i%every==0 ? buttons : 0);
                sfx.Observe(sim.state,cues);
            }
            foreach (var cue in cues) heard.Add(cue.clip);
            cues.Clear();
        }
        bool Heard(params string[] names) { foreach (string name in names) if (!heard.Contains(kit.Clip(name))) return false; return true; }
        Run(Match(2.4f),150,ArenaSimulation.Attack,6);
        Check(Heard(FighterSfx.Slash1, FighterSfx.Slash2, FighterSfx.SlashFinish, FighterSfx.Hit, FighterSfx.SmashHit),"four-hit combo sounds");
        heard.Clear();
        Run(Match(8),20,ArenaSimulation.Dash,40);
        Check(heard.SetEquals(new[] { kit.Clip(FighterSfx.Dash) }),"dash sound only");
        heard.Clear();
        var jump = Match(8);
        Frames(jump,1,ArenaSimulation.Jump);
        Frames(jump,8);
        Run(jump,6,ArenaSimulation.Jump,10);
        Check(Heard(FighterSfx.Roll),"double-jump roll sound");
        heard.Clear();
        var eclipse = Match(3);
        eclipse.state.players[0].ultimate = true;
        Run(eclipse,240,ArenaSimulation.Ultimate,300);
        Check(Heard(kit.ultimateStart, FighterSfx.Hit, kit.ultimateCut, FighterSfx.UltimateFinish),"Eclipse Break sounds");
    }
    public static void RunChecks()
    {
        CheckSfx();
        CheckDoubleJump();
        CheckEclipse();
        Check(new BattleHudArt().VesperReady,"Vesper HUD plate and printed name load");
        var art = new WarriorSprite("Vesper/Sprite_Vesper");
        Check(art.IsValid && art.FrameAt("Slash",.101f,false)==14,"Aseprite export and contact frame");
        var effects = Resources.Load<VesperCombatArt>("Vesper/Art_VesperCombat");
        Check(effects!=null && effects.IsReady,"shared combo, smash and Eclipse textures");
        var inkFx = effects.inkFx;
        var backdrop = effects.ultimateBackdrop;
        Check(inkFx!=null && AssetDatabase.GetAssetPath(inkFx)=="Assets/Art/Vesper/Sprite_VesperInkFX.png" &&
            inkFx.width==2*768 && inkFx.height==2*512 &&
            UnityEngine.Experimental.Rendering.GraphicsFormatUtility.HasAlphaChannel(inkFx.graphicsFormat),
            "Vesper ink sheet needs four transparent 768x512 cells");
        Check(backdrop!=null && AssetDatabase.GetAssetPath(backdrop)=="Assets/Art/Vesper/Image_VesperEclipseGrove.png" &&
            Mathf.Abs(backdrop.width-backdrop.height*16f/9f)<=2f,"Eclipse Grove 16:9 backdrop");
        foreach (int map in new[] { InkArenaLayout.MapId,ArenaSimulation.VesperLabMap })
        foreach (float distance in new[] { 2.4f, 8f })
        {
            bool lands = distance < 3;
            var preview = Match(distance);
            preview.state.map = map;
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

        foreach (int map in new[] { InkArenaLayout.MapId,ArenaSimulation.VesperLabMap })
        foreach (int button in new[] { ArenaSimulation.Special, ArenaSimulation.UpSmash, ArenaSimulation.DownSmash })
        {
            var lab = Match(1);
            lab.state.map = map;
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

        // A non-host caster must capture just the first eligible opponent on the blade path.
        var arena = Match(3);
        arena.StartMatch(4);
        arena.state.phase = 2;
        var players = arena.state.players;
        for (int slot=0;slot<4;slot++)
        {
            var fighter = players[slot];
            fighter.x = 5-slot;
            fighter.y = -1.35f;
            fighter.invincible = 0;
            fighter.grounded = true;
        }
        players[3].job = ArenaSimulation.VesperJob;
        players[3].face = 1;
        players[3].ultimate = true;
        players[2].stocks = 0;
        var input = new Controls[4];
        input[3] = new Controls(0,ArenaSimulation.Ultimate);
        arena.Tick(Dt,input);
        input[3] = default;
        for (int i=0;i<68;i++) arena.Tick(Dt,input);
        Check(players[1].capturedBy==3 && players[3].ultimateTarget==1 && players[0].damage==0,"four-player blade target");
        for (int i=0;i<150;i++) arena.Tick(Dt,input);
        Check(players[1].capturedBy<0 && players[1].damage==68 && players[0].damage==0,"only captured fighter launched");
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
