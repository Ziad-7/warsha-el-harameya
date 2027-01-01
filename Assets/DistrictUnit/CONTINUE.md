# District Unit · El-Marsa (December 2006) — Phase 2

## Deliverable
- Production prefab: `Assets/DistrictUnit/Resources/Film/District.prefab` (load with `Resources.Load<GameObject>("Film/District")`).
- Branch / worktree: `phase2/district` (`D:\GitHub Repos\03-District-Phase2`), built cleanly on baseline `6b8a347`.
- Self-contained dependencies: all scripts, shaders, textures, meshes, materials, audio WAVs, and URP `DistrictVolumeProfile.asset` live exclusively under `Assets/DistrictUnit/`.
- Preserves baseline integration fixes from `6b8a347` (`DistrictAudio.cs` resets `inVehicle = false` on `Phase.Finale` and `CheckpointRestore`; `DistrictDirector.cs` calls `weather.SetInVehicle(false)` on `CheckpointRestore`).
- No extra live `Camera`, no extra `AudioListener`, no duplicate SSAO/motion blur, no duplicate traffic/NPC simulation.

## Phase 2 Summary ("El Marsa Wakes Up")
1. **`DistrictVolumeProfile.asset` Subasset Persistence Fix**:
   - Baseline serialized 5 `- {fileID: 0}` null component references (`Valid=0, Null=0, YAML zero-refs=5`).
   - Fixed `DistrictMaterialLib.BuildVolumeProfile()` to purge old subassets, create each `VolumeComponent` with `hideFlags = HideFlags.HideInHierarchy`, call `AssetDatabase.AddObjectToAsset(c, profile)`, use `.Override(...)`, save, and force reimport.
   - Calibrated restrained predawn ACES grade: `Tonemapping(ACES)`, `Bloom(threshold=1.18, intensity=0.24, scatter=0.62)`, `Vignette(0.20, smoothness=0.45)`, `ColorAdjustments(postExposure=0.25, contrast=10, saturation=-4)`, `SplitToning(cool slate shadows / warm amber highlights, balance=-6)`.
   - Verified `Valid=5, Null=0, YAML '- {fileID: 0}' count=0` after double rebuild, fresh Unity reopen, **and** inside the standalone Windows player build (`DistrictBench.exe`).
2. **All 5 Vehicle Templates Overhauled (`DistrictVehicleBuilder.cs` & `DistrictMeshBuilder.cs`)**:
   - Added procedural hollow torus `SteeringRing` mesh with outward normals and 3-spoke open-top layout so backlit analogue dials are unobstructed.
   - Added driver-facing backlit `sign_gauges` (RPM, KM/H, fuel, temp, odometer `248917`) and `sign_radio_deck` (`FM 98.2` cassette radio), air vents, center console, gearstick, handbrake, sun visors, rearview mirror + stem, headrests, door interior trim/handles, double-sided glass, rubber seals, bonnet seams, mudflaps, and Taxi meter / side stripe.
   - Fixed `VanModel` cab bulkhead placement behind front seats (`z=-0.18f`), added wooden prison benches + subtle warm `CellDome` light strip, and built a **true open steel rear-window aperture** from `Steel_RearBottom`/`Steel_RearTop`/`Steel_RearLeft`/`Steel_RearRight` (no opaque `Steel_RearPanel`, keeping `CastDirector.OpenRearWindow()` cleanly compatible and bars at `±0.25, ±0.46` clear of Hesham's face).
   - Verified all required sockets (`SeatFL/FR/RL/RR`, `EyeFL/FR`, `DoorFL/FR/RL/RR`, `WheelFL/FR/RL/RR`, `Steering`, `WiperL/R`, `HeadL/R`, `BrakeL/R`, `RearGlass`, and `VanModel.RearDoor`), zero Rigidbodies, inactive templates.
3. **All 7 Areas Rebuilt + New PBR Textures, Decals & Authentic RTL Arabic Signage**:
   - Added 5 new PBR surface sets (`plaster_terracotta`, `plaster_sage`, `concrete_unfinished`, `tile_shopfloor`, `pavement_slab` albedo/normal/ms) + `asphalt_oil_stain.png` decal, 2 instrument textures (`sign_gauges`, `sign_radio_deck`), and 9 RTL Arabic signs/ads (`sign_bakery`, `sign_microbus`, `sign_repair`, `sign_mill_shift`, `sign_timetable`, `sign_tea_ad`, `sign_soap_ad`, `sign_coach_route`, `sign_container_a`).
   - Fixed Unity Quad sign orientations across the entire district (`-Z` front normal).
   - **A. Opening Boulevard**: varied multi-plaster facades, paved sidewalks, **El-Marsa Bakery bread queue** (`sign_bakery`, glowing fluorescent tube, bread rack, flour sacks), kiosk & painted fill wall, **Auto Mechanic apron props** (tires, tool cart), period tea/soap ads, oil stain decals, soft additive lamp haze cones.
   - **B. Railway & Overpass**: trackside retaining walls, keeper's booth **tea glass + saucer on lit sill**, X-braced steel overpass (`6.18 m` clearance) with `OverpassUnderpass` `InteriorZone` + `AudioReverbZone`.
   - **C. Produce Market**: unloading bay (pallet ramp, sugar sacks, hanging steel scale), vertical steel posts supporting all festoon wires (zero floating wires), varied awnings, outward-facing Arabic market arches.
   - **D. Textile Mill**: **28 m tapered brick smokestack landmark** with iron bands, aviation beacon & rising steam plume; shift gate (`sign_mill_shift`) + timecard rack; open A-frame looms with rollers, fabric bolts, overhead drive shafts, belts, cotton bales, and worker lockers.
   - **E. Freight Office & Bonded Yard**: covered dry walkway canopy, stenciled shipping containers (`sign_container_a`), caged generator lamp, painted retry car bay lines (`Bay_03`), warm rear rescue fill light behind `VanDoor`.
   - **F. Corniche & Ferry**: **full dark-iron harbor gantry** spanning the quay road (`5.03 m` clear under beam) carrying `Sign_Ferry`, timetable board (`06:00` highlight), harbor customs shed, waiting benches, quay rails, wheelhouse mullions, radar mast, lifebuoys, twin cranes & enriched east-bank Cairo skyline.
   - **G. Side Streets & Storytelling Pockets**: paved alleys, **Microbus Lay-by** (`sign_microbus`, conductor stool), **Abu Tarek Cassette Repair Stall** (`sign_repair`, lit workbench, cassette deck & speaker), **Quiet Tea Courtyard** (checkered tile, corner lantern, brass tray, amber tea glasses, folded newspaper), full west/north/south backdrop containment, and **3 `OnAwake` `ReflectionProbe`s** (zero per-frame cost, no live camera).
4. **Lighting, Water & Audio Polish**:
   - Lifted predawn ambient/sky tones (`DistrictPalette.cs`, `DistrictLighting.cs`) and softened `asphalt_wet` (`bumpScale<=0.24, smoothness=0.52`), `pavement_slab` (`bumpScale<=0.32, smoothness=0.38`), and `VanGlassMat` (`smoothness=0.55`).
   - Recalibrated `ElMarsaWater.shader` Fresnel tint from muddy red to cool steel-blue Nile reflections with subtle eastern dawn horizon glow.
   - Added 3 subtle opening-business audio emitters in `DistrictAudioGen.cs` / `DistrictAudio.cs` (16 total WAVs, `-9.3` to `-5.0 dBFS` peak): `bakery_oven`, `workshop_clink`, `ferry_idle`.

## Director Integration & World Data Contract
1. Instantiate `Resources.Load<GameObject>("Film/District")` at world origin **before** `Cast` and `Action`.
2. Ensure the single active camera has `renderPostProcessing = true`, `allowHDR = true`, and `volumeLayerMask` including layer 0 (`Default`).
3. Wire `DistrictLighting.reducedFlashes` and `DistrictLighting.ApplyQualityTier(DistrictQualityTier)`.
4. Exact contracted coordinates preserved (`0.000 m` error): `Spawn(-122,0,-117)`, `CarStart(-123,0,-115)`, `Mill(5,0,-47)`, `Market(-110,0,34)`, `Payroll(-20,0.06,73)`, `VanStop(45,0,12)`, `VanDoor(42,0,12)`, `Ferry(208,0,72)`, `FerryDeck(208,0,72)`.

| `FilmLink` Group | Phase 2 Count | Notes |
| --- | ---: | --- |
| `LaneNodes` | 5 closed loops | `LoopEast`, `LoopEastCounter`, `LoopWest`, `LoopGrand`, `LoopMarketService` |
| `Pedestrians` | 10 closed loops | Market, Corniche, Boulevard, BakeryQueue, MillShift, FreightYard, EastAlley, WestAlley, FerryWait, MicrobusSidewalk |
| `Parking` | 24 oriented bays | First 12 prioritize Action budget incl. guaranteed retry car at `Bay_03 (34,0,28)` |
| `Patrol` / `Cover` | 10 / 20 | All clear of `Spawn` |
| `StreetStops` | 22 direct children | Prefixes `Vendor_`, `Queue_`, `Workshop_`, `Wait_` with facing rotations |
| `MapStreets` | 8 road centerlines | Ordered world-space child points; zero colliders/renderers |
| `MapBlocks` | 26 footprints | Oriented flat markers, local X/Z scale in metres, unit-scale root; zero colliders/renderers |

## Verification Evidence (`Logs/Phase2/` & `Logs/District/`)
- **Prefab Verifier & Real Physics Clearance Sweeps (`Logs/District/verify.txt`)**: **0 failures**
  - Scene stats: `2,762` renderers, `42,366` triangles, `174` unique materials, `77` lights, `11` interior zones (`AudioReverbZone`s), `2` pry shortcuts (`Pry_MillSideGate`, `Pry_MarketAlleyDoor`, both enabled `BoxCollider`s), surface prefixes (`Asphalt=True, Steel=True, Wood=True`).
  - `All 5 LaneNodes closed loops Coach-clear (0 hits)` (swept every `3.0 m` incl. closing segments).
  - `Ferry drive-on continuous Coach-clear & flush ground (hits=0, gaps=0)` (`x=172..206, z=72`).
  - `All 10 Pedestrians closed loops capsule-clear (0 hits)` (swept every `2.5 m` incl. closing segments).
  - `All 24 Parking bays clear for i%4 vehicle footprints (0 hits)` (`Taxi`, `Pickup`, `Coach`, `Sedan`).
  - `All 22 StreetStops prefixed & capsule-clear (bad=0, blocked=0)`.
  - `DistrictVolumeProfile valid=5, null=0`, `Overpass clearance 6.18 m`, `VanModel` open rear aperture verified.
- **Reopened Editor & Player `DistrictVolumeProfile` Audit**:
  - Editor (`Logs/Phase2/volume_audit.txt`): `Valid=5, Null=0, YAML '- {fileID: 0}' count=0`
  - Standalone Windows Player (`Logs/Phase2/performance_report.md`): `Loaded=True, Valid=5 (Tonemapping, Bloom, Vignette, ColorAdjustments, SplitToning), Null=0`
- **Audio Levels (`Logs/District/audio_levels.txt`)**: 16 WAVs (22050 Hz Mono 16-bit PCM), peaks `-5.0` to `-9.3 dBFS`.
- **Live Standalone Player Audio Occlusion (`Logs/Phase2/performance_report.md`)**:
  - `Boulevard Exterior`: `StreetVol=0.291, MetalVol=0.000, CarVol=0.000, LPF=16500 Hz, LoomLPF=11309 Hz`
  - `Overpass Underpass`: `StreetVol=0.137, MetalVol=0.000, CarVol=0.000, LPF=2200 Hz, LoomLPF=11309 Hz`
  - `Textile Mill Inside`: `StreetVol=0.042, MetalVol=0.229, CarVol=0.000, LPF=2400 Hz, LoomLPF=1039 Hz`
  - `Market Arcade`: `StreetVol=0.125, MetalVol=0.302, CarVol=0.000, LPF=3400 Hz, LoomLPF=1039 Hz`
  - `HeroCar Cabin`: `StreetVol=0.073, MetalVol=0.000, CarVol=0.250, LPF=1750 Hz, LoomLPF=1039 Hz`
- **Before/After, Review Passes & Continuous Traversal**: `Logs/Phase2/baseline_audit.md`, `Logs/Phase2/review_passes.md`, `Logs/Phase2/runs_A_B_comparison.md`, `Logs/Phase2/Before/*.png` (22 shots), `Logs/Phase2/After/*.png` (incl. `map_alignment.png`, `veh_*`, `pocket_*`, `dawn_*`), and **16 continuous street-level traversal frames** (`Logs/Phase2/Traversal/step_00..15.png`).

### Standalone QA Player (`Builds/Review/Ferry.exe -ferryCheck`, 1920x1080 D3D11)
See full location-by-location table in `Logs/Phase2/runs_A_B_comparison.md`:

| Check | Run A (`ferry_qa_runA_final.log`) | Run B (`ferry_qa_runB_final.log`) |
| --- | --- | --- |
| Build (`FerryBuild.Verify`) | PASS (exit 0) | reused identical build |
| `load` & 7 actor scans | PASS (7/7) | PASS (7/7) |
| Camera handoff `MATCH` | `m 0 deg 0 fov 65` | `m 0 deg 0 fov 65` |
| `passenger` / `exit` / `case pickup` / `rescue` | PASS | PASS |
| `checkpoint` / `restore` | PASS | PASS |
| `CAR nearest` / `CAR aboard` | `17.09 m (34,0,28)` / `True` | `17.09 m (34,0,28)` / `True` |
| `departure` / `results` / `replay` | PASS | PASS |
| `rescue without payroll` / `second departure` / `second ending` / `complete` | PASS | PASS |

### Unthrottled 1080p Standalone Performance (`DistrictBench.exe`, `ProfilerRecorder`)
Hardware tested: **NVIDIA GeForce RTX 3060 Laptop GPU (5,994 MB VRAM, Direct3D11), AMD Ryzen 7 5800H (16 logical cores), 16,236 MB RAM**. *Note: GTX 1660 SUPER was not physically available on this machine.*

**Traversal (240 frames / tier after 30-frame warmup):**

| Quality Tier | Mean ms | Mean FPS | P95 ms | Max Spike ms | MainThread ms | DrawCalls | SetPass | Tris | GC Alloc KB | Total Alloc MB |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| High | 2.65 | 378.0 | 5.10 | 17.11 | 2.64 | 1430 | 63 | 23499 | 0.0 | 357.5 |
| Medium | 2.37 | 422.3 | 4.53 | 6.07 | 2.37 | 1429 | 62 | 23730 | 0.0 | 358.5 |
| Low | 2.11 | 473.2 | 3.94 | 12.12 | 2.11 | 1429 | 62 | 23524 | 0.0 | 361.0 |

**Stationary Busy Spots (60 frames, High tier):**

| Location | Mean ms | Mean FPS | P95 ms | Max Spike ms | DrawCalls | SetPass | Tris |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Boulevard Crossing | 2.94 | 339.7 | 4.69 | 5.43 | 3308 | 79 | 52663 |
| Bonded Yard | 1.94 | 514.6 | 2.85 | 3.23 | 1002 | 62 | 18186 |

## Rejected / Deferred Effects & Rationale
- **Planar river/puddle reflections**: Rejected — requires extra live reflection camera rendering, violating single-camera budget. Replaced with 3 `OnAwake` `ReflectionProbe`s + `ElMarsaWater.shader` Fresnel reflections + calibrated smoothness/normal masks.
- **Extra volumetric raymarching / duplicate SSAO / motion blur**: Deferred to Director — avoids duplicate global post-processing stacks. Localized additive lamp haze cones provide cheap streetlamp glow.
- **Baked lightmaps across dynamic wet/dawn timeline**: Not used — dynamic predawn-to-dawn key light and distance-culled practical lights keep sky/lighting transitions smooth with tiny runtime cost (`2.44 ms` @ 1080p High).

## Known Issues & Honest Limitations
- GTX 1660 SUPER was not tested physically; performance numbers are measured on RTX 3060 Laptop GPU (large headroom suggests strong 1080p60 margin on 1660 SUPER, but not directly verified).
- Standalone `DistrictBench.exe` measures District alone (without live Action traffic/NPCs or Cast skinning); integrated full-cast FPS is only captured via scripted `Ferry.exe -ferryCheck`.
- Backlit analogue dial cluster glow inside `Taxi`/`Pickup`/`Coach` cabins is intentionally dim/authentic 2006 orange glow; could be brighter for players on low-brightness monitors.
- `Audio` loops are procedurally synthesized mono WAV clips rather than field recordings.
- Outer city backdrop walls use economical low-poly silhouettes.
