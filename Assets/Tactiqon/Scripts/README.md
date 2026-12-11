# Tactiqon source code

The codebase is split into layers so football rules remain independent from Unity presentation.

- `Domain/` — core football data and rules.
- `Simulation/` — deterministic match and world simulation.
- `Application/` — career flows and orchestration.
- `Infrastructure/` — local saves, serialization and platform services.
- `Presentation/` — Unity scenes, UI and animation.
- `Input/` — touch, gestures, mouse and keyboard adapters.
- `Editor/` — editor-only project setup automation.
- `Shared/` — small cross-cutting utilities.

## Implemented foundation

- Player profile and core attributes (initial model).
- Club identity and first-team squad container.
- Career state with active club, season counter and calendar date.
- League table with match recording and standard points / goal-difference sorting.
- Seeded match simulator producing a reproducible event timeline and basic score/statistics.
- Editor setup script that selects the new Input System backend automatically.

## Important limitation

The match engine is only a technical prototype. It does not yet model formations, individual players on the pitch, tactics, stamina, substitutions, fouls, cards or player ratings. These will be developed and tested in separate steps before the engine is treated as realistic.
