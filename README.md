# VELOCITY X (Unity 6 LTS + URP + C# — Android 3D Open World Racing)

**VELOCITY X** is a realistic arcade-sim open-world racing game targeting **Android (ARM64 / IL2CPP, Vulkan primary with OpenGLES3 fallback)**, built on **Unity 6 LTS (6000.0.28f1)** and **Universal Render Pipeline (URP 17.0.3)**.

## Opening in Unity 6 LTS
1. Install **Unity 6000.0.28f1** via Unity Hub with the **Android Build Support** module (`Android SDK & NDK Tools`, `OpenJDK`).
2. Add this repository root in Unity Hub and open the project.
3. Wait for `Packages/manifest.json` resolution (URP 17, Input System 1.11, Cinemachine 3, Addressables 2, Burst, Mathematics).
4. Run menu item: **`VELOCITY X > Stage 0 > Apply All Bootstrap Settings`**.
5. Run menu item: **`VELOCITY X > Stage 0 > Generate Scene Skeleton`**.
6. Run menu item: **`VELOCITY X > Stage 0 > Validate Project Configuration`** — confirm `0 issues` in Console.
7. Run EditMode tests via **Window > General > Test Runner > EditMode > Run All**.

## Headless CI/CD Build Commands
```bash
# Development APK (ARM64 + IL2CPP + Profiler attached)
unity-editor -batchmode -nographics -quit -projectPath . \
  -executeMethod VelocityX.Editor.AndroidBuildAutomation.BuildDevelopmentApk

# Release AAB (Google Play API 35, public symbols)
unity-editor -batchmode -nographics -quit -projectPath . \
  -executeMethod VelocityX.Editor.AndroidBuildAutomation.BuildReleaseAab
```

## Documentation & Persistent Memory
- `ARCHITECTURE.md` — Technical design, assembly boundaries, physics matrix, URP tiers, streaming & memory budgets.
- `PROJECT_STATUS.md` — Current stage, completed systems, active blockers, test/build status.
- `TODO.md` — Granular prioritized task checklist (`P0` / `P1` / `P2`).
- `DEVELOPMENT_LOG.md` — Chronological engineering log, decisions, fixes, profiler notes.
