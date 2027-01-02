using UnityEngine;

namespace Harameya.Cast
{
    public enum CivilianArchetype
    {
        MillWorker = 0,
        MarketVendor = 1,
        Commuter = 2,
        MicrobusDriver = 3,
        DockLoader = 4,
        ElderResident = 5,
        // Phase 4: eight more passers-by, every second one a woman
        Student = 6, Shopper = 7, StudentM = 8, Nurse = 9, Baker = 10, Clerk = 11, Fisherman = 12, Grandmother = 13
    }

    /// <summary>
    /// Procedural + Animator-parameter-driven controller for cloned GuardModel and CivilianModel NPCs.
    /// - Preserves exact binding contract: Animator parameters Speed (float), Alert (bool), Down (bool).
    /// - Swaps among 6+ modular 2006 Egyptian civilian body + head mesh variants on enable so
    ///   El Marsa streets, markets, docks, and yards have genuine variety without per-clone mesh allocation.
    /// - Adds archetype-specific idle & walk behaviors (waiting, watch glance, vendor call posture,
    ///   carrying light goods, elder slow stride, glancing toward Noise, withdrawing on Alert).
    /// - Applies bounded distance LOD throttling (> 48 m throttles facial/secondary ticks; close-ups <= 25 m
    ///   always run at full frame rate and never freeze).
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class CastNpcDriver : MonoBehaviour
    {
        public bool IsGuard;
        public CastSkeleton Skeleton;
        public CastFacialPerformance Facial;
        public SkinnedMeshRenderer BodyRenderer;
        public SkinnedMeshRenderer HeadRenderer;

        [Header("Modular Shared Mesh Variants (Pre-baked, zero runtime allocation)")]
        public Mesh[] BodyVariants;
        public Mesh[] HeadVariants;
        [Tooltip("Joint offsets that belong to each body variant")] public CastSkeleton.Fit[] Fits;

        public CivilianArchetype Archetype { get; private set; }
        public int VariantIndex { get; private set; }

        private Animator _animator;
        private Vector3 _lastPos;
        private float _lastYaw;
        private float _animTime;
        private float _downBlend;
        private float _cadenceScale = 1.0f;
        private bool _initializedVariation;
        private int _lodTickCounter;

        // Noise glance state
        private Vector3 _noiseTarget;
        private float _noiseGlanceTimer;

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
            _noiseGlanceTimer = 0f;

            FilmLink.Signal -= HandleSignal;
            FilmLink.Signal += HandleSignal;

            if (!_initializedVariation)
            {
                _initializedVariation = true;
                ApplyCloneVariation(++_spawnCounter);
            }
        }

        private void OnDisable()
        {
            FilmLink.Signal -= HandleSignal;
        }

        private void HandleSignal(string key, Vector3 worldPos)
        {
            if (key == "Noise" || key == "Shot")
            {
                float sqDist = (worldPos - transform.position).sqrMagnitude;
                if (sqDist < 42f * 42f)
                {
                    _noiseTarget = worldPos;
                    _noiseGlanceTimer = key == "Shot" ? 3.2f : 2.2f;
                }
            }
        }

        /// <summary>
        /// Explicitly assign a deterministic variant/archetype (also used by verification sheets).
        /// </summary>
        public void ApplyCloneVariation(int seed)
        {
            int idx = Mathf.Abs(seed);
            VariantIndex = idx;

            if (!IsGuard)
            {
                int kinds = BodyVariants != null && BodyVariants.Length > 0 ? BodyVariants.Length : 6;
                // Step through the list so any six neighbours contain men and women, old and young.
                idx = (idx * 5) % kinds; Archetype = (CivilianArchetype)idx;
                if (Skeleton && Fits != null && idx < Fits.Length) Skeleton.Wear(Fits[idx]);
                if (BodyRenderer && BodyVariants != null && BodyVariants.Length > 0)
                    BodyRenderer.sharedMesh = BodyVariants[idx % BodyVariants.Length];
                if (HeadRenderer && HeadVariants != null && HeadVariants.Length > 0)
                    HeadRenderer.sharedMesh = HeadVariants[idx % HeadVariants.Length];
            }
            else
            {
                if (HeadRenderer && HeadVariants != null && HeadVariants.Length > 0)
                    HeadRenderer.sharedMesh = HeadVariants[idx % HeadVariants.Length];
            }

            // Height & cadence individuality per archetype
            float hVar = 0.965f + ((VariantIndex * 37) % 8) * 0.01f; // 0.965..1.035
            if (!IsGuard && Archetype == CivilianArchetype.ElderResident)
            {
                hVar = 0.955f;
                _cadenceScale = 0.84f;
            }
            else if (!IsGuard && Archetype == CivilianArchetype.DockLoader)
            {
                hVar = 1.03f;
                _cadenceScale = 0.94f;
            }
            else if (!IsGuard && Archetype == CivilianArchetype.Commuter)
            {
                _cadenceScale = 1.08f;
            }
            else
            {
                _cadenceScale = 0.94f + ((VariantIndex * 17) % 5) * 0.03f;
            }
            transform.localScale = Vector3.one * hVar;
            if (Skeleton)
            {
                // Posture belongs to the person: nobody in a queue leans, slouches or steps in time with his neighbour.
                float H(float k) { k = Mathf.Sin((VariantIndex + 1) * k) * 43758.55f; return k - Mathf.Floor(k); }
                Skeleton.Rhythm = H(12.99f) * 3f;
                Skeleton.Lean = H(78.23f) * 2f - 1f;
                Skeleton.Slouch = IsGuard ? -.2f - H(39.4f) * .4f : Archetype is CivilianArchetype.ElderResident or CivilianArchetype.Grandmother ? .9f : H(39.4f) * 1.1f - .25f;
                Skeleton.ArmsOut = Archetype == CivilianArchetype.DockLoader && !IsGuard ? .9f : H(27.1f) * .6f;
            }

            if (BodyRenderer)
            {
                var mpb = new MaterialPropertyBlock();
                BodyRenderer.GetPropertyBlock(mpb);
                Color tint;
                if (IsGuard)
                {
                    Color[] guardTints =
                    {
                        new Color(1.00f, 1.00f, 1.00f, 1f),
                        new Color(0.90f, 0.93f, 0.98f, 1f),
                        new Color(0.96f, 0.95f, 0.92f, 1f),
                        new Color(0.86f, 0.90f, 0.94f, 1f),
                    };
                    tint = guardTints[idx % guardTints.Length];
                }
                else
                {
                    // Subtle secondary variation on top of the 6 distinct modular wardrobe meshes
                    Color[] civTints =
                    {
                        new Color(1.00f, 0.99f, 0.97f, 1f),
                        new Color(0.96f, 0.97f, 1.00f, 1f),
                        new Color(1.02f, 0.96f, 0.92f, 1f),
                        new Color(0.94f, 0.98f, 0.94f, 1f),
                        new Color(0.98f, 0.95f, 0.90f, 1f),
                        new Color(0.92f, 0.93f, 0.96f, 1f),
                    };
                    tint = civTints[(VariantIndex / 6) % civTints.Length];
                }
                mpb.SetColor("_BaseColor", tint);
                BodyRenderer.SetPropertyBlock(mpb);
            }

            if (HeadRenderer)
            {
                var mpb = new MaterialPropertyBlock();
                HeadRenderer.GetPropertyBlock(mpb);
                float warm = 0.92f + ((VariantIndex * 19) % 5) * 0.038f;
                mpb.SetColor("_BaseColor", new Color(warm, warm * 0.985f, warm * 0.96f, 1f));
                HeadRenderer.SetPropertyBlock(mpb);
            }
        }

        private void LateUpdate()
        {
            if (FilmLink.Paused || !Skeleton) return;

            float dt = Time.deltaTime;
            if (dt <= 0.00001f) return;

            // Distance-based LOD throttling (never freezes close-ups <= 25 m!)
            float camDistSq = 0f;
            if (FilmLink.View)
                camDistSq = (FilmLink.View.transform.position - transform.position).sqrMagnitude;

            _lodTickCounter++;
            bool distantLod = camDistSq > 48f * 48f;
            if (distantLod && (_lodTickCounter & 3) != 0)
            {
                _animTime += dt;
                return;
            }
            bool skipFacial = camDistSq > 26f * 26f;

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
            if (_noiseGlanceTimer > 0f) _noiseGlanceTimer = Mathf.Max(0f, _noiseGlanceTimer - dt);

            if (down)
            {
                _downBlend = Mathf.MoveTowards(_downBlend, 1f, dt * 3.2f);
                Skeleton.ApplyDownPose(_downBlend);
                if (Facial && !skipFacial) Facial.EvaluateAt(_animTime, FacialEmotion.Sadness, 0.7f, 0f, false, 1f);
                return;
            }

            _downBlend = Mathf.MoveTowards(_downBlend, 0f, dt * 4f);
            Skeleton.ApplyLocomotion(_animTime, speed, turnRate, crouch: false, alert: alert, cadenceScale: _cadenceScale);

            if (IsGuard)
            {
                ApplyGuardBehavior(speed, alert);
            }
            else
            {
                ApplyCivilianBehavior(speed, alert);
            }

            // Head gaze: react to Noise/Shot first, else natural scanning
            float scanYaw;
            float scanPitch;
            if (_noiseGlanceTimer > 0f)
            {
                Vector3 localNoise = transform.InverseTransformPoint(_noiseTarget);
                float angleToNoise = Mathf.Atan2(localNoise.x, Mathf.Max(0.2f, localNoise.z)) * Mathf.Rad2Deg;
                scanYaw = Mathf.Clamp(angleToNoise, -64f, 64f);
                scanPitch = -3f;
            }
            else
            {
                scanYaw = alert ? Mathf.Sin(_animTime * 2.1f) * 28f : Mathf.Sin(_animTime * 0.58f) * 18f;
                scanPitch = alert ? -4f : Mathf.Sin(_animTime * 0.38f) * 4.5f;
            }
            Skeleton.ApplyHeadLook(scanYaw, scanPitch);

            if (Facial && !skipFacial)
            {
                var emo = IsGuard
                    ? (alert ? FacialEmotion.Anger : FacialEmotion.Suspicion)
                    : (alert ? FacialEmotion.Fear : (_noiseGlanceTimer > 0f ? FacialEmotion.Surprise : FacialEmotion.Neutral));
                Facial.EvaluateAt(_animTime, emo, alert ? 0.90f : 0.42f, (IsGuard && alert) ? 0.30f : 0f, IsGuard && alert);
            }
        }

        // Action puts the weapon in HandSocketR under this name and shows it when the officer draws.
        private Transform _firearm;
        private bool Drawn()
        {
            if (!_firearm && Skeleton.HandSocketR) _firearm = Skeleton.HandSocketR.Find("Firearm");
            return _firearm && _firearm.gameObject.activeSelf;
        }

        private void ApplyGuardBehavior(float speed, bool alert)
        {
            if (alert && Drawn())
            {
                // Two hands on a service pistol, level with the eyes' lower edge. The hand runs along -Y, the thumb along +Z.
                Vector3 f = transform.forward, u = Vector3.up, r = transform.right, c = Skeleton.Chest.position;
                float s = transform.lossyScale.y;
                Vector3 grip = c + (f * .44f + u * .17f + r * .045f) * s;
                Skeleton.SolveArmIK(false, grip, c + (r * .42f - u * .25f) * s, Quaternion.LookRotation(u, -f), .96f);
                Skeleton.SolveArmIK(true, grip + (f * .015f - u * .035f - r * .060f) * s, c + (-r * .42f - u * .25f) * s, Quaternion.LookRotation(u * .92f + r * .30f, -f * .88f - r * .50f), .94f);
                Skeleton.SetHandPose(true, HandPoseType.Pistol);
                Skeleton.SetHandPose(false, HandPoseType.Pistol);
            }
            else if (alert)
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
            else if (speed < 0.2f)
            {
                // Patrol sentry resting one hand on utility belt
                Vector3 beltR = Skeleton.Hips.TransformPoint(new Vector3(0.17f, 0.04f, 0.08f));
                Vector3 poleR = Skeleton.Chest.TransformPoint(new Vector3(0.34f, -0.18f, -0.06f));
                Skeleton.SolveArmIK(false, beltR, poleR, null, 0.72f);
                Skeleton.SetHandPose(false, HandPoseType.Relaxed);
            }
        }

        private void ApplyCivilianBehavior(float speed, bool alert)
        {
            if (alert)
            {
                // Cower / shield posture when danger breaks out
                if (speed > 1.3f)
                {
                    Skeleton.SetHandPose(true, HandPoseType.OpenPalm);
                    Skeleton.SetHandPose(false, HandPoseType.OpenPalm);
                }
                else
                {
                    Vector3 guardL = Skeleton.Chest.TransformPoint(new Vector3(-0.14f, 0.14f, 0.28f));
                    Vector3 guardR = Skeleton.Chest.TransformPoint(new Vector3(0.14f, 0.12f, 0.28f));
                    Skeleton.SolveArmIK(true, guardL, Skeleton.Chest.TransformPoint(new Vector3(-0.34f, -0.14f, 0.04f)), null, 0.85f);
                    Skeleton.SolveArmIK(false, guardR, Skeleton.Chest.TransformPoint(new Vector3(0.34f, -0.14f, 0.04f)), null, 0.85f);
                    Skeleton.SetHandPose(true, HandPoseType.OpenPalm);
                    Skeleton.SetHandPose(false, HandPoseType.OpenPalm);
                }
                return;
            }

            // Archetype-specific authentic 2006 Egyptian street behavior
            switch (Archetype)
            {
                case CivilianArchetype.Commuter:
                    if (speed < 0.25f)
                    {
                        // Periodic wristwatch check while waiting for microbus/ferry
                        float check = Mathf.Clamp01(Mathf.Sin(_animTime * 0.45f) * 2.2f - 1.1f);
                        if (check > 0.05f)
                        {
                            Vector3 watchL = Skeleton.Chest.TransformPoint(new Vector3(-0.06f, 0.04f, 0.30f));
                            Skeleton.SolveArmIK(true, watchL, Skeleton.Chest.TransformPoint(new Vector3(-0.32f, -0.22f, 0.06f)), null, check * 0.9f);
                            Skeleton.SetHandPose(true, HandPoseType.WatchCheck);
                        }
                    }
                    break;

                case CivilianArchetype.DockLoader:
                    // Heavy shoulders / carrying light crate posture on right shoulder or two-hand carry
                    if (speed > 0.2f)
                    {
                        Vector3 carryL = Skeleton.Chest.TransformPoint(new Vector3(-0.16f, -0.10f, 0.32f));
                        Vector3 carryR = Skeleton.Chest.TransformPoint(new Vector3(0.16f, -0.10f, 0.32f));
                        Skeleton.SolveArmIK(true, carryL, Skeleton.Chest.TransformPoint(new Vector3(-0.34f, -0.24f, 0.02f)), null, 0.78f);
                        Skeleton.SolveArmIK(false, carryR, Skeleton.Chest.TransformPoint(new Vector3(0.34f, -0.24f, 0.02f)), null, 0.78f);
                        Skeleton.SetHandPose(true, HandPoseType.HoldCase);
                        Skeleton.SetHandPose(false, HandPoseType.HoldCase);
                    }
                    break;

                case CivilianArchetype.MarketVendor:
                    if (speed < 0.25f)
                    {
                        // Expressive merchant hand gesture while tending stall
                        float wave = Mathf.Sin(_animTime * 1.4f) * 0.06f;
                        Vector3 vendR = Skeleton.Chest.TransformPoint(new Vector3(0.18f, -0.02f + wave, 0.30f));
                        Skeleton.SolveArmIK(false, vendR, Skeleton.Chest.TransformPoint(new Vector3(0.36f, -0.20f, 0.02f)), null, 0.75f);
                        Skeleton.SetHandPose(false, HandPoseType.OpenPalm);
                    }
                    break;

                case CivilianArchetype.Nurse: case CivilianArchetype.Shopper:
                    // Shopping or a folded coat over one forearm
                    Skeleton.SolveArmIK(true, Skeleton.Chest.TransformPoint(new Vector3(-0.10f, -0.17f, 0.25f)), Skeleton.Chest.TransformPoint(new Vector3(-0.36f, -0.30f, 0.0f)), null, 0.85f);
                    Skeleton.SetHandPose(true, HandPoseType.Cuffed);
                    break;

                case CivilianArchetype.Student: case CivilianArchetype.StudentM: case CivilianArchetype.Clerk:
                    if (speed < 0.25f)
                    {
                        // On the phone for a while, then not
                        float call = Mathf.Clamp01(Mathf.Sin(_animTime * 0.21f + VariantIndex) * 3f - 1f);
                        if (call > 0.02f)
                        {
                            var h = Skeleton.Head; float s = Skeleton.Scale;
                            Skeleton.SolveArmIK(false, h.TransformPoint(new Vector3(.118f, -.030f, .066f) * s), Skeleton.Chest.TransformPoint(new Vector3(.36f, -.30f, .22f)), CastSkeleton.Aim(h.TransformDirection(new Vector3(-.10f, .86f, -.36f)), h.TransformDirection(new Vector3(-.30f, .30f, .88f))), call);
                            Skeleton.SetHandPose(false, HandPoseType.RadioGrip);
                        }
                    }
                    break;

                case CivilianArchetype.Grandmother:
                case CivilianArchetype.ElderResident:
                    // Slightly stooped reflective posture, hands clasped behind or at waist
                    Skeleton.Spine.localRotation *= Quaternion.Euler(7f, 0f, 0f);
                    Skeleton.Chest.localRotation *= Quaternion.Euler(5f, 0f, 0f);
                    break;

                case CivilianArchetype.MicrobusDriver:
                    if (speed < 0.25f)
                    {
                        // Leaning casually with left arm folded across waist
                        Vector3 restL = Skeleton.Chest.TransformPoint(new Vector3(0.06f, -0.14f, 0.22f));
                        Skeleton.SolveArmIK(true, restL, Skeleton.Chest.TransformPoint(new Vector3(-0.32f, -0.22f, 0.02f)), null, 0.65f);
                    }
                    break;
            }
        }
    }
}
