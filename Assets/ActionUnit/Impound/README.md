# Warsha El Harameya — The Impound Yard / الحجز

Self-contained, replayable 10–15 minute side job set in an Egyptian municipal impound yard in December 2006.

## Branch & Exclusive Scope
- **Branch**: `phase4/impound` (branched from `phase4/action` tip `9febca7ea14b795cbbce09ddfe045ccaee0fb825`)
- **Tracked Path**: Exclusively `Assets/ActionUnit/Impound/` and its paired Unity `.meta` files (zero edits to existing `ActionUnit/*.cs`, `Director`, `DistrictUnit`, `CastUnit`, `NetworkUnit`, `FilmLink.cs`, `Phase4Contract.cs`, `Play/`, or `main`).
- **Self-Contained Prefab**: `Assets/ActionUnit/Impound/Resources/Film/ImpoundYard.prefab` (`ImpoundSession.PrefabResourcePath = "Film/ImpoundYard"`).
- **Private Test Launcher (gitignored)**: `Assets/LocalTest/Editor/ImpoundYardVerifier.cs` (`Warsha/LocalTest/Build Impound Prefab & Run Verifier`).

---

## Simple Integration API (Director / Campaign Menu)

```csharp
using Harameya.Gameplay.Impound;

// 1. Launch offline solo OR two-player co-op side job
ImpoundYardController job = ImpoundSession.Launch(new ImpoundLaunchOptions
{
    Seed = 2006,                              // Any deterministic int seed
    TwoPlayerCoop = false,                    // true spawns Partner slot & shared clue pinning
    Lighting = ImpoundLightingMode.LateAfternoon, // or NeutralDaylight
    ExternalCamera = existingCamera,          // Optional; null creates & manages its own camera
    ControlsOverride = customIControls,       // Optional injectable IControls
    OnCompleted = result =>
    {
        // Inspect return values & consequences:
        // result.Outcome            (RecoverTape | ReturnToOwner | TakeBoth | Aborted)
        // result.Evidence           (ImpoundEvidenceFlags bitmask)
        // result.TapeRecovered      (bool)
        // result.CarReturnedToOwner (bool)
        // result.CarTakenByCrew     (bool)
        // result.IdentifiedRisk     (bool — true if caught or fleeing in stolen taxi)
        // result.MechanicHelped     (bool)
        // result.WrongGuesses       (int)
        // result.MaxSuspicion       (float 0..100)
        // result.AftermathArabic / result.AftermathEnglish
    }
});

// 2. Restart cleanly with a new randomized case seed, or abort / close anytime
job.RestartJob(2007);
ImpoundResult finalResult = ImpoundSession.Close(job);
```

### Shared `Harameya.P4.IUnit` Adapter
`ImpoundYardController` also implements `Harameya.P4.IUnit` (`Layer.Action`). Passing a `Harameya.P4.IRoom` to `Attach(room)` launches the job with `room.Current.Seed` and `TwoPlayerCoop = true`:
- Player 1 (`Slot 100`) can open the shared Evidence Board (`TAB`), compare the Intake Ledger, Tow Photograph, and Mechanic's Note, and pin candidate cars/compartments (`1`/`2`/`3` or `PinClueForPartner(index, compartment)`).
- Player 2 (`Slot 101`) moves and inspects compartments independently via `Input(Command)` (`Verb.Move`, `Verb.Inspect`, `Verb.Use`), publishing both slots' states in `Step(tick)`.

---

## Controls
- **Walk / Look**: `WASD` + `Mouse`, `Shift` sprint, `Left Ctrl` crouch (lowers Watchman detection range).
- **Interact**: `E` talk to NPCs, read Intake Ledger / Tow Photo / Mechanic's Note, help Ragab with his 3-step pit repair job, flip Main Gate switch, unlatch Rear Service Alley gate, or physically open/inspect car compartments (**Glovebox**, **Sun Visor**, **Seat Rail**, **Boot**, **Cassette Deck**).
- **Dialogue**: `1` / `2` / `3` choose Egyptian Arabic + English conversation options; `Esc` close.
- **Evidence Board**: `TAB` toggle shared comparison board (`1`/`2`/`3` pin candidate for co-op partner).
- **Drive Target Taxi**: `F` enter deduced target taxi once tape is recovered & Main Gate is open, `W/S` throttle/brake, `A/D` steer, `Space` handbrake, `E` exit.
- **Lighting Toggle (Inspection)**: `L` switches live between `NeutralDaylight` and `LateAfternoon`.
- **Replay After Outcome**: `R` restarts immediately on the next randomized seed.

---

## Gameplay Summary
- **Randomized Logically Deducible Case**: Every seed generates 3 plausible dawn taxis (out of 9 individually dressed cars in 3 rows). Two share the owner's partial plate suffix and two share colors so neither clue alone suffices; intersecting **Owner interview + Intake Ledger + Tow Photograph visual marker** uniquely identifies the taxi, and the **Mechanic's Note** uniquely identifies the hiding compartment among the 5 moving physical parts.
- **Wrong-Guess Recovery at a Cost**: Guessing a decoy car or wrong spot adds `+26` suspicion, alerts Watchman Hassanein to inspect that row, and jams that decoy latch—never soft-locking the run.
- **4 Scheduled Bilingual NPCs**: Clerk Sabry (`الأستاذ صبري` with clipboard), Mechanic Ragab (`الأسطى رجب` with 14mm wrench, interactive 3-step wrench/alternator/starter job & Watchman distraction), Watchman Hassanein (`عم حسنين` with torch, elevated booth sight cone & non-combat gate escort), and Taxi Owner Abu Kareem (`أبو كريم` with keys). Animated walking/idle limbs standalone, and automatically binds `05-Cast`'s `Resources.Load("Film/People/Mechanic|Driver|Dispatcher|Resident")` prefabs when merged.
- **Procedural Foley & Ambience (`ImpoundAudio.cs`)**: 10 baked procedural sounds (footsteps softened when crouched, sliding steel rolling gate motor, rear latch, compartment click, wrong-guess latch buzz + whistle, cassette found chime, wrench clank, Ragab's engine rev distraction, paper rustle, and dynamic looping taxi motor).
- **3 Playable Outcomes & Exits**:
  1. `RecoverTape`: Extract cassette and exit quietly on foot via the **Rear Service Alley Gate** (low heat).
  2. `ReturnToOwner`: Open the **Main Rolling Gate** and hand the keys back to Abu Kareem at the gate (zero ID risk, owner alibi).
  3. `TakeBoth`: Recover cassette and drive the taxi straight out the **Main Rolling Gate** (high payoff, `IdentifiedRisk = true`).

---

## Verification & Honest Limitations
- **Verified via `ImpoundYardVerifier.BuildPrefabAndVerify` (Unity 6000.7.1f1, URP 17.7.0, Windows x64, GTX 1660 SUPER)**:
  - Self-contained prefab saved & loaded via `ImpoundSession.LoadPrefab()`.
  - **25/25 randomized seeds** (`1001..1025`) verified mathematically logically deducible across all 3 target slots and all 5 compartments.
  - Joined RTL Arabic shaping (`ImpoundArabic.Shape`) verified.
  - **Uninterrupted zero-teleport walkable run** (`~98 m` walked via `IControls` with `MaxStep = 0.0600 m`) through Office → Pit → Decoy (wrong-guess recovery) → Target compartment → Rear Service Alley exit (`RecoverTape`).
  - **All 3 outcomes** (`RecoverTape`, `ReturnToOwner`, `TakeBoth` driving exit), **interruption (`AbortJob`) & restart (`RestartJob`)**, and **two-player co-op room & clue pinning** all verified PASS.
  - Neutral daylight and late-afternoon December 2006 1080p captures inspected across two passes (`Logs/Impound/Captures/`).
- **What Could Not Be Verified Here**:
  - Live interactive human mouse/keyboard playthrough inside a compiled standalone `Ferry.exe` menu hook (intentionally not wired into the campaign menu per brief; ready for single-call integration via `ImpoundSession.Launch`).
  - Live two-machine networked co-op with real packet latency (verified locally via `LocalCoopRoom` `IRoom` adapter).
  - Full Cast skinned character rigs inside the yard (yard currently uses self-contained articulated late-2000s figures so it works 100% standalone offline without depending on `CastUnit`).
