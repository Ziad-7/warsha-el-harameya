using System;
using System.Collections.Generic;
using UnityEngine;
using Harameya.P4;
using static UnityEngine.Vector3;

namespace Harameya.Gameplay.Impound
{
    /// <summary>
    /// Self-contained controller for "The Impound Yard / الحجز" replayable side job.
    /// Supports offline solo play, two-player cooperation (Player 1 Evidence Board + Player 2 Yard Search),
    /// direct ImpoundSession launch API, and Harameya.P4.IUnit campaign integration.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed partial class ImpoundYardController : MonoBehaviour, IUnit
    {
        public Layer Layer => Layer.Action;

        [Header("Default Launch Settings")]
        public int defaultSeed = 2006;
        public ImpoundLightingMode currentLighting = ImpoundLightingMode.LateAfternoon;
        public bool twoPlayerCoop;

        // Public API state
        public ImpoundCase ActiveCase => activeCase;
        public ImpoundOutcome Outcome => outcome;
        public ImpoundEvidenceFlags Evidence => evidence;
        public ImpoundResult LastResult => lastResult;
        public bool IsRunning => running;
        public bool MainGateOpen => mainGateOpen;
        public bool RearGateOpen => rearGateOpen;
        public bool DrivingTaxi => drivingTaxi;
        public bool EvidenceBoardOpen => evidenceBoardOpen;
        public int PinnedCandidateIndex => pinnedCandidateIndex;
        public ImpoundCompartment? PinnedCompartment => pinnedCompartment;
        public Vector3 PlayerPosition => playerPos;
        public Vector3 PartnerPosition => partnerPos;
        public Camera ActiveCamera => activeCam;

        public IControls Controls { get; set; }

        ImpoundCase activeCase;
        ImpoundLaunchOptions launchOptions;
        ImpoundOutcome outcome;
        ImpoundEvidenceFlags evidence;
        ImpoundResult lastResult;

        Transform playerRoot, partnerRoot;
        CharacterController playerBody;
        Camera activeCam, ownedCam;
        BuiltCandidate drivenCandidate;

        Vector3 playerPos, partnerPos;
        float yaw, pitch, verticalVel, dt, elapsed;
        bool running, crouched, mainGateOpen, rearGateOpen, drivingTaxi, tapeOnlyMode, identifiedRisk;
        bool evidenceBoardOpen, hasWrench;
        int pinnedCandidateIndex = -1;
        ImpoundCompartment? pinnedCompartment;

        string promptText = "", captionAr = "", captionEn = "";
        float captionUntil;
        GUIStyle styleEn, styleAr, stylePrompt, styleTitle;

        // P4 IRoom co-op state
        IRoom room;
        bool roomAttached;
        int localSeq;

        // =========================================================================
        // PUBLIC ENTRY & EXIT API (Clean integration for Director / Campaign Menu)
        // =========================================================================

        public void BeginJob(ImpoundLaunchOptions options)
        {
            if (running) EndSessionCleanup(keepWorld: false, keepOwnedCamera: true);

            launchOptions = options;
            int seed = options.Seed != 0 ? options.Seed : defaultSeed;
            twoPlayerCoop = options.TwoPlayerCoop;
            Controls = options.ControlsOverride;
            activeCase = ImpoundCaseGenerator.Generate(seed);
            outcome = ImpoundOutcome.None;
            evidence = ImpoundEvidenceFlags.PartialPlateKnown | ImpoundEvidenceFlags.ColorLieKnown;
            elapsed = 0f;
            mainGateOpen = rearGateOpen = drivingTaxi = tapeOnlyMode = identifiedRisk = false;
            evidenceBoardOpen = hasWrench = false;
            drivenCandidate = null;
            pinnedCandidateIndex = -1;
            pinnedCompartment = null;
            captionUntil = 0f;

            SetupCamera(options.ExternalCamera);
            currentLighting = options.Lighting;
            BuildImpoundYard();
            InitYardAudio();
            SetupPlayerAndPartner();
            SpawnYardPeople();
            Physics.SyncTransforms();

            running = true;
            ShowCaption("الحجز البلدي — ديسمبر ٢٠٠٦. دور على التاكسي المسروق والشريط المخبي.",
                        "Municipal Impound Yard — Dec 2006. Find the missing taxi and hidden cassette.");
        }

        public void RestartJob(int newSeed)
        {
            var next = launchOptions;
            next.Seed = newSeed;
            BeginJob(next);
        }

        public ImpoundResult AbortJob()
        {
            if (!running) return lastResult;
            return CompleteJob(ImpoundOutcome.Aborted);
        }

        public void SetLightingMode(ImpoundLightingMode mode) => ApplyLighting(mode);

        // Two-player cooperation API: Partner 1 (or Co-op Board) pins a candidate & compartment for Partner 2!
        public void PinClueForPartner(int candidateIndex, ImpoundCompartment? compartment)
        {
            pinnedCandidateIndex = Mathf.Clamp(candidateIndex, -1, 2);
            pinnedCompartment = compartment;
            if (pinnedCandidateIndex >= 0 && activeCase != null)
            {
                var c = activeCase.Candidates[pinnedCandidateIndex];
                ShowCaption($"تحديد الشريك: عربية رقم {ImpoundArabic.ToArabicDigits(c.ChalkNumber)}",
                            $"Partner pinned: Chalk #{c.ChalkNumber} ({c.BayLabel})" + (compartment.HasValue ? $" → {compartment.Value}" : ""));
            }
        }

        // =========================================================================
        // HARAMEYA.P4.IUNIT ADAPTER (Offline & Online 2-Player Room Support)
        // =========================================================================

        public void Attach(IRoom activeRoom)
        {
            room = activeRoom;
            roomAttached = activeRoom != null;
            if (!roomAttached) return;
            var ctx = room.Current;
            BeginJob(new ImpoundLaunchOptions
            {
                Seed = ctx.Seed != 0 ? ctx.Seed : defaultSeed,
                TwoPlayerCoop = true,
                Lighting = currentLighting,
                ExternalCamera = ctx.View
            });
        }

        public void Input(Command input)
        {
            if (!roomAttached || !running) return;
            if (input.Epoch != room.Current.Epoch) return;
            if (input.Actor == Rules.FirstPlayer + 1)
            {
                // Partner slot 101 remote/co-op movement or clue-pin command!
                if (input.Verb == Verb.Move)
                {
                    Vector3 step = Quaternion.Euler(0, input.Yaw, 0) * new Vector3(input.Axes.x, 0, input.Axes.y) * (3.8f / Rules.Rate);
                    partnerPos = ClampInsideYard(partnerPos + step);
                    if (partnerRoot) partnerRoot.SetPositionAndRotation(partnerPos, Quaternion.Euler(0, input.Yaw, 0));
                }
                else if (input.Verb == Verb.Inspect)
                {
                    PinClueForPartner(input.Target % 3, (ImpoundCompartment)(input.Option % 5));
                }
                else if (input.Verb == Verb.Use)
                {
                    TryPartnerInspectNearest();
                }
            }
        }

        public void Step(int tick)
        {
            if (!roomAttached || !running) return;
            StepSimulation(1f / Rules.Rate);
            if (room.Current.Authority)
            {
                room.Publish(new State
                {
                    Epoch = room.Current.Epoch, Tick = tick, Id = Rules.FirstPlayer,
                    Kind = Kind.Player, Position = playerPos, Rotation = Quaternion.Euler(0, yaw, 0),
                    Health = 100f - suspicion, Value = pitch, Flags = Rules.Active
                });
                if (twoPlayerCoop)
                {
                    room.Publish(new State
                    {
                        Epoch = room.Current.Epoch, Tick = tick, Id = Rules.FirstPlayer + 1,
                        Kind = Kind.Player, Position = partnerPos, Rotation = partnerRoot ? partnerRoot.rotation : Quaternion.identity,
                        Health = 100f, Value = pinnedCandidateIndex, Flags = Rules.Active
                    });
                }
            }
        }

        public void Apply(State state)
        {
            if (!roomAttached || room.Current.Authority) return;
            if (state.Kind == Kind.Player && state.Id == Rules.FirstPlayer + 1)
            {
                partnerPos = Lerp(partnerPos, state.Position, .4f);
                if (partnerRoot) partnerRoot.SetPositionAndRotation(partnerPos, state.Rotation);
            }
        }

        public void Observe(Harameya.P4.Cue cue) { }

        public void Detach()
        {
            if (running && outcome == ImpoundOutcome.None) AbortJob();
            roomAttached = false;
            room = null;
            EndSessionCleanup(keepWorld: false);
        }

        // =========================================================================
        // SETUP, RUNTIME LOOP & STEP SIMULATION
        // =========================================================================

        void SetupCamera(Camera external)
        {
            if (external)
            {
                activeCam = external;
                return;
            }
            if (!ownedCam)
            {
                var go = new GameObject("ImpoundPlayerCamera");
                go.transform.SetParent(transform, false);
                ownedCam = go.AddComponent<Camera>();
                ownedCam.nearClipPlane = .05f;
                ownedCam.farClipPlane = 260f;
                ownedCam.fieldOfView = 68f;
                if (!FindAnyObjectByType<AudioListener>()) go.AddComponent<AudioListener>();
            }
            activeCam = ownedCam;
        }

        void SetupPlayerAndPartner()
        {
            if (playerRoot) DestroyImmediate(playerRoot.gameObject);
            playerRoot = new GameObject("ImpoundPlayer").transform;
            playerRoot.SetParent(yardRoot, false);
            playerPos = yardRoot.TransformPoint(-2.0f, .05f, -14.8f);
            playerRoot.position = playerPos;
            playerBody = playerRoot.gameObject.AddComponent<CharacterController>();
            playerBody.radius = .32f;
            playerBody.height = 1.76f;
            playerBody.center = up * .88f;
            playerBody.stepOffset = .34f;
            yaw = 0f;
            pitch = -2f;
            verticalVel = 0f;

            if (partnerRoot) DestroyImmediate(partnerRoot.gameObject);
            if (twoPlayerCoop)
            {
                partnerPos = yardRoot.TransformPoint(-0.4f, .05f, -14.5f);
                partnerRoot = CreateNpc(NpcRole.Owner, "سيف", "Partner Seif",
                    new(.24f, .28f, .36f), new(.16f, .18f, .20f), new(.76f, .60f, .48f), false,
                    new[] { partnerPos }, new[] { 999f }).Root;
                partnerRoot.name = "CoopPartnerAvatar";
            }
            UpdateCameraTransform();
        }

        bool KeyDown(KeyCode k) => Controls?.Down(k) ?? UnityEngine.Input.GetKeyDown(k);
        bool KeyHeld(KeyCode k) => Controls?.Held(k) ?? UnityEngine.Input.GetKey(k);
        float InputAxis(string a) => Controls?.Axis(a) ?? UnityEngine.Input.GetAxisRaw(a);

        void Update()
        {
            if (!running || roomAttached) return;
            StepSimulation(Mathf.Min(Time.deltaTime, .05f));
        }

        /// <summary>
        /// Deterministic simulation tick usable by Unity Update(), IRoom.Step(tick), and automated harnesses.
        /// </summary>
        public void StepSimulation(float deltaSec)
        {
            if (!running || deltaSec <= 0f) return;
            dt = deltaSec;
            elapsed += dt;
            promptText = "";

            if (outcome != ImpoundOutcome.None)
            {
                AnimateYardProps();
                if (KeyDown(KeyCode.R)) RestartJob(activeCase.Seed + 1);
                return;
            }

            if (KeyDown(KeyCode.Tab))
            {
                evidenceBoardOpen = !evidenceBoardOpen;
                if (evidenceBoardOpen) CloseDialogue();
            }
            if (KeyDown(KeyCode.Escape))
            {
                if (evidenceBoardOpen) evidenceBoardOpen = false;
                else if (DialogueOpen) CloseDialogue();
            }
            if (KeyDown(KeyCode.L))
                ApplyLighting(currentLighting == ImpoundLightingMode.NeutralDaylight ? ImpoundLightingMode.LateAfternoon : ImpoundLightingMode.NeutralDaylight);

            if (DialogueOpen)
            {
                for (int i = 0; i < dialogueChoices.Count; i++)
                {
                    if (KeyDown(KeyCode.Alpha1 + i))
                    {
                        dialogueChoices[i].OnPick?.Invoke();
                        break;
                    }
                }
                UpdateStaffAI();
                AnimateYardProps();
                return;
            }

            if (evidenceBoardOpen)
            {
                // Allow pinning candidate 1/2/3 directly from the shared board for co-op partner!
                if (KeyDown(KeyCode.Alpha1)) PinClueForPartner(0, activeCase.TargetCompartment);
                if (KeyDown(KeyCode.Alpha2)) PinClueForPartner(1, activeCase.TargetCompartment);
                if (KeyDown(KeyCode.Alpha3)) PinClueForPartner(2, activeCase.TargetCompartment);
                UpdateStaffAI();
                AnimateYardProps();
                return;
            }

            // Look & Move / Drive
            yaw += InputAxis("Mouse X") * 2.1f;
            pitch = Mathf.Clamp(pitch - InputAxis("Mouse Y") * 2.1f, -72f, 72f);

            if (drivingTaxi && drivenCandidate != null)
            {
                StepDrivingTaxi();
            }
            else
            {
                StepWalkingPlayer();
                StepInteractions();
            }

            UpdateCameraTransform();
            UpdateStaffAI();
            AnimateYardProps();
            UpdateTaxiEngineAudio();
            CheckExitZones();
        }

        void StepWalkingPlayer()
        {
            crouched = KeyHeld(KeyCode.LeftControl);
            bool sprint = !crouched && KeyHeld(KeyCode.LeftShift);
            float spd = crouched ? 1.8f : sprint ? 5.6f : 3.6f;

            Vector3 moveIn = new(InputAxis("Horizontal"), 0, InputAxis("Vertical"));
            if (moveIn.sqrMagnitude > 1f) moveIn.Normalize();
            Vector3 worldVel = Quaternion.Euler(0, yaw, 0) * moveIn * spd;

            if (playerBody)
            {
                if (playerBody.isGrounded && verticalVel < 0) verticalVel = -2.2f;
                verticalVel -= 16f * dt;
                playerBody.height = Mathf.MoveTowards(playerBody.height, crouched ? 1.15f : 1.76f, dt * 5f);
                playerBody.center = up * (playerBody.height * .5f);
                Vector3 before = playerRoot.position;
                playerBody.Move((worldVel + up * verticalVel) * dt);
                playerPos = playerRoot.position;
                float moved = ProjectOnPlane(playerPos - before, up).magnitude;
                if (playerBody.isGrounded && moved > .001f)
                {
                    footstepAccum += moved;
                    float strideLen = crouched ? 1.25f : sprint ? 2.1f : 1.65f;
                    if (footstepAccum >= strideLen)
                    {
                        footstepAccum = 0f;
                        PlayYardSfx(YardSound.Step, playerPos, crouched ? .12f : sprint ? .36f : .22f);
                    }
                }
            }
            else
            {
                playerPos = ClampInsideYard(playerPos + worldVel * dt);
                playerRoot.position = playerPos;
            }
        }

        void StepDrivingTaxi()
        {
            var bc = drivenCandidate;
            float throttle = InputAxis("Vertical");
            float steerIn = InputAxis("Horizontal");
            bool brake = KeyHeld(KeyCode.Space);

            bc.Speed = Mathf.MoveTowards(bc.Speed, brake ? 0f : throttle * 11.5f, dt * (brake ? 14f : 6.5f));
            bc.Steer = Mathf.MoveTowards(bc.Steer, steerIn, dt * 4f);
            float turn = bc.Steer * bc.Speed * dt * 7.5f;
            bc.Root.Rotate(up, turn, Space.World);
            Vector3 next = bc.Root.position + bc.Root.forward * (bc.Speed * dt);
            bc.Root.position = next;
            foreach (var w in bc.Wheels) if (w) w.Rotate(right, bc.Speed * dt * 160f, Space.Self);
            if (bc.Steering) bc.Steering.localRotation = Quaternion.Euler(68f, 0, -bc.Steer * 110f);

            playerPos = bc.Root.TransformPoint(-.40f, .52f, .24f);
            playerRoot.position = playerPos;
            yaw += turn;

            // Driving out draws immediate staff attention!
            if (Mathf.Abs(bc.Speed) > 1.5f)
            {
                identifiedRisk = true;
                AddSuspicion(24f * dt, bc.Root.position);
            }

            promptText = $"TAXI  {Mathf.RoundToInt(Mathf.Abs(bc.Speed) * 3.6f)} km/h   |   Drive south through Main Gate   |   E Exit";
            if (KeyDown(KeyCode.E) && Mathf.Abs(bc.Speed) < 2.5f)
            {
                drivingTaxi = false;
                playerPos = bc.Root.TransformPoint(-1.65f, .05f, .25f);
                if (playerBody) { playerRoot.position = playerPos; playerBody.enabled = true; }
                drivenCandidate = null;
            }
        }

        void StepInteractions()
        {
            bool interact = KeyDown(KeyCode.E);

            // 1. Check nearby NPCs
            YardNpc nearNpc = null;
            float bestNpcD = 2.6f;
            foreach (var n in staff)
            {
                float d = Distance(playerPos, n.Root.position);
                if (d < bestNpcD) { bestNpcD = d; nearNpc = n; }
            }
            if (nearNpc != null)
            {
                promptText = $"E   Talk to {nearNpc.NameEn} ({ImpoundArabic.Shape(nearNpc.NameAr)})";
                if (interact) OpenNpcDialogue(nearNpc);
                return;
            }

            // 2. Office Evidence: Intake Ledger, Tow Photograph, Gate Switch
            if (Distance(playerPos, LedgerPos) < 2.2f)
            {
                promptText = "E   Inspect Intake Ledger (دفتر الحجز)";
                if (interact) InspectLedger();
                return;
            }
            if (Distance(playerPos, TowPhotoPos) < 2.3f)
            {
                promptText = "E   Inspect Tow Photograph (صورة الونش)";
                if (interact) InspectTowPhoto();
                return;
            }
            if (Distance(playerPos, GateSwitchPos) < 2.1f)
            {
                promptText = mainGateOpen ? "Main Rolling Gate is OPEN" : "E   Flip Main Rolling Gate Switch";
                if (interact && !mainGateOpen)
                {
                    mainGateOpen = true;
                    AddSuspicion(18f, GateSwitchPos);
                    PlayYardSfx(YardSound.GateMotor, MainGatePos, .62f);
                    ShowCaption("البوابة الرئيسية بتتفتح ببطء!", "Main Rolling Gate motor engages—sliding open!");
                }
                return;
            }

            // 3. Inspection Pit: Mechanic's Note & 3-step repair job
            if (Distance(playerPos, MechanicNotePos) < 2.2f)
            {
                promptText = "E   Read Mechanic's Note (ورقة الأسطى رجب)";
                if (interact) InspectMechanicNote();
                return;
            }
            if (mechanicJobStage == 1 && !hasWrench && Distance(playerPos, WrenchPos) < 2.2f)
            {
                promptText = "E   Take 14mm Wrench for Ragab";
                if (interact)
                {
                    hasWrench = true;
                    mechanicJobStage = 2;
                    if (wrenchObj) wrenchObj.gameObject.SetActive(false);
                    PlayYardSfx(YardSound.WrenchClank, WrenchPos, .44f);
                    ShowCaption("أخدت مفتاح ١٤ — روح اربط السير عند العربية فوق الحفرة.", "Picked up 14mm wrench—tighten the belt on the pit car.");
                }
                return;
            }
            if ((mechanicJobStage == 2 || mechanicJobStage == 3) && Distance(playerPos, PitCarPos) < 3.1f)
            {
                promptText = mechanicJobStage == 2 ? "E   Tighten Alternator Bolt (Ragab's Job)" : "E   Crank Starter to Test Belt (Complete Job)";
                if (interact) AdvanceMechanicJob();
                return;
            }

            // 4. Rear Service Alley Gate (Quiet Tape Exit!)
            if (Distance(playerPos, RearGatePos) < 3.4f)
            {
                if (!rearGateOpen)
                {
                    promptText = "E   Unlatch Rear Service Alley Gate";
                    if (interact)
                    {
                        rearGateOpen = true;
                        PlayYardSfx(YardSound.RearLatch, RearGatePos, .45f);
                        ShowCaption("باب الممر الخلفي اتفتح بهدوء.", "Rear service alley gate unlatched quietly.");
                    }
                }
                else if (HasEvidence(ImpoundEvidenceFlags.TapeRecovered))
                {
                    promptText = "E   Slip out Rear Service Alley (Outcome: Recover Tape)";
                    if (interact) CompleteJob(ImpoundOutcome.RecoverTape);
                }
                else
                {
                    promptText = "Rear Service Alley — recover the hidden cassette before leaving";
                }
                return;
            }

            // 5. Physical Car Compartments (Glovebox, SunVisor, SeatRail, Boot, CassetteDeck) + Drive Target Taxi!
            BuiltCandidate bestCar = null;
            ImpoundCompartment bestSpot = ImpoundCompartment.Glovebox;
            float bestSpotD = 1.95f;
            foreach (var bc in builtCandidates)
            {
                UpdateCandidateSpotPositions(bc);
                for (int s = 0; s < 5; s++)
                {
                    float d = Distance(playerPos, bc.SpotWorld[s]);
                    if (d < bestSpotD) { bestSpotD = d; bestCar = bc; bestSpot = (ImpoundCompartment)s; }
                }
            }
            if (bestCar != null)
            {
                int si = (int)bestSpot;
                bool canDrive = bestCar.Data.IsTarget && HasEvidence(ImpoundEvidenceFlags.TapeRecovered) && mainGateOpen;
                if (canDrive && KeyDown(KeyCode.F))
                {
                    EnterTargetTaxi(bestCar);
                    return;
                }
                string driveHint = canDrive ? "   |   F Drive Taxi Out" : "";
                promptText = bestCar.Data.Jammed[si]
                    ? $"Chalk #{bestCar.Data.ChalkNumber} {bestSpot} — JAMMED (wrong guess){driveHint}"
                    : bestCar.Data.Inspected[si]
                        ? $"Chalk #{bestCar.Data.ChalkNumber} {bestSpot} — Checked{driveHint}"
                        : $"E   Inspect Chalk #{bestCar.Data.ChalkNumber} ({bestSpot}){driveHint}";
                if (interact && !bestCar.Data.Inspected[si] && !bestCar.Data.Jammed[si])
                    InspectCarCompartment(bestCar, bestSpot);
            }
        }

        public void InspectLedger()
        {
            AddEvidence(ImpoundEvidenceFlags.IntakeLedgerRead);
            PlayYardSfx(YardSound.PaperRustle, LedgerPos, .36f);
            ShowCaption("دفتر الحجز: ٣ تاكسيات دخلوا الفجر — اضغط TAB لمقارنة النمر واللون.", "Intake Ledger logged—press [TAB] anytime to compare the 3 dawn taxis on your Evidence Board.");
        }

        public void InspectTowPhoto()
        {
            AddEvidence(ImpoundEvidenceFlags.TowPhotoInspected);
            PlayYardSfx(YardSound.PaperRustle, TowPhotoPos, .36f);
            ShowCaption($"صورة الونش بتوضح علامة مميزة: {activeCase.TowPhotoVisualClue}", $"Tow Photograph logged: {activeCase.TowPhotoVisualClue} (Press [TAB] to compare).");
        }

        public void InspectMechanicNote()
        {
            AddEvidence(ImpoundEvidenceFlags.MechanicNoteRead);
            PlayYardSfx(YardSound.PaperRustle, MechanicNotePos, .36f);
            ShowCaption(activeCase.MechanicClueArabic, "Mechanic's Note: " + activeCase.MechanicClueEnglish);
        }

        public void AdvanceMechanicJob()
        {
            if (mechanicJobStage == 2)
            {
                mechanicJobStage = 3;
                PlayYardSfx(YardSound.WrenchClank, PitCarPos, .52f);
                ShowCaption("المسمار اتربط.. دور الموتور عشان تتأكد!", "Alternator belt tightened—crank the starter to verify!");
            }
            else if (mechanicJobStage == 3)
            {
                mechanicJobStage = 4;
                AddEvidence(ImpoundEvidenceFlags.MechanicHelped | ImpoundEvidenceFlags.MechanicNoteRead);
                TriggerWatchmanDistraction(24f);
                ShowCaption($"الأسطى رجب: الله ينور! {activeCase.MechanicClueArabic}",
                            $"Ragab: Runs smooth! {activeCase.MechanicClueEnglish}");
            }
        }

        public bool InspectCarCompartment(int candidateIndex, ImpoundCompartment spot)
        {
            if (candidateIndex < 0 || candidateIndex >= builtCandidates.Count) return false;
            return InspectCarCompartment(builtCandidates[candidateIndex], spot);
        }

        bool InspectCarCompartment(BuiltCandidate bc, ImpoundCompartment spot)
        {
            int si = (int)spot;
            bc.Data.Inspected[si] = true;

            if (spot == ImpoundCompartment.Boot && bc.Data.HasColorLieUndercoat)
                AddEvidence(ImpoundEvidenceFlags.PaintOversprayFound);

            if (bc.Data.IsTarget && spot == activeCase.TargetCompartment)
            {
                AddEvidence(ImpoundEvidenceFlags.TapeRecovered);
                PlayYardSfx(YardSound.TapeFound, bc.SpotWorld[si], .58f);
                ShowCaption($"لقيت الشريط المخبي (قضية {activeCase.CaseCode})! تقدر تخرج بهدوء أو ترجع العربية أو تاخد الاتنين.",
                            $"Case {activeCase.CaseCode} cassette recovered! Slip out Rear Alley, return car to Abu Kareem, or drive it out [F]!");
                return true;
            }

            // Wrong guess at a recoverable cost: raises suspicion, alerts watchman to row, jams latch on non-target!
            wrongGuesses++;
            if (!bc.Data.IsTarget) bc.Data.Jammed[si] = true;
            AddSuspicion(26f, bc.SpotWorld[si]);
            PlayYardSfx(YardSound.WrongBuzz, bc.SpotWorld[si], .54f);
            ShowCaption(bc.Data.IsTarget
                ? $"العربية صح (رقم {ImpoundArabic.ToArabicDigits(bc.Data.ChalkNumber)}) بس المكان ده فاضي — شوف ورقة الأسطى رجب!"
                : $"تخمين غلط! العربية رقم {ImpoundArabic.ToArabicDigits(bc.Data.ChalkNumber)} مش التاكسي المطلوب — عم حسنين سمع الصوت!",
                bc.Data.IsTarget
                    ? $"Right taxi (#{bc.Data.ChalkNumber}), wrong hiding spot (+26 suspicion). Check Ragab's note!"
                    : $"Wrong car (#{bc.Data.ChalkNumber})! Alarm latch clicked (+26 suspicion)—Watchman checking this row!");
            return false;
        }

        public void EnterTargetTaxi(int candidateIndex)
        {
            if (candidateIndex >= 0 && candidateIndex < builtCandidates.Count)
                EnterTargetTaxi(builtCandidates[candidateIndex]);
        }

        void EnterTargetTaxi(BuiltCandidate bc)
        {
            if (bc == null) return;
            drivingTaxi = true;
            drivenCandidate = bc;
            bc.Driven = true;
            if (playerBody) playerBody.enabled = false;
            ShowCaption("دورت التاكسي — اطلع بسرعة من البوابة الرئيسية!", "Engine fired up—drive straight south through the Main Rolling Gate!");
        }

        void TryPartnerInspectNearest()
        {
            foreach (var bc in builtCandidates)
            {
                UpdateCandidateSpotPositions(bc);
                for (int s = 0; s < 5; s++)
                {
                    if (Distance(partnerPos, bc.SpotWorld[s]) < 2.4f)
                    {
                        InspectCarCompartment(bc, (ImpoundCompartment)s);
                        return;
                    }
                }
            }
        }

        void CheckExitZones()
        {
            if (outcome != ImpoundOutcome.None) return;
            Vector3 localP = yardRoot.InverseTransformPoint(playerPos);
            // Driving target taxi past Main Gate line (z < -18.6) -> Outcome C: TakeBoth!
            if (drivingTaxi && drivenCandidate != null && drivenCandidate.Data.IsTarget && localP.z < -18.6f)
            {
                identifiedRisk = true;
                CompleteJob(ImpoundOutcome.TakeBoth);
                return;
            }
            // Slipping out Rear Service Alley on foot with tape (z > +18.0 past the 17.5 gate threshold!) -> Outcome A: RecoverTape!
            if (!drivingTaxi && rearGateOpen && HasEvidence(ImpoundEvidenceFlags.TapeRecovered) && localP.z > 18.0f)
            {
                CompleteJob(ImpoundOutcome.RecoverTape);
            }
        }

        public ImpoundResult CompleteJob(ImpoundOutcome chosen)
        {
            outcome = chosen;
            CloseDialogue();
            evidenceBoardOpen = false;
            var target = activeCase.Candidates[activeCase.TargetIndex];

            string ar, en;
            switch (chosen)
            {
                case ImpoundOutcome.RecoverTape:
                    ar = "خرجت من الممر الخلفي والشريط في جيبك. الحجز هادي ومحدش شاف وشك، بس أبو كريم لسه مستني عربيته.";
                    en = "You slipped through the service alley with the case cassette. Clean cover, zero heat—though Abu Kareem is still waiting on his cab.";
                    break;
                case ImpoundOutcome.ReturnToOwner:
                    ar = "سلمت التاكسي لأبو كريم عند البوابة. مشي وهو بيدعيلك، وهيشهدلك لو حد سأل عن الليلة دي.";
                    en = "You handed the taxi back to Abu Kareem at the Main Gate. He drove off grateful—and gave the crew an airtight alibi.";
                    break;
                case ImpoundOutcome.TakeBoth:
                    ar = "طلعت بالتاكسي والشريط من البوابة! عم حسنين لمح النمرة وهتفضل مطلوب في قسم المرسى.";
                    en = "You tore out the Main Gate with both the cassette and the taxi! Hassanein clocked your face—El Marsa traffic police have a description.";
                    identifiedRisk = true;
                    break;
                default:
                    ar = "المهمة اتلغت ورجعت الشارع.";
                    en = "Side job aborted—returned safely to El Marsa.";
                    break;
            }

            lastResult = new ImpoundResult
            {
                Seed = activeCase.Seed,
                Outcome = chosen,
                Evidence = evidence,
                TapeRecovered = HasEvidence(ImpoundEvidenceFlags.TapeRecovered),
                CarReturnedToOwner = chosen == ImpoundOutcome.ReturnToOwner,
                CarTakenByCrew = chosen == ImpoundOutcome.TakeBoth,
                IdentifiedRisk = identifiedRisk,
                MechanicHelped = HasEvidence(ImpoundEvidenceFlags.MechanicHelped),
                WrongGuesses = wrongGuesses,
                MaxSuspicion = maxSuspicion,
                DurationSeconds = elapsed,
                TargetChalkNumber = target.ChalkNumber,
                TargetPlate = target.PlateDigits,
                TargetCompartment = activeCase.TargetCompartment,
                AftermathArabic = ar,
                AftermathEnglish = en,
                Summary = $"Seed={activeCase.Seed} Outcome={chosen} Tape={HasEvidence(ImpoundEvidenceFlags.TapeRecovered)} Returned={chosen == ImpoundOutcome.ReturnToOwner} Stolen={chosen == ImpoundOutcome.TakeBoth} IDRisk={identifiedRisk} Wrong={wrongGuesses} MaxSusp={maxSuspicion:F0}"
            };

            launchOptions.OnCompleted?.Invoke(lastResult);
            return lastResult;
        }

        void UpdateCameraTransform()
        {
            if (!activeCam) return;
            Vector3 eye = drivingTaxi && drivenCandidate != null
                ? drivenCandidate.Root.TransformPoint(-.40f, 1.18f, .30f)
                : playerPos + up * (crouched ? 1.02f : 1.62f);
            activeCam.transform.SetPositionAndRotation(eye, Quaternion.Euler(pitch, yaw, 0f));
        }

        Vector3 ClampInsideYard(Vector3 p)
        {
            Vector3 loc = yardRoot.InverseTransformPoint(p);
            loc.x = Mathf.Clamp(loc.x, -21.2f, 21.2f);
            loc.z = Mathf.Clamp(loc.z, mainGateOpen ? -24f : -16.8f, rearGateOpen ? 22f : 16.8f);
            return yardRoot.TransformPoint(loc);
        }

        bool HasEvidence(ImpoundEvidenceFlags f) => (evidence & f) == f;
        void AddEvidence(ImpoundEvidenceFlags f) => evidence |= f;

        void ShowCaption(string ar, string en)
        {
            captionAr = ar;
            captionEn = en;
            captionUntil = elapsed + 5.5f;
        }

        void EndSessionCleanup(bool keepWorld, bool keepOwnedCamera = false)
        {
            running = false;
            CloseDialogue();
            evidenceBoardOpen = false;
            DisposeYardAudio();
            if (!keepWorld) ClearYardGeometry();
            if (!keepOwnedCamera && ownedCam) { DestroyImmediate(ownedCam.gameObject); ownedCam = null; }
        }

        void OnDestroy() => EndSessionCleanup(keepWorld: false);

        // =========================================================================
        // BILINGUAL HUD, EVIDENCE BOARD & AFTERMATH OVERLAY
        // =========================================================================

        void EnsureStyles()
        {
            styleEn ??= new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, wordWrap = true, normal = { textColor = new(.95f, .93f, .88f) } };
            styleTitle ??= new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, normal = { textColor = new(1f, .82f, .44f) } };
            stylePrompt ??= new GUIStyle(GUI.skin.box) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            if (styleAr == null)
            {
                styleAr = new GUIStyle(GUI.skin.label)
                {
                    font = ImpoundArabic.GetArabicFont(19),
                    fontSize = 19,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleRight,
                    wordWrap = true,
                    normal = { textColor = new(1f, .92f, .72f) }
                };
            }
        }

        void OnGUI()
        {
            if (!running) return;
            EnsureStyles();
            float w = Screen.width, h = Screen.height;
            var old = GUI.color;

            // Top-Left Mission Header
            GUI.color = new(.05f, .06f, .07f, .86f);
            GUI.DrawTexture(new Rect(18, 16, 400, 62), Texture2D.whiteTexture);
            GUI.color = new(1f, .76f, .36f);
            GUI.DrawTexture(new Rect(18, 16, 4, 62), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(30, 20, 380, 26), $"THE IMPOUND YARD  |  {ImpoundArabic.Shape("الحجز البلدي")}", styleTitle);
            string tapeTag = HasEvidence(ImpoundEvidenceFlags.TapeRecovered) ? "TAPE: RECOVERED" : $"CLUE: Plate ..{activeCase.KnownPlateSuffix} (Color Lied)";
            GUI.Label(new Rect(30, 48, 380, 24), $"{tapeTag}   |   TAB Evidence Board", styleEn);

            // Top-Right Suspicion & Mode Meter
            GUI.color = new(.05f, .06f, .07f, .86f);
            GUI.DrawTexture(new Rect(w - 260, 16, 242, 54), Texture2D.whiteTexture);
            GUI.color = suspicion >= 60 ? new(.92f, .28f, .18f) : suspicion >= 28 ? new(.96f, .74f, .22f) : new(.38f, .78f, .52f);
            GUI.DrawTexture(new Rect(w - 260, 66, 242 * Mathf.Clamp01(suspicion / 100f), 4), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(w - 248, 22, 220, 22), $"YARD STATUS: {suspicionStatus} ({suspicion:F0}%)", styleEn);
            GUI.Label(new Rect(w - 248, 42, 220, 20), twoPlayerCoop ? "CO-OP READY  |  L Light" : "SOLO OFFLINE  |  L Light", styleEn);

            // Context Prompt
            if (!string.IsNullOrEmpty(promptText) && !DialogueOpen && !evidenceBoardOpen && outcome == ImpoundOutcome.None)
            {
                float pw = Mathf.Clamp(promptText.Length * 9f + 42f, 260f, 640f);
                GUI.Box(new Rect((w - pw) * .5f, h * .64f, pw, 32), promptText, stylePrompt);
            }

            // Bilingual Caption Bar (Joined Arabic + English)
            if (elapsed < captionUntil && !DialogueOpen && outcome == ImpoundOutcome.None)
            {
                float bw = Mathf.Min(760f, w - 60f);
                GUI.color = new(.04f, .05f, .06f, .90f);
                GUI.DrawTexture(new Rect((w - bw) * .5f, h - 104, bw, 82), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect((w - bw) * .5f + 16, h - 98, bw - 32, 34), ImpoundArabic.Shape(captionAr), styleAr);
                GUI.Label(new Rect((w - bw) * .5f + 16, h - 60, bw - 32, 34), captionEn, styleEn);
            }

            // Active NPC Dialogue Panel
            if (DialogueOpen)
            {
                float bw = Mathf.Min(780f, w - 60f), bh = 250f;
                float bx = (w - bw) * .5f, by = h - bh - 26f;
                GUI.color = new(.05f, .06f, .07f, .94f);
                GUI.DrawTexture(new Rect(bx, by, bw, bh), Texture2D.whiteTexture);
                GUI.color = new(1f, .76f, .36f);
                GUI.DrawTexture(new Rect(bx, by, bw, 4), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(bx + 18, by + 12, bw - 36, 26), speakerHeader, styleTitle);
                GUI.Label(new Rect(bx + 18, by + 42, bw - 36, 36), ImpoundArabic.Shape(dialogueAr), styleAr);
                GUI.Label(new Rect(bx + 18, by + 82, bw - 36, 44), dialogueEn, styleEn);
                for (int i = 0; i < dialogueChoices.Count; i++)
                {
                    if (GUI.Button(new Rect(bx + 18, by + 134 + i * 34, bw - 36, 30), dialogueChoices[i].LabelEn))
                        dialogueChoices[i].OnPick?.Invoke();
                }
            }

            // Shared Evidence Comparison Board (TAB)
            if (evidenceBoardOpen)
            {
                float bw = Mathf.Min(840f, w - 60f), bh = 370f;
                float bx = (w - bw) * .5f, by = (h - bh) * .5f;
                GUI.color = new(.06f, .07f, .08f, .96f);
                GUI.DrawTexture(new Rect(bx, by, bw, bh), Texture2D.whiteTexture);
                GUI.color = new(1f, .76f, .36f);
                GUI.DrawTexture(new Rect(bx, by, bw, 4), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(bx + 18, by + 12, bw - 36, 28), $"CASE {activeCase.CaseCode} EVIDENCE BOARD  |  {ImpoundArabic.Shape("ملف التحقيق")}   [TAB Close]", styleTitle);
                GUI.Label(new Rect(bx + 18, by + 46, bw - 36, 24), $"1. Owner Clue: Plate ends in ..{activeCase.KnownPlateSuffix}  |  Driver lied: claimed '{activeCase.DriverClaimedColor}'", styleEn);
                GUI.Label(new Rect(bx + 18, by + 74, bw - 36, 24), HasEvidence(ImpoundEvidenceFlags.TowPhotoInspected)
                    ? $"2. Tow Photo: {activeCase.TowPhotoVisualClue}"
                    : "2. Tow Photo: [Not yet inspected — check Impound Office corkboard]", styleEn);
                GUI.Label(new Rect(bx + 18, by + 102, bw - 36, 24), HasEvidence(ImpoundEvidenceFlags.MechanicNoteRead)
                    ? $"3. Mechanic's Note: {activeCase.MechanicClueEnglish}"
                    : "3. Mechanic's Note: [Not yet read — check Inspection Pit workbench or help Ragab]", styleEn);

                GUI.Label(new Rect(bx + 18, by + 140, bw - 36, 24), HasEvidence(ImpoundEvidenceFlags.IntakeLedgerRead)
                    ? "INTAKE LEDGER — 3 DAWN TAXIS (Press 1 / 2 / 3 to Pin for Partner):"
                    : "INTAKE LEDGER — [Inspect ledger inside Impound Office to list the 3 candidate cars]", styleTitle);

                if (HasEvidence(ImpoundEvidenceFlags.IntakeLedgerRead))
                {
                    for (int i = 0; i < 3; i++)
                    {
                        var c = activeCase.Candidates[i];
                        string pin = pinnedCandidateIndex == i ? "  [PINNED]" : "";
                        GUI.Label(new Rect(bx + 24, by + 172 + i * 54, bw - 48, 48),
                            $"[{i + 1}] Chalk #{c.ChalkNumber}  ({c.BayLabel}, {c.IntakeTime})  |  Plate: {c.PlateDigits}  |  Paint: {c.VisibleColorName}\n      Visual: {c.VisualMarkerLabel}{pin}", styleEn);
                    }
                }
            }

            // Outcome Aftermath Screen
            if (outcome != ImpoundOutcome.None)
            {
                float bw = Mathf.Min(740f, w - 60f), bh = 250f;
                float bx = (w - bw) * .5f, by = (h - bh) * .5f;
                GUI.color = new(.04f, .05f, .06f, .96f);
                GUI.DrawTexture(new Rect(bx, by, bw, bh), Texture2D.whiteTexture);
                GUI.color = new(1f, .76f, .36f);
                GUI.DrawTexture(new Rect(bx, by, bw, 4), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(bx + 20, by + 16, bw - 40, 28), $"JOB COMPLETE — {outcome}  (Seed {activeCase.Seed})", styleTitle);
                GUI.Label(new Rect(bx + 20, by + 56, bw - 40, 42), ImpoundArabic.Shape(lastResult.AftermathArabic), styleAr);
                GUI.Label(new Rect(bx + 20, by + 106, bw - 40, 54), lastResult.AftermathEnglish, styleEn);
                GUI.Label(new Rect(bx + 20, by + 170, bw - 40, 28),
                    $"Tape: {(lastResult.TapeRecovered ? "YES" : "NO")}  |  Car Returned: {(lastResult.CarReturnedToOwner ? "YES" : "NO")}  |  ID Risk: {(lastResult.IdentifiedRisk ? "HIGH" : "LOW")}  |  Wrong Guesses: {lastResult.WrongGuesses}", styleEn);
                GUI.Label(new Rect(bx + 20, by + 206, bw - 40, 26), "Press R to Replay Next Randomized Seed", styleTitle);
            }

            GUI.color = old;
        }
    }
}
