Kain combo FX preview

Open Assets/Scenes/Test_KainComboFX.unity and press Play.
The scene is deliberately excluded from build settings and the normal game flow.
Default mode is direct control. Click Game view after Play.
A/D move; W jumps; hold S to drop through the raised platform.
Double-tap A or D within 0.25 seconds to dash. H holds a tinted guard pose.
J starts hit 1; press again to buffer hits 2, 3 and 4, including several early taps.
Holding J does not auto-repeat. Movement/facing is locked while attacking.
K side smash and W+K rising recovery are available; I ultimate is not implemented.
Replay combo switches to art-preview mode: J replays all hits, 1/2/3/4 replay one.
Switch to manual returns to direct control. Space pauses either mode.
The panel provides auto loop, facing flip, fighter visibility, playback speed and timeline scrubbing.
This is an effect timing/shape preview, not a combat simulation: it has no damage or collision.
The existing Kain sword poses are resequenced: horizontal cut -> oblique second cut -> reverse rising cut -> downward finisher.
The baked-in sword marks in the character atlas remain visible.
Four separate transparent PNG sprites are assigned to VFX_ComboSlash1/2/3/4.
Hit starts: 0.00, 0.24, 0.45, 0.66 seconds. Recovery ends at 0.96 seconds.
Pose 16 bridges hits 1/2 and 2/3; pose 14 bridges hits 3/4, without idle resets.
Canvas footprint before transparent margins: 4.6 x 3.5, 4.6 x 3.5, 4.6 x 4.2, 5.2 x 4.2 world units.
Each effect anchors to the current painted sword grip and fades during follow-through.
Use Core Brawl/FX/Update and Check Kain Combo Test Scene to reassign art and validate timing.
The editor creation command refuses to overwrite an existing scene.

Art generated with built-in image_gen; no CLI or external image API.
Prompt:
One single thick sword slash game VFX sprite on truly transparent background. Square canvas. A bold RIGHT-FACING CRESCENT slash: the shape of a closing parenthesis ), concave open side on the LEFT, convex cutting edge on the RIGHT. Broad vertical semicircular arc from upper left through far right middle to lower left, with sharp tapered horns. Thick sweeping ivory white blade-energy body with vermilion orange outer rim and rough black drybrush flecks. Solid broad central ribbon, 20 percent of overall effect diameter at thickest, not a thin line. Hand inked woodcut / screenprint graphic matching a black ivory orange sword fighting game. High contrast, rough tapered trailing brush tongues to the left, no blur, no bloom cloud, no text, no characters, no actual sword, no frame, no background. Effect fills central 80 percent of canvas with transparent margin. Symmetric upper and lower tips; strong readable broad slash silhouette suitable to attach directly around a sword's forward swing.

Validation: Unity compiled and generated the scene successfully; asset and timing checks passed.
Revised play-mode inspection confirmed the broad contact arc, downward sword-following arc and disappearance on recovery.

Rising attack prompt (built-in image_gen, transparent background):
Game-ready isolated sword VFX sprite, attack TWO of a continuous sword combo, upward reverse slash. Transparent background, square image, no text or characters or sword or borders. A huge heavy rising hooked crescent that starts with ragged fine tails at LOWER LEFT and sweeps around the RIGHT edge into a powerful pointed tip at UPPER RIGHT. Visually reads as a rising uppercut in a 2D side-view game. Two interwoven broad ivory blade-energy ribbons separated by a fine transparent gap, thick vermilion orange outside edge, black ink splinters trailing behind low left. Upper tip dense, lower tail dissipating. Hand-inked woodcut / rough screenprint texture, crisp torn edges, ivory orange black palette only. Broad readable attack shape, NOT wispy or thin, no fuzzy glow or smoke. Effect contained within 85 percent of canvas with generous transparent safety margins. Distinct from a symmetric closing-parenthesis slash: this has a rising diagonal trajectory and two sweeping ribbons.

Original finisher prompt (built-in image_gen, transparent background):
Game-ready isolated sword VFX sprite attack THREE finishing downward cleave of continuous sword combo. Transparent background square canvas, no text characters weapon or border. Massive broad diagonal slash from upper left to lower right, a dense ivory blade-energy wedge with vermilion orange torn edge and black woodcut ink flecks. Wide sweeping hooked cutting front at lower right and three rough tapering streaks trailing upper left. Distinct powerful downward execution slash silhouette. Thick bold graphic screenprint texture, crisp irregular edges, ivory orange black only, no glow fog or background. Fit within 85 percent of canvas with transparent safety margins. Usable as a single transparent Unity sprite.

Continuous-combo validation: editor checks passed for hit boundaries, pose continuity,
single-hit timing and sprite imports. Play-mode scrubbing confirmed the separate rising
and finishing sprites render at their contact windows. Combat hitboxes are not changed.

Manual checks cover buffered 2nd/3rd/4th hits, combo ending, unbuffered stopping, jump landing and platform drop.

The finisher uses its original broad curled silhouette again, restored from commit 53d6f70.
Second-cut sprite prompt (built-in image_gen, transparent background):
Use this image as a STYLE reference for a NEW distinct second-hit sword slash sprite for a 2D sword combo. Keep thick ivory energy, vermilion orange rim, black woodcut scratches, sharp rough screenprint edges and transparent background. New silhouette: a powerful oblique saber sweep, a broad asymmetric scythe blade moving from upper left to lower right, short pointed tip at far right, several shorter tapering streaks trailing upper left. The main ribbon is diagonal and nearly straight with a subtle curved cutting front, not a circular parenthesis, not a rising double ribbon and not a vertical overhead cleave. Broad solid core, fast sharp second cut, no impact explosion, no sword, no character, no words. Square transparent canvas, generous empty margins on every edge. Single isolated game-ready sprite.

Flow update: shortened repeated wind-up, up to three pending presses within one combo, no automatic repeat on hold. Effects snap to the painted sword poses at full strength, then fade briefly; no interpolated floating movement. Checks include rapid input saturation and four-hit termination.

Smash preview (thrust and normal rising cut temporarily disabled):
J always uses the four-hit combo. K / A/D+K uses a heavy side smash with 0.07s wind-up and 0.05s recovery.
W+K uses rising recovery: after 0.12s, launch at 12 units/s and carry the effect with Kain.
Up smash is usable once per airtime and resets on landing. Horizontal air steering is reduced.
W+K in the same input frame suppresses normal jump; W alone still jumps.
Camera follows vertical movement smoothly. Dedicated Sprite_SideSmash.png and Sprite_UpSmash.png match panels 05/06 of the original nine-effect concept sheet.
Buttons 5/6 preview the smash visuals only; direct control W+K tests the actual rising motion.
No hitbox/damage/knockback is connected. Previous thrust PNG remains available for later use.
Checks cover rise, airborne reuse prevention and landing reset, as well as the basic combo.

Smash PNGs generated using built-in image_gen from concept panels 05/06; transparent originals copied into this folder. Side smash uses an 8.5 x 3.8 canvas footprint; up smash 4.2 x 4.8 and follows the rising actor.

Side smash mirrors the source PNG so its rounded cutting edge faces forward. During contact (0.07-0.33s), Kain dashes 2.66 units forward with smooth acceleration/deceleration, capped at stage bounds; wind-up/recovery have no dash. Camera follows horizontally to keep the extended sweep visible. Direction and displacement are checked for left and right.

The side-smash effect is centered 0.35 units ahead of Kain so he sits near its middle. A short 26ms opacity ramp softens appearance without floating movement. Horizontal camera lead is 0.5 units.

Basic combo startup: 0.084/0.048/0.024/0.036 seconds; final recovery 0.048 seconds. Fourth-hit art sits 0.55 units further forward, mirrored with facing, and 0.35 units higher. Smash timings are unchanged.

Manual basic attacks retain the next combo step for 0.25 seconds after recovery. This grace period does not lock movement; expiry, a smash, or the fourth hit resets the sequence. Spaced taps at 0.27/0.30/0.38 seconds are checked alongside rapid buffered input.

W supports a ground jump plus one air jump, with upward velocity reset on the second press. Landing on the ground or raised platform restores the air jump; walking off a ledge leaves one air jump. W+K still triggers up smash. Checks cover second jump, blocked third/apex jumps, and landing reset.

Double jump: Sprite_KainDoubleJump.png contains six 320x320 cells (3x2), recomposed from original warrior sprite pixels using Tools/Art/build_kain_double_jump.py. Plays once for 0.18s on the air jump, mirrored by facing. Attack or landing cancels the roll immediately. The first jump and physics are unchanged.

Fast roll: six tightly tucked silhouettes, 60 degrees per frame, no anticipation or slow unfolding. Jump physics unchanged.

Down smash: S+K takes priority over W+K, 0.09s startup / 0.38s total on ground. Aerial use dives at 18 units/s and holds the impact pose until landing on a platform or ground, then emits the bilateral 11-unit shockwave. S+K suppresses platform drop-through; jumping cannot cancel the dive. Dedicated Sprite_DownSmash.png generated with image_gen. Preview-only: no hitboxes or damage. GUI [7] previews the grounded VFX.

Down-smash footprint: 11 x 3.2 units, grounded baseline retained. No outgoing sword waves.

Ultimate lab: I spends the test ultimate; R resets/recharges both blue training dummies. Forward opening checks an oriented 4.6-unit x 1.5-height window at 0.18s, captures all matching dummies, lifts them, delivers eight 4% rush hits, then a 24% finishing hit (68% including 12% opener). Miss ends after 0.5s with no rush. Finish releases capture and launches with percent-scaled velocity. Hit-stop, light camera shake, flash and generated Sprite_UltimateFinish.png are preview-local; normal attacks still have no dummy damage and production/network combat is untouched.

Ultimate opening/rush use dedicated Sprite_UltimateOpening.png and Sprite_UltimateRush.png. Camera zoom begins before hit confirmation (76% of original size), focuses toward the opening sweep, follows captured targets upward, widens to 90% for the finish, and eases back after hit/miss/reset. Rush VFX pulse only on each of the eight damage beats, alternating four slash angles with a short faint echo.

Production training integration: Title -> TRAINING now enables ArenaSimulation.kainCombat. A/D move (double-tap dash), W double jump, hold S to drop, J four-hit combo, K side smash, W+K recovery, S+K ground slam, H front guard, I core-powered capture ultimate. Resources/KainCombat/Art_KainCombat references these source textures without duplicate PNGs. Hit timing, damage, capture/release and core consumption run in the match simulation; TrainingRoom draws the poses and effects. The separate LAN Game scene and legacy CoreBrawlGame mode are not migrated.

Validation: Core Brawl/Check Kain Combat Integration checks the new combo, jump, smash, capture, shield and resource paths, then runs the legacy warrior, arena and ultimate-core suites. Ultimate damage is 12 + 8x4 + 24 = 68; the core remains required and misses consume it. H is a simple grounded front guard, without a shield stamina/break system.

Shared VFX timeline: KainVfxTimeline now supplies both the test renderers and production training with slash geometry, ultimate layers, attacker choreography and camera focus. Basic trails blend pose boundaries over 20ms and fade in over 12ms; obsolete production slash afterimages are disabled. Ultimate opening is 10.2x4.6, rush 7.5x2.8 with an 8x2.5 echo, finish 13.5x7.5. The map stays dim while an ultimate is held or active, then fades back. Stage boundary camera/anchor clamping remains in production.
