# Phase 3 | Director | The Last Delivery

Use the build from **01-Director-Phase3**. The older integrated executable still plays Phase 2. Open `Builds/Warsha El Harameya/Warsha El Harameya.exe` or play `Assets/Director/LastFerry.unity` in Unity 6000.7.1f1. Keep the executable with its data and runtime folders. All changes stay in the Director module. Leave FilmLink and the other four units on their own branches.

## First two minutes

1. Pick Safehouse. The room above the garage is eight minutes before the crossing in the story. Explore at your own pace. The desk sits under a green lamp. Aim with the mouse, walk with WASD and press E close to what you want to inspect. E puts most things down. Escape leaves an inspection, then returns to the title from the room. Entering the room never deletes a checkpoint.
2. Read both the weigh slip and the noticeboard. Compare the handwritten list with the empty vehicle. Try the cassette and watch the Arabic or English captions. The desk phone and P both raise the Nile handset. In Contacts, try Freight 417 after finding the slip. A call to Gomaa books a request that goes out after leaving the car. Ignore the phone to keep the approach quiet.
3. Try the open radio on the shelf opposite the sofa. Turn the dial with the arrow keys. The frequency to look for is 100.1 MHz. Inspect the TV and press E to cycle the bulletins. On returning after a completed run, the first bulletin remembers the payroll. The second inbox message remembers the last choice.
4. Walk through the opening beside the key tin. Use the wall switch when the light times out. Walk down the stairs and use the workshop door twice to confirm a fresh mission. The usual New Game and Continue options remain on the main menu. Hold Space to skip the intro and press E to leave the passenger seat.
5. Use P on foot or click the right stick. Up and down select, Enter confirms, Backspace backs out, P or Escape stows. Number keys 1–9 select visible lists by number or play Night Shift. Match the dark tile before the next cycle. L changes viewing size. Reply to Gomaa through Inbox. No real phone calls are made. Walking and looking remain available while time runs. The street map on M, warning, damage, focus loss, vehicle transitions and conflicting actions take priority. The smaller handset mode leaves more of the street visible.

## Narrative, camera and sound

The story uses `Lead` flags under `LastFerry.1.checkpoint.Delivery.v1` plus a last-ending key. New Game clears active clues on successful load. A successful safehouse launch carries inspected evidence. Continue restores only its checkpoint. Alarm and evidence persist independently. A pending pickup never replays after a restore. Only an outstanding CallPickup can receive PickupReady. Requests expire after 24 seconds. The phone still works with nobody listening. The legacy market position supplies an optional text if MarketLife is absent. A missing witness never gates rescue. The finale always clears active flags. Independent QA keys live under LastFerry.QA.Director3 and are never read as the user's campaign.

Shaped Egyptian Arabic cards and the LCD atlas use `Press.py`, the existing local Windows type workflow with Pillow, arabic-reshaper and python-bidi. All designed print assets and mechanical sounds for this unit are original. No font binaries ship. English, Arabic, speaker, direction and cue timing are in `Resources/Ferry/Delivery.txt`. Keep tabs when editing. Rerun `python Assets/Director/Press.py` to rebuild the surface graphics. The photos on the desk are existing game frames. The shader uses fixed pools of light in the apartment coordinates, with contact under the workbench and furniture. The phone uses a CPU-drawn, event-updated 320 × 224 screen on a quad. The sole camera is never reparented. The room borrows only Cast’s existing first-person arm component. No story actor root is loaded there.

The room uses spatial mono fan, compressor, street motor, cassette, radio, keypad, shoe and handset sources. The desk and balcony lines are timed subtitles with practical sounds, with no new recorded speech. Use the atmosphere control for physical sound levels. Existing authored music, rain, Cast’s timed glass strikes and attribution in CREDITS.md stay intact. The rehearsal fallback now uses the same three times. The camera reframes Seif’s wrist, the mirror and both ferry takes. Test these again with Claude’s new poses.

## Interfaces to test after merging

- Director listens for MarketMet, MarketGateOpen, MarketDistracted and PickupReady. Action alone dispatches vehicles, handles pursuit and moves the gate. Send CallPickup at the player's location and check the real arrival on either route. Make sure the marker is usable before acknowledging it. Check the call from behind the bakery, an occupied bay and a request that expires. The simulator used for proof only acknowledged a staged event.
- PhoneGripL and PhoneGripR exist before HandsetOpen. HandsetClosed releases the current tool. The baseline fallback filters competing Action inputs, masks item renderers and positions the two existing wrist targets. Verify with Action's real tool stow and Cast hand solver, then remove redundant fallback work in integration if appropriate. Test with the case, headlights, map, vault and weapon changes. The optional Film/Peers/Gomaa and Film/Peers/Seif stay within the apartment.
- The optional Resources key Film/CrewSession enables Crew only on a clean title. Public OpenCrew(Camera) receives the existing view. The session must release its resources and destroy its root. The Director then resets FilmLink and restores the title, cursor, listener and audio. Check this with a real disconnect after merging NetworkUnit. These local checks used a disposable receiver. No network or microphone is required for solo.

## Verification and integration

Use the following commands in the worktree root. Build one editor project at a time. This export also produces the release player.

```powershell
& X:/Unity/CLI/bin/unity.exe run "$PWD" -e X:/Unity/Editors/6000.7.1f1/Editor/Unity.exe --log-file "$PWD/Logs/DirectorCheck.log" --no-tail -- -executeMethod Harameya.Film.Editor.FerryBuild.ReviewAndRelease -buildTarget Win64 -nographics
```

The QA flags only work in the Review build with -ferryCheck. Run in a new evidence directory, one player at a time. A visible D3D11 swapchain is needed for screenshots. Use -kit -trip -driveWalk -meter -survey -prints for the regression pass. Add -fault for an interrupted resource load and -handset for simulated handset, damage, focus and callback checks on the isolated Director build. A -saveCheck -handset run must precede a -continueCheck -handset run. Use -low for reduced settings and -rolling for a movement sequence. The optional local -flat and -flatFilm walkthroughs use the ignored Assets/LocalTest driver on the development machine. They do not ship. Checkpoints, timed skips, driving and map samples use controlled input. Ferry tests stage positions. They do not establish continuous stealth or path clearance.

After District merges, this one PowerShell command exports a new aerial from the actual scene into its own fresh directory. Review it before replacing the existing PNG in Resources/Ferry and keep its .meta.

```powershell
& { $exe = "$PWD/Builds/Review/Ferry.exe"; $dir = (New-Item -Type Directory -Path ("Logs/Atlas-" + [guid]::NewGuid())).FullName; Push-Location $dir; try { & $exe -ferryCheck -atlas -force-d3d11 -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile "$dir/atlas.log" | Out-Null } finally { Pop-Location } }
```

Only refresh Contact16, Contact33 and Contact36 in Resources/Ferry from normal Review captures once the new district and characters are actually present. Preserve GUIDs. Rebuild, verify the crossing and river at both zoom levels and test the optional room actors, on-foot equipment, witness, crew session, checkpoints, regular-speed drive and both ferry endings on the merged content.

### Director verification on this branch

The two full Windows QA passes recorded 238 passing assertions at 720p and 229 at 1080p including repeated map checks. The 720p run forced an interrupted load and countdown expiry. The 1080p run used reduced settings, large English captions and a walking capture. The skip tests at 2, 28 and 52 seconds met tolerance. The sampled handoff logged 0 m, 0° and 65° FOV. The later apartment and relaunch runs verified the staged pickup response and continued story flags. Video and logs stay outside Git in Logs/Phase3.

Measured on a Ryzen 5 3600, NVIDIA GTX 1660 SUPER, 5966 MB reported graphics memory, driver 32.0.16.2101, Windows D3D11, 60 fps cap. Each station sampled 90 frames after 12 settle frames. The 1080p survey was recorded during the visual review, before the final room and settings adjustments. The 720p survey used the final Review build. Median frame time was 16.67 ms in each sample. The scene samples do not include initial loading or a complete mission. CPU and GPU breakdowns and per-frame GC allocations were unavailable on this player.

| Location | 720p p95 / max ms | 1080p p95 / max ms | 720p / 1080p Unity allocated MB | 720p / 1080p draw calls |
|---|---|---|---|---|
| Crossing | 17.07 / 18.26 | 17.07 / 17.15 | 416 / 422 | 7847 / 7849 |
| Market | 17.10 / 17.18 | 17.10 / 17.16 | 419 / 426 | 3513 / 3513 |
| Mill | 17.12 / 17.18 | 17.13 / 17.17 | 419 / 426 | 3012 / 3011 |
| Ferry | 17.11 / 17.39 | 17.04 / 17.14 | 419 / 426 | 237 / 237 |
| Customs | 17.14 / 17.28 | 17.09 / 17.23 | 420 / 428 | 2098 / 2580 |

Sampled listener output in dBFS, peak / RMS. The deck reached −16.3 / −34.7, balcony −22.8 / −37.2, stairs −16.7 / −35.6, handset section −17.6 / −41.1, and recognition at 40–45 seconds −18.1 / −31.4. These are scene mixes. The captured 77-second rehearsal was a separate fixed-step sequence. Hearing the route unaided, physical controller feel and natural crowd timing still need a human playthrough on the combined game.

The local test record in Logs/Phase3/Review.html links the comparisons. Initial review found the mirror and deck framing tight, a caption over the blue handwriting, a missing tile plate and an unmoving call clock in the scripted apartment path. Repeat captures check the revised composition, tile material, arm targets, active handset, both aftermaths and the stair light. The first hidden-window run produced black frames. All measurements and picture checks above use rendered game windows.

---

# The Last Ferry | Integrated Windows build

Use `Builds/Warsha El Harameya/Warsha El Harameya.exe` in the 01-Director worktree. Keep its data and runtime folders together. In Unity 6000.7.1f1 open `Assets/Director/LastFerry.unity`. The rehearsal executable and Assets/LocalTest scene are older stand-in tests.

The seven Meshy Lite likenesses are included with attribution in CREDITS.md. Keep local branch history, builds and captures separate. The integrated Phase 2 sources include Cast bc9f9a8, District 7ab43a5 and Action 462d200. The opening casts Ziad in the passenger seat, Gomaa driving, Seif behind him and Hesham in the prison van. Essmat, Fathallah and Wageeh remain available for later missions. Crowd and guard models are separate.

## Play

Select New Game. Hold Space to skip the opening. Use E to get out. The lower-left minimap follows Ziad. M opens the aerial map. M or Escape closes it. L toggles labels. The dot faces the camera heading and the red stamp moves from the van to the ferry after rescue. Wheel zooms, drag or WASD pans, C locates Ziad and Home resets. Escape during play opens pause and the controls reference. The market route runs north just before the railway. The mill route crosses east over the tracks and turns north at the factory. Reach the bonded yard and hold E at the rear of the van for one second. Optionally take the payroll case at the riverside weigh station. Press X to stow it. After the rescue, head east along the river. Get both people onto the ferry before the countdown ends.

WASD moves, Shift sprints, Ctrl crouches and Space jumps or vaults. Use the mouse to look, aim and fire. R reloads. Switch weapons with 1–3 after collecting them. Q cycles tools and F uses the selected tool. Use E by a stopped car, wait for Hesham to board and drive with WASD. Space applies the handbrake, H switches the lights, B runs the wipers and E exits at low speed.

## Phase 2 Director

Start with the integrated LastFerry scene. New Game, M before leaving the passenger seat, then E to step out. Walk and open M again. The heading comes from the one active camera, while the location comes from Player. Try the map at the van, during the warning and in the getaway car. Gamepad Select opens it, the shoulders zoom, left stick pans, West locates Ziad, North resets the sheet, and East closes. Release held fire or interact after closing. The map keeps the game paused until those controls are up. V switches between the cabin and chase cameras while driving. Q draws and cycles tools, F uses the tool and G stows it.

The minimap and the large map share one orthographic render of the merged district. Both use X east and Z north, with dark static shadows and changing player and objective markers. Walking shows 124 m across. Driving shows 183 m. The camera heading turns the player symbol. The red marker is only drawn inside the visible bounds. Press Home on the large map to see the entire area.

After changing the district layout, export the QA player with FerryBuild.Verify and launch it with -ferryCheck -atlas from a new Logs directory. It reuses the mission camera once to produce ElMarsa.png, without moving traffic, actors or weather. Copy this file into Assets/Director/Resources/Ferry while retaining the .meta. Bake again after geometry changes. The capture is 2880 by 1980 and uses a 480 by 330 metre rectangle centered on the world origin. The QA player also exports Contact16, Contact33 and Contact36 for the mission selector during a standard run. Hold F8 over the large map in an editor or QA build to check anchors.

Settings adds independent caption size and contrast. Test both languages, largest size and reduced motion. Low detail disables the existing PC ambient occlusion feature and asks District for hard key shadows. Medium and High retain SSAO and request soft shadows. The original feature state returns on menu and teardown. The District module still owns its grade and light rig. There is no added motion blur.

### Local verification

Use FerryBuild.Verify as described below. QA options only work with -ferryCheck on the Review player. Start each run in its own folder beneath Logs. Treat the tests as scripted checks. Position jumps between areas and direct signals do not prove path clearance, stealth, continuous driving or gamepad feel.

- Default runs camera samples, seat, dismount, tools HUD, van, payroll, checkpoint, vehicle and two ferry branches. Map checks include invalid stages, cardinal headings, pause and restore, world-to-texture alignment, a vertical view and zoom projection round trips.
- Add -kit to cycle the four props and activate the torch. The car test toggles V twice and opens the map in both camera modes.
- Add -survey for three skips, four paired SSAO comparisons and 90-frame samples at five locations. A CPU or GPU time of zero or a recorder count of -1 means unavailable. These samples are taken at the 60 fps cap.
- Use -prints for Mission Select, -expire for timeout instead of a simulated death and -driveWalk for moving map checks.
- Use -saveCheck then -continueCheck in successive player launches to test process persistence. Other QA launches reset the separate review checkpoint.
- Use -natural -meter for the full opening at normal speed and sampled stereo output levels. Bins 0–11 are five-second slices. Bins 20–22 are seated, outside, and rescued. Bin 30 is the ferry. Samples are windows, not a continuous recording.
- Use -rushes for a 24 fps frame sequence through the first steps. Do not use fixed capture timing for performance claims.

### Combined Phase 2 verification

For the merged player, add -kit -driveWalk -trip -prints to exercise the tool grips, cabin and external cameras, the moving map and the companion boarding the getaway car. The -trip test waits for Hesham, drives, opens the map while moving, brakes, changes camera again and exits. The -survey run also measures short frame-time samples and verifies skips at 2, 28 and 52 seconds. Check the launch log for PASS complete. The QA export includes a contrast check at 40 seconds because a previous material change hid Hesham in the van.

The original local build machine has an offline gallery at Logs/Joined2/Review.html. Open this file beside its capture folders. Logs/Joined2/map_test.py takes a folder name and checks screen pixels for the four headings, the two objective locations and the inset on foot and in both vehicle views. It uses Pillow and NumPy. The moving map is a crop of a level snapshot. It does not track traffic or people and requires a fresh capture if the street plan changes. V switches only when driving, not in the opening passenger seat.

### Historical Director tests before merging the other three modules

Logs/P2/Director-Review.html compares the original and revised shots. Handoff.mp4 and Opening.mp4 are silent copies of the fixed 24 fps capture. The game has audio. Logs/P2/final.log confirms both Windows exports via FerryBuild.ReviewAndRelease. The release assembly has the map and omits the QA pilot.

The final and retest runs passed 94 and 137 scripted checks at 1280×720 and 1920×1080. The second tested skips at 2, 28 and 52 seconds, then measured a 0 m, 0 degree handoff with a 65 degree lens. The crossing cut waits until 35.37 seconds for the barrier to clear. Look for the wrist before Seif speaks, the 51 second reaction on Ziad, the wider ferry shot and the cassette through Gomaa’s stop. Check the four heading captures with python Logs/P2/check_heading.py retest. The same pixel test passed for final and the 1680×720 natural run.

On the GTX 1660 SUPER, Logs/P2/retest/verify.log sampled 90 frames per site with the 60 fps cap. Median frame interval was 16.67 ms. The 95th percentiles ranged from 17.08 to 17.18 ms across the crossing, market, mill, ferry and customs yard. The maximum observed was 18.08 ms. The draw counter at the crossing read 4479 and allocated memory across sites was 396–397 MB. CPU/GPU timings and per-frame allocations were unavailable. No equivalent timing data for the original build.

The earlier cut3 run covered timeout and retry. The saved and continued runs verified alarm, rescue and payroll across two launches. Logs/P2/natural/verify.log covers the normal-speed handoff and sampled game listener levels. Five-second opening windows peaked at −10.2 dBFS or lower. The loudest sampled gameplay window peaked at −6.3 dBFS. The 11 bilingual cues and recording directions remain in Dialogue.tsv. No new voice recordings.

### Manual checks for future district and cast revisions

1. Compare fresh street markers against the mill and market, inspect new footprints at 4x zoom, and check the ferry landing. Capture a new set of contact prints.
2. Test M and V in both orders, in motion and with held fire, after an exit, and after a checkpoint. Check for a single listener, no double wrists, restored view and the correct seated position.
3. Check Seif at 17.5 seconds, the 22-second mirror, the 39–41 second knocks, Ziad at 51, the last sampled eye pose and Gomaa's 12.85-second stop. Confirm the controls card matches the new Action bindings.
4. Run both routes manually across the rebuilt streets. Time the escort on foot and by car, check occlusion and crowd response, and profile the busiest district after all four modules are together.

## Integration

Ferry / Build production runs the prefab, GUID and reference validator and exports the Windows player. Director owns time and the camera until Play. District updates first during the opening. Cast samples after Action's wrist targets are positioned and before FinalCamera. The window socket is relative to the hinged door. Convert its world position to the van's local space before placing Hesham. Keep HandcuffBridge in its own source file with the same GUID. Cast owns the cassette clicks and the knocks, and District owns weather, including the outdoor sound reset after rescue retry. The menu and mix remain in Director. The score and ambience are original. Dialogue.tsv has the recording script. Arabic and English captions are available, with no recorded performances yet.

For automated verification run Harameya.Film.Editor.FerryBuild.Verify, then run Builds/Review/Ferry.exe with -ferryCheck -force-d3d11 -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile verify.log from a new folder under Logs. Add -rushes to capture the continuous opening at 24 fps. Only verification builds enable the scripted pilot. The pilot supplies input for interaction, uses position jumps between locations and advances the ending clock. It does not prove uninterrupted manual route traversal or subjective control feel.


## Combined test evidence

Logs/Game4/verify.log covers the final skip to first person (zero positional and angular difference at FOV 65). Logs/Team/verify.log covers the continuous take. Both checked seven head meshes, dismount, payroll, freeing Hesham, death and retry, companion boarding, both ferry outcomes, replay and return to menu. Logs/The Last Ferry - Team Cut.mp4 uses captured player frames and a separate synchronized mix of the original score, District ambience and Cast Foley. Logs/Team/check.jpg shows the four leads. Logs/combinedRelease.log is the release export. No test defines ship in the player.

## Historical notes for the isolated rehearsal

The following notes describe the earlier prototype and are kept for reproducing those tests. Use the production instructions above for the combined game.

# The Last Ferry | Director handoff

## Playing this checkout

Open `Builds/Rehearsal/Last Ferry.exe`. Keep the folder together. In Unity 6000.7.1f1 use `Assets/LocalTest/Rehearsal.unity`. Both use the same menu and director as the episode. The rehearsal scene, test performers, test district and interaction script under Assets/LocalTest stay on this machine. A fresh checkout of team/director requires the three production modules to play.

- Press Enter on New Game. Move with the arrows, W/S, mouse or controller D-pad. Adjust settings with left/right. Arabic captions are the default. Hold Space or gamepad South for 0.75 seconds to skip. Escape pauses and backs out of menus.
- Press E at the passenger door. Use WASD, mouse and left Shift. Follow the marked path to the prison van or detour to the yellow payroll case. Use E within five metres of a target. Free Hesham and get both people onto the ferry. The four-second warning precedes a 150-second clock.
- Shortcuts after exiting the car in the local rehearsal include F9 then E for the case, F8 then E for rescue and F10 then E for departure. F6 tests death and F7 raises the alarm. The test ground has no walls or navigation. The escort follows a fixed offset. This proves event sequencing. It cannot establish travel times, driving, gunplay, stealth, safe spawns or the target play length.
- Retry and Continue restore the car or the rescued pair. A new game replaces the active checkpoint on successful load. A completed crossing clears Continue and records the last case and alarm choices for Mission Select. Settings and progress use the LastFerry.1 PlayerPrefs prefix. The review player uses a separate checkpoint and ending key.

## Production wiring

`Assets/Director/LastFerry.unity` is the build entry. Director.Update runs at -900, FinalCamera.LateUpdate at 20000. The scene owns one camera, listener and menu. The mirror reuses that camera for a short render into a texture. After integration, inspect the angles at 18, 22, 26, 39, 51 and 58 seconds and the grips at 5 and 14 seconds of the ending against the real actors.

- Keep Assets/FilmLink.cs unchanged. On mission load Director creates Film/District, Film/Cast and Film/Action in order. Register static anchors before Begin, performance anchors on Ready. CheckContract runs immediately after Begin. Action should provide Player, HandsRoot and EscortTarget at that point. Only attach the live car and enable player controls in Play.
- A final Intro frame samples 60 seconds, FOV 65 and the forward axis of HeroCar pitched down 3 degrees at ZiadEyes. Action assumes control on the next frame. Ease out to the selected FOV using PlayerPrefs.GetFloat("LastFerry.1.Fov",70). Restore the safe rescue spawn, escort and getaway vehicle on the second checkpoint. Read flags on entering Play, then consume CheckpointRestore. Target the ferry trigger around (208,72) for the Ferry anchor.
- Use Ferry / Validate production before shipping. It checks prefab provenance, missing scripts, materials, UI focus conflicts, duplicate GUIDs, local dependencies and director resources. Runtime checks cover active cameras, listeners, anchors, sockets, and district coordinates. Ferry / Build production runs the validator first. No combined build or merges in this pass.
- The review player is built through Ferry / Build rehearsal with FERRY_PREVIEW. Run the executable with `-ferryCheck -force-d3d11 -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile verify.log` from an empty directory under Logs. Keep the player visible for screenshot readback. Add `-rushes` for a fixed 15 fps opening and a scripted walk. Exit 0 and FERRY COMPLETE indicate success. The review invokes test interactions directly. Keyboard, gamepad hardware and controller focus still need manual playthroughs.

## Sound and dialogue

`Assets/Director/Dialogue.tsv` is the recording script. Place authorized individual performances at `Assets/Director/Resources/Ferry/VO/Line01.wav` through `Line11.wav`. Match the cue lengths. No recorded voices in this pass. SoundTrack ducks the music under timed dialogue and drops it at the reveal. Rebuild Arabic caption images with Typeset.py on Windows using Pillow, arabic-reshaper, python-bidi, Tahoma Bold and Impact. No font files are included. Keep English words and timings in SoundTrack synchronized with the script.

Score.ogg and Rain.ogg are original Sound generations. Transport, Bell, Crossing and Window are synthesized locally. Director owns the menu weather, music, dialogue and transport clicks. The local rehearsal supplies substitute crossing, rain and knocks. District supplies the production environment, train and ferry. Cast supplies window contact and actor Foley. Action supplies motors, weapons and movement. Check for duplicate loops on stage changes. Rebalance in headphones against voices and actual engines when available.

## Verification

Local Windows D3D11 tests on GTX 1660 SUPER. Logs/Film/verify.log and Logs/FullHD/verify.log cover the 1280×720 and 1920×1080 runs. The menu measured 59.3 and 59.8 fps respectively after warmup over a short 1.6 s sample with a 60 fps target. These figures exclude mission load and tell us nothing about performance in the combined district.

The rehearsal tests use scripted inputs, time jumps and interaction triggers. They check initial focus, a visible menu, three skips at 2, 28 and 52 s, both cars' marks, camera match, exit, denied early boarding, PlayerDown, retry, pause, expiry, checkpoint flags, quiet rescue, alarm plus payroll, two endings, and return to menu. The rushes take also plays the continuous opening on a fixed clock, checks natural eye match, exits and walks into the street. Inspect Logs/Ferry for the latest capture after fixing the deck actor, route and case scale.

Decoded score peak −5.0 dBFS and RMS −22.3 dBFS. Rain peak −5.7 and RMS −25.2 dBFS. The reference film uses a separate synchronized mix of game cues at −1.5 peak and −22.0 RMS dBFS. No live device recording or microphone capture. Standalone capture files stay in Logs.

After authorization and delivery of the real units, test quiet and loud routes by hand, vehicle boarding with Hesham, death, save/load, both endings and replay. Validate camera and sound continuity and measure the actual trip to the ferry before changing the deadline.

The final 720p run passed 33 checks in Logs/Ferry/verify.log. See Logs/The Last Ferry - Director Cut.mp4 for 1,003 frames at 15 fps and Logs/Ferry/check.jpg for the handoff and both deck variants. The negative test in Logs/gate.log correctly rejected the three absent Film prefabs. Re-run it after integration.
