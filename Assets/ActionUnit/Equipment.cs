using UnityEngine;
using static UnityEngine.Vector3;

namespace Harameya.Gameplay
{
    public sealed partial class ActionRig
    {
        readonly string[] guns = { "Nile 9", "Kite C", "Port 12" };
        readonly string[] tools = { "Torch", "Radio", "Bandage", "Crowbar", "Bolt Cutters", "Smoke", "Camera", "Recorder" };
        readonly int[] rounds = { 12, 24, 5 }, reserve = { 36, 48, 15 }, capacity = { 12, 24, 5 };
        readonly bool[] owned = { true, false, false };
        readonly float[] cycle = { .19f, .095f, .86f }, reloadTime = { 1.25f, 1.65f, .63f };
        readonly Transform[] models = new Transform[3], slides = new Transform[3];
        readonly Transform[] flecks = new Transform[32];
        readonly Vector3[] debris = new Vector3[32];
        readonly float[] lifetime = new float[32];
        Transform item, caseModel, wristL, wristR;
        Light torch, flash;
        int gun, tool, meds = 1, radios = 2, nextImpact;
        float nextShot, loading, recoil, swap, hurt, pump, flashUntil, blocked;
        bool handsetActive;

        public bool HandsetActive => handsetActive;

        void Arm()
        {
            InitEffects();
            item = Node("Equipment", hands);
            wristL = hands.Find("TargetL");
            wristR = hands.Find("TargetR");
            Color blue = new(.10f, .13f, .16f), brass = new(.88f, .62f, .20f);
            BuildFirearms();
            caseModel = Piece(hands, "Payroll", zero, new(.21f, .17f, .34f), brass, .45f, .42f);
            torch = Node("Beam", hands).gameObject.AddComponent<Light>();
            torch.type = LightType.Spot;
            torch.spotAngle = 49;
            torch.range = 33;
            torch.intensity = 24;
            torch.color = new(1, .91f, .72f);
            torch.enabled = false;
            BuildKit();
            flash = Node("Flash", item).gameObject.AddComponent<Light>();
            flash.transform.localPosition = forward * .28f;
            flash.range = 4;
            flash.color = new(1, .72f, .38f);
            flash.shadows = LightShadows.None;
            flash.intensity = 5;
            flash.enabled = false;
            for (int i = 0; i < 32; i++)
            {
                flecks[i] = Piece(transform, "Chip", zero, one * .026f, i % 2 == 0 ? brass : blue, .5f, .4f);
                flecks[i].gameObject.SetActive(false);
            }
        }

        void SelectGun(int index)
        {
            if (!owned[index] || index == gun || (carrying && index != 0)) return;
            gun = index;
            swap = .33f;
            loading = 0;
            Sound(Cue.Bolt, player.position);
        }

        partial void Weapons()
        {
            if (handsetActive) return;
            KitInput();
            if (equipped || binocularsOpen) return;
            var view = cam.transform;
            bool fire = gun == 1 ? Held(KeyCode.Mouse0) : Press(KeyCode.Mouse0);
            if (gun == 2 && fire && rounds[gun] > 0) loading = 0;
            if (loading > 0)
            {
                loading -= dt;
                if (loading <= 0)
                {
                    int add = Mathf.Min(reserve[gun], gun == 2 ? 1 : capacity[gun] - rounds[gun]);
                    rounds[gun] += add;
                    reserve[gun] -= add;
                    if (gun == 2 && rounds[gun] < 5 && reserve[gun] > 0) loading = reloadTime[gun];
                    Sound(gun == 2 ? Cue.ShellIn : Cue.Bolt, view.position, .30f);
                }
            }
            if (Press(KeyCode.R) && loading <= 0 && rounds[gun] < capacity[gun] && reserve[gun] > 0)
            {
                loading = reloadTime[gun];
                magSeated = gun == 2;
                Sound(gun == 2 ? Cue.ShellIn : Cue.MagOut, view.position, .30f);
            }
            blocked = Physics.SphereCast(view.position, .105f, view.forward, out var near, .91f, Mask, Solid) ?
                Mathf.Clamp01((.91f - near.distance) * 1.6f) : 0;
            aim = Mathf.MoveTowards(aim, Held(KeyCode.Mouse1) && blocked < .2f && loading <= 0 ? 1 : 0, dt * 6);
            if (!fire || clock < nextShot || loading > 0 || swap > 0 || blocked > .64f) return;
            Vector3 barrel = muzzles[gun].position;
            if (Physics.Linecast(view.position, barrel, Mask, Solid))
            {
                blocked = 1;
                return;
            }
            nextShot = clock + cycle[gun];
            if (rounds[gun] == 0) { Sound(Cue.Dry, view.position, .20f); return; }
            rounds[gun]--;
            Sound(Cue.Pistol + gun, view.position, .64f);
            FilmLink.Send("Shot", view.position);
            FilmLink.Send("Noise", view.position);
            recoil = 1;
            float kickScale = reducedMotion ? .35f : 1f;
            kick = Mathf.Min(9, kick + (gun == 2 ? 4.8f : gun == 0 ? 2.2f : 1.55f) * (1 - .35f * aim) * kickScale);
            shotAt = clock;
            shotFrom = barrel;
            shotHeard = 0;
            MuzzleBlast(muzzles[gun], gun, true);
            if (gun == 2) { pump = .70f; shellOut = false; }
            else EjectCase(gun);
            for (int i = 0; i < (gun == 2 ? 9 : 1); i++)
            {
                float spread = gun == 2 ? .061f : Mathf.Lerp(.018f, .001f, aim) + velocity.magnitude * .0015f;
                var direction = view.forward + Random.insideUnitSphere * spread;
                bool met = Physics.Raycast(view.position, direction, out var h, 140, Mask, Solid);
                Launch(barrel, met ? h.point : view.position + direction.normalized * 140, gun == 2);
                if (!met) continue;
                HandleSurfaceImpact(h, direction, gun == 2 ? 17 : gun == 0 ? 38 : 29, LocalSlotId);
            }
        }
        partial void Hit(RaycastHit hit, int damage);

        partial void Present()
        {
            if (Seated) { aim = loading = 0; torch.enabled = false; ExitBinoculars(); }
            flash.enabled = !reducedFlashes && clock < flashUntil && !Seated && !handsetActive;
            swap = Mathf.Max(0, swap - dt);
            recoil = Mathf.MoveTowards(recoil, 0, dt * 6);
            if (pump > 0) { bool still = pump >= .56f; pump -= dt; if (still && pump < .56f) Sound(Cue.Rack, item.position, .40f); }
            TickBallistics();
            for (int i = 0; i < 32; i++) if (lifetime[i] > 0)
            {
                debris[i] += down * (dt * 10);
                flecks[i].position += debris[i] * dt;
                if ((lifetime[i] -= dt) <= 0) flecks[i].gameObject.SetActive(false);
            }
            TickGlassShards();
            TickSmokeAndRecorders();

            // Handset agreement: suppress all visible Action equipment and mirror Director's PhoneGripL/R!
            if (handsetActive)
            {
                item.gameObject.SetActive(false);
                for (int k = 0; k < props.Length; k++) if (props[k]) props[k].gameObject.SetActive(false);
                if (torch) torch.enabled = false;
                if (binoProp) binoProp.gameObject.SetActive(false);
                caseModel.gameObject.SetActive(false);
                var pgL = FilmLink.Find("PhoneGripL");
                var pgR = FilmLink.Find("PhoneGripR");
                if (pgL) wristL.SetPositionAndRotation(pgL.position, pgL.rotation);
                if (pgR) wristR.SetPositionAndRotation(pgR.position, pgR.rotation);
                return;
            }

            bool visible = !Seated && vault <= 0;
            if (binocularsOpen)
            {
                item.gameObject.SetActive(false);
                for (int k = 0; k < props.Length; k++) if (props[k]) props[k].gameObject.SetActive(false);
                caseModel.gameObject.SetActive(false);
                PoseBinoculars();
                return;
            }
            if (binoProp) binoProp.gameObject.SetActive(false);

            item.gameObject.SetActive(visible && !equipped);
            for (int k = 0; k < props.Length; k++) if (props[k]) props[k].gameObject.SetActive(visible && equipped && k == tool);
            caseModel.gameObject.SetActive(visible && carrying);
            caseModel.localPosition = new(-.29f, -.28f, .43f);
            if (equipped) { PoseKit(); return; }
            wristL.localRotation = wristR.localRotation = Quaternion.identity;
            for (int i = 0; i < 3; i++) models[i].gameObject.SetActive(i == gun);
            float dip = Mathf.Sin(Mathf.PI * Mathf.Max(0, loading) / reloadTime[gun]) + swap * 2;
            float sway = reducedMotion ? 0 : Mathf.Sin(stride) * .016f * (1 - aim);
            item.localPosition = Lerp(new(.164f + sway, -.145f + Mathf.Abs(sway), .356f), new(0, -SightHeight[gun], .297f), aim) + (gun == 0 ? zero : Lerp(new(-.048f, .008f, -.045f), zero, aim)) + forward * (Reach[gun] * aim)
                + down * (dip * .11f + blocked * .085f) + back * (recoil * .048f + blocked * .12f);
            item.localRotation = Quaternion.Euler(49 * blocked - recoil * 8, -5 * (1 - aim), -32 * dip);
            var support = WorkAction();
            wristR.position = item.TransformPoint(GripR[gun]);
            wristR.rotation = item.rotation * (gun == 2 ? Quaternion.Euler(-26, 0, 0) : Quaternion.identity);
            wristL.rotation = item.rotation;
            wristL.position = carrying ? caseModel.position : item.TransformPoint(support);
            if (Seated)
            {
                wristR.localPosition = new(.29f, -.245f, .33f);
                wristL.localPosition = new(-.14f, -.31f, .29f);
                if (current != null && current.wheel)
                {
                    wristR.position = current.wheel.position + current.wheel.right * .14f;
                    wristL.position = current.wheel.position - current.wheel.right * .14f;
                }
            }
        }

        void OnGUI()
        {
            if (!live || FilmLink.Paused || finished) return;
            float w = Screen.width, h = Screen.height;
            var old = GUI.color;
            if (hurt > clock && !reducedFlashes)
            {
                GUI.color = new Color(1, .14f, .05f, .28f * (hurt - clock));
                GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
            DrawBinocularsOverlay(w, h);
            // Minimal firearm reticle only when aiming/holding a gun (zero clutter during tools, optics, handset, or driving!)
            if (!Seated && !equipped && !binocularsOpen && !handsetActive)
            {
                float gap = 3 + 9 * recoil + velocity.magnitude * .85f;
                GUI.color = new Color(1, 1, 1, .75f);
                for (int s = -1; s <= 1; s += 2)
                {
                    GUI.DrawTexture(new Rect(w / 2 + s * gap - 2, h / 2, 4, 1.5f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(w / 2, h / 2 + s * gap - 2, 1.5f, 4), Texture2D.whiteTexture);
                }
            }
            GUI.color = Color.white;
            if (current != null)
            {
                var driving = new Rect(w - 372, h - 77, 352, 50);
                GUI.color = new Color(.035f, .05f, .05f, .88f);
                GUI.DrawTexture(driving, Texture2D.whiteTexture);
                GUI.color = new Color(1, .78f, .4f);
                Ink(driving.x, driving.y, 3, driving.height);
                GUI.color = Color.white;
                label ??= new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
                GUI.Label(new Rect(driving.x + 14, driving.y + 5, 334, 40), prompt, label);
            }
            else if (prompt != "" && !handsetActive)
            {
                float pw = Mathf.Clamp(prompt.Length * 9f + 36f, 240f, 520f);
                GUI.Box(new Rect((w - pw) * .5f, h * .64f, pw, 28), prompt);
            }
            if (captions && clock < captionUntil && !string.IsNullOrEmpty(caption))
            {
                float cw = Mathf.Clamp(caption.Length * 8.2f + 44f, 220f, Mathf.Min(680f, w - 80f));
                GUI.Box(new Rect((w - cw) * .5f, h * .74f, cw, 28), caption);
            }
            if (!binocularsOpen && !handsetActive)
            {
                GUI.Box(new Rect(28, h - 61, 132, 32), "HEALTH     " + Mathf.CeilToInt(vitality));
                if (!Seated) KitHud(w, h);
                DrawCrewCommandHud(w, h);
            }
            GUI.color = old;
        }
    }
}
