# 3. Technical Architecture

## Architecture goals

- Modular systems with clear ownership.
- Reusable trap and level content.
- Offline-first gameplay.
- Platform-specific features isolated behind interfaces.
- Testable game logic.
- Safe, versioned save data.
- Avoid overengineering for a solo project.

## Suggested Unity project layout

```text
Assets/
  _Project/
    Art/
      Characters/
      Environments/
      Tilesets/
      Traps/
      UI/
    Audio/
      Music/
      SFX/
      Mixers/
    Animations/
    Materials/
    Prefabs/
      Player/
      Traps/
      Environment/
      UI/
    Scenes/
      Bootstrap/
      Menus/
      Gameplay/
    Scripts/
      Core/
      Player/
      Gameplay/
      Traps/
      Levels/
      Progression/
      Save/
      UI/
      Audio/
      Platform/
    Data/
      Levels/
      Traps/
      Worlds/
    Tests/
  ThirdParty/
Packages/
ProjectSettings/
Builds/
  Windows/
  Linux/
Documentation/
```

Keep project-owned content separate from third-party assets. Track Unity `.meta` files. Consider Git LFS for large binary assets.

## System responsibilities

| System | Responsibility |
|---|---|
| Bootstrap | Application initialization and service setup |
| Game state | Current game state and transitions |
| Player controller | Movement, jump and player state |
| Camera | Follow, framing and camera effects |
| Trap framework | Activation, deactivation and reset |
| Damage/death | Death conditions and feedback |
| Respawn/checkpoint | Spawn selection and retry |
| Level manager | Load/unload gameplay content |
| Progression | World/level unlock rules |
| Save manager | Persistent local data |
| Settings | Audio, display and input preferences |
| Audio | Music, SFX and mixing |
| UI | Menus, HUD, pause and results |
| Platform services | Steam achievements/cloud behind interfaces |

## Recommended technical choices

| Area | Recommendation |
|---|---|
| Input | Unity Input System |
| Physics | Rigidbody2D and Collider2D |
| Pixel rendering | Pixel Perfect Camera |
| Data | ScriptableObjects for authoring |
| Save format | Versioned JSON or another robust local format |
| Scene loading | Unity SceneManager |
| UI | Unity UI / TextMeshPro |
| Tests | Unity Test Framework |
| Version control | Git |
| Distribution | Steamworks / SteamPipe |

Confirm exact Unity editor version, package compatibility and scripting backend before production. Test both Windows and Linux builds early.

## Trap lifecycle

Suggested state model:

`Dormant → Triggered → Active → Cooldown → Reset`

Trap responsibilities:
- Detect activation conditions.
- Change visuals and audio.
- Enable/disable collision or damage.
- Avoid repeated activation bugs.
- Reset consistently when the level restarts.
- Expose tunable parameters through inspector data or ScriptableObjects.

Prefer composition and small components where inheritance would create brittle hierarchies.

## Level data

Use a LevelDefinition ScriptableObject to hold:
- Stable level ID.
- Display name.
- World and level index.
- Scene or level prefab reference.
- Spawn/checkpoint configuration.
- Completion metadata.
- Optional difficulty tags.

Do not store mutable runtime state in shared ScriptableObject assets.

## Save data

Persist:
- Save schema version.
- Unlocked world and level.
- Completed levels.
- Optional death/completion statistics.
- Audio and display settings.
- Input preferences.

Use safe writes (temporary file then replace), validate data on load, and retain a backup. Plan a migration strategy before changing the schema.

## Platform abstraction

Gameplay must not depend directly on Steam APIs.

Use an interface such as `IPlatformServices` for:
- Initialization.
- Achievements.
- Cloud synchronization.
- Overlay or platform-specific features.

Provide a no-op/offline implementation for editor testing and non-Steam builds. Steam integration must fail gracefully without blocking offline play.

## Build targets

Maintain separate Windows x86_64 and Linux x86_64 build profiles. Confirm plugin support, graphics API behaviour, file paths, permissions, input and audio on both platforms. Do not claim Linux distribution compatibility based only on a successful editor run.
