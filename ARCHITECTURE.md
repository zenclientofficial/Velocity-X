# VELOCITY X — System Architecture

## 1. Platform & Engine Baseline
- **Engine:** Unity 6 LTS (`6000.0.28f1`)
- **Render Pipeline:** Universal Render Pipeline (`17.0.3`), Forward Renderer with Native RenderPass (`m_UseNativeRenderPass: 1`)
- **Target Platform:** Android (`ARM64`, `IL2CPP`, `API 26` min / `API 35` target)
- **Graphics APIs:** Vulkan (primary), OpenGLES3 (fallback)
- **Color Space:** Linear
- **Texture Compression:** ASTC (`4x4` UI/High, `5x5–6x6` Balanced, `8x8` Low)
- **Input:** Unity Input System (`1.11.2`) supporting Touch, Tilt/Gyro, and Gamepad

## 2. Folder & Assembly Layout
```text
Assets/_Project/
├── Scripts/
│   ├── VelocityX.Runtime.asmdef
│   ├── Core/           (GameConstants, FrameBudgetMonitor, ServiceLocator)
│   ├── Vehicle/        (Stage 1: Suspension, WheelCollider/slip curve, assists, nitro)
│   ├── World/          (Stage 2: Zones, surface tags, landmarks, time-of-day lighting)
│   ├── Streaming/      (Stage 2: Grid chunk loader, pooling, floating origin)
│   ├── AI/             (Stage 3: Traffic lane follower, braking, overtaking, AI racers)
│   ├── Races/          (Stage 3: Sprints, circuits, time trials, drift zones, speed traps)
│   ├── UI/             (Stage 1/4: Touch HUD, minimap, garage, pause, telemetry)
│   ├── Audio/          (Stage 5: Layered engine RPM SFX, tires, collisions, ducking)
│   └── Save/           (Stage 4: Versioned JSON + integrity checksum + cloud interface)
├── Editor/
│   ├── VelocityX.Editor.asmdef
│   ├── ProjectBootstrapValidator.cs
│   ├── SceneSetupUtility.cs
│   └── AndroidBuildAutomation.cs
├── Tests/EditMode/
│   ├── VelocityX.Tests.EditMode.asmdef
│   └── Stage0BootstrapTests.cs
├── Settings/
│   ├── URP_Mobile_Renderer.asset
│   ├── URP_Mobile_Low.profile.json
│   ├── URP_Mobile_Balanced.profile.json
│   └── URP_Mobile_High.profile.json
├── Scenes/             (Boot, MainMenu, World_Core, World_Chunk_01, World_Chunk_02, Garage)
├── Prefabs/            (Vehicles, TrackProps, Checkpoints, Traffic, FX, UI)
├── Materials/
├── Textures/
├── ScriptableObjects/  (Cars, Tuning, Upgrades, Races, Audio)
└── UI/
```

## 3. Physics Layer Allocation & Performance Rules
- **Fixed Timestep:** `1/60s` (`0.01667s`) aligned to target 60 FPS mobile loop; `maximumDeltaTime = 0.05s`.
- **Solver Iterations:** `6` position / `2` velocity; `autoSyncTransforms = false`; `reuseCollisionCallbacks = true`.
- **Custom Layers (`8–19`):**
  - `8` Road · `9` OffroadTerrain · `10` PlayerVehicle · `11` TrafficVehicle · `12` AIRacer · `13` Barrier · `14` Checkpoint · `15` EnvironmentStatic · `16` DynamicProp · `17` WheelRaycastIgnore · `18` TriggerZone · `19` ReflectionProxy.
- Static-to-static, trigger-to-world, checkpoint-to-world, and reflection-proxy contacts are explicitly disabled in `GameConstants.IgnoredCollisionPairs` and enforced by `ProjectBootstrapValidator`.

## 4. Open-World Streaming Strategy
- **Grid Cell Size:** `512m × 512m` (`ChunkSizeMeters = 512f`).
- **Active Neighborhood:** Chebyshev radius `1` (`3 × 3` loaded chunks) with unload hysteresis radius `2` to eliminate border thrashing.
- **Floating Origin:** Shift root coordinates when player distance exceeds `1024m` to preserve float32 physics and shadow precision.
- **Pooling:** Traffic vehicles, tire smoke, sparks, skid decals, and checkpoint gates pre-allocated per chunk budget.

## 5. Android URP Quality Tiers
| Setting | Low (30–45 FPS Floor) | Balanced (60 FPS Target) | High (60 FPS Flagship) |
| :--- | :--- | :--- | :--- |
| Render Scale | 0.75 (Bilinear) | 0.90 (STP) | 1.00 (STP) |
| MSAA | Off (1×) | 2× | 4× |
| HDR | Off | Off | On |
| Main Light Shadows | 512 / 35m / 1 cascade | 1024 / 55m / 2 cascades | 2048 / 85m / 2 cascades |
| Soft Shadows | Off | Off | On |
| Additional Lights / Obj | 1 (Per-Vertex) | 2 (Per-Pixel) | 4 (Per-Pixel) |
| Post Processing | Disabled | Vignette + ColorAdj (LDR 16) | Bloom + Vignette + ColorAdj (HDR 32) |
| ASTC Compression | 8×8 albedo / 6×6 normal | 6×6 albedo / 5×5 normal | 4×4 albedo / 4×4 normal |
| MipMap Memory Budget | 256 MB | 384 MB | 512 MB |
| SRP Batcher | Enabled | Enabled | Enabled |

## 6. Scene Flow & Boot Order
1. `Boot.unity` — Initializes `FrameBudgetMonitor`, `ServiceLocator`, save loader, and quality tier selection.
2. `MainMenu.unity` — Lightweight showroom entry, settings, and launch triggers.
3. `World_Core.unity` — Persistent sun/sky lighting, weather, audio bank, pooled traffic/FX managers.
4. `World_Chunk_01.unity` / `World_Chunk_02.unity` — Additive open-world streaming tiles.
5. `Garage.unity` — Isolated vehicle inspection bay for upgrades, paint, and livery customization.
