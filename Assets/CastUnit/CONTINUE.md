# CastUnit — Continuation & Integration Guide (Agent 02 · `phase2/cast`)

## Delivery Paths & Ownership
- **Branch**: `phase2/cast` (branched from integrated baseline `6b8a34734f2e3edc607095175fad99fa9a4e6123`)
- **Production Prefab (active root)**: `Assets/CastUnit/Resources/Film/Cast.prefab` (existing GUID preserved!)
- **Owned Module Root**: `Assets/CastUnit` (+ `Assets/CastUnit.meta`)
- **Namespace**: `Harameya.Cast` (runtime), `Harameya.Cast.Editor` (GUID-safe asset builder) — default `Assembly-CSharp`, zero global classes, zero compile-time dependencies on other modules.
- **Verification Harness (gitignored)**: `Assets/LocalTest/Editor/CastPhase2Verifier.cs`
- **Phase 2 Visual Proofs & Report (gitignored)**: `Logs/Phase2/`
  - `01_Shader_BeforeAfter_Lighting.png` (flat vs. Phase 2 skin wrap + thin-ear transmission + cloth normal + cool night street + dim warm cabin)
  - `02_Seven_Team_Lineup.png` (all 7 real team actors standing full-body lineup)
  - `03_Lead_Closeups_StressAngles.png` (Ziad, Seif, Gomaa, Hesham: Front Neutral / 3/4 Arabic Speaking / Profile Neck-Collar Stress)
  - `04_RealIntro_Timecoded.png` (12 timecoded frames inside real `Assets/Director/LastFerry.unity` + real `District.prefab` from `3.0s` to `60.0s`)
  - `05_RealFinale_BothOutcomes.png` (real `FerryDeck` wide, `CaseTaken=true` grounded crate slam, `CaseTaken=false` empty palms, Hesham Line 07, Gomaa close-up, `12.84s` macro `FinaleTape` STOP press)
  - `06_FP_Hands_Weapons_And_Tools.png` (Ziad FP hands: Action Pistol, Carbine, Steering, DoorLatch, `ToolTorch`, `ToolRadio`, `ToolBandage`, `ToolCrowbar`)
  - `07_SixCivilians_And_Guards.png` (6 distinct modular 2006 Egyptian civilian archetypes + Alert/Down Guards)
  - `08_DriverExternal_And_HeshamEscort.png` (3P seated Ziad in `DriverViewExternal` inside `HeroCar` + freed Hesham stepping out of `PrisonVan`)
  - `phase2_report.md` (14/14 FilmLink anchors, Run A vs. Run B determinism table, state-transition checks, 1080p GTX 1660 SUPER benchmark)

## Phase 2 Upgrades ("El Marsa Wakes Up")
1. **7 Scanned Team Actors Protected & Refined (WSHD v2)**:
   - The team’s source busts were generated with Meshy 6 Lite. See [credits and license](../../CREDITS.md). The original GLBs and photos are unnecessary for the Unity build; derived binary head data lives in `Assets/CastUnit/Data/Heads/*.wshd.bytes` (zero edits to source archives, zero external uploads).
   - Upgraded to **WSHD v2**: 4-channel RGBA vertex color with `A = earMask` for subtle thin-ear light transmission + 11 anatomically restrained BlendShapes (`JawOpen`, `MouthWide`, `MouthPucker`, `MouthFrown`, `BrowUp`, `BrowFurrow`, `BlinkL`, `BlinkR`, `Squint`, `Shout`, `LipPress`) baked at `1.0x` scale (eliminating the Phase 1 `1.45x` over-stretched mouth tunnel).
   - Improved Ziad's face/glasses vertex density and eye clarity, lifted crushed eye-socket shadows on Hesham, and added a continuous skin-colored anatomical neck column in `CastBodyMeshBuilder` while preserving Director's `CollarInsert`/`NeckInsert` integration bridge.
   - **GUID Safety**: `CastPrefabBuilder.SaveMeshAssetInPlace` updates existing Mesh assets in-place via `Mesh.Clear(false)` + explicit buffer copy (and updates `CastNpc.controller` in-place), preserving 100% of existing `.meta` GUIDs.

2. **Layered Acting & Hand-Authored `Dialogue.tsv` Arabic Lip-Sync**:
   - `CastFacialPerformance.EvaluateDialogueAt` separates emotional layer, hand-authored Egyptian Arabic phoneme timing tracks (bilabial closures on م/ب/ف, open/rounded vowels, silence pauses — zero continuous sine-wave jaw oscillation), and asymmetric non-synchronized blinks for all 6 lead lines:
     - `Intro02_Seif_CaseInSecond` (18–21s)
     - `Intro03_Gomaa_AndTheFirst` (22–25s)
     - `Intro04_Ziad_ThatsHesham` (44–46s)
     - `Intro05_Seif_HereForMoney` (48–51s)
     - `Intro06_Gomaa_ZiadGetOut` (56–58s)
     - `Finale07_Hesham_KnowThatVoice` (Finale 7–10s)
   - Distinct physical acting per lead: Ziad's delayed breath hold & eye-lead turns; Seif's watch check held cleanly inside Director's 18–22s shot & defensive posture; Gomaa's composed mirror glances & single urgent shout; Hesham's shallow breathing, two-pass fog wipe (36.3–38.6s), and 3 controlled knocks (39.0, 39.8, 40.6s) clearing his eyes with elbows tucked low.

3. **2006 Clothing Anatomy & Upgraded `Harameya/CastCharacterLit` Shader**:
   - Rebuilt torso & shoulder domes in `CastBodyMeshBuilder` (eliminating Phase 1 pointy shoulder horns), turned-down collars, front zipper/lapel/pocket flaps, elbow creases, naturally curved 5-finger sculpted hands, fuller trouser legs with ankle breaks, and grounded outsoles at `y = 0.000`.
   - Upgraded `CastCharacterLit.shader` with tangent-space cloth/denim/skin normal maps (`Tex_Cloth_Normal`, `Tex_Denim_Normal`, `Tex_Skin_Normal`), wear smoothness map (`Tex_Cloth_Smoothness`), rain dampness, restrained skin wrap diffuse, and thin-ear transmission driven strictly by real URP scene lights (`GetMainLight` + `GetAdditionalLights`) — removing the Phase 1 camera-glued passing-lamp specular.

4. **Real `LastFerry.unity` Physical Contact Fixes**:
   - Preserved `[DefaultExecutionOrder(100)]`, `HandcuffBridge.cs`, `FinaleTape`, cassette reel pivots, and hardened `OpenRearWindow()` so it skips cutting if District already pre-cut `Steel_RearPanel`.
   - Flashback `12.62s`: rounded captor hand with explicit `IndexTip` anchor lands dead-center on `FlashbackTape.StopButton`.
   - Intro `55–60s`: respects Director hiding `Ziad.HeadRenderer` at `t >= 55s`; Ziad's right hand reaches District `DoorFR` interior latch (`56.5–60s`).
   - Finale `5–7s`: added solid wooden deck cargo crate (`FinaleCaseCrate`, height `0.74 m`) so Seif's yellow `PayrollCase_Steel` slams solidly onto a real surface when `CaseTaken == true` (zero floating), or Seif presents empty upturned palms when `CaseTaken == false`.
   - Finale `12.84s`: positioned Gomaa within arm's reach with deliberate forward torso lean so his extended right index fingertip visibly touches and depresses `FinaleTape.StopButton` inside Director's macro shot (`20.4 mm` bone-tip-to-button-center, visually confirmed dead-center on the silver STOP key!).

5. **Ziad Gameplay Hands (`FirstPersonArmsController`) + `DriverViewExternal` + Hesham Escort**:
   - Fixed `Mat_FP_Arms` albedo darkness (now matches 3P Ziad's weathered dark red jacket & warm skin tone) and aligned wrist/finger curls to Action's `Equipment.cs` `HandsRoot/TargetL/TargetR` for Pistol, Carbine, Shotgun, Reload, Steering, DoorLatch, and Payroll Case.
   - Implemented Phase 2 tool signals (`ToolTorch`, `ToolRadio`, `ToolBandage`, `ToolCrowbar`, `ToolUse`, `ToolStowed`, plus `Shot` recoil) with zero duplicate tool geometry.
   - Implemented `DriverViewExternal` / `DriverViewCabin` / `PlayerDown` / `CheckpointRestore`: in `DriverViewExternal`, cleanly hides FP arms + left wristwatch (no ghost watch) and shows 3P seated Ziad in world space aligned to `DriverPose` (fallback `HeroCar` driver seat), never reparented to vehicles.
   - Upgraded freed Hesham with a guarded 1.8 s step-out-of-confinement reaction (rubbing freed wrists, wary posture) transitioning smoothly into walk/run escort and passenger vehicle seating.

6. **6+ Modular 2006 Egyptian Civilian Archetypes + Guard Variants**:
   - Preserves inactive `GuardModel` & `CivilianModel` templates with `CastNpc.controller` (`Speed` float, `Alert` bool, `Down` bool).
   - `CivilianModel` swaps deterministically across 6 pre-baked modular body + head meshes (zero runtime allocation): **Mill Worker** (dusty blue coveralls), **Market Vendor** (brown vest + rolled white shirt), **Commuter** (olive zip jacket), **Microbus Driver** (burgundy rolled shirt), **Dock Loader** (navy work vest), and **Elder Resident** (long brown wool coat + silver-grey hair), each with distinct idle/walk behaviors (watch checking, goods carry, vendor gesture, elder stoop, glancing toward `Noise`/`Shot`, shielding/fleeing on `Alert`) and distance-based LOD throttling (`> 48 m` throttles, `<= 25 m` always full-rate).
   - `GuardModel` swaps across 3 distinct fictional guard head meshes.

## Binding `FilmLink` Contract Implemented
- **Registered on `FilmLink.Ready`** (14/14 verified): `HeroCar`, `PrisonVan`, `ZiadEyes`, `SeifEyes`, `GomaaEyes`, `HeshamEyes`, `Tape`, `FinaleTape`, `FlashbackWrist`, `FlashbackTape`, `LeftGrip`, `RightGrip`, `GuardModel`, `CivilianModel`.
- **Consumed**: `SedanModel`, `VanModel`, `CarStart`, `VanStop`, `FerryDeck`, `HandsRoot` (`TargetL`/`TargetR`), `EscortTarget`, `DriverPose`; signals `Rescue`, `CheckpointRestore`, `VehicleEnter`, `VehicleExit`, `ExitCar`, `DriverViewExternal`, `DriverViewCabin`, `PlayerDown`, `ToolTorch`, `ToolRadio`, `ToolBandage`, `ToolCrowbar`, `ToolUse`, `ToolStowed`, `Shot`, `Noise`.
- **Zero extra `Camera` or `AudioListener`** inside `Cast.prefab`.

## Verification & Hardware Benchmark Summary
- **Machine**: NVIDIA GeForce GTX 1660 SUPER (6 GB) · AMD Ryzen 5 3600 6-Core · Unity `6000.7.1f1` URP (Windows x64)
- **What was actually run & verified in Unity**:
  - `CastPrefabBuilder.BuildAll()`: exit 0, zero compile/shader errors, zero modified existing `.meta` GUIDs.
  - `CastPhase2Verifier.RunAll()` against real `Assets/Director/LastFerry.unity` + real `Resources/Film/District.prefab`:
    - 14/14 FilmLink anchors PASS; `GuardModel`/`CivilianModel` inactive PASS.
    - Run A (continuous 0→60s) vs. Run B (out-of-order direct seek 60/17/51/0/40/29s): **0.000 mm** delta across `HeroCar`, `PrisonVan`, `ZiadEyes`, `HeshamEyes`.
    - Simulated state transitions PASS: Skip from Intro 17s / 29s / 51s, Replay cycle (Intro→Play→Finale→Intro), `DriverViewExternal`↔`DriverViewCabin`, `PlayerDown`→`CheckpointRestore`, all 4 Phase 2 tool signals (`ToolTorch`/`ToolRadio`/`ToolBandage`/`ToolCrowbar`/`ToolUse`/`ToolStowed`).
    - All 8 visual proof sheets captured with `RenderWithBakedMeshes` and inspected visually across 3 build/fix passes.
    - 1920x1080 real `LastFerry.unity` benchmark (16 active skinned actors: 4 leads + 6 civilians + 6 guards; 31 active `SkinnedMeshRenderer`s, 140,225 triangles): **0.27 ms avg / 0.37 ms p95** Cast CPU update, **9.82 ms avg (101.8 FPS) / 11.37 ms p95** full 1080p frame, **0.0 KB** managed GC delta over 120 frames.
- **Honest scope note (not yet live-tested)**:
  - Live interactive Play Mode with Agent 04's upcoming Phase 2 `Action` tool models (actual torch/radio/bandage/crowbar meshes attached to `HandsRoot`) and Agent 03's upcoming Phase 2 `District` pre-cut van/expanded El Marsa zones has not been run yet — tool hand poses and `DriverPose` were verified via simulated `FilmLink` signals and `Equipment.cs`-matched target coordinates, ready for final live hand-tuning during Director integration.
