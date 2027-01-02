using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Vector3;

namespace Harameya.Gameplay
{
    public sealed partial class ActionRig
    {
        sealed class Vehicle
        {
            public Transform root, door, passengerDoor, wheel, eye, wiperL, wiperR, guest, hip, speedNeedle;
            public int entityId, classVariant;
            public readonly int[] occupants = new int[4];
            public float length, width, height, weight, brakePower, turnRate;
            public Renderer[] brakes;
            public Renderer sirenL, sirenR;
            public bool braking, isDeliveryTruck, isPickupCar, enhanced, isPoliceCar, sirenOn, radioOn;
            public Transform[] tires;
            public Light[] lamps;
            public Transform route;
            public int node, order;
            public Circuit line;
            public AudioSource engine;
            public AudioLowPassFilter filter;
            public bool yielding;
            public float horn, claim, scan, retry, suspPitch, suspRoll, prevSpeed, radioPulse;
            public float speed, steer, drift, open, guestOpen, phase, wait, integrity = 100;
            public bool wipers, lights, blocked;
            public Quaternion shut, otherShut, neutral, wipeL, wipeR;
        }
        readonly List<Vehicle> fleet = new();
        Vehicle current;
        bool boarded, roadblock;
        float gear, crashTime;
        static readonly string[] templates = { "TaxiModel", "PickupModel", "CoachModel", "SedanModel", "VanModel" };
        static Quaternion Rest(Transform t) => t ? t.localRotation : Quaternion.identity;

        Vehicle Track(Transform t, bool makePoliceVariant = false)
        {
            var v = new Vehicle
            {
                root = t,
                hip = Socket(t, "SeatFL"),
                door = Socket(t, "DoorFL"),
                passengerDoor = Socket(t, "DoorFR"),
                wheel = Socket(t, "Steering"),
                eye = Socket(t, "EyeFL"),
                guest = Socket(t, "SeatFR"),
                wiperL = Socket(t, "WiperL"),
                wiperR = Socket(t, "WiperR")
            };
            v.tires = new[] { Socket(t, "WheelFL"), Socket(t, "WheelFR"), Socket(t, "WheelRL"), Socket(t, "WheelRR") };
            v.shut = Rest(v.door);
            v.otherShut = Rest(v.passengerDoor);
            v.neutral = Rest(v.wheel);
            v.wipeL = Rest(v.wiperL);
            v.wipeR = Rest(v.wiperR);
            v.lamps = new Light[2];
            for (int j = 0; j < 2; j++)
            {
                var socket = Socket(t, j == 0 ? "HeadL" : "HeadR");
                if (!socket) continue;
                var lamp = v.lamps[j] = Node("Road beam", socket).gameObject.AddComponent<Light>();
                lamp.type = LightType.Spot;
                lamp.range = 36;
                lamp.intensity = 22;
                lamp.spotAngle = 48;
                lamp.enabled = false;
            }
            if (!System.Array.Exists(t.GetComponentsInChildren<Collider>(), c => c.enabled && !c.isTrigger))
            {
                var hull = t.gameObject.AddComponent<BoxCollider>();
                hull.center = up * .72f;
                hull.size = new(1.8f, 1.38f, 4.45f);
            }
            bool bus = t.name.Contains("Coach"), truck = t.name.Contains("Pickup"), wagon = t.name.Contains("Van"), taxi = t.name.Contains("Taxi");
            v.length = bus ? 6.8f : wagon ? 5.4f : truck ? 4.8f : 4.5f;
            v.width = bus ? 2.25f : wagon ? 2.0f : truck ? 1.85f : 1.8f;
            v.height = bus ? 2.75f : wagon ? 2.45f : truck ? 1.72f : 1.48f;
            // Distinct 2006 vehicle mass, natural braking & steering character per class
            v.weight = bus ? 1.85f : wagon ? 1.48f : truck ? 1.24f : taxi ? 0.94f : makePoliceVariant ? 1.05f : 1.0f;
            v.brakePower = bus ? 9.5f : wagon ? 11.2f : truck ? 12.2f : taxi ? 14.4f : makePoliceVariant ? 15.2f : 13.4f;
            v.turnRate = bus ? 6.4f : wagon ? 7.2f : truck ? 7.8f : taxi ? 8.9f : makePoliceVariant ? 9.1f : 8.2f;
            v.brakes = new[] { Socket(t, "BrakeL")?.GetComponentInChildren<Renderer>(), Socket(t, "BrakeR")?.GetComponentInChildren<Renderer>() };

            // Stable Phase 4 vehicle IDs: 1000 Getaway/Hero, 1001 Pickup, 1002 Van, 1003+ Fleet
            if (t == hero) v.entityId = IdGetaway;
            else if (t == van) v.entityId = IdVan;
            else v.entityId = nextVehicleId++;

            // Upgrade cloned period Egyptian vehicles (skip HeroCar & PrisonVan so opening camera stays untouched)
            if (t != hero && t != van) EnhancePeriodVehicle(v, makePoliceVariant);

            fleet.Add(v);
            return v;
        }

        void Enter(Vehicle v)
        {
            Stow();
            handsetActive = false;
            exitBlend = 0;
            current = v;
            seat = v.root;
            v.route = null;
            if (v.engine) v.engine.Stop();
            v.blocked = false;
            v.open = .85f;
            yaw = seat.eulerAngles.y;
            pitch = 0;
            body.enabled = false;
            velocity = zero;
            carrying = false;
            Sound(Cue.Door, seat.position);
            motor.Play();
            tires.Play();
            Hip();
            FilmLink.Send("VehicleEnter", seat.position);
            Mode(preferChase);
        }

        partial void LeaveVehicle(Transform car)
        {
            foreach (var v in fleet) if (v.root == car)
            {
                if (passenger) v.guestOpen = .85f;
                else v.open = .85f;
                v.speed = v.drift = 0;
                SetBrakes(v, false);
            }
            if (boarded)
            {
                boarded = false;
                escort.position = Safe(car ? car.TransformPoint(1.8f, 0, 0) : player.position + right);
            }
            current = null;
            motor.Stop();
            tires.Stop();
            Sound(Cue.Door, player.position);
        }

        partial void Drive(Vector3 input)
        {
            var v = current;
            if (Press(KeyCode.E) && Mathf.Abs(v.speed) < 4) { Dismount(); return; }
            if (Press(KeyCode.H)) v.lights = !v.lights;
            if (Press(KeyCode.B)) v.wipers = !v.wipers;
            if (Press(KeyCode.F) && clock > v.horn)
            {
                v.horn = clock + 1.2f;
                Sound(Cue.Horn, seat.position + seat.forward * 1.6f, .52f, "Horn");
                Disturb(seat.position, 18f, false, true);
            }
            if (Press(KeyCode.R))
            {
                v.radioOn = !v.radioOn;
                Sound(Cue.Radio, seat.position + seat.forward * .6f, v.radioOn ? .22f : .08f, v.radioOn ? "Car radio ON" : "Car radio OFF");
            }
            if (v.isPoliceCar && Press(KeyCode.T))
            {
                v.sirenOn = !v.sirenOn;
                Sound(Cue.Siren, seat.position + up * 1.6f, .44f, v.sirenOn ? "Police siren ON" : "Police siren OFF");
            }
            bool slide = Held(KeyCode.Space);
            float speed = Mathf.Abs(v.speed);
            // Surface traction response (Mud slips, Steel/Wet dampens braking)
            float grip = 1f;
            if (Physics.Raycast(seat.position + up * .45f, down, out var groundHit, 1.4f, Mask, Solid))
            {
                var surf = Surface(groundHit.transform);
                grip = surf == Cue.Mud ? .74f : surf == Cue.Steel ? .86f : 1f;
            }
            SetBrakes(v, slide || input.z * v.speed < 0);
            float topFwd = v.weight > 1.6f ? 18.5f : v.weight > 1.3f ? 21f : v.isPoliceCar ? 26f : 24f;
            float accel = input.z * v.speed < 0 ? v.brakePower * grip : input.z == 0 ? 2.8f : 7.4f * grip / (1 + speed * .035f);
            float beforeSpd = v.speed;
            v.speed = Mathf.MoveTowards(v.speed, slide ? 0 : input.z * (input.z < 0 ? 7 : topFwd), dt * (slide ? v.brakePower * .82f * grip : accel) / Mathf.Sqrt(v.weight));
            v.steer = Mathf.MoveTowards(v.steer, input.x, dt * (input.x == 0 ? 4.2f : 2.55f));
            // Suspension longitudinal dive & lateral roll (kept gentle & zeroed under reducedMotion)
            float lonAccel = Mathf.Clamp((v.speed - beforeSpd) / Mathf.Max(dt, .001f), -12f, 12f);
            v.suspPitch = Mathf.Lerp(v.suspPitch, reducedMotion ? 0f : -lonAccel * .18f, dt * 8f);
            v.suspRoll = Mathf.Lerp(v.suspRoll, reducedMotion ? 0f : v.steer * Mathf.Clamp01(speed / 12f) * 2.4f, dt * 7f);

            float turn = v.steer * v.speed * dt * v.turnRate * grip / Mathf.Sqrt(v.weight) / (1 + speed * .067f) * (slide ? 1.34f : 1);
            v.drift = Mathf.Lerp(v.drift, -v.steer * speed * (slide ? .50f : .085f) / Mathf.Max(.7f, grip), dt * (slide ? 3.2f : 7.5f));
            float oldYaw = seat.eulerAngles.y;
            Advance(v, turn);
            string extra = v.isPoliceCar ? "  T Siren" : "  F Horn  R Radio";
            string hint = Mathf.Abs(v.speed) < 4 ? "E Exit  V View" + extra : "V View" + extra;
            prompt = $"{Mathf.RoundToInt(Mathf.Abs(v.speed) * 3.6f)} km/h   {(v.speed < 0 ? "R" : "D")}   {hint}";
            yaw += Mathf.DeltaAngle(oldYaw, seat.eulerAngles.y);
            motor.transform.position = seat.position + seat.forward;
            tires.transform.position = seat.position;
            float g = Mathf.Floor(speed / 7);
            if (g != gear) Sound(Cue.Gear, seat.position, .22f);
            gear = g;
            motor.pitch = .77f + speed % 7 * .107f + Mathf.Abs(input.z) * .18f;
            motor.volume = .19f + .12f * Mathf.Abs(input.z);
            tires.volume = Mathf.Clamp01(speed / 24 + Mathf.Abs(v.drift) * .19f) * .42f;
            if (v.radioOn && clock > v.radioPulse)
            {
                v.radioPulse = clock + 4.2f;
                Sound(Cue.Radio, seat.position + seat.forward * .6f, .10f);
            }
            if (v.integrity <= 0) Dismount();
        }

        MaterialPropertyBlock brakeTint;
        void SetBrakes(Vehicle v, bool apply)
        {
            if (v.braking == apply) return;
            v.braking = apply;
            brakeTint ??= new();
            brakeTint.SetColor("_EmissionColor", Color.red * (apply ? 5f : .12f));
            foreach (var lens in v.brakes) if (lens) lens.SetPropertyBlock(brakeTint);
        }

        void Advance(Vehicle v, float turn)
        {
            var t = v.root;
            var rotation = Quaternion.AngleAxis(turn, up) * t.rotation;
            var delta = rotation * new Vector3(v.drift, 0, v.speed) * dt;
            if (delta.sqrMagnitude < .000001f) return;

            // Substep high-speed checks to prevent tunneling through thin movable gates (GateLeaf)!
            int steps = delta.magnitude > 0.45f ? 2 : 1;
            Vector3 stepDelta = delta / steps;
            Vector3 pos = t.position;
            for (int s = 0; s < steps; s++)
            {
                Vector3 nextPos = pos + stepDelta;
                var center = nextPos + up * (v.height * .5f + .08f);
                int count = Physics.OverlapBoxNonAlloc(center, new(v.width * .49f, v.height * .5f - .15f, v.length * .48f), obstacles, rotation, Mask, Solid);
                for (int i = 0; i < count; i++)
                {
                    var c = obstacles[i].transform;
                    if (c.IsChildOf(t) || (v == current && c == player)) continue;
                    TelemetryCollisions++;
                    if (v == current && clock > crashTime)
                    {
                        v.integrity -= Mathf.Abs(v.speed) * 1.6f;
                        Sound(Cue.Steel, nextPos, .62f, "Impact");
                        FilmLink.Send("Noise", nextPos);
                        crashTime = clock + .6f;
                    }
                    v.speed *= v == current ? -.14f : 0;
                    v.drift = 0;
                    return;
                }
                pos = nextPos;
            }
            if (Physics.Raycast(pos + up * .55f, down, out var h, 1.6f, Mask, Solid) && !h.transform.IsChildOf(t))
                pos.y = Mathf.Lerp(pos.y, h.point.y, dt * 16);
            t.SetPositionAndRotation(pos, rotation);
            foreach (var wheel in v.tires) if (wheel) wheel.Rotate(right, v.speed * dt * 177, Space.Self);
        }
        readonly Collider[] obstacles = new Collider[48];

        void FleetTick()
        {
            foreach (var v in fleet)
            {
                var t = v.root;
                if (!t || !t.gameObject.activeInHierarchy) continue;
                if (v.route && !v.blocked)
                {
                    Autopilot(v);
                    if (!roadblock && rescued && alarm && Distance(player.position, t.position) < 24 &&
                        Distance(player.position, t.position) > 10 && Dot(t.position - player.position, cam.transform.forward) > 0)
                    {
                        roadblock = v.blocked = true; SetBrakes(v, true); if (v.engine) v.engine.Stop();
                        v.speed = 0;
                        Sound(Cue.Gear, t.position, .7f, "Road blocked");
                    }
                }
                v.open = Mathf.Max(0, v.open - dt);
                v.guestOpen = Mathf.Max(0, v.guestOpen - dt);
                if (v.door) v.door.localRotation = v.shut * Quaternion.Euler(0, 68 * Mathf.Sin(v.open * 3.7f), 0);
                if (v.passengerDoor) v.passengerDoor.localRotation = v.otherShut * Quaternion.Euler(0, -68 * Mathf.Sin(v.guestOpen * 3.7f), 0);
                if (v.wheel) v.wheel.localRotation = v.neutral * Quaternion.Euler(0, 0, -v.steer * 125);
                if (v.speedNeedle) v.speedNeedle.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(58f, -58f, Mathf.Clamp01(Mathf.Abs(v.speed) / 26f)));
                if (v.isPoliceCar && v.sirenL && v.sirenR)
                {
                    brakeTint ??= new();
                    bool on = v.sirenOn || (alarm && pursuitActive && Distance(t.position, player.position) < 90f);
                    float pulse = reducedFlashes ? .5f : (Mathf.Sin(clock * 11f) > 0 ? 1f : 0f);
                    brakeTint.SetColor("_EmissionColor", on ? new Color(.15f, .45f, 1f) * (3.5f * pulse) : Color.black);
                    v.sirenL.SetPropertyBlock(brakeTint);
                    brakeTint.SetColor("_EmissionColor", on ? new Color(1f, .18f, .12f) * (3.5f * (1f - pulse)) : Color.black);
                    v.sirenR.SetPropertyBlock(brakeTint);
                }
                foreach (var lamp in v.lamps) if (lamp) lamp.enabled = v.lights;
                if (v.wipers || v.phase > 0)
                {
                    v.phase += dt;
                    if (v.phase >= 1) { v.phase = 0; Sound(Cue.Wiper, t.position, .28f); }
                    var sweep = Quaternion.Euler(0, 0, 76 * Mathf.Sin(v.phase * Mathf.PI));
                    if (v.wiperL) v.wiperL.localRotation = v.wipeL * sweep;
                    if (v.wiperR) v.wiperR.localRotation = v.wipeR * sweep;
                }
            }
        }
    }
}
