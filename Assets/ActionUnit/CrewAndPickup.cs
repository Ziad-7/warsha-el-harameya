using UnityEngine;
using static UnityEngine.Vector3;

namespace Harameya.Gameplay
{
    public sealed partial class ActionRig
    {
        enum PickupState { Idle, EnRoute, Ready, Blocked }

        PickupState pickupState;
        Vehicle pickupCar;
        Vector3 pickupBayPos, pickupBayFace;
        float pickupTimer, pickupStuckTimer, pickupRequestCooldown;
        bool triedAlternate;
        bool pickupReadySent, crewWaitOrder, crewBoardOrder;
        Vector3 crewHoldPoint;
        Vehicle crewTargetCar;

        public bool CrewWaiting => crewWaitOrder;
        public string PickupStatus => pickupState.ToString();
        public bool PickupReadyDone => pickupReadySent;

        void ResetCrewAndPickup()
        {
            pickupState = PickupState.Idle;
            pickupCar = null;
            pickupTimer = pickupStuckTimer = 0;
            triedAlternate = false;
            pickupReadySent = false;
            crewWaitOrder = crewBoardOrder = false;
            crewTargetCar = null;
        }

        // Compact held Tab crew command selector (reads strictly through IControls!)
        bool CrewCommandInput()
        {
            if (passenger || handsetActive || FilmLink.Paused || finished) return false;
            if (!Held(KeyCode.Tab)) return false;

            if (rescued && !boarded)
            {
                if (Press(KeyCode.Alpha1))
                {
                    crewWaitOrder = true;
                    crewBoardOrder = false;
                    crewHoldPoint = escort.position;
                    Sound(Cue.Breath, player.position, .22f, "Hesham: Holding position here");
                    Note("Hesham holding position");
                    return true;
                }
                if (Press(KeyCode.Alpha2))
                {
                    crewWaitOrder = false;
                    crewBoardOrder = false;
                    Sound(Cue.Breath, player.position, .22f, "Hesham: Right behind you");
                    Note("Hesham following");
                    return true;
                }
                Vehicle nearCar = FindUsableCarNear(player.position, 22f);
                if (nearCar != null && Press(KeyCode.Alpha4))
                {
                    crewWaitOrder = false;
                    crewBoardOrder = true;
                    crewTargetCar = nearCar;
                    Sound(Cue.Breath, player.position, .22f, "Hesham: Heading to the passenger door");
                    Note("Hesham moving to board car");
                    return true;
                }
            }

            if (Press(KeyCode.Alpha3))
            {
                RequestPickup(player.position);
                return true;
            }
            return true; // Suppress Alpha1-3 weapon swaps while Tab command bar is held!
        }

        Vehicle FindUsableCarNear(Vector3 pos, float maxDist)
        {
            Vehicle best = null;
            float bestD = maxDist;
            foreach (var v in fleet)
            {
                if (!v.root || v.integrity <= 0 || Mathf.Abs(v.speed) > 2f) continue;
                float d = Distance(pos, v.root.position);
                if (d < bestD) { bestD = d; best = v; }
            }
            return best;
        }

        /// <summary>
        /// Handles CallPickup (from Director FilmLink.Send("CallPickup", pos) OR Tab command bar).
        /// Selects reachable PickupStop or nearest valid curb/parking bay, drives a waiting car in
        /// obeying obstacle rules, acknowledges request, and sends PickupReady ONLY once stopped & usable.
        /// Never spawns duplicate lead actors!
        /// </summary>
        public void RequestPickup(Vector3 requesterPos)
        {
            if (passenger)
            {
                Note("Exit the car first");
                return;
            }
            if (current != null)
            {
                Note("Already in a vehicle");
                return;
            }
            if (pickupState == PickupState.EnRoute || clock < pickupRequestCooldown)
            {
                Note("Gomaa is already on the way");
                return;
            }
            pickupRequestCooldown = clock + .75f;

            if (!ChoosePickupBay(requesterPos, out Vector3 bayPos, out Vector3 bayFace))
            {
                pickupState = PickupState.Blocked;
                EmitP4Cue(Harameya.P4.Verb.Pickup, LocalSlotId, IdPickup, 3, requesterPos);
                Note("Gomaa: No clear bay nearby — grab a car on the street");
                Sound(Cue.Radio, player.position, .28f, "Gomaa: Streets blocked, take a parked car");
                return;
            }

            pickupBayPos = bayPos;
            pickupBayFace = bayFace;
            pickupReadySent = false;
            pickupTimer = pickupStuckTimer = 0;
            triedAlternate = false;

            // Spawn or reuse a single getaway sedan (off-screen/up-lane approach — never duplicating leads!)
            Vector3 approachFrom = bayPos - bayFace * 22f;
            Quaternion approachRot = Quaternion.LookRotation(bayFace);
            if (!RoadSpace(approachFrom, approachRot, 2.8f, out Vector3 spawnAt))
            {
                approachFrom = bayPos - bayFace * 11f;
                if (!RoadSpace(approachFrom, approachRot, 2.8f, out spawnAt))
                    spawnAt = bayPos;
            }

            if (pickupCar == null || pickupCar == current || pickupCar.integrity <= 20)
            {
                pickupCar = CreateCar(3, spawnAt, approachRot);
                if (pickupCar != null)
                {
                    pickupCar.entityId = IdPickup;
                    pickupCar.isPickupCar = true;
                    pickupCar.lights = true;
                    pickupCar.engine = Emitter(pickupCar.root);
                    pickupCar.engine.clip = samples[Cue.Engine];
                    pickupCar.engine.loop = true;
                    pickupCar.filter = pickupCar.engine.GetComponent<AudioLowPassFilter>();
                }
            }
            else
            {
                pickupCar.root.SetPositionAndRotation(spawnAt, approachRot);
                pickupCar.speed = 0;
                pickupCar.lights = true;
                pickupCar.blocked = false;
                pickupCar.route = null;
            }

            if (pickupCar == null)
            {
                pickupState = PickupState.Blocked;
                Note("Gomaa: No pickup car available");
                return;
            }

            pickupState = PickupState.EnRoute;
            EmitP4Cue(Harameya.P4.Verb.Pickup, LocalSlotId, IdPickup, 1, bayPos);
            Sound(Cue.Radio, player.position, .34f, "Gomaa: Copy, pulling up to the curb now");
            Note("Gomaa pulling into pickup bay");
        }

        bool ChoosePickupBay(Vector3 nearPos, out Vector3 bayPos, out Vector3 bayFace, Vector3? avoidPos = null)
        {
            bayPos = zero;
            bayFace = forward;

            // 1. Prefer District MarketLife/PickupStop when near market and clear
            if (Distance(nearPos, market.pickupStopPos) < 88f && (!avoidPos.HasValue || Distance(market.pickupStopPos, avoidPos.Value) > 6f))
            {
                Vector3 mf = market.pickupStopFace.sqrMagnitude > .01f ? market.pickupStopFace : forward;
                if (RoadSpace(market.pickupStopPos, Quaternion.LookRotation(mf), 2.5f, out var at))
                {
                    bayPos = at; bayFace = mf; return true;
                }
            }

            // 2. Fallback: closest clear bay in Parking within 6..95 m
            var bays = FilmLink.Find("Parking");
            float bestD = 95f;
            if (bays)
            {
                foreach (Transform b in bays)
                {
                    if (avoidPos.HasValue && Distance(b.position, avoidPos.Value) < 6f) continue;
                    float d = Distance(nearPos, b.position);
                    if (d < 5f || d >= bestD) continue;
                    if (RoadSpace(b.position, b.rotation, 2.5f, out var at))
                    {
                        bestD = d; bayPos = at; bayFace = Flat(b.forward).normalized;
                    }
                }
                if (bestD < 95f) return true;
            }

            // 3. Final fallback: clear street spot 10 m ahead of player
            for (int a = 0; a < 8; a++)
            {
                Vector3 dir = Quaternion.Euler(0, a * 45f, 0) * forward;
                Vector3 cand = nearPos + dir * 10f;
                if (avoidPos.HasValue && Distance(cand, avoidPos.Value) < 6f) continue;
                if (RoadSpace(cand, Quaternion.LookRotation(dir), 2.5f, out var at))
                {
                    bayPos = at; bayFace = dir; return true;
                }
            }
            return false;
        }

        void UpdatePickupVehicle()
        {
            if (pickupState == PickupState.Idle || pickupState == PickupState.Blocked) return;
            if (pickupCar == null || !pickupCar.root) { pickupState = PickupState.Idle; return; }

            // If player already entered the pickup car, hand over cleanly!
            if (current == pickupCar)
            {
                pickupState = PickupState.Idle;
                return;
            }

            if (pickupState == PickupState.EnRoute)
            {
                pickupTimer += dt;
                Vector3 toBay = Flat(pickupBayPos - pickupCar.root.position);
                float dist = toBay.magnitude;
                if (dist < 1.85f)
                {
                    pickupCar.speed = 0;
                    pickupCar.drift = 0;
                    SetBrakes(pickupCar, true);
                    pickupCar.lights = true;
                    pickupState = PickupState.Ready;
                    if (!pickupReadySent)
                    {
                        pickupReadySent = true;
                        FilmLink.Send("PickupReady", pickupCar.root.position);
                        EmitP4Cue(Harameya.P4.Verb.Pickup, LocalSlotId, IdPickup, 2, pickupCar.root.position);
                        Sound(Cue.Horn, pickupCar.root.position, .36f, "Gomaa: Car is at the curb — get in!");
                        Note("Pickup ready at curb — press E to drive");
                    }
                    return;
                }

                // Drive toward bay obeying obstacles & pedestrians!
                float ang = SignedAngle(pickupCar.root.forward, toBay, up);
                float targetSpd = Mathf.Clamp(dist * .7f, 1.8f, 7.2f);
                bool obstacleAhead = Physics.BoxCast(
                    pickupCar.root.position + up * .85f + pickupCar.root.forward * (pickupCar.length * .5f + .15f),
                    new(.84f, .50f, .08f), pickupCar.root.forward, out _, pickupCar.root.rotation, 2.4f, Mask, Solid);
                if (obstacleAhead) targetSpd = 0;
                SetBrakes(pickupCar, obstacleAhead);
                pickupCar.speed = Mathf.MoveTowards(pickupCar.speed, targetSpd, dt * (obstacleAhead ? 9f : 3.2f));
                Vector3 before = pickupCar.root.position;
                Advance(pickupCar, Mathf.Clamp(ang, -65f * dt, 65f * dt));
                StreetMotor(pickupCar);

                if ((pickupCar.root.position - before).sqrMagnitude < dt * dt * .12f)
                    pickupStuckTimer += dt;
                else
                    pickupStuckTimer = 0;

                if (pickupStuckTimer > 5.5f || pickupTimer > 22f)
                {
                    // Attempt legal alternative bay before giving up!
                    if (!triedAlternate && pickupTimer < 15f && ChoosePickupBay(player.position, out Vector3 altPos, out Vector3 altFace, avoidPos: pickupBayPos))
                    {
                        pickupBayPos = altPos;
                        pickupBayFace = altFace;
                        pickupStuckTimer = 0;
                        triedAlternate = true;
                        Note("Gomaa: Primary bay blocked — trying alternate curb");
                    }
                    else
                    {
                        pickupCar.speed = 0;
                        SetBrakes(pickupCar, true);
                        pickupState = PickupState.Blocked;
                        EmitP4Cue(Harameya.P4.Verb.Pickup, LocalSlotId, IdPickup, 3, pickupCar.root.position);
                        Note("Gomaa: Street blocked — grab a nearby car");
                        Sound(Cue.Radio, player.position, .30f, "Gomaa: Blocked off, take a street car!");
                    }
                }
            }
            else if (pickupState == PickupState.Ready)
            {
                // Keep engine idling gently & headlights on while waiting for Ziad
                pickupCar.speed = 0;
                StreetMotor(pickupCar);
            }
        }

        void DrawCrewCommandHud(float w, float h)
        {
            if (passenger || handsetActive || !Held(KeyCode.Tab)) return;
            var old = GUI.color;
            float bw = 490, bh = 54;
            float bx = (w - bw) * .5f, by = h - 138;
            GUI.color = new Color(.035f, .05f, .05f, .92f); Ink(bx, by, bw, bh);
            GUI.color = new Color(1, .78f, .4f); Ink(bx, by, 3, bh);
            GUI.color = Color.white;

            string line1 = "CREW COMMANDS  [Hold TAB]";
            string opts = "";
            if (rescued && !boarded)
            {
                opts += crewWaitOrder ? "[2] Hesham Follow   " : "[1] Hesham Wait   ";
                if (FindUsableCarNear(player.position, 22f) != null) opts += "[4] Hesham Board   ";
            }
            opts += pickupState == PickupState.EnRoute ? "[3] Pickup En Route..." : "[3] Call Pickup";

            var small = helpLabel ?? label;
            GUI.Label(new Rect(bx + 12, by + 4, bw - 20, 22), line1, small);
            GUI.Label(new Rect(bx + 12, by + 26, bw - 20, 24), opts, small);
            GUI.color = old;
        }
    }
}
