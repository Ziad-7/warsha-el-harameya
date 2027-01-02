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
        public Transform UpperArmL, ForearmL, HandL, TwistL;
        public Transform UpperArmR, ForearmR, HandR, TwistR;
        public CastHand LeftHand = new CastHand { Left = true }, RightHand = new CastHand();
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

        public static FirstPersonArmsController Create(Transform parent, CastRigData d)
        {
            var go = new GameObject("FirstPersonArms");
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<FirstPersonArmsController>();
            c.UpperLen = (d.Rest[d.Find("UpperArmL")] - d.Rest[d.Find("ForearmL")]).magnitude;
            c.ForeLen = (d.Rest[d.Find("ForearmL")] - d.Rest[d.Find("HandL")]).magnitude;
            // Shoulders sit just behind and below the 65-degree gameplay lens.
            void Side(bool left, out Transform u, out Transform f, out Transform h, out Transform t, out CastHand hand, out Transform grip)
            {
                float x = left ? -1 : 1; string S = left ? "L" : "R";
                u = CastSkeleton.MakeBone("UpperArm" + S, go.transform, new Vector3(x * .245f, -.315f, -.07f));
                f = CastSkeleton.MakeBone("Forearm" + S, u, new Vector3(0, -c.UpperLen, 0));
                t = CastSkeleton.MakeBone("ForearmTwist" + S, f, new Vector3(0, -c.ForeLen * .5f, 0));
                h = CastSkeleton.MakeBone("Hand" + S, f, new Vector3(0, -c.ForeLen, 0));
                hand = CastSkeleton.BuildHand(d, left, h, true);
                grip = CastSkeleton.MakeBone(left ? "LeftGrip" : "RightGrip", h, new Vector3(-x * .022f, -.082f, .010f));
                grip.localRotation = Quaternion.Euler(84, 0, x * 10);
            }
            Side(true, out c.UpperArmL, out c.ForearmL, out c.HandL, out c.TwistL, out c.LeftHand, out c.LeftGrip);
            Side(false, out c.UpperArmR, out c.ForearmR, out c.HandR, out c.TwistR, out c.RightHand, out c.RightGrip);
            return c;
        }

        [Tooltip("Sleeves and hands per player, in crew order")] public Mesh[] Variants;
        public int Variant { get; private set; }
        public void SetVariant(int index)
        {
            if (Variants == null || index < 0 || index >= Variants.Length || !Variants[index] || !ArmsRenderer) return;
            Variant = index; ArmsRenderer.sharedMesh = Variants[index];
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

        // Phase 3 handset. Director registers PhoneGripL / PhoneGripR, then sends HandsetOpen; HandsetClosed ends it.
        // A grip is a wrist, in the same convention as HandsRoot/TargetL and TargetR: +Z along the hand, +Y towards the thumb.
        private bool _handset;
        private float _handsetBlend, _key;
        public bool HandsetHeld => _handset;
        public void OpenHandset() => _handset = true;
        public void CloseHandset(bool immediately = false) { _handset = false; if (immediately) _handsetBlend = 0; }
        /// <summary>Optional: the right thumb travels onto a key.</summary>
        public void PressKey() => _key = 1;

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
                if (hasActionTargets && HoldTool(_activeTool, useImpulse, ref locL, ref locR, ref lq, ref rq))
                {
                    (poseL, poseR) = _activeTool switch
                    {
                        FirstPersonPose.ToolTorch => (HandPoseType.Relaxed, HandPoseType.TorchGrip),
                        FirstPersonPose.ToolRadio => (HandPoseType.RadioGrip, HandPoseType.RadioGrip),
                        FirstPersonPose.ToolBandage => (HandPoseType.BandageWrap, HandPoseType.BandageWrap),
                        _ => (HandPoseType.CrowbarGrip, HandPoseType.CrowbarGrip)
                    };
                }
                else if (hasActionTargets)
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
                // Action's targets are the middle of what is held: pistol grip, fore-end, wheel rim, case handle.
                float pitch = _recoilPulse * 9f;
                Quaternion rL = _targetL.rotation, rR = _targetR.rotation;
                Quaternion Left(Vector3 fingers, Vector3 thumb) => rL * CastSkeleton.Aim(fingers, thumb);
                Quaternion Right(Vector3 fingers, Vector3 thumb) => rR * CastSkeleton.Aim(fingers, thumb);
                Vector3 back = anchor.forward * (_recoilPulse * -.028f);
                rotRWorld = Right(new Vector3(-.10f, -.10f, 1), new Vector3(0, 1, .24f));
                targetRWorld = CastSkeleton.WristFor(false, rotRWorld, _targetR.position, .026f, .074f) + back;
                poseR = HandPoseType.Pistol;
                if (_inVehicle)
                {
                    rotLWorld = Left(new Vector3(.34f, .12f, 1), new Vector3(.28f, 1, 0)); rotRWorld = Right(new Vector3(-.34f, .12f, 1), new Vector3(-.28f, 1, 0));
                    targetLWorld = CastSkeleton.WristFor(true, rotLWorld, _targetL.position); targetRWorld = CastSkeleton.WristFor(false, rotRWorld, _targetR.position);
                    poseL = poseR = HandPoseType.GripSteering;
                }
                else if (sep > .34f && locL.x < -.20f)
                {
                    // Payroll case carried low at the left side.
                    rotLWorld = Left(new Vector3(.10f, -1, .25f), new Vector3(.1f, .2f, 1));
                    targetLWorld = CastSkeleton.WristFor(true, rotLWorld, _targetL.position + rL * new Vector3(0, .085f, 0), .012f, .088f);
                    poseL = HandPoseType.HoldCase;
                }
                else if (sep < .13f)
                {
                    // The left hand closes over the fingers of the firing hand.
                    rotLWorld = Left(new Vector3(.52f, -.02f, .85f), new Vector3(.05f, 1, .12f));
                    targetLWorld = CastSkeleton.WristFor(true, rotLWorld, _targetL.position + rL * new Vector3(.006f, -.028f, -.014f), .034f, .082f) + back;
                    poseL = HandPoseType.RifleSupport;
                }
                else
                {
                    // Palm under the fore-end, fingers up the far side.
                    rotLWorld = Left(new Vector3(.84f, .22f, .50f), new Vector3(-.50f, .10f, .86f));
                    targetLWorld = CastSkeleton.WristFor(true, rotLWorld, _targetL.position + rL * new Vector3(.025f, .030f, .01f), .034f, .074f) + back;
                    poseL = HandPoseType.GripSteering;
                }
                rotRWorld = Quaternion.AngleAxis(-pitch, anchor.right) * rotRWorld;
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

            // Grips blend instead of snapping when equipment changes hands.
            float ease = dt > 0 ? 1f - Mathf.Exp(-dt * 30f) : 1f;
            _handsetBlend = Mathf.MoveTowards(_handsetBlend, _handset ? 1 : 0, dt * 5.5f);
            _key = Mathf.MoveTowards(_key, 0, dt * 7);
            if (_handsetBlend > 0)
            {
                float u = Mathf.SmoothStep(0, 1, _handsetBlend);
                var gl = FilmLink.Find("PhoneGripL"); var gr = FilmLink.Find("PhoneGripR");
                if (gl)
                {
                    targetLWorld = Vector3.Lerp(targetLWorld, gl.position, u); rotLWorld = Quaternion.Slerp(rotLWorld, gl.rotation * Quaternion.Euler(-90, 0, 0), u);
                    if (u > .25f) poseL = HandPoseType.HandsetCradle;
                }
                if (gr)
                {
                    targetRWorld = Vector3.Lerp(targetRWorld, gr.position, u); rotRWorld = Quaternion.Slerp(rotRWorld, gr.rotation * Quaternion.Euler(-90, 0, 0), u);
                    if (u > .25f) poseR = HandPoseType.HandsetThumb;
                }
            }
            CastSkeleton.SolveTwoBoneDownY(UpperArmL, ForearmL, HandL, UpperLen, ForeLen, targetLWorld, poleL, 1f);
            CastSkeleton.SolveTwoBoneDownY(UpperArmR, ForearmR, HandR, UpperLen, ForeLen, targetRWorld, poleR, 1f);
            HandL.rotation = rotLWorld;
            HandR.rotation = rotRWorld;
            LeftHand.Approach(poseL, ease); RightHand.Approach(poseR, ease);
            if (_key > 0) RightHand.PressThumb(_key);
            CastHand.Twist(HandL, TwistL); CastHand.Twist(HandR, TwistR);
        }

        /// <summary>
        /// Wraps both hands around Action's tool. The tool origin follows from TargetR, whose offset in the tool is fixed
        /// (FieldKit.PoseKit); torch and crowbar keep the spare hand honest: low, or on the shaft.
        /// </summary>
        private bool HoldTool(FirstPersonPose tool, float use, ref Vector3 locL, ref Vector3 locR, ref Quaternion lq, ref Quaternion rq)
        {
            Vector3 r = transform.InverseTransformPoint(_targetR.position);
            if (r.z < .05f || r.z > .85f || Mathf.Abs(r.x) > .6f) return false;
            Quaternion q = Quaternion.Inverse(transform.rotation) * _targetR.rotation;
            Vector3 origin = r - q * new Vector3(tool == FirstPersonPose.ToolRadio ? .063f : .012f, -.034f, -.028f);
            Vector3 P(float x, float y, float z) => origin + q * new Vector3(x, y, z);
            switch (tool)
            {
                case FirstPersonPose.ToolTorch:
                    rq = q * CastSkeleton.Aim(new Vector3(-.76f, .34f, .55f), new Vector3(.1f, .1f, 1));
                    locR = CastSkeleton.WristFor(false, rq, P(0, 0, -.050f), .036f, .084f);
                    lq = CastSkeleton.Aim(new Vector3(.25f, -.35f, .9f), new Vector3(.45f, .9f, .2f)); locL = new Vector3(-.27f, -.47f, .18f); // spare hand hangs out of the beam
                    return true;
                case FirstPersonPose.ToolRadio:
                    rq = q * CastSkeleton.Aim(new Vector3(-.16f, .10f, 1), new Vector3(0, 1, -.12f)); lq = q * CastSkeleton.Aim(new Vector3(.16f, .10f, 1), new Vector3(0, 1, -.12f));
                    locR = CastSkeleton.WristFor(false, rq, P(.072f, -.022f, .004f), .014f, .074f); locL = CastSkeleton.WristFor(true, lq, P(-.072f, -.022f, .004f), .014f, .074f);
                    return true;
                case FirstPersonPose.ToolBandage:
                    rq = q * CastSkeleton.Aim(new Vector3(-.30f, .14f, 1), new Vector3(-.2f, 1, 0)); lq = q * CastSkeleton.Aim(new Vector3(.30f, .14f, 1), new Vector3(.2f, 1, 0));
                    locR = CastSkeleton.WristFor(false, rq, P(.052f, .004f, 0), .016f, .080f) + GetToolUseOffsetR(tool, use, use); locL = CastSkeleton.WristFor(true, lq, P(-.052f, -.006f, 0), .016f, .080f);
                    return true;
                case FirstPersonPose.ToolCrowbar:
                    rq = q * CastSkeleton.Aim(new Vector3(-.34f, .10f, .94f), new Vector3(0, 1, 0)); lq = q * CastSkeleton.Aim(new Vector3(.52f, .16f, .84f), new Vector3(0, 1, 0));
                    locR = CastSkeleton.WristFor(false, rq, P(0, -.030f, 0), .030f, .080f); locL = CastSkeleton.WristFor(true, lq, P(0, .085f, 0), .028f, .080f);
                    return true;
            }
            return false;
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
