# Ink warrior training

The selected training art direction is the ink silhouette warrior and industrial colosseum. TRAINING opens the ink warrior selection directly. The previous pixel warrior and A/B switch have been removed; historical versions remain in Git.

Select WARRIOR, then start training. A/D or arrows move, Space double-jumps, J performs Iron Slash (13 damage), K performs Breach Rush (22 damage, 3.5 s cooldown), L evades (1.2 s cooldown), and I fires Core Breaker (42 damage, eight-second training recharge). T toggles the dummy/bot, R resets, U refills skills, P pauses, F2 displays contact bounds, and Esc returns to selection. Training has unlimited respawns and pauses when unfocused.

`InkArenaLayout` converts measured foreground platform edges to simulation coordinates. All four platform tops are physical. Support towers and the central reactor are scenery. Multiplayer maps remain separate from this local training room.

`Assets/Art/WarriorInk/Sprite_InkWarrior.aseprite` contains 24 frames on 320 x 320 canvases, feet aligned at y=288, and seven tags: Idle, Jump, Fall, Run, Slash, DashSlash, Hurt. Evade reuses a rush pose and the ultimate reuses a slash with a runtime projectile. Preserve slash contact at 0.24 s and rush contact at 0.20 s when editing. This is an initial playable animation pass.

The artwork was generated from the supplied stadium reference and prior warrior action sequence. Exact prompts are recorded in GenerationPrompts.txt. ImportInkWarrior.lua registers frames and cleans alpha in Aseprite.

Export with absolute paths: `--batch --list-tags Sprite_InkWarrior.aseprite --sheet-type rows --sheet-columns 6 --sheet Sprite_InkWarrior.png --format json-array --data Sprite_InkWarrior.json`. Place PNG/JSON in Assets/Resources/TrainingInk. Use bilinear filtering, no mipmaps, no compression and no NPOT scaling. The shared training font retains its OFL license in Assets/UI/Fonts/OFL.txt.

Unity batch entry: `InkArenaChecks.PrepareAndBuild`. It configures textures, validates the default warrior, platform alignment and landing, runs warrior/simulation/network checks, then builds Windows. Reports are in Builds. The editor menu Core Brawl > Play Warrior Training opens the title scene.

## Sword effects

The training renderer adds tapered ivory/orange slash arcs, movement-sampled rush/evade afterimages, converging ultimate charge streaks, a travelling crescent wave, and crossed contact sparks. Effects follow the simulation action clock and mirror with the fighter. Reset clears echoes; pause freezes effect progression. They do not change damage, range or cooldowns. The seven Aseprite animation tags remain editable independently of the procedural effects in TrainingRoomEffects.cs.
