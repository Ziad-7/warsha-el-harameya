# The Last Ferry

## Phase 4 priority

For phase4/* work follow Briefs/Phase4/00-Contract.md, 00-Art.md and the matching numbered assignment. They supersede the older scope, branch and network rules below for this phase. The owner authorizes creating the assigned checkout and pushing its feature branch. Work independently, with no changes to main, Play, shared interfaces or other agents' folders. Keep test harnesses and private material out of the commit. Use the matching module's CONTINUE.md for the handoff.

## Historical assignments

For Phase 2 read Briefs/Phase2/00-Shared.md and the matching Phase 2 assignment first. The original briefs describe the baseline. Phase 2 branches phase2/cast, phase2/district and phase2/action may use fresh sibling worktrees. The Director stays on team/director. The owner approved publishing the integrated Unity cast models and textures with the attribution in CREDITS.md. Keep raw reference photos and private worktree histories local.

Start by checking `git branch --show-current` and `git status --short`. Read README.md and your brief. Work only inside this assigned worktree. Do not switch branches in another agent's folder. On main, perform setup or review only.

| Branch | Brief | Delivery |
|---|---|---|
| team/director | Briefs/01-Director.md | Assets/Director, build configuration and final integration |
| team/cast | Briefs/02-Cast.md | Assets/CastUnit, including the approved team rigs |
| team/district | Briefs/03-District.md | Assets/DistrictUnit |
| team/action | Briefs/04-Action.md | Assets/ActionUnit |

Read Assets/FilmLink.cs before coding. It is the shared API. Do not edit that file, the starter scene or project settings for a module. Use Assets/LocalTest for local harnesses and mocks. Keep all production dependencies in your assigned tree. Commit Unity .meta files including the module root .meta. Keep test evidence in Logs. No edits to the obsolete prototype, no network play, no shared credentials, no private character data in public branches.

Use the Unity 6000.7.1f1 editor installed on the current machine and the full absolute path to YOUR worktree. Never terminate an editor in another session. If a resource is busy, continue with code and asset work until you can test. Separate observed results from assumptions. Report blockers with reproduction steps.

Before delivery inspect `git diff --cached --name-only` and commit only the intended module. Do not push, merge, rebase, discard changes or move worktrees unless explicitly requested by the operator. The human running the friend setup returns both module branches after inspecting the diffs. Never publish the local cast branch.
