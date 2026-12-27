# 9. Art Direction

## Identity

Project Troll is a **detailed, warm pixel-art** platformer. Everything is original and generated
by code in `Tools/ArtGen/` (no third-party or paid assets).

| Element | Project Troll |
|---|---|
| Hero | A young adventurer with dark hair, a red scarf, a teal jacket, navy trousers and brown boots. 16x24 px, dark outline, animated idle / run / jump / fall / land, squash-and-stretch. |
| Worlds | Three themes: **W1 The Training Ground** (sunny meadow, snowy mountains), **W2 The Betrayal** (foundry: hazard stripes, steel plates, factory skyline, lava pits), **W3 The Final Nightmare** (moonlit castle, mossy bricks, dead trees, iron fences). |
| Depth | Four background layers per world (sky, drifting clouds or smoke or fog, far, mid) that scroll at different speeds. Decorations on the ground. |
| Exit | An animated stone-arch portal with a teal swirl (the fake exit looks identical). |
| Feedback | Pixel dust on jump and landing, a pixel burst plus camera shake on death, a sparkle on respawn. |
| Fair tells | Disappearing floors have faint hairline cracks and sit as thin plates over pits; the crusher has visible teeth; lava fills foundry pits; distant hills sit well below the ground line so pits read as pits. |

## Originality guardrails

The genre (surprise-trap platformer) is shared with games like *Level Devil*, but our expression
must stay our own. Do not copy from any existing game:
- characters, silhouettes or colour schemes,
- level layouts or specific trap sequences,
- art, UI, fonts, sound effects or music,
- names, logos or store-page wording.

Game mechanics in general are not protected by copyright, but specific art, characters, level
designs, names and presentation can be. This document is guidance, not legal advice: before
release, check the final name and branding for trademark conflicts and get professional advice
if in doubt.

## Technical rules

- 16 pixels per unit; camera reference resolution 320x180 (Pixel Perfect Camera).
- Point filtering, no compression, full-rect sprite meshes, set automatically by
  `Editor/Tools/PixelArtImporter.cs` from `Art/art_manifest.json`.
- Terrain uses 9-slice sprites drawn in Tiled mode: blocks can be any size without stretching.
- Sorting orders: sky -100, clouds -95, far -90, mid -80, pit fill -20, decor -5, terrain 0,
  traps 4-5, player 10, particles 20.
- Decorations never overlap traps or triggers (art must not hide or fake a hazard).
- The player collider is 0.6 x 1.375 units; the sprite pivot sits at the collider centre.

## Regenerating art

```
python3 Tools/ArtGen/generate_all.py      # rewrites every sprite + manifest
# then in Unity: Tools > Project Troll > Build Bootstrap Scene / Build Trap Test Room
```
Previews: `Documentation/art_previews/` (world mock-ups, character frames, in-game screenshots).
