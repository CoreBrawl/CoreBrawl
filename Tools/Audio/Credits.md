# Audio credits

Vesper's sound effects (`Assets/Resources/Vesper/Audio`) are mixed by `build_vesper_sfx.py` from these
CC0 / public-domain recordings. None of them require attribution; this note records where they came from.

| Pack | Author | Used for | Link |
|---|---|---|---|
| 37 hits/punches | Independent.nu | Body hits, smash hits, ultimate finish | https://opengameart.org/content/37-hitspunches |
| 20 sword sound effects (swings, clashes) | StarNinjas | Slashes, throw, barrage, metal ring | https://opengameart.org/content/20-sword-sound-effects-attacks-and-clashes |
| Impact | qubodup | Flesh layer on hits | https://opengameart.org/content/impact |
| RPG Audio | Kenney | Cloth (dash, roll), knife draw | https://kenney.nl/assets/rpg-audio |

`synth_vesper_sfx.py` holds the shared mixing helpers (reverb, normalizing, WAV writing).

## Music and shared sounds (`Assets/Resources/Audio`)

Copied or mixed by `build_game_audio.py`. All CC0 / public domain; attribution is not required.

| File | Source | Author | Link |
|---|---|---|---|
| `Music/BGM_Title.ogg` | Asianoriental1 | OpenGameArt user (CC0) | https://opengameart.org/content/asianoriental1 |
| `Music/BGM_Battle.ogg` | 16-bit Battle Theme I (loop) | HydroGene | https://opengameart.org/node/178920 |
| `Music/BGM_Victory.wav` | Victory Fanfare Short | cynicmusic | https://opengameart.org/content/victory-fanfare-short |
| `Music/BGM_Results.wav` | Oriental | Shadowfire452 | https://opengameart.org/node/15485 |
| `SFX/SFX_Ringout*.wav` | 150 Combat Sound Effects (explosions from Kenney Sci-fi Sounds and CoMiGo's Bleeps and Bloops) + Independent.nu hit | untamedpixels (compilation) | https://opengameart.org/node/195932 |
| `UI/UI_*.wav` | RPG Audio (bookFlip3, bookPlace3, metalLatch, drawKnife2, bookClose) | Kenney | https://kenney.nl/assets/rpg-audio |
| `UI/UI_PaperTear.wav`, `SFX/SFX_PaperTearShort.wav` | Synthesized fibre snaps timed to `PaperTear.shader`, plus RPG Audio bookFlip2/3 rustle | Kenney (rustle) | https://kenney.nl/assets/rpg-audio |

## Kain (`Assets/Resources/KainCombat/Audio`)

Mixed by `build_kain_sfx.py` from the same CC0 packs as Vesper (Independent.nu hits, StarNinjas swords and clashes,
qubodup Impact, Kenney RPG Audio and Impact Sounds) plus `low_frequency_explosion_001` and lentikula's
`Fire Spell Impact 1-5` (CC0, https://lentikula.itch.io/freecc0-basic-spell-impacts-sfx) from 150 Combat Sound Effects.
Flame roar and ember crackle layers are synthesized in the script.
