using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Vector3;

namespace Harameya.Gameplay
{
    public sealed partial class ActionRig
    {
        readonly List<Transform> loot = new();
        readonly string[] supply = { "Kite C", "Port 12", "Ammunition", "Field kit", "Pocket radio", "Payroll case" };
        readonly Queue<Vector3> breadcrumbs = new();
        Vector3 lastTrail;
        float hold, stuck, threatTime, waitForBoarding;
        public bool CompanionAboard => boarded;
        Transform pay;
        Vector3 VanDoor => Point("VanDoor", 42, 12);

        partial void PrepareWorld()
        {
            Arm();
            foreach (string id in new[] { "Spawn", "VanDoor", "Payroll", "Ferry", "Market", "Mill", "Patrol", "Cover", "Pedestrians", "Parking", "LaneNodes", "SedanModel", "VanModel", "CoachModel", "TaxiModel", "PickupModel" })
                if (!FilmLink.Find(id)) Debug.LogWarning("Action missing anchor " + id);
        }

        void Supply(int kind, Vector3 p)
        {
            if (Floor(p, out var floor)) p = floor;
            var t = Node(supply[kind], transform);
            t.position = p + up * .24f;
            Color metal = new(.14f, .2f, .21f);
            Piece(t, "Box", zero, kind == 5 ? new(.56f, .36f, .28f) : new(.61f, .32f, .36f), kind == 5 ? new(.93f, .61f, .12f) : metal, .4f, .35f);
            Piece(t, "Latch", up * .08f, new(.1f, .092f, .37f), kind == 3 ? Color.red : Color.white, .3f, .4f);
            if (kind < 2)
            {
                var display = Instantiate(models[kind + 1], t);
                display.localPosition = up * .25f;
                display.localRotation = Quaternion.Euler(0, 90, 0);
                display.gameObject.SetActive(true);
            }
            loot.Add(t);
            if (kind == 5) pay = t;
        }

        partial void BindWorld()
        {
            Traffic();
            Supply(0, Point("Mill", 5, -47) + left * 1.4f);
            Supply(1, Point("Market", -110, 34) + right * 1.4f);
            Supply(2, Point("Spawn", -122, -117) + right * 2.2f);
            Supply(3, VanDoor + back * 2);
            Supply(4, Point("Market", -110, 34) + back * 2);
            Supply(5, Point("Payroll", -20, 73));
            pay.gameObject.SetActive(!secured);
            SpawnPeople();
            ResolveMarketLife();
            ResetCrewAndPickup();
            if (!hero || !van) Debug.LogWarning("Action Play missing HeroCar or PrisonVan. Using district anchors.");
        }

        static Vector3 Flat(Vector3 v) => ProjectOnPlane(v, up);

        partial void Interact()
        {
            if (handsetActive || binocularsOpen) return;
            var p = player.position;
            bool press = Press(KeyCode.E);
            if (!rescued && Distance(p, VanDoor) < 2.6f && !Physics.Linecast(p + up, VanDoor + up, Mask, Solid))
            {
                hold = Held(KeyCode.E) ? hold + dt : 0;
                prompt = "Hold E    Free Hesham    " + Mathf.FloorToInt(hold * 100) + "%";
                if (hold >= 1)
                {
                    rescued = true;
                    crewWaitOrder = crewBoardOrder = false;
                    escort.position = Safe(VanDoor + left);
                    lastTrail = p;
                    var door = Socket(van, "RearDoor");
                    if (door) door.Rotate(up, 106);
                    Sound(Cue.Door, VanDoor);
                    FilmLink.Send("Rescue", VanDoor);
                    hold = 0;
                }
                return;
            }
            hold = 0;

            // Phase 4 nonlethal disengagement: neutralize/surrender isolated officer from behind or in smoke
            foreach (var g in people)
            {
                if (g.civilian || g.hp <= 0 || g.surrendered) continue;
                float gd = Distance(p, g.root.position);
                if (gd < 2.0f && (g.alertState < AlertState.Pursuit || IsObscuredBySmoke(p + up, g.root.position + up)))
                {
                    prompt = "E   Disarm & disengage officer (nonlethal)";
                    if (press)
                    {
                        TriggerSurrender(g, "Officer disarmed — no shots fired");
                        return;
                    }
                    return;
                }
            }

            // Phase 3/4 Market interactions: Workshop Key, Service Gate, Unwelcome Witness
            if (TryMarketInteract(p, press)) return;

            float best = 2.25f;
            int index = -1;
            for (int i = 0; i < loot.Count; i++)
            {
                var t = loot[i];
                if (!t.gameObject.activeSelf) continue;
                float d = Distance(p, t.position);
                if (d < best) { best = d; index = i; }
            }
            if (index >= 0)
            {
                prompt = "E   " + supply[index];
                if (!press) return;
                switch (index)
                {
                    case 0: case 1: owned[index + 1] = true; SelectGun(index + 1); break;
                    case 2: for (int j = 0; j < 3; j++) reserve[j] = Mathf.Min(reserve[j] + capacity[j], capacity[j] * 4); break;
                    case 3: meds = Mathf.Min(3, meds + 1); break;
                    case 4: radios = Mathf.Min(4, radios + 1); break;
                    case 5:
                        carrying = secured = true;
                        SelectGun(0);
                        FilmLink.Send("CaseTaken", p);
                        break;
                }
                loot[index].gameObject.SetActive(false);
                Sound(Cue.Bolt, p);
                return;
            }
            Vehicle nearest = null;
            best = 2.1f;
            foreach (var v in fleet)
            {
                if (!v.root || v.integrity <= 0 || Mathf.Abs(v.speed) > 1.5f) continue;
                Vector3 local = v.root.InverseTransformPoint(p);
                local.x = Mathf.Abs(local.x) - .92f;
                local.z -= .32f;
                if (local.magnitude < best) { best = local.magnitude; nearest = v; }
            }
            if (nearest != null)
            {
                prompt = nearest.isPickupCar ? "E   Drive getaway car" : "E   Drive";
                if (press) Enter(nearest);
            }
            else if (carrying) prompt = "X   Stow payroll";
        }

        void Follow()
        {
            if (!rescued) return;
            Vector3 p = player.position;
            float gap = Flat(p - escort.position).magnitude;

            // Player entered a vehicle -> override Wait order so Hesham comes to board the reserved passenger seat!
            if (current != null)
            {
                crewWaitOrder = false;
                if (!boarded && Mathf.Abs(current.speed) < .25f)
                {
                    prompt = "Waiting for Hesham   " + Mathf.CeilToInt(gap) + " m";
                    waitForBoarding += dt;
                    if (waitForBoarding > (gap > 35 ? 6 : 3) && gap > 3.4f)
                    {
                        escort.position = Safe(seat.TransformPoint(1.65f, 0, -1.6f));
                        breadcrumbs.Clear();
                        waitForBoarding = 0;
                        return;
                    }
                }
                else waitForBoarding = 0;

                if (boarded || (gap < 3.4f && Mathf.Abs(current.speed) < 3))
                {
                    if (!boarded)
                    {
                        current.guestOpen = .85f;
                        prompt = "Hesham aboard";
                        Sound(Cue.Door, seat.position, .32f, "Hesham aboard");
                    }
                    boarded = true;
                    crewBoardOrder = false;
                    escort.position = current.guest ? current.guest.position : seat.TransformPoint(.4f, .54f, .32f);
                    escort.rotation = seat.rotation;
                    breadcrumbs.Clear();
                }
                else
                {
                    Vector3 passengerSide = seat.TransformPoint(1.45f, 0, .25f);
                    Travel(escort, passengerSide, 6.2f);
                }
            }
            else if (crewBoardOrder && crewTargetCar != null && crewTargetCar.root)
            {
                // Tab command: Hesham walks to the reserved passenger door of the targeted parked car
                Vector3 doorPos = crewTargetCar.root.TransformPoint(1.55f, 0, .25f);
                if (Flat(doorPos - escort.position).magnitude > .85f)
                    Travel(escort, doorPos, 5.2f);
            }
            else if (crewWaitOrder)
            {
                // Tab command: Hesham holds safe cover spot until recalled
                if (Flat(crewHoldPoint - escort.position).magnitude > .65f)
                    Travel(escort, crewHoldPoint, 3.6f);
            }
            else if (gap > 1.55f)
            {
                if (Distance(lastTrail, p) > 1)
                {
                    breadcrumbs.Enqueue(p);
                    lastTrail = p;
                    if (breadcrumbs.Count > 35) breadcrumbs.Dequeue();
                }
                while (breadcrumbs.Count > 0 && Flat(breadcrumbs.Peek() - escort.position).magnitude < .65f) breadcrumbs.Dequeue();
                var target = breadcrumbs.Count == 0 ? p : breadcrumbs.Peek();
                float moved = Travel(escort, target, gap > 2.4f ? 7.8f : 4.5f);
                stuck = moved < dt ? stuck + dt : 0;
                if ((stuck > 2 || gap > 30) && !seat)
                {
                    escort.position = Safe(p - player.forward * 1.75f);
                    breadcrumbs.Clear();
                    stuck = 0;
                }
            }

            Vector3 dock = Point("Ferry", 208, 72);
            if (!seat && Distance(p, dock) < 6 && gap >= 3) prompt = "Wait for Hesham on deck";
            if (Distance(p, dock) < (seat ? 4 : 5) && (seat ? boarded : Distance(escort.position, dock) < 5 && gap < 3))
            {
                finished = true;
                FilmLink.Send("FerryReached", p);
            }
        }

        partial void Simulate()
        {
            if (!live) return;
            decisionsThisFrame = 0;
            FleetTick();
            UpdatePickupVehicle();
            UpdateMarketEvents();
            PeopleTick();
            UpdatePursuitLifecycle();
            if (!finished) Follow();
        }

        sealed partial class Person
        {
            public Transform root, path;
            public Animator anim;
            public int entityId, index, hp = 100;
            public bool civilian, aware;
            public float suspicion, focus, shoot, think, duck;
            public Vector3 last, goal;
        }
        readonly List<Person> people = new();
        Transform patrol, cover;
        int reinforcements;

        void SpawnPeople()
        {
            patrol = FilmLink.Find("Patrol");
            cover = FilmLink.Find("Cover");
            if (patrol) for (int i = 0; i < Mathf.Min(8, patrol.childCount); i += 2)
            {
                Spawn(patrol, i, false);
                Spawn(patrol, i, false, 1.45f);
            }
            Populate();
            ReadyWeapons();
        }

        void Spawn(Transform route, int index, bool civilian, float offset = 0, Vector3? spot = null)
        {
            var template = FilmLink.Find(civilian ? "CivilianModel" : "GuardModel");
            if (!template) { Debug.LogWarning("Action missing " + (civilian ? "CivilianModel" : "GuardModel")); return; }
            var start = route.GetChild(index);
            if (!civilian && Distance(start.position, Point("Spawn", -122, -117)) < 28) return;
            var t = Instantiate(template, spot ?? start.position + start.right * offset, start.rotation, transform);
            t.gameObject.SetActive(true);
            if (!t.GetComponentInChildren<Collider>())
            {
                var hit = t.gameObject.AddComponent<CapsuleCollider>();
                hit.center = up * .9f;
                hit.height = 1.8f;
                hit.radius = .32f;
            }
            var anim = t.GetComponentInChildren<Animator>();
            people.Add(new Person
            {
                entityId = civilian ? nextCivilianId++ : nextOfficerId++,
                root = t,
                anim = anim && anim.runtimeAnimatorController ? anim : null,
                civilian = civilian,
                path = route,
                index = index,
                goal = t.position,
                shoot = clock + 1
            });
        }

        float Travel(Transform actor, Vector3 target, float speed, float elapsed = 0)
        {
            if (elapsed == 0) elapsed = dt;
            var p = actor.position;
            Vector3 delta = Flat(target - p);
            if (delta.magnitude < .12f) return 0;
            for (int k = 0; k < 5; k++)
            {
                var dir = Quaternion.Euler(0, (k % 2 == 0 ? -1 : 1) * ((k + 1) / 2) * 44, 0) * delta.normalized;
                if (Physics.SphereCast(p + up * .83f, .25f, dir, out var h, .53f, Mask, Solid) && !h.transform.IsChildOf(actor)) continue;
                var dest = p + dir * Mathf.Min(speed * elapsed, delta.magnitude);
                if (!Physics.Raycast(dest + up * .42f, down, out var ground, 1, Mask, Solid) || ground.normal.y < .66f) continue;
                dest.y = ground.point.y;
                actor.SetPositionAndRotation(dest, Quaternion.RotateTowards(actor.rotation, Quaternion.LookRotation(dir), elapsed * 335));
                return Distance(p, dest);
            }
            return 0;
        }

        partial void OnSignal(string key, Vector3 position)
        {
            if (!live) return;
            switch (key)
            {
                case "Alarm":
                    alarm = true;
                    return;
                case "CheckpointRestore":
                    ClearDriver(true);
                    ExitBinoculars();
                    Stow();
                    handsetActive = false;
                    pursuitActive = false;
                    crewWaitOrder = crewBoardOrder = false;
                    rescued = FilmLink.Rescued;
                    alarm = FilmLink.Alarm;
                    secured = FilmLink.CaseTaken;
                    if (pay) pay.gameObject.SetActive(!secured);
                    vitality = 100;
                    SpawnOnFoot();
                    return;
                case "HandsetOpen":
                    ExitBinoculars();
                    handsetActive = true;
                    aim = loading = 0;
                    if (torch) torch.enabled = false;
                    return;
                case "HandsetClosed":
                    handsetActive = false;
                    return;
                case "CallPickup":
                    RequestPickup(position.sqrMagnitude > .01f ? position : player.position);
                    return;
                case "Noise":
                    Disturb(position, 18f, shot: false, horn: false);
                    return;
                case "Shot":
                    Disturb(position, 58f, shot: true, horn: false);
                    return;
            }
        }

        partial void Hit(RaycastHit hit, int damage)
        {
            foreach (var a in people) if (a.hp > 0 && hit.collider.transform.IsChildOf(a.root))
            {
                a.hp -= damage;
                if (a.hp <= 0)
                {
                    Vacate(a);
                    if (a.handProp) a.handProp.gameObject.SetActive(false);
                    if (!a.civilian) officersDownCount++;
                }
                else if (!a.civilian)
                {
                    // Directional reaction: flinch & face incoming fire, seek nearby cover!
                    Vector3 toShooter = Flat(player.position - a.root.position);
                    if (toShooter.sqrMagnitude > .01f) a.root.rotation = Quaternion.LookRotation(toShooter);
                    a.duck = 0;
                }
                InvestigateGuard(a, player.position, "Officer under fire!", 1.0f);
                EmitP4Cue(Harameya.P4.Verb.Damage, LocalSlotId, a.entityId, damage, hit.point);
                if (a.hp <= 0)
                {
                    if (a.anim) a.anim.SetBool("Down", true);
                    else a.root.Rotate(right, 86);
                    foreach (var col in a.root.GetComponentsInChildren<Collider>()) col.enabled = false;
                }
                return;
            }
        }

        void PeopleTick()
        {
            if (passenger) return;
            for (int i = 0; i < people.Count && !finished; i++)
            {
                var a = people[i];
                if (a.hp <= 0) continue;
                if (a.civilian) { Routine(a); continue; }
                UpdateGuardAI(a);
            }
            // Finite reinforcement dispatch ONLY while an officer actively sees/pursues Ziad,
            // dispatched to lastKnownPlayerPos (NEVER magic knowledge of current player position!)
            if (alarm && pursuitActive && ActiveGuardCount > 0 && patrol && reinforcements < 2 && clock >= threatTime)
            {
                threatTime = clock + 11f;
                foreach (Transform at in patrol)
                {
                    if (Hidden(at.position) && Clear(at.position) && Distance(at.position, player.position) > 26f)
                    {
                        reinforcements++;
                        Spawn(patrol, at.GetSiblingIndex(), false);
                        if (people.Count > 0)
                            InvestigateGuard(people[people.Count - 1], lastKnownPlayerPos, "Backup unit arriving", 0.80f);
                        break;
                    }
                }
            }
        }
    }
}
