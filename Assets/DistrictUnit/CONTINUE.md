# District Unit · El-Marsa (December 2006)

## Deliverable
- Production prefab: `Assets/DistrictUnit/Resources/Film/District.prefab` (load with `Resources.Load<GameObject>("Film/District")`).
- Self-contained dependencies: all scripts, shaders, textures, meshes, materials, audio WAVs, and URP Volume profile live exclusively under `Assets/DistrictUnit/`.
- No external asset packs, no networking, no duplicate gameplay simulation, no extra live `Camera` or `AudioListener`.

## Completed Features
- **El-Marsa District Architecture & Layout (`x -240..240, z -165..165, y=0`)**:
  - **Opening Boulevard (`z = -115`, 12 m wet asphalt)**: 3–5 story Egyptian ochre/cream apartment blocks, recessed balconies with iron railings, hanging laundry, rooftop water tanks, TV antennas, shopfront shutters, awnings, sodium gooseneck streetlamps, Menatel 2006 payphone booth, sagging utility cables, yellow-and-black painted curbs.
  - **Railway Crossing (`x = -94`) & Steel Truss Overpass (`x = -56`, 6.2 m clearance)**: Twin tracks, wooden ties, guard booth, animated crossing barrier arms (`20..24s` down, `35..39s` up), green↔red railway signal mast (gentle warning pulse honoring `reducedFlashes`), yellow ENR diesel locomotive & 4 lit passenger/freight wagons crossing `26..34s`, emits `TrainPass` at `26s` and `CrossingClear` at `34s`.
  - **Route 1 — Nile Textile Mill (`Mill` at `(5, 0, -47)`)**: Red-brick weaving hall with sawtooth corrugated roof & wired glass skylights, wide north/south gates, 8 industrial textile looms with woven fabric bolts, stacked dye barrels, rising steam plumes, enterable lit loading office with manifest, accessible 2nd-level steel catwalk (`y = 3.8 m`) with south & north steel stairs, and crowbar-pryable eastern shortcut gate (`Pry_MillSideGate`).
  - **Route 2 — Wholesale Produce Market (`Market` at `(-110, 0, 34)`)**: 16 m wide central aisle beneath corrugated sheet-metal canopy on steel columns, wooden produce stalls with striped awnings & colorful crates, wooden handcarts, hanging tungsten bulbs, enterable Market Foreman's Office, metal service stairs up to a `y = 3.8 m` overlook, and crowbar-pryable alley shortcut (`Pry_MarketAlleyDoor`).
  - **Customs Weigh Station (`Payroll` at `(-20, 0.06, 73)`) & Flashback Freight Office (`(-10, 2, 65)`)**: Drive-over steel weighbridge framed by concrete curb flush on Riverside Road, two-story enterable Freight Office with wooden stairs up to the `y = 2.0 m` flashback room containing wooden desk, cassette recorder prop, December 2006 wall calendar (Dec 14 circled in red), shipping manifest, and warm lamp.
  - **Bonded Customs Yard (`VanStop` at `(45, 0, 12)`, `VanDoor` at `(42, 0, 12)`)**: Stacked shipping containers, concrete Jersey barriers, floodlight towers casting warm sodium pools, enterable Customs Gatehouse, diesel generator shed, wide vehicle exits west & north to Riverside Road, and guaranteed parked escape vehicles nearby.
  - **Riverside Corniche (`z = 72`), Docks & Operational Ferry (`Ferry` / `FerryDeck` at `(208, 0, 72)`)**: Both `Quay_Wall` and `Quay_Coping` split cleanly around `z = 66..78` so vehicles drive completely flush from Corniche across the 10 m steel bow ramp onto `FerryDeck`; raised pedestrian gangway, animated mooring ropes, moored Nile feluccas, enterable Ferry Ticket Office, twin red-and-slate funnels silhouetted from `CarStart`, animated Nile river shader (`Harameya/ElMarsaWater`), and far-shore Cairo/minaret parallax skyline.
  - **Enterable/Sheltered Zones (8)**: `CornerGrocer`, `AutoWorkshop`, `TextileMill`, `MarketArcade` (sheltered exterior), `MarketOffice`, `FreightOffice`, `CustomsGatehouse`, `FerryTicketOffice` — each with a real Unity `AudioReverbZone` (`Hangar` / `Alley` / `Room`).
  - **Urban Infill, 2006 Street Detail & LODs**: Brick/ochre/cream industrial blocks, tilted rooftop parabolic satellite dishes, split AC compressor boxes under balconies, rusted vertical drainpipes, sidewalk bollards, municipal trash bins, stacked wooden pallets, warm festoon bulb cables across the produce market aisle, and Nile Corniche date palms. **`40` `LODGroup`s** cover vehicles, apartment blocks, and infill warehouses.
- **20 PBR Surface Texture Sets & 18 Authentic RTL Egyptian Arabic Signboards**:
  - Generated via `Assets/DistrictUnit/Editor/GenerateTextures.ps1` + `signs.json` (albedo, Sobel normal, metallic/smoothness mask, emissive window masks).
  - Properly shaped connected Arabic signage with weathering drips/bolts (`شارع المرسى الرئيسي`, `خطر · مزلقان سكة حديد`, `شركة النيل للغزل والنسيج`, `سوق المرسى للجملة`, `الدائرة الجمركية — ساحة الإيداع`, `ميزان البسكول الجمركي`, `مكتب الشحن والتخليص`, `مرسى المعدية النيلية`, `بقالة أبو كريم`, `ورشة الحاج سيد للميكانيكا`, `صيدلية المرسى`, `ميناتل · تليفون عمومي`, `ديسمبر ٢٠٠٦`, `بيان شحن جمركي رقم ٤١٨`, `معدية المرسى ٤`, plus private/taxi/customs 2006 license plates).
- **5 Detailed Sculpted Vehicle Templates** (inactive, forward `+Z`, ground pivot `y = 0`, zero Rigidbodies, solid watertight chassis + fender flares + flush doors + matte worn hubcaps + interiors/dash/gauges/mirrors/wipers/headlights/brake lights/plates):
  - `SedanModel` (`1.80 × 1.48 × 4.50 m`), `TaxiModel` (`1.80 × 1.48 × 4.48 m` w/ roof lamp), `VanModel` (`2.00 × 2.45 × 5.40 m` w/ barred hinged `RearDoor` & beacon), `PickupModel` (`1.85 × 1.72 × 4.80 m` w/ wooden bed & tarp), `CoachModel` (`2.25 × 2.75 × 6.80 m` w/ roof rack).
  - Complete required sockets verified: `SeatFL/FR/RL/RR`, `EyeFL/FR`, `DoorFL/FR/RL/RR`, `WheelFL/FR/RL/RR`, `Steering`, `WiperL/R`, `HeadL/R`, `BrakeL/R`, `RearGlass`, and `RearDoor` (on `VanModel`).
- **Lighting, Weather & Spatial Audio**:
  - `ElMarsaSky.shader` (URP procedural overcast predawn-to-dawn skybox) and `ElMarsaWater.shader` (ripples, Fresnel sky/dawn reflection, shore foam, ferry wake).
  - `DistrictLighting`: predawn-to-dawn progression, crossing signal & warning lamps (`reducedFlashes` supported), turning convoy truck flicker, distance-culled practical lights, `Low`/`Medium`/`High` quality tiers.
  - `DistrictWeather`: camera-following near/far rain, puddle splashes, mill steam plumes, overhead shelter & vehicle-cabin occlusion, wet asphalt normal shimmer (`_BumpMap` UV drift), quality-tier rain rate scaling (`35%` / `70%` / `100%`), lightning + delayed thunder.
  - `DistrictAudio`: 13 original procedural seamless WAV clips (`Assets/DistrictUnit/Audio/`), organic pitch/gust loop variation, smooth crossfading across street / sheet-metal roof / car-roof rain, real `AudioReverbZone`s (`Hangar`/`Alley`/`Room`), and raycast + directional look-away occlusion across doorways and walls.

## Director Integration Instructions
1. Instantiate `Resources.Load<GameObject>("Film/District")` at world origin **before** `Cast` and `Action`.
2. Ensure the single active `Camera` has `UniversalAdditionalCameraData.renderPostProcessing = true`, `allowHDR = true`, and `volumeLayerMask` including layer 0 (`Default`).
3. Use Forward+ URP (`PC_RPAsset` / `PC_Renderer`) with HDR enabled so ACES tonemapping, subtle Bloom (`threshold = 1.05, intensity = 0.28`), Vignette (`0.18`), ColorAdjustments (`postExposure = 0.95`), and SplitToning from `Assets/DistrictUnit/Settings/DistrictVolumeProfile.asset` render properly.
4. Keep `FilmLink.View` assigned; `DistrictLighting`, `DistrictWeather`, and `DistrictAudio` track `FilmLink.View.transform`.
5. Call `FilmLink.Begin()` once after all `Awake`/`OnEnable` registrations, then drive `FilmLink.ShotTime` during `Intro` (`0..60 s`) and `Finale` (`0..16 s`). `DistrictDirector` is seek-safe and emits `TrainPass` (`>=26 s`) and `CrossingClear` (`>=34 s`).
6. Wire Director's `reducedFlashes` toggle to `DistrictLighting.reducedFlashes` and quality dropdown to `DistrictLighting.ApplyQualityTier(DistrictQualityTier)`.
7. `Ferry` anchor stays stationary at `(208, 0, 72)` during `Play`; `FerryDeck` smoothly translates east (`~21.4 m` by `t = 4.5 s`) and raises its bow ramp during `Finale`.

## Registered `FilmLink` Anchors
| Anchor | Coordinate (x, y, z) | Notes |
|---|---|---|
| `Spawn` | `(-122, 0, -117)` | Clear exit south of HeroCar |
| `CarStart` | `(-123, 0, -115)` | Yaw 90° facing east |
| `Mill` | `(5, 0, -47)` | South gate courtyard |
| `Market` | `(-110, 0, 34)` | Wide central market aisle |
| `Payroll` | `(-20, 0.06, 73)` | Steel weighbridge platform |
| `VanStop` | `(45, 0, 12)` | Yaw 90°, bonded yard center |
| `VanDoor` | `(42, 0, 12)` | Clear rescue interaction point |
| `Ferry` | `(208, 0, 72)` | Stationary departure trigger |
| `FerryDeck` | `(208, 0, 72)` | Animated ferry root (moves east in Finale) |
| `LaneNodes` | 2 closed loops | `LoopEast`, `LoopWest` on 12 m roads |
| `Parking` | 16 clear bays | Index `% 4` cycles Taxi, Pickup, Coach, Sedan |
| `Patrol` | 10 points | All `> 28 m` from `Spawn` |
| `Cover` | 20 points | Behind Jersey barriers, containers, looms |
| `Pedestrians` | 3 closed loops | Market, Corniche, Boulevard sidewalks |
| `SedanModel` / `VanModel` / `TaxiModel` / `PickupModel` / `CoachModel` | Inactive templates | Complete socket hierarchies |

Surface child name prefixes: `Asphalt_`, `Steel_`, `Wood_`, `Mud_`, default concrete/stone. Pryable shortcuts: `Pry_MillSideGate`, `Pry_MarketAlleyDoor`.

## Performance & Audio Measurements
- **Scene Stats (`Logs/District/verify.txt`)**: `2,164` renderers, `33,234` triangles, `129` unique materials, `59` lights (1 directional shadow-casting key light; practical lights distance-culled with no shadows), `40` `LODGroup`s, `8` `AudioReverbZone`s, `0` `Default-Material` renderers.
- **Quality Tier Benchmarks (`Logs/District/performance.txt`, Play-mode batchmode)**:
  - `Low`: `activeLights=6`, `rainScale=35%`, `volEnabled=False`, `avgFrame=0.48 ms`
  - `Medium`: `activeLights=6`, `rainScale=70%`, `volEnabled=True`, `avgFrame=0.41 ms`
  - `High`: `activeLights=10`, `rainScale=100%`, `volEnabled=True`, `avgFrame=0.40 ms`
- **Audio Levels (`Logs/District/audio_levels.txt`, 22050 Hz Mono 16-bit PCM)**: All loop beds normalized between `-8.0` and `-7.1 dBFS` peak (`-25.4` to `-12.9 dBFS` RMS); `ferry_horn` peak `-5.0 dBFS`. Leaves ample headroom for dialogue and gunfire.
- **Acoustic Doorway & Look-Away Transitions (`Logs/District/acoustics_test.txt`)**:
  - Open boulevard: `street=0.291, metal=0.000, car=0.000, rainLPF=16500 Hz, loomLPF=863 Hz, loomGain=0.33`
  - Outside Mill south: `street=0.291, metal=0.000, car=0.000, rainLPF=16500 Hz, loomLPF=974 Hz, loomGain=0.51`
  - Mid-doorway facing IN: `street=0.042, metal=0.229, car=0.000, rainLPF=2400 Hz, loomLPF=1063 Hz, loomGain=0.52`
  - Mid-doorway looking AWAY (180°): `street=0.042, metal=0.229, car=0.000, rainLPF=2400 Hz, loomLPF=926 Hz, loomGain=0.32`
  - Re-entered inside Mill: `street=0.042, metal=0.229, car=0.000, rainLPF=2400 Hz, loomLPF=1200 Hz, loomGain=0.52`
  - Market metal canopy: `street=0.125, metal=0.302, car=0.000, rainLPF=3400 Hz`
  - Inside Freight Office: `street=0.055, metal=0.000, car=0.000, rainLPF=1250 Hz`
  - Inside Vehicle Cabin: `street=0.073, metal=0.000, car=0.250, rainLPF=1750 Hz`

## Verified Test Results
- **Unity 6000.7.1f1 Prefab Verifier (`Logs/District/verify.txt`)**: **0 failures** (all 19 anchors/templates, `0.000 m` coordinate error, all 5 vehicle socket sets complete, all 5 player capsule checks clear).
- **Untouched `Action.prefab` Full Play-Mode Integration (`Logs/District/integration_test.txt`)**: **21/21 PASS, 0 failures** — `TrainPass` (`t=26.5 s`), `CrossingClear` (`t=34.5 s`), `HeroCar` passenger handoff matching `ZiadEyes`, `ExitCar`, `Mill` & `Market` route ground/capsule clearance, continuous flush ferry bow ramp & deck (`x=180..212`), real **Crowbar pry** opening `Pry_MillSideGate` (`yaw=85, colEnabled=False`), real **`CaseTaken`** pickup at `Payroll`, real `Hold E` **`Rescue`** (`1.00 s`), **real vehicle drive** along Corniche & ferry bow ramp triggering **`FerryReached`** (`x=204.2, t=3.80 s`), `Finale` `FerryDeck` departure (`21.4 m`), mid-doorway look-away attenuation (`0.32 < 0.52`), and `LODGroups (40)` / `AudioReverbZones (8)`.
- **Visual Captures (`Logs/District/Captures/01..14.png` + `10_overview_el_marsa_labeled.png`)**: Includes Play-mode walking frames in Mill (`12`) & Market (`13`), driving onto Ferry bow ramp with wipers/lights (`14`), and labeled overview distance map. Final scorecard: all 6 axes **4/5**.

## Known Limitations / Remaining Polish
- Procedural audio loops are synthesized mono clips; a dedicated sound pass with recorded Cairo ambience and real steam hiss would elevate realism further.
- Secondary infill blocks use clean low-poly architectural silhouettes.
- Wet puddles use animated normal shimmer + smoothness masks rather than planar reflections.
- Full manual keyboard/mouse playthrough with final Cast & Director modules remains to be checked at integration.
