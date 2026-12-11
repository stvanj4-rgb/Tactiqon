# Tactiqon — Initial Architecture

This document records the initial technical direction. It is a living design document, not a claim that these systems are already implemented.

## 1. High-level structure

Tactiqon is organized into five cooperating layers:

1. **Domain** — football and club concepts, rules and state. This layer should not depend on Unity scenes, GameObjects or UI.
2. **Simulation** — reproducible game calculations: match events, player performance, fatigue, competition schedules and world progression.
3. **Application** — use cases and orchestration: starting a career, advancing a day, managing a squad, processing a transfer and saving a career.
4. **Infrastructure** — persistence, serialization, platform services, cloud synchronization and integrations.
5. **Presentation** — Unity scenes, UI, animation, 2D/3D match visualization, audio and input.

The match simulation must be authoritative. The animated match is a presentation of simulation events; it must never decide the result.

## 2. Initial code organization

Source code will live under Assets/Tactiqon/Scripts/:
- Domain/ — entities, value objects, rules and domain services.
- Simulation/ — match engine, match clock, event generation and world simulation.
- Application/ — game flows and commands.
- Infrastructure/ — local saves, serialization and later cloud adapters.
- Presentation/ — screens, UI components, animation and scene controllers.
- Input/ — touch, gestures, mouse and keyboard adapters.
- Shared/ — small cross-cutting utilities only.

The exact folder and assembly boundaries may evolve as the first vertical slice is implemented.

## 3. Simulation and presentation boundary

A match should produce structured events and state updates such as passes, shots, fouls, substitutions, goals and player ratings. Presentation consumes those events to animate the match.

The simulation must continue to work in tests or headless execution without rendering a stadium or player model. Changing playback speed must not change the simulated result.

## 4. Career data

Career state must be separated from temporary UI state. Saves need a versioned schema so that future game updates can migrate older career files safely.

Historical records are first-class data: player career statistics, club seasons, trophies, transfers, awards and important records must survive season changes and player retirement.

## 5. Cross-platform approach

- Android is the first target; the interface is portrait-oriented and touch-first.
- iOS follows with the same portrait-first interaction model.
- PC uses a landscape layout and mouse/keyboard interaction. It is a redesigned layout, not a stretched mobile screen.
- Platform-specific code must sit behind adapters so that football rules and simulation remain shared.

## 6. Performance and scope

The world contains 340 clubs across five fictional countries. We will not simulate every detail at maximum fidelity every frame. World progression should use appropriate time steps and levels of detail, while preserving important outcomes and historical records.

The first prototype will focus on a small, testable vertical slice before scaling to the full world.