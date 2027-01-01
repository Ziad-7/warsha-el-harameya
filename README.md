# Warsha El Harameya · ورشة الحرامية

### Phase 4 development · The City Never Sleeps

[Shared contract](Briefs/Phase4/00-Contract.md) · [Art targets and baseline](Briefs/Phase4/00-Art.md) · [C# boundary](Assets/Phase4Contract.cs)

Pull main once, then start each assignment in its own sibling worktree. The scripts never switch the main checkout. The checked-in Windows player below still runs Phase 3 until the five branches are integrated.

| Agent | Assignment | Setup from main |
|---|---|---|
| Your Codex | [01-Director](Briefs/Phase4/01-Director.md) | `Tools\Phase4.cmd director` |
| Your Gemini | [02-Action](Briefs/Phase4/02-Action.md) | `Tools\Phase4.cmd action` |
| Friend’s Gemini | [03-District](Briefs/Phase4/03-District.md) | `Tools\Phase4.cmd district` |
| Friend’s GPT | [04-Online](Briefs/Phase4/04-Online.md) | `Tools\Phase4.cmd online` |
| Claude | [05-Cast](Briefs/Phase4/05-Cast.md) | `Tools\Phase4.cmd cast` |

## The Last Ferry · آخر معدية

**Phase 3 · The Market** brings the five units together in El Marsa, December 2006. Play the single-player campaign offline or choose Crew for a separate cooperative dispatch job.

| Start here | What happens |
| --- | --- |
| **Safehouse** | Investigate the apartment above the garage. Check the weigh slip, compare the board, play the cassette and call the freight office. Follow the compressor downstairs and use the door twice to launch a new job. |
| **New Game / Continue** | Play The Last Ferry. Leave the sedan with E. Take the market or mill route, free Hesham, decide whether to take the payroll and reach the ferry. |
| **Crew** | Two to four players can try The Second Manifest. One reads the shipping record. A teammate chooses the matching crate. Get the papers onto the ferry while another crew member operates the release. |

**Solo controls** · WASD to move, E to interact, M for the aerial map, P for the physical phone, L to change handset size. Use arrows, Enter, Backspace and number keys on the phone. Q cycles tools, F uses one and G stows it. K toggles binoculars. Hold Tab for crew commands. Press V while driving for the other camera. At the market, find the workshop key near the fuse box, ask the witness or try a noisy diversion.

**Private co-op** · Use a trusted LAN or an existing authenticated, encrypted private network between PCs. Crew uses private IPv4 and UDP 28417. Keep it off the public internet. The host can see relayed game, chat and voice data. Host with F1 using your private address. Share the temporary invitation directly with your friends. Choose a different portrait with Page Up or Page Down and join with F2. Guests ready up with Enter, then the host starts. T is push-to-talk after enabling the microphone, Y is nearby text, P is addressed text and M opens local bearings. See the [joining and troubleshooting guide](Assets/NetworkUnit/CONTINUE.md).

### Five units

[Story and phone](Assets/Director/CONTINUE.md) · [Action and street life](Assets/ActionUnit/CONTINUE.md) · [District](Assets/DistrictUnit/CONTINUE.md) · [Cast and animation](Assets/CastUnit/CONTINUE.md) · [Network](Assets/NetworkUnit/NETWORKING.md)

### Play on Windows x64

Close the game before updating. Pull `main` and double-click **Play/Warsha El Harameya.exe**. Leave the data folder, DLLs and notices beside it. This player was built from `825f2e6`. Both players should use this copy and choose **Crew**. See the private co-op instructions above.

### Build from Unity

1. Clone this repository and open its root using Unity 6000.7.1f1 with Windows build support. Let package resolution and imports finish.
2. Open [LastFerry.unity](Assets/Director/LastFerry.unity), press Play and select New Game. The sample scene and the older local rehearsal are separate from the live game.
3. Use **Ferry → Validate production** and **Ferry → Build production** for a Windows player. The executable is `Builds/Warsha El Harameya/Warsha El Harameya.exe`. Keep the generated data and runtime folders together. Local exports and caches stay in the ignored folders. The Play folder contains the shared Windows build.

Hold Space to skip the intro. Use E to leave the sedan, interact and drive. Hold E at the rear of the prison van to free Hesham. Use WASD and the mouse, Shift to sprint and Ctrl to crouch. Q draws or cycles tools, F uses one and G puts it away. X stows the case. V switches driving cameras. The minimap follows Ziad. Press M for a full aerial view, L to toggle place names and Home to reset the zoom. Escape pauses. The [director notes](Assets/Director/CONTINUE.md) cover the full controls and tests.

### Character credits

The seven team heads were created with [Meshy 6 Lite](https://www.meshy.ai/) under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). DUST edited the colors and portrait fit. Team Warsha adapted, textured and rigged the heads for Unity. See [CREDITS.md](CREDITS.md) for the original notice, scope and modification history.

### Phase 2 · El Marsa wakes up

The earlier four-unit phase is archived below. The map now uses a top-down render of the district, with a blue player marker and a red ring at the van or ferry. Use the [shared interfaces and test plan](Briefs/Phase2/00-Shared.md) and the appropriate assignment.

| Agent | Worktree | Module | Prompt |
| --- | --- | --- | --- |
| Ziad’s Codex | 01-Director | Assets/Director | [Map, presentation and renderer](Briefs/Phase2/01-Director.md) |
| Ziad’s Gemini | 02-Cast | Assets/CastUnit | [Acting, characters and clothing](Briefs/Phase2/02-Cast.md) |
| Friend’s GPT | 04-Action | Assets/ActionUnit | [Tools, street life and the driving camera](Briefs/Phase2/04-Action.md) |
| Friend’s Gemini | 03-District | Assets/DistrictUnit | [Buildings, interiors and atmosphere](Briefs/Phase2/03-District.md) |

### Phase 2 worktrees (historical)

Each agent works in a separate checkout. On a new clone, run `Tools\Setup.cmd friend` for the two friend worktrees or `Tools\Setup.cmd owner` for the two owner worktrees. Existing worktrees keep their current commits. Updating the main checkout alone leaves those other folders unchanged.

Before starting a Phase 2 branch, check the branch and status in the assigned folder. Fetch the integrated main from https://github.com/Ziad-7/warsha-el-harameya.git even if origin is a fork. Work on a fresh phase2/cast, phase2/district or phase2/action branch from the shared snapshot. The integrated 01-Director worktree can stay on team/director. If a worktree contains edits, preserve them and use a new sibling worktree from the shared baseline. Avoid copying generated Unity caches. Keep the original main clone in place.

All four agents use [FilmLink.cs](Assets/FilmLink.cs) unchanged. Test in the actual integrated scene with the other modules at baseline. Keep dependencies in your own module. Inspect staged paths and include each asset’s .meta. Keep local source photographs, credentials, personal files, temporary scenes, builds and logs outside Git. The integrated cast assets in this snapshot are approved for sharing with credit. Do not publish local branch histories. Return each local commit hash and test evidence to the owner before the next integration.

[First-pass briefs](Briefs/00-READ-ME.md) remain available for coordinate, timing and contract details.
