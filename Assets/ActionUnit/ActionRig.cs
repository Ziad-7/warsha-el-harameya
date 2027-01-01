using UnityEngine;
using static UnityEngine.Vector3;

namespace Harameya.Gameplay
{
    [DisallowMultipleComponent]
    public sealed partial class ActionRig : MonoBehaviour
    {
        [Range(.1f, 6)] public float sensitivity = 2;
        [Range(55, 95)] public float fieldOfView = 70;
        public bool reducedMotion, reducedFlashes, captions = true;
        public int parkedBudget = 16, trafficBudget = 10, civilianBudget = 24;

        Transform player, escort, hands, hero, van, seat;
        CharacterController body;
        Camera cam;
        float yaw, pitch, vertical, stride, step = 1.5f, grace, jumpBuffer, exitBlend;
        float clock, dt, kick, aim, vitality = 100;
        Vector3 velocity, exitFrom, vaultFrom, vaultTo;
        Quaternion exitRotation;
        float vault, originalFov, originalNear;
        bool passenger, live, rescued, carrying, secured, finished, alarm;
        string prompt;
        public Transform Player => player;
        public float Health => vitality;
        public bool Seated => seat || passenger;

        Transform Node(string id, Transform parent, bool publish = false)
        {
            var t = new GameObject(id).transform;
            t.SetParent(parent, false);
            if (publish) FilmLink.Register(id, t);
            return t;
        }

        static Transform Socket(Transform root, string id)
        {
            if (!root) return null;
            if (root.name == id) return root;
            foreach (Transform child in root)
            {
                var found = Socket(child, id);
                if (found) return found;
            }
            return null;
        }

        static Vector3 Point(string id, float x, float z)
        {
            var t = FilmLink.Find(id);
            return t ? t.position : new Vector3(x, 0, z);
        }

        void OnEnable()
        {
            if (!player)
            {
                player = Node("Player", transform, true);
                escort = Node("EscortTarget", transform, true);
                hands = Node("HandsRoot", FilmLink.View ? FilmLink.View.transform : transform, true);
                Node("TargetL", hands);
                Node("TargetR", hands);
                body = player.gameObject.AddComponent<CharacterController>();
                body.enabled = false;
                body.radius = .32f;
                body.height = 1.8f;
                body.center = up * .9f;
                body.skinWidth = .035f;
                body.stepOffset = .31f;
                body.slopeLimit = 48;
                body.minMoveDistance = 0;
                hands.gameObject.SetActive(false);
            }
            else
            {
                FilmLink.Register("Player", player);
                FilmLink.Register("EscortTarget", escort);
                FilmLink.Register("HandsRoot", hands);
            }
            DriverAnchor();
            FilmLink.Ready += Prepare;
            FilmLink.Changed += Change;
            FilmLink.Signal += Receive;
        }

        void OnDisable()
        {
            FilmLink.Ready -= Prepare;
            FilmLink.Changed -= Change;
            FilmLink.Signal -= Receive;
            Release();
        }

        void OnDestroy()
        {
            if (hands) Destroy(hands.gameObject);
            DisposeEffects();
        }

        bool ready, worldBound;
        void Prepare()
        {
            if (ready) return;
            ready = true;
            PrepareWorld();
        }

        void Release()
        {
            ClearDriver(true);
            ExitBinoculars();
            Stow();
            handsetActive = false;
            if (live && cam) { cam.nearClipPlane = originalNear; cam.fieldOfView = originalFov; }
            live = false;
            if (body) body.enabled = false;
            if (hands) hands.gameObject.SetActive(false);
            StopEffects();
        }

        void Change(Phase stage)
        {
            if (stage != Phase.Play) { Release(); return; }
            if (live) return;
            cam = FilmLink.View;
            if (!cam) { Debug.LogError("Action needs FilmLink.View before Play"); return; }
            Prepare();
            originalNear = cam.nearClipPlane;
            originalFov = cam.fieldOfView;
            cam.nearClipPlane = .035f;
            hands.SetParent(cam.transform, false);
            hands.gameObject.SetActive(true);
            hero = FilmLink.Find("HeroCar");
            van = FilmLink.Find("PrisonVan");
            rescued = FilmLink.Rescued;
            secured = FilmLink.CaseTaken;
            alarm = FilmLink.Alarm;
            handsetActive = false;
            pursuitActive = false;
            live = true;
            if (!worldBound)
            {
                BindWorld();
                worldBound = true;
            }
            finished = false;
            carrying = boarded = false;
            current = null;
            seat = null;
            velocity = zero;
            vitality = 100;
            breadcrumbs.Clear();
            hold = vault = exitBlend = vertical = 0;
            var eyes = FilmLink.Find("ZiadEyes");
            passenger = hero && !rescued;
            if (passenger && eyes) cam.transform.SetPositionAndRotation(eyes.position, eyes.rotation);
            if (passenger && !eyes) cam.transform.SetPositionAndRotation(CabinEye(hero, true), hero.rotation);
            yaw = cam.transform.eulerAngles.y;
            pitch = Mathf.DeltaAngle(0, cam.transform.eulerAngles.x);
            if (!passenger) SpawnOnFoot();
            else player.position = cam.transform.position - up * 1.18f;
        }

        void SpawnOnFoot()
        {
            passenger = false;
            seat = null;
            body.enabled = false;
            player.position = Safe(rescued ? Point("VanDoor", 42, 12) + left * 2 : Point("Spawn", -122, -117));
            if (rescued) escort.position = Safe(player.position + back * 1.4f);
            body.enabled = true;
            vertical = 0;
            velocity = zero;
            yaw = rescued ? 55 : 40;
            pitch = 0;
        }

        const int Mask = Physics.DefaultRaycastLayers;
        const QueryTriggerInteraction Solid = QueryTriggerInteraction.Ignore;
        static bool Clear(Vector3 p, float height = 1.8f) =>
            !Physics.CheckCapsule(p + up * .36f, p + up * (height - .32f), .315f, Mask, Solid);

        static bool Floor(Vector3 p, out Vector3 at)
        {
            at = p;
            if (!Physics.Raycast(p + up * 1.1f, down, out var hit, 3, Mask, Solid)
                || hit.normal.y < .69f) return false;
            at = hit.point + up * .025f;
            return true;
        }

        static Vector3 Safe(Vector3 p)
        {
            for (int i = 0; i < 49; i++)
            {
                Vector3 offset = Quaternion.Euler(0, 45 * i, 0) * forward * (((i + 7) / 8) * .68f);
                if (Floor(p + offset, out var at) && Clear(at)) return at;
            }
            Debug.LogWarning("Action: no clear exit near " + p);
            return Point("Spawn", -122, -117);
        }

        void Update()
        {
            if (!live || !cam) return;
            PauseAudio(FilmLink.Paused || finished);
            if (FilmLink.Paused || finished) return;
            dt = Mathf.Min(Time.deltaTime, .05f);
            if (dt <= 0) return;
            clock += dt;
            prompt = "";
            float zoomScale = binocularsOpen ? (binoHighZoom ? .24f : .40f) : (1 - .46f * aim);
            float gain = sensitivity * zoomScale;
            yaw += Axis("Mouse X") * gain;
            pitch = Mathf.Clamp(pitch - Axis("Mouse Y") * gain, -82, 82);
            kick = Mathf.MoveTowards(kick, 0, 15 * dt);
            var move = ClampMagnitude(new Vector3(Axis("Horizontal"), 0, Axis("Vertical")), 1);
            if ((passenger && !hero) || (!seat && current != null))
            {
                Dismount();
                if (!live) return;
            }
            if (passenger)
            {
                prompt = "E   Open passenger door";
                if (Press(KeyCode.E)) Dismount();
            }
            else if (seat) Drive(move);
            else
            {
                Walk(move);
                Interact();
            }
            if (!live) return;
            Pose();
            if (!Seated && vault <= 0) Weapons(); else Stow();
            Simulate();
            if (live && !finished) Present();
        }

        void Dismount()
        {
            var car = passenger ? hero : seat;
            exitFrom = external && car && current != null && current.eye ? current.eye.position : cam.transform.position;
            exitRotation = external && car ? car.rotation : cam.transform.rotation;
            ClearDriver(false);
            exitBlend = car ? 1 : 0;
            var p = car ? car.TransformPoint(passenger ? 1.65f : -1.65f, 0, .4f) : player.position;
            player.position = Safe(p);
            body.enabled = true;
            velocity = zero;
            vertical = 0;
            yaw = passenger ? 40 : yaw;
            pitch = 0;
            LeaveVehicle(car);
            bool intro = passenger;
            if (intro) firstHint = clock + 12;
            seat = null;
            passenger = false;
            FilmLink.Send(intro ? "ExitCar" : "VehicleExit", player.position);
        }

        void Walk(Vector3 move)
        {
            if (vault > 0)
            {
                vault = Mathf.Max(0, vault - dt / .42f);
                var dest = Lerp(vaultFrom, vaultTo, 1 - vault) + up * (Mathf.Sin(vault * Mathf.PI) * .58f);
                body.Move(dest - player.position);
                return;
            }
            bool crouch = Held(KeyCode.LeftControl);
            bool sprint = !crouch && !binocularsOpen && move.z > .2f && Held(KeyCode.LeftShift) && aim < .1f;
            if (!crouch && Physics.SphereCast(player.position + up * (body.height - .32f), .3f, up,
                    out _, 1.81f - body.height, Mask, Solid)) crouch = true;
            body.height = Mathf.MoveTowards(body.height, crouch ? 1.14f : 1.8f, dt * 4);
            body.center = up * (body.height * .5f);
            player.rotation = Quaternion.Euler(0, yaw, 0);
            move.x *= .88f;
            float binoSlow = binocularsOpen ? .48f : 1f;
            var desired = player.rotation * move * (crouch ? 1.65f : sprint ? 6.6f : 3.95f)
                          * (carrying ? .8f : 1) * (1 - .37f * aim) * binoSlow;
            // Crisp ground accel/decel (no swimming momentum)
            velocity = MoveTowards(velocity, desired, dt * (body.isGrounded ? move == zero ? 38 : 27 : 7));
            grace = body.isGrounded ? .105f : grace - dt;
            jumpBuffer = Press(KeyCode.Space) ? .13f : jumpBuffer - dt;
            if (body.isGrounded && vertical < 0) vertical = -2.8f;
            if (jumpBuffer > 0 && grace > 0 && !crouch && !binocularsOpen)
            {
                grace = jumpBuffer = 0;
                var dir = player.forward;
                if (Physics.Raycast(player.position + up * .52f, dir, out var edge, 1, Mask, Solid)
                    && Floor(edge.point + dir * .24f, out var top) && top.y - player.position.y < 1.21f
                    && Clear(top) && !Physics.SphereCast(player.position + up * 1.48f, .31f, up, out _, 1.4f, Mask, Solid))
                {
                    vaultFrom = player.position;
                    vaultTo = top;
                    vault = 1;
                    vertical = 0;
                    return;
                }
                vertical = 5.3f;
            }
            vertical -= 17 * dt;
            var before = player.position;
            var flags = body.Move((velocity + up * vertical) * dt);
            if ((flags & CollisionFlags.Above) != 0) vertical = Mathf.Min(0, vertical);
            if (body.isGrounded)
            {
                float distance = ProjectOnPlane(player.position - before, up).magnitude;
                stride += distance * 1.9f;
                step -= distance;
                if (step <= 0 || vertical < -6)
                {
                    Footfall(sprint, crouch, vertical < -6);
                    step = sprint ? 2 : crouch ? 1.22f : 1.63f;
                }
            }
        }

        void Pose()
        {
            if (seat) { DriverCamera(); return; }
            Vector3 eye;
            if (Seated)
            {
                var car = passenger ? hero : seat;
                if (!car) { Dismount(); return; }
                yaw = car.eulerAngles.y + Mathf.Clamp(Mathf.DeltaAngle(car.eulerAngles.y, yaw), -117, 117);
                eye = CabinEye(car, passenger);
                player.position = eye - up * 1.18f;
            }
            else
            {
                var bob = reducedMotion || binocularsOpen ? 0 : Mathf.Sin(stride * 2) * .021f * Mathf.Clamp01(velocity.magnitude / 4);
                var pivot = player.position + up * (body.height * .5f);
                float reach = body.height * .5f - .142f + bob;
                if (Physics.SphereCast(pivot, .13f, up, out var ceiling, reach, Mask, Solid))
                    reach = Mathf.Max(0, ceiling.distance - .025f);
                eye = pivot + up * reach;
            }
            exitBlend = Mathf.Max(0, exitBlend - dt * 3.2f);
            float t = Mathf.SmoothStep(0, 1, exitBlend);
            var rot = Quaternion.Euler(pitch - kick, yaw, 0);
            cam.transform.SetPositionAndRotation(Lerp(eye, exitFrom, t) - up * (.2f * Mathf.Sin(t * Mathf.PI)),
                t > 0 ? Quaternion.Slerp(rot, exitRotation, t) : rot);
            float targetFov = passenger ? originalFov
                : binocularsOpen ? (binoHighZoom ? 15f : 25f)
                : fieldOfView - aim * 17f;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, 1 - Mathf.Exp(-10 * dt));
        }

        partial void PrepareWorld();
        partial void BindWorld();
        partial void LeaveVehicle(Transform car);
        partial void Drive(Vector3 input);
        partial void Interact();
        partial void Weapons();
        partial void Simulate();
        partial void Present();
        partial void Footfall(bool run, bool low, bool land);
        partial void StopEffects();
        partial void PauseAudio(bool pause);
        partial void DisposeEffects();
        void Receive(string key, Vector3 position) => OnSignal(key, position);
        partial void OnSignal(string key, Vector3 position);
        Vector3 CabinEye(Transform car, bool rightSeat) =>
            (rightSeat ? FilmLink.Find("ZiadEyes") : Socket(car, "EyeFL")) is Transform eye && eye ?
                eye.position : car.TransformPoint(rightSeat ? .4f : -.4f, 1.18f, .32f);
    }
}
