using System.Collections.Generic;
using Harameya.P4;
using UnityEngine;

namespace Harameya.Cast
{
    /// <summary>
    /// Phase 4 adapter on the root of Film/Cast. Reads the room, never writes simulation: one visual per remote player from published
    /// Player states, one first-person body and sleeves for the local player. Without a room nothing here runs and Phase 3 behaves as before.
    /// </summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(120)]
    public class CastModule : MonoBehaviour, IUnit
    {
        public static readonly string[] Crew = { "Ziad", "Seif", "Gomaa", "Hesham", "Essmat", "Fathallah", "Wageeh" };
        public CastDirector Director;

        sealed class Person
        {
            public int Id, Variant = -1; public GameObject Go; public CastPeer Peer; public Transform Voice; public State A, B; public float Since; public bool Seen; public int Parent; public string Pose; public float Revive;
        }
        IRoom _room; Context _context; readonly Dictionary<int, Person> _people = new(); FirstPersonBody _body; int _localVariant = -1; float _gap = .1f;
        public Layer Layer => Layer.Cast;
        public bool Attached => _room != null;

        public void Attach(IRoom room)
        {
            if (_room != null) Detach();
            _room = room; _context = room.Current; if (Director) Director.EnterRoom();
            // Publish-before-attach means everyone's face is known here.
            for (int i = 0; i < Rules.MaxCrew; i++) if (room.TryRead(Rules.FirstPlayer + i, out var s)) Apply(s);
        }

        public void Input(Command input) { }

        public void Step(int tick)
        {
            if (_room == null) return;
            for (int i = 0; i < Rules.MaxCrew; i++) if (_room.TryRead(Rules.FirstPlayer + i, out var s)) Apply(s);
        }

        public void Apply(State s)
        {
            if (_room == null || s.Epoch != _context.Epoch || s.Kind != Kind.Player || !Rules.Player(s.Id)) return;
            if (!_people.TryGetValue(s.Id, out var p)) _people[s.Id] = p = new Person { Id = s.Id };
            if (p.Seen && s.Tick <= p.B.Tick) return;      // late packets never move anybody backwards
            bool active = (s.Flags & Rules.Active) != 0;
            if (!p.Seen || (s.Position - p.B.Position).sqrMagnitude > 36 || s.Parent != p.B.Parent) { p.A = p.B = s; } else { p.A = Mix(p, 1); p.B = s; }
            if (p.Seen && Rules.Rate > 0) _gap = Mathf.Lerp(_gap, Mathf.Clamp((s.Tick - p.A.Tick) / (float)Rules.Rate, .033f, .3f), .2f);
            p.Since = 0; p.Seen = true; int variant = Mathf.Clamp(s.Variant, 0, Crew.Length - 1);
            if (s.Id == _context.LocalId) { Local(variant, active, s); return; }
            if (!active) { Drop(p); return; }
            if (p.Variant != variant || !p.Go) Spawn(p, variant);
        }

        void Spawn(Person p, int variant)
        {
            Drop(p); var prefab = Resources.Load<GameObject>("Film/Peers/" + Crew[variant]); if (!prefab) return;
            p.Go = Instantiate(prefab, _context.World ? _context.World : transform); p.Go.name = "Player" + p.Id; p.Variant = variant; p.Peer = p.Go.GetComponent<CastPeer>(); p.Voice = p.Go.transform.Find("Voice"); p.Pose = null;
            p.Go.transform.SetPositionAndRotation(p.B.Position, Upright(p.B.Rotation)); p.Go.SetActive(true);
        }
        void Drop(Person p) { if (p.Go) Destroy(p.Go); p.Go = null; p.Peer = null; p.Voice = null; p.Variant = -1; }
        static Quaternion Upright(Quaternion q) => q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w < .5f ? Quaternion.identity : q.normalized;

        void Local(int variant, bool active, State s)
        {
            if (variant != _localVariant) { _localVariant = variant; if (Director && Director.FirstPersonArms) Director.FirstPersonArms.SetVariant(variant); }
            if (!_body) _body = FirstPersonBody.Create(transform, variant); else _body.SetVariant(variant);
            _body.Drive(active && (s.Flags & Rules.Down) == 0, (s.Flags & Rules.Seated) != 0, s.Position, Upright(s.Rotation), s.Velocity, (s.Flags & Rules.Crouched) != 0);
        }

        static State Mix(Person p, float extra)
        {
            float u = Mathf.Clamp(p.Since / .1f, 0, 1); var s = p.B; s.Position = Vector3.Lerp(p.A.Position, p.B.Position, u); s.Rotation = Quaternion.Slerp(Upright(p.A.Rotation), Upright(p.B.Rotation), u); return s;
        }

        void LateUpdate()
        {
            if (_room == null || FilmLink.Paused) return;
            float dt = Time.deltaTime;
            foreach (var p in _people.Values)
            {
                if (!p.Go || !p.Peer) continue;
                p.Since += dt; float u = Mathf.Min(p.Since / Mathf.Max(.033f, _gap), 1.25f); var t = p.Go.transform; var q = Quaternion.Slerp(Upright(p.A.Rotation), Upright(p.B.Rotation), Mathf.Min(u, 1));
                t.SetPositionAndRotation(Vector3.LerpUnclamped(p.A.Position, p.B.Position, u), q);
                uint f = p.B.Flags; bool seated = (f & Rules.Seated) != 0, crouch = (f & Rules.Crouched) != 0; var v = Quaternion.Inverse(q) * p.B.Velocity;
                p.Peer.SetPeerMotion(seated ? Vector3.zero : new Vector3(v.x, crouch ? 1 : 0, v.z)); p.Revive -= dt;
                string pose = (f & Rules.Down) != 0 ? "Down" : seated ? p.B.Slot == 0 ? "Steer" : p.B.Slot == 1 ? "RideFront" : "RideRear" : (f & Rules.Carrying) != 0 ? "CarryCase" : p.Revive > 0 ? "Revive" : p.B.Health > 0 && p.B.Health < 30 ? "Wounded" : "Idle";
                if (pose != p.Pose) { p.Peer.SetPeerPose(pose); p.Pose = pose; }
                if (seated && p.B.Slot == 0 && _room.TryRead(p.B.Parent, out var car)) p.Peer.SetPeerSteer(Mathf.Clamp(car.Velocity.sqrMagnitude > .2f ? Vector3.SignedAngle(Upright(car.Rotation) * Vector3.forward, car.Velocity, Vector3.up) / 25f : 0, -1, 1));
            }
        }

        public void Observe(Cue c)
        {
            if (_room == null || c.Epoch != _context.Epoch) return;
            if (c.Verb == Verb.Revive && _people.TryGetValue(c.Actor, out var r)) { r.Revive = 1.2f; return; }
            if (!_people.TryGetValue(c.Actor, out var p) || !p.Peer) { if (c.Verb == Verb.Fire || c.Verb == Verb.Noise) foreach (var q in _people.Values) if (q.Peer && !q.Peer.Busy && (q.Go.transform.position - c.Position).sqrMagnitude < 80 && q.B.Velocity.sqrMagnitude < .2f) q.Peer.SetPeerAction("Startle"); return; }
            switch (c.Verb)
            {
                case Verb.Enter: p.Peer.SetPeerAction((c.Option & 1) == 0 ? "EnterLeft" : "EnterRight"); break;
                case Verb.Exit: p.Peer.SetPeerAction((c.Option & 1) == 0 ? "ExitLeft" : "ExitRight"); break;
                case Verb.Use: case Verb.Interact: if (!p.Peer.Busy) p.Peer.SetPeerAction("OpenDoor"); break;
                case Verb.Call: if (c.Option == 2) p.Peer.SetPeerAction("Phone"); else if (c.Option is 0 or 3) p.Peer.SetPeerAction(""); break;
            }
        }

        public void Detach()
        {
            foreach (var p in _people.Values) Drop(p); _people.Clear(); if (_body) Destroy(_body.gameObject); _body = null; _localVariant = -1; _room = null;
            // Story stand-ins stay away until the stage changes, so leaving a room never flashes the single-player cast.
            if (Director) { Director.LeaveRoom(); if (Director.FirstPersonArms) Director.FirstPersonArms.SetVariant(0); }
        }
        void OnDestroy() { if (_room != null) Detach(); }

        /// <summary>For Online: where a player's voice comes from. Null for the local player and for anyone without a body.</summary>
        public Transform Voice(int id) => _people.TryGetValue(id, out var p) ? p.Voice : null;
        /// <summary>For Online: loudness envelope 0..1 that moves the mouth.</summary>
        public void Speech(int id, float envelope) { if (_people.TryGetValue(id, out var p) && p.Peer) p.Peer.SetPeerSpeech(envelope); }
        /// <summary>For Action and Director: HandSocketL, HandSocketR, HeadSocket, WatchSocketL of a remote player, to attach held tools.</summary>
        public Transform Socket(int id, string socket)
        {
            if (!_people.TryGetValue(id, out var p) || !p.Peer) return null; var k = p.Peer.Skeleton;
            return socket switch { "HandSocketL" => k.HandSocketL, "HandSocketR" => k.HandSocketR, "HeadSocket" => k.HeadSocket, "WatchSocketL" => k.WatchSocketL, _ => null };
        }
        public CastPeer Peer(int id) => _people.TryGetValue(id, out var p) ? p.Peer : null;
    }
}
