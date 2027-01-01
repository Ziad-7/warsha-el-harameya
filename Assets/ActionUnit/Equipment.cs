using UnityEngine;
using static UnityEngine.Vector3;
namespace Harameya.Gameplay
{
    public sealed partial class ActionRig
    {
        readonly string[] guns = { "Nile 9", "Kite C", "Port 12" };
        readonly string[] tools = { "Torch", "Radio", "Bandage", "Crowbar" };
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
        void Arm()
        {
            InitEffects();
            item = Node("Equipment", hands);
            wristL = hands.Find("TargetL");
            wristR = hands.Find("TargetR");
            Color blue = new(.085f, .105f, .128f), black = new(.036f, .043f, .049f),
                walnut = new(.34f, .138f, .065f), brass = new(.94f, .59f, .18f);
            for (int i = 0; i < 3; i++)
            {
                var root = models[i] = Node(guns[i], item);
                float length = i == 0 ? .18f : i == 1 ? .37f : .49f;
                Piece(root, "Receiver", zero, new(.047f, .053f, .17f), black);
                Piece(root, "Grip", new(0, -.069f, -.05f), new(.04f, .115f, .062f), i == 1 ? black : walnut).localEulerAngles = right * 14;
                slides[i] = Node("Action", root);
                Piece(slides[i], "Slide", up * .035f, new(.041f, .034f, .178f), blue);
                Piece(root, "Barrel", forward * length * .5f + up * .021f, new(.028f, .025f, length), blue);
                Piece(root, "Bead", new(0, .057f, length - .025f), one * .007f, brass);
                for (int k = -1; k <= 1; k += 2)
                    Piece(root, "Sight", new(.012f * k, .056f, -.071f), new(.01f, .013f, .019f), black);
                for (int k = 0; k < 6; k++)
                    Piece(slides[i], "Groove", new(0, .035f, -.075f + k * .008f), new(.043f, .029f, .003f), black);
                if (i > 0)
                {
                    Piece(root, "Stock", new(0, -.02f, -.18f), new(.05f, .078f, .19f), i == 2 ? walnut : black);
                    Piece(i == 2 ? slides[i] : root, "Fore-end", new(0, -.009f, .17f), new(.05f, .047f, .16f), i == 2 ? walnut : blue);
                    if (i == 1) Piece(root, "Magazine", new(0, -.075f, .059f), new(.036f, .13f, .068f), black);
                }
            }
            caseModel = Piece(hands, "Payroll", zero, new(.21f, .17f, .34f), brass);
            torch = Node("Beam", hands).gameObject.AddComponent<Light>();
            torch.type = LightType.Spot;
            torch.spotAngle = 49;
            torch.range = 33;
            torch.intensity = 24;
            torch.color = new(1, .91f, .72f);
            torch.enabled = false;
            flash = Node("Flash", item).gameObject.AddComponent<Light>();
            flash.transform.localPosition = forward * .28f;
            flash.range = 4;
            flash.color = brass;
            flash.intensity = 5;
            flash.enabled = false;
            for (int i = 0; i < 32; i++)
            {
                flecks[i] = Piece(transform, "Chip", zero, one * .026f, i % 2 == 0 ? brass : blue);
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
            for (int i = 0; i < 3; i++) if (Press(KeyCode.Alpha1 + i)) SelectGun(i);
            if (Press(KeyCode.Q)) tool = (tool + 1) % 4;
            var view = cam.transform;
            if (Press(KeyCode.F))
            {
                if (tool == 0) torch.enabled = !torch.enabled;
                if (tool == 1 && radios > 0)
                {
                    radios--;
                    var target = Physics.Raycast(view.position, view.forward, out var wall, 13, Mask, Solid)
                        ? wall.point - view.forward * .2f : view.position + view.forward * 13;
                    if (Floor(target, out var at)) target = at + up * .1f;
                    Sound(Cue.Radio, target, .85f, "Radio");
                    FilmLink.Send("Noise", target);
                }
                if (tool == 2 && meds > 0 && vitality < 100)
                {
                    meds--;
                    vitality = Mathf.Min(100, vitality + 46);
                    Sound(Cue.Wiper, view.position);
                }
                if (tool == 3 && Physics.Raycast(view.position, view.forward, out var h, 2.6f, Mask, Solid)
                    && (h.transform.name.StartsWith("Pry_") || h.transform.name.StartsWith("Crowbar_")))
                {
                    h.collider.enabled = false;
                    h.transform.Rotate(0, 85, 0);
                    Sound(Cue.Steel, h.point);
                    FilmLink.Send("Noise", h.point);
                }
            }
            if (Press(KeyCode.X) && carrying) carrying = false;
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
                    Sound(Cue.Bolt, view.position, .24f);
                }
            }
            if (Press(KeyCode.R) && loading <= 0 && rounds[gun] < capacity[gun] && reserve[gun] > 0)
            {
                loading = reloadTime[gun];
                Sound(Cue.Gear, view.position);
            }
            blocked = Physics.SphereCast(view.position, .105f, view.forward, out var near, .91f, Mask, Solid) ?
                Mathf.Clamp01((.91f - near.distance) * 1.6f) : 0;
            aim = Mathf.MoveTowards(aim, Held(KeyCode.Mouse1) && blocked < .2f && loading <= 0 ? 1 : 0, dt * 6);
            if (!fire || clock < nextShot || loading > 0 || swap > 0 || blocked > .64f) return;
            // Check from the weapon side too. A clear reticle can still leave the muzzle behind cover.
            Vector3 barrel = models[gun].TransformPoint(0, .02f, gun == 0 ? .18f : gun == 1 ? .37f : .49f);
            if (Physics.Linecast(view.position, barrel, Mask, Solid))
            {
                blocked = 1;
                return;
            }
            nextShot = clock + cycle[gun];
            if (rounds[gun] == 0) { Sound(Cue.Bolt, view.position, .12f); return; }
            rounds[gun]--;
            Sound(Cue.Pistol + gun, view.position, .64f);
            FilmLink.Send("Shot", view.position);
            FilmLink.Send("Noise", view.position);
            recoil = 1;
            kick = Mathf.Min(9, kick + (gun == 2 ? 5 : gun == 0 ? 2.3f : 1.65f) * (1 - .33f * aim));
            if (gun == 2) pump = .59f;
            flashUntil = clock + .052f;
            for (int i = 0; i < (gun == 2 ? 9 : 1); i++)
            {
                float spread = gun == 2 ? .061f : Mathf.Lerp(.018f, .001f, aim) + velocity.magnitude * .0015f;
                var direction = view.forward + Random.insideUnitSphere * spread;
                if (!Physics.Raycast(view.position, direction, out var h, 140, Mask, Solid)) continue;
                Hit(h, gun == 2 ? 17 : gun == 0 ? 38 : 29);
                if (i == 0)
                {
                    var surface = Surface(h.collider.transform);
                    Sound(surface, h.point, .37f);
                    if (surface == Cue.Steel && Mathf.Abs(Vector3.Dot(h.normal, direction)) < .52f)
                        Sound(Cue.Ring, h.point, .29f, "Ricochet");
                }
                for (int j = 0; j < 4; j++)
                {
                    int n = nextImpact++ % 32;
                    flecks[n].position = h.point;
                    flecks[n].gameObject.SetActive(true);
                    debris[n] = (h.normal + Random.insideUnitSphere) * 3;
                    lifetime[n] = .26f;
                }
            }
        }
        partial void Hit(RaycastHit hit, int damage);

        partial void Present()
        {
            if (Seated) { aim = loading = 0; torch.enabled = false; }
            flash.enabled = !reducedFlashes && clock < flashUntil && !Seated;
            swap = Mathf.Max(0, swap - dt);
            recoil = Mathf.MoveTowards(recoil, 0, dt * 6);
            if (pump > 0 && (pump -= dt) <= 0) Sound(Cue.Bolt, player.position);
            for (int i = 0; i < 32; i++) if (lifetime[i] > 0)
            {
                debris[i] += down * (dt * 10);
                flecks[i].position += debris[i] * dt;
                if ((lifetime[i] -= dt) <= 0) flecks[i].gameObject.SetActive(false);
            }
            bool visible = !Seated && vault <= 0;
            item.gameObject.SetActive(visible);
            caseModel.gameObject.SetActive(visible && carrying);
            caseModel.localPosition = new(-.29f, -.28f, .43f);
            for (int i = 0; i < 3; i++) models[i].gameObject.SetActive(i == gun);
            float dip = Mathf.Sin(Mathf.PI * Mathf.Max(0, loading) / reloadTime[gun]) + swap * 2;
            float sway = reducedMotion ? 0 : Mathf.Sin(stride) * .016f * (1 - aim);
            item.localPosition = Lerp(new(.164f + sway, -.145f + Mathf.Abs(sway), .356f), new(0, -.062f, .297f), aim)
                + down * (dip * .11f + blocked * .085f) + back * (recoil * .048f + blocked * .12f);
            item.localRotation = Quaternion.Euler(49 * blocked - recoil * 8, -5 * (1 - aim), -32 * dip);
            slides[gun].localPosition = back * (gun == 2 ? .065f * Mathf.Sin(Mathf.Max(0, pump) * 5.32f) : recoil * .037f);
            wristR.position = item.TransformPoint(0, -.068f, -.067f);
            wristL.position = carrying ? caseModel.position : item.TransformPoint(-.025f, -.045f - dip * .09f, gun == 0 ? -.01f : .16f);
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
            if (hurt > clock)
            {
                GUI.color = new Color(1, .14f, .05f, .32f * (hurt - clock));
                GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
            if (!Seated)
            {
                float gap = 3 + 9 * recoil + velocity.magnitude;
                for (int s = -1; s <= 1; s += 2)
                {
                    GUI.DrawTexture(new Rect(w / 2 + s * gap - 2, h / 2, 5, 2), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(w / 2, h / 2 + s * gap - 2, 2, 5), Texture2D.whiteTexture);
                }
            }
            if (prompt != "") GUI.Box(new Rect(w / 2 - 125, h * .64f, 250, 28), prompt);
            if (captions && clock < captionUntil) GUI.Box(new Rect(w / 2 - 100, h * .75f, 200, 27), caption);
            GUI.Box(new Rect(28, h - 61, 132, 32), "HEALTH     " + Mathf.CeilToInt(vitality));
            if (!Seated)
            {
                string status = loading > 0 ? "Loading" : blocked > .64f ? "Blocked" : guns[gun];
                GUI.Box(new Rect(w - 350, h - 61, 322, 32), tools[tool] + "   " + radios + " RF / " + meds + " MED     |     " + status + "   " + rounds[gun] + " / " + reserve[gun]);
            }
            GUI.color = old;
        }
    }
}
