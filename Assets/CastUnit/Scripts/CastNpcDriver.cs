using UnityEngine;

namespace Harameya.Cast
{
    /// <summary>
    /// Procedural + Animator-parameter-driven controller for cloned GuardModel and CivilianModel NPCs.
    /// Reads Action's Animator parameters: Speed (float m/s), Alert (bool), Down (bool).
    /// Also applies deterministic per-clone visual variation (uniform/shirt tint, skin nuance, height)
    /// so streets and yards never look populated with identical copies.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class CastNpcDriver : MonoBehaviour
    {
        public bool IsGuard;
        public CastSkeleton Skeleton;
        public CastFacialPerformance Facial;
        public SkinnedMeshRenderer BodyRenderer;
        public SkinnedMeshRenderer HeadRenderer;

        private Animator _animator;
        private Vector3 _lastPos;
        private float _lastYaw;
        private float _animTime;
        private float _downBlend;
        private bool _initializedVariation;

        private static readonly int HashSpeed = Animator.StringToHash("Speed");
        private static readonly int HashAlert = Animator.StringToHash("Alert");
        private static readonly int HashDown = Animator.StringToHash("Down");

        private static int _spawnCounter;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            if (!Skeleton) Skeleton = GetComponentInChildren<CastSkeleton>(true);
            if (!Facial) Facial = GetComponentInChildren<CastFacialPerformance>(true);
        }

        private void OnEnable()
        {
            _lastPos = transform.position;
            _lastYaw = transform.eulerAngles.y;
            _animTime = (_spawnCounter * 0.73f) % 10f;
            _downBlend = 0f;

            if (!_initializedVariation)
            {
                _initializedVariation = true;
                ApplyCloneVariation(++_spawnCounter);
            }
        }

        private void ApplyCloneVariation(int seed)
        {
            // Subtle believable Egyptian 2006 build & clothing shade variation per clone
            float hVar = 0.96f + ((seed * 37) % 9) * 0.01f; // 0.96..1.04
            transform.localScale = Vector3.one * hVar;

            if (BodyRenderer)
            {
                var mpb = new MaterialPropertyBlock();
                BodyRenderer.GetPropertyBlock(mpb);
                Color tint;
                if (IsGuard)
                {
                    // Guard uniform shades: dark navy / slate / faded customs blue
                    Color[] guardTints =
                    {
                        new Color(1.00f, 1.00f, 1.00f, 1f),
                        new Color(0.88f, 0.92f, 0.98f, 1f),
                        new Color(0.95f, 0.94f, 0.90f, 1f),
                        new Color(0.82f, 0.86f, 0.92f, 1f),
                    };
                    tint = guardTints[seed % guardTints.Length];
                }
                else
                {
                    // 2006 Cairo waterfront civilian jacket/shirt palette (muted earthy/navy/ochre/rust/olive)
                    Color[] civTints =
                    {
                        new Color(1.00f, 0.96f, 0.88f, 1f),
                        new Color(0.74f, 0.82f, 0.96f, 1f),
                        new Color(1.05f, 0.82f, 0.68f, 1f),
                        new Color(0.82f, 0.88f, 0.76f, 1f),
                        new Color(0.90f, 0.84f, 0.78f, 1f),
                        new Color(0.70f, 0.72f, 0.76f, 1f),
                    };
                    tint = civTints[seed % civTints.Length];
                }
                mpb.SetColor("_BaseColor", tint);
                BodyRenderer.SetPropertyBlock(mpb);
            }

            if (HeadRenderer)
            {
                var mpb = new MaterialPropertyBlock();
                HeadRenderer.GetPropertyBlock(mpb);
                float warm = 0.90f + ((seed * 19) % 5) * 0.045f;
                mpb.SetColor("_BaseColor", new Color(warm, warm * 0.98f, warm * 0.95f, 1f));
                HeadRenderer.SetPropertyBlock(mpb);
            }
        }

        private void LateUpdate()
        {
            if (FilmLink.Paused || !Skeleton) return;

            float dt = Time.deltaTime;
            if (dt <= 0.00001f) return;

            float speed = 0f;
            bool alert = false;
            bool down = false;

            if (_animator && _animator.runtimeAnimatorController)
            {
                speed = _animator.GetFloat(HashSpeed);
                alert = _animator.GetBool(HashAlert);
                down = _animator.GetBool(HashDown);
            }

            // Velocity fallback if root was moved directly without updating Speed parameter
            Vector3 delta = transform.position - _lastPos;
            delta.y = 0f;
            float measuredSpeed = delta.magnitude / dt;
            if (speed < 0.05f && measuredSpeed > 0.1f) speed = measuredSpeed;

            float curYaw = transform.eulerAngles.y;
            float turnRate = Mathf.DeltaAngle(_lastYaw, curYaw) / dt;
            _lastPos = transform.position;
            _lastYaw = curYaw;

            _animTime += dt;

            if (down)
            {
                _downBlend = Mathf.MoveTowards(_downBlend, 1f, dt * 3.2f);
                Skeleton.ApplyDownPose(_downBlend);
                if (Facial) Facial.EvaluateAt(_animTime, FacialEmotion.Sadness, 0.7f, 0f, false, 1f);
                return;
            }

            _downBlend = Mathf.MoveTowards(_downBlend, 0f, dt * 4f);
            Skeleton.ApplyLocomotion(_animTime, speed, turnRate, crouch: false, alert: alert);

            // Guard alert weapon-ready / flashlight scan pose vs Civilian fleeing/looking
            if (IsGuard && alert)
            {
                Vector3 aimL = Skeleton.Chest.TransformPoint(new Vector3(-0.08f, 0.02f, 0.42f));
                Vector3 aimR = Skeleton.Chest.TransformPoint(new Vector3(0.11f, 0.00f, 0.36f));
                Vector3 poleL = Skeleton.Chest.TransformPoint(new Vector3(-0.34f, -0.22f, 0.04f));
                Vector3 poleR = Skeleton.Chest.TransformPoint(new Vector3(0.34f, -0.22f, 0.04f));
                Skeleton.SolveArmIK(true, aimL, poleL, null, 0.92f);
                Skeleton.SolveArmIK(false, aimR, poleR, null, 0.92f);
                Skeleton.SetHandPose(true, HandPoseType.RifleSupport);
                Skeleton.SetHandPose(false, HandPoseType.Pistol);
            }
            else if (!IsGuard && alert && speed > 1.5f)
            {
                // Fleeing civilian raises arms slightly in panic
                Skeleton.SetHandPose(true, HandPoseType.OpenPalm);
                Skeleton.SetHandPose(false, HandPoseType.OpenPalm);
            }

            // Alive idle head scanning (eyes lead head)
            float scanYaw = alert ? Mathf.Sin(_animTime * 2.1f) * 28f : Mathf.Sin(_animTime * 0.65f) * 18f;
            float scanPitch = alert ? -4f : Mathf.Sin(_animTime * 0.42f) * 5f;
            Skeleton.ApplyHeadLook(scanYaw, scanPitch);

            if (Facial)
            {
                var emo = IsGuard
                    ? (alert ? FacialEmotion.Anger : FacialEmotion.Suspicion)
                    : (alert ? FacialEmotion.Fear : FacialEmotion.Neutral);
                Facial.EvaluateAt(_animTime, emo, alert ? 0.95f : 0.45f, (IsGuard && alert) ? 0.35f : 0f, IsGuard && alert);
            }
        }
    }
}

