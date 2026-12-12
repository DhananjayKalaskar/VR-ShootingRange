# High-Performance VR Shooting Range (Unity 2022.3 LTS)

A production-grade VR shooting range simulation built in **Unity 2022.3.62f2 (URP)** featuring physics-driven weapon handling, Burst-compiled zero-GC ballistics, 300 pooled moving targets, 2-player LAN multiplayer with 80 ms server-side lag compensation, a 30-second compact ghost replay system, and automated PlayMode verification tests.

---

## Core Architecture & Engineering Highlights

### 1. Modular Assembly Definition (`asmdef`) Architecture
All runtime and test code is cleanly partitioned into isolated assemblies inside `Assets/_Project/Scripts/`:
* **`VRRange.Core`**: Shared configuration primitives and core constants.
* **`VRRange.Interaction`**: Custom velocity/torque-driven physics hand tracking (`VRHandTracker`), non-allocating overlap grab detection (`VRHandGrabber`), `IGrabbable` contract, and comfort-vignette locomotion (`XRRigController`).
* **`VRRange.Weapons`**: Data-driven `WeaponDefinition` ScriptableObjects, physical firearm simulation (`FirearmController`), detachable magazines (`MagazineItem`), surface reaction descriptors (`SurfaceMaterial`), and Burst-compiled `BallisticsManager`.
* **`VRRange.Targets`**: Centralized `TargetSimulationManager` driving 300 pooled targets across 4 movement archetypes (`Strafing`, `PopUp`, `ZigZag`, `Armored`) with regional hit-zone multipliers (`TargetHitZone`).
* **`VRRange.Networking`**: `Netcode for GameObjects` LAN session lifecycle (`LANSessionManager`), 32-frame ring-buffer target rewind validation (`LagCompensatedTargetHistory`), networked player proxies (`NetworkPlayerAvatar`), and half-precision 30-second ghost recording (`GhostReplayManager`).
* **`VRRange.UI`**: Zero-allocation `ProfilerRecorder` telemetry HUD (`PerformanceBenchmarkHUD`) and world-space bench/wrist controls (`DiegeticRangeConsole`).
* **`VRRange.Editor`**: Automated NUnit PlayMode regression test suite (`RangeSystemsPlayModeTests`).

### 2. Zero-GC Runtime Performance Design
* **Batched Burst Ballistics (`BallisticsManager`)**: Pre-allocates persistent `NativeArray<BulletData>`, `NativeArray<RaycastCommand>`, and `NativeArray<RaycastHit>` buffers (up to 600 concurrent projectiles). Velocity Verlet integration (`IntegrateBulletsJob`) and swept `RaycastCommand.ScheduleBatch` execute every `FixedUpdate` with **0 B** per-frame managed heap allocations, preventing fast rounds from tunneling through thin cover while resolving wood penetration and metal ricochets.
* **Centralized 300-Target Simulation (`TargetSimulationManager`)**: Pre-warms 300 pooled targets at startup (zero runtime `Instantiate`/`Destroy`) and ticks all 300 inside a single cache-friendly loop with GPU-instanced materials.
* **Compact Ghost Replay (`GhostReplayManager`)**: Stores 30 seconds of 60 Hz pose telemetry (1,800 frames) inside a persistent `NativeArray<CompactReplayFrame>` using `half3`/`half4` quantization (~46 KB total footprint, zero runtime GC).
* **Non-Allocating Telemetry (`PerformanceBenchmarkHUD`)**: Samples `Unity.Profiling.ProfilerRecorder` (`Main Thread` frame time and `GC Allocated In Frame`) and formats strings via a reusable `StringBuilder` at 4 Hz.

---

## Controls (VR & Desktop Editor Simulator)

Full desktop keyboard/mouse fallback bindings are built directly into `VRHandTracker`, `VRHandGrabber`, `XRRigController`, `FirearmController`, `LANSessionManager`, and `GhostReplayManager` so every mechanic can be tested with or without an OpenXR headset:

| Action | VR Controller (OpenXR) | Desktop Editor Fallback |
| :--- | :--- | :--- |
| **Move / Turn** | Left Stick / Right Stick (Snap/Smooth) | `W A S D` / `Q E` |
| **Look / Pitch Hands** | HMD Head Tracking | Hold `Right Mouse Button` + Drag |
| **Grab / Release Right Hand** | Right Grip | `G` (Toggle) |
| **Grab / Foregrip Left Hand** | Left Grip | `H` (Toggle) |
| **Fire Weapon** | Right Trigger | `Left Mouse Button` |
| **Switch Fire Mode (`Semi`/`Burst`/`Auto`)** | Primary Button | `B` |
| **Eject / Insert Magazine** | Secondary Button / Physical Mag Socket | `R` (or touch magazine to mag well) |
| **Rack Slide / Clear Jam** | Physical Slide Grab | `F` |
| **Start LAN Host (127.0.0.1:7777)** | Bench Console `Host LAN` Button | `F1` |
| **Join LAN Client** | Bench Console `Join LAN` Button | `F2` |
| **Simulate Disconnect / Reconnect** | Bench Console `Reconnect` Button | `F3` |
| **Toggle 80 ms Simulated Latency** | — | `F4` |
| **Play / Stop 30s Ghost Replay** | Bench Console `Ghost Replay` Button | `P` |

---

## Setup & Verification Instructions

1. Open the project in **Unity 2022.3.62f2** (or any Unity 2022.3 LTS release).
2. Open **`Assets/_Project/Scenes/ShootingRange.unity`** and press **Play**.
3. **Inspect Live Telemetry**: View the world-space `BenchConsole_Canvas` on the shooting bench (or open **Window > Analysis > Profiler**) to verify steady-state `0 B` frame GC allocations with 300 active targets and live Burst ballistics.
4. **Run Automated PlayMode Tests**: Open **Window > General > Test Runner**, select the **PlayMode** tab, and click **Run All** to execute `VRRange.Editor.Tests.RangeSystemsPlayModeTests`.