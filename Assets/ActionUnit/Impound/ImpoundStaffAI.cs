using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Harameya.Gameplay.Impound
{
    public sealed partial class ImpoundYardController
    {
        enum NpcRole { Clerk, Mechanic, Watchman, Owner }

        sealed class YardNpc
        {
            public NpcRole Role;
            public string NameAr, NameEn;
            public Transform Root;
            public Vector3[] Waypoints;
            public float[] Durations;
            public int WaypointIdx;
            public float DwellTimer, AlertTimer;
            public bool Distracted, Investigating;
            public Vector3 InvestigatePos;
            public int TalkCount;
        }

        sealed class DialogueChoice
        {
            public string LabelEn;
            public string LabelAr;
            public System.Action OnPick;
        }

        readonly List<YardNpc> staff = new();
        YardNpc activeDialogueNpc;
        string dialogueAr, dialogueEn, speakerHeader;
        readonly List<DialogueChoice> dialogueChoices = new();
        int mechanicJobStage; // 0=not started, 1=find wrench, 2=tighten pit car bolt, 3=test starter, 4=done!
        bool watchmanDistracted;
        float watchmanDistractUntil;
        float suspicion; // 0..100 non-combat escalation: <30 Calm, 30..64 Curious, 65..89 Challenging, >=90 Escorted back to gate!
        float maxSuspicion;
        int wrongGuesses;
        string suspicionStatus = "CALM";

        public float Suspicion => suspicion;
        public int MechanicJobStage => mechanicJobStage;
        public bool DialogueOpen => activeDialogueNpc != null;

        void SpawnYardPeople()
        {
            staff.Clear();
            activeDialogueNpc = null;
            mechanicJobStage = 0;
            watchmanDistracted = false;
            watchmanDistractUntil = 0;
            suspicion = maxSuspicion = 0;
            wrongGuesses = 0;

            Vector3 W(float x, float y, float z) => yardRoot.TransformPoint(x, y, z);

            // 1. The Clerk — الأستاذ صبري (Office desk <-> Tea corner)
            staff.Add(CreateNpc(NpcRole.Clerk, "الأستاذ صبري", "Clerk Sabry",
                new(.78f, .76f, .68f), new(.22f, .24f, .28f), new(.76f, .60f, .48f), false,
                new[] { W(10.0f, .12f, -10.5f), W(11.6f, 0f, -3.2f), W(8.8f, .12f, -12.0f) },
                new[] { 34f, 16f, 22f }));

            // 2. The Mechanic — الأسطى رجب (Inspection pit <-> Tow truck <-> Tea corner)
            staff.Add(CreateNpc(NpcRole.Mechanic, "الأسطى رجب", "Mechanic Ragab",
                new(.20f, .34f, .48f), new(.16f, .22f, .30f), new(.70f, .54f, .42f), true,
                new[] { W(-10.2f, .06f, 4.5f), W(-9.4f, 0f, -7.2f), W(11.4f, 0f, -1.8f) },
                new[] { 42f, 16f, 14f }));

            // 3. The Watchman — عم حسنين (Watch booth overlooking rows <-> Center aisle <-> Tea corner)
            staff.Add(CreateNpc(NpcRole.Watchman, "عم حسنين", "Watchman Hassanein",
                new(.46f, .48f, .50f), new(.18f, .20f, .22f), new(.66f, .52f, .40f), true,
                new[] { W(12.2f, 2.66f, 10.5f), W(-1.6f, 0f, 0.2f), W(13.2f, 0f, -2.6f) },
                new[] { 28f, 24f, 14f }));

            // 4. The Taxi Owner — أبو كريم (Main Gate <-> Tea corner)
            staff.Add(CreateNpc(NpcRole.Owner, "أبو كريم", "Owner Abu Kareem",
                new(.42f, .30f, .22f), new(.20f, .22f, .26f), new(.72f, .56f, .44f), false,
                new[] { W(-5.2f, 0f, -13.2f), W(12.4f, 0f, -3.5f) },
                new[] { 38f, 18f }));
        }

        YardNpc CreateNpc(NpcRole role, string nameAr, string nameEn, Color shirt, Color trousers, Color skin, bool hasCap, Vector3[] waypoints, float[] durations)
        {
            var root = new GameObject("NPC_" + role).transform;
            root.SetParent(yardRoot, false);
            root.position = waypoints[0];

            // Build readable late-2000s articulated figure (self-contained, works offline without Cast!)
            var mShirt = Mat("NpcShirt_" + role, shirt, .02f, .18f);
            var mPants = Mat("NpcPants_" + role, trousers, .02f, .16f);
            var mSkin = Mat("NpcSkin_" + role, skin, .02f, .24f);
            var mHair = Mat("NpcHair_" + role, new(.12f, .10f, .09f), .04f, .20f);
            var mCap = Mat("NpcCap_" + role, new(.14f, .20f, .28f), .06f, .25f);

            Box(root, "LegL", new(-.11f, .44f, 0), new(.17f, .88f, .19f), mPants, false);
            Box(root, "LegR", new(.11f, .44f, 0), new(.17f, .88f, .19f), mPants, false);
            Box(root, "Torso", new(0, 1.15f, 0), new(.44f, .58f, .24f), mShirt, false);
            Box(root, "ArmL", new(-.29f, 1.12f, 0), new(.13f, .54f, .14f), mShirt, false);
            Box(root, "ArmR", new(.29f, 1.12f, 0), new(.13f, .54f, .14f), mShirt, false);
            Box(root, "Head", new(0, 1.58f, 0), new(.22f, .25f, .23f), mSkin, false);
            if (hasCap)
            {
                Box(root, "CapCrown", new(0, 1.72f, 0), new(.24f, .09f, .25f), mCap, false);
                Box(root, "CapBrim", new(0, 1.69f, .14f), new(.22f, .03f, .12f), mCap, false);
            }
            else
            {
                Box(root, "Hair", new(0, 1.71f, -.02f), new(.23f, .08f, .24f), mHair, false);
            }
            var col = root.gameObject.AddComponent<CapsuleCollider>();
            col.center = up * .9f;
            col.height = 1.8f;
            col.radius = .34f;

            return new YardNpc
            {
                Role = role, NameAr = nameAr, NameEn = nameEn, Root = root,
                Waypoints = waypoints, Durations = durations, DwellTimer = durations[0]
            };
        }

        void UpdateStaffAI()
        {
            if (watchmanDistracted && elapsed > watchmanDistractUntil)
                watchmanDistracted = false;

            // Gentle suspicion decay when out of sight
            suspicion = Mathf.MoveTowards(suspicion, 0f, dt * 1.4f);

            foreach (var npc in staff)
            {
                if (!npc.Root) continue;
                if (npc == activeDialogueNpc)
                {
                    Vector3 face = ProjectOnPlane(playerPos - npc.Root.position, up);
                    if (face.sqrMagnitude > .01f)
                        npc.Root.rotation = Quaternion.RotateTowards(npc.Root.rotation, Quaternion.LookRotation(face), dt * 260f);
                    continue;
                }

                // Special Watchman distraction override (Ragab revs engine at pit!)
                Vector3 goal = npc.Waypoints[npc.WaypointIdx];
                if (npc.Role == NpcRole.Watchman && watchmanDistracted)
                {
                    goal = PitCarPos + right * 2.5f;
                }
                else if (npc.Investigating)
                {
                    goal = npc.InvestigatePos;
                    npc.AlertTimer -= dt;
                    if (npc.AlertTimer <= 0 || Distance(npc.Root.position, goal) < 1.3f)
                    {
                        npc.Investigating = false;
                        npc.DwellTimer = 4f;
                    }
                }
                else if (npc.Role == NpcRole.Owner && mainGateOpen)
                {
                    goal = MainGatePos + new Vector3(-2.6f, 0, 2.2f);
                }

                float dist = ProjectOnPlane(goal - npc.Root.position, up).magnitude;
                if (dist > .45f)
                {
                    Vector3 dir = (goal - npc.Root.position).normalized;
                    float spd = npc.Investigating ? 2.6f : 1.45f;
                    npc.Root.position = MoveTowards(npc.Root.position, goal, spd * dt);
                    Vector3 flat = ProjectOnPlane(dir, up);
                    if (flat.sqrMagnitude > .01f)
                        npc.Root.rotation = Quaternion.RotateTowards(npc.Root.rotation, Quaternion.LookRotation(flat), dt * 200f);
                }
                else if (!npc.Investigating && !(npc.Role == NpcRole.Watchman && watchmanDistracted))
                {
                    // Face yard center when on Watch Booth!
                    if (npc.Role == NpcRole.Watchman && npc.WaypointIdx == 0)
                    {
                        Vector3 yardLook = ProjectOnPlane(yardRoot.position - npc.Root.position, up);
                        if (yardLook.sqrMagnitude > .01f)
                            npc.Root.rotation = Quaternion.RotateTowards(npc.Root.rotation, Quaternion.LookRotation(yardLook), dt * 120f);
                    }
                    npc.DwellTimer -= dt;
                    if (npc.DwellTimer <= 0)
                    {
                        npc.WaypointIdx = (npc.WaypointIdx + 1) % npc.Waypoints.Length;
                        npc.DwellTimer = npc.Durations[npc.WaypointIdx];
                    }
                }

                // Watchman / Clerk sightline detection when player tampers with cars or office without permission!
                if (npc.Role == NpcRole.Watchman || npc.Role == NpcRole.Clerk)
                {
                    CheckStaffVision(npc);
                }
            }

            suspicionStatus = suspicion >= 88f ? "DISCOVERED" : suspicion >= 60f ? "CHALLENGED" : suspicion >= 28f ? "CURIOUS" : "CALM";
            if (suspicion > maxSuspicion) maxSuspicion = suspicion;

            // Non-combat discovery consequence: Watchman escorts player back to Main Gate & clears immediate heat (recoverable!)
            if (suspicion >= 96f && !drivingTaxi && outcome == ImpoundOutcome.None)
            {
                suspicion = 42f;
                identifiedRisk = true;
                playerPos = yardRoot.TransformPoint(-2.0f, .05f, -14.2f);
                if (playerBody) { playerBody.enabled = false; playerRoot.position = playerPos; playerBody.enabled = true; }
                ShowCaption("عم حسنين: ممنوع التجول بين العربيات! ارجع للبوابة يا أستاذ",
                            "Hassanein: No wandering between impounded cars! Back to the gate now!");
            }
        }

        void CheckStaffVision(YardNpc npc)
        {
            if (npc.Role == NpcRole.Watchman && watchmanDistracted) return;
            Vector3 eye = npc.Root.position + up * 1.55f;
            Vector3 pEye = playerPos + up * (crouched ? .95f : 1.55f);
            Vector3 delta = pEye - eye;
            float range = delta.magnitude;
            float maxR = npc.Role == NpcRole.Watchman ? (crouched ? 13f : 22f) : 11f;
            if (range > maxR) return;
            if (Dot(npc.Root.forward, delta.normalized) < .38f) return;

            bool inRestrictedRow = playerPos.z > yardRoot.position.z - 6.2f && playerPos.z < yardRoot.position.z + 13.5f && Mathf.Abs(playerPos.x - yardRoot.position.x) < 7.8f;
            bool inOfficeBack = Distance(playerPos, LedgerPos) < 2.2f && !HasEvidence(ImpoundEvidenceFlags.ClerkReleaseStamp);
            if (!inRestrictedRow && !inOfficeBack) return;

            if (!Physics.Linecast(eye, pEye, ~0, QueryTriggerInteraction.Ignore))
            {
                float rate = (drivingTaxi ? 36f : inOfficeBack ? 18f : 11f) * (crouched ? .55f : 1f);
                AddSuspicion(rate * dt, playerPos, npc);
            }
        }

        void AddSuspicion(float amount, Vector3 sourcePos, YardNpc responder = null)
        {
            suspicion = Mathf.Clamp(suspicion + amount, 0f, 100f);
            if (suspicion > maxSuspicion) maxSuspicion = suspicion;
            if (suspicion >= 45f)
            {
                var wm = responder ?? staff.Find(n => n.Role == NpcRole.Watchman);
                if (wm != null && !watchmanDistracted)
                {
                    wm.Investigating = true;
                    wm.InvestigatePos = sourcePos;
                    wm.AlertTimer = 9f;
                }
            }
        }

        void OpenNpcDialogue(YardNpc npc)
        {
            activeDialogueNpc = npc;
            npc.TalkCount++;
            speakerHeader = $"{npc.NameEn}   |   {ImpoundArabic.Shape(npc.NameAr)}";
            dialogueChoices.Clear();

            switch (npc.Role)
            {
                case NpcRole.Owner:
                    AddEvidence(ImpoundEvidenceFlags.OwnerInterviewed | ImpoundEvidenceFlags.PartialPlateKnown | ImpoundEvidenceFlags.ColorLieKnown);
                    if (mainGateOpen && !tapeOnlyMode)
                    {
                        dialogueAr = "البوابة اتفتحت! لو سلمتني التاكسي هفضل شايلك الجميل العمر كله.";
                        dialogueEn = "The gate is open! Hand my taxi over and I'll owe you my life—and give you an alibi.";
                    }
                    else
                    {
                        dialogueAr = $"الراجل اللي استلف التاكسي كدب وقال إنها {activeCase.DriverClaimedColor}.. آخر رقمين في النمرة {ImpoundArabic.ToArabicDigits(activeCase.KnownPlateSuffix)}.";
                        dialogueEn = $"The guy who took my cab lied and wrote '{activeCase.DriverClaimedColor}' on the slip. My real plate ends in {activeCase.KnownPlateSuffix}.";
                    }
                    dialogueChoices.Add(new DialogueChoice
                    {
                        LabelEn = "[1] Ask what the stranger left inside the cab",
                        LabelAr = "اسأله الغريب ساب إيه جوه العربية",
                        OnPick = () =>
                        {
                            dialogueAr = "كان معاه شريط كاسيت قديم.. خباه قبل الونش ما يجرها. الأسطى رجب شاف كل حاجة في الورشة.";
                            dialogueEn = "He had an old cassette tape—hid it before the tow truck hooked us. Ask Ragab by the inspection pit.";
                        }
                    });
                    if (mainGateOpen)
                    {
                        dialogueChoices.Add(new DialogueChoice
                        {
                            LabelEn = "[2] Hand over the taxi keys to Abu Kareem (Exit: Return Car to Owner)",
                            LabelAr = "سلم مفتاح التاكسي لأبو كريم (نهاية: إرجاع العربية لصاحبها)",
                            OnPick = () => CompleteJob(ImpoundOutcome.ReturnToOwner)
                        });
                    }
                    dialogueChoices.Add(new DialogueChoice { LabelEn = "[3] Step back", LabelAr = "خلاص شكرا", OnPick = CloseDialogue });
                    break;

                case NpcRole.Clerk:
                    dialogueAr = "أهلا يا أستاذ.. لو جاي تستلم عربية لازم توصل رسمي ورقم الحجز. أنا مروح قبل المغرب.";
                    dialogueEn = "Welcome. If you're here to claim a car I need an official number. I'm closing up before sunset.";
                    dialogueChoices.Add(new DialogueChoice
                    {
                        LabelEn = "[1] Talk your way in: ask to check the Intake Ledger for plate .." + activeCase.KnownPlateSuffix,
                        LabelAr = "اتكلم معاه بهدوء عشان تشوف دفتر الحجز",
                        OnPick = () =>
                        {
                            AddEvidence(ImpoundEvidenceFlags.IntakeLedgerRead);
                            dialogueAr = "طيب بص في الدفتر بسرعة.. التلات عربيات دول دخلوا الفجر، وصورة الونش متعلقة على اللوحة ورايا.";
                            dialogueEn = "Fine, quick glance at the ledger—three taxis came in before dawn. The tow photo is pinned on the corkboard behind me.";
                        }
                    });
                    dialogueChoices.Add(new DialogueChoice
                    {
                        LabelEn = HasEvidence(ImpoundEvidenceFlags.MechanicHelped)
                            ? "[2] Use Ragab's vouch to get the Official Release Stamp & open Main Gate"
                            : "[2] Press for a release stamp (raises suspicion unless Ragab vouches)",
                        LabelAr = "اطلب ختم الإفراج وفتح البوابة الرئيسية",
                        OnPick = () =>
                        {
                            if (HasEvidence(ImpoundEvidenceFlags.MechanicHelped) || suspicion < 35f)
                            {
                                AddEvidence(ImpoundEvidenceFlags.ClerkReleaseStamp);
                                mainGateOpen = true;
                                dialogueAr = "ماشي يا سيدي.. الختم أهو وفتحتلك البوابة الرئيسية. بس اوعى تعمل دوشة!";
                                dialogueEn = "Alright, here's the release stamp—I've opened the Main Rolling Gate. Just keep it quiet!";
                            }
                            else
                            {
                                AddSuspicion(22f, playerPos, npc);
                                dialogueAr = "إنت مستعجل ليه؟ مش هختم حاجة من غير ورق سليم! يا عم حسنين خليك صاحي!";
                                dialogueEn = "Why the rush? No stamp without proper papers! Hassanein, keep an eye on this one!";
                            }
                        }
                    });
                    dialogueChoices.Add(new DialogueChoice { LabelEn = "[3] Leave office", LabelAr = "مع السلامة", OnPick = CloseDialogue });
                    break;

                case NpcRole.Mechanic:
                    if (mechanicJobStage == 0)
                    {
                        dialogueAr = "يا باشا إيدي مليانة شحم.. مفتاح ١٤ على عربية العدة هناك. لو ساعدتني أربط السير هقولك التاكسي فين.";
                        dialogueEn = "My hands are soaked in oil—grab the 14mm wrench on my red cart, help me bolt this belt, and I'll tell you where the tape is.";
                        dialogueChoices.Add(new DialogueChoice
                        {
                            LabelEn = "[1] Agree to help Ragab with the pit repair job",
                            LabelAr = "وافق تساعد الأسطى رجب في تصليح العربية",
                            OnPick = () =>
                            {
                                mechanicJobStage = 1;
                                dialogueAr = "جدع! هات مفتاح ١٤ من عربية العدة الحمرا وتعالى عند العربية فوق الحفرة.";
                                dialogueEn = "Good man! Grab the 14mm wrench from the red tool cart, then tighten the belt on the pit car.";
                            }
                        });
                    }
                    else if (mechanicJobStage < 4)
                    {
                        dialogueAr = mechanicJobStage == 1
                            ? "مفتاح ١٤ فوق عربية العدة الحمرا جنبك."
                            : mechanicJobStage == 2
                                ? "اربط المسمار عند كبوت العربية فوق الحفرة."
                                : "شغل الكونتاكت عند العربية عشان نسمع الموتور.";
                        dialogueEn = mechanicJobStage == 1
                            ? "The 14mm wrench is sitting right on the red tool cart."
                            : mechanicJobStage == 2
                                ? "Tighten the alternator bolt under the open hood over the pit."
                                : "Crank the starter on the pit car to test the belt.";
                    }
                    else
                    {
                        AddEvidence(ImpoundEvidenceFlags.MechanicNoteRead | ImpoundEvidenceFlags.MechanicHelped);
                        dialogueAr = activeCase.MechanicClueArabic;
                        dialogueEn = activeCase.MechanicClueEnglish;
                        dialogueChoices.Add(new DialogueChoice
                        {
                            LabelEn = "[1] Ask Ragab to rev the engine and distract Watchman Hassanein (20s)",
                            LabelAr = "اطلب من رجب يدوس بنزين ويشغل عم حسنين",
                            OnPick = () =>
                            {
                                TriggerWatchmanDistraction(22f);
                                dialogueAr = "من عينيا! هخلي الموتور يزعق دلوقتي وحسنين هيجي يجري عندي. اتصرف إنت!";
                                dialogueEn = "Say no more! I'll rev this clunker—Hassanein will come running over. Go search the rows!";
                            }
                        });
                    }
                    dialogueChoices.Add(new DialogueChoice { LabelEn = "[3] Back to yard", LabelAr = "ماشي يا أسطى", OnPick = CloseDialogue });
                    break;

                case NpcRole.Watchman:
                    dialogueAr = suspicion >= 40f
                        ? "إنت بتلف ليه حوالين العربيات المحجوزة؟ وريني تصريحك!"
                        : "الجو سقعة والوردية طويلة.. خليك عند المكتب أو ركن الشاي يا أستاذ.";
                    dialogueEn = suspicion >= 40f
                        ? "Why are you poking around impounded cars? Show me your clearance!"
                        : "Chilly evening and a long shift. Stay near the office or the tea corner, please.";
                    dialogueChoices.Add(new DialogueChoice
                    {
                        LabelEn = "[1] De-escalate politely: say you're waiting with Abu Kareem for a tea",
                        LabelAr = "هدّي الجو وقوله مستني مع أبو كريم على كوباية شاي",
                        OnPick = () =>
                        {
                            suspicion = Mathf.Max(0f, suspicion - 24f);
                            dialogueAr = "ماشي يا سيدي.. اشرب شايك عند ركن الشاي ومتقربش من الصفوف من غير الأستاذ صبري.";
                            dialogueEn = "Fair enough—have your tea at the corner, just stay out of the car rows without Sabry.";
                        }
                    });
                    dialogueChoices.Add(new DialogueChoice { LabelEn = "[3] Excuse yourself", LabelAr = "عن إذنك", OnPick = CloseDialogue });
                    break;
            }
        }

        public void TriggerWatchmanDistraction(float durationSec)
        {
            watchmanDistracted = true;
            watchmanDistractUntil = elapsed + durationSec;
            ShowCaption("الأسطى رجب بيدور الموتور — عم حسنين رايح الحفرة!", "Ragab revs the pit engine — Watchman Hassanein heads over to check!");
        }

        void CloseDialogue()
        {
            activeDialogueNpc = null;
            dialogueChoices.Clear();
        }
    }
}
