"""Composes a 320x180 mock screen per world from generated art, to review the look."""
import json
import os
import sys

from PIL import Image

ART = sys.argv[1]
CHAR = sys.argv[2]
OUTDIR = sys.argv[3]
man = {e["path"]: e for e in json.load(open(os.path.join(ART, "art_manifest.json")))["sprites"]}


def load(rel):
    return Image.open(os.path.join(ART, rel)).convert("RGBA")


def nine(rel, w, h):
    """Emulates Unity's Tiled draw mode with sprite borders (corners fixed, edges/centre tiled)."""
    src = load(rel)
    l, b, r, t = man[rel].get("border") or [0, 0, 0, 0]
    sw, sh = src.size
    out = Image.new("RGBA", (w, h))
    # columns: [0,l) left, [l, w-r) tiled centre, [w-r, w) right; same for rows (image y down)
    def src_x(x):
        if x < l: return x
        if x >= w - r: return sw - (w - x)
        return l + (x - l) % (sw - l - r)
    def src_y(y):  # y from top
        if y < t: return y
        if y >= h - b: return sh - (h - y)
        return t + (y - t) % (sh - t - b)
    for x in range(w):
        for y in range(h):
            out.putpixel((x, y), src.getpixel((src_x(x), src_y(y))))
    return out


def tiled_h(rel, w):
    src = load(rel)
    out = Image.new("RGBA", (w, src.height))
    for x in range(0, w, src.width):
        out.alpha_composite(src, (x, 0))
    return out


def place(scene, img, x, y_bottom):
    """Paste with bottom-left at (x, y_bottom) in bottom-origin coordinates."""
    scene.alpha_composite(img, (int(x), 180 - int(y_bottom) - img.height))


DECO = {"w1_meadow": ["tuft", "flower_red", "bush", "flower_yellow", "rock", "sign"],
        "w2_foundry": ["barrel", "crate", "lamp", "pipes"],
        "w3_castle": ["pillar", "torch", "candles", "rubble"]}

for theme in ("w1_meadow", "w2_foundry", "w3_castle"):
    s = Image.new("RGBA", (320, 180))
    s.alpha_composite(load(f"Environments/{theme}/bg_sky.png"))
    place(s, tiled_h(f"Environments/{theme}/bg_clouds.png", 320), -40, 100)
    place(s, load(f"Environments/{theme}/bg_far.png"), -60 % 320 - 320, 22)
    place(s, load(f"Environments/{theme}/bg_far.png"), -60 % 320, 22)
    place(s, load(f"Environments/{theme}/bg_mid.png"), -20, 10)
    place(s, load(f"Environments/{theme}/bg_mid.png"), 300, 10)
    if theme == "w2_foundry":
        place(s, tiled_h(f"Environments/{theme}/lava.png", 64), 150, 12)
    # terrain
    place(s, nine(f"Tilesets/{theme}/ground.png", 150, 34), 0, 0)
    place(s, nine(f"Tilesets/{theme}/ground_cracked.png", 48, 34), 150, 0) if False else None
    place(s, nine(f"Tilesets/{theme}/ground.png", 70, 34), 205, 0)
    place(s, nine(f"Tilesets/{theme}/ground.png", 45, 66), 275, 0)
    place(s, nine(f"Tilesets/{theme}/platform.png", 40, 8), 160, 70)
    place(s, nine(f"Tilesets/{theme}/wall.png", 16, 180), -8, 0)
    # decorations
    xs = [20, 34, 70, 100, 230, 250]
    for i, name in enumerate(DECO[theme]):
        place(s, load(f"Environments/{theme}/deco_{name}.png"), xs[i], 34)
    # traps
    place(s, load("Traps/spikes.png"), 118, 34)
    place(s, load("Traps/crusher.png"), 222, 120)
    place(s, nine("Traps/lift.png", 32, 8), 185, 30)
    place(s, load("Traps/portal_1.png"), 300, 66)
    # player
    place(s, Image.open(os.path.join(CHAR, "player_run_2.png")).convert("RGBA"), 60, 33)
    place(s, Image.open(os.path.join(CHAR, "player_jump.png")).convert("RGBA"), 165, 95)
    s.resize((960, 540), Image.NEAREST).save(os.path.join(OUTDIR, f"mock_{theme}.png"))
print("ok")
