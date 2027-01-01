using UnityEngine;

namespace Harameya.Cast
{
    public enum FirstPersonPose
    {
        Idle,
        Walk,
        Sprint,
        Pistol,
        TwoHandedWeapon,
        Reload,
        Steering,
        DoorLatch,
        ToolCarry,
        InteractPush,
        // Phase 2 Tool States (driven by FilmLink signals — Action owns tool geometry)
        ToolTorch,
        ToolRadio,
        ToolBandage,
        ToolCrowbar
    }

    /// <summary>
    /// First-person jacketed arms controller for Ziad (weathered dark red jacket sleeves, cuffs,
    /// left wristwatch, sculpted 5-finger hands).
    /// - Follows Action's HandsRoot without cyclic parenting
    /// - Solves 2-bone analytical arm IK toward HandsRoot/TargetL & TargetR with crisp pistol,
    ///   carbine, shotgun, reload, steering, latch, payroll-case, and Phase 2 tool grips
    /// - Handles ToolTorch, ToolRadio, ToolBandage, ToolCrowbar, ToolUse, ToolStowed, and Shot
    ///   WITHOUT spawning duplicate equipment props
    /// - Cleanly hides both arms and wristwatch whenever disabled (e.g. DriverViewExternal, Intro, Finale, PlayerDown)
    /// </summary>
    public class FirstPersonArmsController : MonoBehaviour
    {
        public Transform UpperArmL, ForearmL, HandL, ThumbL, IndexL, MiddleL, RingPinkyL;
        public Transform UpperArmR, ForearmR, HandR, ThumbR, IndexR, MiddleR, RingPinkyR;
        public Transform LeftGrip;
        public Transform RightGrip;
        public SkinnedMeshRenderer ArmsRenderer;

        public FirstPersonPose ActivePose = FirstPersonPose.Idle;
        public float UpperLen = 0.275f;
        public float ForeLen = 0.255f;

        private Transform _handsRoot;
        private Transform _targetL;
        private Transform _targetR;
        private Vector3 _lastRootPos;
        private float _bobPhase;
        private float _smoothedSpeed;
        private bool _hasLastPos;

        // Phase 2 tool state & motion impulses
        private FirstPersonPose _activeTool = FirstPersonPose.Idle;
        private bool _toolEquipped;
        private float _toolUseTimer;
        private float _toolUseDuration = 0.55f;
        private float _recoilPulse;
        private bool _inVehicle;

        public bool IsToolEquipped => _toolEquipped;
        public FirstPersonPose ActiveToolPose => _activeTool;

        public static FirstPersonArmsController Create(Transform parent, Material armsMat, Material metalMat, Material darkMat)
        {
            var go = new GameObject("FirstPersonArms");
            go.transform.SetParent(parent, false);
            var ctrl = go.AddComponent<FirstPersonArmsController>();
            ctrl.Build(armsMat, metalMat, darkMat);
            return ctrl;
        }

        private void Build(Material armsMat, Material metalMat, Material darkMat)
        {
            // Shoulder anchor positions framed cleanly for 65-deg FPS camera
            UpperArmL = MakeBone("FP_UpperArmL", transform, new Vector3(-0.26f, -0.32f, -0.05f));
            ForearmL = MakeBone("FP_ForearmL", UpperArmL, new Vector3(0f, -UpperLen, 0f));
            HandL = MakeBone("FP_HandL", ForearmL, new Vector3(0f, -ForeLen, 0f));
            ThumbL = MakeBone("FP_ThumbL", HandL, new Vector3(0.020f, -0.026f, 0.032f));
            IndexL = MakeBone("FP_IndexL", HandL, new Vector3(0.010f, -0.072f, 0.024f));
            MiddleL = MakeBone("FP_MiddleL", HandL, new Vector3(0.002f, -0.078f, 0.006f));
            RingPinkyL = MakeBone("FP_RingPinkyL", HandL, new Vector3(-0.008f, -0.072f, -0.014f));
            LeftGrip = MakeBone("LeftGrip", HandL, new Vector3(0.018f, -0.054f, 0.016f));
            LeftGrip.localRotation = Quaternion.Euler(84f, 0f, -10f);

            UpperArmR = MakeBone("FP_UpperArmR", transform, new Vector3(0.26f, -0.32f, -0.05f));
            ForearmR = MakeBone("FP_ForearmR", UpperArmR, new Vector3(0f, -UpperLen, 0f));
            HandR = MakeBone("FP_HandR", ForearmR, new Vector3(0f, -ForeLen, 0f));
            ThumbR = MakeBone("FP_ThumbR", HandR, new Vector3(-0.020f, -0.026f, 0.032f));
            IndexR = MakeBone("FP_IndexR", HandR, new Vector3(-0.010f, -0.072f, 0.024f));
            MiddleR = MakeBone("FP_MiddleR", HandR, new Vector3(-0.002f, -0.078f, 0.006f));
            RingPinkyR = MakeBone("FP_RingPinkyR", HandR, new Vector3(0.008f, -0.072f, -0.014f));
            RightGrip = MakeBone("RightGrip", HandR, new Vector3(-0.018f, -0.054f, 0.016f));
            RightGrip.localRotation = Quaternion.Euler(84f, 0f, 10f);

            var bones = new[]
            {
                UpperArmL, ForearmL, HandL, ThumbL, IndexL, MiddleL, RingPinkyL,
                UpperArmR, ForearmR, HandR, ThumbR, IndexR, MiddleR, RingPinkyR
            };

            var spec = WardrobeSpec.ForStyle(WardrobeStyle.ZiadRedJacket, new Color(0.76f, 0.56f, 0.43f));
            var mesh = CastBodyMeshBuilder.BuildFirstPersonArmsMesh("Ziad_FP_Arms", transform, bones, spec);

            var meshGo = new GameObject("FP_ArmsMesh");
            meshGo.transform.SetParent(transform, false);
            ArmsRenderer = meshGo.AddComponent<SkinnedMeshRenderer>();
            ArmsRenderer.sharedMesh = mesh;
            ArmsRenderer.bones = bones;
            ArmsRenderer.rootBone = UpperArmR;
            ArmsRenderer.sharedMaterial = armsMat;
            ArmsRenderer.updateWhenOffscreen = true;
            ArmsRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Attach Ziad's left wristwatch cleanly on HandL wrist (hides automatically when FirstPersonArms deactivates)
            CastPropsBuilder.AttachWristwatch(HandL, new Vector3(0f, 0.032f, 0f), metalMat, darkMat);
        }

        private static Transform MakeBone(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        public void SetVisible(bool visible)
        {
            if (gameObject.activeSelf != visible)
                gameObject.SetActive(visible);
        }

        public void SetInVehicle(bool inVehicle)
        {
            _inVehicle = inVehicle;
            if (inVehicle) ClearToolState();
        }

        public void ClearToolState()
        {
            _toolEquipped = false;
            _activeTool = FirstPersonPose.Idle;
            _toolUseTimer = 0f;
            _recoilPulse = 0f;
        }

        public void HandleToolSignal(string key)
        {
            switch (key)
            {
                case "ToolTorch":
                    _toolEquipped = true;
                    _activeTool = FirstPersonPose.ToolTorch;
                    ActivePose = FirstPersonPose.ToolTorch;
                    _toolUseTimer = 0f;
                    break;
                case "ToolRadio":
                    _toolEquipped = true;
                    _activeTool = FirstPersonPose.ToolRadio;
                    ActivePose = FirstPersonPose.ToolRadio;
                    _toolUseTimer = 0f;
                    break;
                case "ToolBandage":
                    _toolEquipped = true;
                    _activeTool = FirstPersonPose.ToolBandage;
                    ActivePose = FirstPersonPose.ToolBandage;
                    _toolUseTimer = 0f;
                    break;
                case "ToolCrowbar":
                    _toolEquipped = true;
                    _activeTool = FirstPersonPose.ToolCrowbar;
                    ActivePose = FirstPersonPose.ToolCrowbar;
                    _toolUseTimer = 0f;
                    break;
                case "ToolUse":
                    _toolUseDuration = _activeTool == FirstPersonPose.ToolBandage ? 1.15f
                        : _activeTool == FirstPersonPose.ToolCrowbar ? 0.72f
                        : _activeTool == FirstPersonPose.ToolRadio ? 0.65f
                        : 0.32f;
                    _toolUseTimer = _toolUseDuration;
                    break;
                case "ToolStowed":
                    ClearToolState();
                    ActivePose = FirstPersonPose.Idle;
                    break;
                case "Shot":
                    _recoilPulse = 1f;
                    break;
            }
        }

        public void ResolveActionTargets()
        {
            _handsRoot = FilmLink.Find("HandsRoot");
            if (_handsRoot)
            {
                _targetL = _handsRoot.Find("TargetL");
                _targetR = _handsRoot.Find("TargetR");
            }
            else
            {
                _targetL = null;
                _targetR = null;
            }
        }

        /// <summary>
        /// Follow Action's HandsRoot (never parenting HandsRoot to Cast) and solve wrist IK + finger articulation.
        /// Aligns cleanly with Action's Equipment.cs TargetL/TargetR and Phase 2 tool signals.
        /// </summary>
        public void UpdatePlayHands(float dt, float time)
        {
            if (!_handsRoot) ResolveActionTargets();

            Transform anchor = _handsRoot ? _handsRoot : (FilmLink.View ? FilmLink.View.transform : null);
            if (!anchor) return;

            // Sync transform cleanly without cyclic parenting
            transform.SetPositionAndRotation(anchor.position, anchor.rotation);

            if (_hasLastPos && dt > 0.0001f)
            {
                float spd = (anchor.position - _lastRootPos).magnitude / dt;
                _smoothedSpeed = Mathf.Lerp(_smoothedSpeed, Mathf.Clamp(spd, 0f, 8f), Mathf.Clamp01(dt * 8f));
            }
            _lastRootPos = anchor.position;
            _hasLastPos = true;

            if (_toolUseTimer > 0f) _toolUseTimer = Mathf.Max(0f, _toolUseTimer - dt);
            if (_recoilPulse > 0f) _recoilPulse = Mathf.MoveTowards(_recoilPulse, 0f, dt * 7.5f);

            float use01 = _toolUseDuration > 0.01f ? Mathf.Clamp01(_toolUseTimer / _toolUseDuration) : 0f;
            // Smooth bell impulse for ToolUse animations
            float useImpulse = use01 > 0f ? Mathf.Sin(use01 * Mathf.PI) : 0f;

            _bobPhase += dt * Mathf.Lerp(1.6f, 8.2f, Mathf.Clamp01(_smoothedSpeed / 5.5f));
            float bobAmp = _inVehicle ? 0.15f : 1.0f;
            float bobX = Mathf.Sin(_bobPhase) * 0.007f * Mathf.Clamp01(_smoothedSpeed / 2.2f) * bobAmp;
            float bobY = Mathf.Abs(Mathf.Cos(_bobPhase)) * 0.009f * Mathf.Clamp01(_smoothedSpeed / 2.2f) * bobAmp;
            float breathY = Mathf.Sin(time * 1.85f) * 0.0028f;

            if (_handsRoot && (!_targetL || !_targetR))
            {
                _targetL = _handsRoot.Find("TargetL");
                _targetR = _handsRoot.Find("TargetR");
            }

            Vector3 targetLWorld;
            Vector3 targetRWorld;
            Quaternion rotLWorld;
            Quaternion rotRWorld;
            HandPoseType poseL = HandPoseType.Relaxed;
            HandPoseType poseR = HandPoseType.Relaxed;

            bool hasActionTargets = _targetL && _targetR && _targetL.gameObject.activeInHierarchy && _targetR.gameObject.activeInHierarchy;

            if (_toolEquipped && !(_inVehicle && hasActionTargets))
            {
                // Phase 2 tool poses: if Action supplies TargetL/TargetR for the tool, follow them with tool-specific wrist/finger framing;
                // otherwise use crisp authored tool hand targets + ToolUse motion!
                GetDefaultTargets(_activeTool, bobX, bobY + breathY, useImpulse, use01, out Vector3 locL, out Vector3 locR, out Quaternion lq, out Quaternion rq, out poseL, out poseR);
                if (hasActionTargets)
                {
                    Vector3 aL = transform.InverseTransformPoint(_targetL.position);
                    Vector3 aR = transform.InverseTransformPoint(_targetR.position);
                    // Blend toward Action's target if it looks purposefully placed for a tool (within reasonable FP cone)
                    if (aR.z > 0.15f && aR.z < 0.65f && Mathf.Abs(aR.x) < 0.45f)
                    {
                        locR = Vector3.Lerp(locR, aR + GetToolUseOffsetR(_activeTool, useImpulse, use01), 0.75f);
                    }
                    if (aL.z > 0.15f && aL.z < 0.65f && Mathf.Abs(aL.x) < 0.45f && _activeTool != FirstPersonPose.ToolBandage)
                    {
                        locL = Vector3.Lerp(locL, aL + GetToolUseOffsetL(_activeTool, useImpulse, use01), 0.75f);
                    }
                }
                targetLWorld = transform.TransformPoint(locL);
                targetRWorld = transform.TransformPoint(locR);
                rotLWorld = transform.rotation * lq;
                rotRWorld = transform.rotation * rq;
            }
            else if (hasActionTargets)
            {
                // Action's Equipment.cs sets TargetR = wristR (local +Z along barrel, +Y up, +X right)
                // and TargetL = wristL (support hand, payroll case handle, or left steering rim).
                // Our Hand bones extend along local -Y with thumb on +Z and palm facing inward (-X on R, +X on L).
                // Rotating by Euler(-90, 0, 0) maps local -Y -> +Z (forward along weapon) and local +Z -> +Y (thumb up)!
                Vector3 locL = transform.InverseTransformPoint(_targetL.position);
                Vector3 locR = transform.InverseTransformPoint(_targetR.position);
                float sep = Vector3.Distance(locL, locR);
                float recoilBack = _recoilPulse * 0.028f;
                float recoilPitch = _recoilPulse * 9f;

                if (_inVehicle || sep > 0.36f)
                {
                    // Steering wheel or wide payroll carry
                    bool steeringLike = _inVehicle || (Mathf.Abs(locL.x + locR.x) < 0.16f && locL.x < -0.10f && locR.x > 0.10f);
                    targetLWorld = _targetL.position;
                    targetRWorld = _targetR.position;
                    if (steeringLike)
                    {
                        rotLWorld = _targetL.rotation * Quaternion.Euler(-76f, 22f, 26f);
                        rotRWorld = _targetR.rotation * Quaternion.Euler(-76f, -22f, -26f);
                        poseL = HandPoseType.GripSteering;
                        poseR = HandPoseType.GripSteering;
                    }
                    else
                    {
                        // Left hand holding payroll case handle at side, right hand aiming weapon
                        rotLWorld = _targetL.rotation * Quaternion.Euler(-38f, 16f, 14f);
                        rotRWorld = _targetR.rotation * Quaternion.Euler(-86f + recoilPitch, -8f, -10f);
                        poseL = HandPoseType.HoldCase;
                        poseR = HandPoseType.Pistol;
                    }
                }
                else if (sep < 0.15f)
                {
                    // Pistol two-hand grip (right palm wraps grip backstrap, left hand cups right fingers underneath)
                    Vector3 pistolR = locR + new Vector3(0.012f, -0.010f, -0.024f - recoilBack);
                    Vector3 pistolL = locL + new Vector3(-0.014f, -0.014f, -0.018f - recoilBack * 0.8f);
                    targetLWorld = transform.TransformPoint(pistolL);
                    targetRWorld = transform.TransformPoint(pistolR);
                    rotLWorld = _targetL.rotation * Quaternion.Euler(-86f + recoilPitch * 0.8f, 24f, 16f);
                    rotRWorld = _targetR.rotation * Quaternion.Euler(-88f + recoilPitch, -6f, -8f);
                    poseL = HandPoseType.RifleSupport;
                    poseR = HandPoseType.Pistol;
                }
                else
                {
                    // Carbine (Kite C) or Shotgun (Port 12): right hand on pistol grip, left hand forward supporting handguard/pump
                    Vector3 rifleR = locR + new Vector3(0.010f, -0.008f, -0.022f - recoilBack);
                    Vector3 rifleL = locL + new Vector3(-0.012f, -0.012f, -0.010f - recoilBack * 0.65f);
                    targetLWorld = transform.TransformPoint(rifleL);
                    targetRWorld = transform.TransformPoint(rifleR);
                    // Left forearm supinated slightly (palm cradling fore-end from underneath!)
                    rotLWorld = _targetL.rotation * Quaternion.Euler(-84f + recoilPitch * 0.6f, 26f, 44f);
                    rotRWorld = _targetR.rotation * Quaternion.Euler(-88f + recoilPitch, -8f, -10f);
                    poseL = HandPoseType.RifleSupport;
                    poseR = HandPoseType.Pistol;
                }
            }
            else
            {
                GetDefaultTargets(ActivePose, bobX, bobY + breathY, useImpulse, use01, out Vector3 locL, out Vector3 locR, out Quaternion lq, out Quaternion rq, out poseL, out poseR);
                targetLWorld = transform.TransformPoint(locL);
                targetRWorld = transform.TransformPoint(locR);
                rotLWorld = transform.rotation * lq;
                rotRWorld = transform.rotation * rq;
            }

            // Natural outward-downward elbow pole hints so forearms never twist unnaturally
            Vector3 poleL = transform.TransformPoint(new Vector3(-0.44f, -0.46f, -0.02f));
            Vector3 poleR = transform.TransformPoint(new Vector3(0.44f, -0.46f, -0.02f));

            CastSkeleton.SolveTwoBoneDownY(UpperArmL, ForearmL, HandL, UpperLen, ForeLen, targetLWorld, poleL, 1f);
            CastSkeleton.SolveTwoBoneDownY(UpperArmR, ForearmR, HandR, UpperLen, ForeLen, targetRWorld, poleR, 1f);
            HandL.rotation = rotLWorld;
            HandR.rotation = rotRWorld;

            CastSkeleton.ApplyHandPoseToTransforms(true, ThumbL, IndexL, MiddleL, RingPinkyL, poseL);
            CastSkeleton.ApplyHandPoseToTransforms(false, ThumbR, IndexR, MiddleR, RingPinkyR, poseR);
        }

        private static Vector3 GetToolUseOffsetR(FirstPersonPose tool, float useImpulse, float use01)
        {
            switch (tool)
            {
                case FirstPersonPose.ToolTorch:
                    return new Vector3(0f, 0.008f * useImpulse, -0.012f * useImpulse);
                case FirstPersonPose.ToolRadio:
                    return new Vector3(-0.025f * useImpulse, 0.045f * useImpulse, -0.035f * useImpulse);
                case FirstPersonPose.ToolBandage:
                    float wrapAng = (1f - use01) * Mathf.PI * 2.5f;
                    return new Vector3(Mathf.Cos(wrapAng) * 0.042f * useImpulse, Mathf.Sin(wrapAng) * 0.032f * useImpulse, 0.015f * useImpulse);
                case FirstPersonPose.ToolCrowbar:
                    return new Vector3(-0.055f * useImpulse, 0.050f * useImpulse, 0.075f * useImpulse);
                default:
                    return Vector3.zero;
            }
        }

        private static Vector3 GetToolUseOffsetL(FirstPersonPose tool, float useImpulse, float use01)
        {
            switch (tool)
            {
                case FirstPersonPose.ToolCrowbar:
                    return new Vector3(0.035f * useImpulse, 0.040f * useImpulse, 0.055f * useImpulse);
                default:
                    return Vector3.zero;
            }
        }

        private void GetDefaultTargets(
            FirstPersonPose pose, float bobX, float bobY, float useImpulse, float use01,
            out Vector3 locL, out Vector3 locR, out Quaternion rotL, out Quaternion rotR,
            out HandPoseType poseL, out HandPoseType poseR)
        {
            switch (pose)
            {
                case FirstPersonPose.DoorLatch:
                    locL = new Vector3(-0.18f, -0.16f + bobY, 0.34f);
                    locR = new Vector3(0.17f, -0.09f + bobY, 0.39f);
                    rotL = Quaternion.Euler(-82f, 18f, 14f);
                    rotR = Quaternion.Euler(-86f, -20f, -22f);
                    poseL = HandPoseType.Relaxed;
                    poseR = HandPoseType.DoorLatch;
                    break;
                case FirstPersonPose.Pistol:
                    locL = new Vector3(-0.035f + bobX, -0.155f - bobY, 0.35f);
                    locR = new Vector3(0.055f + bobX, -0.150f - bobY, 0.36f);
                    rotL = Quaternion.Euler(-86f, 24f, 16f);
                    rotR = Quaternion.Euler(-88f, -6f, -8f);
                    poseL = HandPoseType.RifleSupport;
                    poseR = HandPoseType.Pistol;
                    break;
                case FirstPersonPose.TwoHandedWeapon:
                    locL = new Vector3(-0.075f + bobX, -0.145f - bobY, 0.43f);
                    locR = new Vector3(0.115f + bobX, -0.168f - bobY, 0.30f);
                    rotL = Quaternion.Euler(-84f, 26f, 42f);
                    rotR = Quaternion.Euler(-88f, -8f, -10f);
                    poseL = HandPoseType.RifleSupport;
                    poseR = HandPoseType.Pistol;
                    break;
                case FirstPersonPose.Reload:
                    locL = new Vector3(-0.03f, -0.19f + Mathf.Sin(_bobPhase * 2f) * 0.04f, 0.35f);
                    locR = new Vector3(0.10f, -0.14f, 0.37f);
                    rotL = Quaternion.Euler(-76f, 34f, 22f);
                    rotR = Quaternion.Euler(-68f, -28f, -32f);
                    poseL = HandPoseType.HoldCase;
                    poseR = HandPoseType.Pistol;
                    break;
                case FirstPersonPose.Steering:
                    locL = new Vector3(-0.17f, -0.13f, 0.40f);
                    locR = new Vector3(0.17f, -0.13f, 0.40f);
                    rotL = Quaternion.Euler(-76f, 22f, 26f);
                    rotR = Quaternion.Euler(-76f, -22f, -26f);
                    poseL = HandPoseType.GripSteering;
                    poseR = HandPoseType.GripSteering;
                    break;
                case FirstPersonPose.Sprint:
                    locL = new Vector3(-0.15f + bobX * 2f, -0.20f + bobY * 2.2f, 0.36f);
                    locR = new Vector3(0.15f - bobX * 2f, -0.20f - bobY * 2.2f, 0.34f);
                    rotL = Quaternion.Euler(-66f, 32f, 16f);
                    rotR = Quaternion.Euler(-66f, -32f, -16f);
                    poseL = HandPoseType.Fist;
                    poseR = HandPoseType.Fist;
                    break;
                case FirstPersonPose.ToolTorch:
                    // Left hand holds heavy flashlight up near chest/shoulder height, thumb on switch; right hand stays ready/guard
                    locL = new Vector3(-0.13f + bobX, -0.08f - bobY + 0.010f * useImpulse, 0.36f - 0.012f * useImpulse);
                    locR = new Vector3(0.18f + bobX, -0.16f - bobY, 0.33f);
                    rotL = Quaternion.Euler(-84f + useImpulse * 8f, 14f, 10f);
                    rotR = Quaternion.Euler(-80f, -14f, -12f);
                    poseL = HandPoseType.TorchGrip;
                    poseR = HandPoseType.Relaxed;
                    break;
                case FirstPersonPose.ToolRadio:
                    // Left hand cups handheld radio raised toward mouth on ToolUse (PTT thumb press); right stays free
                    locL = new Vector3(-0.11f + bobX + 0.030f * useImpulse, -0.09f - bobY + 0.050f * useImpulse, 0.33f - 0.040f * useImpulse);
                    locR = new Vector3(0.18f + bobX, -0.17f - bobY, 0.32f);
                    rotL = Quaternion.Euler(-52f - 18f * useImpulse, 32f, 24f);
                    rotR = Quaternion.Euler(-80f, -16f, -14f);
                    poseL = HandPoseType.RadioGrip;
                    poseR = HandPoseType.Relaxed;
                    break;
                case FirstPersonPose.ToolBandage:
                    // Left forearm presents across chest; right hand wraps gauze around left forearm during ToolUse!
                    float wrapAng = (1f - use01) * Mathf.PI * 2.5f;
                    locL = new Vector3(-0.07f + bobX * 0.5f, -0.11f - bobY * 0.5f, 0.34f);
                    locR = new Vector3(0.06f + Mathf.Cos(wrapAng) * 0.045f * useImpulse, -0.09f + Mathf.Sin(wrapAng) * 0.035f * useImpulse, 0.36f);
                    rotL = Quaternion.Euler(-48f, 52f, 40f);
                    rotR = Quaternion.Euler(-68f, -38f - 16f * useImpulse, -22f);
                    poseL = HandPoseType.OpenPalm;
                    poseR = HandPoseType.BandageWrap;
                    break;
                case FirstPersonPose.ToolCrowbar:
                    // Two-handed heavy steel crowbar ready / strong lever pry arc on ToolUse!
                    locL = new Vector3(-0.06f + bobX + 0.035f * useImpulse, -0.10f - bobY + 0.045f * useImpulse, 0.40f + 0.050f * useImpulse);
                    locR = new Vector3(0.15f + bobX - 0.050f * useImpulse, -0.12f - bobY + 0.050f * useImpulse, 0.31f + 0.065f * useImpulse);
                    rotL = Quaternion.Euler(-80f - 16f * useImpulse, 24f, 30f);
                    rotR = Quaternion.Euler(-74f - 22f * useImpulse, -18f - 14f * useImpulse, -18f);
                    poseL = HandPoseType.CrowbarGrip;
                    poseR = HandPoseType.CrowbarGrip;
                    break;
                case FirstPersonPose.ToolCarry:
                    locL = new Vector3(-0.18f + bobX, -0.22f - bobY, 0.33f);
                    locR = new Vector3(0.17f + bobX, -0.15f - bobY, 0.40f);
                    rotL = Quaternion.Euler(-80f, 16f, 12f);
                    rotR = Quaternion.Euler(-74f, -12f, -14f);
                    poseL = HandPoseType.Relaxed;
                    poseR = HandPoseType.HoldCase;
                    break;
                case FirstPersonPose.InteractPush:
                    locL = new Vector3(-0.14f, -0.12f, 0.44f);
                    locR = new Vector3(0.14f, -0.12f, 0.44f);
                    rotL = Quaternion.Euler(-14f, 0f, 0f);
                    rotR = Quaternion.Euler(-14f, 0f, 0f);
                    poseL = HandPoseType.OpenPalm;
                    poseR = HandPoseType.OpenPalm;
                    break;
                default: // Idle / Walk
                    locL = new Vector3(-0.18f + bobX, -0.22f - bobY, 0.33f);
                    locR = new Vector3(0.18f + bobX, -0.20f - bobY, 0.35f);
                    rotL = Quaternion.Euler(-82f, 16f, 14f);
                    rotR = Quaternion.Euler(-82f, -16f, -14f);
                    poseL = HandPoseType.Relaxed;
                    poseR = HandPoseType.Relaxed;
                    break;
            }
        }
    }
}
