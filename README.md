# Tactiqon

Tactiqon is a cross-platform football management simulation, designed first for Android and later for iOS and PC.

## Technology
- **Engine:** Unity 6.7 LTS
- **Language:** C#
- **Version control:** Git and GitHub
- **Initial target:** Android (portrait)
- **Later targets:** iOS (portrait) and PC (landscape, redesigned interface)

## Project principles
1. The football simulation is independent of its visual presentation.
2. Game systems are modular and communicate through clearly defined boundaries.
3. Career data and historical statistics must remain consistent over long-running saves.
4. Mobile performance and memory use are considered from the beginning.
5. The world is simulated coherently; other clubs and players continue to develop.
6. Features are introduced in small, testable stages.

## Repository layout
- Assets/Tactiqon/Scripts/ — game source code, organized by responsibility.
- Packages/ — Unity package manifest.
- ProjectSettings/ — Unity editor version and project settings.
- Documentation/ — architecture, design decisions and development roadmap.

## Getting started
1. Install Unity Hub.
2. Install **Unity 6.7 LTS** (Editor version **6000.7.0f1**).
3. Clone this repository.
4. In Unity Hub, choose **Add > Add project from disk** and select the cloned folder.
5. Open the project with the matching Unity editor version.

The core football world, career simulation, player development, transfers, club operations, versioned saves and live match management/presentation are implemented and connected. The three-seed match-balance calibration and user-run Core Validation have passed. A minimal boot scene and editor commands for Android setup and development APK builds are committed; local Unity import, Android toolchain, first APK and device playtesting remain. See [the Android build guide](Documentation/ANDROID_BUILD.md), [the development roadmap](Documentation/ROADMAP.md) and [the final audit](Documentation/FINAL_AUDIT.md).

## Current status
- [x] Project name selected: Tactiqon
- [x] Unity + C# selected
- [x] Private GitHub repository created
- [x] Initial Unity repository structure prepared
- [ ] Unity editor project opened and validated locally
- [x] First code foundation committed (players, clubs, career state, league table and deterministic match prototype)\n- [ ] First Android test build and end-to-end playtest