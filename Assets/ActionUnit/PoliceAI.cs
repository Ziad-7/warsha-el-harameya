using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Harameya.Gameplay
{
    public sealed partial class ActionRig
    {
        // Phase 4 5-stage police escalation (Alarm Option 0..5 per 00-Contract.md):
        // 0 Calm, 1 Suspicion, 2 Identification, 3 Pursuit, 4 Search, 5 Lockdown
        enum AlertState { Calm = 0, Suspicion = 1, Identification = 2, Pursuit = 3, Search = 4, Lockdown = 5 }

        sealed partial class Person
        {
            public AlertState alertState;
            public float stateTimer, lostSightTime, clueExpiry, barkCooldown;
            public string alertReason;
            public bool surrendered;
        }

        bool pursuitActive;
        float pursuitQuietTimer, lockdownTimer, blackoutBarkAt;
        int policeStage, officersDownCount;
        Vector3 lastKnownPlayerPos;
        public readonly List<string> PursuitTransitionLog = new();

        public bool PursuitActive => pursuitActive;
        public int PoliceAlertStage => policeStage;
        public int ActiveGuardCount { get; private set; }
        public int SearchingGuardCount { get; private set; }
        public int SurrenderedGuardCount { get; private set; }

        void SetPoliceStage(int stage, Vector3 at, string reason)
        {
            stage = Mathf.Clamp(stage, 0, 5);
            if (stage == policeStage) return;
            int prev = policeStage;
            policeStage = stage;
            PursuitTransitionLog.Add($"t={clock:F2}s stage {prev}->{stage} ({(AlertState)stage}) reason={reason}");
            EmitP4Cue(Harameya.P4.Verb.Alarm, 0, 0, stage, at);
        }

        /// <summary>
        /// Explicit opt-in coarse voice activity cue for police hearing.
        /// Strictly checks optIn == true and coarse loudness scalar only — NEVER inspects voice content!
        /// </summary>
        public void ReportVoiceActivity(int actorSlot, Vector3 worldPos, float level01, bool optIn)
        {
            if (!optIn || level01 < .35f || !live) return;
            float radius = Mathf.Lerp(8f, 22f, Mathf.Clamp01(level01));
            foreach (var a in people)
            {
                if (a.civilian || a.hp <= 0 || a.surrendered) continue;
                float d = Distance(a.root.position, worldPos);
                if (d > radius) continue;
                bool blockedWall = Physics.Linecast(worldPos + up * 1.4f, a.root.position + up * 1.5f, Mask, Solid);
                if (blockedWall && d > radius * .55f) continue;
                InvestigateGuard(a, worldPos, "Officer heard loud voice nearby", Mathf.Lerp(.40f, .68f, level01));
            }
        }

        void InvestigateGuard(Person a, Vector3 at, string reason, float suspicionBoost)
        {
            if (a == null || a.hp <= 0 || a.surrendered) return;
            if (a.civilian) { React(a, at, true, false); return; }
            if (a.alertState == AlertState.Pursuit || a.alertState == AlertState.Lockdown)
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
            if (a.alertState == AlertState.Calm || a.alertState == AlertState.Suspicion)
            {
                a.alertState = a.suspicion >= .52f ? AlertState.Identification : AlertState.Suspicion;
                a.stateTimer = 0;
                if (policeStage < (int)a.alertState) SetPoliceStage((int)a.alertState, at, reason);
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
            if (a.surrendered)
            {
                if (a.anim) { a.anim.SetFloat("Speed", 0); a.anim.SetBool("Alert", false); }
                OfficerGun(a, false);
                return;
            }

            if (clock >= a.think)
            {
                a.think = clock + .13f;
                DetectGuard(a);

                // React to city blackout (Event 5002): officers bark once and become cautious around corners
                if (p4BlackoutActive && clock > blackoutBarkAt && Distance(player.position, t.position) < 32f)
                {
                    blackoutBarkAt = clock + 14f;
                    Sound(Cue.Gear, t.position + up * 1.5f, .26f, "Officer: Power cut — watch the alley!");
                }

                // Check for visible downed ally within 16m
                if (a.alertState == AlertState.Calm || a.alertState == AlertState.Suspicion)
                {
                    foreach (var other in people)
                    {
                        if (other == a || other.civilian || other.hp > 0) continue;
                        float d = Distance(t.position, other.root.position);
                        if (d < 16f && !Physics.Linecast(t.position + up * 1.5f, other.root.position + up * .5f, Mask, Solid))
                        {
                            InvestigateGuard(a, other.root.position, "Officer found downed colleague!", 0.92f);
                            break;
                        }
                    }
                }

                switch (a.alertState)
                {
                    case AlertState.Calm:
                        a.aware = false;
                        if (a.isMarketLookout) a.goal = a.homePos;
                        else if (a.path && (Distance(t.position, a.goal) < 1.35f || a.goal == a.last))
                        {
                            a.index = (a.index + 1) % a.path.childCount;
                            a.goal = a.path.GetChild(a.index).position;
                        }
                        break;

                    case AlertState.Suspicion:
                        a.goal = a.last;
                        if (a.suspicion <= 0.08f && clock > a.focus)
                        {
                            a.alertState = AlertState.Calm;
                            a.aware = false;
                        }
                        break;

                    case AlertState.Identification:
                        if (clock > a.clueExpiry)
                        {
                            a.alertState = AlertState.Calm;
                            a.aware = false;
                            a.suspicion = 0;
                            break;
                        }
                        if (Distance(t.position, a.goal) < 1.5f)
                        {
                            a.stateTimer += .13f;
                            if (a.stateTimer > 3.2f)
                            {
                                a.alertState = AlertState.Search;
                                a.stateTimer = 0;
                                a.focus = clock + 7f;
                                a.goal = PickSearchSpot(a.last, t.position);
                            }
                        }
                        break;

                    case AlertState.Pursuit:
                    case AlertState.Lockdown:
                        if (clock - a.lostSightTime > 3.2f)
                        {
                            // Player broke visual contact around corner or smoke -> transition cleanly to Search!
                            a.alertState = AlertState.Search;
                            a.aware = false;
                            a.stateTimer = 0;
                            a.focus = clock + (policeStage >= 5 ? 11.5f : 8.5f);
                            a.goal = a.last;
                            if (clock > a.barkCooldown && Distance(player.position, t.position) < 42f)
                            {
                                a.barkCooldown = clock + 5f;
                                Sound(Cue.Gear, t.position + up * 1.5f, .32f, "Officer: Lost sight — searching block!");
                            }
                        }
                        break;

                    case AlertState.Search:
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

            float moveSpeed = a.alertState == AlertState.Pursuit || a.alertState == AlertState.Lockdown ? 3.85f
                : a.alertState == AlertState.Search || a.alertState == AlertState.Identification ? 2.45f
                : a.alertState == AlertState.Suspicion ? 1.55f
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
                    if (a.alertState == AlertState.Identification || a.alertState == AlertState.Search)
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
                a.anim.SetBool("Alert", a.alertState >= AlertState.Identification);
                OfficerGun(a, a.alertState is AlertState.Pursuit or AlertState.Lockdown);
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
            float blackoutScale = (p4BlackoutActive && (!torch || !torch.enabled)) ? 0.55f : 1.0f;
            float maxRange = (crouched ? 17f : (seat ? 26f : 31f)) * blackoutScale;

            // Hearing: nearby sprinting footsteps raise suspicion even from behind!
            if (!seat && range < 10.5f && velocity.magnitude > 4.6f && !Physics.Linecast(eye, targetEye, Mask, Solid))
            {
                InvestigateGuard(a, player.position, "Officer heard running footsteps", 0.55f);
            }

            // Vehicle noise/headlights check when driving fast nearby
            if (seat && current != null && Mathf.Abs(current.speed) > 9f && range < 22f && !Physics.Linecast(eye, targetEye, Mask, Solid))
            {
                InvestigateGuard(a, seat.position, "Officer inspecting speeding vehicle", 0.58f);
            }

            float fovDot = a.alertState >= AlertState.Identification ? -0.22f : 0.42f;
            bool inView = range < maxRange && (range < 3.8f || Dot(t.forward, delta.normalized) > fovDot);
            bool seen = false;
            if (inView && !IsObscuredBySmoke(eye, targetEye))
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

            // Nonlethal surrender: isolated wounded officer caught at close range with weapon raised surrenders!
            bool weaponOut = !equipped && !handsetActive && !seat && !binocularsOpen;
            if (a.hp <= 38 && weaponOut && range < 7.5f && ActiveGuardCount <= 1)
            {
                TriggerSurrender(a, "Officer surrendered — hands up!");
                return;
            }

            // Weighted suspicion gain: raised weapon or carrying payroll in sight spots much faster!
            float weight = (weaponOut ? 1.45f : 0.85f) * (crouched ? 0.65f : 1.0f) * (carrying ? 1.35f : 1.0f);
            float distFactor = range < 8f ? 0.46f : (range < 18f ? 0.22f : 0.12f);
            a.suspicion = Mathf.Clamp01(a.suspicion + distFactor * weight);
            a.last = player.position;
            a.lostSightTime = clock;

            if (a.suspicion >= 0.35f && a.alertState == AlertState.Calm)
            {
                a.alertState = AlertState.Suspicion;
                a.focus = clock + 4.5f;
                a.alertReason = weaponOut ? "Officer spotted weapon!" : "Officer noticed movement";
                if (policeStage < 1) SetPoliceStage(1, eye, a.alertReason);
                if (clock > a.barkCooldown && range < 28f)
                {
                    a.barkCooldown = clock + 5f;
                    Sound(Cue.Gear, eye, .26f, a.alertReason);
                }
            }
            else if (a.suspicion >= 0.68f && a.alertState == AlertState.Suspicion)
            {
                a.alertState = AlertState.Identification;
                a.focus = clock + 6f;
                a.clueExpiry = clock + 9f;
                a.alertReason = "Officer: Hold it — show your ID!";
                if (policeStage < 2) SetPoliceStage(2, eye, a.alertReason);
                if (clock > a.barkCooldown && range < 32f)
                {
                    a.barkCooldown = clock + 4.5f;
                    Sound(Cue.Gear, eye, .32f, a.alertReason);
                }
            }

            if (a.suspicion < 1f && a.alertState != AlertState.Pursuit && a.alertState != AlertState.Lockdown) return;

            // Confirmed Identification -> Pursuit (or Lockdown if escalated!)
            bool escalateLockdown = officersDownCount > 0 || (ActiveGuardCount >= 2 && alarm);
            AlertState nextState = escalateLockdown ? AlertState.Lockdown : AlertState.Pursuit;
            if (a.alertState != AlertState.Pursuit && a.alertState != AlertState.Lockdown)
            {
                a.alertState = nextState;
                a.aware = true;
                a.shoot = clock + Random.Range(.72f, 1.32f);
                a.alertReason = weaponOut ? "Officer: Armed suspect — stop!" : "Officer: Stop right there!";
                Sound(Cue.Gear, eye, .38f, a.alertReason);
            }
            else if (escalateLockdown)
            {
                a.alertState = AlertState.Lockdown;
            }
            a.focus = clock + 8f;

            if (!pursuitActive)
            {
                pursuitActive = true;
                pursuitQuietTimer = 0;
                FilmLink.Send("PursuitStarted", player.position);
            }
            lastKnownPlayerPos = player.position;
            SetPoliceStage(escalateLockdown ? 5 : 3, player.position, escalateLockdown ? "Lockdown declared" : "Visual pursuit confirmed");
            if (escalateLockdown) lockdownTimer = 14f;

            if (!alarm)
            {
                alarm = true;
                threatTime = clock + 4.5f;
                FilmLink.Send("Alarm", t.position);
            }

            // Local shout alerts nearby officers within 26 m (never magical citywide hive mind!)
            foreach (var ally in people)
            {
                if (ally == a || ally.civilian || ally.hp <= 0 || ally.surrendered) continue;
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
            Sound(Cue.Pistol, eye, .76f, "Gunfire");

            float crossing = ProjectOnPlane(velocity, delta.normalized).magnitude;
            float accuracy = Mathf.Lerp(.76f, .20f, range / 30f) * Mathf.Lerp(1f, .45f, crossing / 6f);
            bool struck = Random.value <= accuracy;
            OfficerFires(a, eye, struck);
            if (!struck) return;
            if (current != null) current.integrity -= 9f;
            else
            {
                vitality = Mathf.Max(0, vitality - 10f);
                ExitBinoculars();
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
                EmitP4Cue(Harameya.P4.Verb.Down, LocalSlotId, LocalSlotId, 0, player.position);
            }
        }

        void TriggerSurrender(Person a, string captionLine)
        {
            if (a == null || a.surrendered) return;
            a.surrendered = true;
            a.alertState = AlertState.Calm;
            a.aware = false;
            a.suspicion = 0;
            SurrenderedGuardCount++;
            Sound(Cue.Breath, a.root.position + up * 1.5f, .30f, captionLine);
            Note("Officer disengaged nonlethally");
        }

        void UpdatePursuitLifecycle()
        {
            int pursuing = 0, searching = 0, identifying = 0, suspicious = 0, surrendered = 0;
            foreach (var a in people)
            {
                if (a.civilian || a.hp <= 0) continue;
                if (a.surrendered) { surrendered++; continue; }
                if (a.alertState == AlertState.Pursuit || a.alertState == AlertState.Lockdown) pursuing++;
                else if (a.alertState == AlertState.Search) searching++;
                else if (a.alertState == AlertState.Identification) identifying++;
                else if (a.alertState == AlertState.Suspicion) suspicious++;
            }
            ActiveGuardCount = pursuing;
            SearchingGuardCount = searching + identifying;
            SurrenderedGuardCount = surrendered;

            if (lockdownTimer > 0 && pursuing == 0) lockdownTimer = Mathf.Max(0, lockdownTimer - dt);

            int desiredStage = (lockdownTimer > 0 && pursuing > 0) ? 5
                : pursuing > 0 ? 3
                : searching > 0 ? 4
                : identifying > 0 ? 2
                : suspicious > 0 ? 1
                : 0;

            if (desiredStage != policeStage)
            {
                if (desiredStage < policeStage)
                {
                    pursuitQuietTimer += dt;
                    if (pursuitQuietTimer > 1.2f)
                    {
                        pursuitQuietTimer = 0;
                        SetPoliceStage(desiredStage, player ? player.position : zero, desiredStage == 0 ? "Returned to calm" : "De-escalating");
                    }
                }
                else
                {
                    pursuitQuietTimer = 0;
                    SetPoliceStage(desiredStage, lastKnownPlayerPos, "Escalated");
                }
            }

            if (pursuitActive && pursuing == 0 && searching == 0 && identifying == 0)
            {
                pursuitQuietTimer += dt;
                if (pursuitQuietTimer > 1.5f)
                {
                    pursuitActive = false;
                    pursuitQuietTimer = 0;
                    SetPoliceStage(0, player ? player.position : zero, "Pursuit lost");
                    FilmLink.Send("PursuitLost", player.position);
                    Note("Search ended — street quiet");
                }
            }
        }
    }
}
