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

## Implemented systems

- Five-country football world with 340 clubs, five senior tiers per country, domestic cups, a 24-club Champions League, two B-team divisions per country and U15/U19 academy competitions.
- Player careers with 30 technical subskills, mental attributes, personality, playing tendencies, contracts, condition, injuries, rehabilitation, training focus, seasonal development history and lifetime statistics.
- Career orchestration with a 35-round world calendar, season rollover, promotion/relegation, retirement, transfer windows, AI transfer interest, loans, agent negotiations, conditional fees and sell-on payments.
- Club operations covering staff, scouting, finances, stadiums, supporters, ticketing, sponsorships, matchday income and reputation.
- Versioned full-career save/load, autosave after important career actions, backup recovery and persisted in-progress live matches.
- Deterministic minute-by-minute live match simulation with player-level skill inputs, tactics, substitutions, player instructions, fatigue, injuries, match statistics, ratings, debriefs and a separate presentation projection.
- Runtime UI Toolkit management screens connected through ITactiqonUiDataSource to the active career.
- Editor Core Validation for world generation, competition schedules, career progression, saves, match simulation and club-management invariants.

## Remaining technical delivery

The simulation and management layers are implemented and connected to the career UI. The user-run Core Validation passed on 2026-12-16 after the final three-seed match-balance calibration. Remaining technical delivery is local Unity import/build verification, a committed startup scene/build profile, Android tooling and end-to-end device testing. Production-level visual polish and a dedicated broadcast-style 3D match presentation are intentionally deferred until the systems are verified on device.
