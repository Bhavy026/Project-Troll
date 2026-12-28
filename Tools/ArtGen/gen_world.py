"""
Generates world tilesets, backgrounds, decorations and trap art for Project Troll.
All art is original and procedurally drawn; re-run to regenerate identical files.

Usage: python3 gen_world.py <art_root_dir>
Writes PNGs under <art_root>/{Tilesets,Environments,Traps,UI} and art_manifest.json
(read by the Unity importer for 9-slice borders and pivots).
"""
import json
import math
import os
import sys

from pixel import Canvas, Rng, hexc, mix, shade

OUT = hexc("1b1726")

# ---------------------------------------------------------------- themes
THEMES = {
    "w1_meadow": dict(
        name="The Training Ground",
        grass=[hexc("9be564"), hexc("62c14a"), hexc("3f9a3a"), hexc("2f7a33")],
        dirt=[hexc("a8724b"), hexc("8a5a3b"), hexc("6e4530"), hexc("54331f")],
        stone=[hexc("b3ad9f"), hexc("8f897d"), hexc("6b665d")],
        sky=[hexc("4f9fe0"), hexc("7cbcef"), hexc("b4dcf7"), hexc("e3f4fd")],
        far=hexc("8aa6cf"), far_hi=hexc("eef5ff"),
        # muted towards the sky so distant hills never read as walkable ground
        mid=hexc("6fa98a"), mid_dk=hexc("5a9278"),
        cloud=hexc("ffffff"), cloud_sh=hexc("d4e6f5"),
        plank=[hexc("c08a55"), hexc("9a6a3e"), hexc("6e4a2a")],
    ),
    "w2_foundry": dict(
        name="The Betrayal",
        steel=[hexc("6c7383"), hexc("525867"), hexc("3e4351"), hexc("2c303b")],
        stripe=[hexc("f0b73a"), hexc("2a2a30")],
        rust=hexc("8a4a2a"),
        sky=[hexc("1e1220"), hexc("3a1c26"), hexc("7a3428"), hexc("d0603a")],
        far=hexc("3a2230"), far_hi=hexc("ffb347"),
        mid=hexc("2a1d26"), mid_dk=hexc("1d141b"),
        cloud=hexc("4a3a40"), cloud_sh=hexc("2e2428"),
        plank=[hexc("8a909e"), hexc("5c6270"), hexc("3a3e49")],
        lava=[hexc("ffd26a"), hexc("ff8a2a"), hexc("d4441c"), hexc("7a1e12")],
    ),
    "w3_castle": dict(
        name="The Final Nightmare",
        brick=[hexc("7d7699"), hexc("625c7d"), hexc("4b4663"), hexc("2e2a3c")],
        moss=[hexc("7fa35a"), hexc("5a7a4a")],
        sky=[hexc("0d0b1e"), hexc("1c1634"), hexc("33264f"), hexc("54386e")],
        far=hexc("241d3c"), far_hi=hexc("f0c060"),
        mid=hexc("1a1530"), mid_dk=hexc("120f22"),
        cloud=hexc("6a5a8a", 90), cloud_sh=hexc("4a3d6a", 70),
        plank=[hexc("8f88aa"), hexc("6a6485"), hexc("464160")],
        moon=hexc("f4e9c8"),
    ),
}

MANIFEST = {}


def h01(x, y, seed=0):
    """Deterministic hash noise in [0,1)."""
    n = (x * 374761393 + y * 668265263 + seed * 2147483647) & 0xFFFFFFFF
    n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
    return ((n ^ (n >> 16)) & 0xFFFF) / 65536.0


def save(c, root, rel, border=None, pivot=None):
    path = os.path.join(root, rel)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    c.save(path)
    entry = {}
    if border:
        entry["border"] = border  # [left, bottom, right, top] in px
    if pivot:
        entry["pivot"] = pivot  # normalised
    MANIFEST[rel.replace(os.sep, "/")] = entry


# ---------------------------------------------------------------- ground (9-slice)
GW, GH = 48, 44
GL, GR, GT, GB = 4, 4, 10, 4  # borders; centre tiles 40 x 30 px


def ground(theme, t, cracked=False):
    c = Canvas(GW, GH)
    for x in range(GW):
        for y in range(GH):
            c.put(x, y, base_body(theme, t, x, y))
    top_band(theme, t, c)
    if cracked:
        draw_cracks(c, t)
    edge_shade(c, t)
    return c


def base_body(theme, t, x, y):
    cx, cy = (x - GL) % 40, (y - GB) % 30
    n = h01(cx, cy, 7)
    if theme == "w1_meadow":
        d = t["dirt"]
        col = d[1] if n < 0.55 else d[0] if n < 0.75 else d[2]
        # pebbles: small 2x2 stones at fixed spots inside the tile
        for (px, py) in ((6, 5), (21, 18), (31, 8), (13, 24), (35, 22)):
            if 0 <= cx - px <= 1 and 0 <= cy - py <= 1:
                col = t["stone"][0] if (cx - px, cy - py) == (0, 1) else t["stone"][1]
        if h01(cx, cy, 3) > 0.94:
            col = d[3]
        return col
    if theme == "w2_foundry":
        s = t["steel"]
        px, py = cx % 20, cy % 15
        col = s[1] if n < 0.7 else s[2]
        if px == 0 or py == 0:
            col = s[3]                         # plate seams
        elif px == 1 or py == 14:
            col = s[0] if py != 14 else s[2]   # bevel
        if (px, py) in ((3, 3), (17, 3), (3, 12), (17, 12)):
            col = s[0]                         # rivets
        if h01(cx // 3, cy // 3, 11) > 0.9 and n > 0.5:
            col = mix(col, t["rust"], 0.6)     # rust patches
        return col
    # castle bricks 10x5, staggered
    b = t["brick"]
    row = cy // 5
    bx = (cx + (5 if row % 2 else 0)) % 10
    by = cy % 5
    if by == 0 or bx == 0:
        return b[3]
    col = b[1] if n < 0.6 else b[2]
    if by == 4:
        col = b[0]
    if h01((cx + (5 if row % 2 else 0)) // 10, row, 5) > 0.8 and n > 0.6:
        col = t["moss"][1]
    return col


def top_band(theme, t, c):
    top = GH - 1
    for x in range(GW):
        cx = (x - GL) % 40
        if theme == "w1_meadow":
            g = t["grass"]
            drip = 1 + int(h01(cx, 0, 9) * 3.2)       # grass hanging into dirt
            for k in range(5 + drip):
                y = top - k
                col = g[0] if k == 0 else g[1] if k < 3 else g[2] if k < 5 else g[3]
                if k == 0 and h01(cx, 1, 2) > 0.5:
                    col = g[1]
                c.put(x, y, col)
        elif theme == "w2_foundry":
            s = t["stripe"]
            for k in range(5):
                y = top - k
                col = s[0] if ((cx + k) // 4) % 2 == 0 else s[1]
                if k == 0:
                    col = shade(col, 1.15)
                c.put(x, y, col)
            c.put(x, top - 5, t["steel"][3])
        else:
            b = t["brick"]
            for k in range(4):
                c.put(x, top - k, b[0] if k == 0 else shade(b[0], 0.9) if k < 3 else b[3])
            mlen = int(h01(cx, 4, 13) * 5) if h01(cx // 3, 2, 17) > 0.55 else 0
            for k in range(mlen):
                c.put(x, top - k, t["moss"][0] if k < 2 else t["moss"][1])
    # rounded top corners
    c.put(0, top, (0, 0, 0, 0))
    c.put(GW - 1, top, (0, 0, 0, 0))


def draw_cracks(c, t):
    """Faint hairline cracks: a fair hint that this floor is not quite right."""
    dark = OUT[:3] + (150,)
    for start in (8, 27):
        x, y = start, GH - 6
        for i in range(12):
            base = c.get(x, y)
            if base[3]:
                c.put(x, y, mix(base, dark, 0.45))
            x += 1 if h01(start, i, 21) > 0.4 else 0
            y -= 1
            if h01(start, i, 23) > 0.75:
                x -= 1


def edge_shade(c, t):
    """Darken left/right/bottom borders so blocks read as solid shapes."""
    for y in range(GH - 1):
        for x in (0, GW - 1):
            p = c.get(x, y)
            if p[3]:
                c.put(x, y, shade(p, 0.62))
        for x in (1, GW - 2):
            p = c.get(x, y)
            if p[3]:
                c.put(x, y, shade(p, 0.85))
    for x in range(GW):
        for y, f in ((0, 0.6), (1, 0.8)):
            p = c.get(x, y)
            if p[3]:
                c.put(x, y, shade(p, f))


def ground_tiles(theme, t):
    """
    16x16 auto-tiles cut from the ground block, one per exposure mask
    (bit 1 = top open, 2 = right, 4 = bottom, 8 = left) and two variants each.
    Neighbouring tiles join seamlessly, so level terrain can be any shape.
    """
    src = ground(theme, t)
    tiles = {}
    for mask in range(16):
        top, right, bottom, left = mask & 1, mask & 2, mask & 4, mask & 8
        for v in range(2):
            c = Canvas(16, 16)
            for y in range(16):
                if top and (y >= 4 or not bottom):
                    sy = GH - 16 + y
                elif bottom and y < 8:
                    sy = y
                elif bottom and not top:
                    sy = y
                else:
                    sy = 18 + y - (6 if v else 0)
                for x in range(16):
                    if left and (x < 8 or not right):
                        sx = x
                    elif right and (x >= 8 or not left):
                        sx = GW - 16 + x
                    else:
                        sx = 16 + x + (8 if v else 0)
                    c.put(x, y, src.get(sx, sy))
            tiles[(mask, v)] = c
    return tiles


# ---------------------------------------------------------------- platform & wall
def platform(theme, t):
    w, hgt = 24, 8
    c = Canvas(w, hgt)
    p = t["plank"]
    for x in range(w):
        for y in range(hgt):
            cx = (x - 4) % 16
            col = p[0] if y >= hgt - 2 else p[1]
            if theme == "w1_meadow" and cx % 8 == 0:
                col = p[2]                                 # plank joints
            if theme == "w2_foundry" and y in (2, 3) and cx % 6 in (2, 3):
                col = p[2]                                 # girder holes
            if theme == "w3_castle" and cx % 8 == 0 and y < hgt - 1:
                col = p[2]
            if y == hgt - 1:
                col = shade(p[0], 1.15)
            if y == 0:
                col = p[2]
            c.put(x, y, col)
    for y in range(hgt):
        for x in (0, w - 1):
            c.put(x, y, shade(c.get(x, y), 0.6))
    if theme == "w1_meadow":
        for x in range(1, w - 1):
            if h01(x, 0, 31) > 0.45:
                c.put(x, hgt - 1, t["grass"][1])
    return c


def wall(theme, t):
    w, hgt = 48, 44
    c = Canvas(w, hgt)
    for x in range(w):
        for y in range(hgt):
            cx, cy = (x - 4) % 40, (y - 4) % 36
            n = h01(cx, cy, 41)
            if theme == "w1_meadow":
                s = t["stone"]
                row = cy // 6
                bx = (cx + (6 if row % 2 else 0)) % 12
                col = s[1] if n < 0.6 else s[2]
                if cy % 6 == 0 or bx == 0:
                    col = shade(s[2], 0.7)
                elif cy % 6 == 5:
                    col = s[0]
            elif theme == "w2_foundry":
                s = t["steel"]
                col = s[2] if n < 0.7 else s[3]
                if cx % 10 == 0:
                    col = s[3]
                if cx % 10 == 1:
                    col = s[1]
            else:
                b = t["brick"]
                row = cy // 6
                bx = (cx + (6 if row % 2 else 0)) % 12
                col = shade(b[2], 0.8) if n < 0.6 else shade(b[3], 1.1)
                if cy % 6 == 0 or bx == 0:
                    col = b[3]
            c.put(x, y, col)
    for y in range(hgt):
        for x in (0, w - 1):
            c.put(x, y, shade(c.get(x, y), 0.6))
    return c


# ---------------------------------------------------------------- backgrounds
BW = 320


def dither_gradient(c, colors, y0, y1):
    """Vertical banded gradient with a checker dither between bands (top colour first)."""
    bands = len(colors)
    for y in range(y0, y1):
        t = (y1 - 1 - y) / max(1, (y1 - y0 - 1))      # 0 at top, 1 at bottom
        f = t * (bands - 1)
        i = min(int(f), bands - 2)
        frac = f - i
        for x in range(c.w):
            use_next = frac > 0.5
            if 0.42 < frac < 0.58:
                use_next = (x + y) % 2 == 0
            c.put(x, y, colors[i + 1] if use_next else colors[i])


def sky(theme, t):
    c = Canvas(BW, 180)
    dither_gradient(c, t["sky"], 0, 180)
    r = Rng(5)
    if theme == "w1_meadow":
        cx, cy = 262, 146
        for x in range(cx - 12, cx + 13):
            for y in range(cy - 12, cy + 13):
                d = math.hypot(x - cx, y - cy)
                if d < 9:
                    c.put(x, y, hexc("fff6c8"))
                elif d < 12 and (x + y) % 2 == 0:
                    c.put(x, y, hexc("fde9a0"))
    elif theme == "w3_castle":
        for _ in range(90):
            x, y = r.int(0, BW - 1), r.int(60, 179)
            c.put(x, y, hexc("e8e4ff") if r.next() > 0.3 else hexc("8a80c0"))
        cx, cy = 70, 148
        for x in range(cx - 10, cx + 11):
            for y in range(cy - 10, cy + 11):
                d = math.hypot(x - cx, y - cy)
                if d < 8:
                    shadow = math.hypot(x - cx - 3, y - cy - 2) < 7
                    c.put(x, y, shade(t["moon"], 0.85) if shadow else t["moon"])
    else:
        for _ in range(40):
            x, y = r.int(0, BW - 1), r.int(0, 90)
            c.put(x, y, hexc("ff9a4a", 160))           # embers
    return c


def ridge(x, period, waves, base, amp):
    v = base
    for k, (freq, a, ph) in enumerate(waves):
        v += amp * a * math.sin(2 * math.pi * freq * x / period + ph)
    return v


def far_layer(theme, t):
    hgt = 110
    c = Canvas(BW, hgt)
    if theme == "w1_meadow":
        for x in range(BW):
            top = int(ridge(x, BW, [(1, 1.0, 0.3), (3, 0.45, 1.1), (7, 0.2, 2.0)], 62, 26))
            for y in range(top):
                col = t["far"]
                if y > top - 6 and top > 72:
                    col = t["far_hi"]                  # snow caps
                elif (x * 3 + y * 2) % 23 == 0:
                    col = shade(t["far"], 0.93)
                c.put(x, y, col)
    elif theme == "w2_foundry":
        r = Rng(17)
        x = 0
        while x < BW:
            w = r.int(18, 40)
            top = r.int(30, 70)
            for xx in range(x, min(BW, x + w)):
                for y in range(top):
                    c.put(xx, y, t["far"])
            for wx in range(x + 3, min(BW, x + w) - 2, 5):           # lit windows
                for wy in range(8, top - 5, 7):
                    if r.next() > 0.45:
                        c.put(wx, wy, t["far_hi"])
                        c.put(wx + 1, wy, shade(t["far_hi"], 0.8))
            if r.next() > 0.4:                                       # chimney
                cxp = x + r.int(3, max(3, w - 6))
                ch = r.int(15, 32)
                for xx in range(cxp, min(BW, cxp + 4)):
                    for y in range(top, min(hgt, top + ch)):
                        c.put(xx, y, t["far"])
            x += w + r.int(0, 6)
    else:
        r = Rng(29)
        for x in range(BW):
            for y in range(28):
                c.put(x, y, t["far"])
        x = 4
        while x < BW - 10:
            w = r.int(10, 18)
            top = r.int(45, 85)
            for xx in range(x, x + w):
                for y in range(top):
                    c.put(xx, y, t["far"])
                if (xx - x) % 3 == 0:                                # crenellations
                    for y in range(top, top + 3):
                        c.put(xx, y, t["far"])
            if r.next() > 0.5:                                       # pointed roof
                for k in range(w // 2 + 1):
                    for xx in range(x + k, x + w - k):
                        c.put(xx, top + k, t["far"])
            for wy in range(20, top - 6, 12):
                if r.next() > 0.4:
                    c.put(x + w // 2, wy, t["far_hi"])
                    c.put(x + w // 2, wy + 1, t["far_hi"])
            x += w + r.int(8, 22)
    return c


def mid_layer(theme, t):
    hgt = 80
    c = Canvas(BW, hgt)
    if theme == "w1_meadow":
        for x in range(BW):
            top = int(ridge(x, BW, [(2, 1.0, 0.0), (5, 0.35, 1.7)], 26, 9))
            for y in range(top):
                c.put(x, y, t["mid"] if y < top - 2 else shade(t["mid"], 1.1))
        r = Rng(3)
        x = 6
        while x < BW - 8:                                            # round trees
            base = int(ridge(x, BW, [(2, 1.0, 0.0), (5, 0.35, 1.7)], 26, 9))
            rad = r.int(5, 9)
            cyy = base + rad + r.int(2, 6)
            for xx in range(x - rad, x + rad + 1):
                for y in range(cyy - rad, cyy + rad + 1):
                    if math.hypot(xx - x, y - cyy) <= rad:
                        lit = (xx - x) + (y - cyy) > rad * 0.4
                        c.put(xx % BW, y, shade(t["mid"], 1.12) if lit else t["mid_dk"])
            for y in range(base - 1, cyy - rad + 1):
                c.put(x, y, hexc("4a3526"))
            x += r.int(14, 30)
    elif theme == "w2_foundry":
        for x in range(BW):
            for y in range(18):
                c.put(x, y, t["mid"])
        for x0 in range(0, BW, 40):                                  # truss towers
            for y in range(18, 64):
                c.put(x0 + 2, y, t["mid"])
                c.put(x0 + 9, y, t["mid"])
                if (y - 18) % 8 < 1:
                    for xx in range(x0 + 2, x0 + 10):
                        c.put(xx, y, t["mid"])
                d = (y - 18) % 8
                c.put(x0 + 2 + d, y, t["mid"])
        for x in range(BW):                                          # pipe
            for y in (44, 45, 46):
                c.put(x, y, t["mid_dk"] if y != 46 else shade(t["mid"], 1.3))
    else:
        for x in range(BW):
            top = int(ridge(x, BW, [(3, 1.0, 0.5), (7, 0.3, 1.0)], 14, 4))
            for y in range(top):
                c.put(x, y, t["mid"])
        r = Rng(41)
        x = 10
        while x < BW - 10:                                           # dead trees
            base = int(ridge(x, BW, [(3, 1.0, 0.5), (7, 0.3, 1.0)], 14, 4))
            ht = r.int(25, 45)
            for y in range(base, base + ht):
                c.put(x, y, t["mid"])
                c.put(x + 1, y, t["mid"])
            for k in range(3):
                by = base + ht - 6 - k * 7
                dirn = 1 if k % 2 == 0 else -1
                for i in range(r.int(4, 8)):
                    c.put(x + dirn * i, by + i // 2, t["mid"])
            x += r.int(25, 50)
        for x in range(BW):                                          # iron fence
            if x % 6 == 0:
                for y in range(10, 24):
                    c.put(x, y, t["mid_dk"])
                c.put(x, 24, t["mid_dk"])
            c.put(x, 21, t["mid_dk"])
    return c


def cloud_layer(theme, t):
    hgt = 70
    c = Canvas(BW, hgt)
    r = Rng(77)
    for k in range(7):
        cx = int(k * BW / 7 + r.int(0, 20))
        cy = r.int(25, 55)
        for j in range(r.int(3, 5)):
            bx = cx + j * r.int(6, 10)
            by = cy + r.int(-3, 3)
            rad = r.int(5, 10)
            for x in range(bx - rad, bx + rad + 1):
                for y in range(by - rad // 2, by + rad + 1):
                    if ((x - bx) ** 2) / rad ** 2 + ((y - by) ** 2) / (rad * 0.7) ** 2 <= 1:
                        lower = y < by - rad * 0.1
                        c.put(x % BW, y, t["cloud_sh"] if lower else t["cloud"])
    return c


# ---------------------------------------------------------------- decorations
def deco(theme, t):
    out = {}
    if theme == "w1_meadow":
        g = t["grass"]
        c = Canvas(8, 6)                                       # grass tuft
        for x, hgt in ((1, 3), (2, 5), (3, 4), (4, 5), (5, 3), (6, 4)):
            for y in range(hgt):
                c.put(x, y, g[1] if y < hgt - 1 else g[0])
        out["tuft"] = c
        for name, petal in (("flower_red", hexc("e94f4f")), ("flower_yellow", hexc("f6d04d"))):
            c = Canvas(7, 8)
            for y in range(4):
                c.put(3, y, g[2])
            c.put(2, 1, g[1]); c.put(4, 2, g[1])
            for dx, dy in ((0, 1), (1, 0), (-1, 0), (0, -1)):
                c.put(3 + dx, 5 + dy, petal)
            c.put(3, 5, hexc("fff2a8"))
            c.outline(OUT)
            out[name] = c
        c = Canvas(10, 6)                                      # rock
        s = t["stone"]
        for x in range(1, 9):
            for y in range(0, 4 if 2 <= x <= 7 else 2):
                c.put(x, y, s[0] if y >= 2 and x < 6 else s[1])
        c.outline(OUT)
        out["rock"] = c
        c = Canvas(20, 12)                                     # bush
        for bx, by, rad in ((6, 4, 4), (11, 6, 5), (15, 4, 3.5)):
            for x in range(20):
                for y in range(12):
                    if math.hypot(x - bx, y - by) <= rad:
                        c.put(x, y, g[1] if (x - bx) + (y - by) > 1 else g[2])
        c.outline(OUT)
        out["bush"] = c
        c = Canvas(12, 14)                                     # signpost (arrow, no text)
        p = t["plank"]
        for y in range(9):
            c.put(5, y, p[2]); c.put(6, y, p[1])
        for x in range(1, 10):
            for y in range(8, 12):
                c.put(x, y, p[0] if y > 9 else p[1])
        for k in range(3):
            c.put(10 + k - 1, 9 + k // 2, p[0]); c.put(10, 10, p[0])
        c.put(4, 10, p[2]); c.put(5, 10, p[2]); c.put(6, 10, p[2]); c.put(7, 10, p[2]); c.put(7, 11, p[2]); c.put(7, 9, p[2])
        c.outline(OUT)
        out["sign"] = c
    elif theme == "w2_foundry":
        s = t["steel"]
        c = Canvas(12, 14)                                     # barrel
        for x in range(1, 11):
            for y in range(1, 13):
                col = hexc("b5452b") if 2 < x < 9 else hexc("8a3220")
                if y in (3, 9):
                    col = s[3]
                c.put(x, y, col)
        c.outline(OUT)
        out["barrel"] = c
        c = Canvas(14, 14)                                     # crate
        for x in range(1, 13):
            for y in range(1, 13):
                col = s[1]
                if x in (1, 12) or y in (1, 12) or x == y or x == 13 - y:
                    col = s[2]
                c.put(x, y, col)
        c.outline(OUT)
        out["crate"] = c
        c = Canvas(8, 14)                                      # warning lamp
        for y in range(1, 9):
            c.put(3, y, s[2]); c.put(4, y, s[2])
        for x in range(2, 6):
            for y in range(9, 13):
                c.put(x, y, t["stripe"][0] if y > 10 else hexc("ff6a3a"))
        c.outline(OUT)
        out["lamp"] = c
        c = Canvas(16, 10)                                     # pipe stack
        for row, y0 in enumerate((1, 5)):
            for x in range(1 + row * 2, 15 - row * 2):
                for y in range(y0, y0 + 4):
                    c.put(x, y, s[0] if y == y0 + 3 else s[1] if y > y0 else s[3])
        c.outline(OUT)
        out["pipes"] = c
    else:
        b = t["brick"]
        c = Canvas(10, 22)                                     # broken pillar
        for x in range(2, 8):
            for y in range(1, 18 - (3 if x > 5 else 0)):
                c.put(x, y, b[0] if x < 4 else b[1])
        for x in range(1, 9):
            c.put(x, 1, b[2]); c.put(x, 2, b[1])
        c.outline(OUT)
        out["pillar"] = c
        c = Canvas(8, 18)                                      # standing torch
        for y in range(1, 11):
            c.put(3, y, hexc("4b3324")); c.put(4, y, hexc("6b4a2a"))
        for x, y, col in ((2, 11, hexc("ff8a2a")), (3, 11, hexc("ffd26a")), (4, 11, hexc("ffd26a")), (5, 11, hexc("ff8a2a")),
                          (3, 12, hexc("ffd26a")), (4, 12, hexc("fff2c0")), (3, 13, hexc("ff8a2a")), (4, 14, hexc("ff8a2a"))):
            c.put(x, y, col)
        c.outline(OUT)
        out["torch"] = c
        c = Canvas(10, 8)                                      # candles
        for x0, hgt in ((2, 4), (5, 6), (7, 3)):
            for y in range(1, hgt):
                c.put(x0, y, hexc("e8e0c8"))
            c.put(x0, hgt, hexc("ffd26a"))
        c.outline(OUT)
        out["candles"] = c
        c = Canvas(12, 6)                                      # rubble
        for x in range(1, 11):
            for y in range(1, 3 if x % 4 else 4):
                c.put(x, y, b[1] if (x + y) % 3 else b[0])
        c.outline(OUT)
        out["rubble"] = c
    return out


# ---------------------------------------------------------------- traps & fx
def spikes():
    c = Canvas(32, 10)
    for i in range(4):
        x0 = i * 8
        for x in range(8):
            hgt = int(9 * (1 - abs(x - 3.5) / 4.0)) + 1
            for y in range(1, hgt):
                col = hexc("e6e9f0") if x < 4 else hexc("9aa0b0")
                if x == 3 and y > hgt - 3:
                    col = hexc("ffffff")
                c.put(x0 + x, y, col)
    for x in range(32):
        c.put(x, 0, hexc("5c6270"))
        c.put(x, 1, hexc("7a8090"))
    return c


def spikes_tile():
    """One 16 px tile of spikes (two points) for runs of any width (drawn tiled)."""
    c = Canvas(16, 10)
    for i in range(2):
        x0 = i * 8
        for x in range(8):
            hgt = int(9 * (1 - abs(x - 3.5) / 4.0)) + 1
            for y in range(1, hgt):
                col = hexc("e6e9f0") if x < 4 else hexc("9aa0b0")
                if x == 3 and y > hgt - 3:
                    col = hexc("ffffff")
                c.put(x0 + x, y, col)
    for x in range(16):
        c.put(x, 0, hexc("5c6270"))
        c.put(x, 1, hexc("7a8090"))
    return c


def checkpoint(active):
    """Flag on a pole: grey and lowered when inactive, teal and raised once reached."""
    c = Canvas(16, 32)
    for y in range(1, 30):
        c.put(4, y, hexc("8a6a4a"))
        c.put(5, y, hexc("6b4f36"))
    c.rect(3, 0, 6, 1, hexc("5a564e"))
    c.put(4, 30, hexc("f0d070")); c.put(5, 30, hexc("f0d070"))
    top = 28 if active else 14
    cloth = hexc("3fd0c0") if active else hexc("8a8a96")
    cloth_sh = hexc("2a9d8f") if active else hexc("66666f")
    for k in range(6):
        for x in range(6, 6 + 8 - k):
            c.put(x, top - k, cloth if k < 3 else cloth_sh)
    if active:
        c.put(9, top - 1, hexc("ffffff")); c.put(10, top - 2, hexc("ffffff"))
    c.outline(OUT)
    return c


def crusher():
    c = Canvas(32, 16)
    for x in range(32):
        for y in range(4, 16):
            col = hexc("5a5f6e")
            if y == 15 or x == 0:
                col = hexc("8a90a0")
            if y == 4 or x == 31:
                col = hexc("2c303b")
            c.put(x, y, col)
    for (rx, ry) in ((3, 12), (28, 12), (3, 7), (28, 7)):
        c.put(rx, ry, hexc("b0b6c4"))
        c.put(rx + 1, ry - 1, hexc("2c303b"))
    for i in range(8):                                           # teeth: shows it's dangerous below
        for k in range(4):
            for x in range(i * 4 + k // 2, i * 4 + 4 - k // 2):
                c.put(x, 3 - k, hexc("c8ccd6") if x < i * 4 + 2 else hexc("8a90a0"))
    for x in range(6, 26):                                       # warning stripe
        if (x // 3) % 2 == 0:
            c.put(x, 10, hexc("f0b73a")); c.put(x, 9, hexc("f0b73a"))
    return c


def lift():
    c = Canvas(32, 8)
    for x in range(32):
        for y in range(8):
            col = hexc("b0844e") if y >= 4 else hexc("8a6238")
            if x % 8 == 0:
                col = hexc("5a3e22")
            if y == 7:
                col = hexc("d4a56a")
            if y <= 1:
                col = hexc("6c7383")
            c.put(x, y, col)
    for x in list(range(0, 3)) + list(range(29, 32)):
        for y in range(8):
            c.put(x, y, hexc("525867") if y < 7 else hexc("8a90a0"))
    c.put(1, 4, hexc("b0b6c4")); c.put(30, 4, hexc("b0b6c4"))
    return c


def portal(frame):
    c = Canvas(16, 32)
    stone, stone_dk, stone_hi = hexc("8f897d"), hexc("5a564e"), hexc("b8b2a4")
    # arch frame
    for x in range(16):
        for y in range(32):
            inside_arch = 3 <= x <= 12 and y <= 24
            top_round = y > 24 and math.hypot(x - 7.5, y - 24) <= 5
            outer = math.hypot(x - 7.5, y - 24) <= 8 if y > 24 else True
            if not outer:
                continue
            if inside_arch or top_round:
                continue
            col = stone if (x // 4 + y // 4) % 2 == 0 else shade(stone, 0.9)
            if y % 4 == 0:
                col = stone_dk
            if x in (0, 15):
                col = stone_dk
            c.put(x, y, col)
    # swirl
    for x in range(3, 13):
        for y in range(1, 30):
            inside = (y <= 24) or math.hypot(x - 7.5, y - 24) <= 5
            if not inside:
                continue
            dx, dy = x - 7.5, (y - 14) * 0.6
            ang = math.atan2(dy, dx) + frame * math.pi / 2
            rad = math.hypot(dx, dy)
            v = (math.sin(ang * 2 + rad * 1.3) + 1) / 2
            col = mix(hexc("1f7f9a"), hexc("7ff0f0"), v)
            if rad < 1.5:
                col = hexc("e8ffff")
            c.put(x, y, col)
    c.put(7, 30, stone_hi); c.put(8, 30, stone_hi)
    c.outline(OUT)
    return c


def lava_strip(t):
    c = Canvas(32, 24)
    lv = t["lava"]
    for x in range(32):
        surf = 21 + int(1.5 * math.sin(x / 32 * 2 * math.pi * 2))
        for y in range(24):
            if y > surf:
                continue
            col = lv[2] if y < surf - 4 else lv[1] if y < surf - 1 else lv[0]
            if y < 10:
                col = lv[3] if (x + y) % 3 else lv[2]
            c.put(x, y, col)
    return c


def statue(state):
    """T20 chaser: a squat stone gargoyle. state 0 = asleep (looks like decoration), 1/2 = awake frames."""
    c = Canvas(16, 16)
    stone, dk, hi = hexc("8d8f99"), hexc("5d5f6a"), hexc("b9bbc4")
    if state:
        stone, dk, hi = hexc("7a7484"), hexc("4a4352"), hexc("a79fb2")
    lift = 1 if state == 2 else 0
    for x in range(16):
        for y in range(16):
            dx, dy = (x - 7.5) / 6.5, (y - 7 - lift) / 6.0
            if dx * dx + dy * dy > 1 or y < 1 + lift:
                continue
            col = stone if (x + y) % 5 else shade(stone, 0.92)
            if dy > 0.55 and dx < 0:
                col = hi
            if dy < -0.6:
                col = dk
            c.put(x, y, col)
    for ex in (1, 13) if True else ():
        for k in range(3):                       # little ears / horns
            c.put(ex + (k if ex == 1 else -k) // 2, 12 + lift + k, dk)
    if state == 0:
        for x in (4, 5, 10, 11):                 # closed eyes
            c.put(x, 8, dk)
        if True:
            c.put(7, 5, dk); c.put(8, 5, dk)     # calm mouth
        for x in range(2, 14):                   # pedestal
            c.put(x, 0, hexc("6b6355")); 
    else:
        for (x, y) in ((4, 8), (5, 8), (10, 8), (11, 8), (4, 9), (11, 9)):
            c.put(x, y + lift, hexc("ff4a3a"))   # glowing eyes
        c.put(5, 9 + lift, hexc("ffd0a0")); c.put(10, 9 + lift, hexc("ffd0a0"))
        for x in range(5, 11):                   # open mouth with teeth
            c.put(x, 4 + lift, hexc("2a1620"))
            if x % 2 == 0:
                c.put(x, 5 + lift, hexc("f2ede0"))
        wing = 3 if state == 1 else 1            # flapping stubby wings
        for k in range(wing):
            c.put(0, 8 + lift + k, dk); c.put(15, 8 + lift + k, dk)
    c.outline(OUT)
    return c


def boulder():
    c = Canvas(16, 16)
    base, dk, hi = hexc("7d6a58"), hexc("4e4034"), hexc("a8927a")
    for x in range(16):
        for y in range(16):
            d = math.hypot(x - 7.5, y - 7.5)
            if d > 7.2 - (0.8 if (x * 3 + y) % 7 == 0 else 0):
                continue
            col = base
            if (x - 7.5) * -0.6 + (y - 7.5) * 0.8 > 3:
                col = hi
            elif (x - 7.5) * 0.6 + (y - 7.5) * -0.8 > 3:
                col = dk
            c.put(x, y, col)
    for (x, y) in ((5, 6), (6, 5), (10, 9), (9, 10), (11, 4)):
        c.put(x, y, dk)
    c.outline(OUT)
    return c


def drop_shadow():
    c = Canvas(16, 4)
    for x in range(16):
        for y in range(4):
            if ((x - 7.5) / 8) ** 2 + ((y - 1.5) / 2) ** 2 <= 1:
                c.put(x, y, hexc("1a1420", 150 if abs(x - 7.5) < 5 else 90))
    return c


def arrow():
    c = Canvas(16, 5)
    for x in range(3, 14):
        c.put(x, 2, hexc("8a6238"))
    for k in range(3):                            # head points left
        for y in range(2 - k, 3 + k):
            c.put(k, y, hexc("c8ccd6") if k else hexc("eef0f4"))
    for x in (13, 14, 15):                        # fletching
        c.put(x, 3 + (x - 13) // 2, hexc("d84a4a")); c.put(x, 1 - (x - 13) // 2, hexc("d84a4a"))
    c.put(3, 2, hexc("5a3e22"))
    return c


def edge_warning():
    c = Canvas(8, 8)
    for x in range(8):
        for y in range(8):
            if abs(x - 3.5) + abs(y - 3.5) <= 4:
                c.put(x, y, hexc("f0b73a"))
    for y in (3, 4, 5, 6):
        c.put(3, y, hexc("2a1620")); c.put(4, y, hexc("2a1620"))
    c.put(3, 1, hexc("2a1620")); c.put(4, 1, hexc("2a1620"))
    c.outline(OUT)
    return c


def main():
    root = sys.argv[1]
    for theme, t in THEMES.items():
        save(ground(theme, t), root, f"Tilesets/{theme}/ground.png", border=[GL, GB, GR, GT])
        save(ground(theme, t, cracked=True), root, f"Tilesets/{theme}/ground_cracked.png", border=[GL, GB, GR, GT])
        save(platform(theme, t), root, f"Tilesets/{theme}/platform.png", border=[4, 0, 4, 0])
        for (mask, v), c in ground_tiles(theme, t).items():
            save(c, root, f"Tilesets/{theme}/tiles/g_{mask:02d}_{v}.png")
        save(wall(theme, t), root, f"Tilesets/{theme}/wall.png", border=[4, 4, 4, 4])
        save(sky(theme, t), root, f"Environments/{theme}/bg_sky.png")
        save(far_layer(theme, t), root, f"Environments/{theme}/bg_far.png", pivot=[0.5, 0.0])
        save(mid_layer(theme, t), root, f"Environments/{theme}/bg_mid.png", pivot=[0.5, 0.0])
        save(cloud_layer(theme, t), root, f"Environments/{theme}/bg_clouds.png")
        for name, c in deco(theme, t).items():
            save(c, root, f"Environments/{theme}/deco_{name}.png", pivot=[0.5, 0.0])
        if theme == "w2_foundry":
            save(lava_strip(t), root, f"Environments/{theme}/lava.png", pivot=[0.5, 1.0])
    save(spikes(), root, "Traps/spikes.png")
    save(crusher(), root, "Traps/crusher.png", border=[4, 0, 4, 0])
    save(spikes_tile(), root, "Traps/spikes_tile.png")
    save(checkpoint(False), root, "Traps/checkpoint_off.png")
    save(checkpoint(True), root, "Traps/checkpoint_on.png")
    save(lift(), root, "Traps/lift.png", border=[3, 0, 3, 0])
    for st in range(3):
        save(statue(st), root, f"Traps/statue_{st}.png")
    save(boulder(), root, "Traps/boulder.png")
    save(drop_shadow(), root, "Traps/drop_shadow.png")
    save(arrow(), root, "Traps/arrow.png")
    save(edge_warning(), root, "Traps/edge_warning.png")
    for f in range(4):
        save(portal(f), root, f"Traps/portal_{f}.png")
    px = Canvas(1, 1)
    px.put(0, 0, hexc("ffffff"))
    save(px, root, "UI/pixel.png")
    print(f"wrote {len(MANIFEST)} world/trap sprites")


if __name__ == "__main__":
    main()
