# 4. Production Plan and Milestones

## Planning assumption

Target: 24 weeks of focused work for a solo developer. This is an estimate, not a guaranteed deadline. The schedule assumes consistent weekly availability and may need to expand after the vertical slice.

## Milestones

### M1 — Pre-production (Weeks 1–2)
Deliverables:
- Game design outline.
- Technical architecture.
- Visual reference board.
- Initial level and trap list.
- Repository and task board.

Exit criteria: scope and first playable level are defined.

### M2 — Foundation (Weeks 3–4)
Deliverables:
- Unity project and folder structure.
- Git repository.
- Input configuration.
- Bootstrap scene.
- Player prefab.
- Camera and pixel rendering.
- Windows and Linux build profiles.

Exit criteria: a basic player can move in a test scene and both platform builds can be produced.

### M3 — Core gameplay (Weeks 5–7)
Deliverables:
- Responsive movement.
- Jump buffering and coyote time if desired.
- Ground detection.
- Death and respawn.
- Camera feedback.
- Basic animation.

Exit criteria: a small platforming course is completable and movement bugs are resolved.

### M4 — Trap framework (Weeks 8–10)
Deliverables:
- Reusable trap lifecycle.
- Trigger system.
- Reset behaviour.
- Five initial traps.
- Trap authoring conventions.

Exit criteria: new trap combinations can be assembled without modifying player movement code.

### M5 — Art and world production (Weeks 11–14)
Deliverables:
- Character sprites and animations.
- Three world tilesets.
- Trap visuals.
- Backgrounds and effects.
- UI visual direction.

Exit criteria: a consistent visual kit exists for all three worlds.

### M6 — Level production (Weeks 15–18)
Deliverables:
- 36 levels.
- World progression.
- Checkpoints.
- Completion validation.
- Level metadata.

Suggested production targets:
- Week 15: levels 1–8.
- Week 16: levels 9–18.
- Week 17: levels 19–28.
- Week 18: levels 29–36.

This is an aggressive content schedule. Reduce level count or extend the schedule if quality suffers.

### M7 — UI, audio and platform integration (Weeks 19–20)
Deliverables:
- Main menu and pause menu.
- Settings and level select.
- Death and completion screens.
- Audio mixing.
- Optional Steam achievements/cloud.
- Platform abstraction.

Exit criteria: the complete game loop works without relying on Steam being available.

### M8 — QA and optimization (Weeks 21–22)
Deliverables:
- Windows QA build.
- Linux QA build.
- All-level completion report.
- Save/load test results.
- Performance and compatibility report.
- Resolved blocker and critical bugs.

Exit criteria: release candidate passes the agreed QA checklist.

### M9 — Release preparation (Weeks 23–24)
Deliverables:
- Final Windows and Linux builds.
- Steam store assets and descriptions.
- Trailer and screenshots.
- System requirements.
- Steamworks configuration.
- Release review submission.
- Rollback and support plan.

Exit criteria: Steam requirements are met and the release candidate is approved.

## Weekly working rhythm

- Plan the week's outcomes.
- Implement one vertical slice of functionality.
- Test in the editor.
- Test a standalone build regularly.
- Commit stable work.
- Record bugs and decisions.
- Review scope at the end of the week.

Do not wait until the final QA phase to build for Linux.
