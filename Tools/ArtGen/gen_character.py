"""
Generates the player character frames for Project Troll.

Original character: a young adventurer with dark hair, a red scarf, a teal jacket,
navy trousers and brown boots. 16x24 px frames, feet on row 1, outline on row 0.
The physics collider is 0.6 x 1.375 units (22 px tall), centred 11 px above the bottom.

Usage: python3 gen_character.py <output_dir> [preview.png]
"""
import math
import os
import sys

from pixel import Canvas, hexc, preview

W, H = 16, 24
OUT = hexc("1b1726")
SKIN, SKIN_SH = hexc("f1b58f"), hexc("cf8a6a")
BLUSH = hexc("e8907a")
HAIR, HAIR_HI = hexc("4a2a1c"), hexc("704329")
JACK, JACK_SH, JACK_HI = hexc("2a9d8f"), hexc("1f6f68"), hexc("5cc4b2")
SCARF, SCARF_SH = hexc("e9563b"), hexc("b33a2a")
PANTS, PANTS_SH = hexc("33406b"), hexc("232c4c")
BOOT, BOOT_SH = hexc("7a4a2a"), hexc("553220")
BELT = hexc("4b3324")


def knee(hip, foot, l1=3.7, l2=3.7, forward=1):
    """Two-bone IK: knee position bending towards +x (forward) or -x."""
    hx, hy = hip
    fx, fy = foot
    dx, dy = fx - hx, fy - hy
    d = max(0.01, min(math.hypot(dx, dy), l1 + l2 - 0.01))
    a = (l1 * l1 - l2 * l2 + d * d) / (2 * d)
    h = math.sqrt(max(0.0, l1 * l1 - a * a))
    mx, my = hx + a * dx / d, hy + a * dy / d
    # perpendicular; choose the side with larger x for forward knees
    px, py = -dy / d, dx / d
    k1 = (mx + h * px, my + h * py)
    k2 = (mx - h * px, my - h * py)
    return max(k1, k2, key=lambda k: forward * k[0])


def draw_leg(c, hip, foot, front):
    pants = PANTS if front else PANTS_SH
    boot = BOOT if front else BOOT_SH
    k = knee(hip, foot)
    c.line(hip, k, pants, 2)
    c.line(k, (foot[0], foot[1] + 1), pants, 2)
    # boot: 3px wide toe pointing right, 2 rows
    fx, fy = round(foot[0]), round(foot[1])
    c.rect(fx, fy, fx + 2, fy, boot)
    c.rect(fx, fy + 1, fx + 1, fy + 1, boot)


SLEEVE_BACK = (22, 82, 77, 255)


def draw_arm(c, shoulder, hand, front):
    # darker than the jacket so the arm reads on top of the torso
    sleeve = JACK_SH if front else SLEEVE_BACK
    elbow = ((shoulder[0] + hand[0]) / 2 - 0.5, (shoulder[1] + hand[1]) / 2 - 0.5)
    c.line(shoulder, elbow, sleeve)
    c.line(elbow, hand, sleeve)
    c.put(hand[0], hand[1], SKIN if front else SKIN_SH)


def draw_body(c, hip, shoulder_y, lean=0):
    hx, hy = hip
    x0, x1 = hx - 2 + lean, hx + 1 + lean
    c.rect(x0, hy, x1, shoulder_y, JACK)
    for y in range(hy, shoulder_y + 1):
        c.put(x0, y, JACK_SH)
    c.put(x1, shoulder_y - 1, JACK_HI)
    c.put(x1, shoulder_y - 2, JACK_HI)
    c.rect(x0, hy, x1, hy, BELT)


def draw_head(c, cx, cy):
    # face block 6 wide x 6 tall with rounded corners
    for x in range(cx - 2, cx + 4):
        for y in range(cy - 2, cy + 4):
            corner = (x in (cx - 2, cx + 3)) and (y in (cy - 2, cy + 3))
            if not corner:
                c.put(x, y, SKIN)
    # hair: top rows, back of head, fringe, little tuft
    for x in range(cx - 2, cx + 4):
        c.put(x, cy + 3, HAIR)
        c.put(x, cy + 2, HAIR)
    for y in range(cy - 1, cy + 3):
        c.put(cx - 2, y, HAIR)
        c.put(cx - 1, y, HAIR)
    c.put(cx + 3, cy + 1, HAIR)
    c.put(cx, cy + 4, HAIR)
    c.put(cx + 1, cy + 4, HAIR_HI)
    c.put(cx + 1, cy + 3, HAIR_HI)
    c.put(cx + 2, cy + 3, HAIR_HI)
    # ear, eye, blush
    c.put(cx, cy, SKIN_SH)
    c.put(cx + 2, cy + 1, OUT)
    c.put(cx + 2, cy - 1, BLUSH)
    c.put(cx + 3, cy - 1, SKIN_SH)


def draw_scarf(c, sx, sy, tail):
    c.rect(sx - 2, sy, sx + 1, sy + 1, SCARF)
    c.put(sx - 2, sy, SCARF_SH)
    c.put(sx + 1, sy - 1, SCARF)  # knot hanging at the front
    x, y = sx - 2, sy + 1
    for i, (dx, dy) in enumerate(tail):
        x, y = x + dx, y + dy
        c.put(x, y, SCARF if i % 2 == 0 else SCARF_SH)


def frame(pose):
    c = Canvas(W, H)
    bob = pose.get("bob", 0)
    hip = (7, 8 + bob)
    sy = 13 + bob + pose.get("torso", 0)
    shoulder = (7, sy)
    lean = pose.get("lean", 0)

    draw_arm(c, (shoulder[0] - 1 + lean, sy), pose["back_hand"], front=False)
    draw_leg(c, hip, pose["back_foot"], front=False)
    draw_body(c, hip, sy, lean)
    draw_leg(c, hip, pose["front_foot"], front=True)
    draw_scarf(c, 7 + lean, sy + 1, pose.get("tail", [(-1, 0), (-1, -1), (-1, 0), (-1, -1)]))
    draw_head(c, 8 + lean, sy + 5 + pose.get("head", 0))
    draw_arm(c, (shoulder[0] + 1 + lean, sy), pose["front_hand"], front=True)
    c.outline(OUT)
    return c


def run_pose(i, n=6):
    p = i / n
    def foot(phase):
        a = 2 * math.pi * phase
        x = 7 + 3.6 * math.cos(a)
        y = 1 + max(0.0, 2.6 * math.sin(a))
        return (x, y)
    front_foot = foot(p)
    back_foot = foot(p + 0.5)
    bob = 1 if i % 3 == 1 else 0
    sy = 13 + bob
    arm = lambda phase: (7 + 2.6 * math.cos(2 * math.pi * phase), sy - 3 + 1.2 * math.sin(2 * math.pi * phase))
    wave = [(-1, 0), (-1, (i % 2)), (-1, -((i + 1) % 2)), (-1, 1 if i % 3 == 0 else 0)]
    return dict(bob=bob, lean=1, front_foot=front_foot, back_foot=back_foot,
                front_hand=arm(p + 0.5), back_hand=arm(p), tail=wave)


IDLE_TAIL = [(-1, -1), (0, -1), (-1, -1), (0, -1)]
POSES = {}
for i in range(4):
    breathe = -1 if i in (2, 3) else 0
    POSES[f"idle_{i}"] = dict(torso=breathe, front_foot=(7, 1), back_foot=(4, 1),
                              front_hand=(10, 9 + breathe), back_hand=(4, 9 + breathe),
                              tail=IDLE_TAIL if i % 2 == 0 else [(-1, -1), (-1, -1), (0, -1), (0, -1)])
for i in range(6):
    POSES[f"run_{i}"] = run_pose(i)
POSES["jump"] = dict(bob=1, front_foot=(9, 4), back_foot=(4, 2), front_hand=(10, 17),
                     back_hand=(4, 16), tail=[(-1, -1), (-1, -1), (-1, -2), (0, -1)])
POSES["fall"] = dict(bob=1, front_foot=(9, 2), back_foot=(5, 1), front_hand=(11, 15),
                     back_hand=(3, 15), tail=[(-1, 1), (-1, 1), (0, 1), (-1, 1)])
POSES["land"] = dict(bob=-1, torso=0, front_foot=(10, 1), back_foot=(3, 1), front_hand=(11, 7),
                     back_hand=(3, 7), tail=[(-1, -1), (-1, 0), (-1, -1), (-1, 0)])


def main():
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    images = []
    for name, pose in POSES.items():
        c = frame(pose)
        c.save(os.path.join(out, f"player_{name}.png"))
        images.append(c.img)
    if len(sys.argv) > 2:
        preview(images, sys.argv[2], scale=10, cols=13)
    print(f"wrote {len(images)} frames to {out}")


if __name__ == "__main__":
    main()
