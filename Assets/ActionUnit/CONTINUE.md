# Action unit · The Last Ferry — Phase 3 ("The Market")

## Branch & Ownership
- **Branch**: `phase3/action` (branched from `ae7bcf52b12f6ab20122f5d5d2f7e02b6dec8e77`, tree `253f9d375dc55b0330fb7b58e25ebfc0907979ee`)
- **Owned Root**: `Assets/ActionUnit` (exclusive; `Assets/FilmLink.cs`, `Assets/Director`, `Assets/CastUnit`, `Assets/DistrictUnit`, and `ProjectSettings` untouched)
- **Production Prefab**: `Assets/ActionUnit/Resources/Film/Action.prefab` (existing GUID preserved; serialized budgets preserved: `parkedBudget = 16`, `trafficBudget = 10`, `civilianBudget = 24`)
- **Local Verification Harness (gitignored)**: `Assets/LocalTest/Editor/Phase3AcceptanceTests.cs`
- **Evidence (gitignored)**: `Logs/Phase3/` (`Baseline/`, `Pass1/`, `Pass2_720p/`, `Pass2_1080p/`, `Pass2_Save/`, `Acceptance/`)

## Controls
- **Movement**: `WASD` move, `Shift` sprint, `Left Ctrl` crouch (auto-stays crouched under low beams), `Space` jump/vault, `Mouse` look.
- **Interaction**: `E` open passenger door, pick up supplies/Workshop Key, talk to the Market Witness, unlock the market service gate (with Workshop Key), hold 1 s at `VanDoor` to free Hesham, enter/exit stopped vehicles. `X` stows payroll case.
- **Firearms**: `Left Mouse` fire, `Right Mouse` aim, `R` reload, `1–3` select `Nile 9` / `Kite C` / `Port 12` (suppressed while holding `Tab`).
- **Tools**: `Q` draws and cycles `Torch → Radio → Bandage → Crowbar` in exact order; `F` uses active tool; `G` stows and returns to firearm.
- **Binoculars**: `K` toggles 2006 twin-lens binoculars on foot (`Right Mouse` or `F` toggles `2.8x` / `4.8x` zoom; `K` or `G` stows with smooth FOV restoration; auto-exits on vehicle entry, damage, handset open, pause, or stage change). Does not interfere with `M` (map), `L` (map focus), or `P` (handset).
- **Crew Commands (Held `Tab`)**: Hold `Tab` after exiting the opening sedan to show available crew commands (`1` Hesham Wait, `2` Hesham Follow, `3` Gomaa Call Pickup at curb bay, `4` Hesham Board nearest usable car). Never drags Seif or Gomaa out of the opening prematurely and never spawns duplicate leads.
- **Driving**: `W/S` throttle/brake/reverse, `A/D` steer, `Space` handbrake, `H` headlights, `B` wipers, `V` toggle cabin / exterior chase camera (`DriverViewCabin` / `DriverViewExternal`).

## Phase 3 Systems Added / Upgraded
1. **One Market Morning, Many Small Events (`MarketEvents.cs`, `StreetLife.cs`)**:
   - Deterministic scheduler (`marketSeed = 517`) with tiered sensing (`< 45 m` full rate, `45–95 m` ~10 Hz, `> 95 m` ~4 Hz) and per-frame expensive decision cap (`4/frame`).
   - **6+ distinct street routines with visible hand props**: two Porters unloading & pushing the swept-volume-checked wooden `DeliveryTrolley` (`UnloadStart → UnloadEnd`), Market Vendor carrying produce crates, 3-person Bread Queue facing the bakery/stall (never a blank wall) advancing as warm bread trays are served, Mechanic inspecting an engine with steel wrench, Hurrying Commuter with canvas satchel, Elder Resident with walking cane watching the road, plus the Unwelcome Witness holding a ledger.
   - **First Market Delivery sequence**: Delivery pickup arrives at `UnloadStart`, porters unload crates, impatient waiting driver honks, trolley crosses along swept-volume-checked path (pausing cleanly for Ziad/cars), porter waves, and the lane clears.
   - **Unwelcome Witness**: 2 contextual responses (quiet vs. armed/alarmed), accessible captions, `6 s` finite cooldown, publishes `FilmLink.Send("MarketMet", pos)` **once**.
   - **Workshop Key & Service Gate**: Visually discoverable brass key on wooden tag at `FuseBox` opens `GateLeaf` / `Pry_MarketAlleyDoor` quietly (`+90°` local Y, blocking collider disabled, zero alarm); Crowbar (`F`) pries it open noisily. Both publish `FilmLink.Send("MarketGateOpen", pos)` **once**. Locked gate without key explains why (`Locked gate — find Workshop Key or pry with Crowbar [Q]`).
   - **Radio Diversion**: Throwing a radio near the market lookout/witness lures them away without triggering global Alarm and publishes `FilmLink.Send("MarketDistracted", pos)` **once**.

2. **Localized Police & Witness AI (`PoliceAI.cs`, `Mission.cs`, `StreetLife.cs`)**:
   - 5-state awareness (`Calm → Suspicious → Investigating → Pursuit → Searching → Calm`) weighted by raised weapon, crouch, distance, view cone, occlusion, sprinting footsteps, radio noise, and visible downed allies.
   - Credible witnesses panic, flee away from fast traffic, or run to report to the nearest patrol within `34 m` (interruptible). Unobserved actions do not turn the neighborhood hostile.
   - Confirmed alert publishes `FilmLink.Send("PursuitStarted", pos)` + preserves `FilmLink.Alarm`, dispatches finite backup (max 2) from hidden legal entries strictly to `lastKnownPlayerPos` (no magic player tracking), searches around last seen spot with blocked-officer fallback & clue expiry, and returns to `Calm` publishing `FilmLink.Send("PursuitLost", pos)`.

3. **Equipment Feel, Binoculars & Handset Agreement (`FieldKit.cs`, `Equipment.cs`, `Effects.cs`, `ActionRig.cs`)**:
   - Procedural hand-painted micro-wear textures (`GetWeatheredMat`) and real cylindrical/beveled props: cylindrical olive flashlight with sliding red switch, ochre pocket radio with open 4-bar bezel / animated thumb dial / cloth strap / aerial, cylindrical gauze bandage roll with animated unroll tail, forged gooseneck crowbar with taped grip, cylindrical firearm barrels, and twin-barrel binoculars with masked lens overlay.
   - Fixed 720p HUD text clipping (`fontSize = 13` help line) and removed crosshair clutter during tools, optics, handset, and driving.
   - **Handset Agreement**: listens to `HandsetOpen` and `HandsetClosed`, suppresses visible equipment/combat/competing interactions while keeping walking and world awareness active, mirrors `PhoneGripL`/`PhoneGripR` into `TargetL`/`TargetR` if registered, and restores equipment cleanly on close/exit without double-consuming items.

4. **Crew Commands, `CallPickup` & Vehicles (`CrewAndPickup.cs`, `Fleet.cs`, `DriverView.cs`)**:
   - Responds to `FilmLink.Send("CallPickup", pos)` or held `Tab → [3]`: selects reachable `MarketLife/PickupStop` or nearest clear bay, drives a waiting getaway sedan in obeying obstacles, tries an alternate bay if blocked, and publishes `FilmLink.Send("PickupReady", pos)` **only once stopped and usable**.
   - Distinct mass, braking, and turning feel across Sedan, Taxi, Pickup, Van, and Coach; sub-stepped collision preventing gate tunneling; cabin door audio low-pass attenuation (`1650 Hz` inside cabin).

## Cross-Branch Integration & Read-Only Notes for Online
- **Optional District `MarketLife` anchor**: Reads direct children `BreadQueue`, `UnloadStart`, `UnloadEnd`, `Witness`, `Lookout`, `FuseBox`, `GateLeaf`, `GateUse`, `PickupStop`, `RoofWatch`, `StairDoor` with full walkable fallbacks when absent. Rotates `GateLeaf` by exact `+90°` local Y relative to closed orientation.
- **Published `FilmLink.Send` story beats (exact case)**: `MarketMet`, `MarketDistracted`, `MarketGateOpen`, `PickupReady`, `PursuitStarted`, `PursuitLost` (plus existing `ExitCar`, `VehicleEnter`, `VehicleExit`, `DriverViewExternal`, `DriverViewCabin`, `ToolTorch`, `ToolRadio`, `ToolBandage`, `ToolCrowbar`, `ToolUse`, `ToolStowed`, `Shot`, `Noise`, `CaseTaken`, `Rescue`, `Alarm`, `PlayerDown`, `FerryReached`).
- **Consumed `FilmLink.Send` signals**: `CallPickup`, `HandsetOpen`, `HandsetClosed`, `CheckpointRestore`, `Alarm`, `Noise`, `Shot`.
- **Read-only notes for `Online` (`NetworkUnit`)**:
  - Solo executable critical path (`Film/Action` and `Builds/Review/Ferry.exe`) has **zero** voice or network dependencies.
  - Useful existing read-only hooks/anchors for future co-op observation without editing `ActionUnit`: `ActionRig.Controls` (`IControls` interface for local input injection/blocking), `FilmLink.Find("Player")`, `FilmLink.Find("EscortTarget")`, `FilmLink.Find("HandsRoot")` (`TargetL`/`TargetR`), `FilmLink.Find("DriverPose")`, `ActionRig.Health`, `ActionRig.Seated`, `ActionRig.CompanionAboard`, `ActionRig.HasWorkshopKey`, `ActionRig.PursuitActive`, and the `FilmLink.Signal` stream above.

## Hardware Measurements & Verification Evidence
- **Hardware**: NVIDIA GeForce GTX 1660 SUPER (6 GB), AMD Ryzen 5 3600 6-Core (12 threads), Windows x64, Unity `6000.7.1f1`, URP `17.7.0`, D3D11.
- **Real Standalone Windows Player (`Builds/Review/Ferry.exe -ferryCheck`, VSync 60 Hz)**:

| Run / Area | Resolution | p50 ms | p95 ms | Max ms | Draws | Memory | Result |
| --- | --- | ---: | ---: | ---: | ---: | ---: | --- |
| Baseline Crossing | 1280×720 | 16.67 | 17.11 | 25.44 | 8564 | 424 MB | PASS |
| Baseline Market | 1280×720 | 16.67 | 17.09 | 161.99 | 3412 | 425 MB | PASS |
| Phase 3 Pass 2 Crossing | 1280×720 | 16.67 | 17.09 | 17.56 | 7908 | 421 MB | PASS |
| Phase 3 Pass 2 Market | 1280×720 | 16.67 | 17.22 | 162.97* | 3581 | 422 MB | PASS |
| Phase 3 Pass 2 Mill / Ferry / Customs | 1280×720 | 16.67 | 17.09–17.25 | 17.15–25.45 | 236–3007 | 422–424 MB | PASS |
| **Phase 3 Pass 2 Crossing** | **1920×1080** | **16.67** | **17.15** | **17.20** | **8631** | **423 MB** | **PASS** |
| **Phase 3 Pass 2 Market** | **1920×1080** | **16.67** | **17.12** | **17.19** | **3469** | **424 MB** | **PASS** |
| **Phase 3 Pass 2 Mill** | **1920×1080** | **16.67** | **17.13** | **24.07** | **2994** | **424 MB** | **PASS** |
| **Phase 3 Pass 2 Ferry** | **1920×1080** | **16.67** | **17.13** | **17.35** | **236** | **424 MB** | **PASS** |
| **Phase 3 Pass 2 Customs** | **1920×1080** | **16.67** | **17.12** | **17.20** | **2081** | **425 MB** | **PASS** |

*\*Note: Single first-visit shader/collider warm spike at 720p Market; steady-state 1080p Market max was `17.19 ms` (solid 60 FPS). `cpuFrameTime`/`gpuFrameTime` and `GC Allocated In Frame` returned `0.00`/`-1` in non-development release `FerryBuild.Verify` (`FERRY_QA`), recorded transparently as unavailable in that build profile.*

- **Two-Process Save Persistence (`Builds/Review/Ferry.exe -saveCheck` → `-continueCheck`)**: `PASS saved` → `PASS saved across process` → `PASS continue flags` → `PASS continue complete`.
- **Dual-Seed 5-Minute Continuous Market Acceptance (`Logs/Phase3/Acceptance/phase3_acceptance_report.md`)**:
  - Seed `517` (300 s, 6,000 steps): 35 active people, 10 queued jobs, **42 completed routines**, 0 blocked, 0 collisions, 0 despawns, avg step `0.154 ms`.
  - Seed `804` (300 s, 6,000 steps): 35 active people, 10 queued jobs, **47 completed routines**, 0 blocked, 0 collisions, 0 despawns, avg step `0.120 ms`.
  - Feature contracts verified via scripted `IControls` & `FilmLink` signals: `MarketMet` (once), Binoculars `K` + `4.8x` zoom + exact `70.0°` FOV restoration, `HandsetOpen`/`HandsetClosed`, `MarketDistracted` (unobserved, `Alarm = False`), Workshop Key + quiet `MarketGateOpen`, `CallPickup` → `PickupReady`, `PursuitStarted` → `PursuitLost`, held `Tab` Hesham `Wait`/`Follow`, and solo Voice/Network absence.
- **Honest scope / post-merge checks remaining**:
  - Live interactive human mouse/keyboard playtest with Agent 01's final Phase 3 physical phone (`P` prop + `PhoneGripL`/`R`), Agent 03's final `MarketLife` District anchor group (`GateLeaf` hinge mesh, `RoofWatch`, `BreadQueue`), and Agent 05's Phase 3 Cast hand poses remains a post-merge integration check.
