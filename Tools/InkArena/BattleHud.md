# Battle HUD

- `Image_KainHud.png` / `Image_KainHudCOM.png`: transparent illustrated HUD plates.
- `Image_Numbers.png`: generated 4×4 numeric atlas; glyph order `0123456789.%:×∞!`.
- Fixed labels reuse `CharacterSelect/Image_LabelAtlas.png` sprites.
- In Unity, run **Core Brawl → Build Battle HUD Glyphs** after replacing the numeric atlas. Import processing preserves alpha and makes glyph RGB white for runtime tinting. The builder stores named sprite regions through Unity's sprite data provider.
- **Core Brawl → Check Battle HUD** validates resources, decimal formatting, timer rollover, variable/unlimited lives, fixed digit advances, and existing arena/combat checks.

The training HUD reads live damage, elapsed simulation time, and remaining stocks. Both fighters start with three stocks; each ring-out costs one, and zero ends the match. Restart restores three stocks and the countdown. The number renderer also supports `∞`, but training uses finite counts. LAN HUD integration is separate.

P opens the training menu (COM/dummy, reset, refill, return). Existing keyboard controls remain available. Main HUD lettering uses image assets; pause/result menus retain the existing font. The top-left TRAINING label and HIT/DAMAGE popup are hidden.

The plate art was recreated from the approved concept; it is not a pixel-exact extraction. The existing illustrated arena remains unchanged.
