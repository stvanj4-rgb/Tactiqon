# Tactiqon — First Unity and Android Build

## Required editor

- Unity Editor: **6000.7.0f1** (Unity 6.7 LTS).
- Android Build Support module.
- Android SDK & NDK Tools module.
- OpenJDK module.

Install the modules from Unity Hub → Installs → the gear/menu beside Unity 6000.7.0f1 → Add modules.

## What is already prepared in the repository

- `Assets/Tactiqon/Scenes/TactiqonBoot.unity` is the minimal startup scene.
- `ProjectSettings/EditorBuildSettings.asset` registers it as the first enabled build scene.
- The scene is intentionally minimal. `TactiqonUiBootstrap` creates the runtime UI after the scene loads.
- `TactiqonAndroidBuildSetup.cs` adds four Unity Editor menu commands:
  - `Tactiqon → Validate Build Configuration`
  - `Tactiqon → Prepare Android Build Settings`
  - `Tactiqon → Build Android Development APK...`
  - `Tactiqon → Build Android Playtest APK (without Development Build)...`

The Android setup command configures:
- Application ID: `com.tactiqon.game`
- Product name: `Tactiqon`
- Version: `0.1.1`
- Portrait orientation
- Minimum Android API 26
- ARM64 architecture
- IL2CPP scripting backend
- APK output (not Android App Bundle)

## First import and validation

1. Clone or pull the latest `main` branch.
2. In Unity Hub, choose **Add → Add project from disk** and select the repository folder.
3. Open it with Unity **6000.7.0f1**.
4. Wait until Unity finishes importing assets and resolving packages. Do not start validation while the Package Manager is still resolving.
5. Check the Console for compile/import errors.
6. Run **Tactiqon → Validate Build Configuration**. It checks the enabled boot scene, runtime theme and Input System package. It does not check whether Android SDK/NDK/JDK are installed.
7. Run **Tactiqon → Run Core Validation** and wait for the final `[Tactiqon] Core validation passed.` message. If it fails, copy the complete first error and stack trace; do not proceed to APK build until it is fixed.

## Build an Android playtest APK

1. Confirm Android Build Support, Android SDK & NDK Tools and OpenJDK are installed for this exact Unity editor version.
2. In Unity, run **Tactiqon → Build Android Playtest APK (without Development Build)...** for normal device testing. This uses `BuildOptions.None`, so it does not include Unity's Development Build features or its development-only console.
3. Choose an output path such as `Tactiqon-0.1.1-playtest.apk`.
4. Wait for the Android target switch and build to finish.
5. A successful build logs `[Tactiqon] Android playtest APK built successfully` and reveals the output file.
6. Install the APK on an Android device. You can also use:
   ```bash
   adb install -r Tactiqon-0.1.1-playtest.apk
   ```

Use **Build Android Development APK...** only when a Development Build is specifically needed. Its default filename is `Tactiqon-0.1.1-development.apk`.

The runtime now opens a lightweight entry screen first. Choose **Continue Career** to load an existing save without generating and discarding a new world, or **New Career** to generate the five-country world on a background task.

During playtesting, performance diagnostics are written to the Unity log. Look for `[Tactiqon][Performance]` messages for world generation, career loading/initialization, saves, screen builds, slow button actions, world matchday processing and live-match updates. These measurements help identify the remaining bottlenecks; they are not a substitute for profiling on the actual device.

If the build command reports that it cannot switch to Android, open Unity Hub and install the missing Android modules. If IL2CPP reports an NDK/toolchain error, verify the Android SDK & NDK Tools module is installed for Unity 6000.7.0f1.

## First device smoke test

Test this exact sequence and report any failure:

1. Launch Tactiqon. The lightweight entry screen should appear.
2. Choose **New Career**, wait for the world-generation message to finish, then select a club and start the career.
3. Open the squad and a player profile.
4. Open Matches and start/manage the next fixture.
5. Make one tactical change or substitution, then finish the match.
6. Confirm the full-time result and player ratings appear.
7. Close and relaunch the app; choose Continue Career.
8. Confirm the same club, date, squad and completed result are still present.
9. Advance the calendar and confirm the next scheduled round appears.

The first device test is a functional smoke test, not a graphics/performance sign-off. We will address visual polish and performance after the core flow is stable.

## Important boundaries

- Core Validation must be run by the user in the local Unity editor; a repository commit cannot substitute for that result.
- The APK must be built on a machine with the Android modules installed. This repository workflow does not claim that an APK has already been produced.
- The Editor helper sets the Android player defaults when invoked; Unity serializes those settings locally. Review the settings in Project Settings / Build Profiles before a release build.
