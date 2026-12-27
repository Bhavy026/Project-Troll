# 8. Trap Authoring Guide

How traps are built in Project Troll (framework added in M4). Code lives in
`Unity/Assets/_Project/Scripts/Traps/`, prefabs in `Unity/Assets/_Project/Prefabs/Traps/`.

## Lifecycle

Every trap derives from `Trap` and follows one state machine:

`Dormant → Triggered → Active → Cooldown → Dormant (rearm) | Spent`

| Setting | Meaning |
|---|---|
| `triggerDelay` | Warning time between firing and becoming active (0 = instant). |
| `activeDuration` | How long it stays active; negative = until the level resets. |
| `cooldown` | Pause after the active time ends. |
| `rearm` | After cooldown, return to Dormant (can fire again) instead of Spent. |
| `fireOnPlayerContact` | Fire when the player touches the trap's own collider. |
| `contactFromAboveOnly` | Only count contact from on top (stepping on it). |

All timing runs in `FixedUpdate`, so the same mistake fails the same way every attempt.

## Firing traps

- **Contact:** set `fireOnPlayerContact` (e.g. disappearing floor, moving platform).
- **Trigger volume:** drop a `TrapTrigger` prefab, scale it to the zone, and add traps to its list.
  One trigger can fire several traps; this is how combined traps are made.
- **Code:** call `trap.Fire()`.

## Reset

When the player respawns, `PlayerLife` raises `LevelReset`, and every trap and trigger returns
to its authored state. Rules that keep this working:

1. Capture the authored state (position, colours) in `Awake`; restore it in `OnReset`.
2. Never deactivate the trap's own GameObject. Toggle renderers and colliders instead.
3. Don't store runtime state in ScriptableObjects or static fields.

## Writing a new trap

1. Create a class deriving from `Trap` in `Scripts/Traps/`.
2. Implement `OnReset` and `OnActivated`; override `OnTriggered`, `OnDeactivated`,
   `OnFixedTick` or `OnCollision` as needed.
3. Do **not** declare `Start`, `FixedUpdate`, `OnEnable`, `OnDisable` or collision/trigger
   messages in the subclass; the base class owns them.
4. Moving traps use a kinematic `Rigidbody2D` and `MovePosition`.
5. Anything that kills uses the `Hazard` component (toggle its collider or `enabled`).
6. Make a prefab in `Prefabs/Traps/`, add a station to the Trap Test Room, and add PlayMode tests
   covering: fires, kills or blocks as intended, can be beaten, resets on respawn.
7. Update `planning/06_trap_catalogue.csv`.

## Fairness checklist (from the design principles)

- The trap is understandable after one death.
- Hitboxes are no larger than the art (spikes use a slightly smaller box).
- A warning (flicker, sound, delay) is used where a reaction is expected.
- The level is still completable once the trap is known (scripted route test).

## Traps in level files (M6)

Levels are written as text grids (see `Levels/README.md`), so most traps are placed with a single
character rather than by hand in a scene: `h` hidden spikes, `d` cracked floor, `c` crusher, `m`/`M`
moving platform, `x` fake exit, `t` timed spikes (T08), `D` trapdoor (T11), with `!`/`?` trigger
columns. To add a new trap type to the grid, add its character to the legal set and a builder
function in `Editor/Tools/LevelGridBuilder.cs`, and document it in `Levels/README.md`.

**Trigger height matters.** A trigger column from the ground up to 5 tiles can't be jumped over; a
2-tile-high one (rows 3-4) can be cleared by an early jump. That is how W3-L25 and W3-L29 work.
