# Action unit · Phase 4 ("The City Never Sleeps")

> **Realism pass (`phase4/realism`).** Models, textures, guns, shots and people were redone. What changed, every source and how to rebuild: `ArtSource/REALISM.md`.

## Branch, Ownership & Architecture
- **Branch**: `phase4/action` (branched from `main` `3f522151a651dcea6f338a36ff44dd4993ed6f91`)
- **Owned Root**: `Assets/ActionUnit` (exclusive; `Assets/FilmLink.cs`, `Assets/Phase4Contract.cs`, `Assets/Director`, `Assets/CastUnit`, `Assets/DistrictUnit`, `Assets/Settings`, `Packages`, and `ProjectSettings` untouched)
- **Production Prefab**: `Assets/ActionUnit/Resources/Film/Action.prefab` (existing GUID preserved; `ActionRig` implements `Harameya.P4.IUnit` with `Layer.Action`)
- **Local Verification Harness (gitignored)**: `Assets/LocalTest/Editor/Phase4ActionVerifier.cs`
- **Evidence (gitignored)**: `Logs/Phase4/` (`phase4_verifier_report.txt`, `Captures/*.png`, `Player720/`, `Player1080/`, `PlayerPass2/`, `PlayerSave/`)

## Authoritative `Harameya.P4.IUnit` & State Ownership (`ActionUnitP4.cs`, `PlayerSlotContext.cs`)
- **Interface**: `ActionRig : MonoBehaviour, Harameya.P4.IUnit` (`Layer => Layer.Action`).
- **Dual Mode**:
  - **Attached Campaign Mode (`Attach(IRoom)`)**: `Update()` captures local player controls via `CaptureAttachedInput()` and submits `Command` structs to `IRoom.Submit`; `Step(int tick)` runs deterministic `30 Hz` simulation (`Rules.Rate`), publishes authoritative `State` structs, and emits `Cue` transitions once on committed changes.
  - **Guest Mode (`Context.Mode == Mode.Guest`)**: Strictly non-authoritative — `Apply(State)` and `Observe(Cue)` drive smooth interpolation and local audio/VFX presentation only; `Step(tick)` never publishes authoritative state or mutates host gameplay state.
  - **Legacy Solo Mode (`FilmLink.SetStage(Phase.Play)`)**: Preserved 100% intact with injectable `IControls` (`ActionRig.Controls`), 60-second opening, rescue/payroll/ferry loop, checkpoints, and `FerryBuild.Verify` compatibility.
- **Per-Slot Isolation (`PlayerContext`)**:
  - Stable player slots `100..106` (`Variant 0..6`: Ziad, Seif, Gomaa, Hesham, Essmat, Fathallah, Wageeh) each own independent position, velocity, yaw/pitch, lean, health, stamina, vehicle/seat occupancy, weapon rounds/reserve/ownership, tools, key/payroll/evidence flags, revive progress, and command rate-limit state. Zero shared singleton gun/health/seat state.
  - **Captive Hesham (`Variant == 3` in `Job.LastFerry`)**: Automatically placed inside `PrisonVan` (`IdVan = 1002`, `SeatSlot = 2`) before rescue; `Verb.Use` knocks on the van glass (`Verb.Noise`) without spawning a duplicate captive NPC.
  - **Host Validation**: Rejects wrong `Epoch`, stale/replayed `Sequence`, non-finite floats (`NaN`/`Infinity`), out-of-range axes, unowned weapons, firing/reload/seat/use cooldown violations, and simultaneous driver claims (first claimant gets `Seat 0`, second gets first open passenger seat `1..3`). `EvictDisconnectedSlot(int actorId)` frees vehicle seats and drops carried payroll cleanly.
  - **Unknown-Adapter / Director-Verb Behavior**: Ignores Director verbs (`Vote`, `Ready`, `Start`, `Skip`, `Call`, `Interact`) and `Inspect` targeting `4100..4199`. Never writes or allocates IDs in Director's `4100..4199` range. Missing optional District/Cast anchors degrade safely to local baseline fallbacks.

## Stable IDs, Variants & Events
| Range / Key | Entity / Meaning |
| --- | --- |
| `100..106` | Player slots (`Variant 0..6`: Ziad, Seif, Gomaa, Hesham, Essmat, Fathallah, Wageeh). Public `Flags`: `Active=1, Down=2, Seated=4, Carrying=8, Armed=16, Talking=32, Sprinting=64, Crouched=128`; bits `8..15` encode equipment `0..8` (`0` unarmed, `1` pistol, `2` long gun, `3` torch, `4` radio, `5` bandage, `6` crowbar, `7` binoculars, `8` handset). |
| `1000..1999` | Vehicles (`1000` Hero/Getaway, `1001` Gomaa Pickup, `1002` Prison Van, `1003+` street/parked fleet). `Variant`: `0` Sedan, `1` Cairo Taxi, `2` Pickup, `3` Microbus/Van, `4` Police Car. |
| `2000..2999` | Police Officers (`Variant` = `AlertState 0..5`). |
| `3000..3999` | Civilians (`Variant` = `RoutineKind`: Porters, Vendor, Bread Queue, Mechanic, Commuter, Elder, Witness, Kiosk Woman, Reporter). |
| `4000..4099` | Action Props (`4000` Payroll Case, `4001` Workshop Key, `4002` Service Gate, `4003` Photo Evidence, `4004` Ferry Release). `4100..4199` strictly untouched. |
| `5000..5005` | Consumed District Event states (`5002` Blackout scales guard sight `0.55x` when torch off; `5003` Wedding yields nearby traffic; `5004` Checkpoint). |
| **Action `Cue` Verbs** | `Alarm` (`Option 0..5` police stage), `Noise`, `Damage`, `Down`, `Revive`, `Rescue`, `Payroll`, `Drop`, `Board`, `Exit`, `Gate` (`Option 1`), `Pickup` (`Option 1` en route, `2` ready, `3` blocked), `Inspect` (`4003` evidence). |
| **Legacy `FilmLink.Send`** | Preserved: `MarketMet`, `MarketDistracted`, `MarketGateOpen`, `PickupReady`, `PursuitStarted`, `PursuitLost`, `EvidenceCaptured`, `ToolTorch/Radio/Bandage/Crowbar/Cutters/Smoke/Camera/Recorder`, `ToolUse`, `ToolStowed`, `DriverViewExternal/Cabin`, `ExitCar`, `VehicleEnter/Exit`, `Shot`, `Noise`, `CaseTaken`, `Rescue`, `Alarm`, `PlayerDown`, `FerryReached`. |

## Hand, Foot, Seat, Door & Ladder Target Offsets (for Cast Integration)
- **`HandsRoot/TargetL` & `HandsRoot/TargetR`**: Continuously updated in world space every frame:
  - Firearms (`Nile 9`, `Kite C`, `Port 12`): `TargetR` at grip `(0, -0.068, -0.067)`; `TargetL` at support `(-0.025, -0.045 - dip*0.09, gun==0 ? -0.01 : 0.16)` or on `Payroll` (`(-0.29, -0.28, 0.43)`) when carrying.
  - Tools (`Q` / `T` / `4..7`): `TargetR` at prop `(tool==1 ? 0.060 : 0.010, -0.032, -0.026)`; `TargetL` at `(-0.078, -0.032 + stroke*0.055, tool==0 ? 0.058 : 0)`.
  - Binoculars (`K`): `TargetL/R` at `(±0.062, -0.018, -0.010)` during blend.
  - Handset (`HandsetOpen`): mirrors `PhoneGripL` / `PhoneGripR` directly into `TargetL` / `TargetR` while suppressing visible equipment & combat.
  - Driving: grips `Steering` wheel `±0.14 m` along `wheel.right` when seated.
- **Additional Registered Targets**: `FootTargetL` (`x=-0.14`), `FootTargetR` (`x=+0.14`) animated along `stride`, `SeatTarget` (driver seat world pose), `DoorTarget` (`GateUse` + `GateLeaf` rotation), `LadderTarget` (`StairDoor`).
- **Look-Down Body**: Mirrors `Player` pose to `FilmLink.Find("Ziad")` on foot and sets head/hair/face/eye renderers to `ShadowCastingMode.ShadowsOnly` so torso/legs remain visible without clipping or losing head shadows.

## Controls & Complete 10-Tool Suite
- **Movement**: `WASD` move, `Shift` sprint (stamina-backed), `Left Ctrl` crouch, `Space` jump / low vault, `Z` / `C` lean left/right (`SphereCast` obstructed, strictly level at rest, zero roll under `reducedMotion`), `Mouse` look. Injury (`Health < 30`) reduces walk/sprint speed to `0.72x`.
- **Firearms**: `1–3` (`Nile 9`, `Kite C`, `Port 12` with upgraded slides/sights/trigger guards/shells), `LMB` fire, `RMB` aim, `R` reload (safely cancelable via tool/stow). Six impact surfaces (`Metal` + ricochet, `Glass` with bounded 48-shard breakable pane pool, `Brick`, `Wood`, `Vehicle` integrity damage, `Water` spray).
- **All 10 Usable Tools**:
  1. `Q` #1 **Torch** (`F` toggle beam + sliding switch; illuminates in blackout).
  2. `Q` #2 **Radio** (`F` toss AM/FM lure; triggers `MarketDistracted` & officer investigation).
  3. `Q` #3 **Bandage** (`F` heal +46 HP).
  4. `Q` #4 **Crowbar** (`F` loud forced pry on service gate, 26 m noise, `MarketGateOpen`).
  5. `4` / `T` **Bolt Cutters** (`F` quiet mechanical snip on service gate padlock, 9 m noise, `MarketGateOpen`).
  6. `5` / `T` **Smoke Canister** (`F` throws bounded pooled translucent smoke cloud blocking police LOS for 11 s & disorienting officers inside).
  7. `6` / `T` **2006 35mm Camera** (`F` photographs Prison Van, Witness, or Delivery to log Evidence `4003`).
  8. `7` / `T` **Cassette Recorder** (`F` places 12 s delayed voice lure on the street).
  9. `K` **Binoculars** (`RMB`/`F` `2.8x`/`4.8x` zoom, masked twin lenses, stable FOV restore, zero magic tracking).
  10. `E` **Workshop Key (`4001`)** (discovered at `FuseBox`, silently unlocks `GateLeaf` with zero alarm).
- **Other Interactions**: `E` interact / enter-exit vehicle / disarm isolated officer in smoke or out of pursuit (nonlethal surrender), `I` contextual physical inspection, `X` drop readable payroll case at feet (passable to teammates), `Hold Tab` crew commands (`1` Wait, `2` Follow, `3` Call Pickup, `4` Board).
- **Driving**: `W/S`, `A/D`, `Space` handbrake, `V` toggle cabin/exterior chase (**preserves exact world look yaw/pitch**), `H` headlights, `B` wipers, `F` horn, `R` cabin radio, `T` police siren (on Police Car variant; yields surrounding traffic!). Rebuilt period Cairo Taxi, Getaway Sedan, Microbus/Van, and Police Car with 4 cloth seats, rearview mirror, cabin radio, door thickness, and suspension pitch/roll.

## 5-Stage Police AI & Living City (`PoliceAI.cs`, `MarketEvents.cs`, `Roads.cs`)
- **5-Stage Escalation (`Alarm` Option `0..5`)**: `0 Calm → 1 Suspicion → 2 Identification → 3 Pursuit → 4 Search → 5 Lockdown` with transition logging (`PursuitTransitionLog`), sightline loss around corners & smoke, radio/speeding-vehicle investigation, blackout vision reduction, nonlethal surrender, and full cooldown return to `Calm`.
- **Coarse Opt-In Voice Hearing**: `ReportVoiceActivity(actorSlot, worldPos, level01, optIn)` strictly ignores `!optIn` and never inspects or stores speech content.
- **City Population**: Woman running a corner tea kiosk (`KioskWoman` + wooden counter/samovar), local `Reporter` with press camera/notebook, 2 Porters + swept-volume `DeliveryTrolley`, Unwelcome Witness, 3-person Bread Queue, Crate Vendor, Mechanic, Commuter, and Elder Resident. Automatically instantiates `05-Cast`'s `Resources.Load("Film/People/Vendor|Reporter|Mechanic|Driver|Dispatcher|Resident")` archetypes when merged (falling back cleanly to `CivilianModel` standalone); resolves optional `Phase4Sites` markers (`Wedding`, `Checkpoint`, `TaxiBay`, `Workshop`, `Freight417`, `FerryQueue`, `ApartmentExit`) with baseline fallbacks; traffic yields for delivery unloading, blocking microbus (`5001`), wedding procession (`5003`), police checkpoint (`5004`), and active police sirens.

## Verification, Measurements & Reproduction Commands
- **Hardware**: NVIDIA GeForce GTX 1660 SUPER (6 GB), AMD Ryzen 5 3600 6-Core, Windows x64, Unity `6000.7.1f1`, URP `17.7.0`, D3D11.
- **Phase 4 Verifier (`Phase4ActionVerifier.RunAll`)**: **19/19 PASS (`Failures=0`)** covering `IUnit`, 2-player room, Host sequence/NaN/Director-verb validation, per-slot weapon isolation, simultaneous driver claim (`100→Seat 0`, `101→Seat 1`), disconnect eviction, revive, payroll drop, Guest non-authority isolation, **7-slot stress** (`70` published states, `AvgTick = 0.25 ms`, `MaxTick = 3.36 ms`, `DirectorPropLeak = False`), repeated `Attach`/`Detach`, **30/60/120 fps movement consistency** (`d30=5.598 m`, `d60=5.661 m`, `d120=5.650 m`, `maxDelta=0.063 m`), 6 impact surfaces + breakable glass, Bolt Cutters/Smoke/Camera/Recorder/Key/Binoculars, 5-stage police + opt-in voice + surrender, rebuilt vehicle fleet (`1` Police Car, `8` Taxis, `6` Vans/Coaches, `26` enhanced), and city routines (`33` active people including Kiosk Woman & Reporter).
- **Standalone Windows Player (`Builds/Review/Ferry.exe`, VSync 60 Hz)**:
  - **720p (`-ferryCheck -kit -driveWalk -trip -survey`)**: `RC=0` (`p50=16.67 ms`, `p95=17.08–18.97 ms`, `515–520 MB`; first-visit warm spikes on Crossing/Ferry only, Customs `max=17.19 ms`).
  - **1080p (`-ferryCheck -survey`)**: `RC=0` — **Crossing** `p50=16.67 ms p95=17.12 ms max=17.48 ms (520 MB)`, **Market** `p50=16.67 ms p95=17.11 ms max=17.26 ms (519 MB)`, **Mill** `p50=16.67 ms p95=17.14 ms max=17.30 ms (520 MB)`, **Ferry** `p50=16.67 ms p95=17.12 ms max=17.18 ms (520 MB)`, **Customs** `p50=16.67 ms p95=17.16 ms max=17.24 ms (520 MB)`.
  - **2-Process Save Persistence (`-ferryCheck -saveCheck` → `-continueCheck`)**: `PASS saved` → `PASS continue complete` (`RC=0` both launches).
  - *Unavailable metrics note*: `cpuFrameTime`/`gpuFrameTime` and `GC Allocated In Frame` report `0.00`/`-1` in non-development release `FerryBuild.Verify` (`FERRY_QA`), recorded honestly as unavailable in that build profile.

### Reproduction Commands
```powershell
# 1. Build standalone Windows player
& "X:\Unity\CLI\bin\unity.exe" run "<worktree>" -e "X:/Unity/Editors/6000.7.1f1/Editor/Unity.exe" --no-tail --log-file "<log>" -- -executeMethod Harameya.Film.Editor.FerryBuild.Verify

# 2. Run 720p & 1080p standalone player checks
Builds\Review\Ferry.exe -ferryCheck -kit -driveWalk -trip -survey -force-d3d11 -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile "<log720>"
Builds\Review\Ferry.exe -ferryCheck -survey -force-d3d11 -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile "<log1080>"

# 3. Run 2-process persistence check
Builds\Review\Ferry.exe -ferryCheck -saveCheck -force-d3d11 -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile "<save1>"
Builds\Review\Ferry.exe -ferryCheck -continueCheck -force-d3d11 -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile "<cont2>"
```

## Integration Order, Risks & Honest Limitations
- **Integration Order**: Merge `phase4/district` (provides `Phase4Sites`, `Phase4Flat`, and `Glass_`/`Window_` breakable panes) and `phase4/cast` (provides `Film/People/*` variants and full-body look-down rigs) alongside `phase4/director` (`IRoom` offline adapter & `ICampaign` driver) and `phase4/online` (`IRoom` network transport); `phase4/action` has zero compile dependencies on peer branches and activates optional anchors automatically on merge.
- **Simulated / Post-Merge Checks Remaining**:
  - Multi-slot co-op authority, guest interpolation, simultaneous driver claim, and 7-slot stress were verified via a local `IRoom` test fixture (`Phase4ActionVerifier`) without `NetworkUnit`; live two-process networked play with real packet latency requires post-merge testing with `phase4/online` + `phase4/director`.
  - Breakable glass pane shattering was verified against a spawned `Glass_WindowPane` collider in `Phase4ActionVerifier`; once `phase4/district` adds named `Glass_*`/`Window_*` panes in the world, they will shatter automatically using the same bounded 48-shard pool.
  - Real human mouse/keyboard feel pass across all 4 chapters (`Apartment`, `LastFerry`, `WrongNumber`, `SecondManifest`) and full-body Cast rig look-down alignment remain post-merge integration checks.
