# 7. Risks and Decision Log

## Risk register

| Risk | Impact | Mitigation |
|---|---|---|
| Scope creep | Schedule overrun | Lock 36-level scope; defer extras |
| Trap framework too complex | Slow content production | Prototype five traps before generalizing |
| Levels feel repetitive | Poor retention | Introduce and combine mechanics across worlds |
| Linux compatibility issues | Failed platform support | Build and test Linux early |
| Save corruption | Lost player progress | Versioned data, validation and backups |
| Unfair trap design | Negative player experience | Deterministic retries and blind playtests |
| Art production takes too long | Content delay | Reusable tilesets and consistent sprite scale |
| Burnout | Project abandonment | Sustainable weekly schedule and buffer |
| Low launch visibility | Weak sales | Store page, trailer, demo strategy and ongoing marketing |
| Asset licensing issue | Legal/release risk | Keep licenses and source records for all assets |

## Decision log

Record important decisions with date, context and consequences.

| ID | Decision | Status |
|---|---|---|
| D-001 | Unity and C# | Accepted |
| D-002 | Pixel-art 2D platformer | Accepted |
| D-003 | 36 levels across 3 worlds | Planned |
| D-004 | Windows and Linux paid release | Planned |
| D-005 | Steam distribution | Planned |
| D-006 | Offline-first single-player | Accepted |
| D-007 | Steam services behind an abstraction | Recommended |
| D-008 | 24-week target schedule | Estimate; validate after vertical slice |

## Change control

When changing scope:
1. Describe the requested change.
2. Estimate development and testing effort.
3. Identify what existing work is affected.
4. Decide what must be removed or delayed.
5. Update the schedule and this decision log.
