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
            public int job, number, queueSlot, routinePhase;
            public float until, nextStop, pace, updated, stall;
            public Vector3 mark, homePos, homeFace, altPos;
            public RoutineKind routine;
            public Transform handProp;
            public bool isMarketLookout, reportingWitness;
        }
        readonly List<Stop> stops = new();
        int decisionsThisFrame;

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
                if (job >= 0 && Standing(s.position, out var p))
                {
                    // Verify facing does not stare straight into a blank wall within 0.65m
                    Vector3 face = Flat(s.forward).normalized;
                    if (face.sqrMagnitude < .01f) face = forward;
                    if (Physics.Raycast(p + up * 1.35f, face, .65f, Mask, Solid)) face = -face;
                    stops.Add(new Stop { at = p, face = face, job = job });
                }
            }
            float total = 0;
            foreach (var c in tracks) total += Mathf.Sqrt(c.length);
            int budget = Mathf.Clamp(civilianBudget, 0, 28), count = 0;
            for (int round = 0; round < budget && count < budget; round++) foreach (var c in tracks)
            {
                int slots = Mathf.Clamp(Mathf.RoundToInt(budget * Mathf.Sqrt(c.length) / total), 2, 10);
                if (c.path.name == "Morning shift") slots = 6;
                if (count >= budget || round >= slots + 1) continue;
                float start = (round + .29f) * c.length / slots;
                if (round == slots) start = c.length * .86f;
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
                    walker.number = count++; walker.updated = clock; walker.think = clock + count * .014f;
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
                    if (Standing(dest, out var stop) && !Physics.Raycast(stop + up * 1.35f, toSide, .7f, Mask, Solid))
                        stops.Add(new Stop { at = stop, face = toSide, job = walker.job });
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
            var away = Flat(a.root.position - source);
            away = away.sqrMagnitude > .01f ? away.normalized : forward;
            if (horn) away = Cross(up, away);

            // Prevent fleeing straight into a fast-moving vehicle's path!
            Vector3 fleeGoal = a.root.position + away * (danger ? 13 : horn ? 2.4f : 0);
            if (danger)
            {
                foreach (var v in fleet)
                {
                    if (!v.root || Mathf.Abs(v.speed) < 3.5f) continue;
                    var loc = v.root.InverseTransformPoint(fleeGoal);
                    if (loc.z > -1f && loc.z < 14f && Mathf.Abs(loc.x) < 2.6f)
                    {
                        away = Cross(up, away);
                        fleeGoal = a.root.position + away * 10f;
                        break;
                    }
                }
            }

            a.task = Task.Startle; a.until = clock + .23f;
            a.last = source;
            a.goal = fleeGoal;
            a.focus = clock + (danger ? 4.8f : horn ? 1.45f : .9f);
            a.think = clock;

            // Credible witness: if a civilian sees danger nearby, they may run to alert the nearest guard!
            if (danger && !horn && !a.reportingWitness)
            {
                Person nearestGuard = null;
                float bestD = 34f;
                foreach (var g in people)
                {
                    if (g.civilian || g.hp <= 0) continue;
                    float gd = Distance(a.root.position, g.root.position);
                    if (gd < bestD) { bestD = gd; nearestGuard = g; }
                }
                if (nearestGuard != null && (a == marketWitness || a.number % 3 == 0))
                {
                    a.reportingWitness = true;
                    a.goal = nearestGuard.root.position;
                    a.focus = clock + 7.5f;
                }
            }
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
                else if (!horn && (!shot || d < 42))
                    InvestigateGuard(a, source, shot ? "Guard heard gunfire" : "Guard heard noise", shot ? 0.85f : 0.48f);
            }
        }
        void Resume(Person a)
        {
            Vacate(a);
            a.reportingWitness = false;
            a.task = Task.Return;
            a.goal = a.track != null ? a.track.points[a.index] : a.homePos;
            a.nextStop = clock + 6 + a.number % 7;
        }
        void SeekStop(Person a)
        {
            if (decisionsThisFrame >= 4) return;
            decisionsThisFrame++;
            a.nextStop = clock + 2.2f;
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
            float distSq = (player.position - t.position).sqrMagnitude;
            // Tiered update rate: near (< 45m) every frame, medium (45..95m) ~10 Hz, far (> 95m) ~4 Hz
            if (distSq > 2025f && elapsed < (distSq > 9025f ? .24f : .105f)) return;
            a.updated = clock;

            // Witness reporting to patrol guard
            if (a.reportingWitness && a.task == Task.Flee)
            {
                foreach (var g in people)
                {
                    if (g.civilian || g.hp <= 0) continue;
                    if (Distance(t.position, g.root.position) < 3.4f)
                    {
                        a.reportingWitness = false;
                        InvestigateGuard(g, a.last, "Witness alerted patrol!", 0.90f);
                        a.task = Task.Shelter; a.until = clock + 4f;
                        break;
                    }
                }
            }

            // Market-scheduled routines take priority when not fleeing/startled
            if (RunMarketRoutine(a, elapsed)) return;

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
                        if (clock > a.focus || gap < .45f) { a.reportingWitness = false; a.task = Task.Shelter; a.until = clock + 1.5f; }
                        break;
                    case Task.Shelter:
                    case Task.Wait:
                        if (clock >= a.until) Resume(a);
                        break;
                    case Task.Approach:
                        if (gap < .45f) { a.task = Task.Wait; a.until = clock + (a.job == 0 ? 14 : a.job == 1 ? 7 : 3.5f); TelemetryCompletedRoutines++; }
                        else if (clock > a.until) Resume(a);
                        break;
                    default:
                        if (a.track != null && gap < .72f) { a.index = (a.index + 1) % a.track.points.Length; a.goal = a.track.points[a.index]; }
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
                if (a.track != null) a.index = (a.index + 1) % a.track.points.Length;
                Resume(a); a.stall = 0;
            }
            if (a.anim) { a.anim.SetFloat("Speed", speed); a.anim.SetBool("Alert", clock < a.focus); }
        }
    }
}
