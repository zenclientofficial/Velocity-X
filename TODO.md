# VELOCITY X — Task Checklist

## Stage 0: Bootstrap
- [x] `P0` Create Unity 6 LTS `Packages/manifest.json` (URP 17, Input System, Cinemachine 3, Addressables, Burst, Test Framework)
- [x] `P0` Pin editor version in `ProjectSettings/ProjectVersion.txt` (`6000.0.28f1`)
- [x] `P0` Create assembly definitions (`VelocityX.Runtime`, `VelocityX.Editor`, `VelocityX.Tests.EditMode`)
- [x] `P0` Scaffold `Assets/_Project/` folder hierarchy across Scripts, Editor, Tests, Settings, Scenes, Prefabs, Materials, Textures, ScriptableObjects, UI, Audio
- [x] `P0` Author `URP_Mobile_Renderer.asset` (Native RenderPass) and Low / Balanced / High quality profile specs
- [x] `P0` Implement `GameConstants.cs` (tags, custom layers 8–19, collision ignore matrix, chunk math, Android targets)
- [x] `P0` Implement `FrameBudgetMonitor.cs` (zero-GC rolling frame-time sampler) and `ServiceLocator.cs`
- [x] `P0` Implement `ProjectBootstrapValidator.cs` (tags, layers, physics matrix, ARM64/IL2CPP/Vulkan+GLES3, URP asset builder)
- [x] `P0` Implement `SceneSetupUtility.cs` (6-scene skeleton + Build Settings registration)
- [x] `P0` Implement `AndroidBuildAutomation.cs` (dev APK / release AAB CI/CD builder)
- [x] `P1` Author `Stage0BootstrapTests.cs` EditMode NUnit test suite
- [x] `P0` Write `README.md`, `ARCHITECTURE.md`, `PROJECT_STATUS.md`, `TODO.md`, `DEVELOPMENT_LOG.md`
- [ ] `P0` Open repo in Unity 6 LTS locally, run `Apply All Bootstrap Settings`, `Generate Scene Skeleton`, and confirm EditMode tests pass

## Stage 1: Core Boot & Drivable Car
- [ ] `P0` Implement `VehicleConfigSO` ScriptableObject & 4 distinct archetype presets (Sports Coupe, Muscle, Rally AWD, Hypercar)
- [ ] `P0` Implement deterministic WheelCollider + custom slip curve hybrid `VehicleController.cs`
- [ ] `P0` Implement transmission (auto/manual), ABS, TCS, ESP toggles, and drift state detector
- [ ] `P0` Implement surface-aware grip multiplier (`Asphalt`, `Dirt`, `Gravel`, `Wet`, `Rumble`)
- [ ] `P0` Implement nitro/boost system with FOV kick and impulse camera shake
- [ ] `P0` Wire Cinemachine 3 chase/hood/bumper camera rig & dynamic speed look-ahead
- [ ] `P0` Implement Input System actions for touch buttons, slider steering, tilt/gyro, and gamepad
- [ ] `P1` Build minimal mobile HUD (speedometer, RPM bar, gear, nitro gauge, pause button)
- [ ] `P1` Author PlayMode & EditMode vehicle tuning tests + test track validation

## Stage 2: Open World & Streaming
- [ ] `P0` Build `ChunkStreamingManager.cs` with 512m grid, radius-1 load / radius-2 unload hysteresis, async additive scene loading
- [ ] `P0` Implement floating-origin coordinate shifter (`1024m` threshold)
- [ ] `P0` Build generic `ObjectPool<T>` for props, traffic, FX, and decals
- [ ] `P1` Author `World_Core`, `World_Chunk_01` (city/highway loop), `World_Chunk_02` (coastal/mountain/tunnel)
- [ ] `P1` Configure LOD Groups, Occlusion Culling bakes, light probes, and SRP Batcher materials
- [ ] `P2` Add dynamic time-of-day URP lighting controller with baked/mixed fallback

## Stage 3: Traffic, AI Racers & Events
- [ ] `P0` Build spline/waypoint lane graph and pooled `TrafficVehicleAI.cs` (braking, spacing, lane-change overtake)
- [ ] `P0` Implement `AIRacerController.cs` with rubber-banding tuning and off-track recovery
- [ ] `P0` Implement `RaceManager.cs` supporting sprint, circuit, time trial, drift zone, and speed trap events
- [ ] `P1` Implement checkpoint sequencing, lap timing, and wrong-way detection
- [ ] `P1` Author Event ScriptableObject definitions and reward payout hooks

## Stage 4: Garage, Progression & Save
- [ ] `P0` Implement `SaveSystem.cs` (versioned JSON + SHA-256 integrity checksum + `ICloudSaveProvider` interface)
- [ ] `P0` Implement currency, XP/reputation, vehicle unlocks, and performance upgrade tiers (engine, tires, nitro, suspension)
- [ ] `P1` Implement `GarageController.cs` with paint/livery customization and orbit camera
- [ ] `P1` Build responsive Garage UI and Progression summary screens

## Stage 5: Audio, VFX, QA & Android Build
- [ ] `P0` Implement zero-GC layered engine RPM audio mixer, tire screech, wind, collisions, and music ducking
- [ ] `P1` Implement pooled skidmarks, tire smoke, drift sparks, and nitro exhaust VFX
- [ ] `P0` Run Android Profiler GC/frame-time audit on Low/Mid/High devices (target 60 FPS mid, 30–60 low floor)
- [ ] `P0` Complete Gradle/IL2CPP/ProGuard/API 35 release checklist and sign AAB
