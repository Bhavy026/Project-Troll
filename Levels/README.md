# Levels

Each level is one text file here (`W1-L01.txt` ... `W3-L36.txt`). In Unity, run
**Tools > Project Troll > Build All Levels** (or the batch command in `BUILD_NEXT_STEPS.md`) to turn
them into scenes (`Scenes/Levels/W*/`), level data (`Data/Levels/`), the level catalog
(`Resources/LevelCatalog`) and the build scene list. Don't edit the generated scenes by hand:
edit the text file and rebuild.

## File format

```
id: W1-L03                 # stable save ID: never change after release; must match the file name
name: Surprise!
difficulty: 1              # 1-5
par: 12                    # seconds for a player who knows the level
tags: hidden-spikes        # traps used (for the tracker / level select)
notes: What the level teaches and its gag.
timed: 1.6 1.0 0.5         # optional: timed spikes down-seconds, up-seconds, phase stagger per group
speed: 3                   # optional: moving platform speed
route:                     # known-good inputs that finish the level without dying (indented lines)
  R
  @x>12.5; J
grid:                      # the level, top row first; one character = one 16 px tile
...
```

## Grid characters

| Char | Meaning |
|---|---|
| `.` | empty |
| `#` | solid ground (auto-tiled with the world's tileset) |
| `=` | plank platform (top half of the cell) |
| `S` | player spawn (exactly one) |
| `E` | exit portal, 2 tiles tall (exactly one) |
| `C` | checkpoint flag |
| `^` | visible spikes (always dangerous) |
| `h` | T01 hidden spikes: pop up when a trigger fires |
| `d` | T02 cracked floor: falls 0.25 s after you stand on it |
| `c` | T03 falling ceiling (crusher): drops when triggered, then becomes solid |
| `m` | T04 moving platform: starts when stepped on, travels once |
| `M` | T04 moving platform that loops back and forth forever |
| `>` `<` `:` | travel cells for the platform: right / left / up (how far it moves) |
| `x` | T05 fake exit: flees to the `E` position when triggered |
| `t` | T08 timed spikes: rise and sink on a fixed cycle |
| `D` | T11 trapdoor: cracked floor that drops instantly when triggered |
| `!` | trigger column: fires the nearest triggered trap (`h c x D T G r R w`) to its right |
| `?` | trigger column: fires every triggered trap within 10 tiles to its right |

### "Trust your senses" tricks

The game's rule: **what looks dangerous is often harmless, and what looks normal is often the trap.**

| Char | Looks like | Really |
|---|---|---|
| `f` | real spikes | sink into the ground when the player comes within ~2.6 tiles. Harmless if you walk; players who jump them usually hit a high `!` that opens a `T` where they land |
| `k` | cracked floor (same art as `d`) | solid forever |
| `u` | a crusher | T22 hanging crusher: no tripwire. It watches the player and drops where they are heading (shakes 0.12 s first). Running under it is fatal; stop short, let it land, jump the block |
| `T` | plain ground, drawn with the real ground tiles (no tell at all) | trapdoor; drops when its trigger fires |
| `G` | plain ceiling, drawn with the real tiles | falling ceiling; fires when triggered |
| `P` | an ordinary plank | drops 0.3 s after you land on it |
| `K` | a checkpoint flag (raises like a real one) | saves nothing; springs every `h c x D T G` from 4 tiles behind to 6 tiles ahead |
| `i` | nothing (invisible) | solid block in the arc of a normal jump; appears when bumped |
| `%` | nothing | hesitation trigger: fires the traps within 2 tiles if the player stays in the column for 0.45 s. Put it under a `G` so waiting under the plain roof is what kills you |

### Things that come for you

| Char | What happens |
|---|---|
| `a` | T20 chaser: a stone statue (looks like decoration). Walk 2 tiles past it and it wakes and flies straight at you, through walls, at 6.2 tiles/s (you run at 7). Keep moving for ~45 tiles; it crumbles after `chase:` seconds (default 6). Don't put stops right after it |
| `R` | T19 sky drop, aimed: a boulder drops from above the screen where the player will be if they keep running. A shadow marks the spot. Stop and it lands ahead. Put it in the sky row with a `!` before it |
| `r` | T19 sky drop that falls on its own column |
| `w` | T21 arrow: flies in from the right edge of the screen at this row's height. In row 4 (head height) it misses a player on the ground and kills a jumper; in row 3 (ankle height) it must be jumped. Every level has at least one ankle-height arrow |

Optional header: `chase: 8` sets the chaser's give-up time for the level.

Rows 0-2 are usually ground (top at y = 3). The bottom row being open makes a pit; in World 2 pits
fill with lava. Every `h c x D T G` must have a trigger (`! ? % K`), or the build fails with a message.

## Solution routes

Commands, separated by `;` or new lines:

| Step | Meaning |
|---|---|
| `R` `L` `S` | hold right / hold left / stop |
| `J` | full jump; `j` short hop; `J0.2` hold jump 0.2 s |
| `@x>12` `@x<4` `@y>8` | wait until the player's position passes a value |
| `@g` | wait until landed |
| `@t0.9` | wait 0.9 s |
| `@safe` `@safe1.2` | wait until the next timed spikes stay down for 0.8 s (or 1.2 s) |
| `@px<11` `@py<2.8` | wait until the nearest moving platform's centre passes a value |

The level validation tests play every route in the real game physics and fail if the player
dies or doesn't reach the exit, so every level is proven completable without dying.

## Movement numbers (for designing)

Run speed 7 tiles/s. A full jump rises 3.2 tiles and covers about 5.8 tiles on flat ground, so
gaps up to 4 are comfortable and 5 is hard; ledges up to +2 are comfortable. The player is 0.6 x
1.375 tiles: a 2-tile-high corridor fits, but blocks jumping.
