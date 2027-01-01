# 03 · District · Fill the streets of El Marsa

Implement Phase 2 in 03-District inside Assets/DistrictUnit. Read the shared Phase 2 brief and the original district contract. Keep the current district and all mission coordinates. This is a working Egyptian river neighbourhood at 05:17 in December 2006. Design for a person standing at street level.

## Density with a reason

First capture the boulevard in both directions, crossing, overpass, approaches to the mill, market, yard, weigh station and corniche. Mark empty sightlines, oversized stretches of bare ground and places where the world ends abruptly. Make a purposeful street wall around those gaps. Use modular red-brick infill, plaster over concrete, balconies, unfinished upper floors, shutters, satellite dishes, shopfronts, workshops, kiosks, alleys and distant roof silhouettes. Give long walls gates and side entrances. Keep the river, tracks, loading yards and turning areas open where appropriate.

Author several specific scenes. A bread queue beginning under a fluorescent tube. A vegetable truck unloading crates by a battered scale. A mechanic opening a shutter beside a parked Peugeot-era saloon. A microbus stop with a conductor's stool. A tea glass on the crossing guard's sill. Add legible, correctly shaped Egyptian Arabic signs, old painted telephone numbers, period advertisements for fictional brands and one or two landmarks visible across blocks. Avoid cloned facades, identical clutter and modern technology. Constrain the palette and keep geometry, texel density and wear appropriate to a good 2006 PC game.

## Streets, cars and interiors

There are currently two traffic loops, three pedestrian routes and sixteen parking points. Expand the connected routes and parking in places the player actually passes. Deliver ordered, closed, walkable sidewalk routes, crossing points, side streets, several vehicle loops and clear parking bays. Mark optional StreetStops and MapStreets/MapBlocks as specified. The Action agent owns moving traffic, interactive parked vehicles and people. Reserve room for them. Keep both mission routes, tool portals, rescue position, existing car poses and ferry ramp usable. Check large vehicle clearance and long sightlines.

Improve the existing five vehicle types inside and out. Build readable analogue gauges, a worn wheel, dashboard vents, seats, interior panels, handles, rubber seals, cassette radio, visor, scuffed upholstery, working wiper pivots and mirrors. Preserve seat, eye, door and wheel sockets. Keep visibility in first person and believable scale from behind the vehicle. The van's rear window must visibly open through the steel panel. Coordinate with the existing CastDirector.OpenRearWindow compatibility fix by using distinct names for newly split frame pieces. Avoid duplicate geometry.

## Lighting and sound

The checked-in DistrictVolumeProfile.asset has five null component references. Repair the generator and saved asset, persist Volume components as subassets and prove they survive reopening and a Windows build. Tune a restrained cool predawn grade with warm pockets of light and a subtle dawn shift. Keep skin readable. Preserve the existing procedural sky if it reads well. Only use an HDRI with clear rights if a measured comparison improves it. Refine noise-driven wear, normal maps and roughness converted to URP smoothness. Break repetition with decals, pooled water, dirt at foundations and inexpensive baked occlusion. Keep soft shadows selective. Try reflection probes or cheap wet highlights before considering high-cost planar reflections. No extra live camera. Try localized light shafts, rain in headlamps, exhaust, steam and awning drips with restrained particles. Avoid constant haze or excessive bloom. Director owns renderer-level SSAO and camera effects.

Vary environmental loops across spaces, using distance, cover and occlusion. Include subdued activity at opening businesses. Avoid duplicating NPC, engine, tool or music audio. Respect the existing reduced-flash and performance settings.

## Proof

Deliver matching before/after captures, route and collision checks, car interior views, map geometry checks, a reloaded profile audit and measured performance. Test with the integrated population, preserve mission anchors and document remaining limitations. Commit only DistrictUnit and its metadata. No external publishing.
