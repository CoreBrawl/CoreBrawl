# Ink warrior training

The selected training art direction is the ink silhouette warrior and industrial colosseum. TRAINING opens the ink warrior selection directly. The previous pixel warrior and A/B switch have been removed; historical versions remain in Git.

Select WARRIOR, then start training. Controls follow the supplied keyboard layout: A/D or left/right move, J performs Iron Slash (13 damage), K double-jumps, L evades (1.2 s cooldown), U performs Breach Rush (22 damage, 3.5 s cooldown), and I fires Core Breaker (42 damage, requires the last hit on the floating core). S+K drops through upper platforms. O resets basic skill cooldowns for practice, T toggles the dummy/bot, R resets, P pauses, F2 displays contact bounds, and Esc returns to selection. Space no longer jumps. Training starts with three stocks per fighter, ends when one fighter reaches zero, and pauses when unfocused. Restart restores all three stocks.

`InkArenaLayout` converts measured foreground platform edges to simulation coordinates. All four platform tops are physical. Support towers and the central reactor are scenery. Multiplayer maps remain separate from this local training room.

`Assets/Art/WarriorInk/Sprite_InkWarrior.aseprite` contains 24 frames on 320 x 320 canvases, feet aligned at y=288, and seven tags: Idle, Jump, Fall, Run, Slash, DashSlash, Hurt. Evade reuses a rush pose and the ultimate reuses a slash with a runtime projectile. Preserve slash contact at 0.24 s and rush contact at 0.20 s when editing. This is an initial playable animation pass.

The artwork was generated from the supplied stadium reference and prior warrior action sequence. Exact prompts are recorded in GenerationPrompts.txt. ImportInkWarrior.lua registers frames and cleans alpha in Aseprite.

Export with absolute paths: `--batch --list-tags Sprite_InkWarrior.aseprite --sheet-type rows --sheet-columns 6 --sheet Sprite_InkWarrior.png --format json-array --data Sprite_InkWarrior.json`. Place PNG/JSON in Assets/Resources/TrainingInk. Use bilinear filtering, no mipmaps, no compression and no NPOT scaling. The shared training font retains its OFL license in Assets/UI/Fonts/OFL.txt.

Unity batch entry: `InkArenaChecks.PrepareAndBuild`. It configures textures, validates the default warrior, platform alignment and landing, runs warrior/simulation/network checks, then builds Windows. Reports are in Builds. The editor menu Core Brawl > Play Warrior Training opens the title scene.

## Sword effects

The training renderer adds tapered ivory/orange slash arcs, movement-sampled rush/evade afterimages, converging ultimate charge streaks, a travelling crescent wave, and crossed contact sparks. Effects follow the simulation action clock and mirror with the fighter. Reset clears echoes; pause freezes effect progression. They do not change damage, range or cooldowns. The seven Aseprite animation tags remain editable independently of the procedural effects in TrainingRoomEffects.cs.

## Close-combat tuning

The illustrated floor now spans 42 world units (previously 28); its four collision surfaces still align with the artwork. Fighters use 144-pixel canvases in the arena. Training knockback grows with post-hit percent and attack force. The first two slash hits retain weaker combo linking; finishers, rush and ultimate launch farther and higher, with longer hitstun at high percent. Normal matches retain their original launch scaling.

The warrior bot shares the actual melee range and height constants. It approaches before attacking, predicts whether the target will leave reach during windup, faces nearby targets, and avoids rushing off the floor. The expanded arena also has updated recovery and ring-out bounds. Regression checks cover the former 2.1–2.5 dead zone, vertical separation, facing, approaching targets, high-damage knockback and platform drop-through.

Effects now include broader layered slash ribbons, attack-pose echoes, directional sparks, a double charge ring, denser ultimate wakes and brief local hit shake. The main slash edge follows the projected hit range on the wider arena.

## Three-hit basic chain

Tap J again during a slash (after its first 0.06 s) or within 0.22 s of its recovery to chain up to three hits: 13 / 13 / 18 damage. Each stage buffers one next press. Holding J alone performs one slash. The first two hits keep training targets close; the finisher has a stronger push and recovery. Incoming hits, respawn, switching skills, and timeout clear the chain. The second swing reverses the effect arc; the final swing adds a crossing blade streak. Existing slash frames are retimed to each contact point. Jump and double jump no longer emit pulses.

## Display consistency

Effect segments use a local stroke transform composed after the arena parent matrix. This preserves attachment to the warrior at scaled Game-view sizes, letterboxed aspect ratios, left/right facing and hit shake. The regression suite checks both segment endpoints and thickness across seven viewport sizes. Open the Title or Bootstrap scene, then TRAINING, using Unity 6000.3.27f1. Art, import settings, and effect code are all tracked; a local Aseprite installation is not needed to run the project.

## Kain character selection

TRAINING now opens `Assets/Resources/CharacterSelect/Canvas_TrainingCharacterSelect.prefab`, a uGUI Canvas prefab. Open the prefab in Unity to edit its image, text and button hierarchy. The title scene itself is unchanged. `TrainingRoom` instantiates this prefab and retains the existing ink arena renderer only during combat.

The screen uses four panels in a 2x2 layout. Hover the Kain portrait to preview his illustration; click it (or press 1) to confirm and become READY. Repeat to cancel selection and disable START MATCH; hovering still previews Kain until the pointer leaves. START MATCH (or Enter) then opens the existing training room with COM enabled. Escape or BACK returns to mode selection; the arena's character selection button returns to this screen and preserves the choice. Button tint gives hover/press feedback.

The current playable roster contains only Kain, and training is still 1 vs COM. The COM card shows ? / RANDOM (the only available opponent is currently Kain); the remaining two panels explicitly say NOT IN USE. No 4-player training or multiplayer lobby behavior was added.

`Core Brawl > Check Training Character Selection` opens the selection through `TrainingRoom.Open` and checks automatic preview/confirmation updates, cancellation, the start gate, COM entry, screen hiding and restored readiness on return. In Play mode it also sends portrait pointer clicks and a UI Submit event, checking cancellation, START MATCH focus and focus restoration on return; Play-mode checks must run in the Title scene with no active training room. They use the actual mode buttons to verify that navigation stays inside character selection and that closing training restores the mode screen. `Build Training Character Selection` regenerates the prefab and overwrites its layout; do not run it after manual prefab editing unless rebuilding intentionally.

The poster layout uses tightly bounded imported sprites for the title, labels and buttons. `Image_LabelAtlas.png` is a 3-column, 4-row atlas; the setup tool trims each cell to its alpha bounds without changing the PNG. All typography preserves its aspect ratio. Kain artwork uses a rectangular mask to crop rather than stretch. The large card contains KAIN only, and the portrait has no adjacent name/job text. No caption appears below the portrait. SELECTING is hidden during portrait preview and after confirmation; it returns when an unconfirmed preview ends.

Typography atlas generated with the built-in imagegen tool. Prompt: Create ONLY a transparent PNG typography sprite atlas for this game UI. No background, no panels, no decoration. Match reference tall bold condensed distressed black ink uppercase lettering. Canvas landscape 1536x1024 divided into EXACTLY 3 columns and 4 rows of equal invisible cells. Each cell contains centered text with generous empty margin. No visible grid. Row 1: KAIN, RANDOM, ?. Row 2: P1, P2, P3. Row 3: P4, SELECTING, COM. Row 4: ..., NOT IN USE, TRAINING. All text black, distressed paper-print holes transparent. Words fit their cells, no overlap. KAIN and RANDOM particularly tall compressed heavy block letterforms like STRIKER and RUNNER in reference. Exact spelling. This is an asset atlas, not a full UI mockup.

Title paint uses separate Image_TitlePaintLeft.png and Image_TitlePaintRight.png transparent sprites. Generated with built-in imagegen using the supplied selection mockup as reference. Prompt: Extract only the orange stain beside SELECT FIGHTER, preserving its broad dense stamped silhouette, irregular edges, diagonal negative-space fissures and worn screenprint texture; transparent background, no text, crown, paper, black ink, shadow, glow or thin brush swipes. Left: chunky upper-right mass and low-left lobe. Right: wide squat lobes. These are regenerated approximations, not pixel-exact source cutouts.

## Training countdown and camera

Training entry, reset and COM switching start a 3-second countdown (3 / 2 / 1, then BRAWL). Player and COM cannot move or attack during it; pause and focus loss also pause the countdown. The floor is now 42 units wide, up from 28. Platform art and collision share the same projection.

The current arena renderer follows the two fighters with a bounded view transform: 0.667x to 1.08x, damped zoom-out (0.95 s) and zoom-in (1.35 s). Horizontal and vertical separation both affect framing; the view stays inside the illustrated arena, including its recovery margin. HUD and countdown remain at a fixed scale. This is training-only; the LAN Game scene is unchanged.

The training arena now spans 42 world units (1.5× the previous 28). The existing artwork is drawn on a 1920×1080 arena canvas, and collision edges use the same projection. Fighters retain their size and movement speed. Side platforms spread outward; use double jumps to reach them, then jump to the top platform. Camera zoom ranges from 2/3 to 1.08 and clamps to the expanded arena; HUD remains at 1280×720.

Camera targets ignore zoom differences up to 0.06. Zoom changes are capped at 0.22 per second; midpoint tracking uses 0.6-second damping. Wider framing tolerates ordinary jumps without zooming. Reset clears both zoom and position smoothing velocities.


## Ultimate core

Training starts without an ultimate. After 15–25 seconds of active combat, the central reactor signals for 1.5 seconds and releases a 100 HP core. It travels at up to 3 world units/second toward random destinations within x ±19 and y -0.4..6.8, keeping each destination until arrival (0.7 units) or a 16–20 second timeout. Hard bounds are x ±20 and y -0.5..7.5. It receives directional hit impulses with damping, and changes artwork at 65 and 30 HP. The final damaging hit grants one ultimate. While it exists or an ultimate is held, no second core spawns. Consumption or loss on ring-out starts a fresh 15–25 second delay. Pausing, countdown and match end freeze the simulation. Reset discards all core state.

Character animation alpha and HUD plate alpha generate orange contour effects; the same animation frame is used for outline and character. The standalone silhouette shader is referenced through Resources for builds. Render textures are released when training closes. Core art lives in Resources/UltimateCore. This is the local training implementation; NGO LAN integration is separate.

Run Core Brawl > Check Ultimate Core for spawn timing, hit direction, damage, arena bounds, last-hit ownership, consumption, ring-out, reset, asset loading and existing HUD/arena/combat checks.


## Percent knockback and ring-out pillar

Training launch strength is capped at 55: force × (0.55 + post-hit percent / 95). Combo-link hits use 18% horizontal strength; other hits use full strength and vertical speed 2 + strength / 2. Hitstun grows with launch speed up to 0.85 seconds. Revisit these initial tuning values through playtests.

Ring-out records the departure position before respawn, including the final stock. A transparent pillar sprite appears at the corresponding screen boundary, grows over 0.12 seconds and fades out by 0.65 seconds. It renders behind the HUD and continues fading after match end; reset clears it.

Sprite_RingoutPillar.png was generated with the built-in image tool: a tall narrow vertical knockout energy pillar on transparent background, ivory core, vermilion torn brush flames and black ink shards, matching the woodcut game style; no text or scenery. The earlier radial burst was discarded.


## Respawn platform

After a non-final training ring-out, the returning fighter rides a private floating platform from y=8.5 to y=4.5 over 1.5 seconds, using smooth interpolation. Movement and attacks are locked for the existing 2.2-second invulnerability period; the platform then disappears and gravity resumes. Other fighters do not collide with this private respawn platform. Initial match entry remains unchanged.

Sprite_RespawnPlatform.png is the approved transparent generated art: a side-view industrial ink platform with a flat ivory/black deck, orange energy strip and central reactor. Rendering crops export padding through UV coordinates without changing the original PNG. Respawn tests cover descent, locked inputs, immunity, disappearance, falling and reset.
