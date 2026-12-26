# VELOCITY X — Architecture

## Runtime composition

`GameLoop` (scene bootstrap, DontDestroyOnLoad) is the only global tick owner. It:
- sets mobile frame cap / fixed timestep (`60 Hz` fixed, manual `Physics.Simulate`),
- registers core services in deterministic priority order,
- dispatches `FixedTick` (after physics step), `Tick`, and `LateTick`,
- owns pause/focus save behavior.

`ServiceLocator` holds services by concrete type + interface type and maintains sorted tick lists. `EventBus` is a typed static pub/sub (struct events, no per-publish allocations).

## Core services (priority)

| Priority | Service | Responsibility |
|---:|---|---|
| -100 | FrameProfiler | frame/GC telemetry, adaptive quality hook |
| -95 | SaveManager | encrypted local save/settings, atomic backup, cloud hook |
| -90 | EconomySystem | currency/XP/rep/level curve, awards/spend |
| -80 | QualityManager | URP tier, render scale, shadows/LOD/particle budget, adaptive downgrade |
| -70 | InputRouter | Input System + touch + gyro tilt, unified `InputState` |
| -65 | AudioManager | mixer groups, music/rain loops, one-shot pool, event ducking |
| -60 | WorldClock | 24h day/night clock |
| -50 | RoadGraph | deterministic analytic road network + terrain elevation |
| -45 | WeatherSystem | clear/overcast/rain/fog/storm blend, wetness, fog, rain particles |
| -40 | SurfaceSampler | raycast + road-graph surface/grip/wetness sampling |
| -30 | AssetPoolRegistry | pooled FX/skidmarks/detached wheels/traffic prefabs |
| -20 | GarageManager | ownership/upgrades/paint, player spawn/switch/respawn |
| -15 | ActivityManager | Danger Sign/Speed Trap/Drift Zone + Photo capture |
| -10 | ChunkStreamer | grid streaming, additive chunk scenes, floating origin |
| -5 | TrafficManager | pooled ambient traffic density/lane behavior |
| 0 | RaceManager | event state machine/checkpoints/wrong-way/rewards/AI racers |
| 100 | SceneFlow | async scene transitions, screen-state gating |

Player/AI vehicles (`VehicleController`) self-register as tickables for physics/audio/VFX sync.

## Vehicle stack

`VehicleController` (facade) owns:
- `VehiclePhysics`: WheelCollider drivetrain, torque curve, gear shift, ABS/TCS/ESP, nitro, aero/downforce, anti-roll, drift.
- `VehicleDamage`: impulse-based structural/engine damage, dent mesh deformation, glass shatter, smoke/fire, limp mode, repair.
- `TireDamage`: wear/heat/pressure, puncture/blowout/detach thresholds, detached wheel spawn, rim scrape contact state.
- `RewindRecorder`: fixed ring buffer (180 frames, 6s @ 30Hz) storing pose/velocity/damage/tire/nitro.
- `VehicleVisual`: procedural car mesh + wheels/lights/glass, paint/livery, dent vertex displacement.
- `VehicleVFX`: pooled skidmarks/smoke/sparks/nitro/flame/burst; budget-aware.
- `VehicleAudio`: procedural layered loops (low/mid/whine/squeal/grind/nitro) + one-shots.

Configs are data-driven (`VehicleConfig`, `UpgradeConfig`, `DamageProfileConfig`) loaded via `ConfigCatalog` from Resources ScriptableObjects (built by Editor tool) with JSON fallback in `Resources/Config`.

## Open world / streaming

`RoadGraph` generates deterministic segments (seeded): highway loop, N/S-E/W city avenues, coastal boulevard, mountain switchbacks, industrial connector, ramp, harbor loop. It also provides analytic terrain elevation (`ElevationAt`) used by both road placement and chunk terrain meshes.

`WorldBuilder` builds a `WorldChunk` (one grid cell) into merged meshes: terrain, road ribbons, lane markings, guardrails, buildings/windows. Chunk content is created/destroyed through pooling-friendly lifecycle and uses SRP-batcher-compatible/shared materials.

`ChunkStreamer` keeps a radius of active procedural chunks around the player, queues authored additive scenes (`World_Chunk_01/02`) through `ChunkLoader`, and applies `FloatingOrigin` rebasing when far from origin.

## AI / races

`TrafficManager` maintains a pooled set of kinematic traffic vehicles near the player (distance cull/spawn). `TrafficVehicle` follows road lanes, brakes for blockers/player, and can switch lane when clear.

`RaceManager` runs event state machine (`Countdown -> Running -> Finished/Failed`) with checkpoint gates, wrong-way check, split toast, position estimate, reward payout, and optional AI racers. `AIRacer` drives the same `VehicleController` physics through `AIDriverBrain` (pure pursuit + curvature speed control + avoidance).

`ActivityManager` owns always-on open-world activities (speed trap/drift zone/danger sign) and photo capture.

## UI

Runtime uGUI is built procedurally by `UIFactory` (no prefab dependency for core HUD/menus). `UIRoot` toggles `HUD`, `TouchControls`, `Menu`, `Garage`, `Pause`, `PhotoModeUI`, `LoadingScreen`, and `SettingsPanel` based on `SceneFlow` screen + pause state. Minimap renders to a `Texture2D` Color32 buffer at 10Hz.

## Save / cloud

`SaveManager` stores profile + settings as JSON, encrypted with device-derived AES-256-CBC key (PBKDF2) and HMAC-SHA256 integrity tag (`VLX1` header). Writes are atomic (`.tmp` then replace) with `.bak` fallback. `ICloudSaveProvider` is the cloud-ready seam.

## Mobile performance rules

- Manual physics stepping (`Physics.simulate=false`) from `GameLoop` only.
- Fixed-size buffers/ring buffers for rewind, minimap pixels, traffic active list.
- Object pools for FX, skid decals, detached wheels, traffic.
- Minimal per-frame allocations in hot paths (no LINQ/foreach allocations, no string formatting in Update except debug telemetry when enabled).
- URP mobile tiers (Low/Medium/High/Ultra), ASTC textures, SRP batcher, shadow distance/particle budget scaling.
- Chunk mesh merging + LODGroup + distance culling.

## Editor/build automation

- `ProjectBootstrap`: URP pipelines, Android player settings, tags/layers, ASTC importer overrides, build scene list.
- `ConfigAssetBuilder`: JSON -> ScriptableObject assets under `Resources/ScriptableObjects`.
- `SceneSetupTool`: deterministic rebuild of 6 scenes.
- `LayerMatrixValidator` + `ValidationSuite`: config/scene/shader/settings/physics sanity checks.
- `AndroidBuildScript`: batchmode build entry point (`VX_BUILD_AAB`, `VX_BUILD_OUTPUT`).
