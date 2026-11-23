Kain combo FX preview

Open Assets/Scenes/Test_KainComboFX.unity and press Play.
The scene is deliberately excluded from build settings and the normal game flow.
Default mode is direct control. Click Game view after Play.
A/D move; W jumps; hold S to drop through the raised platform.
Double-tap A or D within 0.25 seconds to dash. H holds a tinted guard pose.
J starts hit 1; press again during each hit to buffer hits 2, 3 and 4.
Holding J does not auto-repeat. Movement/facing is locked while attacking.
K smash and I ultimate are not implemented in this isolated combo test.
Replay combo switches to art-preview mode: J replays all hits, 1/2/3/4 replay one.
Switch to manual returns to direct control. Space pauses either mode.
The panel provides auto loop, facing flip, fighter visibility, playback speed and timeline scrubbing.
This is an effect timing/shape preview, not a combat simulation: it has no damage or collision.
The existing Kain sword poses are resequenced: horizontal cut -> repeated horizontal cut -> reverse rising cut -> downward finisher.
The baked-in sword marks in the character atlas remain visible.
Three separate transparent PNG sprites are assigned to VFX_ComboSlash1/2/3/4 (hits 1 and 2 reuse the first PNG).
Hit starts: 0.00, 0.38, 0.76, 1.06 seconds. Recovery ends at 1.58 seconds.
Pose 16 bridges hits 1/2 and 2/3; pose 14 bridges hits 3/4, without idle resets.
Canvas footprint before transparent margins: 4.6 x 3.5, 4.6 x 3.5, 4.6 x 4.2, 3.3 x 4.2 world units.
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

Finisher edit prompt (built-in image_gen, transparent background):
Edit this sword slash VFX sprite for a downward overhead finishing cleave. Keep the exact ivory / vermilion orange / black rough screenprint ink aesthetic, thick solid energy ribbon, transparent background and single isolated effect. Change only the trajectory and silhouette: make the sweep much steeper, starting with tapered tails near TOP CENTER and curving slightly right as it falls to a sharp heavy downward-pointing blade tip near LOWER RIGHT. Shorten the bottom sideways curling hook drastically: no long horizontal tail or upward curl at the bottom. Read unmistakably as a sword swung from above down toward the ground, not a sideways crescent. Broad ivory core and orange torn rim, subtle black scratches. No character, weapon, floor, impact explosion, text or glow. Entire sprite within canvas with transparent margins.
