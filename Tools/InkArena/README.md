# A/B training comparison

A is the original pixel warrior and skyline training room. Its source, exports, font and background remain unchanged in `Assets/Art/Warrior` and `Assets/Resources/Training`. The original standalone build remains in outputs/WarriorTraining. Git tag `training-pixel-v1` points to the original implementation.

B adds an ink silhouette warrior, a full illustrated industrial arena backdrop, and a separate transparent foreground. The warrior has its own editable Aseprite source and seven animation tags. Timing and skills are shared with A. The central reactor is decorative in this training room; the training ultimate uses its existing eight-second recharge.

Choose A or B at the top of the character-selection screen. In either room, Tab or the comparison button switches versions and resets training positions, damage and cooldowns. The player can always return to A. Original standalone files are never replaced by the comparison build.

`InkArenaLayout` converts measured foreground platform edges to simulation coordinates. Four surfaces, including the slightly different left/right platform heights, are physical. F2 displays their contact edges. The black support towers and foreground reactor are scenery; players can pass through them.

Art was generated with the built-in image generation tool from the user's stadium reference and previous warrior action sequence. See GenerationPrompts.txt. `ImportInkWarrior.lua` creates a separate 320 x 320, 24-frame Aseprite file, aligns feet at y=288, retains full source resolution, cleans alpha and applies the established action timing.

Export using Aseprite with absolute paths: `--batch --list-tags Sprite_InkWarrior.aseprite --sheet-type rows --sheet-columns 6 --sheet Sprite_InkWarrior.png --format json-array --data Sprite_InkWarrior.json`.

Unity batch entry: `InkArenaChecks.PrepareAndBuild`. It sets B texture import options, verifies art and physical platform alignment, runs existing warrior/simulation/network checks, and builds Windows. See Builds/ink-arena-checks.txt and Builds/build-result.txt. B is an art-direction prototype for comparison; no choice is persisted as a final replacement.
