# VELOCITY X — TODO

## Stage 0 — Bootstrap
- [x] Create Unity project folder structure (`Assets/_Project/...`, `Packages`, `ProjectSettings`, `Tools`).
- [x] Add Unity 6 LTS package manifest (URP, Input System, Burst, Mathematics, Cinemachine, UGUI).
- [x] Add ProjectSettings (version, Android player settings, tags/layers, physics, graphics, build scenes).
- [x] Add URP mobile quality profile definition and editor bootstrap automation.
- [x] Add deterministic scene/prefab/material/texture/meta generator.
- [x] Add Editor validation and Android build scripts.

## Stage 1 — Core Boot & Drivable Car
- [x] Implement GameLoop + ServiceLocator + EventBus.
- [x] Implement save/bootstrap-safe config catalog.
- [x] Implement input router (keyboard/gamepad/touch/gyro tilt).
- [x] Implement vehicle config/factory and WheelCollider physics.
- [x] Implement heavy damage (integrity/engine/dents/glass/smoke/fire/limp).
- [x] Implement tire puncture/blowout/detach + rim-scrape sparks.
- [x] Implement rewind system (6s ring buffer).
- [x] Implement chase camera (FOV kick/shake/collision).
- [x] Implement HUD + touch controls.

## Stage 2 — Open World & Streaming
- [x] Implement deterministic road graph and terrain elevation.
- [x] Implement chunk world builder and streaming manager.
- [x] Implement floating origin.
- [x] Implement weather presets and dynamic weather system.
- [x] Implement day/night cycle.
- [x] Implement object pools and LOD/material batching hooks.

## Stage 3 — Traffic, Races & AI
- [x] Implement pooled traffic vehicles and traffic manager.
- [x] Implement AI driver brain and AI racers.
- [x] Implement race events, checkpoints, wrong-way detection.
- [x] Implement Danger Signs / Speed Traps / Drift Zones.
- [x] Implement rewards/economy integration.

## Stage 4 — Garage, Progression & Save
- [x] Implement encrypted local save + backup + cloud interface.
- [x] Implement currency/XP/reputation/level system.
- [x] Implement garage car selection/purchase.
- [x] Implement 4 upgrade categories and stat recalculation.
- [x] Implement paint/livery customization.

## Stage 5 — Audio, VFX, QA & Android Build
- [x] Implement procedural audio library and audio manager.
- [x] Implement pooled VFX (smoke/sparks/nitro/dust/skids).
- [x] Implement pause/settings/photo/loading/menu/garage UI.
- [x] Implement validation suite and layer/physics checks.
- [x] Implement Android ARM64 IL2CPP build script.
- [x] Write README/ARCHITECTURE/STATUS/LOG/TODO memory files.

## Post-delivery (run in Unity Editor)
- [ ] Open project in Unity 6000.0.35f1 and let packages resolve.
- [ ] Run bootstrap/config rebuild/scene rebuild menus.
- [ ] Run Validation Suite and PlayMode smoke tests.
- [ ] Build Android APK/AAB via `AndroidBuildScript.Build`.
- [ ] Profile on physical Android devices (low/mid) and tune URP/physics budgets as needed.
