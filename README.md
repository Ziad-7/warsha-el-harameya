# Warsha El Harameya · ورشة الحرامية
## The Last Ferry · آخر معدية

A single-player Egyptian action thriller set in El Marsa in December 2006. This is the integrated Unity source for Mission 01, including the director, seven rigged characters, district and action systems.

### Play or build

1. Clone this repository and open its root using Unity 6000.7.1f1 with Windows build support. Let package resolution and imports finish.
2. Open [LastFerry.unity](Assets/Director/LastFerry.unity), press Play and select New Game. The sample scene and the older local rehearsal are separate from the live game.
3. Use **Ferry → Validate production** and **Ferry → Build production** for a Windows player. The executable is `Builds/Warsha El Harameya/Warsha El Harameya.exe`. Keep the generated data and runtime folders together. Builds and caches stay local.

Hold Space to skip the intro. Use E to leave the sedan, interact and drive. Hold E at the rear of the prison van to free Hesham. Use WASD and the mouse, Shift to sprint and Ctrl to crouch. Q draws or cycles tools, F uses one and G puts it away. X stows the case. V switches driving cameras. The minimap follows Ziad. Press M for a full aerial view, L to toggle place names and Home to reset the zoom. Escape pauses. The [director notes](Assets/Director/CONTINUE.md) cover the full controls and tests.

### Character credits

The seven team heads were created with [Meshy 6 Lite](https://www.meshy.ai/) under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). DUST edited the colors and portrait fit. Team Warsha adapted, textured and rigged the heads for Unity. See [CREDITS.md](CREDITS.md) for the original notice, scope and modification history.

### Phase 2 · El Marsa wakes up

All four assignments are integrated. The map now uses a top-down render of the district, with a blue player marker and a red ring at the van or ferry. Use the [shared interfaces and test plan](Briefs/Phase2/00-Shared.md) and the appropriate assignment.

| Agent | Worktree | Module | Prompt |
| --- | --- | --- | --- |
| Ziad’s Codex | 01-Director | Assets/Director | [Map, presentation and renderer](Briefs/Phase2/01-Director.md) |
| Ziad’s Gemini | 02-Cast | Assets/CastUnit | [Acting, characters and clothing](Briefs/Phase2/02-Cast.md) |
| Friend’s GPT | 04-Action | Assets/ActionUnit | [Tools, street life and the driving camera](Briefs/Phase2/04-Action.md) |
| Friend’s Gemini | 03-District | Assets/DistrictUnit | [Buildings, interiors and atmosphere](Briefs/Phase2/03-District.md) |

### Working in parallel

Each agent works in a separate checkout. On a new clone, run `Tools\Setup.cmd friend` for the two friend worktrees or `Tools\Setup.cmd owner` for the two owner worktrees. Existing worktrees keep their current commits. Updating the main checkout alone leaves those other folders unchanged.

Before starting a Phase 2 branch, check the branch and status in the assigned folder. Fetch the integrated main from https://github.com/Ziad-7/warsha-el-harameya.git even if origin is a fork. Work on a fresh phase2/cast, phase2/district or phase2/action branch from the shared snapshot. The integrated 01-Director worktree can stay on team/director. If a worktree contains edits, preserve them and use a new sibling worktree from the shared baseline. Avoid copying generated Unity caches. Keep the original main clone in place.

All four agents use [FilmLink.cs](Assets/FilmLink.cs) unchanged. Test in the actual integrated scene with the other modules at baseline. Keep dependencies in your own module. Inspect staged paths and include each asset’s .meta. Keep local source photographs, credentials, personal files, temporary scenes, builds and logs outside Git. The integrated cast assets in this snapshot are approved for sharing with credit. Do not publish local branch histories. Return each local commit hash and test evidence to the owner before the next integration.

[First-pass briefs](Briefs/00-READ-ME.md) remain available for coordinate, timing and contract details.
