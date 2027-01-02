using System;
using UnityEngine;

namespace Harameya.Cast
{
    public enum Persona { Plain, Dispatcher, Mechanic, Reporter, Vendor, Driver, Resident }

    /// <summary>
    /// Stand-alone visual for any person: the seven peers in Film/Peers and the story people in Film/People.
    /// Foot pivot, +Z forward, metres. Driven only through the optional SendMessage calls below or the same methods from code; no camera,
    /// audio, input, AI, colliders, statics or FilmLink use, so any number can exist next to the unique story actors.
    /// </summary>
    [DisallowMultipleComponent]
    public class CastPeer : MonoBehaviour
    {
        public CastSkeleton Skeleton;
        public CastFacialPerformance Facial;
        public Transform Voice;
        public float Seed;
        public Persona Role;
        [Tooltip("Small habits while standing and not told to do anything")] public bool Habits;

        Vector3 _motion, _smooth;
        string _pose = "Idle";
        CastMotion.Move _action; bool _acting;
        float _speech, _mouth, _clock, _yaw, _turn, _time, _steer, _steerNow, _line = -1, _habitAt = 6;
        Vector3? _look; float _lookYaw, _lookPitch, _emotionWeight = .7f; FacialEmotion _emotion = FacialEmotion.Neutral; bool _emotionSet;
        CastMotion.Move _now; float _blend = 1, _blendLength = .25f; readonly CastMotion.Pose _from = new(); readonly CastMotion.Pivot _pivot = new(); CastLips _lips; bool _posed;

        /// <summary>World wrist targets, for a door, a wheel, a window or another person's hand. Null releases the arm.</summary>
        [NonSerialized] public Vector3? ReachL, ReachR;
        public CastMotion.Move Current => _now;
        public bool Busy => _acting;

        /// <summary>x: lateral m/s, y: crouch 0..1, z: forward m/s. Local to this transform.</summary>
        public void SetPeerMotion(Vector3 motion) => _motion = new Vector3(Mathf.Clamp(motion.x, -7, 7), Mathf.Clamp01(motion.y), Mathf.Clamp(motion.z, -7, 7));
        /// <summary>Idle, Carry, Seated, Wounded or Down, and any looping CastMotion name. Anything else counts as Idle.</summary>
        public void SetPeerPose(string pose) => _pose = pose ?? "Idle";
        /// <summary>Plays a CastMotion by name. Loops run until replaced or cleared with an empty name; one-shots end by themselves.</summary>
        public void SetPeerAction(string action)
        {
            if (string.IsNullOrEmpty(action) || !CastMotion.TryParse(action, out var m)) { _acting = false; return; }
            _action = m; _acting = true; _time = 0; _habitAt = _clock + 8; if (_now == m && _posed) Begin(m);
        }
        /// <summary>Normalised loudness envelope, 0..1.</summary>
        public void SetPeerSpeech(float envelope) => _speech = float.IsNaN(envelope) ? 0 : Mathf.Clamp01(envelope);
        /// <summary>A caption to mouth when there is no recording. Empty stops.</summary>
        public void SetPeerLine(string caption) => Say(caption, 0);
        public void Say(string caption, float seconds) { if (string.IsNullOrEmpty(caption)) { _line = -1; return; } (_lips ??= new CastLips()).Load(caption, seconds); _line = 0; }
        public bool Speaking => _line >= 0 && _lips != null && _line < _lips.Length;
        /// <summary>World point to look at with eyes, head and chest. SetPeerLookAway releases it.</summary>
        public void SetPeerLook(Vector3 world) => _look = world;
        public void SetPeerLookAway() => _look = null;
        /// <summary>FacialEmotion name; empty returns to the pose's own expression.</summary>
        public void SetPeerEmotion(string emotion) => _emotionSet = Enum.TryParse(emotion ?? "", true, out _emotion);
        public void SetPeerEmotionWeight(float w) => _emotionWeight = Mathf.Clamp01(w);
        /// <summary>-1..1, only used by the Steer pose.</summary>
        public void SetPeerSteer(float steer) => _steer = Mathf.Clamp(steer, -1, 1);
        public void SetPeerSmile(float amount) { if (Facial) Facial.Smile = Mathf.Clamp01(amount) * 100; }
        public void SetPeerBrow(float amount) { if (Facial) Facial.Brow = Mathf.Clamp(amount, -1, 1) * 80; }
        public void SetPeerJaw(float amount) { if (Facial) Facial.Jaw = Mathf.Clamp01(amount) * 60; }

        [HideInInspector] public Vector3 Mouth;
        void OnEnable() { _yaw = transform.eulerAngles.y; _clock = Seed * 11; _smooth = _motion; _posed = false; _habitAt = _clock + 3 + Seed * 2; Pose(0); }
        void LateUpdate() => Pose(Time.deltaTime);

        void Begin(CastMotion.Move m)
        {
            if (_posed) { _from.Save(Skeleton); _blend = 0; }
            _blendLength = m == CastMotion.Move.Down ? .18f : _now == CastMotion.Move.Down ? .65f : m == CastMotion.Move.Startle ? .08f : CastMotion.IsSeated(m) != CastMotion.IsSeated(_now) ? .32f : .24f; _now = m; _time = 0;
        }

        static readonly CastMotion.Move[][] HabitsOf =
        {
            new[] { CastMotion.Move.HandOnHip, CastMotion.Move.ArmsCrossed },
            new[] { CastMotion.Move.ArmsCrossed, CastMotion.Move.Listen, CastMotion.Move.Notes },
            new[] { CastMotion.Move.WipeHands, CastMotion.Move.HandOnHip, CastMotion.Move.LeanRight },
            new[] { CastMotion.Move.Notes, CastMotion.Move.Listen, CastMotion.Move.Phone },
            new[] { CastMotion.Move.HandOnHip, CastMotion.Move.Beckon, CastMotion.Move.Explain },
            new[] { CastMotion.Move.LeanLeft, CastMotion.Move.ArmsCrossed, CastMotion.Move.Wave },
            new[] { CastMotion.Move.HandOnHip, CastMotion.Move.ArmsCrossed, CastMotion.Move.Phone }
        };

        public void Pose(float dt)
        {
            if (!Skeleton) return;
            _clock += dt; _time += dt;
            float k = dt > 0 ? 1 - Mathf.Exp(-dt * 11) : 1; _smooth = Vector3.Lerp(_smooth, _motion, k); _steerNow = Mathf.Lerp(_steerNow, _steer, dt > 0 ? 1 - Mathf.Exp(-dt * 9) : 1);
            float yaw = transform.eulerAngles.y;
            if (dt > 1e-5f) _turn = Mathf.Lerp(_turn, Mathf.Clamp(Mathf.DeltaAngle(_yaw, yaw) / dt, -260, 260), k);
            _yaw = yaw; float speed = new Vector2(_smooth.x, _smooth.z).magnitude;

            var want = _acting ? _action : CastMotion.TryParse(_pose, out var p) ? p : CastMotion.Move.Locomotion;
            if (!_acting && want == CastMotion.Move.Locomotion && Habits && speed < .1f)
            {
                // Eight seconds of a habit, then a while of simply standing.
                float since = _clock - _habitAt; if (since > 8) _habitAt = _clock + 5 + Mathf.Repeat(Seed * 7.7f + _clock, 5); else if (since > 0) { var h = HabitsOf[(int)Role]; want = h[Mathf.Abs(Mathf.FloorToInt(_habitAt * 1.7f)) % h.Length]; }
            }
            if (!_posed) { _now = want; _time = 0; _blend = 1; }
            else if (want != _now) Begin(want);

            var f = new CastMotion.Frame { Time = _time, Clock = _clock, Seed = Seed, Side = _smooth.x, Forward = _smooth.z, Crouch = _smooth.y, Turn = _turn, Steer = _steerNow, ReachL = ReachL, ReachR = ReachR, Aim = _look };
            var s = Skeleton; CastMotion.Apply(s, _now, f);
            if (_now == CastMotion.Move.Locomotion)
            {
                float nod = _mouth * (Mathf.Sin(_clock * 5.3f + Seed) * 2.2f + Mathf.Sin(_clock * 2.1f) * 2.5f);
                s.ApplyHeadLook(Mathf.Clamp(_turn * .10f, -24, 24) + Mathf.Sin(_clock * .47f + Seed * 3) * 7, nod + Mathf.Sin(_clock * .33f + Seed) * 2, 0);
            }
            // Eyes, then head, then a little chest. Beyond the neck's comfort the person simply does not follow.
            float ey = 0, ep = 0;
            if (_look is { } target && _now != CastMotion.Move.Down)
            {
                var local = transform.InverseTransformPoint(target) - transform.InverseTransformPoint(s.EyesAnchor.position); float ty = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, tp = -Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg; if (Mathf.Abs(ty) > 105) { ty = 0; tp = 0; }
                float r = dt > 0 ? 1 - Mathf.Exp(-dt * 6) : 1; _lookYaw = Mathf.Lerp(_lookYaw, Mathf.Clamp(ty, -68, 68), r); _lookPitch = Mathf.Lerp(_lookPitch, Mathf.Clamp(tp, -30, 34), r); s.ApplyHeadLook(_lookYaw * .82f, _lookPitch * .8f, 0, .10f); ey = ty - _lookYaw * .82f; ep = tp - _lookPitch * .8f;
            }
            else { _lookYaw = Mathf.Lerp(_lookYaw, 0, k); _lookPitch = Mathf.Lerp(_lookPitch, 0, k); }
            if (_blend < 1) { _blend = Mathf.Min(1, _blend + dt / _blendLength); _from.BlendFrom(s, Mathf.SmoothStep(0, 1, _blend)); }
            _pivot.Apply(s, speed < .12f && CastMotion.UpperBody(_now) && _smooth.y < .2f && _blend >= 1, dt); _posed = true;

            float length = CastMotion.Length(_now);
            if (_acting && length > 0 && _time >= length)
            {
                _acting = false;
                if (_now is CastMotion.Move.EnterLeft or CastMotion.Move.EnterRight or CastMotion.Move.SitDown) _pose = "Seated"; else if (_now is CastMotion.Move.ExitLeft or CastMotion.Move.ExitRight or CastMotion.Move.GetUp) _pose = "Idle";
            }

            _mouth = Mathf.Lerp(_mouth, _speech, dt > 0 ? 1 - Mathf.Exp(-dt * 24) : 1); if (_line >= 0) { _line += dt; if (_lips == null || _line > _lips.Length) _line = -1; }
            if (Voice) Voice.position = s.HeadSocket.TransformPoint(Mouth);
            if (!Facial) return;
            bool down = _now == CastMotion.Move.Down, hurt = _now == CastMotion.Move.Wounded; Facial.Lips = _line >= 0 ? _lips : null; Facial.LipsAt = _line; Facial.EyeYaw = ey; Facial.EyePitch = ep;
            Facial.EvaluateAt(_clock, _emotionSet ? _emotion : down ? FacialEmotion.Sadness : hurt ? FacialEmotion.Fear : _now == CastMotion.Move.Startle ? FacialEmotion.Surprise : _now == CastMotion.Move.Secret ? FacialEmotion.Suspicion : FacialEmotion.Neutral, _emotionWeight, _line >= 0 ? 0 : _mouth * 1.25f, false, down && _time > .4f ? 1 : 0);
        }
    }
}
