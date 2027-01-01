using UnityEngine;

namespace Harameya.Cast
{
    /// <summary>
    /// Stand-alone visual for one of the seven, used by any module that needs a second copy of a person.
    /// Foot pivot, +Z forward, metres. Listens only for optional SendMessage calls; no camera, audio, input, AI,
    /// colliders, statics or FilmLink use, so any number can exist next to the unique story actors.
    /// </summary>
    [DisallowMultipleComponent]
    public class CastPeer : MonoBehaviour
    {
        public CastSkeleton Skeleton;
        public CastFacialPerformance Facial;
        public Transform Voice;
        public float Seed;

        Vector3 _motion, _smooth;
        string _pose = "Idle";
        float _speech, _mouth, _clock, _yaw, _turn, _carry, _hurt, _down, _sit;

        /// <summary>x: lateral m/s, y: crouch 0..1, z: forward m/s. Local to this transform.</summary>
        public void SetPeerMotion(Vector3 motion) => _motion = new Vector3(Mathf.Clamp(motion.x, -7, 7), Mathf.Clamp01(motion.y), Mathf.Clamp(motion.z, -7, 7));
        /// <summary>Idle, Carry, Seated, Wounded or Down. Anything else counts as Idle.</summary>
        public void SetPeerPose(string pose) => _pose = pose ?? "Idle";
        /// <summary>Normalised loudness envelope, 0..1.</summary>
        public void SetPeerSpeech(float envelope) => _speech = float.IsNaN(envelope) ? 0 : Mathf.Clamp01(envelope);

        [HideInInspector] public Vector3 Mouth;
        void OnEnable() { _yaw = transform.eulerAngles.y; _clock = Seed * 11; _smooth = _motion; Pose(0); }
        void LateUpdate() => Pose(Time.deltaTime);

        public void Pose(float dt)
        {
            if (!Skeleton) return;
            _clock += dt;
            float k = dt > 0 ? 1 - Mathf.Exp(-dt * 11) : 1;
            _smooth = Vector3.Lerp(_smooth, _motion, k);
            float yaw = transform.eulerAngles.y;
            if (dt > 1e-5f) _turn = Mathf.Lerp(_turn, Mathf.Clamp(Mathf.DeltaAngle(_yaw, yaw) / dt, -260, 260), k);
            _yaw = yaw;
            void Ease(ref float v, string n, float rate) => v = dt > 0 ? Mathf.MoveTowards(v, _pose == n ? 1 : 0, dt * rate) : _pose == n ? 1 : 0;
            Ease(ref _carry, "Carry", 4); Ease(ref _hurt, "Wounded", 3); Ease(ref _down, "Down", 2.2f); Ease(ref _sit, "Seated", 5);
            _mouth = Mathf.Lerp(_mouth, _speech, dt > 0 ? 1 - Mathf.Exp(-dt * 24) : 1);

            var s = Skeleton;
            if (_down > .01f) s.ApplyDownPose(_down);
            else if (_sit > .5f)
            {
                s.ApplySeatedPose(-5 + Mathf.Sin(_clock * .6f) * 1.2f, 0);
                // Foot pivot stays on the floor: hip joints end up 59 cm high, which suits a seat of about 45 cm.
                s.Hips.localPosition = new Vector3(0, .592f * s.Scale, 0);
                s.ApplyBreathing(_clock, .27f, 1);
            }
            else
            {
                s.ApplyGait(_clock, _smooth.x, _smooth.z, _turn, Mathf.Max(_smooth.y, _hurt * .18f), false);
                var c = s.Chest;
                if (_carry > .01f)
                {
                    s.SolveArmIK(true, c.TransformPoint(new Vector3(-.17f, -.17f, .31f)), c.TransformPoint(new Vector3(-.42f, -.34f, -.02f)), c.rotation * Quaternion.Euler(-78, 22, 30), _carry);
                    s.SolveArmIK(false, c.TransformPoint(new Vector3(.17f, -.17f, .31f)), c.TransformPoint(new Vector3(.42f, -.34f, -.02f)), c.rotation * Quaternion.Euler(-78, -22, -30), _carry);
                    s.SetHandPose(true, HandPoseType.HoldCase); s.SetHandPose(false, HandPoseType.HoldCase);
                }
                if (_hurt > .01f)
                {
                    s.Spine.localRotation *= Quaternion.Euler(13 * _hurt, 0, 7 * _hurt); s.Chest.localRotation *= Quaternion.Euler(8 * _hurt, 6 * _hurt, 4 * _hurt);
                    s.SolveArmIK(true, s.Spine.TransformPoint(new Vector3(.03f, .07f, .165f) * s.Scale), c.TransformPoint(new Vector3(-.44f, -.30f, .05f)), s.Spine.rotation * Quaternion.Euler(-62, 62, 34), _hurt);
                    s.SetHandPose(true, HandPoseType.Relaxed);
                }
            }
            if (_down < .2f)
            {
                float nod = _mouth * (Mathf.Sin(_clock * 5.3f + Seed) * 2.2f + Mathf.Sin(_clock * 2.1f) * 2.5f);
                s.ApplyHeadLook(Mathf.Clamp(_turn * .10f, -24, 24) + Mathf.Sin(_clock * .47f + Seed * 3) * 7, nod + Mathf.Sin(_clock * .33f + Seed) * 2, 0);
            }
            if (Voice) Voice.position = s.HeadSocket.TransformPoint(Mouth);
            if (Facial)
                Facial.EvaluateAt(_clock, _down > .5f ? FacialEmotion.Sadness : _hurt > .5f ? FacialEmotion.Fear : FacialEmotion.Neutral,
                    .7f, _mouth * 1.25f, false, _down > .6f ? 1 : 0);
        }
    }
}
