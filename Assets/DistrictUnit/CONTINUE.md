# District Unit · El-Marsa (December 2006) — Phase 3 ("The Market")

> **Realism pass (`phase4/realism`).** Models, textures, guns, shots and people were redone. What changed, every source and how to rebuild: `ArtSource/REALISM.md`.

## Deliverable
- Production prefab: `Assets/DistrictUnit/Resources/Film/District.prefab` (load with `Resources.Load<GameObject>("Film/District")`).
- Branch / worktree: `phase3/district` (`D:\GitHub Repos\03-District-Phase3`), built cleanly on exact starting SHA `ae7bcf52b12f6ab20122f5d5d2f7e02b6dec8e77` (tree `253f9d375dc55b0330fb7b58e25ebfc0907979ee`).
- Self-contained dependencies: all scripts, shaders, textures, saved meshes, materials, audio WAVs, and URP `DistrictVolumeProfile.asset` live exclusively under `Assets/DistrictUnit/`.
- Preserves `Assets/FilmLink.cs`, `Assets/Director/LastFerry.unity`, project settings, baked Director aerial map, single active `Camera` & `AudioListener`, and all existing anchor/loop/bay/stop contracts.

## Phase 3 Summary ("Give El Marsa an Address")
1. **Market Sequence & Two Continuous Usable Interiors (`DistrictPrefabBuilder.cs`)**:
   - **Compressed Shade Approach (`MarketApproachShade`)**: overhead soft corrugated steel canopy spanning `x=-124..-100, z=-52..-42` (`5.0 m` clear height) with `Sign_MarketApproach`, `Sign_NoUnloadApproach`, and warm sodium/tungsten entrance glow.
   - **Continuous Interior A — `MarketGrocer` (`بقالة أبو كريم للجملة`)**: `x=-134..-124, z=-42..-28` (`10×14×3.8 m`). Enter south through angled wood door & concrete threshold past `Sign_MarketPrices` chalkboard (`أسعار اليوم`), wooden counter, 2006 landline + handset, folded delivery receipt, bread board, water jug, wall calendar, through a `2.8 m` archway into the **back store** (slatted crates, broom w/ bristles, cooler fluorescent), exiting north straight into the **Open Delivery Yard** (`z=-28..-12`). Upper balcony raised clear above `Sign_MarketGrocer` (`y=4.48, z=-7.44`) so the subtitle (`شاي · سكر · زيت · مواد تموينية`) is 100% unobstructed.
   - **Open Delivery Yard (`x=-135..-116, z=-28..-12`)**: paved slab yard, west stalls `i=0,1` removed for wide unloading apron, relocated unloading bay props (scale, sugar sacks) tucked along west wall (`x=-133.4`), exterior **`FuseBox`** cabinet w/ conduit + latch + `Sign_FuseBox` (`خطر كهرباء`) + louvered **`Steel_MarketVent`**, and saved-mesh `WearQuadQ1..Q4` decals from the reusable 4-quadrant wear atlas.
   - **Continuous Interior B — `MarketRepairShop` (`ورشة صيانة العربيات`)**: `x=-135..-124, z=-12..2` (`11×14×4.0 m`). Enter south under half-raised patched rolling shutter (`3.6 m` wide), past workbench, red toolbox, blue oil drum, parts shelf, rubber floor mat, stacked tires, water jug, fluorescent tube light, and exit north through a `2.8 m` rear passage toward `MarketOffice` & `MarketPlaza`.
   - **3D Painted Teal Dado Wainscoting (`Mat_DadoTeal`)**: consistent physical lower dado trim across X & Z wall faces in both interiors (avoids Unity Cube Z-face UV flip).
   - **Bright Stair Landing & Roof Lookout (`StairDoor` / `RoofWatch`)**: shifted east to **`x=-87.7`** (`1.7 m` clear east of railway ties at `-91.9`, `1.2 m` clear west of `Pry_MarketAlleyDoor` at `-84.0`). Brick portal (`سلم السطح`) with warm lamp tucked inside arch (zero sign glare), **18-step stairs** (`~0.21 m` rise + dark iron nosing bars) up to `y=3.8 m` grate overlook with **open steel safety handrails**, grounded support columns, 4 full awning posts, watch chair, and water jug.
   - **Stalls & Surface Polish**: `market_terrazzo` tiled curb risers, `wood_slat_crate` slotted fruit crates with varied produce loads, hand-painted price tags, and soft low-moire `corrugated_roof_soft`.

2. **Mill, Approach, Rooftop Life & Ferry Fixes**:
   - **Nile Textile Mill**: switched sawtooth roof to soft `corrugated_roof_soft` (kills moiré shimmer), added galvanized **`Steel_RoofPatch`** plates along roof ridges (`r=0,2`), concrete pilasters framing `Sign_Mill`, numbered steel bay plates **`عنبر ١` / `عنبر ٢` / `عنبر ٣`**, and toned down the shift-gate beacon over `Sign_MillShift` (`intensity=5.5`).
   - **Crossing Booth & Microbus Bay**: worn teal dado exterior, framed glowing amber window, toned-down warm lamp (removed blown-out hotspot), plus **`ApproachMicrobusPullIn`** at `(-83.4, 0, -104.6)` (yellow curb, `Sign_ApproachMicrobus`, bench).
   - **Bakery Queue, Rooftop Life & Yard Rush Storytelling**: added golden **`BreadStack`** loaves on `Wood_BreadRack` (`BakeryQueueProps`), **`BuildRooftopLife(...)`** (coping parapets, exposed rebar stub columns, water tanks, retired satellite dishes, grounded twin-pole clotheslines w/ laundry above `ElMarsaBakery`, `CornerGrocer`, `AutoWorkshop`), and **`YardRushProps`** in the Delivery Yard (tipped stool, dropped receipt, tilted spilled crate, fruit, curved wet tyre-scuff `WearQuadQ3` decals at `(-112, 0.044, -95)` & `(-113, 0.044, -55)`).
   - **El-Marsa Ferry #4 & Nile Depth**: added solid **`Steel_DeckhouseBase`** (`y=0.05..1.95 m`) completely grounding the previously floating wheelhouse, deckhouse door, dockside cargo scale (`183.4, 0, 62.6`), moved **`Sign_TicketWin`** (`شباك التذاكر`), framed teller window, 3 security bars & sill cleanly onto the solid east pier (`x=179.35`, 100% clear of shutter), plus mid-distance river barge (`BuildFelucca` at `(246, -0.78, 24)`) and green-beacon **`NileNavBuoy`** at `(244, -0.72, 108)`.

3. **All 5 Vehicle Templates Refined (`DistrictVehicleBuilder.cs`)**:
   - Preserved inactive roots, zero Rigidbodies, exact socket names/transforms, driver eye, and `VanModel` open rear-window aperture (no opaque `Steel_RearPanel`).
   - Added deeper solid dark underbody **`Steel_FloorPan`** across all 5 vehicles (eliminates seated feet peeking under `SedanModel`), sculpted wheel wells & arch brows/lips, thinner A-pillar, roof drip rails, dash trim line & glovebox, lowered wipers along cowl, and pickup tarp ropes + spare bed tire.
   - **`PickupModel` Slatted Stake Racks**: replaced solid bed side blocks with authentic slatted Egyptian `ربع نقل` stake racks (3 `StakePost`s + `Wood_RailLow` + `Wood_RailTop` with clear air gaps).
   - **`CoachModel` Tinted Glass & Roof Luggage**: switched windows to **`CoachGlassMat`** (`Mat_CoachGlass`, darker slate alpha `0.58`, smoothness `0.72`), tucked `Steel_StripeL/R` flush, and added roof `LuggageA`/`LuggageB`/`LuggageStrap`.
   - **`VanModel` Rear Assembly**: added solid rear jambs, rear header (closed 18 cm roof gap), trimmed side stripes, rear door hinges & mid-seam, and **`Steel_RearApron`** (`z=-2.55, sizeZ=0.24`, outer face flush at `-2.67`) cleanly behind `BrakeL/R` and `Plate_R` (`مصر ٩٠٥١٨`).

4. **Materials, Reusable Wear Atlas, Saved Meshes & Authentic RTL Arabic Signage**:
   - Added `GeneratePhase3Textures.ps1` + `signs_phase3.json`: 4 PBR surface sets (`corrugated_roof_soft`, `market_terrazzo`, `plaster_worn_teal`, `wood_slat_crate`), reusable 4-quadrant alpha atlas (`wear_atlas_albedo.png`), and **10 new RTL Egyptian Arabic signs** (`sign_market_prices`, `sign_fusebox`, `sign_grocer_wholesale`, `sign_repair_yard`, `sign_mill_bay1/2/3`, `sign_ticket_win`, `sign_stairs_roof`, `sign_no_unload`).
   - Added 4 saved UV-subrect mesh assets (`WearQuadQ1..Q4` in `DistrictMeshBuilder.cs`) so decals serialize with zero `{fileID: 0}` references (`Zero null MeshFilter.sharedMesh assets (found 0)`).
   - **Provenance**: Arabic lettering rendered offline with Windows system fonts (`Tahoma`, `Arial`, `Traditional Arabic`) via `System.Drawing` RTL shaping; all textures, meshes, wear decals, and WAV audio clips are original procedural assets generated by scripts under `Assets/DistrictUnit/Editor/`. No third-party or licensed brand assets added.

5. **Spatial Room Tones (`DistrictAudioGen.cs` & `DistrictAudio.cs`)**:
   - Added 4 new looping mono WAV room tones (22050 Hz 16-bit PCM, peak `-7.1` to `-8.9 dBFS`, total 20 WAVs in `Logs/District/audio_levels.txt`): `grocer_room` (`-129, 1.5, -35`), `repair_room` (`-129.5, 1.6, -5`), `market_vent` (`-124.0, 3.1, -28.0`), `unloading_distant` (`-123.5, 1.2, -24.0`).
   - All wired through existing raycast wall occlusion, directional look-away LPF, vehicle cabin muffling, and `FilmLink.Paused`. Verified transitions: `BoulevardExterior lpf=16500Hz → MarketGrocer lpf=1250Hz → MarketRepairShop lpf=1400Hz → VehicleCabin lpf=1750Hz`.

6. **Performance & Batching**:
   - Enabled `enableInstancing = true` on URP Lit materials in `DistrictMaterialLib.cs`, marked static geometry `isStatic`, and added runtime **`StaticBatchingUtility.Combine`** in `DistrictDirector.Start()` (skipping animated/scripted/LODGroup/transparent subtrees).

---

## `MarketLife` Contract (`FilmLink.Find("MarketLife")`)
Registered by `DistrictDirector.OnEnable()` as an optional transform with **exact 11 direct children** (`GateLeaf` is the movable hinged door subtree w/ blocking `BoxCollider`; all other 10 markers are empty):

| Child | World Position | Rotation (Euler) | Notes / Clear Width |
| --- | --- | --- | --- |
| `BreadQueue` | `(-140.50, 0.00, -103.00)` | `(0, 0, 0)` | Facing north toward bakery window (`Queue_Bakery_01`) |
| `UnloadStart` | `(-129.00, 0.00, -24.00)` | `(0, 90, 0)` | Swept trolley start in Open Delivery Yard (`≥3.2 m` clear width) |
| `UnloadEnd` | `(-117.50, 0.00, -24.00)` | `(0, 90, 0)` | Swept trolley drop beside `Vendor_Unloading` |
| `Witness` | `(-116.50, 0.00, -40.50)` | `(0, 65, 0)` | Shaded entrance corner facing Delivery Yard & approach |
| `Lookout` | `(-104.20, 0.00, -34.00)` | `(0, 180, 0)` | Market south-east corner facing Boulevard approach |
| `FuseBox` | `(-123.35, 1.35, -31.50)` | `(0, 90, 0)` | Shoulder-height marker in front of `FuseBoxCabinet` |
| `GateLeaf` | `(-123.60, 0.00, -15.60)` | Closed `(0, 180, 0)` | **Movable hinged door subtree w/ blocking `BoxCollider`.** Rotate **`+90°` local Y** (`(0, 270, 0)`) to swing West (`-X`) cleanly into brick recess; leaves **`2.4 m`** two-way shortcut open! |
| `GateUse` | `(-122.40, 0.00, -16.80)` | `(0, -90, 0)` | Market-side interaction spot facing gate latch |
| `PickupStop` | `(-103.50, 0.00, -49.00)` | `(0, 0, 0)` | Distinct reachable pickup bay clear of `LoopMarketService` & `RailWallW` |
| `RoofWatch` | `(-87.70, 3.90, 44.00)` | `(0, -90, 0)` | Bright overlook deck facing west across railway, Market & Delivery Yard |
| `StairDoor` | `(-87.70, 0.00, 25.00)` | `(0, 0, 0)` | **Always passable** brick stair portal facing north up 18-step stairs |

```text
               +Z (North toward Market (-110, 34) & Corniche (z=72))
x=-135     -124 -123.6   -110      -94 (Rail)   -87.7     -84
z=+10  [MarketOffice]  |  OPEN   |  ====     [RoofWatch]
z=+2   [RepairShop N]  |  MARKET |  ====      (y=3.9m)
z=-12  [RepairShop S]  |  ARCADE |  ====         /\
       ---(door)-------+         |  ====     [18-Step]
z=-16  Open Delivery   |GateLeaf |  ====     [StairDoor]  (always passable!)
z=-24  UnloadStart -----> UnloadEnd ====       (z=25)
z=-28  [BackStore] FuseBox(x=-123.35)
z=-42  [MarketGrocer]  | Witness | Lookout
       ---(front)------+---------+
       Compressed Shade Approach (z=-52..-42)  PickupStop (-103.5, -49)
               ^ Boulevard (z=-115)
```

### Handoff Notes for Action & Director
- **Action (optional runtime integration):**
  - Safe ordinary path exists even with `GateLeaf` closed (enter `MarketGrocer` → back store → Delivery Yard → `MarketRepairShop` → rear passage → Market Arcade).
  - Rotating `GateLeaf.localRotation` by `+90°` around local Y opens the `2.4 m` two-way shortcut cleanly without clipping.
  - Pickup/police clearance walkthrough: Gomaa's pickup can stop legally at `PickupStop (-103.5, 0, -49.0)` facing north without blocking `LoopMarketService` (`x=-110`). Moving trolley, pickup, NPCs, and gate-open/close sound cues remain Action-owned (no District audio doubling).
  - Without the new Action branch, all static spaces, interiors, `GateLeaf` (closed), `StairDoor`, `RoofWatch`, signs, and room tones still work out of the box.
- **Director (aerial bake & bounds):**
  - Baked Director aerial map was **NOT** edited. New `MapBlocks` added: `Blk_MarketGrocer (-129, 0, -35, 10×14)`, `Blk_MarketRepairShop (-129.5, 0, -5, 11×14)`. `Steel_MarketOverlook` / `MarketStairPortal` moved to `x=-87.7, z=25..51` (`RoofWatch` at `y=3.9 m`).
  - Existing contracted coordinates (`0.000 m` error): `Spawn(-122,0,-117)`, `CarStart(-123,0,-115)`, `Mill(5,0,-47)`, `Market(-110,0,34)`, `Payroll(-20,0.06,73)`, `VanStop(45,0,12)`, `VanDoor(42,0,12)`, `Ferry(208,0,72)`, `FerryDeck(208,0,72)`.
  - Preserved all 5 `LaneNodes`, 10 `Pedestrians`, 24 `Parking`, 10 `Patrol`, 20 `Cover`, 22 `StreetStops`, 8 `MapStreets`, 28 `MapBlocks`.

---

## Verification Evidence & Performance
- **Hardware tested**: **NVIDIA GeForce RTX 3060 Laptop GPU (Direct3D 11)**, AMD Ryzen 7 5800H (16 logical cores), ~15.9 GB RAM. *Note: GTX 1660 SUPER was not physically available on this PC; `cpu`, `gpu`, and `alloc` columns from `CheckFilm.cs` report `0.00`/`-1` because `FrameTimingManager` GPU timestamps/alloc counters were uninstrumented in this D3D11 player config.*
- **Prefab Verifier (`Logs/District/verify.txt`)**: **0 failures** (`Renderers: 3284`, `Total triangles: 49,324`, `Unique materials: 201`, `Lights: 84`, `Interior zones: 14`, `Pry shortcuts: 2`, `Zero null MeshFilter.sharedMesh`, `GateLeaf` closed/open `+90°` two-way sweep PASS, trolley path 0 hits, `MarketGrocer=0`, `MarketRepairShop=0`, `StairDoor/Stairs(stand+crouch)/RoofWatch` PASS, `Surface prefixes Asphalt/Steel/Wood/Mud=True`).
- **Double Rebuild & Persistence**: `District.prefab` GUID preserved (`e6ead2c9bb84cde4ab76b30b84f60675`); `DistrictVolumeProfile.asset` `Valid=5, Null=0, YAML '- {fileID: 0}' count=0`.
- **Continuous `-natural` Handoff (`Logs/Phase3/FinalNatural/`)**: `EXIT=0`, `PASS normal speed handoff`, `PASS complete`.
- **Two-process Save/Continue (`Logs/Phase3/FinalPersist/`)**: `SAVE_EXIT=0` (`PASS saved`), `CONT_EXIT=0` (`PASS saved across process`, `PASS continue flags`, `PASS continue complete`).
- **Crowd + 5-Vehicle & Low-Quality Checks (`Logs/Phase3/Pass3/`)**: verified visually in `Crowd5Veh_Test.png` and `LowQuality_Test.png` alongside `WalkSeq_00..15.png` and `DriveSeq_00..07.png`.
- **Low-quality fallback**: `DistrictLighting.ApplyQualityTier(Low)` uses hard shadows, disables global post-processing `Volume`, scales rain emission to `35%`, halves practical lights, and culls distant lights at `52 m`.

### Standalone `Builds/Review/Ferry.exe -ferryCheck -survey` (Pass 3 Final Build, VSync 60 Hz)
| Area | Baseline 720p (p50 / p95 / max ms, draws) | Final 720p (p50 / p95 / max ms, draws) | Final 1080p (p50 / p95 / max ms, draws) |
| --- | ---: | ---: | ---: |
| Crossing | 16.68 / 19.72 / 24.54 (`7847`) | 16.67 / 16.68 / 17.05 (`7517`) | 16.67 / 16.69 / 17.01 (`8275`) |
| Market | 16.67 / 19.37 / 21.54 (`3525`) | 16.67 / 16.69 / 16.80 (`3494`) | 16.67 / 16.72 / 16.93 (`3364`) |
| Mill | 16.82 / 49.40 / 105.78 (`3011`) | 16.67 / 16.68 / 16.73 (`3034`) | 16.67 / 16.76 / 16.86 (`3020`) |
| Ferry | 16.69 / 37.04 / 101.00 (`237`) | 16.67 / 16.70 / 16.98 (`236`) | 16.67 / 16.69 / 16.75 (`236`) |
| Customs | 17.55 / 45.56 / 104.24 (`2455`) | 16.67 / 16.68 / 16.72 (`2880`) | 16.67 / 16.68 / 16.69 (`2242`) |

- **Evidence folders** (local, untracked): `Logs/Phase3/Baseline/`, `Logs/Phase3/Pass1/`, `Logs/Phase3/Pass2/`, `Logs/Phase3/Pass3/` (targeted Pass 3 route/daylight/vehicle captures, `WalkSeq_00..15.png`, `DriveSeq_00..07.png`, `Crowd5Veh_Test.png`, `LowQuality_Test.png`), `Logs/Phase3/ContactSheet_SignsAndInteriors.png` (combined RTL Arabic signage + 6 interior/yard/roof frames), `Logs/Phase3/Final720/`, `Logs/Phase3/Final1080/`, `Logs/Phase3/FinalNatural/`, `Logs/Phase3/FinalPersist/`, `Logs/Phase3/BeforeAfter/` (6 matching pairs + `index.txt`).

## Known Limitations & Handoff Notes
- GTX 1660 SUPER was not physically available; results are measured on RTX 3060 Laptop GPU (VSync-capped 60 fps).
- Cast's seated Hesham foot rig inside the Prison Van sits near `z≈-2.78`, slightly outside District's rear hull plane (`z=-2.70`); District's `Steel_RearApron` is kept flush at `-2.67` so `Plate_R` (`مصر ٩٠٥١٨`) and `BrakeL/R` stay completely unobstructed.
- Environmental room tones are procedural mono WAV syntheses rather than field recordings.
- Outer neighborhood apartment blocks retain economical modular silhouettes outside the primary Market/Mill/Ferry sequences.
- Temporary `Assets/LocalTest/` capture harness was removed cleanly before the final `FerryBuild.Verify` build.
