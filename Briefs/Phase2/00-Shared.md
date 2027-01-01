# Phase 2 · El Marsa wakes up

It is 05:17 in December 2006. The last shift is walking out of the textile mill. The produce market is getting its first deliveries. A driver warms his engine while the crossing bell rings. Give these people somewhere to go, a reason to stop and room to react to Ziad. Keep the contrast between quiet river air and the cramped, wet streets. Aim for a well-made Egyptian PC action game from 2006. Keep the readable silhouettes, hand-painted wear, limited texture sizes and deliberate lighting. Avoid contemporary phones, app-style menus, cyberpunk signage and modern cars.

## Starting point

Open the integrated project in Unity 6000.7.1f1 with URP 17.7.0. Use Assets/Director/LastFerry.unity and Film/District, Film/Cast and Film/Action. Skip the old rehearsal. The older numbered briefs define the timing, coordinates and anchor contracts. This phase supersedes their task lists. Read AGENTS.md, Assets/FilmLink.cs, your module's CONTINUE.md and your own Phase 2 brief. Each agent implements immediately, tests at least twice and reviews real captures. No multiplayer, switching playable characters or new campaign. Preserve a single FilmLink.View and listener, the 60-second camera handoff, both existing routes, rescue checkpoint and branching ending.

| Worktree | Owner | Exclusive files |
| --- | --- | --- |
| 01-Director | Ziad's Codex | Assets/Director, its editor tools and its own URP renderer configuration if needed |
| 02-Cast | Ziad's Gemini | Assets/CastUnit |
| 03-District | Friend's Gemini | Assets/DistrictUnit including DistrictVolumeProfile, district lighting, sounds and vehicle art |
| 04-Action | Friend's GPT | Assets/ActionUnit including cameras during Play, traffic, people behaviour, equipment and interaction HUD |

## Interfaces agreed in advance

The following additions are optional at runtime until all four branches are together. Work independently against the baseline. Use existing FilmLink.Register, Find and Send, with exact case. Leave FilmLink.cs unchanged. Do not add hard compile dependencies on new code in another module. Use fallbacks for missing markers and events. Test incoming events with disposable local harnesses.

- Director owns M for a full map and Escape to close it. It pauses with the existing pause mechanism. Use Player position, FilmLink.View heading and VanDoor or Ferry. No guidance arrows, auto-routing, breadcrumb trails or screen-edge pointers. Action suppresses its HUD and input while Paused. Only the player's map mark rotates.
- Action owns V during active driving. Register a stable transform named DriverPose under the Action root on enable. While driving keep it at the current driver's seated hip and vehicle rotation, updated before Cast samples. Keep VehicleEnter and VehicleExit semantics. On each change send DriverViewExternal or DriverViewCabin with the car position. On exit, destruction, death, checkpoint or finale clear external mode. Cast uses DriverPose for Ziad in exterior view and hides first-person arms then. Action owns camera and equipment visibility. Cast owns bodies, clothing, hand poses and passenger animation. District owns vehicle dimensions, sockets, interiors and collision.
- On selecting a tool Action sends ToolTorch, ToolRadio, ToolBandage or ToolCrowbar. Send ToolUse on successful use and ToolStowed on return to guns, reset or driving. Continue publishing TargetL and TargetR under HandsRoot. Action owns prop meshes, consumables, sounds and affected objects. Cast solves the arms and fingers. No props duplicated in Cast.
- District provides LaneNodes, Pedestrians, Parking, Cover and Patrol in the existing hierarchy. Closed road and foot loops use ordered child points. Optional stop markers under FilmLink.Find("StreetStops") are direct children with prefixes Vendor_, Queue_, Workshop_ or Wait_ and a facing rotation. Action owns all live traffic, parked drivable cars and civilian agents, including stop occupancy. District leaves the sockets clear. Cast owns NPC visual variations and the existing Animator parameters. Preserve the GuardModel and CivilianModel template contract.
- For the map, District may register MapStreets with ordered road centerline children, one child per road with ordered world-space points, and MapBlocks with simple oriented rectangular markers (local X and Z scale in metres, no renderers or colliders). Director must ship a usable baseline drawing even if neither exists. World bounds x ±240 and z ±165. East is +X and north is +Z. Use one source of truth per landmark. No live minimap camera.
- District owns the one district Volume, lighting, atmospheric particles, sky and world materials. Director owns the existing camera, PC renderer, SSAO and global quality controls, and passes settings through the existing DistrictLighting.ApplyQualityTier and reducedFlashes. No second Volume stack or duplicate global effects. Cast owns the character shader. Action owns gameplay-only effects and sounds.

## Delivery

Keep changes within your module. Include corresponding .meta files. Never overwrite someone else's work, regenerate unrelated assets, upload private source material, or edit another agent's worktree. Keep tests under Assets/LocalTest and evidence under Logs. Avoid committing caches, generated builds, credentials and unrelated Unity settings. Verify branch and git status before starting. Inspect git diff --cached --name-only before committing. Commit locally, report the SHA, evidence paths, controls and remaining limitations. No push or merge during production work. The owner will coordinate the final integration.

Measure the same route and comparable shots before and after on the available hardware. Record resolution, frame times and spikes separately from controlled captures. Aim for a stable 60 fps at 1080p on a GTX 1660 SUPER with scalable lower settings. If you cannot test that GPU, identify the one actually used. No performance claims based on a menu or fixed-rate recording.
