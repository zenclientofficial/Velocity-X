# Assets/_Project Folder Conventions

This manifest ensures the full Stage 0 directory layout is committed in version control before binary assets arrive in Stages 1–5.

- `Scripts/Vehicle/` — Stage 1: Vehicle physics, WheelCollider tuning, assists, nitro, surface grip.
- `Scripts/World/` — Stage 2: Open-world zones, landmarks, surface metadata, time-of-day lighting.
- `Scripts/Streaming/` — Stage 2: Async additive chunk streaming, floating origin, pooling.
- `Scripts/AI/` — Stage 3: Pooled traffic vehicles and competitive AI racers.
- `Scripts/Races/` — Stage 3: Sprints, circuits, time trials, drift zones, speed traps.
- `Scripts/UI/` — Stage 1 & 4: Mobile HUD, touch/gyro/gamepad controls, minimap, garage UI.
- `Scripts/Audio/` — Stage 5: Layered engine SFX, tire/collision audio, music ducking.
- `Scripts/Save/` — Stage 4: Versioned JSON save system and cloud-sync interface.
- `Scenes/` — `Boot`, `MainMenu`, `World_Core`, `World_Chunk_01`, `World_Chunk_02`, `Garage`.
- `Prefabs/` — `Vehicles`, `TrackProps`, `Checkpoints`, `Traffic`, `FX`, `UI`.
- `Materials/` & `Textures/` — URP-compatible mobile shaders, road decals, ASTC-compressed atlases.
- `ScriptableObjects/` — `Cars`, `Tuning`, `Upgrades`, `Races`, `Audio`.
- `UI/` — UXML/USS or Canvas prefabs and responsive safe-area layouts.
