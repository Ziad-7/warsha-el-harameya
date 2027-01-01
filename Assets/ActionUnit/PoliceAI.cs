using UnityEngine;
using static UnityEngine.Vector3;

namespace Harameya.Gameplay
{
    public sealed partial class ActionRig
    {
        enum AlertState { Calm, Suspicious, Investigating, Pursuit, Searching }

        sealed partial class Person
        {
            public AlertState alertState;
            public float stateTimer, lostSightTime, clueExpiry, barkCooldown;
            public string alertReason;
        }

        bool pursuitActive;
        float pursuitQuietTimer;
        Vector3 lastKnownPlayerPos;
        public bool PursuitActive => pursuitActive;
        public int ActiveGuardCount { get; private set; }
        public int SearchingGuardCount { get; private set; }

        void InvestigateGuard(Person a, Vector3 at, string reason, float suspicionBoost)
        {
            if (a == null || a.hp <= 0) return;
            if (a.civilian) { React(a, at, true, false); return; }
            if (a.alertState == AlertState.Pursuit)
            {
                a.last = at;
                a.focus = clock + 7f;
                return;
            }
            a.suspicion = Mathf.Clamp01(Mathf.Max(a.suspicion, suspicionBoost));
            a.last = at;
            a.goal = at;
            a.alertReason = reason;
            a.clueExpiry = clock + 10f; // Unreachable clues expire cleanly
            a.focus = clock + 8f;
            if (a.alertState == AlertState.Calm || a.alertState == AlertState.Suspicious)
            {
                a.alertState = AlertState.Investigating;
                a.stateTimer = 0;
                if (clock > a.barkCooldown && Distance(player.position, a.root.position) < 38f)
                {
                    a.barkCooldown = clock + 5f;
                    Sound(Cue.Gear, a.root.position + up * 1.5f, .28f, reason);
                }
            }
        }

        void UpdateGuardAI(Person a)
        {
            var t = a.root;
            if (clock >= a.think)
            {
                a.think = clock + .13f;
                DetectGuard(a);

                // Check for visible downed ally within 16m
                if (a.alertState == AlertState.Calm || a.alertState == AlertState.Suspicious)
                {
                    foreach (var other in people)
                    {
                        if (other == a || other.civilian || other.hp > 0) continue;
                        float d = Distance(t.position, other.root.position);
                        if (d < 16f && !Physics.Linecast(t.position + up * 1.5f, other.root.position + up * .5f, Mask, Solid))
                        {
                            InvestigateGuard(a, other.root.position, "Guard found downed officer!", 0.92f);
                            break;
                        }
                    }
                }

                switch (a.alertState)
                {
                    case AlertState.Calm:
                        a.aware = false;
                        if (a.isMarketLookout)
                        {
                            a.goal = a.homePos;
                        }
                        else if (a.path && (Distance(t.position, a.goal) < 1.35f || a.goal == a.last))
                        {
                            a.index = (a.index + 1) % a.path.childCount;
                            a.goal = a.path.GetChild(a.index).position;
                        }
                        break;

                    case AlertState.Suspicious:
                        a.goal = a.last;
                        if (a.suspicion <= 0.08f && clock > a.focus)
                        {
                            a.alertState = AlertState.Calm;
                            a.aware = false;
                        }
                        break;

                    case AlertState.Investigating:
                        if (clock > a.clueExpiry)
                        {
                            // Unreachable clue expires -> return to Calm!
                            a.alertState = AlertState.Calm;
                            a.aware = false;
                            a.suspicion = 0;
                            break;
                        }
                        if (Distance(t.position, a.goal) < 1.4f)
                        {
                            a.stateTimer += .13f;
                            if (a.stateTimer > 3.5f)
                            {
                                a.alertState = AlertState.Searching;
                                a.stateTimer = 0;
                                a.focus = clock + 7f;
                                a.goal = PickSearchSpot(a.last, t.position);
                            }
                        }
                        break;

                    case AlertState.Pursuit:
                        if (clock - a.lostSightTime > 3.2f)
                        {
                            // Player broke visual contact -> transition cleanly to Searching!
                            a.alertState = AlertState.Searching;
                            a.aware = false;
                            a.stateTimer = 0;
                            a.focus = clock + 9.0f;
                            a.goal = a.last;
                            if (clock > a.barkCooldown && Distance(player.position, t.position) < 42f)
                            {
                                a.barkCooldown = clock + 5f;
                                Sound(Cue.Gear, t.position + up * 1.5f, .32f, "Guard: Lost sight — searching area!");
                            }
                        }
                        break;

                    case AlertState.Searching:
                        if (clock > a.focus)
                        {
                            a.alertState = AlertState.Calm;
                            a.aware = false;
                            a.suspicion = 0;
                            break;
                        }
                        if (Distance(t.position, a.goal) < 1.5f || a.stall > 2.6f)
                        {
                            a.stall = 0;
                            a.goal = PickSearchSpot(a.last, t.position);
                        }
                        break;
                }
            }

            float moveSpeed = a.alertState == AlertState.Pursuit ? 3.85f
                : a.alertState == AlertState.Searching || a.alertState == AlertState.Investigating ? 2.45f
                : a.alertState == AlertState.Suspicious ? 1.55f
                : 1.27f;

            float moved = 0;
            bool holdLookout = a.isMarketLookout && a.alertState == AlertState.Calm && Distance(t.position, a.homePos) < .65f;
            if (holdLookout)
            {
                if (a.homeFace.sqrMagnitude > .01f)
                    t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.LookRotation(a.homeFace), dt * 180f);
            }
            else
            {
                moved = Travel(t, a.goal, moveSpeed);
            }

            // Blocked officer fallback so no officer ever gets stuck forever
            if (!holdLookout && moved < dt * .25f && Distance(t.position, a.goal) > 1.5f)
            {
                a.stall += dt;
                if (a.stall > 2.8f)
                {
                    a.stall = 0;
                    if (a.alertState == AlertState.Investigating || a.alertState == AlertState.Searching)
                        a.goal = PickSearchSpot(a.last, t.position);
                    else if (a.path)
                    {
                        a.index = (a.index + 1) % a.path.childCount;
                        a.goal = a.path.GetChild(a.index).position;
                    }
                }
            }
            else a.stall = 0;

            float animSpeed = moved / Mathf.Max(dt, .001f);
            if (a.anim)
            {
                a.anim.SetFloat("Speed", animSpeed);
                a.anim.SetBool("Alert", a.alertState >= AlertState.Investigating);
            }
        }

        Vector3 PickSearchSpot(Vector3 anchor, Vector3 fromPos)
        {
            if (cover)
            {
                Transform best = null;
                float bestScore = 999f;
                foreach (Transform c in cover)
                {
                    float d = Distance(c.position, anchor);
                    if (d < 14f && Distance(c.position, fromPos) > 2.5f && d < bestScore)
                    {
                        bestScore = d;
                        best = c;
                    }
                }
                if (best) return best.position;
            }
            Vector3 probe = anchor + Quaternion.Euler(0, (float)marketRng.NextDouble() * 360f, 0) * forward * 4.5f;
            return Standing(probe, out var g) ? g : anchor;
        }

        void DetectGuard(Person a)
        {
            var t = a.root;
            Vector3 eye = t.position + up * 1.53f;
            Vector3 targetEye = seat ? driverPose.position + up * .62f : cam.transform.position;
            Vector3 delta = targetEye - eye;
            float range = delta.magnitude;
            bool crouched = body.height < 1.4f && !seat;
            float maxRange = crouched ? 17f : (seat ? 26f : 31f);

            // Hearing: nearby sprinting footsteps raise suspicion even from behind!
            if (!seat && range < 10.5f && velocity.magnitude > 4.6f && !Physics.Linecast(eye, targetEye, Mask, Solid))
            {
                InvestigateGuard(a, player.position, "Guard heard running footsteps", 0.55f);
            }

            float fovDot = a.alertState >= AlertState.Investigating ? -0.22f : 0.42f;
            bool inView = range < maxRange && (range < 3.8f || Dot(t.forward, delta.normalized) > fovDot);
            bool seen = false;
            if (inView)
            {
                if (Physics.Raycast(eye, delta.normalized, out var h, range, Mask, Solid))
                    seen = h.transform == player || (seat && h.transform.IsChildOf(seat));
                else
                    seen = true;
            }

            if (!seen)
            {
                a.suspicion = Mathf.MoveTowards(a.suspicion, 0, .09f);
                return;
            }

            // Weighted suspicion gain: raised weapon or carrying payroll in sight spots much faster!
            bool weaponOut = !equipped && !handsetActive && !seat && !binocularsOpen;
            float weight = (weaponOut ? 1.45f : 0.85f) * (crouched ? 0.65f : 1.0f) * (carrying ? 1.35f : 1.0f);
            float distFactor = range < 8f ? 0.46f : (range < 18f ? 0.22f : 0.12f);
            a.suspicion = Mathf.Clamp01(a.suspicion + distFactor * weight);
            a.last = player.position;
            a.lostSightTime = clock;

            if (a.suspicion >= 0.38f && a.alertState == AlertState.Calm)
            {
                a.alertState = AlertState.Suspicious;
                a.focus = clock + 4.5f;
                a.alertReason = weaponOut ? "Guard spotted weapon!" : "Guard spotted movement";
                if (clock > a.barkCooldown && range < 28f)
                {
                    a.barkCooldown = clock + 5f;
                    Sound(Cue.Gear, eye, .26f, a.alertReason);
                }
            }

            if (a.suspicion < 1f && a.alertState != AlertState.Pursuit) return;

            // Confirmed Alert -> Pursuit!
            if (a.alertState != AlertState.Pursuit)
            {
                a.alertState = AlertState.Pursuit;
                a.aware = true;
                a.shoot = clock + Random.Range(.72f, 1.32f);
                a.alertReason = weaponOut ? "Officer: Armed suspect!" : "Officer: Stop right there!";
                Sound(Cue.Gear, eye, .38f, a.alertReason);
            }
            a.focus = clock + 8f;

            if (!pursuitActive)
            {
                pursuitActive = true;
                pursuitQuietTimer = 0;
                FilmLink.Send("PursuitStarted", player.position);
            }
            lastKnownPlayerPos = player.position;

            if (!alarm)
            {
                alarm = true;
                threatTime = clock + 4.5f;
                FilmLink.Send("Alarm", t.position);
            }

            // Local shout alerts nearby officers within 26 m (never magical whole-city hive mind!)
            foreach (var ally in people)
            {
                if (ally == a || ally.civilian || ally.hp <= 0) continue;
                if (Distance(ally.root.position, t.position) < 26f)
                    InvestigateGuard(ally, a.last, "Officer heard warning shout", 0.85f);
            }

            if (clock > a.duck)
            {
                a.goal = range > 11f ? a.last : t.position;
                if (cover) foreach (Transform point in cover)
                    if (Distance(point.position, t.position) < 7.5f && Distance(point.position, a.last) > 4f)
                    { a.goal = point.position; break; }
                a.duck = clock + 1.6f;
            }

            if (clock < a.shoot) return;
            a.shoot = clock + Random.Range(1.08f, 1.95f);
            Disturb(eye, 42f, true, false);
            Sound(Cue.Carbine, eye, .76f, "Gunfire");

            float crossing = ProjectOnPlane(velocity, delta.normalized).magnitude;
            float accuracy = Mathf.Lerp(.76f, .20f, range / 30f) * Mathf.Lerp(1f, .45f, crossing / 6f);
            if (Random.value > accuracy) return;
            if (current != null) current.integrity -= 9f;
            else
            {
                vitality = Mathf.Max(0, vitality - 10f);
                ExitBinoculars();
                // Brief interruptible hit flinch (respects reducedMotion!)
                if (!reducedMotion) kick = Mathf.Min(7f, kick + 1.8f);
            }
            hurt = clock + .52f;
            if (vitality <= 0)
            {
                ClearDriver(true);
                ExitBinoculars();
                Stow();
                finished = true;
                FilmLink.Send("PlayerDown", player.position);
            }
        }

        void UpdatePursuitLifecycle()
        {
            int pursuing = 0, searching = 0;
            foreach (var a in people)
            {
                if (a.civilian || a.hp <= 0) continue;
                if (a.alertState == AlertState.Pursuit) pursuing++;
                else if (a.alertState == AlertState.Searching || a.alertState == AlertState.Investigating) searching++;
            }
            ActiveGuardCount = pursuing;
            SearchingGuardCount = searching;

            if (pursuitActive)
            {
                if (pursuing == 0 && searching == 0)
                {
                    pursuitQuietTimer += dt;
                    if (pursuitQuietTimer > 1.5f)
                    {
                        pursuitActive = false;
                        pursuitQuietTimer = 0;
                        FilmLink.Send("PursuitLost", player.position);
                        Note("Search ended — street quiet");
                    }
                }
                else
                {
                    pursuitQuietTimer = 0;
                }
            }
        }
    }
}
