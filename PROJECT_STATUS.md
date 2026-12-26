# VELOCITY X — Project Status

- **Current Stage:** Stage 0 — Bootstrap (Complete)
- **Next Stage:** Stage 1 — Core Boot & Drivable Car
- **Target Platform:** Android (`ARM64 / IL2CPP`, Vulkan primary, OpenGLES3 fallback, API 26–35)
- **Engine / RP:** Unity 6 LTS (`6000.0.28f1`) · URP `17.0.3`
- **Bundle Identifier:** `com.velocityx.racing` (`v0.1.0`)
- **Last Updated:** 2026-12-26

## Completed Systems (Stage 0)
- Unity 6 LTS package manifest (`Packages/manifest.json`) and pinned editor version (`ProjectSettings/ProjectVersion.txt`).
- Modular assembly definitions (`VelocityX.Runtime`, `VelocityX.Editor`, `VelocityX.Tests.EditMode`).
- Complete `Assets/_Project/` folder hierarchy conventions across Scripts, Editor, Tests, Settings, Scenes, Prefabs, Materials, Textures, ScriptableObjects, UI, and Audio.
- URP Mobile Forward Renderer (`URP_Mobile_Renderer.asset`) with Native RenderPass enabled + Low / Balanced / High profile specifications (`*.profile.json`).
- Shared C# core foundation: `GameConstants.cs` (tags, layers 8–19, collision matrix, chunk math, Android budgets), `FrameBudgetMonitor.cs` (zero-GC rolling FPS/frame-time sampler), and `ServiceLocator.cs` (IL2CPP-safe registry).
- Idempotent Editor automation: `ProjectBootstrapValidator.cs`, `SceneSetupUtility.cs`, and `AndroidBuildAutomation.cs` (dev APK / release AAB).
- EditMode NUnit test suite: `Stage0BootstrapTests.cs` (6 test cases).
- Persistent memory & technical docs: `README.md`, `ARCHITECTURE.md`, `DEVELOPMENT_LOG.md`, `PROJECT_STATUS.md`, `TODO.md`.

## Active Blockers & Environment Notes
- Unity Editor (`6000.0.28f1`) is not installed inside this cloud container, so `.unity` scene binary/YAML generation, URP `.asset` serialization, EditMode Test Runner execution, and Android Gradle/IL2CPP builds must be executed locally after opening the project in Unity Hub via the `VELOCITY X > Stage 0` menu commands.
- Stage 0 web console preview displays the live repository files, parsed TODO checklist, physics collision matrix, URP profiles, and dev logs without introducing any HTML5/WebGL game mock.

## Build & Test Status
| Gate | Status | Notes |
| :--- | :--- | :--- |
| Stage 0 Structure & Manifest | Ready | Unity 6 LTS + URP 17 pinned |
| Editor Bootstrap & Build Scripts | Written | Run `VELOCITY X > Stage 0 > Apply All Bootstrap Settings` in Unity |
| EditMode NUnit Tests (`Stage0BootstrapTests.cs`) | Ready for Unity | 6 tests authored; pending local Unity Test Runner run |
| Companion Console Logic Tests | Verified | Tested via `node:test` (`tsx --test`) |
| Android ARM64 IL2CPP Build | Pending Stage 1 | Trigger after Stage 1 playable car + scene validation |
