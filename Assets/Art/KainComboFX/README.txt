Kain combo FX preview

Open Assets/Scenes/Test_KainComboFX.unity and press Play.
The scene is deliberately excluded from build settings and the normal game flow.
J replays all three hits. 1/2/3 replay one hit. Space pauses.
The panel provides auto loop, facing flip, fighter visibility, playback speed and timeline scrubbing.
This is an effect timing/shape preview, not a combat simulation: it has no damage or collision.
The existing Kain Slash animation is reused for all three swings; its baked-in sword effects remain visible.
The new transparent slash sprite is rendered on separate VFX_ComboSlash1/2/3 objects,
with alternating sweep angles, vertical flip on the second hit and a larger third hit.
Each hit starts 0.48 seconds apart; the effect begins at 0.18 seconds and lasts 0.24 seconds.
The editor creation command refuses to overwrite an existing scene.

Art generated with built-in image_gen; no CLI or external image API.
Prompt:
Use case: stylized-concept. Create ONE isolated game VFX sprite: a thin fast horizontal sword slash crescent for Kain's BASIC combo in a 2D side-view fighting game. Wide horizontal composition 3:1, fully transparent background, no text, no sheet, no frames, no characters, no weapon, no scenery. Shape: elegant elongated shallow crescent sweeping left to right, tapering long fine brush tails to the left, crisp upturned hooked tip to the right; ivory cutting edge, narrow vivid vermilion orange outer stroke, sparse tiny black ink flecks immediately along the slash. Hand inked woodcut / distressed screenprint art, drybrush torn edges but strong coherent silhouette. Restrained energy, NOT a huge ultimate explosion, no hazy clouds, no broad glow. Include small 10 percent transparent margin all sides. This single sprite will be rotated, stretched and faded for three successive sword swings in Unity.

Validation: Unity compiled and generated the scene successfully; asset and timing checks passed.
Play-mode inspection confirmed first, reverse and finishing strokes, timeline scrubbing and facing flip.
