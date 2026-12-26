# VELOCITY X — Development Log

## 2026-12-26 — Stage 0: Project Bootstrap & Android Architecture

### Summary
Initialized the complete **VELOCITY X** Unity 6 LTS (`6000.0.28f1`) + URP `17.0.3` Android project scaffold from scratch. Focused on clean assembly boundaries, zero-GC runtime foundations, deterministic physics configuration, and repeatable Editor automation before authoring any vehicle or world gameplay code.

### Key Architectural Decisions
1. **Explicit C# Assembly Boundaries (`VelocityX.Runtime`, `VelocityX.Editor`, `VelocityX.Tests.EditMode`):** Isolates editor-only build/validation scripts and NUnit tests from Android runtime IL2CPP builds to keep compile times tight and prevent accidental `UnityEditor` leaks.
2. **Idempotent Bootstrap via `ProjectBootstrapValidator.cs`:** Rather than hand-editing fragile Unity binary/YAML project settings outside the Editor, tags, custom layers (`8–19`), the physics collision ignore matrix, Linear color space, ARM64/IL2CPP, Vulkan+GLES3 fallback, ASTC subtarget, and URP mobile quality assets are applied programmatically and verified with one menu action or CI call.
3. **60 Hz Physics Alignment:** Set `FixedTimestepSeconds = 1f / 60f` and `MaxAllowedTimestepSeconds = 0.05f` with `autoSyncTransforms = false` and `reuseCollisionCallbacks = true` to deliver predictable WheelCollider suspension response without GC spikes on mid-range Android CPUs.
4. **Native RenderPass & Zero Bandwidth Waste:** Configured `URP_Mobile_Renderer.asset` with `m_UseNativeRenderPass: 1`, disabled opaque texture copies on Low/Balanced tiers, and defined concrete ASTC compression and mipmap memory budgets (`256 MB` / `384 MB` / `512 MB`).
5. **512m Chunk Grid with Hysteresis:** Standardized `ChunkSizeMeters = 512f`, load radius `1` (3×3 neighborhood), unload radius `2`, and floating-origin shift threshold `1024f`.

### Files Created
- `Packages/manifest.json`, `ProjectSettings/ProjectVersion.txt`
- `Assets/_Project/Scripts/VelocityX.Runtime.asmdef`
- `Assets/_Project/Editor/VelocityX.Editor.asmdef`
- `Assets/_Project/Tests/EditMode/VelocityX.Tests.EditMode.asmdef`
- `Assets/_Project/Settings/URP_Mobile_Renderer.asset`
- `Assets/_Project/Settings/URP_Mobile_Low.profile.json`, `URP_Mobile_Balanced.profile.json`, `URP_Mobile_High.profile.json`
- `Assets/_Project/Scripts/Core/GameConstants.cs`, `FrameBudgetMonitor.cs`, `ServiceLocator.cs`
- `Assets/_Project/Editor/ProjectBootstrapValidator.cs`, `SceneSetupUtility.cs`, `AndroidBuildAutomation.cs`
- `Assets/_Project/Tests/EditMode/Stage0BootstrapTests.cs`
- `README.md`, `ARCHITECTURE.md`, `PROJECT_STATUS.md`, `TODO.md`, `DEVELOPMENT_LOG.md`

### Verification & Open Items
- Static inspection verified zero `TODO` stubs, zero `Update()` heap allocations in `FrameBudgetMonitor.cs`, and complete layer/tag/collision symmetry in `GameConstants.cs`.
- Tightened `GameConstants.IgnoredCollisionPairs` to exclude self-collisions for `Checkpoint`, `TriggerZone`, `WheelRaycastIgnore`, `ReflectionProxy`, and `Barrier`, plus ignored contacts between `WheelRaycastIgnore`/`ReflectionProxy` and non-vehicle layers (48 total ignored pairs).
- Unity Editor local run pending to execute `ProjectBootstrapValidator.ValidateProjectConfiguration()`, `SceneSetupUtility.GenerateSceneSkeleton()`, and `Stage0BootstrapTests`.
