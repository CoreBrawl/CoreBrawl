# Warrior training

From Bootstrap/Title, open the mode menu, click TRAINING, select WARRIOR, then enter training. This local room uses ArenaSimulation and does not host or join a network session. The network Game scene and network player prefabs are unchanged.

## Controls

| Input | Action |
| --- | --- |
| A/D or arrows | Move |
| Space | Jump, double jump |
| J | Iron Slash: 13 damage, 0.24 s anticipation, 0.5 s total |
| K | Breach Rush: 22 damage, lunge begins at 0.12 s, hit at 0.20 s, 3.5 s cooldown |
| L | Evade: 0.18 s invulnerability, 1.2 s cooldown |
| I | Core Breaker: 42 damage projectile, consumes charge; training recharges after 8 s |
| T | Switch stationary target / active warrior bot and reset |
| R | Reset positions, damage, effects, cooldowns |
| U | Refill cooldowns and ultimate charge |
| P | Pause/resume |
| F2 | Show combat bounds |
| Esc | Return to character selection; again to mode menu |

Training has unlimited respawns. Leaving the application pauses local simulation. Hit reactions cancel attack windups; simultaneous skills have explicit priority. The existing prototype shares the revised warrior attack timings, while the NGO multiplayer controller is a separate system.

## Art source and re-export

`Assets/Art/Warrior/Sprite_Warrior.aseprite` contains 24 frames on 160 x 160 canvases, aligned to body center x=80 and ground y=144. There are seven named tags: Idle, Jump, Fall, Run, Slash, DashSlash, Hurt. Evade reuses a rush pose; Core Breaker reuses the slash with a runtime projectile. This is a first playable animation pass, not a final hand-polished animation set.

The original user-approved knight concept was the reference for a new sheet generated with the built-in image generation tool. `Tools/Warrior/ImportWarrior.lua` imports the generated 1536 x 1024 grid, samples at half resolution, aligns the feet and body, removes near-transparent background and neighboring effect fragments, and writes the editable source in Aseprite.

After editing the source in Aseprite, export with:

```powershell
& $aseprite --batch --list-tags Assets/Art/Warrior/Sprite_Warrior.aseprite --sheet-type rows --sheet-columns 6 --sheet Assets/Resources/Training/Sprite_Warrior.png --format json-array --data Assets/Resources/Training/Sprite_Warrior.json
```

Unity reads the exported rectangles, tags and frame durations. Preserve the Slash contact at 0.24 s and DashSlash contact at 0.20 s, or update ArenaSimulation and tests with the new timing. Keep point filtering, no mipmaps, no texture compression and no NPOT scaling. The shared Nanum Gothic font retains its OFL license in Assets/UI/Fonts/OFL.txt.

## Validation

`Core Brawl > Check Warrior Training` checks frame loading/timing, anticipation, hit direction/range, damage, cooldowns, interruption, dodge protection, double jump, projectile timing, simultaneous inputs, unlimited training respawns, and normal stock rules. `CoreBrawlBuild.Build` runs these checks and existing simulation/network checks before building Windows.

For an already-open editor, `Temp/Warrior.check-request` runs import preparation plus all checks and writes `Builds/warrior-result.txt`. The request is consumed only outside play mode. No scene regeneration is required.
