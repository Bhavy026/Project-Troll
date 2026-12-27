# 5. Quality Assurance Plan

## Test layers

### Unit tests
- Level unlock rules.
- Save serialization and validation.
- Trap state transitions.
- Checkpoint selection.
- Progression calculations.

### Integration tests
- Player collision with traps.
- Death to respawn flow.
- Checkpoint restoration.
- Level completion and unlocking.
- Save persistence after restart.
- Platform services unavailable.

### Gameplay tests
- Every level can be completed.
- No unintended softlocks.
- No unavoidable bug deaths.
- Checkpoints behave consistently.
- Traps reset correctly.
- Difficulty progression is reasonable.
- Player cannot escape the level bounds unintentionally.

### Platform tests
Windows:
- Clean installation.
- First launch.
- Keyboard and gamepad.
- Audio.
- Fullscreen/windowed.
- Save path and permissions.
- Resolution changes.
- Restart and uninstall.

Linux:
- Test on selected supported distributions.
- Steam client launch.
- Keyboard and gamepad.
- Audio devices.
- Windowing/fullscreen.
- File permissions and save path.
- Graphics API compatibility.
- Clean installation and update.

## Release-blocking severity

- **Blocker:** prevents launch, progression or core gameplay.
- **Critical:** data loss, repeatable crash, broken save, level impossible to complete.
- **Major:** important feature broken or significant platform-specific issue.
- **Minor:** cosmetic or low-impact issue.
- **Trivial:** polish or wording.

Do not release with known blockers or critical issues.

## Playtesting

Recruit people unfamiliar with the game. Observe without explaining the intended solution.

Record:
- Where they die.
- Whether they understand why.
- Whether they retry.
- Whether they become stuck.
- Whether a trap feels surprising or arbitrary.
- Whether they want to continue.

Use findings to improve clarity, pacing and fairness.
