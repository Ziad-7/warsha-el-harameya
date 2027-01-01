using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Vector3;
namespace Harameya.Gameplay
{
    public sealed partial class ActionRig
    {
        sealed class Stop
        {
            public Vector3 at, face;
            public Person user;
            public int job;
        }
        enum Task { Walk, Approach, Wait, Startle, Flee, Shelter, Return }
        sealed partial class Person
        {
            public Task task;
            public Stop stop;
            public Circuit track;
            public int job, number;
            public float until, nextStop, pace, updated, stall;
            public Vector3 mark;
        }
        readonly List<Stop> stops = new();

        void AddWalk(List<Circuit> tracks, string id, Vector3 start, Vector3 finish, Vector3 offset)
        {
            var route = Node(id, transform);
            foreach (var p in new[] { start, finish, finish + offset, start + offset }) Node("Step", route).position = p;
            tracks.Add(new Circuit(route));
        }
        static bool Standing(Vector3 p, out Vector3 ground)
        {
            return Floor(p, out ground) && Mathf.Abs(ground.y - p.y) < .42f && Clear(ground);
        }
        static bool Walkable(Vector3 p, Vector3 dir, out Vector3 at)
        {
            return Standing(p, out at) && Standing(at + dir * 1.45f, out _) &&
             !Physics.CapsuleCast(at + up * .37f, at + up * 1.45f, .31f, dir, 1.45f, Mask, Solid);
        }
        void Populate()
        {
            var tracks = Circuits("Pedestrians", false);
            if (tracks.Count <= 3)
            {
                AddWalk(tracks, "Morning shift", new(-147, 0, -107), new(-98, 0, -107), forward * 1.6f);
                AddWalk(tracks, "Mill shift", new(-10, 0, -61), new(19, 0, -61), forward * 2);
            }
            var anchors = FilmLink.Find("StreetStops");
            if (anchors) foreach (Transform s in anchors)
            {
                int job = s.name.StartsWith("Vendor_") ? 0 : s.name.StartsWith("Queue_") ? 1 : s.name.StartsWith("Workshop_") ? 2 : s.name.StartsWith("Wait_") ? 3 : -1;
                if (job >= 0 && Standing(s.position, out var p)) stops.Add(new Stop { at = p, face = s.forward, job = job });
            }
            float total = 0;
            foreach (var c in tracks) total += Mathf.Sqrt(c.length);
            int budget = Mathf.Clamp(civilianBudget, 0, 28), count = 0;
            // Give every neighborhood a turn before filling long commuter routes.
            for (int round = 0; round < budget && count < budget; round++) foreach (var c in tracks)
            {
                int slots = Mathf.Clamp(Mathf.RoundToInt(budget * Mathf.Sqrt(c.length) / total), 2, 10);
                if (c.path.name == "Morning shift") slots = 6;
                if (count >= budget || round >= slots + 1) continue;
                float start = (round + .29f) * c.length / slots;
                if (round == slots) start = c.length * .86f;
                // Couples on shift share an approach and split to opposite sides.
                bool shift = c.path.name == "Mill shift";
                bool talk = c.path.name == "Morning shift";
                bool pair = (shift || talk) && round < 2;
                if (pair) start = shift ? 8 + round * 2.2f : 24 + round * 2.2f;
                for (int j = 0; j < 7; j++)
                {
                    var p = c.At(start + j * 1.95f, out int next, out var dir);
                    if (Distance(p, VanDoor) < 5 || Distance(p, Point("Spawn", -122, -117)) < 5 || !Walkable(p, dir, out var at)) continue;
                    if (people.Exists(a => (a.root.position - at).sqrMagnitude < 3.2f)) continue;
                    int prior = people.Count;
                    Spawn(c.path, next, true, 0, at);
                    if (people.Count == prior) return;
                    var walker = people[prior];
                    walker.root.rotation = Quaternion.LookRotation(dir);
                    walker.track = c; walker.goal = c.points[next]; walker.mark = at;
                    walker.number = count++; walker.updated = clock; walker.think = clock + count * .012f;
                    walker.job = round % 4; walker.pace = 1.03f + (count * 7 % 9) * .055f;
                    if (pair)
                    {
                        walker.job = shift ? 2 : 3; walker.pace = 1.2f;
                        var facing = shift ? Cross(up, dir) * (round == 0 ? 1 : -1) : dir * (round == 0 ? 1 : -1);
                        var meeting = at + dir * 4 + (shift ? facing * .85f : zero);
                        if (Standing(meeting, out var here))
                        {
                            var point = new Stop { at = here, face = facing, job = walker.job, user = walker }; stops.Add(point);
                            walker.stop = point; walker.goal = here; walker.task = Task.Approach; walker.until = clock + 7;
                            break;
                        }
                    }
                    walker.nextStop = clock + 1 + (count % 3 == 0 ? 0 : 7 + round * 1.5f);
                    var toSide = Cross(dir, up);
                    var dest = at + dir * 3 + toSide * .65f;
                    if (Standing(dest, out var stop)) stops.Add(new Stop { at = stop, face = toSide, job = walker.job });
                    break;
                }
            }
        }
        static void Vacate(Person a)
        {
            if (a.stop != null) a.stop.user = null;
            a.stop = null;
        }
        void React(Person a, Vector3 source, bool danger, bool horn)
        {
            if (a.task == Task.Flee || a.task == Task.Shelter && !danger) return;
            Vacate(a);
            var away = Flat(a.root.position - source).normalized;
            if (horn) away = Cross(up, away);
            a.task = Task.Startle; a.until = clock + .23f;
            a.last = source;
            a.goal = a.root.position + away * (danger ? 13 : horn ? 2 : 0);
            a.focus = clock + (danger ? 4.4f : horn ? 1.45f : .7f);
            a.think = clock;
        }
        void Disturb(Vector3 source, float radius, bool shot, bool horn)
        {
            foreach (var a in people)
            {
                float d = Distance(source, a.root.position);
                if (a.hp <= 0 || d > radius) continue;
                bool hidden = Physics.Linecast(source + up * .6f, a.root.position + up * 1.4f, Mask, Solid);
                if (hidden && d > radius * .59f) continue;
                if (a.civilian) React(a, source, shot && d < (hidden ? 12 : 26), horn);
                else if (!horn && (!shot || d < 36)) Investigate(a, source);
            }
        }
        void Resume(Person a)
        {
            Vacate(a); a.task = Task.Return;
            a.goal = a.track.points[a.index];
            a.nextStop = clock + 6 + a.number % 7;
        }
        void SeekStop(Person a)
        {
            a.nextStop = clock + 2;
            foreach (var s in stops)
            {
                if (s.job != a.job || s.user != null || Distance(s.at, a.root.position) > 6 || !Clear(s.at)) continue;
                if (Physics.Linecast(a.root.position + up, s.at + up, Mask, Solid)) continue;
                a.stop = s; s.user = a; a.task = Task.Approach; a.goal = s.at; a.until = clock + 7; break;
            }
        }
        void Routine(Person a)
        {
            var t = a.root;
            float elapsed = clock - a.updated;
            float distance = (player.position - t.position).sqrMagnitude;
            if (distance > 4200 && elapsed < (distance > 20000 ? .24f : .105f)) return;
            a.updated = clock;
            if (clock >= a.think)
            {
                a.think = clock + .14f + .011f * (a.number % 6);
                float gap = Flat(a.goal - t.position).magnitude;
                switch (a.task)
                {
                    case Task.Startle:
                        if (clock >= a.until) a.task = Task.Flee;
                        break;
                    case Task.Flee:
                        if (clock > a.focus || gap < .35f) { a.task = Task.Shelter; a.until = clock + 1.3f; }
                        break;
                    case Task.Shelter:
                    case Task.Wait:
                        if (clock >= a.until) Resume(a);
                        break;
                    case Task.Approach:
                        if (gap < .45f) { a.task = Task.Wait; a.until = clock + (a.job == 0 ? 14 : a.job == 1 ? 7 : 3.5f); }
                        else if (clock > a.until) Resume(a);
                        break;
                    default:
                        if (gap < .72f) { a.index = (a.index + 1) % a.track.points.Length; a.goal = a.track.points[a.index]; }
                        a.task = Task.Walk;
                        if (clock >= a.nextStop) SeekStop(a);
                        break;
                }
                if (a.task == Task.Walk || a.task == Task.Wait || a.task == Task.Approach) foreach (var v in fleet)
                {
                    if (!v.root || v.speed < .3f && v.wait < .5f || (v.root.position - t.position).sqrMagnitude > 100) continue;
                    var local = v.root.InverseTransformPoint(t.position);
                    if (local.z > 0 && local.z < 7 && Mathf.Abs(local.x) < 1.65f)
                    {
                        React(a, v.root.position, false, true); a.goal = t.position + v.root.right * (local.x < 0 ? -2.3f : 2.3f); break;
                    }
                }
            }
            bool still = a.task == Task.Wait || a.task == Task.Startle || a.task == Task.Shelter;
            if (still)
            {
                var dir = a.stop == null ? Flat(a.last - t.position) : a.stop.face;
                if (dir.sqrMagnitude > .01f) t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.LookRotation(dir), elapsed * 240);
            }
            float speed = still ? 0 : Travel(t, a.goal, a.task == Task.Flee ? 3.68f : a.pace, elapsed) / Mathf.Max(elapsed, .001f);
            if (still || Distance(t.position, a.mark) > .62f) { a.mark = t.position; a.stall = 0; }
            else if ((a.stall += elapsed) > 3)
            {
                a.index = (a.index + 1) % a.track.points.Length; Resume(a); a.stall = 0;
            }
            if (a.anim) { a.anim.SetFloat("Speed", speed); a.anim.SetBool("Alert", clock < a.focus); }
        }
    }
}
