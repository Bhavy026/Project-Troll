"""
Regenerates every Project Troll sprite straight into the Unity project.

    python3 Tools/ArtGen/generate_all.py

Writes PNGs under Unity/Assets/_Project/Art/ and Art/art_manifest.json, which the
Unity importer (Editor/Tools/PixelArtImporter.cs) uses for 9-slice borders and pivots.
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

import gen_character  # noqa: E402
import gen_world      # noqa: E402
import gen_ui         # noqa: E402

ART = os.path.normpath(os.path.join(HERE, "..", "..", "Unity", "Assets", "_Project", "Art"))


def main():
    # world, traps, fx (fills gen_world.MANIFEST)
    sys.argv = ["gen_world.py", ART]
    gen_world.main()
    gen_ui.generate(gen_world.save, ART)
    sprites = dict(gen_world.MANIFEST)

    # player frames
    out = os.path.join(ART, "Characters", "Player")
    os.makedirs(out, exist_ok=True)
    for name, pose in gen_character.POSES.items():
        c = gen_character.frame(pose)
        rel = f"Characters/Player/player_{name}.png"
        c.save(os.path.join(ART, rel))
        # pivot at the collider centre: 22 px tall collider starting at the bottom row
        sprites[rel] = {"pivot": [0.5, 11 / 24]}

    entries = [{"path": p, "border": v.get("border", []), "pivot": v.get("pivot", [])}
               for p, v in sorted(sprites.items())]
    with open(os.path.join(ART, "art_manifest.json"), "w") as fh:
        json.dump({"ppu": 16, "sprites": entries}, fh, indent=1)
    print(f"generated {len(entries)} sprites into {ART}")


if __name__ == "__main__":
    main()
