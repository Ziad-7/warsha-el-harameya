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
            Piece(t, "Box", zero, kind == 5 ? new(.56f, .36f, .28f) : new(.61f, .32f, .36f), kind == 5 ? new(.93f, .61f, .12f) : metal);
            Piece(t, "Latch", up * .08f, new(.1f, .092f, .37f), kind == 3 ? Color.red : Color.white);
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
            if (!hero || !van) Debug.LogWarning("Action Play missing HeroCar or PrisonVan. Using district anchors.");
        }

        static Vector3 Flat(Vector3 v) => ProjectOnPlane(v, up);

        partial void Interact()
        {
            var p = player.position;
            bool press = Press(KeyCode.E);
            if (!rescued && Distance(p, VanDoor) < 2.6f && !Physics.Linecast(p + up, VanDoor + up, Mask, Solid))
            {
                hold = Held(KeyCode.E) ? hold + dt : 0;
                prompt = "Hold E    Free Hesham    " + Mathf.FloorToInt(hold * 100) + "%";
                if (hold >= 1)
                {
                    rescued = true;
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
                prompt = "E   Drive";
                if (press) Enter(nearest);
            }
            else if (carrying) prompt = "X   Stow payroll";
        }

        void Follow()
        {
            if (!rescued) return;
            Vector3 p = player.position;
            float gap = Flat(p - escort.position).magnitude;
            if (current != null && !boarded && Mathf.Abs(current.speed) < .25f)
            {
                prompt = "Waiting for Hesham   " + Mathf.CeilToInt(gap) + " m";
                waitForBoarding += dt;
                if (waitForBoarding > (gap > 35 ? 6 : 3) && gap > 3.4f)
                {
                    // Recover behind a stopped vehicle when local steering cannot clear a parked row.
                    escort.position = Safe(seat.TransformPoint(1.65f, 0, -1.6f));
                    breadcrumbs.Clear();
                    waitForBoarding = 0;
                    return;
                }
            }
            else waitForBoarding = 0;
            if (current != null && (boarded || gap < 3.4f && Mathf.Abs(current.speed) < 3))
            {
                if (!boarded)
                {
                    current.guestOpen = .85f;
                    prompt = "Hesham aboard";
                    Sound(Cue.Door, seat.position, .32f, "Hesham aboard");
                }
                boarded = true;
                escort.position = current.guest ? current.guest.position : seat.TransformPoint(.4f, .54f, .32f);
                escort.rotation = seat.rotation;
                breadcrumbs.Clear();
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
            FleetTick();
            PeopleTick();
            if (!finished) Follow();
        }

        sealed partial class Person
        {
            public Transform root, path;
            public Animator anim;
            public int index, hp = 100;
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

        void Investigate(Person a, Vector3 at)
        {
            if (a.civilian) { React(a, at, true, false); return; }
            if (a.aware) return;
            a.last = at;
            a.focus = clock + 6;
            a.goal = at;
        }

        partial void OnSignal(string key, Vector3 position)
        {
            if (!live) return;
            if (key == "Alarm") { alarm = true; return; }
            if (key == "CheckpointRestore")
            {
                ClearDriver(true); Stow();
                rescued = FilmLink.Rescued;
                alarm = FilmLink.Alarm;
                secured = FilmLink.CaseTaken;
                pay.gameObject.SetActive(!secured);
                vitality = 100;
                SpawnOnFoot();
                return;
            }
            if (key != "Noise" && key != "Shot") return;
            Disturb(position, key == "Shot" ? 58 : 18, key == "Shot", false);
        }

        partial void Hit(RaycastHit hit, int damage)
        {
            foreach (var a in people) if (a.hp > 0 && hit.collider.transform.IsChildOf(a.root))
            {
                a.hp -= damage;
                if (a.hp <= 0) Vacate(a);
                Investigate(a, player.position);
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
                var t = a.root;
                if (a.civilian) { Routine(a); continue; }
                if (clock >= a.think)
                {
                    a.think = clock + .13f;
                    Detect(a);
                    if (a.focus < clock)
                    {
                        a.aware = false;
                        if (Distance(t.position, a.goal) < 1.35f || a.goal == a.last)
                        {
                            a.index = (a.index + 1) % a.path.childCount;
                            a.goal = a.path.GetChild(a.index).position;
                        }
                    }
                    else if (!a.aware && Distance(t.position, a.goal) < 1.3f)
                        a.goal = a.last + Flat(Random.insideUnitSphere) * 4;
                }
                float speed = Travel(t, a.goal, a.focus > clock ? 3.65f : 1.27f) / dt;
                if (a.anim) { a.anim.SetFloat("Speed", speed); a.anim.SetBool("Alert", a.focus > clock); }
            }
            if (alarm && patrol && reinforcements < 2 && clock >= threatTime)
            {
                threatTime = clock + 9;
                reinforcements++;
                foreach (Transform at in patrol) if (Hidden(at.position) && Clear(at.position))
                { Spawn(patrol, at.GetSiblingIndex(), false); break; }
            }
        }

        void Detect(Person a)
        {
            var t = a.root;
            Vector3 eye = t.position + up * 1.53f, delta = (seat ? driverPose.position + up * .62f : cam.transform.position) - eye;
            float range = delta.magnitude;
            bool seen = range < (body.height < 1.4f && !seat ? 16 : 30) &&
                (range < 4 || Dot(t.forward, delta.normalized) > (a.aware ? -.26f : .45f));
            if (seen && Physics.Raycast(eye, delta, out var h, range, Mask, Solid))
                seen = h.transform == player || (seat && h.transform.IsChildOf(seat));
            a.suspicion = Mathf.Clamp01(a.suspicion + (seen ? (range < 8 ? .48f : .16f) : -.1f));
            if (!seen)
            {
                if (a.aware && clock > a.duck) { a.aware = false; a.goal = a.last; }
                return;
            }
            if (a.suspicion < 1 && !a.aware) return;
            if (!a.aware)
            {
                a.shoot = clock + Random.Range(.68f, 1.34f);
                Sound(Cue.Gear, eye, .35f, "Guard alerted");
            }
            a.aware = true;
            a.focus = clock + 7;
            a.last = player.position;
            if (!alarm)
            {
                alarm = true;
                threatTime = clock + 4;
                FilmLink.Send("Alarm", t.position);
                foreach (var ally in people) if (ally != a && Distance(ally.root.position, t.position) < 32) Investigate(ally, a.last);
            }
            if (clock > a.duck)
            {
                a.goal = range > 11 ? a.last : t.position;
                if (cover) foreach (Transform point in cover)
                    if (Distance(point.position, t.position) < 7 && Distance(point.position, a.last) > 4)
                    { a.goal = point.position; break; }
                a.duck = clock + 1.6f;
            }
            if (clock < a.shoot) return;
            a.shoot = clock + Random.Range(1.05f, 1.95f);
            Disturb(eye, 45, true, false);
            Sound(Cue.Carbine, eye, .79f, "Gunfire");
            var crossing = ProjectOnPlane(velocity, delta.normalized).magnitude;
            float accuracy = Mathf.Lerp(.78f, .21f, range / 30) * Mathf.Lerp(1, .46f, crossing / 6);
            if (Random.value > accuracy) return;
            if (current != null) current.integrity -= 9;
            else vitality = Mathf.Max(0, vitality - 10);
            hurt = clock + .52f;
            if (vitality <= 0) { ClearDriver(true); Stow(); finished = true; FilmLink.Send("PlayerDown", player.position); }
        }
    }
}
