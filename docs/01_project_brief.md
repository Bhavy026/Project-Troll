# 1. Project Brief

## Product vision

**Project Troll** is an original, single-player 2D pixel-art platformer built around surprising but learnable environmental traps. The player navigates compact levels, learns the rules of each hazard through play, and reaches the exit.

The game should feel mischievous and challenging rather than random or unfair. Controls must remain consistent, and deaths should lead to quick retries.

## Product decisions

| Area | Decision |
|---|---|
| Working title | Project Troll |
| Genre | 2D rage / trap platformer |
| Engine | Unity 6 (verify current LTS/support status when starting) |
| Language | C# |
| Art direction | Pixel art |
| Camera | Side-view 2D |
| Player mode | Single-player |
| Planned content | 36 levels |
| World structure | 3 worlds × 12 levels |
| Platforms | Windows 64-bit and Linux 64-bit |
| Distribution | Steam |
| Monetization | One-time paid purchase |
| Connectivity | Offline-first |
| Save system | Local save; optional Steam Cloud |
| Multiplayer | Out of scope for version 1.0 |

## Version 1.0 goals

- 36 designed, completable levels.
- Three visually distinct worlds.
- A reusable library of approximately 12–15 trap behaviours.
- Responsive player movement and reliable collision.
- Fast death/retry loop.
- Level progression and persistent local saves.
- Main menu, pause menu, settings and level selection.
- Windows and Linux release builds.
- Store assets, trailer, QA evidence and release documentation.

## Non-goals for version 1.0

- Multiplayer or co-op.
- Mandatory online accounts.
- Live-service backend.
- User-generated levels.
- Procedural level generation.
- Microtransactions or subscriptions.
- Guaranteed Steam Deck compatibility without separate validation.
- Browser release; this plan targets paid Windows and Linux builds.

## Design principles

1. **Learnable surprises:** a player should understand a trap after experiencing it.
2. **Consistent controls:** difficulty comes from level design, not unreliable input.
3. **Fast retries:** minimize time between death and another attempt.
4. **Deterministic core gameplay:** repeat attempts should behave consistently unless randomness is an intentional, communicated mechanic.
5. **Short feedback loops:** build and test each mechanic before scaling content.
6. **Original identity:** use genre inspiration, not copied characters, levels, artwork, music, branding or distinctive presentation.
