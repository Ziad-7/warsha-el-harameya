using System;
using UnityEngine;

namespace Harameya.Cast
{
    /// <summary>
    /// One articulated hand. Identity on a finger means straight, along the back of the hand; curls are added per joint.
    /// Crowd hands have only the first joint of each finger and receive one combined curl.
    /// </summary>
    [Serializable]
    public class CastHand
    {
        [Serializable]
        public class Finger
        {
            public Transform A, B, C;
            public Quaternion RestA = Quaternion.identity, RestB = Quaternion.identity, RestC = Quaternion.identity;
        }

        public bool Left;
        public Finger Thumb = new(), Index = new(), Middle = new(), Ring = new(), Pinky = new();
        public Transform IndexTip;
        [Tooltip("Direction in which the thumb closes towards the palm")] public float ThumbSign = 1f;

        struct Shape
        {
            public Vector3 I, M, R, P;   // knuckle, middle, end joint (degrees)
            public Vector4 T;            // opposition, base, middle, end (degrees)
            public Shape(Vector3 i, Vector3 m, Vector3 r, Vector3 p, Vector4 t) { I = i; M = m; R = r; P = p; T = t; }
            public static Shape Lerp(Shape a, Shape b, float u) => new(Vector3.Lerp(a.I, b.I, u), Vector3.Lerp(a.M, b.M, u),
                Vector3.Lerp(a.R, b.R, u), Vector3.Lerp(a.P, b.P, u), Vector4.Lerp(a.T, b.T, u));
        }

        static Vector3 V(float a, float b, float c) => new(a, b, c);
        static Shape All(float a, float b, float c, Vector4 t) => new(V(a, b, c), V(a + 3, b + 3, c), V(a + 5, b + 5, c), V(a + 7, b + 4, c), t);

        static Shape For(HandPoseType p) => p switch
        {
            HandPoseType.Fist or HandPoseType.KnockFist => All(78, 92, 50, new(34, 18, 34, 34)),
            HandPoseType.GripSteering => All(46, 64, 34, new(20, 10, 18, 16)),
            HandPoseType.HoldCase => All(62, 78, 38, new(30, 14, 24, 18)),
            HandPoseType.DoorLatch => All(26, 64, 34, new(10, 4, 10, 10)),
            HandPoseType.Pistol => new(V(24, 34, 16), V(62, 80, 42), V(66, 82, 42), V(68, 80, 40), new(18, 6, 12, 8)),
            HandPoseType.RifleSupport => All(36, 48, 26, new(14, 2, 10, 8)),
            HandPoseType.FlatGlassWipe or HandPoseType.OpenPalm => new(V(3, 6, 4), V(4, 7, 4), V(6, 9, 5), V(8, 12, 6), new(-6, -6, 2, 2)),
            HandPoseType.Cuffed => new(V(18, 30, 18), V(26, 36, 20), V(30, 40, 22), V(32, 42, 22), new(8, 4, 12, 10)),
            HandPoseType.Pointing or HandPoseType.PressButton => new(V(5, 6, 4), V(70, 88, 46), V(74, 90, 46), V(76, 86, 44), new(30, 14, 30, 24)),
            HandPoseType.WatchCheck => new(V(12, 20, 12), V(18, 26, 14), V(22, 30, 16), V(24, 32, 16), new(0, 2, 8, 6)),
            HandPoseType.TorchGrip => All(54, 72, 38, new(16, 2, 8, 4)),
            HandPoseType.RadioGrip => All(40, 58, 30, new(14, 2, 10, 14)),
            HandPoseType.BandageWrap => new(V(38, 46, 26), V(34, 42, 24), V(24, 32, 18), V(18, 28, 16), new(34, 10, 20, 16)),
            HandPoseType.CrowbarGrip => All(68, 84, 46, new(38, 16, 30, 24)),
            HandPoseType.HandsetCradle => new(V(24, 42, 24), V(30, 48, 28), V(36, 52, 30), V(40, 54, 30), new(4, -4, 8, 10)),
            HandPoseType.HandsetThumb => new(V(28, 48, 26), V(36, 54, 30), V(42, 56, 30), V(46, 58, 30), new(22, 2, 16, 22)),
            _ => new(V(15, 30, 17), V(22, 36, 19), V(27, 40, 21), V(30, 42, 21), new(6, 4, 10, 8)),
        };

        Shape _now;
        bool _has;

        public void Apply(HandPoseType pose) => Write(_now = For(pose));

        /// <summary>Close or open the fingers over time so a new grip never snaps.</summary>
        public void Approach(HandPoseType pose, float amount)
        {
            var to = For(pose);
            if (!_has) { _has = true; _now = to; }
            Write(_now = Shape.Lerp(_now, to, Mathf.Clamp01(amount)));
        }

        /// <summary>Extra travel for the thumb, for keys, switches and the handset.</summary>
        public void PressThumb(float amount)
        {
            var s = _now; s.T += new Vector4(6, 2, 10, 16) * Mathf.Clamp01(amount); Write(s);
        }

        void Write(Shape s)
        {
            float d = Left ? 1f : -1f;
            Curl(Index, s.I, d); Curl(Middle, s.M, d); Curl(Ring, s.R, d); Curl(Pinky, s.P, d);
            if (!Thumb.A) return;
            var oppose = Quaternion.AngleAxis(-d * s.T.x, Vector3.up);
            if (Thumb.B)
            {
                Thumb.A.localRotation = oppose * Thumb.RestA * Quaternion.Euler(0, 0, ThumbSign * s.T.y);
                Thumb.B.localRotation = Thumb.RestB * Quaternion.Euler(0, 0, ThumbSign * s.T.z);
                Thumb.C.localRotation = Thumb.RestC * Quaternion.Euler(0, 0, ThumbSign * s.T.w);
            }
            else Thumb.A.localRotation = oppose * Thumb.RestA * Quaternion.Euler(0, 0, ThumbSign * (s.T.y + s.T.z * .5f));
        }

        static void Curl(Finger f, Vector3 a, float d)
        {
            if (!f.A) return;
            if (f.B)
            {
                f.A.localRotation = f.RestA * Quaternion.Euler(0, 0, d * a.x);
                f.B.localRotation = f.RestB * Quaternion.Euler(0, 0, d * a.y);
                f.C.localRotation = f.RestC * Quaternion.Euler(0, 0, d * a.z);
            }
            else f.A.localRotation = f.RestA * Quaternion.Euler(0, 0, d * (a.x * .6f + a.y * .5f));
        }

        /// <summary>Spread pronation along the forearm so the wrist never looks wrung.</summary>
        public static void Twist(Transform hand, Transform twist)
        {
            if (!hand || !twist) return;
            var q = hand.localRotation;
            var t = new Quaternion(0, q.y, 0, q.w);
            float m = Mathf.Sqrt(t.y * t.y + t.w * t.w);
            if (m < 1e-4f) { twist.localRotation = Quaternion.identity; return; }
            t.y /= m; t.w /= m;
            if (t.w < 0) { t.y = -t.y; t.w = -t.w; }
            twist.localRotation = Quaternion.Slerp(Quaternion.identity, t, .55f);
            // A watch sits right behind the wrist: it rolls with the hand but does not bend with it.
            var watch = twist.Find("WatchSocketL");
            if (watch) watch.localRotation = Quaternion.Inverse(twist.localRotation) * Quaternion.Slerp(Quaternion.identity, t, .95f);
        }
    }

    /// <summary>Bind data written by ArtSource/Cast/build_cast.py. Lengths are metres in actor space.</summary>
    public class CastRigData
    {
        public string[] Names;
        public Vector3[] BindPos, Rest;
        public Quaternion[] BindRot;
        public float Scale, HeadBack;
        public int Find(string n) => Array.IndexOf(Names, n);
    }
}
