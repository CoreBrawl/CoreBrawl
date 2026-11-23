Kain combo FX preview

Open Assets/Scenes/Test_KainComboFX.unity and press Play.
The scene is deliberately excluded from build settings and the normal game flow.
J replays all three hits. 1/2/3 replay one hit. Space pauses.
The panel provides auto loop, facing flip, fighter visibility, playback speed and timeline scrubbing.
This is an effect timing/shape preview, not a combat simulation: it has no damage or collision.
The existing Kain Slash animation is reused for all three swings; its baked-in sword effects remain visible.
The new transparent slash sprite is rendered on separate VFX_ComboSlash1/2/3 objects,
with positions and angles tied to the painted sword grip on atlas frames 15 and 16.
All three swings follow the existing animation, without a mismatched reverse sweep.
Each hit starts 0.48 seconds apart and maps to the full 0.5-second Slash animation.
Frame 15 displays the broad contact arc; frame 16 rotates it down with the sword and fades it.
Wind-up and recovery frames have no added effect. The arc spans 2.8 by 2.15 world units before transparent margins (44 percent wider than the previous version).
All three hits use the same thick sword-following arc; hit two is 6 percent larger and hit three is 12 percent larger.
The editor creation command refuses to overwrite an existing scene.

Art generated with built-in image_gen; no CLI or external image API.
Prompt:
One single thick sword slash game VFX sprite on truly transparent background. Square canvas. A bold RIGHT-FACING CRESCENT slash: the shape of a closing parenthesis ), concave open side on the LEFT, convex cutting edge on the RIGHT. Broad vertical semicircular arc from upper left through far right middle to lower left, with sharp tapered horns. Thick sweeping ivory white blade-energy body with vermilion orange outer rim and rough black drybrush flecks. Solid broad central ribbon, 20 percent of overall effect diameter at thickest, not a thin line. Hand inked woodcut / screenprint graphic matching a black ivory orange sword fighting game. High contrast, rough tapered trailing brush tongues to the left, no blur, no bloom cloud, no text, no characters, no actual sword, no frame, no background. Effect fills central 80 percent of canvas with transparent margin. Symmetric upper and lower tips; strong readable broad slash silhouette suitable to attach directly around a sword's forward swing.

Validation: Unity compiled and generated the scene successfully; asset and timing checks passed.
Revised play-mode inspection confirmed the broad contact arc, downward sword-following arc and disappearance on recovery.
