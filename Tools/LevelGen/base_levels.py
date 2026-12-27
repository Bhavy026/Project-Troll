"""First-pass level layouts, imported by author_levels.py (do not run directly)."""
import os, sys
OUT = sys.argv[1]
H = 12

class L:
    def __init__(s, id, name, w, diff, par, tags, notes, route, timed=None, speed=None):
        s.id, s.name, s.w, s.diff, s.par, s.tags, s.notes, s.route = id, name, w, diff, par, tags, notes, route
        s.timed, s.speed = timed, speed
        s.g = [['.'] * w for _ in range(H)]  # g[y][x], y=0 bottom
    def put(s, x, y, ch):
        assert 0 <= x < s.w and 0 <= y < H, (s.id, x, y, ch)
        s.g[y][x] = ch
    def fill(s, x0, x1, y0, y1, ch='#'):
        for x in range(x0, x1 + 1):
            for y in range(y0, y1 + 1):
                s.put(x, y, ch)
    def ground(s, x0, x1, top=3):
        s.fill(x0, x1, 0, top - 1)
    def run(s, x0, x1, y, ch):
        s.fill(x0, x1, y, y, ch)
    def hole(s, x0, x1, ch, row=2):  # cracked floor / trapdoor spanning a pit
        s.fill(x0, x1, 0, row, '.')
        s.run(x0, x1, row, ch)
    def write(s):
        lines = [f"id: {s.id}", f"name: {s.name}", f"difficulty: {s.diff}", f"par: {s.par}",
                 f"tags: {', '.join(s.tags)}", f"notes: {s.notes}"]
        if s.timed: lines.append(f"timed: {s.timed}")
        if s.speed: lines.append(f"speed: {s.speed}")
        lines.append("route:")
        lines += ["  " + r.strip() for r in s.route.strip().splitlines()]
        lines.append("grid:")
        lines += [''.join(s.g[y]) for y in range(H - 1, -1, -1)]
        with open(os.path.join(OUT, s.id + ".txt"), "w") as f:
            f.write("\n".join(lines) + "\n")

levels = []
def level(*a, **k):
    l = L(*a, **k); levels.append(l); return l

# ============================ WORLD 1 =============================
l = level("W1-L01", "First Steps", 44, 1, 12, ["movement"], "Walk, jump a gap, hop a step, jump a wider gap.", """
R
@x>12.1; J
@x>23.5; J
@x>32.1; J
""")
l.ground(0, 12); l.ground(15, 24); l.ground(25, 32, 4); l.ground(36, 43, 4)
l.put(2, 3, 'S'); l.put(41, 4, 'E')

l = level("W1-L02", "Mind the Gap", 57, 1, 15, ["spikes", "platform"], "Visible spikes and a plank over a wide gap. Everything here is honest.", """
R
@x>5.6; J
@x>16.1; J
@x>26.1; J
@x>31.4; J
@x>39.6; J
@x>46.5; J
""")
l.ground(0, 16); l.ground(20, 26); l.ground(33, 56)
l.run(7, 8, 3, '^'); l.run(29, 31, 4, '='); l.run(41, 42, 3, '^'); l.run(48, 50, 3, '^')
l.put(2, 3, 'S'); l.put(54, 3, 'E')

l = level("W1-L03", "Surprise!", 48, 1, 12, ["hidden-spikes"], "First hidden spikes. Then spikes hidden exactly where you land after jumping the visible ones.", """
R
@x>12.5; J
@x>20.6; J
@g; J
@x>34.6; J
""")
l.ground(0, 47)
l.fill(12, 12, 3, 7, '!'); l.run(14, 15, 3, 'h')
l.run(22, 23, 3, '^')
l.fill(26, 26, 3, 7, '!'); l.run(28, 29, 3, 'h')
l.run(36, 37, 3, '^')
l.put(2, 3, 'S'); l.put(44, 3, 'E')

l = level("W1-L04", "Crumbly", 50, 1, 12, ["disappearing-floor"], "Cracked floors give way a moment after you stand on them. The last one sits right before the exit.", """
R
@x>11.1; J
@x>25.1; J
@g; J
@x>39.1; J
""")
l.ground(0, 49)
l.hole(12, 15, 'd'); l.hole(26, 28, 'd'); l.hole(32, 33, 'd'); l.hole(40, 42, 'd')
l.put(2, 3, 'S'); l.put(47, 3, 'E')

l = level("W1-L05", "Look Up", 46, 2, 15, ["falling-ceiling"], "A crusher drops when you walk beneath it. Wait for it to land, then hop over. Then two at once.", """
R
@x>14.0; S; @t0.9
R; @x>14.6; J
@x>24.0; S; @t0.9
R; @x>24.6; J
""")
l.ground(0, 45)
l.fill(13, 21, 9, 11); l.run(16, 17, 8, 'c'); l.fill(14, 14, 3, 7, '!')
l.fill(24, 33, 9, 11); l.run(26, 27, 8, 'c'); l.run(30, 31, 8, 'c'); l.fill(24, 24, 3, 7, '?')
l.put(2, 3, 'S'); l.put(42, 3, 'E')

l = level("W1-L06", "Going Up", 56, 1, 20, ["moving-platform"], "Step on a platform to start it. A lift carries you up to the exit ledge.", """
R
@x>14.9; S
@x>28.5; @t0.4; R
@x>36.6; S
@y>7.66; R
""")
l.ground(0, 13); l.ground(30, 35); l.ground(38, 55, 7)
l.put(14, 2, 'm'); l.put(15, 2, 'm'); l.run(16, 29, 2, '>')
l.put(36, 2, 'm'); l.put(37, 2, 'm'); l.fill(36, 36, 3, 6, ':')
l.put(2, 3, 'S'); l.put(53, 7, 'E')

l = level("W1-L07", "Halfway Flag", 70, 2, 25, ["checkpoint", "hidden-spikes", "disappearing-floor"], "First checkpoint. Hidden spikes whose obvious jump lands you on a cracked floor.", """
R
@x>9.1; J
@x>15.6; J
@x>22.8; J
@x>36.5; J
@g; J
@x>53.1; J
""")
l.ground(0, 9); l.ground(13, 24); l.ground(25, 30, 5); l.ground(31, 53); l.ground(58, 69)
l.run(17, 18, 3, '^'); l.put(33, 3, 'C')
l.fill(36, 36, 3, 7, '!'); l.run(38, 39, 3, 'h')
l.hole(41, 44, 'd')
l.put(2, 3, 'S'); l.put(66, 3, 'E')

l = level("W1-L08", "Double Trouble", 58, 2, 18, ["hidden-spikes", "falling-ceiling"], "Three hops in a row: every landing spot fires the next set of spikes. Then a crusher.", """
R
@x>8.6; J
@g; J
@g; J
@x>31.0; S; @t0.9
R; @x>31.6; J
@x>42.6; J
""")
l.ground(0, 57)
l.run(10, 11, 3, '^')
l.fill(15, 15, 3, 7, '!'); l.run(16, 17, 3, 'h')
l.fill(21, 21, 3, 7, '!'); l.run(22, 23, 3, 'h')
l.fill(31, 36, 8, 11); l.run(33, 34, 7, 'c'); l.fill(31, 31, 3, 6, '!')
l.run(44, 45, 3, '^')
l.put(2, 3, 'S'); l.put(54, 3, 'E')

l = level("W1-L09", "Runaway Door", 52, 2, 15, ["fake-exit"], "The exit runs away up the steps when you get close. Follow it.", """
R
@x>29.0; J
@x>35.5; J
""")
l.ground(0, 30); l.ground(31, 37, 5); l.ground(38, 51, 7)
l.fill(25, 25, 3, 7, '!'); l.put(28, 3, 'x'); l.put(45, 7, 'E')
l.put(2, 3, 'S')

l = level("W1-L10", "Trapdoor", 56, 2, 15, ["trapdoor"], "Floors that drop away as you approach. Always jumpable once you know.", """
R
@x>12.9; J
@x>23.1; J
@g; J
@x>40.9; J
""")
l.ground(0, 55)
l.fill(12, 12, 3, 7, '!'); l.hole(14, 17, 'D')
l.fill(24, 26, 0, 2, '.')
l.fill(28, 28, 3, 7, '!'); l.hole(30, 32, 'D')
l.fill(40, 40, 3, 7, '!'); l.hole(42, 45, 'D')
l.put(2, 3, 'S'); l.put(52, 3, 'E')

l = level("W1-L11", "The Long Walk", 80, 3, 30, ["spikes", "falling-ceiling", "disappearing-floor", "checkpoint", "moving-platform", "hidden-spikes"], "Everything so far in one longer run, with a checkpoint before the platform.", """
R
@x>4.6; J
@x>11.1; J
@x>19.0; S; @t0.9
R; @x>19.6; J
@x>34.1; J
@x>48.9; S
@x>60.9; @t0.4; R
@x>66.5; J
""")
l.ground(0, 11); l.ground(15, 47); l.ground(62, 79)
l.run(6, 7, 3, '^')
l.fill(18, 24, 9, 11); l.run(21, 22, 8, 'c'); l.fill(19, 19, 3, 7, '!')
l.hole(35, 37, 'd')
l.put(41, 3, 'C')
l.run(48, 49, 2, 'm'); l.run(50, 61, 2, '>')
l.fill(66, 66, 3, 7, '!'); l.run(68, 69, 3, 'h')
l.put(2, 3, 'S'); l.put(76, 3, 'E')

l = level("W1-L12", "Graduation", 84, 3, 35, ["trapdoor", "falling-ceiling", "checkpoint", "moving-platform", "disappearing-floor", "fake-exit"], "World 1 finale: a trapdoor, a crusher, a ledge, a ride, a crumbling floor and a runaway exit.", """
R
@x>9.9; J
@x>20.0; S; @t0.9
R; @x>20.6; J
@x>26.9; J
@x>45.9; S
@x>53.9; @t0.4; R
@x>57.6; J
@g; J
@x>75.6; J
""")
l.ground(0, 44); l.ground(29, 36, 5); l.ground(56, 83)
l.fill(9, 9, 3, 7, '!'); l.hole(11, 14, 'D')
l.fill(18, 26, 9, 11); l.run(22, 23, 8, 'c'); l.fill(20, 20, 3, 7, '!')
l.put(39, 3, 'C')
l.run(45, 46, 2, 'm'); l.run(47, 55, 2, '>')
l.run(59, 60, 3, '^'); l.hole(64, 66, 'd')
l.fill(71, 71, 3, 7, '!'); l.put(74, 3, 'x'); l.run(77, 78, 3, '^'); l.put(81, 3, 'E')
l.put(2, 3, 'S')

# ============================ WORLD 2 =============================
l = level("W2-L13", "Hot Floor", 56, 2, 15, ["lava", "platform", "spikes"], "Lava pits of growing width and a catwalk.", """
R
@x>9.1; J
@x>20.1; J
@x>30.1; J
@x>36.4; J
@x>44.6; J
""")
l.ground(0, 9); l.ground(13, 20); l.ground(25, 30); l.ground(41, 55)
l.run(34, 36, 4, '='); l.run(46, 47, 3, '^')
l.put(2, 3, 'S'); l.put(52, 3, 'E')

l = level("W2-L14", "Clockwork", 50, 2, 20, ["timed-spikes"], "Spikes on a timer under low ceilings: wait for them to sink, then go.", """
R
@x>8.6; S; @safe0.8; R
@x>19.6; S; @safe0.8; R
@x>24.4; S; @safe0.8; R
@x>34.6; S; @safe1.2; R
""", timed="1.6 1.0 0.5")
l.ground(0, 49)
l.fill(9, 15, 5, 11); l.run(10, 13, 3, 't')
l.fill(20, 29, 5, 11); l.run(21, 23, 3, 't'); l.run(26, 28, 3, 't')
l.fill(35, 42, 5, 11); l.run(36, 41, 3, 't')
l.put(2, 3, 'S'); l.put(46, 3, 'E')

l = level("W2-L15", "Shuttle", 60, 3, 25, ["moving-platform", "lava", "spikes"], "A shuttle that never stops and a lift that keeps going up and down. Board at the right moment.", """
R; @x>8.6; S
@px>14; @px<12; R; @x>11.5; S
@x>23.6; R; J
@x>31.0; S
@py>4; @py<3.3; R; @x>32.9; S
@y>8.66; R
@x>42.6; J
""")
l.ground(0, 9); l.ground(26, 31); l.ground(34, 59, 8)
l.run(10, 11, 2, 'M'); l.run(12, 25, 2, '>')
l.run(32, 33, 2, 'M'); l.fill(32, 32, 3, 7, ':')
l.run(44, 45, 8, '^')
l.put(2, 3, 'S'); l.put(56, 8, 'E')

l = level("W2-L16", "Stamp Press", 60, 3, 25, ["falling-ceiling"], "A press line: one tripwire drops two crushers, then two more one at a time.", """
R
@x>12.0; S; @t0.9
R; @x>12.6; J
@g; J
@x>27.0; S; @t0.9
R; @x>27.6; J
@x>35.0; S; @t0.9
R; @x>36.0; J
""")
l.ground(0, 59)
l.fill(11, 43, 9, 11)
l.run(14, 15, 8, 'c'); l.run(21, 22, 8, 'c'); l.fill(12, 12, 3, 7, '?')
l.run(30, 31, 8, 'c'); l.fill(27, 27, 3, 7, '!')
l.run(38, 41, 8, 'c'); l.fill(35, 35, 3, 7, '!')
l.put(2, 3, 'S'); l.put(56, 3, 'E')

l = level("W2-L17", "False Floor Factory", 60, 3, 18, ["disappearing-floor", "lava", "hidden-spikes"], "A bridge of cracked plates over lava. Never stop moving.", """
R
@x>9.6; J
@g; J
@g; J
@g; J
@x>38.6; J
@x>46.5; J
""")
l.ground(0, 59)
l.hole(10, 13, 'd'); l.hole(15, 18, 'd'); l.hole(20, 23, 'd'); l.hole(25, 28, 'd')
l.run(40, 41, 3, '^')
l.fill(46, 46, 3, 7, '!'); l.run(48, 49, 3, 'h')
l.put(2, 3, 'S'); l.put(56, 3, 'E')

l = level("W2-L18", "Rhythm", 60, 3, 25, ["timed-spikes", "spikes"], "A corridor of spikes rising in a wave. Hop from safe pad to safe pad.", """
R
@x>8.6; S; @safe0.9; R
@x>14.4; S; @safe0.9; R
@x>20.4; S; @safe0.9; R
@x>26.4; S; @safe0.9; R
@x>32.4; S; @safe0.9; R
@x>44.6; J
""", timed="1.4 1.2 0.6")
l.ground(0, 59)
l.fill(9, 39, 5, 11)
for x0 in (10, 16, 22, 28, 34):
    l.run(x0, x0 + 3, 3, 't')
l.run(46, 47, 3, '^')
l.put(2, 3, 'S'); l.put(56, 3, 'E')

l = level("W2-L19", "Elevator", 50, 3, 22, ["moving-platform", "hidden-spikes"], "Ride up, mind the spikes on top, drop down, ride up again.", """
R
@x>12.9; S
@y>9.65; R
@x>17.5; J
@x>35.0; S
@py>4; @py<3.3; R; @x>36.9; S
@y>7.66; R
""")
l.ground(0, 11); l.ground(14, 25, 9); l.ground(26, 35); l.ground(38, 49, 7)
l.run(12, 13, 2, 'm'); l.fill(12, 12, 3, 8, ':')
l.fill(17, 17, 9, 11, '!'); l.run(19, 20, 9, 'h')
l.run(36, 37, 2, 'M'); l.fill(36, 36, 3, 6, ':')
l.put(2, 3, 'S'); l.put(46, 7, 'E')

l = level("W2-L20", "Bait and Switch", 60, 3, 20, ["fake-exit", "lava"], "The exit is right there on the gantry... until it drops into the tunnel underneath.", """
R
@x>9.1; J
@x>18.0; J
@x>24.8; J
@x>45.5; L
""")
l.ground(0, 9); l.ground(14, 59); l.ground(20, 26, 5)
l.fill(27, 43, 3, 6); l.fill(29, 43, 3, 5, '.')
l.fill(37, 37, 7, 10, '!'); l.put(40, 7, 'x'); l.put(33, 3, 'E')
l.put(2, 3, 'S')

l = level("W2-L21", "Rush Hour", 72, 3, 30, ["trapdoor", "falling-ceiling", "lava", "checkpoint", "moving-platform"], "Trapdoors, a crusher and a shuttle over lava.", """
R
@x>8.9; J
@x>18.0; S; @t0.9
R; @x>18.6; J
@x>33.1; J
@x>40.9; J
@x>54.6; S
@px>60; @px<58; R; @x>56.9; S
@x>64.3; R; J
""")
l.ground(0, 33); l.ground(38, 55); l.ground(66, 71)
l.fill(8, 8, 3, 7, '!'); l.hole(10, 13, 'D')
l.fill(17, 25, 9, 11); l.run(20, 21, 8, 'c'); l.fill(18, 18, 3, 7, '!')
l.put(28, 3, 'C')
l.fill(40, 40, 3, 7, '!'); l.hole(42, 44, 'D')
l.run(56, 57, 2, 'M'); l.run(58, 65, 2, '>')
l.put(2, 3, 'S'); l.put(69, 3, 'E')

l = level("W2-L22", "Overtime", 66, 3, 25, ["moving-platform", "hidden-spikes", "timed-spikes", "checkpoint", "lava"], "The platform drops you straight onto a tripwire. Then a timed corridor.", """
R; @x>10.9; S
@x>20.8; R
@x>23.5; J
@x>30.6; S; @safe1.2; R
@x>45.1; J
@x>56.6; J
""", timed="1.6 1.0")
l.ground(0, 9); l.ground(22, 45); l.ground(50, 65)
l.run(10, 11, 2, 'm'); l.run(12, 21, 2, '>')
l.fill(23, 23, 3, 6, '!'); l.run(25, 26, 3, 'h')
l.fill(31, 39, 5, 11); l.run(32, 37, 3, 't')
l.put(41, 3, 'C')
l.run(58, 59, 3, '^')
l.put(2, 3, 'S'); l.put(62, 3, 'E')

l = level("W2-L23", "Meltdown", 100, 4, 45, ["lava", "disappearing-floor", "falling-ceiling", "timed-spikes", "moving-platform", "hidden-spikes", "trapdoor", "checkpoint"], "A long gauntlet through the foundry with two checkpoints.", """
R
@x>9.1; J
@x>21.0; J
@x>31.0; S; @t0.9
R; @x>31.6; J
@x>39.6; S; @safe1.2; R
@x>54.9; S
@y>8.66; R
@x>59.5; J
@x>79.1; J
@x>88.9; J
""", timed="1.6 1.0")
l.ground(0, 9); l.ground(14, 53); l.ground(56, 71, 8); l.ground(72, 79); l.ground(84, 99)
l.hole(22, 25, 'd')
l.put(28, 3, 'C')
l.fill(30, 37, 9, 11); l.run(33, 34, 8, 'c'); l.fill(31, 31, 3, 7, '!')
l.fill(40, 47, 5, 11); l.run(41, 46, 3, 't')
l.put(50, 3, 'C')
l.run(54, 55, 2, 'm'); l.fill(54, 54, 3, 7, ':')
l.fill(59, 59, 8, 11, '!'); l.run(61, 62, 8, 'h')
l.fill(88, 88, 3, 7, '!'); l.hole(90, 92, 'D')
l.put(2, 3, 'S'); l.put(97, 3, 'E')

l = level("W2-L24", "Foreman", 100, 4, 45, ["lava", "timed-spikes", "moving-platform", "checkpoint", "falling-ceiling", "disappearing-floor", "hidden-spikes", "fake-exit"], "World 2 finale. Ends with the exit escaping up two steps.", """
R
@x>9.1; J
@x>15.6; S; @safe1.2; R
@x>28.6; S
@px>34; @px<32; R; @x>30.9; S
@x>42.3; R; J
@x>49.0; S; @t0.9
R; @x>49.6; J
@x>63.1; J
@x>70.5; J
@x>88.0; J
@x>93.9; J
""", timed="1.6 1.0")
l.ground(0, 9); l.ground(14, 29); l.ground(44, 99); l.ground(90, 95, 5); l.ground(96, 99, 7)
l.fill(16, 23, 5, 11); l.run(17, 22, 3, 't')
l.run(30, 31, 2, 'M'); l.run(32, 43, 2, '>')
l.put(46, 3, 'C')
l.fill(48, 56, 9, 11); l.run(51, 52, 8, 'c'); l.fill(49, 49, 3, 7, '!')
l.hole(64, 67, 'd')
l.fill(70, 70, 3, 7, '!'); l.run(72, 73, 3, 'h')
l.fill(85, 85, 3, 7, '!'); l.put(88, 3, 'x'); l.put(97, 7, 'E')
l.put(2, 3, 'S')

# ============================ WORLD 3 =============================
l = level("W3-L25", "Moonlight", 70, 3, 25, ["trapdoor", "platform", "hidden-spikes", "spikes"], "A low tripwire opens a trapdoor too wide to jump. Jump over the tripwire instead.", """
R
@x>9.1; J
@x>16.0; J
@x>35.1; J
@x>42.4; J
@x>52.5; J
@x>59.6; J
""")
l.ground(0, 9); l.ground(14, 35); l.ground(48, 69)
l.fill(18, 18, 3, 4, '!'); l.hole(20, 26, 'D')
l.put(29, 3, 'C')
l.run(39, 42, 4, '=')
l.fill(52, 52, 3, 7, '!'); l.run(54, 56, 3, 'h')
l.run(61, 62, 3, '^')
l.put(2, 3, 'S'); l.put(67, 3, 'E')

l = level("W3-L26", "Ceiling Hall", 70, 4, 30, ["falling-ceiling", "spikes"], "Five crushers down a long hall. Stop, let it fall, hop it. Keep the rhythm.", """
R
@x>12.0; S; @t0.8
R; @x>12.6; J
@x>19.0; S; @t0.8
R; @x>19.6; J
@x>26.0; S; @t0.8
R; @x>26.6; J
@x>33.0; S; @t0.8
R; @x>33.6; J
@x>40.0; S; @t0.8
R; @x>40.6; J
@x>50.6; J
@x>57.1; J
""")
l.ground(0, 57); l.ground(61, 69)
l.fill(10, 47, 8, 11)
for k in range(5):
    l.run(14 + 7 * k, 15 + 7 * k, 7, 'c'); l.fill(12 + 7 * k, 12 + 7 * k, 3, 6, '!')
l.run(52, 53, 3, '^')
l.put(2, 3, 'S'); l.put(66, 3, 'E')

l = level("W3-L27", "Spiked Stairs", 60, 4, 20, ["hidden-spikes", "trapdoor", "spikes"], "Two tall steps: landing on the second fires spikes in front of you. Jump straight on up.", """
R
@x>8.0; J
@x>13.8; J
@g; J
@x>29.6; J
@x>40.9; J
@x>48.6; J
""")
l.ground(0, 9); l.ground(10, 15, 5); l.ground(16, 21, 7); l.ground(22, 30, 9)
l.ground(35, 59)
l.fill(19, 19, 7, 10, '!'); l.run(20, 21, 7, 'h')
l.fill(40, 40, 3, 7, '!'); l.hole(42, 45, 'D')
l.run(50, 51, 3, '^')
l.put(2, 3, 'S'); l.put(56, 3, 'E')

l = level("W3-L28", "Haunted Lift", 60, 4, 25, ["moving-platform", "timed-spikes"], "Two lifts that never stop, and timed spikes under a low ceiling in between.", """
R; @x>8.6; S
@py>4; @py<3.3; R; @x>10.9; S
@y>8.66; R
@x>14.6; S; @safe1.2; R
@x>36.6; S
@py>4; @py<2.8; R; @x>38.9; S
@y>9.66; R
""", timed="1.6 1.0")
l.ground(0, 9); l.ground(12, 27, 8); l.ground(28, 37); l.ground(40, 59, 9)
l.run(10, 11, 2, 'M'); l.fill(10, 10, 3, 7, ':')
l.fill(14, 25, 10, 11); l.run(16, 21, 8, 't')
l.run(38, 39, 2, 'M'); l.fill(38, 38, 3, 8, ':')
l.put(2, 3, 'S'); l.put(56, 9, 'E')

l = level("W3-L29", "Crumbling Bridge", 66, 4, 18, ["disappearing-floor", "trapdoor", "spikes"], "Five cracked plates across a chasm, then a tripwire you must jump.", """
R
@x>9.6; J
@g; J
@g; J
@g; J
@g; J
@x>42.0; J
@x>55.6; J
""")
l.ground(0, 65)
for x0 in (10, 15, 20, 25, 30):
    l.hole(x0, x0 + 3, 'd')
l.fill(44, 44, 3, 4, '!'); l.hole(46, 52, 'D')
l.run(57, 58, 3, '^')
l.put(2, 3, 'S'); l.put(63, 3, 'E')

l = level("W3-L30", "Doorman", 56, 4, 20, ["fake-exit", "hidden-spikes", "spikes", "moving-platform"], "The exit flees to the top of the tower. Take the lift.", """
R
@x>10.6; J
@g; J
@x>33.6; S
@y>9.66; R
""")
l.ground(0, 32); l.ground(35, 55, 9)
l.run(12, 13, 3, '^')
l.fill(17, 17, 3, 7, '!'); l.run(18, 19, 3, 'h')
l.fill(21, 21, 3, 7, '!'); l.put(24, 3, 'x'); l.put(40, 9, 'E')
l.run(33, 34, 2, 'm'); l.fill(33, 33, 3, 8, ':')
l.put(2, 3, 'S')

l = level("W3-L31", "Gauntlet", 91, 5, 40, ["falling-ceiling", "trapdoor", "timed-spikes", "disappearing-floor", "moving-platform", "hidden-spikes", "checkpoint", "spikes"], "Every trap in the castle in one run, with two checkpoints.", """
R
@x>9.1; J
@x>17.0; S; @t0.9
R; @x>17.6; J
@x>26.9; J
@x>34.6; S; @safe1.2; R
@x>47.1; J
@x>60.6; S
@py>4; @py<3.3; R; @x>62.9; S
@y>8.66; R
@x>67.5; J
@x>81.6; J
""", timed="1.6 1.0")
l.ground(0, 9); l.ground(14, 61); l.ground(64, 77, 8); l.ground(78, 90)
l.fill(16, 23, 9, 11); l.run(19, 20, 8, 'c'); l.fill(17, 17, 3, 7, '!')
l.fill(26, 26, 3, 7, '!'); l.hole(28, 31, 'D')
l.put(33, 3, 'C')
l.fill(35, 42, 5, 11); l.run(36, 41, 3, 't')
l.hole(48, 51, 'd')
l.put(54, 3, 'C')
l.run(62, 63, 2, 'M'); l.fill(62, 62, 3, 7, ':')
l.fill(67, 67, 8, 11, '!'); l.run(69, 70, 8, 'h')
l.run(83, 84, 3, '^')
l.put(2, 3, 'S'); l.put(88, 3, 'E')

l = level("W3-L32", "Low Ceiling", 70, 4, 30, ["timed-spikes", "hidden-spikes", "falling-ceiling"], "A cramped corridor of rising spikes, then a crusher hall.", """
R
@x>8.6; S; @safe1.0; R
@x>13.9; S; @safe1.0; R
@x>19.9; S; @safe1.0; R
@x>30.5; J
@x>40.0; S; @t0.8
R; @x>40.6; J
@x>47.0; S; @t0.8
R; @x>47.6; J
""", timed="1.4 1.0 0.7")
l.ground(0, 69)
l.fill(8, 27, 5, 11)
l.run(10, 12, 3, 't'); l.run(16, 18, 3, 't'); l.run(22, 24, 3, 't')
l.fill(30, 30, 3, 7, '!'); l.run(32, 33, 3, 'h')
l.fill(38, 55, 8, 11)
l.run(42, 43, 7, 'c'); l.fill(40, 40, 3, 6, '!')
l.run(49, 50, 7, 'c'); l.fill(47, 47, 3, 6, '!')
l.put(2, 3, 'S'); l.put(66, 3, 'E')

l = level("W3-L33", "Trust Issues", 70, 4, 22, ["disappearing-floor", "hidden-spikes", "falling-ceiling", "checkpoint", "spikes", "fake-exit", "trapdoor"], "One tripwire fires spikes and a crusher. The exit runs, straight past a trapdoor.", """
R
@x>11.1; J
@x>18.5; J
@x>25.4; J
@x>34.6; J
@x>41.1; J
@x>56.9; J
""")
l.ground(0, 41); l.ground(46, 69)
l.hole(12, 15, 'd')
l.fill(18, 18, 3, 7, '?'); l.run(20, 21, 3, 'h')
l.fill(25, 30, 9, 11); l.run(27, 28, 8, 'c')
l.put(33, 3, 'C'); l.run(36, 37, 3, '^')
l.fill(49, 49, 3, 7, '!'); l.put(52, 3, 'x')
l.fill(56, 56, 3, 7, '!'); l.hole(58, 60, 'D')
l.put(62, 3, 'E')
l.put(2, 3, 'S')

l = level("W3-L34", "No Way Back", 80, 5, 35, ["moving-platform", "trapdoor", "falling-ceiling", "timed-spikes", "checkpoint", "spikes"], "A one-way ride, a tripwire to jump, a crusher hall and a timed corridor.", """
R; @x>10.9; S
@x>22.6; @t0.3; R
@x>24.0; J
@x>40.0; S; @t0.8
R; @x>40.6; J
@x>47.0; S; @t0.8
R; @x>47.6; J
@x>57.6; S; @safe1.2; R
@x>68.6; J
""", timed="1.6 1.0")
l.ground(0, 9); l.ground(24, 79)
l.run(10, 11, 2, 'm'); l.run(12, 23, 2, '>')
l.fill(26, 26, 3, 4, '!'); l.hole(28, 34, 'D')
l.put(37, 3, 'C')
l.fill(39, 54, 8, 11)
l.run(42, 43, 7, 'c'); l.fill(40, 40, 3, 6, '!')
l.run(49, 50, 7, 'c'); l.fill(47, 47, 3, 6, '!')
l.fill(58, 66, 5, 11); l.run(59, 64, 3, 't')
l.run(70, 71, 3, '^')
l.put(2, 3, 'S'); l.put(77, 3, 'E')

l = level("W3-L35", "The Last Corridor", 84, 5, 35, ["trapdoor", "spikes", "hidden-spikes", "timed-spikes", "checkpoint", "moving-platform"], "Trapdoor, a spike double-hop, a timed corridor, a lift, the ramparts and a final gap.", """
R
@x>6.9; J
@x>14.6; J
@g; J
@x>26.6; S; @safe1.2; R
@x>42.9; S
@y>8.66; R
@x>47.5; J
@x>54.6; J
@x>69.1; J
""", timed="1.6 1.0")
l.ground(0, 41); l.ground(44, 63, 8); l.ground(64, 69); l.ground(74, 83)
l.fill(6, 6, 3, 7, '!'); l.hole(8, 11, 'D')
l.run(16, 17, 3, '^'); l.fill(21, 21, 3, 7, '!'); l.run(23, 24, 3, 'h')
l.fill(27, 35, 5, 11); l.run(28, 33, 3, 't')
l.put(37, 3, 'C')
l.run(42, 43, 2, 'm'); l.fill(42, 42, 3, 7, ':')
l.fill(47, 47, 8, 11, '!'); l.run(49, 50, 8, 'h')
l.run(56, 57, 8, '^')
l.put(2, 3, 'S'); l.put(80, 3, 'E')

l = level("W3-L36", "The Final Nightmare", 110, 5, 50, ["hidden-spikes", "falling-ceiling", "disappearing-floor", "timed-spikes", "moving-platform", "trapdoor", "checkpoint", "spikes", "fake-exit"], "The finale: every trap, two checkpoints and one last runaway exit.", """
R
@x>9.1; J
@x>16.5; J
@x>22.6; J
@x>35.4; J
@g; J
@x>47.6; S; @safe1.2; R
@x>61.6; S
@py>4; @py<3.3; R; @x>63.9; S
@y>9.66; R
@x>68.5; J
@x>90.9; J
@x>101.6; J
""", timed="1.6 1.0")
l.ground(0, 9); l.ground(14, 62); l.ground(65, 80, 9); l.ground(81, 109)
l.fill(16, 16, 3, 7, '?'); l.run(18, 19, 3, 'h')
l.fill(22, 27, 9, 11); l.run(24, 25, 8, 'c')
l.put(30, 3, 'C')
l.hole(36, 39, 'd'); l.hole(41, 44, 'd')
l.fill(48, 56, 5, 11); l.run(49, 54, 3, 't')
l.put(58, 3, 'C')
l.run(63, 64, 2, 'M'); l.fill(63, 63, 3, 8, ':')
l.fill(68, 68, 9, 11, '!'); l.run(70, 71, 9, 'h')
l.fill(90, 90, 3, 7, '!'); l.hole(92, 95, 'D')
l.fill(98, 98, 3, 7, '!'); l.put(101, 3, 'x'); l.run(103, 104, 3, '^'); l.put(106, 3, 'E')
l.put(2, 3, 'S')

for l in levels:
    l.write()
print(len(levels), "levels written")
