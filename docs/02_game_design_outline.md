# 2. Game Design Outline

## Core gameplay loop

1. Enter a level.
2. Observe and traverse the environment.
3. Encounter a trap or deceptive obstacle.
4. Survive and continue, or die.
5. Retry quickly from the start or a checkpoint.
6. Reach the exit.
7. Unlock the next level.

## Player experience

The player should feel:
- Curious when entering a level.
- Surprised by a trap.
- Responsible for learning the trap's behaviour.
- Motivated to retry.
- Satisfied when solving the level.

Avoid traps that depend on unavoidable random outcomes, inconsistent physics, or unclear controls.

## Proposed world structure

| World | Levels | Theme direction | Difficulty |
|---|---:|---|---|
| 1 — The Training Ground | 1–12 | Stone, grass, introductory hazards | Easy to medium |
| 2 — The Betrayal | 13–24 | Industrial / lava / moving hazards | Medium to hard |
| 3 — The Final Nightmare | 25–36 | Dark castle / complex combinations | Hard |

Themes are placeholders and can change during art direction.

## Proposed trap catalogue

1. Hidden spikes.
2. Disappearing floor.
3. Falling ceiling.
4. Moving platform.
5. Fake exit door.
6. Falling platform.
7. Fake checkpoint.
8. Timed hazard.
9. Triggered projectile or laser.
10. Sliding wall.
11. Trapdoor.
12. Teleport or displacement trap.
13. Collapsing bridge.
14. Delayed hazard chain.
15. Combined multi-stage trap.

Each trap must have clear states, activation conditions, collision behaviour, reset behaviour and visual/audio feedback.

## Level design rules

- Teach a new mechanic safely before combining it with other mechanics.
- Avoid unavoidable deaths unless the level explicitly establishes a trial-and-error gag.
- Ensure every level has a valid completion route.
- Check for softlocks, unintended skips and out-of-bounds escapes.
- Use checkpoints carefully; preserve the intended challenge.
- Keep level duration and difficulty varied.
- Playtest with people who have not seen the level before.

## Core rule: trust your senses, then doubt them

Every level plays against the player's instincts:

- **What looks wrong is often fine.** Spikes that sink as you walk up (`f`), cracked floors that
  never break (`k`), and a flag where nothing happens.
- **What looks normal is often the trap.** Plain ground that drops (`T`), a plain ceiling that falls
  (`G`), an ordinary plank that drops (`P`), an invisible block in the obvious jump (`i`), a
  checkpoint flag that saves nothing and springs a trap (`K`), and waiting in the "safe" spot (`%`).
- **Some things come for you.** A crusher with no tripwire that drops where you are heading (`u`),
  a boulder from the sky, a statue that chases, and an arrow in every level: at ankle height you
  must jump it; at head height jumping is the mistake.
- **Every death gets a line.** The message under "DEATH n" depends on what killed you (spikes,
  crusher, arrow, statue, boulder, lava, a floor that gave way, a fall), mocks repeating the same
  death, and marks milestones (first death, 10/25/50 on one level, 100/250/500/1000 overall).
- **The same look means different things.** Real and decoy versions share identical art, so the
  player has to read the level's context, not the sprite.
- **Fairness:** each trick is met first where the cost is low (early in a level, before a checkpoint);
  every level keeps a proven no-death route (`LevelValidationTests`). Usually the calm, "naive" play
  (just walk) beats the decoy, and the clever, cautious play (jump the spikes, wait for the
  crusher) is what gets punished, which is the joke.

## Content targets

- 36 levels total.
- 12 levels per world.
- 12–15 reusable trap behaviours.
- One player character.
- Single-player only.
- Local progression and settings.

These are targets, not a reason to ship unfinished content. Reduce scope rather than compromising quality.
