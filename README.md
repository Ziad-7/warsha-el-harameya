# Warsha El Harameya · ورشة الحرامية
## The Last Ferry / آخر معدية

Single-player first-person action thriller set in a fictional Egyptian river district in 2006. This is the clean production baseline. Expect the Unity starter scene until the modules are implemented. No café, previous prototype, multiplayer or team scans are included.

### Two PCs, four separate working folders

Use Windows, Git for Windows and Unity **6000.7.1f1** with Windows build support. The same Unity installation can open different worktrees. Open one project at a time if memory is tight. The checkout path is up to you. A short path without synced cloud folders is best.

First time, open PowerShell in a parent folder on the friend's PC and run

```powershell
git clone https://github.com/Ziad-7/warsha-el-harameya.git
cd warsha-el-harameya
.\Tools\Setup.cmd friend
```

If you already have a clean clone, confirm the origin and use `git switch main` and `git pull --ff-only origin main` in that clone instead of cloning again. If your existing folder contains the old prototype or a different history, keep it intact and clone in a different parent. Don't reset or force-pull. The project owner uses `.\Tools\Setup.cmd owner` on the other machine.

Setup creates sibling Git worktrees from the same baseline, each with its own branch and its own local Unity cache. It does not install or open Unity. Keep the main clone in place. Do not run two agents in that clone. To begin, open the specific sibling folder below in the assigned coding agent. Add the same folder in Unity Hub when needed. Keep its editor closed for batch builds.

| PC | Agent | Open this folder | Branch | Owned files |
| --- | --- | --- | --- | --- |
| Ziad | Codex | 01-Director | team/director | Assets/Director and final scene/settings |
| Ziad | Gemini | 02-Cast | team/cast | Assets/CastUnit |
| Friend | Gemini | 03-District | team/district | Assets/DistrictUnit |
| Friend | GPT / Codex | 04-Action | team/action | Assets/ActionUnit |

### Friend's Gemini prompt · 03-District

> Open the 03-District worktree. Verify the branch is team/district. Read README.md, Briefs/03-District.md and Assets/FilmLink.cs completely. Build the district now in this existing Unity project. Only change Assets/DistrictUnit and Assets/DistrictUnit.meta for delivery. Test with local proxies in Assets/LocalTest. Don't wait for the other agents. Save real test evidence locally, record what works and what doesn't in the module's CONTINUE.md, and commit only your module. Report the commit and any blockers. Do not push or merge.

### Friend's GPT prompt · 04-Action

> Open the 04-Action worktree. Verify the branch is team/action. Read README.md, Briefs/04-Action.md and Assets/FilmLink.cs completely. Implement the first-person action systems now in this existing Unity project. Only change Assets/ActionUnit and Assets/ActionUnit.meta for delivery. Build a temporary local course under Assets/LocalTest. Don't wait for the other agents. Save real test evidence locally, record what works and what doesn't in the module's CONTINUE.md, and commit only your module. Report the commit and any blockers. Do not push or merge.

### Returning the work

Each agent commits its module and matching .meta files on its branch. Do not stage the whole tree. Exclude real faces, private data, unlicensed assets, credentials, builds, screenshots, Library and temporary test scenes. Keep individual files under 100 MB. Both agents can work at once. Stagger heavy imports/builds.

From the friend's **main clone** after both agents finish, review the two diffs. If you have collaborator write access, run

```powershell
git diff --stat main...team/district
git diff --stat main...team/action
git push origin team/district team/action
```

Send Ziad the branch names and commit IDs. No force pushes or merges to main. If GitHub denies write access, create the following bundle from the main clone and send it privately to Ziad. This also works with no GitHub write access.

```powershell
git bundle create ../ferry-work.bundle team/district team/action ^main
```

### Integration for Ziad

Fetch the two remote branches, or import the bundle with `git fetch <path-to-bundle> refs/heads/team/district:refs/remotes/import/district refs/heads/team/action:refs/remotes/import/action`. Inspect changes before integrating into team/director. Use clean module commits and Git merges so each asset and its GUID travel together. Keep the private cast branch local. No publishing private scans. Compile and test the entire mission from 01-Director before sharing a build. The full assignments are indexed in [Briefs](Briefs/00-READ-ME.md).
