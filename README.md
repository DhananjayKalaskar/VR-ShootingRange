# High-Performance VR Shooting Range (Unity 2022.3 LTS)

# High-Performance VR Shooting Range (Unity 2022.3 LTS)

A production-grade VR shooting range simulation built in **Unity 2022.3.62f2 (URP)** featuring physics-driven weapon handling, Burst-compiled zero-GC ballistics, 300 pooled moving targets, 2-player LAN multiplayer with 80 ms server-side lag compensation, a 30-second compact ghost replay system, and automated PlayMode verification tests.

---

## Architecture Diagram

```text
                        +-----------------------+
                        |     VRRange.Core      |
                        | (Shared Config/Types) |
                        +-----------+-----------+
                                    |
          +-------------------------+-------------------------+
          |                         |                         |
          v                         v                         v
+-------------------+     +-------------------+     +-------------------+
|VRRange.Interaction|     |  VRRange.Weapons  |     |  VRRange.Targets  |
| - VRHandTracker   |     | - WeaponDefinition|     | - TargetSimulation|
| - VRHandGrabber   |<----| - FirearmController|    |   Manager (300x)  |
| - IGrabbable      |     | - MagazineItem    |     | - TargetAgent     |
| - XRRigController |     | - BallisticsMgr   |---->| - TargetHitZone   |
+-------------------+     |   (Burst+Raycast) |     |   (IBulletReceiver|
          |               +-------------------+     +-------------------+
          |                         |                         |
          +-------------------------+-------------------------+
                                    |
                                    v
                        +-----------------------+
                        |  VRRange.Networking   |
                        | - LANSessionManager   |
                        | - LagCompensatedTarget|
                        |   History (32-frame)  |
                        | - NetworkPlayerAvatar |
                        | - GhostReplayManager  |
                        +-----------+-----------+
                                    |
                                    v
                        +-----------------------+
                        |      VRRange.UI       |
                        | - PerformanceBenchmark|
                        |   HUD (ProfilerRec)   |
                        | - DiegeticRangeConsole|
                        +-----------------------+
                                    ^
                                    |
                        +-----------------------+
                        |    VRRange.Editor     |
                        | - RangeSystemsPlayMode|
                        |   Tests (NUnit)       |
                        +-----------------------+

---

## Core Architecture & Engineering Highlights

1. Modular Assembly Definition (asmdef) Architecture
All runtime and test code is partitioned into isolated assemblies inside Assets/_Project/Scripts/:

VRRange.Core: Shared configuration primitives and core constants.

VRRange.Interaction: Custom velocity/torque-driven physics hand tracking (VRHandTracker), non-allocating overlap grab detection (VRHandGrabber), IGrabbable contract, and comfort-vignette locomotion (XRRigController).

VRRange.Weapons: Data-driven WeaponDefinition ScriptableObjects, physical firearm simulation (FirearmController), detachable magazines (MagazineItem), surface reaction descriptors (SurfaceMaterial), and Burst-compiled BallisticsManager.

VRRange.Targets: Centralized TargetSimulationManager driving 300 pooled targets across 4 movement archetypes (Strafing, PopUp, ZigZag, Armored) with regional hit-zone multipliers (TargetHitZone).

VRRange.Networking: Netcode for GameObjects LAN session lifecycle (LANSessionManager), 32-frame ring-buffer target rewind validation (LagCompensatedTargetHistory), networked player proxies (NetworkPlayerAvatar), and half-precision 30-second ghost recording (GhostReplayManager).

VRRange.UI: Zero-allocation ProfilerRecorder telemetry HUD (PerformanceBenchmarkHUD) and world-space bench/wrist controls (DiegeticRangeConsole).

VRRange.Editor: Automated NUnit PlayMode regression test suite (RangeSystemsPlayModeTests).

2. Zero-GC Runtime Performance Design
Batched Burst Ballistics (BallisticsManager): Pre-allocates persistent NativeArray<BulletData>, NativeArray<RaycastCommand>, and NativeArray<RaycastHit> buffers (up to 600 concurrent projectiles). Velocity Verlet integration (IntegrateBulletsJob) and swept RaycastCommand.ScheduleBatch execute every FixedUpdate with 0 B per-frame managed heap allocations, preventing fast rounds from tunneling through thin cover while resolving wood penetration and metal ricochets.

Centralized 300-Target Simulation (TargetSimulationManager): Pre-warms 300 pooled targets at startup (zero runtime Instantiate/Destroy) and ticks all 300 inside a single cache-friendly loop with GPU-instanced materials.

Compact Ghost Replay (GhostReplayManager): Stores 30 seconds of 60 Hz pose telemetry (1,800 frames) inside a persistent NativeArray<CompactReplayFrame> using half3/half4 quantization (~46 KB total footprint, zero runtime GC).

Non-Allocating Telemetry (PerformanceBenchmarkHUD): Samples Unity.Profiling.ProfilerRecorder (Main Thread frame time and GC Allocated In Frame) and formats strings via a reusable StringBuilder at 4 Hz.

What Was Implemented vs. What Was Skipped
Implemented
Physics-Driven VR Interaction: Velocity/torque Rigidbody hands with 8-frame averaged throw inertia, OverlapSphereNonAlloc grab detection, primary/secondary two-handed rifle grip stabilization, and comfort vignette locomotion.

Firearm Mechanics: Data-driven Pistol and Rifle (Semi, Burst, Auto), mass- and grip-scaled recoil recovery, physical magazine ejection/insertion, chambered round tracking, slide racking, and random jam clearing.

Zero-GC Burst Ballistics: 600-slot ring buffer, Burst IntegrateBulletsJob, continuous swept RaycastCommand.ScheduleBatch, wood/glass penetration, and metal ricochets.

300 Pooled Moving Targets: 4 target archetypes (Strafing, PopUp, ZigZag, Armored) with Head (2.5x), Torso (1.0x), WeakPoint (3.5x), and ArmorPlate (0.05x) hit zones updated centrally.

2-Player LAN & 30s Ghost Replay: Host/Client LAN over UnityTransport with 80 ms latency simulation, 32-frame server target rewind hit validation, score persistence across disconnects/reconnects, and a 30-second half-precision ghost replay system.

Diegetic UI & Automated Tests: World-space bench console, wrist weapon status HUD, live ProfilerRecorder telemetry, and NUnit PlayMode tests.

Skipped (and Reasons)
Physical HMD In-Headset Recording: Skipped because I do not currently own a physical VR headset. Instead, I built full OpenXR MockRuntime + desktop keyboard/mouse simulation parity so every mechanic can be verified directly in the Unity Editor.

High-Poly Art Assets, Spatial Audio & Decal/VFX Pools: Skipped in favor of clean native/URP primitives and debug ballistic rays to stay focused on core systems engineering, zero-GC memory architecture, networking, and automated verification within the assignment timeframe.

Full Server-Authoritative Physics Replication of Dropped Magazines: Skipped to avoid high bandwidth overhead over LAN; player head/hand transforms, scores, and hit validation are synchronized via Netcode while physical props simulate locally.

Three Hardest Problems & How They Were Solved
Physics Hand & Weapon Instability (Self-Collision Jitter and Spinning)

Problem: Because grabbed weapons are driven by Rigidbody.velocity and angularVelocity rather than transform parenting (so they collide properly with benches and cover), weapon colliders initially fought against the player's own physics hand colliders and attached magazine colliders—causing continuous spinning when grabbed or reloaded.

Solution: Added selective Physics.IgnoreCollision filtering between held weapon colliders and the player rig's colliders while grabbed (restoring collisions on release), disabled the magazine's collider while seated inside the mag well, and tuned linear/angular drag so dropped weapons settle naturally.

Zero-GC Ballistics Without Tunneling Through Thin Cover

Problem: Standard per-bullet MonoBehaviour updates and heap-allocated raycasts either caused GC spikes under rapid fire or allowed high-velocity rounds to tunnel straight through thin wood and glass cover walls.

Solution: Built a centralized BallisticsManager using persistent NativeArray ring buffers and a Burst-compiled IJobParallelFor (IntegrateBulletsJob) paired with RaycastCommand.ScheduleBatch. Each bullet computes its exact displacement vector per physics step and casts a swept ray of that exact length—preventing tunneling while keeping steady-state frame GC allocations at 0 bytes.

Burst / Transport Compatibility & Network Hit Fairness Under Latency

Problem: UnityTransport failed to initialize its native NetworkDriver due to a Burst compiler function-pointer mismatch (1.8.29 vs. 1.8.18), and moving targets on the range caused unfair misses under the 80 ms simulated LAN latency.

Solution: Pinned com.unity.burst to 1.8.18 in manifest.json and cleared Library/BurstCache to stabilize UnityTransport, then implemented LagCompensatedTargetHistory—a 32-frame circular buffer that records target poses and rewinds target bounds to the shooter's timestamp on the server before validating hits.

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

Open the project in Unity 2022.3.62f2 (or any Unity 2022.3 LTS release).

Open Assets/_Project/Scenes/ShootingRange.unity and press Play.

Inspect Live Telemetry: View the world-space BenchConsole_Canvas on the shooting bench (or open Window > Analysis > Profiler) to verify steady-state 0 B frame GC allocations with 300 active targets and live Burst ballistics.

Run Automated PlayMode Tests: Open Window > General > Test Runner, select the PlayMode tab, and click Run All to execute VRRange.Editor.Tests.RangeSystemsPlayModeTests.