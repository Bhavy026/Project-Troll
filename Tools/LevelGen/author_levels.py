"""Level authoring helper. Usage: python3 Tools/LevelGen/author_levels.py Levels
Writes Levels/*.txt (the real source files). base_levels.py holds the first-pass layouts some levels
reuse; this file adds the "trust your senses" tricks. Hand edits to Levels/*.txt are lost if you rerun it."""
import tempfile
import os, re, sys, runpy
OUT = sys.argv[1]; SCR = os.path.dirname(os.path.abspath(__file__))

sys.argv = [sys.argv[0], tempfile.mkdtemp()]
ns = runpy.run_path(os.path.join(SCR, "base_levels.py"))
OLD = {l.id: l for l in ns["levels"]}
L = ns["L"]; H = 12
L.write.__globals__["OUT"] = OUT

# ------------------------------------------------------------- segment builder
class Gen:
    def __init__(s, id, name, diff, tags, notes, timed=None):
        s.l = L(id, name, 320, diff, 0, tags, notes, "", timed=timed)
        s.c = 0; s.route = ["R"]; s.stops = 0
    def g(s, x0, x1, top=3): s.l.ground(x0, x1, top)
    def r(s, *steps): s.route += list(steps)
    def start(s): s.g(0, 5); s.l.put(2, 3, 'S'); s.c = 6; return s
    def flat(s, n): s.g(s.c, s.c + n - 1); s.c += n; return s
    def gap(s, w=3):
        c = s.c; s.g(c + w, c + 7); s.r(f"@x>{c-0.9:.1f}; J"); s.c += 8; return s
    def spikes(s, w=2):
        c = s.c; s.g(c, c + 7); s.l.run(c, c + w - 1, 3, '^'); s.r(f"@x>{c-1.4:.1f}; J"); s.c += 8; return s
    def decoy(s):   # spikes that sink; a high tripwire only jumpers hit opens plain ground
        c = s.c; s.g(c, c + 9); s.l.run(c, c + 1, 3, 'f'); s.l.fill(c + 2, c + 2, 6, 9, '!'); s.l.hole(c + 3, c + 6, 'T')
        s.c += 10; return s
    def fakecp(s):  # bait flag; plain ground after it drops if you touch it
        c = s.c; s.g(c, c + 8); s.l.hole(c, c + 3, 'T'); s.l.put(c + 1, 3, 'K'); s.r(f"@x>{c-1.4:.1f}; J"); s.c += 9; return s
    def dwell(s):   # a hanging crusher that drops where you're heading; wait under the plain roof and that falls
        c = s.c; s.g(c, c + 14); s.l.fill(c, c + 11, 8, 11); s.l.run(c + 1, c + 3, 8, 'G'); s.l.run(c + 7, c + 8, 7, 'u')
        s.l.fill(c + 2, c + 2, 3, 6, '%')
        s.r(f"@x>{c+5.4:.1f}; S; @landed; @t0.2", f"R; @x>{c+6.1:.1f}; J"); s.stops += 1; s.c += 15; return s
    def bonk(s):    # an invisible block in the arc of a normal jump; a small hop passes under
        c = s.c; s.g(c + 3, c + 7); s.l.run(c + 1, c + 2, 7, 'i'); s.r(f"@x>{c-0.6:.1f}; J0.12"); s.c += 8; return s
    def plank(s):   # the plank you need holds only for a moment
        c = s.c; s.g(c + 8, c + 11); s.l.run(c + 3, c + 4, 2, 'P'); s.r(f"@x>{c-2.0:.1f}; J", "@g; J"); s.c += 12; return s
    def crusher(s):
        c = s.c; s.g(c, c + 9); s.l.fill(c, c + 7, 9, 11); s.l.run(c + 3, c + 4, 8, 'c'); s.l.fill(c + 1, c + 1, 3, 7, '!')
        s.r(f"@x>{c+1.0:.1f}; S; @t0.9", f"R; @x>{c+1.6:.1f}; J"); s.stops += 1; s.c += 10; return s
    def trapdoor(s):
        c = s.c; s.g(c, c + 9); s.l.fill(c, c, 3, 7, '!'); s.l.hole(c + 2, c + 5, 'D'); s.r(f"@x>{c+0.9:.1f}; J"); s.c += 10; return s
    def hidden(s):
        c = s.c; s.g(c, c + 8); s.l.fill(c, c, 3, 7, '!'); s.l.run(c + 2, c + 3, 3, 'h'); s.r(f"@x>{c+0.5:.1f}; J"); s.c += 9; return s
    def crack(s):
        c = s.c; s.g(c, c + 7); s.l.hole(c, c + 3, 'd'); s.r(f"@x>{c-0.9:.1f}; J"); s.c += 8; return s
    def decoycrack(s, w=4):
        c = s.c; s.g(c, c + w + 1); s.l.hole(c, c + w - 1, 'k'); s.c += w + 2; return s
    def mixcrack(s):  # the same cracked look: the first holds, the second doesn't
        c = s.c; s.g(c, c + 14); s.l.hole(c, c + 3, 'k'); s.l.hole(c + 7, c + 10, 'd'); s.r(f"@x>{c+6.1:.1f}; J"); s.c += 15; return s
    def chase(s):   # a stone statue: walk past and it wakes and flies after you. Keep running ~45 tiles.
        c = s.c; s.g(c, c + 5); s.l.put(c + 1, 3, 'a'); s.c += 6; return s
    def skydrop(s): # a boulder from the sky aimed where you'll be: stop and let it land ahead
        c = s.c; s.g(c, c + 11); s.l.fill(c + 1, c + 1, 3, 7, '!'); s.l.put(c + 4, 11, 'R')
        s.r(f"@x>{c+1.6:.1f}; S; @t1.3; R"); s.stops += 1; s.c += 12; return s
    def arrow(s):   # an arrow at head height from off-screen: harmless unless you jump
        c = s.c; s.g(c, c + 11); s.l.fill(c + 1, c + 1, 3, 9, '!'); s.l.put(c + 3, 4, 'w'); s.c += 12; return s
    def arrowlow(s):  # an arrow at ankle height from off-screen: jump it as it arrives
        c = s.c; s.g(c, c + 11); s.l.fill(c + 1, c + 1, 3, 9, '!'); s.l.put(c + 3, 3, 'w')
        s.r(f"@x>{c+1.4:.1f}; S; @arrow5", "J", "@g; R"); s.stops += 1; s.c += 12; return s
    def checkpoint(s):
        c = s.c; s.g(c, c + 2); s.l.put(c + 1, 3, 'C'); s.c += 3; return s
    def timed(s):
        c = s.c; s.g(c, c + 9); s.l.fill(c + 1, c + 8, 5, 11); s.l.run(c + 2, c + 7, 3, 't')
        s.r(f"@x>{c+0.6:.1f}; S; @safe1.2; R"); s.stops += 1; s.c += 10; return s
    def rhythm(s):
        c = s.c; s.g(c, c + 33); s.l.fill(c + 1, c + 31, 5, 11)
        for k in range(5): s.l.run(c + 2 + 6 * k, c + 5 + 6 * k, 3, 't')
        s.r(f"@x>{c+0.6:.1f}; S; @safe0.9; R")
        for k in range(1, 5): s.r(f"@x>{c+6*k+0.4:.1f}; S; @safe0.9; R")
        s.stops += 5; s.c += 34; return s
    def shuttle(s, t=10):
        c = s.c; s.l.run(c, c + 1, 2, 'M'); s.l.run(c + 2, c + 1 + t, 2, '>'); s.g(c + 2 + t, c + t + 9)
        s.r(f"@x>{c-1.5:.1f}; S; @px>{c+2.5:.1f}; @px<{c+2.0:.1f}; R; @x>{c+0.5:.1f}; S", f"@x>{c+t-0.5:.1f}; R; J")
        s.stops += 2; s.c += t + 10; return s
    def plat(s, t=10):
        c = s.c; s.l.run(c, c + 1, 2, 'm'); s.l.run(c + 2, c + 1 + t, 2, '>'); s.g(c + 2 + t, c + t + 4)
        s.r(f"@x>{c+0.9:.1f}; S", f"@x>{c+t+0.6:.1f}; @t0.3; R"); s.stops += 1; s.c += t + 5; return s
    def fakeexit_end(s):
        c = s.c; s.g(c, c + 15); s.l.fill(c + 2, c + 2, 3, 7, '!'); s.l.put(c + 5, 3, 'x'); s.l.run(c + 8, c + 9, 3, '^')
        s.l.put(c + 13, 3, 'E'); s.r(f"@x>{c+6.6:.1f}; J"); s.c += 16; return s.done()
    def end(s):
        c = s.c; s.g(c, c + 5); s.l.put(c + 3, 3, 'E'); s.c += 6; return s.done()
    def done(s):
        l = s.l; w = s.c
        for y in range(H): l.g[y] = l.g[y][:w]
        l.w = w; l.route = "\n".join(s.route)
        l.par = int(round(w / 7 * 1.3 + s.stops * 2 + 4))
        return l

def S(*a, **k): return Gen(*a, **k).start()
levels = []
def add(l): levels.append(l)

# helper for edited old levels
def edit(id, notes=None, route=None, tags_add=()):
    l = OLD[id]
    if notes: l.notes = notes
    if route is not None: l.route = route
    l.tags = list(dict.fromkeys(list(l.tags) + list(tags_add)))
    return l

# ================================ WORLD 1 ================================
add(S("W1-L01", "First Steps", 1, ["movement", "decoy-floor", "trapdoor"],
      "The cracked bridge looks like it will collapse. It won't. The solid ground at the end is the one to fear.")
    .flat(4).gap(2).flat(2).decoycrack(3).flat(2).gap(3).flat(2).trapdoor().arrowlow().end())
add(S("W1-L02", "Mind the Gap", 1, ["spikes", "decoy-spikes", "trapdoor", "plank"],
      "Real spikes, then spikes that sink as you walk up. Jump them and the plain floor where you land gives way.")
    .flat(3).spikes().flat(2).decoy().flat(2).gap(3).plank().flat(2).spikes(3).arrowlow().end())
add(S("W1-L03", "Surprise!", 1, ["hidden-spikes", "decoy-spikes", "trapdoor"],
      "Hidden spikes punish walking; decoy spikes punish jumping. Learn which is which.")
    .flat(3).hidden().flat(2).decoy().flat(2).spikes().hidden().arrowlow().end())
add(S("W1-L04", "Crumbly", 2, ["disappearing-floor", "decoy-floor"],
      "Some cracked floors hold and some don't. They look identical.")
    .flat(3).crack().mixcrack().flat(2).decoycrack(4).flat(2).crack().arrowlow().end())
add(S("W1-L05", "Look Up", 2, ["falling-ceiling", "hanging-crusher", "hesitation", "hidden-block"],
      "A real crusher, then a fake one: wait under the plain ceiling for it to fall and the ceiling falls instead. A normal jump hits an invisible block.")
    .flat(3).crusher().flat(2).dwell().flat(2).bonk().flat(2).crusher().arrowlow().end())
l = edit("W1-L06", "Ride the platform and the lift. On the ledge, the spikes are a bluff; jumping them is the mistake.", tags_add=["decoy-spikes", "trapdoor"])
l.run(44, 45, 7, 'f'); l.fill(46, 46, 10, 11, '!'); l.fill(47, 50, 0, 6, '.'); l.run(47, 50, 6, 'T'); add(l)
add(S("W1-L07", "Halfway Flag", 2, ["checkpoint", "fake-checkpoint", "hidden-spikes", "disappearing-floor"],
      "The first flag is bait. The real checkpoint comes later and looks exactly the same.")
    .flat(3).gap(3).spikes().flat(2).fakecp().flat(2).checkpoint().flat(2).hidden().crack().flat(2).gap(4).arrowlow().end())
add(S("W1-L08", "Double Trouble", 2, ["arrow", "spikes", "hidden-spikes", "falling-ceiling", "decoy-spikes"],
      "Hop, hop, hop, wait for the crusher... then don't jump the last spikes.")
    .flat(3).spikes().hidden().hidden().flat(2).crusher().decoy().arrow().arrowlow().end())
l = edit("W1-L09", "The exit runs away up the steps. On the way, the spikes are harmless; the jump over them isn't.", tags_add=["decoy-spikes", "trapdoor"])
l.run(14, 15, 3, 'f'); l.fill(16, 16, 6, 9, '!'); l.hole(17, 20, 'T'); add(l)
add(S("W1-L10", "Trapdoor", 2, ["sky-drop", "trapdoor", "decoy-spikes", "fake-checkpoint"],
      "Floors drop as you approach, plain floors drop when you jump, and a friendly flag drops the floor behind it.")
    .flat(3).trapdoor().flat(2).skydrop().decoy().trapdoor().flat(2).fakecp().arrowlow().end())
add(S("W1-L11", "The Long Walk", 3, ["chaser", "spikes", "falling-ceiling", "disappearing-floor", "checkpoint", "moving-platform", "hidden-spikes", "decoy-spikes"],
      "Everything so far in one run, with a real checkpoint before the platform.")
    .flat(2).chase().spikes().gap(3).hidden().decoy().flat(2).crusher().crack().checkpoint().plat(10).hidden().decoy().arrowlow().end())
add(S("W1-L12", "Graduation", 3, ["arrow", "sky-drop", "trapdoor", "falling-ceiling", "hanging-crusher", "hesitation", "checkpoint", "moving-platform", "plank", "fake-checkpoint", "fake-exit"],
      "World 1 finale: trust nothing that looks safe and fear nothing that looks scary. Then the exit runs.")
    .flat(2).trapdoor().crusher().dwell().arrow().checkpoint().plat(9).skydrop().spikes().plank().fakecp().arrowlow().fakeexit_end())

# ================================ WORLD 2 ================================
add(S("W2-L13", "Hot Floor", 2, ["lava", "decoy-floor", "plank", "decoy-spikes"],
      "A cracked bridge over lava that holds, a solid-looking plank that doesn't.")
    .flat(2).gap(3).gap(4).decoycrack(4).flat(2).plank().spikes().decoy().arrowlow().end())
add(S("W2-L14", "Clockwork", 3, ["timed-spikes", "decoy-spikes", "hesitation", "hanging-crusher"],
      "Timed spikes need patience; the fake crusher punishes it.", timed="1.6 1.0")
    .flat(2).timed().flat(2).decoy().timed().flat(2).dwell().timed().arrowlow().end())
l = edit("W2-L15", "A shuttle that never stops and a lift that keeps moving. On top, the spikes are a bluff.",
         route=OLD["W2-L15"].route.replace("\n@x>42.6; J", ""), tags_add=["decoy-spikes", "trapdoor"])
l.run(44, 45, 8, 'f'); l.fill(46, 46, 11, 11, '!'); l.fill(47, 50, 0, 7, '.'); l.run(47, 50, 7, 'T'); add(l)
add(S("W2-L16", "Stamp Press", 3, ["sky-drop", "falling-ceiling", "hanging-crusher", "hesitation"],
      "Real presses and fake ones, side by side. Wait for a real one; never wait under a fake one.")
    .flat(2).crusher().skydrop().crusher().dwell().crusher().dwell().arrowlow().end())
add(S("W2-L17", "False Floor Factory", 3, ["disappearing-floor", "decoy-floor", "lava", "hidden-spikes"],
      "Cracked plates over lava: some hold forever, some drop. Same look.")
    .flat(2).crack().mixcrack().decoycrack(4).crack().hidden().arrowlow().end())
add(S("W2-L18", "Rhythm", 3, ["arrow", "timed-spikes", "decoy-spikes", "fake-checkpoint"],
      "A corridor of spikes rising in a wave, then two lies in a row.", timed="1.4 1.2 0.6")
    .flat(2).rhythm().flat(2).arrow().decoy().fakecp().arrowlow().end())
l = edit("W2-L19", "Ride up, mind the spikes, ride up again. The flag at the top is not your friend.",
         route=OLD["W2-L19"].route.rstrip() + "\n@x>38.6; J", tags_add=["fake-checkpoint", "trapdoor"])
l.fill(40, 43, 0, 6, '.'); l.run(40, 43, 6, 'T'); l.put(41, 7, 'K'); add(l)
l = edit("W2-L20", "The cracked bridge over the lava holds. The exit on the gantry doesn't stay.",
         route=OLD["W2-L20"].route.replace("@x>9.1; J\n", ""), tags_add=["decoy-floor"])
l.hole(10, 13, 'k'); add(l)
add(S("W2-L21", "Rush Hour", 3, ["chaser", "trapdoor", "falling-ceiling", "checkpoint", "lava", "hesitation", "hanging-crusher", "moving-platform"],
      "Trapdoors, a press, a fake press and a shuttle over lava.")
    .flat(2).trapdoor().crusher().checkpoint().chase().gap(4).spikes().gap(4).decoy().flat(3).trapdoor().dwell().shuttle(8).arrowlow().end())
add(S("W2-L22", "Overtime", 3, ["arrow", "moving-platform", "hidden-spikes", "timed-spikes", "checkpoint", "lava", "decoy-spikes", "fake-checkpoint"],
      "The platform drops you onto a tripwire; later, a flag and spikes that both lie.", timed="1.6 1.0")
    .flat(2).plat(10).hidden().timed().checkpoint().gap(4).arrow().decoy().fakecp().arrowlow().end())
add(S("W2-L23", "Meltdown", 4, ["sky-drop", "lava", "disappearing-floor", "falling-ceiling", "timed-spikes", "checkpoint", "decoy-spikes", "plank", "hesitation", "trapdoor"],
      "A long gauntlet through the foundry with two checkpoints.", timed="1.6 1.0")
    .flat(2).gap(4).crack().checkpoint().crusher().timed().checkpoint().decoy().plank().skydrop().dwell().gap(4).trapdoor().arrowlow().end())
add(S("W2-L24", "Foreman", 4, ["chaser", "sky-drop", "lava", "timed-spikes", "moving-platform", "checkpoint", "falling-ceiling", "disappearing-floor", "hidden-spikes", "decoy-spikes", "fake-checkpoint", "fake-exit"],
      "World 2 finale. Ends with a fake flag and a runaway exit.", timed="1.6 1.0")
    .flat(2).gap(4).timed().shuttle(12).checkpoint().chase().gap(4).hidden().spikes().decoy().flat(4).crusher().crack().skydrop().fakecp().arrowlow().fakeexit_end())

# ================================ WORLD 3 ================================
l = edit("W3-L25", "Jump the low tripwire to keep the floor. At the end, the spikes are bluffing.",
         route=OLD["W3-L25"].route.replace("\n@x>59.6; J", ""), tags_add=["decoy-spikes", "trapdoor"])
l.run(61, 62, 3, 'f'); l.fill(63, 63, 6, 9, '!'); l.hole(64, 65, 'T'); add(l)
l = edit("W3-L26", "Five crushers down a long hall. Three wait for the tripwire; two need none and drop right where you're heading.",
         route="R\n@x>12.0; S; @t0.8\nR; @x>12.6; J\n@x>19.0; S; @t0.8\nR; @x>19.6; J\n@x>26.4; S; @landed; @t0.2\nR; @x>27.1; J\n"
               "@x>33.0; S; @t0.8\nR; @x>33.6; J\n@x>40.4; S; @landed; @t0.2\nR; @x>41.1; J\n@x>50.6; J\n@x>57.1; J",
         tags_add=["hanging-crusher"])
for k in (2, 4):
    cx = 14 + 7 * k
    l.run(cx, cx + 1, 7, 'u'); l.fill(cx - 2, cx - 2, 3, 6, '.')  # no tripwire: it needs none
add(l)
l = edit("W3-L27", "Two tall steps with spikes on the second. At the end, the spikes bluff.",
         route=OLD["W3-L27"].route.replace("\n@x>48.6; J", ""), tags_add=["decoy-spikes", "trapdoor"])
l.run(50, 51, 3, 'f'); l.fill(52, 52, 6, 9, '!'); l.hole(53, 55, 'T'); add(l)
l = edit("W3-L28", "Two lifts and timed spikes. The flag on the battlements is bait.",
         route=OLD["W3-L28"].route.rstrip() + "\n@x>42.0; J", tags_add=["fake-checkpoint", "trapdoor"])
l.fill(43, 46, 0, 8, '.'); l.run(43, 46, 8, 'T'); l.put(44, 9, 'K'); add(l)
l = edit("W3-L29", "Five cracked plates across a chasm, a tripwire to jump, and bluffing spikes.",
         route=OLD["W3-L29"].route.replace("\n@x>55.6; J", ""), tags_add=["decoy-spikes", "trapdoor"])
l.run(57, 58, 3, 'f'); l.fill(59, 59, 6, 9, '!'); l.hole(60, 62, 'T'); add(l)
l = edit("W3-L30", "The spikes at the start sink, but jumping them wakes the hidden ones. The exit flees up the tower.",
         route="R\n@x>16.4; J\n@x>33.6; S\n@y>9.66; R", tags_add=["decoy-spikes"])
l.run(12, 13, 3, 'f'); l.fill(14, 14, 6, 9, '!'); add(l)
add(S("W3-L31", "Gauntlet", 5, ["chaser", "arrow", "sky-drop", "falling-ceiling", "trapdoor", "checkpoint", "timed-spikes", "disappearing-floor", "hesitation", "hanging-crusher", "decoy-spikes", "plank", "hidden-spikes", "fake-checkpoint", "hidden-block"],
      "Every trick in the castle in one run, with two checkpoints.", timed="1.6 1.0")
    .flat(2).gap(4).crusher().trapdoor().checkpoint().timed().crack().checkpoint().chase().gap(4).decoy().bonk().hidden().spikes().flat(2).dwell().arrow().plank().skydrop().fakecp().arrowlow().end())
l = edit("W3-L32", "A cramped corridor of rising spikes, then two crushers: one on a tripwire, one that drops where you're heading.",
         route=OLD["W3-L32"].route.replace("\n@x>47.0; S; @t0.8\nR; @x>47.6; J", "") + "\n@x>49.4; S; @landed; @t0.2\nR; @x>50.1; J",
         tags_add=["hanging-crusher"])
l.run(49, 50, 7, '.'); l.fill(47, 47, 3, 6, '.'); l.run(51, 52, 7, 'u'); add(l)
l = edit("W3-L33", "One tripwire fires spikes and a crusher. The spikes after the flag sink. The exit runs past a trapdoor.",
         route=OLD["W3-L33"].route.replace("\n@x>34.6; J", ""), tags_add=["decoy-spikes"])
l.run(36, 37, 3, 'f'); add(l)
l = edit("W3-L34", "A one-way ride, a tripwire to jump, a crusher hall, a timed corridor and bluffing spikes.",
         route=OLD["W3-L34"].route.replace("\n@x>68.6; J", ""), tags_add=["decoy-spikes", "trapdoor"])
l.run(70, 71, 3, 'f'); l.fill(72, 72, 6, 9, '!'); l.hole(73, 75, 'T'); add(l)
l = edit("W3-L35", "Trapdoor, spike double-hop, timed corridor, lift, and spikes on the ramparts that only bluff.",
         route=OLD["W3-L35"].route.replace("\n@x>54.6; J", ""), tags_add=["decoy-spikes", "trapdoor"])
l.run(56, 57, 8, 'f'); l.fill(58, 58, 11, 11, '!'); l.fill(59, 61, 0, 7, '.'); l.run(59, 61, 7, 'T'); add(l)
add(S("W3-L36", "The Final Nightmare", 5, ["chaser", "arrow", "sky-drop", "lava", "hidden-spikes", "decoy-spikes", "trapdoor", "falling-ceiling", "checkpoint", "decoy-floor", "disappearing-floor", "timed-spikes", "hesitation", "hanging-crusher", "moving-platform", "plank", "fake-checkpoint", "fake-exit"],
      "The finale: every lie and every truth in the game, two checkpoints, and one last runaway exit.", timed="1.6 1.0")
    .flat(2).gap(4).hidden().decoy().arrow().crusher().checkpoint().mixcrack().timed().checkpoint().chase().gap(4).spikes().hidden().decoy().flat(3).dwell().skydrop().shuttle(10).plank().fakecp().trapdoor().decoy().arrowlow().fakeexit_end())

def arrow_at_start(l, at=4, n=12):
    """Inserts n columns after the spawn with an ankle-height arrow, shifting everything after it."""
    for y in range(H):
        l.g[y] = l.g[y][:at] + [l.g[y][at - 1]] * n + l.g[y][at:]
    l.w += n
    shift = lambda m: f"{m.group(1)}{float(m.group(2)) + n:.1f}" if float(m.group(2)) >= at else m.group(0)
    route = re.sub(r"(@p?x[<>])([\d.]+)", shift, l.route.strip())
    l.route = f"R\n@x>{at+1.4:.1f}; S; @arrow5\nJ\n@g; R\n" + route
    l.fill(at + 1, at + 1, 3, 9, '!'); l.put(at + 3, 3, 'w')
    l.par += 3
    if "arrow" not in l.tags: l.tags.append("arrow")

assert len(levels) == 36 and len({l.id for l in levels}) == 36
for l in levels:
    if l.id in OLD and l is OLD[l.id]: arrow_at_start(l)
    elif "arrow" not in l.tags: l.tags.append("arrow")
    l.write()
print(len(levels), "levels written;", ", ".join(f"{l.id}:{l.w}" for l in levels))
