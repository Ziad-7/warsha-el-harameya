using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Vector3;

namespace Harameya.Gameplay
{
    public sealed partial class ActionRig
    {
        sealed class Vehicle
        {
            public Transform root, door, passengerDoor, wheel, eye, wiperL, wiperR, guest, hip;
            public float length, width, height, weight;
            public Renderer[] brakes;
            public bool braking;
            public Transform[] tires;
            public Light[] lamps;
            public Transform route;
            public int node;
            public float speed, steer, drift, open, guestOpen, phase, wait, integrity = 100;
            public bool wipers, lights, blocked;
            public Quaternion shut, otherShut, neutral, wipeL, wipeR;
        }
        readonly List<Vehicle> fleet = new();
        Vehicle current;
        bool boarded, roadblock;
        float gear, crashTime;
        static readonly string[] templates = { "TaxiModel", "PickupModel", "CoachModel", "SedanModel" };
        static Quaternion Rest(Transform t) => t ? t.localRotation : Quaternion.identity;

        Vehicle Track(Transform t)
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
            bool bus = t.name.Contains("Coach"), truck = t.name.Contains("Pickup"), wagon = t.name.Contains("Van");
            v.length = bus ? 6.8f : wagon ? 5.4f : truck ? 4.8f : 4.5f;
            v.width = bus ? 2.25f : wagon ? 2 : truck ? 1.85f : 1.8f;
            v.height = bus ? 2.75f : wagon ? 2.45f : truck ? 1.72f : 1.48f;
            v.weight = bus ? 1.65f : wagon ? 1.41f : truck ? 1.2f : 1;
            v.brakes = new[] { Socket(t, "BrakeL")?.GetComponentInChildren<Renderer>(), Socket(t, "BrakeR")?.GetComponentInChildren<Renderer>() };
            fleet.Add(v);
            return v;
        }

        Vehicle CloneCar(int i, Transform at)
        {
            var template = FilmLink.Find(templates[i % 4]);
            if (!template) return null;
            var car = Instantiate(template, at.position, at.rotation, transform);
            car.gameObject.SetActive(true);
            return Track(car);
        }

        void Traffic()
        {
            if (hero) Track(hero);
            var parking = FilmLink.Find("Parking");
            if (parking) for (int i = 0; i < Mathf.Min(parkedBudget, parking.childCount); i++) CloneCar(i, parking.GetChild(i));
            var lanes = FilmLink.Find("LaneNodes");
            if (!lanes || lanes.childCount == 0) return;
            for (int i = 0; i < trafficBudget; i++)
            {
                var loop = lanes.GetChild(i % lanes.childCount);
                int start = (i / lanes.childCount) * loop.childCount / Mathf.CeilToInt((float)trafficBudget / lanes.childCount);
                if (loop.childCount < 2) continue;
                var at = loop.GetChild(start);
                if (Physics.CheckSphere(at.position + up, .89f, Mask, Solid)) continue;
                var car = CloneCar(i % 2, at);
                if (car == null) continue;
                car.route = loop;
                car.node = (start + 1) % loop.childCount;
                car.root.LookAt(loop.GetChild(car.node));
            }
        }

        void Enter(Vehicle v)
        {
            Stow(); exitBlend = 0;
            current = v;
            seat = v.root;
            v.route = null;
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
            prompt = $"{Mathf.RoundToInt(Mathf.Abs(v.speed) * 3.6f)} km/h     {(v.speed < 0 ? "R" : "D")}     E  Exit";
            if (Press(KeyCode.E) && Mathf.Abs(v.speed) < 4) { Dismount(); return; }
            if (Press(KeyCode.H)) v.lights = !v.lights;
            if (Press(KeyCode.B)) v.wipers = !v.wipers;
            bool slide = Held(KeyCode.Space);
            float speed = Mathf.Abs(v.speed);
            SetBrakes(v, slide || input.z * v.speed < 0);
            float accel = input.z * v.speed < 0 ? 13 : input.z == 0 ? 2.7f : 7.2f / (1 + speed * .035f);
            v.speed = Mathf.MoveTowards(v.speed, slide ? 0 : input.z * (input.z < 0 ? 7 : 24), dt * (slide ? 10 : accel) / Mathf.Sqrt(v.weight));
            v.steer = Mathf.MoveTowards(v.steer, input.x, dt * (input.x == 0 ? 4 : 2.45f));
            float turn = v.steer * v.speed * dt * 8 / Mathf.Sqrt(v.weight) / (1 + speed * .067f) * (slide ? 1.36f : 1);
            v.drift = Mathf.Lerp(v.drift, -v.steer * speed * (slide ? .53f : .093f), dt * (slide ? 3 : 7));
            float oldYaw = seat.eulerAngles.y;
            Advance(v, turn);
            yaw += Mathf.DeltaAngle(oldYaw, seat.eulerAngles.y);
            motor.transform.position = seat.position + seat.forward;
            tires.transform.position = seat.position;
            float g = Mathf.Floor(speed / 7);
            if (g != gear) Sound(Cue.Gear, seat.position, .22f);
            gear = g;
            motor.pitch = .77f + speed % 7 * .107f + Mathf.Abs(input.z) * .18f;
            motor.volume = .19f + .12f * Mathf.Abs(input.z);
            tires.volume = Mathf.Clamp01(speed / 24 + Mathf.Abs(v.drift) * .19f) * .42f;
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
            var pos = t.position + delta;
            var center = pos + up * (v.height * .5f + .08f);
            int count = Physics.OverlapBoxNonAlloc(center, new(v.width * .49f, v.height * .5f - .15f, v.length * .48f), obstacles, rotation, Mask, Solid);
            for (int i = 0; i < count; i++)
            {
                var c = obstacles[i].transform;
                if (c.IsChildOf(t) || (v == current && c == player)) continue;
                if (v == current && clock > crashTime)
                {
                    v.integrity -= Mathf.Abs(v.speed) * 1.6f;
                    Sound(Cue.Steel, pos, .62f, "Impact");
                    FilmLink.Send("Noise", pos);
                    crashTime = clock + .6f;
                }
                v.speed *= -.14f;
                v.drift = 0;
                return;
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
                    var to = v.route.GetChild(v.node).position - t.position;
                    if (to.magnitude < 3) v.node = (v.node + 1) % v.route.childCount;
                    float angle = SignedAngle(t.forward, to, up);
                    bool wait = Physics.SphereCast(t.position + up * .87f + t.forward * 3, .65f, t.forward, out _, 3 + v.speed * .56f, Mask, Solid);
                    v.wait = wait ? v.wait + dt : 0;
                    if (v.wait > 7 && Distance(player.position, t.position) > 35)
                    {
                        var next = v.route.GetChild(v.node);
                        if (Distance(player.position, next.position) > 35 && !Physics.CheckSphere(next.position + up * 1.1f, 1, Mask, Solid))
                        {
                            v.node = (v.node + 1) % v.route.childCount;
                            t.position = next.position;
                            t.LookAt(v.route.GetChild(v.node));
                            v.wait = 0;
                        }
                    }
                    v.speed = Mathf.MoveTowards(v.speed, wait ? 0 : Mathf.Abs(angle) > 18 ? 4 : 9, dt * (wait ? 11 : 3));
                    Advance(v, Mathf.Clamp(angle, -68 * dt, 68 * dt));
                    if (!roadblock && rescued && alarm && Distance(player.position, t.position) < 24 &&
                        Distance(player.position, t.position) > 10 && Dot(t.position - player.position, cam.transform.forward) > 0)
                    {
                        roadblock = v.blocked = true;
                        v.speed = 0;
                        Sound(Cue.Gear, t.position, .7f, "Road blocked");
                    }
                }
                v.open = Mathf.Max(0, v.open - dt);
                v.guestOpen = Mathf.Max(0, v.guestOpen - dt);
                if (v.door) v.door.localRotation = v.shut * Quaternion.Euler(0, 68 * Mathf.Sin(v.open * 3.7f), 0);
                if (v.passengerDoor) v.passengerDoor.localRotation = v.otherShut * Quaternion.Euler(0, -68 * Mathf.Sin(v.guestOpen * 3.7f), 0);
                if (v.wheel) v.wheel.localRotation = v.neutral * Quaternion.Euler(0, 0, -v.steer * 125);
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
