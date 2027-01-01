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
        InteractPush
    }

    /// <summary>
    /// First-person jacketed arms controller for Ziad (weathered dark red jacket sleeves, cuffs,
    /// left wristwatch, articulated 5-finger hands).
    /// Follows Action's HandsRoot without cyclic parenting, solves 2-bone analytical arm IK toward
    /// HandsRoot/TargetL and HandsRoot/TargetR with natural elbow pole hints, and publishes
    /// LeftGrip and RightGrip via FilmLink.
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
            // Shoulder anchor positions framed cleanly for 65-deg FPS camera (sleeves enter bottom-left & bottom-right!)
            UpperArmL = MakeBone("FP_UpperArmL", transform, new Vector3(-0.26f, -0.32f, -0.04f));
            ForearmL = MakeBone("FP_ForearmL", UpperArmL, new Vector3(0f, -UpperLen, 0f));
            HandL = MakeBone("FP_HandL", ForearmL, new Vector3(0f, -ForeLen, 0f));
            ThumbL = MakeBone("FP_ThumbL", HandL, new Vector3(0.022f, -0.026f, 0.032f));
            IndexL = MakeBone("FP_IndexL", HandL, new Vector3(0.010f, -0.074f, 0.024f));
            MiddleL = MakeBone("FP_MiddleL", HandL, new Vector3(0.002f, -0.080f, 0.006f));
            RingPinkyL = MakeBone("FP_RingPinkyL", HandL, new Vector3(-0.010f, -0.074f, -0.016f));
            LeftGrip = MakeBone("LeftGrip", HandL, new Vector3(0.022f, -0.056f, 0.018f));
            LeftGrip.localRotation = Quaternion.Euler(78f, 0f, -12f);

            UpperArmR = MakeBone("FP_UpperArmR", transform, new Vector3(0.26f, -0.32f, -0.04f));
            ForearmR = MakeBone("FP_ForearmR", UpperArmR, new Vector3(0f, -UpperLen, 0f));
            HandR = MakeBone("FP_HandR", ForearmR, new Vector3(0f, -ForeLen, 0f));
            ThumbR = MakeBone("FP_ThumbR", HandR, new Vector3(-0.022f, -0.026f, 0.032f));
            IndexR = MakeBone("FP_IndexR", HandR, new Vector3(-0.010f, -0.074f, 0.024f));
            MiddleR = MakeBone("FP_MiddleR", HandR, new Vector3(-0.002f, -0.080f, 0.006f));
            RingPinkyR = MakeBone("FP_RingPinkyR", HandR, new Vector3(0.010f, -0.074f, -0.016f));
            RightGrip = MakeBone("RightGrip", HandR, new Vector3(-0.022f, -0.056f, 0.018f));
            RightGrip.localRotation = Quaternion.Euler(78f, 0f, 12f);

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

            // Attach Ziad's left wristwatch cleanly on HandL wrist (stays locked to forearm/wrist during any IK pose!)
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

            _bobPhase += dt * Mathf.Lerp(1.6f, 8.5f, Mathf.Clamp01(_smoothedSpeed / 5.5f));
            float bobX = Mathf.Sin(_bobPhase) * 0.008f * Mathf.Clamp01(_smoothedSpeed / 2.2f);
            float bobY = Mathf.Abs(Mathf.Cos(_bobPhase)) * 0.010f * Mathf.Clamp01(_smoothedSpeed / 2.2f);
            float breathY = Mathf.Sin(time * 1.9f) * 0.003f;

            // Refresh child target lookup if Action creates them lazily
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

            if (_targetL && _targetR && _targetL.gameObject.activeInHierarchy && _targetR.gameObject.activeInHierarchy)
            {
                targetLWorld = _targetL.position;
                targetRWorld = _targetR.position;
                rotLWorld = _targetL.rotation * Quaternion.Euler(-80f, 0f, 10f);
                rotRWorld = _targetR.rotation * Quaternion.Euler(-80f, 0f, -10f);

                // Infer grip articulation from Action's hand separation
                float sep = Vector3.Distance(targetLWorld, targetRWorld);
                if (sep < 0.14f)
                {
                    poseL = HandPoseType.RifleSupport;
                    poseR = HandPoseType.Pistol;
                }
                else if (sep < 0.34f)
                {
                    poseL = HandPoseType.GripSteering;
                    poseR = HandPoseType.Pistol;
                }
                else
                {
                    poseL = HandPoseType.GripSteering;
                    poseR = HandPoseType.GripSteering;
                }
            }
            else
            {
                GetDefaultTargets(ActivePose, bobX, bobY + breathY, out Vector3 locL, out Vector3 locR, out Quaternion lq, out Quaternion rq, out poseL, out poseR);
                targetLWorld = transform.TransformPoint(locL);
                targetRWorld = transform.TransformPoint(locR);
                rotLWorld = transform.rotation * lq;
                rotRWorld = transform.rotation * rq;
            }

            // Natural outward-downward elbow pole hints so forearms never twist unnaturally
            Vector3 poleL = transform.TransformPoint(new Vector3(-0.42f, -0.45f, 0.02f));
            Vector3 poleR = transform.TransformPoint(new Vector3(0.42f, -0.45f, 0.02f));

            CastSkeleton.SolveTwoBoneDownY(UpperArmL, ForearmL, HandL, UpperLen, ForeLen, targetLWorld, poleL, 1f);
            CastSkeleton.SolveTwoBoneDownY(UpperArmR, ForearmR, HandR, UpperLen, ForeLen, targetRWorld, poleR, 1f);
            HandL.rotation = rotLWorld;
            HandR.rotation = rotRWorld;

            ApplyFingers(true, poseL);
            ApplyFingers(false, poseR);
        }

        private void GetDefaultTargets(
            FirstPersonPose pose, float bobX, float bobY,
            out Vector3 locL, out Vector3 locR, out Quaternion rotL, out Quaternion rotR,
            out HandPoseType poseL, out HandPoseType poseR)
        {
            switch (pose)
            {
                case FirstPersonPose.DoorLatch:
                    locL = new Vector3(-0.18f, -0.20f + bobY, 0.34f);
                    locR = new Vector3(0.18f, -0.13f + bobY, 0.40f);
                    rotL = Quaternion.Euler(-82f, 18f, 14f);
                    rotR = Quaternion.Euler(-86f, -20f, -22f);
                    poseL = HandPoseType.Relaxed;
                    poseR = HandPoseType.DoorLatch;
                    break;
                case FirstPersonPose.Pistol:
                    locL = new Vector3(-0.04f + bobX, -0.15f - bobY, 0.36f);
                    locR = new Vector3(0.06f + bobX, -0.15f - bobY, 0.38f);
                    rotL = Quaternion.Euler(-84f, 24f, 18f);
                    rotR = Quaternion.Euler(-84f, -10f, -10f);
                    poseL = HandPoseType.RifleSupport;
                    poseR = HandPoseType.Pistol;
                    break;
                case FirstPersonPose.TwoHandedWeapon:
                    locL = new Vector3(-0.08f + bobX, -0.14f - bobY, 0.44f);
                    locR = new Vector3(0.12f + bobX, -0.17f - bobY, 0.30f);
                    rotL = Quaternion.Euler(-86f, 28f, 34f);
                    rotR = Quaternion.Euler(-84f, -14f, -12f);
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
                    rotL = Quaternion.Euler(-78f, 24f, 28f);
                    rotR = Quaternion.Euler(-78f, -24f, -28f);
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
                    rotL = Quaternion.Euler(-80f, 16f, 14f);
                    rotR = Quaternion.Euler(-80f, -16f, -14f);
                    poseL = HandPoseType.Relaxed;
                    poseR = HandPoseType.Relaxed;
                    break;
            }
        }

        private void ApplyFingers(bool isLeft, HandPoseType pose)
        {
            Transform thumb = isLeft ? ThumbL : ThumbR;
            Transform index = isLeft ? IndexL : IndexR;
            Transform middle = isLeft ? MiddleL : MiddleR;
            Transform rp = isLeft ? RingPinkyL : RingPinkyR;
            float side = isLeft ? 1f : -1f;
            float t = 18f, i = 24f, m = 30f, r = 36f;
            switch (pose)
            {
                case HandPoseType.Fist: t = 58f; i = 86f; m = 90f; r = 92f; break;
                case HandPoseType.GripSteering:
                case HandPoseType.HoldCase: t = 44f; i = 66f; m = 72f; r = 76f; break;
                case HandPoseType.DoorLatch: t = 30f; i = 54f; m = 58f; r = 62f; break;
                case HandPoseType.Pistol: t = 42f; i = 22f; m = 76f; r = 82f; break;
                case HandPoseType.RifleSupport: t = 34f; i = 48f; m = 54f; r = 58f; break;
                case HandPoseType.OpenPalm: t = 8f; i = 4f; m = 6f; r = 10f; break;
            }
            thumb.localRotation = Quaternion.Euler(18f, side * t * 0.4f, side * t * 0.65f);
            index.localRotation = Quaternion.Euler(0f, 0f, side * i);
            middle.localRotation = Quaternion.Euler(0f, 0f, side * m);
            rp.localRotation = Quaternion.Euler(0f, 0f, side * r);
        }
    }
}

