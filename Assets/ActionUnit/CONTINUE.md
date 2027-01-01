# Action unit · The Last Ferry

## Director handoff

Instantiate the active prefab at Assets/ActionUnit/Resources/Film/Action.prefab with Resources.Load<GameObject>("Film/Action") at world origin after District and Cast. Assign FilmLink.View first. The prefab owns no camera or listener. Use the shared default assembly, Unity 6000.7.1f1, URP Lit, legacy axes Horizontal, Vertical, Mouse X and Mouse Y with Both input enabled. Director owns cursor lock, settings, timers, phase transitions, outcome flags and pause. Set the ActionRig fields for sensitivity, vertical fieldOfView, reducedMotion, reducedFlashes and captions. Leave Controls null for keyboard and mouse.

OnEnable publishes Player, EscortTarget and HandsRoot. TargetL and TargetR under HandsRoot are wrist targets. Ready prepares equipment and checks district points. Set Play after sampling the final intro pose. Action resolves HeroCar, PrisonVan, ZiadEyes, guard and civilian templates then. Preserve the hero car and both eye sockets through the handoff. Release the cast's vehicle animation in Play. Use one Begin and recreate the modules after destruction for every fresh run or retry. Reset FilmLink only after cleanup. Set Rescued, CaseTaken and Alarm before Play on restore, then send CheckpointRestore. A clear parked car near the rear doors is required for a guaranteed vehicle on retry.

Emitters use FilmLink.Send for ExitCar, Noise, Shot, Alarm, CaseTaken, Rescue, VehicleEnter, VehicleExit, PlayerDown and FerryReached. Latch outcomes in Director. Keep the ferry anchor at the departure trigger (208,72). EscortTarget follows walking breadcrumbs and SeatFR. A stationary car allows a nearby stuck escort to recover after three seconds. Wait for boarding before driving. CompanionAboard reports attachment. Arrival needs both participants within range on foot or a boarded passenger in the current car.

## District and cast dependencies

Use exact FilmLink anchor and socket names from Briefs/04-Action.md. Supply inactive ground-pivot models with positive Z forward, visual wheel and door pivots, no independent driving scripts or active dynamic rigidbodies. Ensure clear lower-body collisions and eye lines. Parking child order cycles taxi, pickup, coach, sedan. Default budgets are 12 parked plus the hero and 6 traffic cars. Include enough separated LaneNodes. Pedestrians and LaneNodes hold route roots with ordered children. Patrol, Cover and Parking hold direct transforms. Use Steel_, Wood_, Mud_ and Asphalt_ surface prefixes. Pry_ or Crowbar_ on the collider transform denotes an optional swing-away obstacle with a hinge pivot. Keep proxies and production anchor footprints clear of walls, including the case, both mill and market caches and the van rear.

Cast should bind jacketed arms to the wrist targets and provide guard and civilian shells with colliders and Speed, Alert and Down parameters. Current equipment uses procedural low-poly pieces, pooled chip effects and original synthesized mono foley. No external assets. The gear and sounds need an art and mix pass with real animations and cabin geometry.

## Controls

- Mouse looks. WASD moves. Left Shift sprints, left Ctrl crouches, Space jumps or vaults.
- E exits the introduction car, takes supplies, enters a stopped car or exits at low speed. Hold E for one second at the van. X stows the case. Entering a vehicle also stows it.
- 1–3 select the pistol, mill carbine and market shotgun after collection. Left mouse fires, right mouse aims, R reloads. Shotgun reloads one shell at a time.
- Q cycles tools. F uses torch, distraction radio, bandage or crowbar. A carried case restricts weapon choice until stowed.
- WASD steers, accelerates, brakes and reverses. Space applies handbrake, H toggles lights and B toggles wipers. Esc belongs to Director.

## Local verification

Only on the Action worktree, open Assets/LocalTest/Course.unity and press Play. The course spawns at runtime. In batch mode use the installed editor with the full worktree path, -batchmode -force-d3d11 -executeMethod FerryLab.Launch.Test and a unique -logFile under Logs. Omit -quit so Play Mode runs through completion. Default is market on foot. Use -loud for mill, payroll, rescue and car swap, or -probe for targeted checks. The local launcher regenerates the course and prefab. The local test folder and evidence are ignored by design.

- Logs/delivery-quiet.log and Logs/quiet.avi cover the quiet route. Logs/delivery-loud.log and Logs/loud.avi cover the alarm, payroll and transfer. Final ferry signals arrived on frame 2550 with 100 health and frame 2812 with 86 health respectively. Silent MJPEG recordings at 800×450 and six frames per simulated second capture the game camera before the IMGUI overlay. JPEG frames are in Logs/final-quiet and Logs/swap-loud. Logs/record.py packages them.
- Logs/delivery-probe.log records movement, pause, five vehicle types, destruction recovery, rescue cancellation, low-health rescue, restore flags, weapon cycles, filter cutoffs and per-clip peak and RMS. 34 checks passed with zero failed assertions. Fixed simulation at 30 Hz for repeatable input. Sprint distance was 12.44 m over two seconds from rest, vault top 0.8 m, crouch height 1.14 m beneath 1.35 m clearance. These are gameplay measurements. No real-time performance or final stereo mix benchmark.
- All recorded runs use scripted controls, graybox geometry and proxy actors. Manual keyboard and mouse feel, headphone balance, final IK, train timing, caption readability and production level reachability still require integration. Unity Editor SearchDatabase raised an ArgumentOutOfRangeException during batch startup before the course ran. The test harness still reached Play and logged results.

## Remaining integration risks

Vehicle motion uses kinematic steering, lateral slip, ground sampling and a common collision box. Long coaches, uneven roads, side impacts, braking lights and physical suspension need tuning. Traffic uses obstacle checks and route recovery. A roadblock depends on an approaching traffic vehicle during an alerted rescue. Its timing and escape paths need confirmation in the authored district. Guard and escort steering are local, without a baked navigation mesh. Validate complex stairs, occluded cover, civilian escape and traffic queues with the final world. Additional interaction prompts, hand poses, guard reactions and actual hardware playtesting remain. Synthetic controller tests cannot establish subjective handling quality.
