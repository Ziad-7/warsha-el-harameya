# CastUnit · Phase 4 (agent 05, `phase4/cast`)

> **Realism pass (`phase4/realism`).** Models, textures, guns, shots and people were redone. What changed, every source and how to rebuild: `ArtSource/REALISM.md`.

This section is current. Phase 3 and Phase 2 notes follow as history; where they disagree, this wins.

## What was wrong and what changed

| Seen | Cause | Change |
|---|---|---|
| Two rounded bulges on every man's shirt | The anatomy has dense vertex poles at the nipples. Uniform smoothing shrinks those less than the cloth around them, which leaves a cone; inflation and the small cloth solver then enlarged it. Normals and AO only revealed it. | `cloth.mend` rebuilds the patch with a thin plate, `cloth.tent` bridges the sternum and lets cloth fall from the fullest point. Garments then hang in Blender's cloth solver |
| Gomaa read as a tube from the side | No seat volume, shirt hanging over the trousers | `tailor.seat()` sculpts the glutes and hip, tucked shirt, belt, yoke, rear pockets. Joints and height unchanged |
| Ziad's beard floated in front of his throat | My Phase 3 error: the throat was bound to a head joint that sits elsewhere in Unity. 37 mm for Ziad, 26 mm Essmat, 6 mm Wageeh | Bound to the real joint (`fit.py`) |
| Torn scan edges, blurred sideburns, an open chin on Ziad and Wageeh | The scans | `repair.py` writes a separate overlay (`Data/HeadRepairs`). `Data/Heads` is byte-identical |
| Cloth looked like one material | One normal map at the wrong size | Four weaves at true scale, separate response for hair, satin, skin and eyes |

## Names and ownership

Cast only presents. It writes no simulation state, owns no camera, listener, collider or input.

- **`Film/Cast`** carries `CastModule : IUnit` (`Layer.Cast`) next to `CastDirector`. Detached, Phase 3 behaves as before.
  - `Attach` reads Player states already published, so publish each `Variant` first. `Step` polls `TryRead(100..106)`; `Apply` also accepts pushed states. Old epochs and late ticks are ignored.
  - Remote players become `Film/Peers/<name>` under `Context.World`. The local player gets sleeves for that variant and a `FirstPersonBody`.
  - Poses from `Flags`: Down, Seated (Slot 0 steers, 1 front, 2–3 rear), Carrying, Crouched; Health under 30 is Wounded. Cues: Enter and Exit (odd `Option` = right side), Revive, Use/Interact, Call, Fire/Noise nearby.
  - `Voice(id)`, `Speech(id, 0..1)`, `Socket(id, "HandSocketR")`, `Peer(id)` for Online, Action and Director. `Voice` is null for the local player.
  - While a room is attached the story copies of Seif, Gomaa and Hesham stay hidden in Play. After `Detach` they return at the next `FilmLink.SetStage`.
- **`Film/People/{Dispatcher,Mechanic,Reporter,Vendor,Driver,Resident}`** use the same component as the peers. All calls are `SendMessage(..., DontRequireReceiver)`:
  - `SetPeerMotion(Vector3)` x side m/s, **y crouch 0..1**, z forward m/s; `SetPeerPose(string)`; `SetPeerSpeech(float)` as before
  - new: `SetPeerAction(string)` plays any `CastMotion.Move`, empty stops; `SetPeerLook(Vector3)` / `SetPeerLookAway`; `SetPeerEmotion(string)`; `SetPeerLine(string)` moves the lips from an Arabic or English caption without audio; `SetPeerSteer(-1..1)`; `SetPeerSmile`, `SetPeerBrow`, `SetPeerJaw`
  - in code: `Say(caption, seconds)`, `ReachL`/`ReachR` (world wrist targets), `Busy`, `Speaking`
  - standing still they keep small habits of their own; `Habits = false` switches that off
- **`CastMotion`**: 39 entries, all functions of time, metres in actor space. One-shots report `Length`. Interruptions blend from the real pose.
- **`Film/Local/<name>`**: trunk and legs without arms, neck or head, plus a shadow-only figure. Used only through `FirstPersonBody`.
- **`CivilianModel`** now has 14 variants (five women, nine men) with their own joint offsets. `GuardModel` is unchanged. Animator parameters are unchanged.
- FilmLink anchors, `HandsRoot`, `PhoneGripL/R`, tool signals and cinematic timing are unchanged.

## Requests to the others

- **Online**: `Harbour.cs:159` passes a whole velocity to `SetPeerMotion`, so vertical speed becomes crouch. Send `(v.x, crouched ? 1 : 0, v.z)`.
- **Director**: in the apartment every face and hand looks grey, before this branch too. The walls use `Ferry/Apartment` and light themselves; almost no real light reaches a character there. One warm point light near the lamp (about 3000 K) or an ambient set for that room fixes it. Gomaa's shins are inside the sofa: move him about 0.35 m towards the room.
- **District**: `SedanModel` is solid up to the sills, so passengers show from the chest up. A floor about 45 cm below the seat would show whole people.
- **Root `CREDITS.md`**: please add the MakeHuman line from `ArtSource/Cast/LICENSES.md`.

Integration order: contract, District, Action, Director, **Cast**, Online. Cast has no compile-time use of the others. No package, project setting or renderer change is needed.

## Rebuild

Opening, building and playing need none of this.

1. Cut or body changed: `python ArtSource/Cast/build_cast.py --export <dir>`, then `blender -b -P ArtSource/Cast/blender/drape.py -- <dir>` (Blender 4.5). Offsets land in `blender/drape`. A garment without a matching file falls back to the small solver and says so.
2. `python ArtSource/Cast/repair.py` for scan edges, `weaves.py` for cloth detail.
3. `python ArtSource/Cast/build_cast.py` (Python 3.12+, `numpy scipy moderngl pillow fast-simplification`), about 25 s for everybody.
4. Props: `blender -b -P ArtSource/Cast/blender/props.py -- Watch Bag Cuffs`. Editable scenes sit beside the script. `blender/README.md` explains the workflow for vehicles and street objects.
5. Unity: **Warsha → Cast → Build Cast.prefab**, then **Ferry → Validate production**.

## Checked

Windows player, QA define, D3D11, RTX 4060 Ti, i5-12400F. Input and room traffic were scripted. **Nobody has played this branch by hand, no second PC or internet session was used, and the other Phase 4 branches were not available.**

| Run | Result |
|---|---|
| `-ferryCheck -kit -driveWalk -trip -prints` | 199 pass, 0 fail |
| `-ferryCheck -kit -survey`, 1080p | 166 pass, 0 fail, same count as the base commit |
| `-saveCheck`, then `-continueCheck` in a new process | 85 and 23 pass |
| Real-time opening to ending, recorded | 156 pass, 71 s, longest gap between pictures 165 ms |
| Local room fixture playing Director and Online | 44 pass: seven players, late and foreign packets, cues, respawn, seven sleeves, lips, 45 interrupted motions, pivot, detach and second attach |
| Phase 3 stage: peers, crowd, handset | 39 pass |

| 1920 × 1080, vsync | p50 | p95 | max | draws | memory |
|---|---|---|---|---|---|
| Crossing, base / this branch | 16.67 / 16.67 ms | 17.02 / 16.99 | 17.16 / 17.16 | 8407 / 8404 | 524 / 545 MB |
| Market | 16.67 / 16.67 | 17.05 / 17.04 | 17.16 / 17.11 | 3381 / 3385 | 524 / 545 |
| Customs | 16.67 / 16.67 | 17.04 / 17.07 | 17.18 / 17.19 | 2649 / 2647 | 527 / 546 |

| Test floor, 1280 × 720, no vsync | p50 | p95 | draws | triangles with shadows | visible skinned |
|---|---|---|---|---|---|
| 7 players, 6 women, 32 passers-by | 1.91 ms | 2.28 | 307 | 4.10 M | 91 |
| 7 players, 6 women | 0.99 | 1.41 | 97 | 2.59 M | 27 |
| Six women at 9 m / 14 m | 0.98 / 0.94 | 1.43 / 1.10 | 96 / 73 | 2.58 / 0.67 M | 27 / 15 |

The switch to the distance mesh lies between 9 and 14 m. Triangles: men 53–58 k plus the scan, women 52–61 k plus a 34 k head, peers 14 k, distance 9–11 k, passers-by 9–11 k plus 4.6 k. 53 bones, 29 for the crowd. All bodies share `Mat_Tailored`. New textures at BC7 come to roughly 18 MB (calculated, not profiled). No managed allocation per frame on the test floor.

CPU and GPU times are not reported by this player, so headroom behind vsync is unknown. Not measured: GTX 1660 SUPER, a walked route with the crowd, load time.

Matched views use `Film/District` under one neutral sun (46°, 140°, intensity 1.25, no fog, no grade) at `Market`, `SedanModel`, `VanModel` and `FerryDeck`, camera 1.6 m high, 46–50° lens, in a player of `3f52215` and of this branch. Pictures, films and logs are in the ignored `Logs/Phase4/deliver`; harness code stays in the ignored `Assets/LocalTest`.

## Known limits

- The scans stay the limit for the seven faces: eyes and glasses are painted on, so only the women's eyes turn. Seif and Essmat still carry a slight smile. The chin patch on Ziad and Wageeh has a visible edge below 40 cm.
- Hair is solid locks. It moves with head, neck and chest, not by itself.
- Cloth folds are fixed in the cut; they do not form while a joint bends. Long skirts stretch on a full running stride.
- Crowd faces are vertex-coloured and soft at close range.
- Entering and leaving cars uses generic sill and seat heights. Supply `ReachR` for a real handle.
- The satchel does not swing. The film has no sound.

---

# Phase 3 notes (historical)

The people of El Marsa: seven playable identities, six street types, guards, first-person arms, and the shader they share.
Phase 2 notes follow at the end for contract history. Where they disagree, this section wins.

## What changed

- **Bodies.** The lofted tubes are gone. Each body starts from the CC0 MakeHuman anatomy, is fitted to the game rig, then dressed by a tailor written in Python: cut, ease, hang, folds, openings, collar, pockets, rolled sleeves, belt, lasted shoes.
- **Heads.** `Data/Heads/*.wshd.bytes` are untouched. Each file contained a separate 121-vertex cone as a neck; the importer leaves it out of the index buffer. The new throat meets each scan's jaw, continues its own skin or beard colour and turns with the skull.
- **Rig.** The first 29 bones keep their names and order. Appended: forearm twist and two more joints per finger, with a separate little finger. The crowd skips the finger joints. Shoulders sit about 4 cm lower, at real clavicle height.
- **Movement.** `CastSkeleton.ApplyGait` plants the standing foot and accumulates the stride. Before, a change of speed jumped the legs.
- **Hands.** `CastHand` has one shape per grip. `CastSkeleton.WristFor` solves the wrist from the thing being held. Action's `TargetL/R` are the middle of the grip, not a wrist.
- **Face.** Blinks are irregular but still a function of time. The sphere eyelids and the sphere inside the neck are removed.
- **Shader.** Clustered lights, SSAO, depth normals, one constant buffer in every pass (SRP Batcher). One material, `Mat_Tailored`, dresses everybody.

## Rebuild

1. Only when a cut, colour or proportion changes: `python ArtSource/Cast/build_cast.py` (or `... build_cast.py Ziad`). Needs Python 3.12+, `numpy scipy moderngl pillow fast-simplification`. About 25 s for everyone. Writes `Data/Bodies/*.wsbd.bytes` and `Data/Crowd/*.wshd.bytes`.
2. In Unity: **Warsha → Cast → Build Cast.prefab**. Updates meshes, materials, `Film/Cast` and `Film/Peers/*` in place; GUIDs stay.
3. **Ferry → Validate production**, then **Ferry → Build production**.

A fresh clone needs neither step 1 nor 2. Python, MakeHuman and Blender are never needed to open, build or play.
Wardrobe lives in `ArtSource/Cast/wardrobe.py` (the seven) and `civilians.py` (crowd). Licences: `ArtSource/Cast/LICENSES.md`. Visual guide: `ArtSource/Cast/ART-GUIDE.html`.

### Why not Blender

It was not installed, and the PC had under 4 GB of free memory with the editor open. The question was whether authored topology beats the generator, and it does: that topology comes from MakeHuman directly. Tailoring in code gave repeatable results for 21 people in 25 s, which hand work in Blender would not. No FBX is involved, so there is no armature, scale or axis conversion to go wrong.

## For Director: handset

Register `PhoneGripL` and `PhoneGripR`, then send `HandsetOpen`. Each grip is a **wrist**: +Z along the back of the hand towards the fingers, +Y towards the thumb. A working pair for a 46 × 108 × 18 mm phone, in the phone's space with its screen facing the player:

| | position (m) | forward | up |
|---|---|---|---|
| L | (-0.062, -0.098, 0.012) | (0.34, 0.78, 0.30) | (-0.55, 0.25, -0.75) |
| R | (0.082, -0.105, -0.030) | (-0.42, 0.70, 0.42) | (-0.45, 0.35, -0.80) |

Arms blend in over 0.2 s and follow while walking. `HandsetClosed`, `PlayerDown`, `VehicleEnter`, stage changes and checkpoint restore all release them. `FirstPersonArmsController.PressKey()` is optional and dips the right thumb.

## For Action

Nothing to change. Keep `TargetL/R` at the middle of the grip. For a tool, Cast derives the prop from `TargetR` using the offsets in `FieldKit.PoseKit`: (0.063, -0.034, -0.028) for the radio and (0.012, -0.034, -0.028) for the rest. Tell Cast if those move.

## For Online: peers

`Film/Peers/<Name>` are inactive prefabs: foot pivot, +Z forward, metres, child `Voice` at the mouth (it follows the head). No camera, listener, audio, collider, input, statics or FilmLink use. Instantiate, activate, then `SendMessage(..., DontRequireReceiver)`:

- `SetPeerMotion(Vector3)` lateral m/s, crouch 0..1, forward m/s, all local
- `SetPeerPose(string)` `Idle`, `Carry`, `Seated`, `Wounded`, `Down`
- `SetPeerSpeech(float)` loudness 0..1

Seated hips are 59 cm above the pivot, which suits a seat about 45 cm high. Move the pivot for other seats. The peer does not move its own transform.

## Measured

Windows 10, RTX 4060 Ti, i5-12400F, 16 GB, D3D11 player. **The GTX 1660 SUPER target was not available.** CPU and GPU times are not reported by this player, so headroom is unknown where vsync holds 60 Hz.

| In the game, 1920 × 1080, vsync on | p50 | p95 | worst | draws | memory |
|---|---|---|---|---|---|
| Crossing, old cast | 16.67 ms | 17.13 | 17.51 | 8564 | 415 MB |
| Crossing, new cast | 16.67 ms | 17.12 | 17.18 | 8641 | 459 MB |
| Market, old / new | 16.67 / 16.67 | 17.08 / 17.05 | 17.23 / 17.32 | 3412 / 3443 | 416 / 459 MB |

| Test stage, 1280 × 720, no vsync, no district | p50 | p95 | draws | triangles submitted, shadows included |
|---|---|---|---|---|
| Empty | 0.49 ms | 0.80 | 14 | 1 k |
| One peer | 0.60 | 0.90 | 22 | 175 k |
| Two peers | 0.61 | 0.91 | 31 | 339 k |
| 24 civilians walking | 1.01 | 1.27 | 173 | 1.10 M |

Bodies: story actor 53–58 k triangles, peer 14 k, civilian 9 k, plus the head (22–31 k scanned, 4.6 k crowd). No managed allocation per frame on the stage. Worst slip of a planted sole at 1.4 m/s: 5 cm.

## Checked

QA build: 199 checks with `-kit -driveWalk -trip -prints`, 160 with `-survey` at 1080p, save then continue in a second launch, 150 at normal speed. 39 checks on a local stage for peers, crowd and handset. All passed. A fresh checkout of commit `0aa4771` (before the last van-acting edit) imported from nothing and passed 158. These use scripted input and jumps between places. Nobody has played the mission by hand on this branch.

## Known limits

- Hands are on the large side: 20–22 cm.
- No distance LOD for story actors or peers: a peer close to the camera costs the same as one far away.
- The recorded film has no sound and a few short gaps; it is sampled, not a performance measurement.

- The scans have ragged lower edges. At some angles loose strands show behind the jaw (Gomaa, Fathallah) and under the chin (Ziad, Wageeh). Fixing that means editing the scans, which this branch does not do.
- Seif and Essmat were scanned smiling, so a faint smile survives in tense shots.
- Cloth folds are part of the cut. They do not form and release as a joint bends.
- The crowd has one joint per finger.
- FilmLink signals for the handset were tested with a stand-in phone, not with Director's.

---

# Phase 2 notes (historical)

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
