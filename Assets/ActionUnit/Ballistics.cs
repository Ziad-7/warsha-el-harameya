using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Harameya.Gameplay
{
    /// <summary>
    /// What a shot looks and sounds like: modelled weapons, visible bullets, brass, flash, smoke, marks and recorded sounds.
    /// Damage stays where it was (an instant ray); the bullet drawn here only decides when the impact is seen and heard.
    /// Every object is made once and reused.
    /// </summary>
    public sealed partial class ActionRig
    {
        const float BulletSpeed = 150;
        // Per weapon: Nile 9, Kite C, Port 12
        static readonly float[] SightHeight = { .0450f, .0680f, .0430f }, Reach = { 0, .050f, .095f }, FlashSize = { .17f, .22f, .32f }, FlashLight = { 5, 6, 9 };
        static readonly string[] CaseNames = { "Case9", "Case762", "Shell12" };
        static readonly Vector3[] GripR = { new(0, -.056f, -.064f), new(0, -.058f, -.068f), new(0, -.056f, -.128f) }, GripL = { new(-.025f, -.045f, -.010f), new(-.025f, -.030f, .128f), new(-.025f, -.037f, .172f) };

        struct Flight { public Transform bullet, streak; public Vector3 from, dir; public float length, gone, width; public bool live; }
        struct Brass { public Transform t; public MeshFilter mesh; public Vector3 speed, spin; public float ground, life; public bool shell, rung; }
        enum Target { None, Ground, Steel, Wood, Water, Body, Car, Whiz }
        struct Arrival { public float at; public Vector3 point, normal; public Target kind; public bool heard; public Cue cue; }

        readonly Flight[] flights = new Flight[24];
        readonly Brass[] brass = new Brass[20];
        readonly Arrival[] arrivals = new Arrival[32];
        readonly Transform[] marks = new Transform[40];
        readonly Dictionary<Cue, AudioClip[]> recorded = new();
        readonly Dictionary<Transform, Transform> officerGuns = new();
        readonly Transform[] magazines = new Transform[3], muzzles = new Transform[3], ejects = new Transform[3];
        readonly Mesh[] caseMeshes = new Mesh[3];
        Transform firearms, muzzleStar;
        ParticleSystem smoke, dust, mist, sparks;
        Vector3 shotFrom;
        float shotAt = -9;
        int nextFlight, nextCase, nextArrival, nextMark, shotHeard;
        bool magSeated = true, shellOut = true;

        /// <summary>Real recordings replace the synthesized cue of the same name; files are Name_0, Name_1 ...</summary>
        void LoadRecordings()
        {
            var found = new Dictionary<Cue, List<AudioClip>>();
            foreach (var clip in Resources.LoadAll<AudioClip>("Film/Shots"))
                if (System.Enum.TryParse<Cue>(clip.name.Split('_')[0], out var cue)) { if (!found.TryGetValue(cue, out var l)) found[cue] = l = new(); l.Add(clip); }
            foreach (var f in found) recorded[f.Key] = f.Value.ToArray();
        }

        void BuildFirearms()
        {
            firearms = Instantiate(Resources.Load<GameObject>("Film/Firearms"), transform).transform;
            for (int i = 0; i < 3; i++)
            {
                var g = models[i] = firearms.Find(guns[i]);
                g.SetParent(item, false);
                slides[i] = g.Find("Action"); magazines[i] = g.Find("Magazine"); muzzles[i] = g.Find("Muzzle"); ejects[i] = g.Find("Eject");
                caseMeshes[i] = firearms.Find(CaseNames[i]).GetComponent<MeshFilter>().sharedMesh;
            }
            muzzleStar = firearms.Find("Flash"); smoke = Cloud("Smoke"); dust = Cloud("Dust"); mist = Cloud("Mist"); sparks = Cloud("Sparks");
            Transform bullet = firearms.Find("Bullet"), streak = firearms.Find("Streak"), mark = firearms.Find("Mark"), one = firearms.Find(CaseNames[0]);
            for (int i = 0; i < flights.Length; i++) flights[i] = new Flight { bullet = Copy(bullet, "Bullet"), streak = Copy(streak, "Streak") };
            for (int i = 0; i < brass.Length; i++) { var t = Copy(one, "Case"); brass[i] = new Brass { t = t, mesh = t.GetComponent<MeshFilter>() }; }
            for (int i = 0; i < marks.Length; i++) marks[i] = Copy(mark, "Mark");
            foreach (Transform t in firearms) if (!t.GetComponent<ParticleSystem>() && t.gameObject.activeSelf) t.gameObject.SetActive(false);
        }
        ParticleSystem Cloud(string n) => firearms.Find(n).GetComponent<ParticleSystem>();
        Transform Copy(Transform source, string n) { var t = Instantiate(source, firearms); t.name = n; t.gameObject.SetActive(false); return t; }

        static void Puff(ParticleSystem p, Vector3 at, Vector3 speed, float scatter, int count, float size = 1)
        {
            var e = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++) { e.position = at + Random.insideUnitSphere * .012f; e.velocity = speed * Random.Range(.35f, 1f) + Random.insideUnitSphere * scatter; if (size != 1) e.startSize = Random.Range(.06f, .13f) * size; p.Emit(e, 1); }
            if (!p.isPlaying) p.Play();
        }

        /// <summary>A bullet leaves the muzzle; whatever it meets answers when it gets there.</summary>
        void Launch(Vector3 from, Vector3 to, bool pellet)
        {
            int n = nextFlight++ % flights.Length; ref var f = ref flights[n]; var path = to - from;
            f.from = from; f.length = path.magnitude; f.dir = path / Mathf.Max(.001f, f.length); f.gone = 0; f.width = pellet ? .010f : .016f; f.live = f.length > .6f;
            f.bullet.gameObject.SetActive(f.live); f.streak.gameObject.SetActive(f.live);
            if (!f.live) return;
            var r = Quaternion.LookRotation(f.dir); f.bullet.SetPositionAndRotation(from, r); f.bullet.localScale = one * (pellet ? .7f : 1.2f); f.streak.SetPositionAndRotation(from, r); f.streak.localScale = new(f.width, f.width, .01f);
        }

        void MuzzleBlast(Transform muzzle, int type, bool own)
        {
            if (!reducedFlashes)
            {
                muzzleStar.SetParent(muzzle, false); muzzleStar.SetLocalPositionAndRotation(zero, Quaternion.Euler(0, 0, Random.Range(0, 360)));
                muzzleStar.localScale = one * (FlashSize[type] * Random.Range(.85f, 1.15f) * (own ? 1 : 1.35f)); muzzleStar.gameObject.SetActive(true);
                flash.transform.position = muzzle.position + muzzle.forward * .12f; flash.intensity = FlashLight[type]; flash.range = 5 + type; flashUntil = clock + .048f;
            }
            Puff(smoke, muzzle.position + muzzle.forward * .04f, muzzle.forward * (type == 2 ? 2.6f : 1.6f) + up * .25f, .22f, type == 2 ? 6 : type == 1 ? 2 : 3);
        }

        void EjectCase(int type)
        {
            int n = nextCase++ % brass.Length; ref var c = ref brass[n]; var port = ejects[type];
            c.t.SetPositionAndRotation(port.position, port.rotation); c.t.gameObject.SetActive(true); c.mesh.sharedMesh = caseMeshes[type];
            c.speed = port.right * Random.Range(1.5f, 2.3f) + up * Random.Range(1.1f, 1.9f) - port.forward * Random.Range(0, .5f) + velocity; c.spin = Random.insideUnitSphere * 900; c.life = 7; c.shell = type == 2; c.rung = false;
            c.ground = Physics.Raycast(port.position, down, out var h, 6, Mask, Solid) ? h.point.y + .006f : port.position.y - 6;
        }

        void Arrive(Target kind, Vector3 point, Vector3 normal, Cue cue = Cue.Asphalt)
        {
            // nine pellets, three sounds: the ear hears one blow and the voices stay free
            ref var a = ref arrivals[nextArrival++ % arrivals.Length];
            a = new Arrival { at = clock + Distance(shotFrom, point) / BulletSpeed, point = point, normal = normal, kind = kind, cue = cue, heard = shotHeard++ < 3 };
        }

        void Land(in Arrival a)
        {
            switch (a.kind)
            {
                case Target.Body:
                    if (a.heard) Sound(Cue.Body, a.point, .80f);
                    Puff(mist, a.point, a.normal * .7f, .25f, 4); Puff(dust, a.point, a.normal * .5f, .2f, 2, .7f); break;
                case Target.Whiz:
                    Sound(Cue.Whiz, a.point, .42f); break;
                case Target.Car: case Target.Steel:
                    if (a.heard) Sound(Cue.Steel, a.point, .44f);
                    Puff(sparks, a.point, a.normal * 3.4f, 2.6f, 7); Puff(smoke, a.point, a.normal * .5f, .15f, 1); if (a.kind == Target.Steel) Mark(a.point, a.normal, .045f); break;
                case Target.Water:
                    if (a.heard) Sound(Cue.Splash, a.point, .46f);
                    SpawnImpactBurst(a.point, up, 6, 4.4f, true); break;
                default:
                    if (a.heard) Sound(a.cue, a.point, .42f);
                    Puff(dust, a.point, a.normal * 1.5f, .45f, 5); SpawnImpactBurst(a.point, a.normal, 3, 3, false); Mark(a.point, a.normal, a.kind == Target.Wood ? .05f : .085f); break;
            }
        }

        void Mark(Vector3 at, Vector3 normal, float size)
        {
            var m = marks[nextMark++ % marks.Length]; m.SetPositionAndRotation(at + normal * .004f, Quaternion.LookRotation(-normal) * Quaternion.Euler(0, 0, Random.Range(0, 360)));
            m.localScale = one * (size * Random.Range(.8f, 1.25f)); m.gameObject.SetActive(true);
        }

        void TickBallistics()
        {
            for (int i = 0; i < flights.Length; i++)
            {
                ref var f = ref flights[i]; if (!f.live) continue;
                f.gone += BulletSpeed * dt;
                if (f.gone - 2.6f >= f.length) { f.live = false; f.bullet.gameObject.SetActive(false); f.streak.gameObject.SetActive(false); continue; }
                float head = Mathf.Min(f.gone, f.length), tail = Mathf.Max(0, f.gone - 2.6f); var at = f.from + f.dir * head;
                if (f.gone > f.length && f.bullet.gameObject.activeSelf) f.bullet.gameObject.SetActive(false);
                f.bullet.position = at; f.streak.position = at; f.streak.localScale = new(f.width, f.width, Mathf.Max(.01f, head - tail));
            }
            for (int i = 0; i < arrivals.Length; i++) if (arrivals[i].kind != Target.None && clock >= arrivals[i].at) { Land(arrivals[i]); arrivals[i].kind = Target.None; }
            for (int i = 0; i < brass.Length; i++)
            {
                ref var c = ref brass[i]; if (c.life <= 0) continue;
                if ((c.life -= dt) <= 0) { c.t.gameObject.SetActive(false); continue; }
                if (c.speed == zero) continue;
                c.speed += down * (9.8f * dt); c.t.position += c.speed * dt; c.t.Rotate(c.spin * dt, Space.World);
                if (c.t.position.y > c.ground || c.speed.y > 0) continue;
                if (!c.rung) { c.rung = true; Sound(c.shell ? Cue.Shell : Cue.Case, c.t.position, .20f); }
                var p = c.t.position; p.y = c.ground; c.t.position = p;
                if (c.speed.y > -.7f) { c.speed = zero; c.t.rotation = Quaternion.Euler(0, c.t.eulerAngles.y, 0); } else { c.speed = new(c.speed.x * .5f, -c.speed.y * .36f, c.speed.z * .5f); c.spin *= .5f; }
            }
            if (clock >= flashUntil && muzzleStar.gameObject.activeSelf) muzzleStar.gameObject.SetActive(false);
        }

        /// <summary>Moving parts of the weapon in hand, and where the left hand is while it reloads.</summary>
        Vector3 WorkAction()
        {
            float since = clock - shotAt; Vector3 left = GripL[gun];
            if (gun == 2)
            {
                float q = pump is > 0 and < .56f ? Mathf.Sin(Mathf.PI * pump / .56f) : 0; slides[2].localPosition = back * (.066f * q); left += slides[2].localPosition;
                if (!shellOut && pump < .30f) { shellOut = true; EjectCase(2); }
            }
            else
            {
                float travel = gun == 0 ? .036f : .060f; bool open = gun == 0 && rounds[0] == 0;
                slides[gun].localPosition = back * (travel * (since < .075f ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(since / .075f * (open ? .5f : 1))) : open ? 1 : 0));
            }
            var mag = magazines[gun];
            if (mag)
            {
                float p = loading > 0 ? 1 - loading / reloadTime[gun] : 1, gone = loading > 0 ? Mathf.Clamp01(p / .22f) * Mathf.Clamp01((.70f - p) / .22f) : 0;
                mag.localPosition = new Vector3(0, -.24f, -.05f) * (gone * gone); mag.gameObject.SetActive(gone < .98f);
                if (loading > 0) { left = Lerp(left, new Vector3(-.02f, gun == 0 ? -.12f : -.10f, gun == 0 ? -.07f : .07f) + mag.localPosition, Mathf.Clamp01(gone * 3)); if (!magSeated && p > .70f) { magSeated = true; Sound(Cue.MagIn, item.position, .34f); } }
            }
            return left;
        }

        bool IsPerson(Transform t)
        {
            foreach (var a in people) if (a.root && t.IsChildOf(a.root)) return true;
            foreach (var a in remoteAvatars.Values) if (a && t.IsChildOf(a)) return true;
            return false;
        }

        /// <summary>An officer draws when the chase is on. The hand finds the weapon by its name, "Firearm".</summary>
        Transform OfficerGun(Person a, bool drawn)
        {
            if (!officerGuns.TryGetValue(a.root, out var g))
            {
                Transform hand = null; foreach (var t in a.root.GetComponentsInChildren<Transform>(true)) if (t.name == "HandSocketR") { hand = t; break; }
                if (!hand) { officerGuns[a.root] = null; return null; }
                g = Instantiate(models[0], hand); g.name = "Firearm";
                foreach (var n in new[] { "Body", "Action", "Magazine", "Trigger" }) { var p = g.Find(n); if (p) Destroy(p.gameObject); }
                g.Find("Held").gameObject.SetActive(true); var r = Quaternion.LookRotation(down, forward); g.SetLocalPositionAndRotation(r * new Vector3(0, .050f, .060f), r); g.gameObject.SetActive(false); officerGuns[a.root] = g;
            }
            if (g && g.gameObject.activeSelf != drawn) g.gameObject.SetActive(drawn);
            return g;
        }

        /// <summary>Everything that would otherwise be made during the first shot or the first chase is made while the mission loads.</summary>
        void ReadyWeapons()
        {
            foreach (var a in people) if (!a.civilian) OfficerGun(a, false);
            foreach (var p in new[] { smoke, dust, mist, sparks }) { Puff(p, down * 90, zero, 0, 1); p.Clear(); }
        }

        void OfficerFires(Person a, Vector3 eye, bool hit)
        {
            var g = OfficerGun(a, true); var muzzle = g ? g.Find("Muzzle") : null; var head = cam.transform.position; shotFrom = muzzle ? muzzle.position : eye; shotHeard = 0;
            if (muzzle) MuzzleBlast(muzzle, 0, false);
            Vector3 aimAt = hit ? head + down * .38f : head + Cross((head - shotFrom).normalized, up) * (Random.value < .5f ? -.55f : .55f) + up * Random.Range(-.1f, .25f), dir = (aimAt - shotFrom).normalized;
            if (hit) { Launch(shotFrom, aimAt, false); Arrive(current != null ? Target.Car : Target.Body, aimAt, -dir); return; }
            bool met = Physics.Raycast(aimAt, dir, out var h, 60, Mask, Solid); Launch(shotFrom, met ? h.point : aimAt + dir * 60, false); Arrive(Target.Whiz, aimAt, -dir);
            if (met && !IsPerson(h.transform)) Arrive(Target.Ground, h.point, h.normal);
        }
    }
}
