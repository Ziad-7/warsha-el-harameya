# Action unit · The Last Ferry, Phase 2

## Play

Use Unity 6000.7.1f1 and the integrated Assets/Director/LastFerry.unity scene. Press Play, start a new game and watch the opening or hold Space to skip. Press E at the passenger door. Look across the road for the morning shift. Try the taxi beside the pavement, then the coach to compare braking. Do not regenerate the prefab with the old local course launcher.

- Mouse looks. WASD moves, Shift sprints, left Ctrl crouches and Space jumps or vaults.
- E takes supplies and enters or leaves a stopped car. Hold E for one second beside the rear doors at (42,12). The payroll near (-20,73) is optional. X stows it. Taking a car stows it too.
- Left mouse fires, right mouse aims, R reloads. Use 1–3 for the pistol, mill carbine or market shotgun once collected.
- Q draws the torch, then cycles radio, dressing and pry bar. F uses the selected tool. Aim the radio at open ground. Wait for the dressing to finish. Face a Pry_ or Crowbar_ collider within reach to lever it open. G returns to the previous gun. Switching during the dressing cancels the heal and preserves stock.
- W and S accelerate, brake and reverse. A and D steer, Space applies the handbrake, H switches headlights and B switches wipers. V toggles the seated driver view. Mouse look recenters while moving. Stop to let Hesham board before leaving. Head east along the corniche to the ferry near (208,72). On foot wait on deck for Hesham. Director owns pause and map input.

## Integration

Director instantiates Resources/Film/Action after District and Cast with FilmLink.View already assigned. One shared camera and listener. Leave ActionRig.Controls null for ordinary input. Use legacy axes Horizontal, Vertical, Mouse X and Mouse Y with Both input enabled. Apply sensitivity, fieldOfView, reducedMotion, reducedFlashes and captions through ActionRig. Ready prepares equipment, Play binds the street once, and pause freezes simulation. Recreate modules for each new game or Continue. Set Rescued, CaseTaken and Alarm before Play and send CheckpointRestore. Director owns timers, save keys, phase changes and outcomes.

OnEnable registers Player, EscortTarget, HandsRoot and DriverPose. TargetL and TargetR are wrist targets. Preserve HeroCar and ZiadEyes through the handoff. Cast owns all bodies. Sample DriverPose at SeatFL after Action Update. VehicleEnter precedes DriverViewCabin or DriverViewExternal. On exit the external mode clears before VehicleExit. Cast should use SeatFR and CompanionAboard for Hesham. Stop for three seconds if the passenger route is blocked, six if separated by more than 35 m. Both participants are required on the ferry. ToolTorch, ToolRadio, ToolBandage and ToolCrowbar signal selection. ToolUse signals success. ToolStowed clears the pose.

Supply ground-pivot inactive templates facing +Z with socket names from Briefs/04-Action.md. Patrol, Cover and Parking use direct children. LaneNodes and Pedestrians contain ordered route groups. Optional StreetStops uses Vendor_, Queue_, Workshop_ and Wait_ children. Baseline fallback walks cover the boulevard and mill. Roads.cs adjusts the shared x=76 routes and south stop only in the cached circuit, leaving District transforms intact. Unity also warns that Cylinder12, FerryHull and JerseyBarrier rely on automatic collider baking. Review those offsets when replacing LoopEast and LoopWest. The serialized caps are 24 civilians, 10 traffic and 16 parked. One usable bay near the van takes priority, even with a zero parking budget. Reduce civilianBudget and trafficBudget on the prefab for slower machines. Guard reinforcement is capped at two. Actors and cars are reused within each session. The simulation uses local steering and does not require a baked navmesh.

## Local verification

All paths below are relative to Logs/Phase2 on the development machine. Captures, test code and binaries stay local. Seed 517, 20 Hz capture clock, real integrated District and Cast. Scripted IControls input with staged positions at landmarks. No complete manual playthrough or uninterrupted city traversal is claimed.

| Check | Expected | Observation | Evidence |
| --- | --- | --- | --- |
| Passenger exit | See pedestrians and moving traffic | Baseline had 3 civilians and 5 traffic. First density run had 24 and 10. At 0.9 s the visible count rose from 1 to 4 using a viewport and line test. Traffic in the frustum was 1 in both. | reference.log, city.log, city-street.jpg |
| Street endurance | No persistent jam | First pass ended with all 10 stopped. Separated opposing lanes and cleared the hero stop. All 120 follow-up samples had zero cars stalled over 5 s. | city2.log, city2-market.jpg, city2-mill.jpg |
| Driving | View toggle, reverse, wall clearance | Sedan, taxi, pickup, coach and van reached 9.42–11.70 m/s under the same input. Test wall reduced boom to 3.62 m. | ride2.log, ride2-*Cabin.jpg, ride2-*Rear.jpg, ride2-*Reverse.jpg |
| A opening | Train and recognition before handoff | Full opening sampled at 31 and 39 seconds. Quiet one-second release with payroll left behind. | quiet-crossing.jpg, quiet-recognition.jpg, quiet-rescue.jpg |
| B recovery | Restore case, alarm and rescue | Entered the sedan at (34,28) with E and confirmed boarding. Paused at 32 km/h, V ignored, position unchanged. | loud.log, loud-aboard.jpg |
| B ferry | Both aboard, replay clears flags | Staged car on corniche at x=162 then drove continuously onto ferry. Results with case and alarm, replay returned to passenger with all three flags clear. | loud-drive.jpg, loud-outcome.jpg, loud.log |
| A ferry | No case or alarm, both on foot | Initially overshot the deck trigger. Improved close following. Repeated full opening, crouched approach and release, staged Ziad near the ramp and let escort recovery catch up and sprinted from x=174. Finale began at x=205.30 with Hesham at x=203.15, then Results. | finalA.log, finalA-ramp.jpg, finalA-results.jpg |
| B player | Alarm without forcing detection, checkpoint and replay | Shot after pickup. A guard raised Alarm on approach. Simulated PlayerDown, restored all three flags, drove onto the ferry and started a clean game. | finalB.log, finalB-results.jpg |
| Impacts | Stop, damage, escape and swap | Staged 3 and 12 m/s hits reduced integrity to 96.28 then 77.51. Blocked side exit found standing space. Forced zero integrity dismounted. Entering a taxi recovered the chase preference. Optional Wait_ stop registered. | impact.log |

The earlier loud editor run injected an alarm and a defeat. Use finalB.log for the guard-generated alarm. Both story tests use Director.Load and pause via the local harness. The checkpoint uses a separate review key. The initial approach, checkpoint car, and ferry starts were staged. The stress loop advances street systems in batches of 50 steps at 0.05 seconds with rendering between batches. This is a logic stress test. Do not use its tick rate as a frame rate.

### Windows player measurements

Windows x64 development build, D3D11, 1920×1080, RTX 3060 Laptop GPU, Ryzen 7 5800H. Each stationary sample uses 75 warmup frames and 360 timed frames with the capture clock disabled, VSync off and profiler active. See render.log and render-boulevard.jpg or render-market.jpg. These are short whole-scene measurements. Hidden-window tests returned black frames and no draw calls, so their timings were discarded.

| Area | FPS | Main thread ms | GPU ms | p95 ms | Worst ms | Draw calls/frame | GC bytes/frame | Unity allocated MiB |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Boulevard | 167.6 | 5.92 | 2.57 | 11.13 | 13.78 | 5424 | 2324 | 259 |
| Market | 235.4 | 4.21 | 1.55 | 7.50 | 11.58 | 2019 | 2128 | 259 |

The boulevard draw count warrants a batching review with District. No equivalent baseline player trace or GTX 1660 SUPER measurement was taken. The editor density comparison covers initial visibility only. No claim of a whole-route performance improvement.

### Additional checks

- kit720.log and kit720-prop0.jpg through kit720-prop3.jpg cover the torch obstruction fixture and clear beam, two radio placements followed by empty inventory, full-health refusal, interrupted treatment at 41 HP with one dressing retained, successful treatment to 87 HP, invalid pry target and ToolUse at (27.88,1.77,-24) on the mill gate. Tool prompts were moved below the subtitle strip in the final layout pass. See hud-tool.jpg and hud-drive.jpg for the 720p layout and speed display.
- kit720.log samples 5 visible civilians at 0.9 seconds and 4 at 30.6. The 27 one-second samples after the initial interval ranged from 1 to 7 with a mean of 4.81. Visibility is a ray to the upper body through the camera frustum within 95 m. The vehicle count uses frustum only.
- endurance.log and endurance-convoy*.jpg cover 6,000 synthetic 50 ms driving steps with pedestrians and traffic running, 30 reverse cycles and 1,263.7 m accumulated on a short straight near the opening. All 12 samples showed zero vehicles stalled over five seconds. This tests repeated direction changes and view switches, with no measure of continuous cross-city navigation or stuck pedestrians.
- impact.log used temporary walls, forced integrity and an injected Wait_ anchor. Compare its 25 stops with 24 on the unmodified street. Stock Cast still leaves the external driver body absent. Check the seated silhouette and grips when Cast implements the new signals. Recheck traffic clearance when the new District roads and railway arrive. Handbrake turns under roofs, uninterrupted stealth from the very start, long-term pedestrian deadlocks and every redirected route remain manual integration checks.

### Reproduction on this computer

Local development only. Assets/LocalTest/Editor/PhaseTest.cs builds the integrated scene via FerryLab.PhaseTest.Build. Assets/LocalTest/PhaseLab.cs is gated to editor or development builds and requires an explicit -phaseLab argument. Open Builds/Phase2/Street.exe without flags for ordinary play. For scripts, use a visible window, -force-d3d11 -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -phaseLab NAME -logFile "ABSOLUTE_PATH_TO_LOGS/Phase2/NAME.log" and one of the following sets of switches. Supply a fresh NAME each time.

- A uses -story -full. B uses -story. The harness sets the skip flag on B, calls Director's checkpoint load and simulates PlayerDown.
- Use -stress for the static street test, -convoy for the driving stress, -ride for all five classes, -stops -crash for fixture tests, -count -kit for the tool and visibility pass, or -perf at 1920×1080 for the frame samples.
- For the editor camera-only captures use -executeMethod FerryLab.PhaseTest.Play with the same test switches and log path in batch mode with graphics. Avoid concurrent instances of the same project. Only ActionUnit belongs in the branch history.
