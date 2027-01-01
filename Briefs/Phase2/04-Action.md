# 04 · Action · A living district, tangible tools and driving

Implement Phase 2 inside Assets/ActionUnit in 04-Action. Read the shared Phase 2 brief and the original Action contract. Keep Ziad as the only player. Stay compatible with the currently integrated Cast and District while their updates are in flight.

## People and traffic

Today Mission.cs creates one civilian per pedestrian path. The current map has three paths. Fleet.cs also defaults to six moving and twelve parked vehicles. Replace the single walker per path with a bounded population system. Distribute people along path length, keep safe spacing, use varied phases and speeds, and make the mill, market, bus stops and ferry feel busier than the yard. Try groups of workers, a vendor pausing to talk, a waiting passenger and early commuters. Handle optional StreetStops. Use existing animations and appearance variations. Let people react locally to traffic, gunshots and alarms, flee sensibly, recover and resume. Keep patrol logic separate. No spawning in view, stacked pedestrians, instant despawns or endlessly escalating reinforcements.

Use the current parking and lane anchors plus any new ones District adds. Make cars visible from the opening area after handoff and along both routes. Distribute moving vehicles around loops, handle obstacles and intersections, slow for pedestrians, avoid pileups and recover stuck traffic outside the player's view. Keep cars reachable, roads navigable and a reliable escape car near the van on retry. Preserve cinematic vehicle ownership. Profile density, pool expensive work and scale by visibility and distance. Use local engine, horn, footstep and activity sounds with distance falloff and cabin muffling. Avoid a permanent crowd loop.

## Make the tools impossible to miss

The current Q/F implementation mostly presents a tiny text label. Keep Q to cycle and F to use. Show an unobtrusive first-use hint, distinct small period-style inventory icons, selected item, counts and an explanation when an action is impossible. Make each selection visible in Ziad's hands with a quick draw and stow. Keep both hands on the proper targets. Preserve weapon switching, aiming, reload, case carrying, X to stow, healing and pause. No firing through the equipped tool. Use the shared Tool events so Cast can pose the fingers. Avoid a modern radial menu covering the scene.

Make the torch illuminate surfaces with clear feedback, the portable radio create a believable local distraction, the bandage visibly consume a supply and restore health, and the crowbar pry marked obstructions with a satisfying movement and sound. Make supplies and usable doors legible in the world. Give players opportunities to discover and use all four between the crossing and customs. Use existing Pry_ and Crowbar_ portals. Do not duplicate district props.

## Driving

V switches between the driver's first-person view and a third-person chase view while actively driving. Keep opening passenger view, on-foot play and cinematics first person as directed. Reuse FilmLink.View. Add damped follow, vehicle-size offsets, a sensible pivot, camera collision sweeps, smooth recovery under bridges and against walls, reversing visibility and reduced-motion support. Respect configured FOV. Avoid lag on teleports and visible intersections. Remember the driver's preference between cars, restore first person on foot and reset safely on death, exit, destruction and mission replay. Publish DriverPose and the two DriverView events defined in the shared brief. Keep the player and escort visible and correctly seated from outside. Hide held equipment and first-person arms appropriately. Never create a second camera or listener. Director owns M and the map. Suppress gameplay controls and HUD while Paused.

## Proof

Test two routes, with and without payroll. Show each tool working and failing appropriately, Q/F and weapon transitions, traffic and pedestrians after several minutes, a stationary and moving V toggle in all five vehicle classes, wall and bridge collision, an escort boarding, death/retry and both ferry outcomes. Use scripted controls and real captures. Report any manual tests still needed and performance by density. Update CONTINUE.md and commit only ActionUnit with metadata. No external publishing.
