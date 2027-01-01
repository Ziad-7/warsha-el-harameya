using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Vector3;
namespace Harameya.Gameplay
{
    public sealed partial class ActionRig
    {
        // Cache arc lengths once. Reject duplicate nodes and collapsed loops.
        sealed class Circuit
        {
            public readonly Transform path;
            public readonly Vector3[] points;
            public readonly float[] edges;
            public readonly float length;
            public Circuit(Transform path)
            {
                this.path = path;
                int count = path.childCount;
                points = new Vector3[count]; edges = new float[count];
                for (int i = 0; i < count; i++)
                {
                    points[i] = path.GetChild(i).position;
                    // Baseline District shares the x=76 centerline in opposing directions.
                    // Separate these lanes and leave the scripted stop on the south curb clear.
                    if (count == 4 && Mathf.Approximately(points[i].x, 76))
                    {
                        if (path.name == "LoopEast") points[i].x += 1.65f;
                        if (path.name == "LoopWest") points[i].x -= 1.65f;
                    }
                    if (count == 5 && path.name == "LoopWest")
                    {
                        if (Mathf.Approximately(points[i].x, 76)) points[i].x -= 1.65f;
                        if (points[i].x < 0 && Mathf.Approximately(points[i].z, -115)) points[i].z += 2.85f;
                    }
                }
                for (int i = 0; i < count; i++)
                {
                    edges[i] = Flat(points[i] - points[(i + 1) % count]).magnitude;
                    if (!(edges[i] > .4f && edges[i] < 1000)) { length = 0; return; }
                    length += edges[i];
                }
            }
            public Vector3 At(float meters, out int next, out Vector3 dir)
            {
                float s = Mathf.Repeat(meters, length);
                int i = 0;
                while (i < edges.Length - 1 && s >= edges[i]) s -= edges[i++];
                next = (i + 1) % edges.Length;
                dir = Flat(points[next] - points[i]).normalized;
                return Lerp(points[i], points[next], s / edges[i]);
            }
        }

        static List<Circuit> Circuits(string key, bool road)
        {
            var result = new List<Circuit>();
            var group = FilmLink.Find(key);
            if (group) foreach (Transform path in group)
            {
                if (path.childCount < (road ? 3 : 2)) continue;
                var c = new Circuit(path);
                if (c.length > (road ? 28 : 5)) result.Add(c);
            }
            return result;
        }
        static bool RoadSpace(Vector3 p, Quaternion rot, float half, out Vector3 at)
        {
            if (!Floor(p, out at) || Mathf.Abs(at.y - p.y) > .48f) return false;
            return !Physics.CheckBox(at + up * 1.05f, new(1.12f, .82f, half), rot, Mask, Solid);
        }
        Vehicle CreateCar(int kind, Vector3 pos, Quaternion rot, bool makePoliceVariant = false)
        {
            var template = FilmLink.Find(templates[kind]);
            if (!template) return null;
            var car = Instantiate(template, pos, rot, transform);
            car.gameObject.SetActive(true);
            return Track(car, makePoliceVariant);
        }
        bool Park(Vector3 origin, Quaternion rot, int kind, List<Circuit> lanes, bool makePoliceVariant = false)
        {
            // Some painted bays sit directly on top of a lane center.
            for (int k = 0; k < 5; k++)
            {
                var side = k < 3 ? rot * right : rot * forward;
                var p = origin + (k == 0 ? 0 : k % 2 == 0 ? -3.65f : 3.65f) * side;
                if (!RoadSpace(p, rot, kind == 2 ? 4 : 3.1f, out var at)) continue;
                bool conflict = false;
                foreach (var c in lanes) for (int i = 0; i < c.points.Length; i++)
                {
                    var a = c.points[i]; var b = c.points[(i + 1) % c.points.Length];
                    var dir = (b - a).normalized;
                    var offset = at - a - dir * Mathf.Clamp(Dot(at - a, dir), 0, c.edges[i]);
                    if (offset.magnitude < 2.6f + Mathf.Abs(Dot(rot * forward, Cross(up, dir))) * (kind == 2 ? 2.5f : 1.5f)) conflict = true;
                }
                if (conflict || !Clear(at - rot * right * 1.64f) || !Clear(at + rot * right * 1.64f)) continue;
                return CreateCar(kind, at, rot, makePoliceVariant) != null;
            }
            return false;
        }
        void Traffic()
        {
            if (hero) Track(hero);
            var lanes = Circuits("LaneNodes", true);
            var bays = FilmLink.Find("Parking");
            Transform closest = null; float dist = 30;
            if (bays) foreach (Transform t in bays)
            {
                float d = Distance(t.position, VanDoor);
                if (d < dist) { closest = t; dist = d; }
            }
            int parked = 0;
            bool policeSpawned = false, microbusSpawned = false;
            if (closest && Park(closest.position, closest.rotation, 3, lanes)) parked++;
            if (parked == 0 && Park(VanDoor + new Vector3(-8, 0, 16), Quaternion.identity, 3, lanes)) parked++;
            if (bays) foreach (Transform t in bays)
            {
                if (parked >= Mathf.Min(16, parkedBudget)) break;
                if (t == closest) continue;
                // Guarantee 1 usable Police Car variant and 1 usable Microbus/Van in the district!
                bool asPolice = !policeSpawned && parked == 2;
                int kind = asPolice ? 3 : (!microbusSpawned && parked == 3) ? 4 : t.GetSiblingIndex() % templates.Length;
                if (Park(t.position, t.rotation, kind, lanes, asPolice))
                {
                    if (asPolice) policeSpawned = true;
                    if (kind == 4) microbusSpawned = true;
                    parked++;
                }
            }
            float total = 0; foreach (var c in lanes) total += c.length;
            int budget = Mathf.Clamp(trafficBudget, 0, 12), used = 0;
            float cumulative = 0;
            foreach (var c in lanes)
            {
                cumulative += c.length;
                int n = Mathf.Min((int)(c.length / 15), Mathf.RoundToInt(budget * cumulative / total) - used);
                for (int i = 0; i < n; i++)
                {
                    for (int retry = 0; retry < 6; retry++)
                    {
                        float start = c.path.name == "LoopWest" ? c.length - 63 : 8;
                        var p = c.At(start + i * c.length / n + retry * 6, out int next, out var dir);
                        var rot = Quaternion.LookRotation(dir);
                        if (!RoadSpace(p, rot, 4, out var at)) continue;
                        var v = CreateCar(used % 2, at, rot);
                        if (v == null) break;
                        v.route = c.path; v.line = c; v.node = next; v.order = used++;
                        v.engine = Emitter(v.root); v.engine.clip = samples[Cue.Engine]; v.engine.loop = true;
                        v.filter = v.engine.GetComponent<AudioLowPassFilter>();
                        break;
                    }
                }
            }
        }

        bool Hidden(Vector3 p)
        {
            if ((p - player.position).sqrMagnitude < 42 * 42) return false;
            var vp = cam.WorldToViewportPoint(p + up);
            return vp.z < 0 || vp.x < -.12f || vp.x > 1.12f || vp.y < -.15f || vp.y > 1.15f;
        }

        void Rejoin(Vehicle v)
        {
            if (v == current || v.blocked || !Hidden(v.root.position)) return;
            var c = v.line;
            for (int j = 0; j < 6; j++)
            {
                var p = c.At(clock * 4 + v.order * 39 + j * 23, out int node, out var dir);
                var rot = Quaternion.LookRotation(dir);
                if (!Hidden(p) || !RoadSpace(p, rot, 6, out var at)) continue;
                v.root.SetPositionAndRotation(at, rot);
                v.node = node; v.speed = v.wait = v.claim = 0;
                break;
            }
        }

        void StreetMotor(Vehicle v)
        {
            float d = (player.position - v.root.position).sqrMagnitude;
            if (d > 42 * 42) { if (v.engine.isPlaying) v.engine.Stop(); return; }
            v.engine.pitch = .74f + .065f * v.speed;
            v.engine.volume = Seated ? .072f : .155f;
            v.filter.cutoffFrequency = Seated ? 1700 : 10000;
            if (!v.engine.isPlaying) v.engine.Play();
        }

        float hornAt;
        void Autopilot(Vehicle v)
        {
            var t = v.root;
            var pts = v.line.points;
            var to = Flat(pts[v.node] - t.position);
            if (to.magnitude < 3.35f)
            {
                v.node = (v.node + 1) % pts.Length;
                to = Flat(pts[v.node] - t.position);
                v.claim = 0;
            }
            float angle = SignedAngle(t.forward, to, up);
            float speed = Mathf.Abs(angle) > 20 ? 3.3f : Mathf.Lerp(4, 8.8f, Mathf.InverseLerp(4, 14, to.magnitude));
            if (clock >= v.scan)
            {
                v.scan = clock + .11f + .009f * (v.order % 4);
                float reach = 2 + Mathf.Max(0, v.speed) * .85f;
                var nose = t.position + up * .87f + t.forward * (v.length * .5f + .15f);
                v.yielding = Physics.BoxCast(nose, new(.86f, .52f, .08f), t.forward, out _, t.rotation, reach, Mask, Solid);
                if (to.magnitude < 12)
                {
                    if (v.claim == 0) v.claim = clock;
                    foreach (var other in fleet)
                    {
                        if (other == v || !other.route || other.claim == 0 || other.blocked) continue;
                        if ((pts[v.node] - other.line.points[other.node]).sqrMagnitude > 36) continue;
                        if (other.claim < v.claim || other.claim == v.claim && other.order < v.order) v.yielding = true;
                    }
                }
                foreach (var a in people)
                {
                    if (a.hp <= 0) continue;
                    var local = t.InverseTransformPoint(a.root.position);
                    if (local.z > 1 && local.z < reach + 3 && Mathf.Abs(local.x) < 1.48f) { v.yielding = true; break; }
                }
                // Yield for active wedding procession (5003), blocking microbus (5001), police checkpoint (5004), and active siren vehicles!
                if (p4WeddingActive && Distance(t.position, weddingPos) < 16f) v.yielding = true;
                if (p4MicrobusBlockActive && Distance(t.position, taxiBayPos) < 14f) v.yielding = true;
                if (p4CheckpointActive && !v.isPoliceCar && Distance(t.position, checkpointPos) < 14f) v.yielding = true;
                if (!v.isPoliceCar)
                {
                    foreach (var other in fleet)
                    {
                        if (other == v || !other.isPoliceCar || !other.sirenOn || !other.root) continue;
                        if (Distance(t.position, other.root.position) < 18f) { v.yielding = true; break; }
                    }
                }
                StreetMotor(v);
            }
            if (v.yielding) speed = 0;
            SetBrakes(v, v.yielding || speed < v.speed - .3f);
            v.speed = Mathf.MoveTowards(v.speed, speed, dt * (speed < v.speed ? 9 : 2.85f));
            var before = t.position;
            Advance(v, Mathf.Clamp(angle, -74 * dt, 74 * dt));
            v.wait = (t.position - before).sqrMagnitude < dt * dt * .35f ? v.wait + dt : 0;
            if (v.wait > 2 && clock > hornAt && clock > v.horn && (t.position - player.position).sqrMagnitude < 900)
            {
                hornAt = clock + 6; v.horn = clock + 15;
                Sound(Cue.Horn, t.position, .4f, "Horn"); Disturb(t.position, 10, false, true);
            }
            if (v.wait > 9 && clock >= v.retry) { v.retry = clock + 2; Rejoin(v); }
        }
    }
}
