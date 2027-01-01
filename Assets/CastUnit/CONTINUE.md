# CastUnit — Continuation & Integration Guide (Agent 02 · `team/cast`)

## Delivery Paths
- **Production Prefab (active root)**: `Assets/CastUnit/Resources/Film/Cast.prefab`
- **Owned Module Root**: `Assets/CastUnit` (+ `Assets/CastUnit.meta`)
- **Namespace**: `Harameya.Cast` (runtime), `Harameya.Cast.Editor` (editor baker) — default `Assembly-CSharp`, zero global classes, zero compile-time dependencies on other modules.
- **Playable Local Test Scene (gitignored)**: `Assets/LocalTest/CastStudio.unity`
- **Verification Evidence (gitignored)**: `Logs/CastVerification/`
  - `01_Cast7_FullBody_ContactSheet.png` (all 7 full-body rigged team characters: Front / 3/4 / Back)
  - `02_Lead4_Faces_3Angles_HarshAndDim.png` (Ziad, Seif, Gomaa, Hesham close-ups from Front / 3/4 / Profile under harsh light & dim warm cabin lighting)
  - `03_Facial_Expressions_Sheet.png` (Fear, Anger+Shout, Surprise, Suspicion, Frustration, Humor BlendShapes)
  - `04_NPCs_And_FPArms.png` (Guard Idle/Walk/Alert/Down, 4 varied Civilians, Ziad First-Person jacketed arms in DoorLatch / Pistol / TwoHandedWeapon / Steering poses)
  - `05_Intro_Seeking_0_17_29_40_51_60.png` (deterministic seeking test at 0, 17, 29, 40, 51, 60 s)
  - `06_Flashback_Rescue_Finale.png` (12.6 s freight office flashback, Play Rescue escort sprint, Finale CaseTaken=true vs CaseTaken=false)
  - `test_report.txt` (FilmLink anchor audit, NPC Animator parameter audit, mesh budgets, 0.000000 m determinism check)

## Source Character Audit & Reconstruction Notes
- The team’s source busts were generated with Meshy 6 Lite. See [credits and license](../../CREDITS.md). The original GLBs and photos are unnecessary for the Unity build. The derived head data is in Data/Heads.
- **Chosen source**: All 7 curated standalone `Project/figures/*.glb` busts (`Ziad`, `Seif`, `Gomaa`, `Hesham`, `Essmat`, `Fathallah`, `Wageeh`) — read-only, zero edits to source archives, zero external uploads.
- **Repairs performed**:
  - Clean anatomical neck extraction stripping old hoodies, denim/track-jacket collars, sling straps, and headphones; seamless tapered neck plug tucked inside new 2006 collars.
  - Corrected Seif's scale and gently tamed protruding ear-edge scan flares on Seif/Gomaa/Hesham/Essmat/Fathallah while preserving facial identities and Wageeh's glasses.
  - Preserved `Face_Gomaa.png` and `Face_Seif.png` (clamped sRGB) multiplied with linear vertex colors inside `Harameya/CastCharacterLit` URP shader — eliminating the white-face artifact under both harsh and dim cabin lighting.
  - Baked 10 anatomically localized BlendShapes per head (`JawOpen`, `MouthWide`, `MouthPucker`, `MouthFrown`, `BrowUp`, `BrowFurrow`, `BlinkL`, `BlinkR`, `Squint`, `Shout`) with protected nose, eyeball, glasses, and hair regions + subtle 3D upper-eyelid overlays. No whole-head scaling is ever used for speech.
  - Built continuous dual-bone-weighted skinned full-body 2006 Egyptian wardrobes (`CastSkeleton`, 29 bones including articulated fingers, exact `y = 0` sole grounding, 1.80 m scale):
    - **Ziad**: Weathered dark red jacket, dark Henley, worn dark indigo jeans, scuffed brown leather boots.
    - **Seif**: Sand field jacket, charcoal trousers, sneakers, 2006 brushed-steel wristwatch on left wrist.
    - **Gomaa**: Dusty blue work shirt with rolled sleeves, dark navy mechanic trousers, work shoes.
    - **Hesham**: Light grey cotton shirt with distinct dark charcoal cuffs & collar band, dark trousers, detachable handcuffs.
    - **Essmat, Fathallah, Wageeh**: Full-body rigged in distinct 2006 street outfits, preserved inactive inside `Cast.prefab` for later missions.

## Binding `FilmLink` Contract Implemented
- **Registered on `FilmLink.Ready`**:
  - Vehicles (cloned from District's `SedanModel` & `VanModel`): `HeroCar`, `PrisonVan`
  - Eye anchors: `ZiadEyes`, `SeifEyes`, `GomaaEyes`, `HeshamEyes`
  - Narrative prop anchors: `Tape` (0–6 s spinning cassette deck), `FlashbackWrist` & `FlashbackTape` (6–15 s freight office at `(-10, 2, 65)` with anonymous captor hand stopping tape at 12.6 s)
  - First-person hand outputs: `LeftGrip`, `RightGrip`
  - Inactive NPC templates: `GuardModel`, `CivilianModel` (both include `Animator` with `Assets/CastUnit/Animations/CastNpc.controller` exposing `Speed` float, `Alert` bool, `Down` bool, plus per-clone visual variation in `CastNpcDriver`)
- **Consumed from District / Action / Director**:
  - Anchors: `SedanModel`, `VanModel`, `CarStart`, `VanStop`, `FerryDeck` (fallback `Ferry`), `HandsRoot` (+ optional `TargetL` / `TargetR` children), `EscortTarget`
  - Signals: `Rescue`, `CheckpointRestore`, `VehicleEnter`, `VehicleExit`, `ExitCar`
  - Flags/State: `FilmLink.Stage`, `FilmLink.ShotTime`, `FilmLink.Paused`, `FilmLink.CaseTaken`, `FilmLink.Rescued`, `FilmLink.View`
- **No extra live `Camera` or `AudioListener`** exists anywhere inside `Cast.prefab`.
- **No cyclic parenting**: `FirstPersonArmsController` syncs its transform to `HandsRoot` without reparenting `HandsRoot`, and `CastActor.SeatInVehicle` positions seated characters in world space relative to vehicles so handoff/cleanup never orphans actors.

## Controls in `Assets/LocalTest/CastStudio.unity`
- `Space`: Play / Pause timeline
- `1`–`6`: Seek Intro to `0s`, `17s`, `29s`, `40s`, `51s`, `60s`
- `7`: Seek Flashback to `12.6s`
- `P`: Trigger Play handoff (hides Ziad 3P, activates FP arms, Gomaa & Seif motivated car exit)
- `R`: Send `Rescue` signal (frees Hesham handcuffs and animates him following `EscortTarget`)
- `F` / `G`: Enter Finale (`CaseTaken = true` vs `CaseTaken = false`)
- `C`: Cycle camera mode

## Audio & Budgets
- **Cast Foley WAVs** (`Assets/CastUnit/Audio/`, 44.1 kHz 16-bit mono, original procedural synthesis, peak headroom <= -2.9 dBFS for dialogue clarity, zero rain loops):
  - `Foley_CassetteClick.wav` (peak -4.2 dBFS, rms -29.2 dBFS)
  - `Foley_ClothRustle.wav` (peak -9.1 dBFS, rms -24.2 dBFS)
  - `Foley_GlassWipe.wav` (peak -6.9 dBFS, rms -22.8 dBFS)
  - `Foley_GlassKnock.wav` (peak -3.1 dBFS, rms -22.8 dBFS)
  - `Foley_CuffClink.wav` (peak -6.4 dBFS, rms -24.3 dBFS)
  - `Foley_CaseSlam.wav` (peak -2.9 dBFS, rms -23.0 dBFS)
- **Mesh Budgets**:
  - Team Heads: 11k–13.6k verts / 22k–27.6k tris each (10 BlendShapes each)
  - Team Bodies: ~1.2k verts / ~1.9k tris each (29 bones, smooth dual-bone skinning)
  - All files strictly under 100 MB (largest single asset ~2.6 MB).

## Test Evidence Summary
- **Batch verification runs**: `FilmLinkCheck.Run()` PASS, `CastPrefabBuilder.BuildAll()` PASS, 13/13 `FilmLink` anchors PASS, `GuardModel` & `CivilianModel` inactive + `Speed`/`Alert`/`Down` Animator params PASS, continuous-vs-seek determinism `0.000000 m` error across `0, 17, 29, 40, 51, 60 s`, all 6 visual verification sheets rendered & inspected across multiple fix passes.
- **Note on testing scope**: Verified with exact-dimension `Assets/LocalTest` proxy vehicles/district/action harness in Unity 6000.7.1f1 URP batch mode; final integration testing with Agent 01 (`Director`), Agent 03 (`District`), and Agent 04 (`Action`) remains for `01-Director` integration.

## Remaining / Optional Future Polish
- Fine-tune vehicle socket offsets against Agent 03's final detailed sedan/van interiors during `01-Director` integration (currently aligned to the exact shared bounding dimensions and head coordinates in `Briefs/02-Cast.md`).
- Optional headphone mix check when combined with Agent 01's dialogue track and Agent 03/04's environmental/action mixes.
- Expand cloth detail maps and add Mission 02+ wardrobe variants for Essmat, Fathallah, and Wageeh when later missions begin.

