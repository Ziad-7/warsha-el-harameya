# 02 · Cast · Friends, passengers and the morning shift

Implement Phase 2 inside Assets/CastUnit in 02-Cast. Read the shared Phase 2 brief and original cast contract. Start with the latest integrated CastUnit, including the separate HandcuffBridge.cs, window coordinate fix, FinaleTape anchor, cassette reels and neck corrections. Protect the seven Meshy Lite likenesses. Retain Ziad as the only player, Gomaa driving the opening car, Seif behind him and Hesham in the prison van. Multiplayer comes later.

## Acting and faces

Make one believable performance before adding variations. In the car, Seif checks his wrist, glances between the others and briefly hesitates over the money. Gomaa checks the mirror, brakes and turns to shout. Ziad recognizes Hesham, then reaches for the latch. Give Hesham a breath, a wipe and three deliberate knocks against the pane. The ferry scene needs weight in the case slam, an empty-handed alternative, an interrupted reaction and a hand actually hitting Stop. Follow the existing clock and dialogue TSV. Preserve deterministic scrubbing, skip and retry.

Inspect Ziad's glasses, eyes and beard, Gomaa and Seif's UV textures and Hesham behind the glass. Improve eye contact, eyelid placement, restrained blinks, jaw shapes and expressions without pulling the scan apart. Fix collar gaps, detached necks, bulky inserts, floating wrists, mitten fingers, stiff elbows, foot sliding and heads cutting through roofs. Preserve matching skin across hands and neck. Add era-appropriate garment seams, zips, wear, cuffs, shoe soles, individual silhouettes and subtle fabric normal and smoothness detail. Try cheap wrapped skin light or thin ear transmission in a side-by-side test. Avoid waxy skin, shiny cloth and expensive full subsurface scattering.

## Gameplay and street cast

Give hands convincing constrained grips on the latch, wheel, weapons and all four tools. Listen for the tool events in the shared brief. Respect Action's target transforms. Hide arms in exterior vehicle mode, seat Ziad at DriverPose, and restore cabin arms without a flash, duplicate head or ghost watch. Handle getting out, death, checkpoint restore, pause and stage changes. Animate Hesham walking, catching up, waiting and riding beside Ziad. Keep all actor pieces attached in a moving car. Test the existing Action build with a local event simulator until those new signals exist.

Provide a small reusable set of distinct Egyptian civilian silhouettes and looks for vendors, workers, commuters and passengers. Vary walk cadence, idle, waiting, talking and alarm reactions. Preserve inactive templates and existing Animator parameters. Action handles spawning and movement. Use shared materials, inexpensive distant meshes and sensible animation culling.

## Proof

Capture front, profile, low-light and in-car close-ups, all seven standing rigs, the four lead performances, holds, driver views and an NPC group. Check two complete seek/replay passes and the handoff. Compare mesh and frame costs. Keep evidence local, update CONTINUE.md and commit only CastUnit with its metadata. Do not publish private assets or alter another module.
