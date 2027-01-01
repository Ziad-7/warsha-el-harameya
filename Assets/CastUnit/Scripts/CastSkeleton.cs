using UnityEngine;

namespace Harameya.Cast
{
    public enum HandPoseType
    {
        Relaxed,
        Fist,
        GripSteering,
        DoorLatch,
        Pistol,
        RifleSupport,
        FlatGlassWipe,
        KnockFist,
        HoldCase,
        Cuffed,
        Pointing,
        WatchCheck,
        PressButton,
        OpenPalm,
        // Phase 2 Tool Grips
        TorchGrip,
        RadioGrip,
        BandageWrap,
        CrowbarGrip
    }

    /// <summary>
    /// Complete 29-bone humanoid rig with analytical 2-bone Arm/Leg IK, anatomical joint limits,
    /// layered gaze/neck/spine distribution, natural breathing, articulated 5-finger hand poses,
    /// and grounded bipedal locomotion + crouch + seated vehicle posing.
    /// Ground pivot at y = 0; forward +Z; standing height ~1.80 m.
    /// </summary>
    public class CastSkeleton : MonoBehaviour
    {
        // Core spine & head
        public Transform Hips;
        public Transform Spine;
        public Transform Chest;
        public Transform Neck;
        public Transform Head;
        public Transform EyesAnchor;

        // Left arm + articulated fingers
        public Transform ClavicleL;
        public Transform UpperArmL;
        public Transform ForearmL;
        public Transform HandL;
        public Transform ThumbL;
        public Transform IndexL;
        public Transform MiddleL;
        public Transform RingPinkyL;

        // Right arm + articulated fingers
        public Transform ClavicleR;
        public Transform UpperArmR;
        public Transform ForearmR;
        public Transform HandR;
        public Transform ThumbR;
        public Transform IndexR;
        public Transform MiddleR;
        public Transform RingPinkyR;

        // Legs
        public Transform ThighL;
        public Transform ShinL;
        public Transform FootL;
        public Transform ToeL;
        public Transform ThighR;
        public Transform ShinR;
        public Transform FootR;
        public Transform ToeR;

        // Attachment sockets
        public Transform HeadSocket;
        public Transform HandSocketL;
        public Transform HandSocketR;
        public Transform WatchSocketL;
        public Transform CuffSocketL;
        public Transform CuffSocketR;

        // Rest local positions (stored for deterministic pose resets)
        [HideInInspector] public Vector3 HipsRestPos = new Vector3(0f, 0.95f, 0f);
        [HideInInspector] public float UpperArmLen = 0.285f;
        [HideInInspector] public float ForearmLen = 0.265f;
        [HideInInspector] public float ThighLen = 0.435f;
        [HideInInspector] public float ShinLen = 0.435f;

        public Transform[] GetBoneArray()
        {
            return new[]
            {
                Hips, Spine, Chest, Neck, Head,           // 0..4
                ClavicleL, UpperArmL, ForearmL, HandL,    // 5..8
                ThumbL, IndexL, MiddleL, RingPinkyL,      // 9..12
                ClavicleR, UpperArmR, ForearmR, HandR,    // 13..16
                ThumbR, IndexR, MiddleR, RingPinkyR,      // 17..20
                ThighL, ShinL, FootL, ToeL,               // 21..24
                ThighR, ShinR, FootR, ToeR                // 25..28
            };
        }

        public static CastSkeleton CreateRig(Transform parent, string rigName, float heightScale = 1.0f, float eyeLocalY = 0.065f, float eyeLocalZ = 0.115f)
        {
            var go = new GameObject(rigName);
            go.transform.SetParent(parent, false);
            var sk = go.AddComponent<CastSkeleton>();
            sk.BuildHierarchy(heightScale, eyeLocalY, eyeLocalZ);
            return sk;
        }

        public void BuildHierarchy(float heightScale = 1.0f, float eyeLocalY = 0.065f, float eyeLocalZ = 0.115f)
        {
            float s = Mathf.Clamp(heightScale, 0.92f, 1.06f);
            HipsRestPos = new Vector3(0f, 0.95f * s, 0f);
            UpperArmLen = 0.285f * s;
            ForearmLen = 0.265f * s;
            ThighLen = 0.435f * s;
            ShinLen = 0.435f * s;

            Hips = MakeBone("Hips", transform, HipsRestPos);
            Spine = MakeBone("Spine", Hips, new Vector3(0f, 0.13f * s, 0f));
            Chest = MakeBone("Chest", Spine, new Vector3(0f, 0.24f * s, 0f));
            Neck = MakeBone("Neck", Chest, new Vector3(0f, 0.18f * s, 0.01f * s));
            Head = MakeBone("Head", Neck, new Vector3(0f, 0.095f * s, 0.01f * s));

            HeadSocket = MakeBone("HeadSocket", Head, Vector3.zero);
            EyesAnchor = MakeBone("EyesAnchor", Head, new Vector3(0f, eyeLocalY, eyeLocalZ));

            // Left arm (-X in Unity left-handed facing +Z)
            ClavicleL = MakeBone("ClavicleL", Chest, new Vector3(-0.06f * s, 0.145f * s, 0.005f * s));
            UpperArmL = MakeBone("UpperArmL", ClavicleL, new Vector3(-0.135f * s, -0.015f * s, -0.005f * s));
            ForearmL = MakeBone("ForearmL", UpperArmL, new Vector3(0f, -UpperArmLen, 0f));
            HandL = MakeBone("HandL", ForearmL, new Vector3(0f, -ForearmLen, 0f));
            ThumbL = MakeBone("ThumbL", HandL, new Vector3(0.020f * s, -0.026f * s, 0.032f * s));
            IndexL = MakeBone("IndexL", HandL, new Vector3(0.010f * s, -0.072f * s, 0.024f * s));
            MiddleL = MakeBone("MiddleL", HandL, new Vector3(0.002f * s, -0.078f * s, 0.006f * s));
            RingPinkyL = MakeBone("RingPinkyL", HandL, new Vector3(-0.008f * s, -0.072f * s, -0.014f * s));
            HandSocketL = MakeBone("HandSocketL", HandL, new Vector3(0.015f * s, -0.065f * s, 0.015f * s));
            WatchSocketL = MakeBone("WatchSocketL", ForearmL, new Vector3(0f, -ForearmLen + 0.038f * s, 0f));
            CuffSocketL = MakeBone("CuffSocketL", ForearmL, new Vector3(0f, -ForearmLen + 0.022f * s, 0f));

            // Right arm (+X in Unity left-handed facing +Z)
            ClavicleR = MakeBone("ClavicleR", Chest, new Vector3(0.06f * s, 0.145f * s, 0.005f * s));
            UpperArmR = MakeBone("UpperArmR", ClavicleR, new Vector3(0.135f * s, -0.015f * s, -0.005f * s));
            ForearmR = MakeBone("ForearmR", UpperArmR, new Vector3(0f, -UpperArmLen, 0f));
            HandR = MakeBone("HandR", ForearmR, new Vector3(0f, -ForearmLen, 0f));
            ThumbR = MakeBone("ThumbR", HandR, new Vector3(-0.020f * s, -0.026f * s, 0.032f * s));
            IndexR = MakeBone("IndexR", HandR, new Vector3(-0.010f * s, -0.072f * s, 0.024f * s));
            MiddleR = MakeBone("MiddleR", HandR, new Vector3(-0.002f * s, -0.078f * s, 0.006f * s));
            RingPinkyR = MakeBone("RingPinkyR", HandR, new Vector3(0.008f * s, -0.072f * s, -0.014f * s));
            HandSocketR = MakeBone("HandSocketR", HandR, new Vector3(-0.015f * s, -0.065f * s, 0.015f * s));
            CuffSocketR = MakeBone("CuffSocketR", ForearmR, new Vector3(0f, -ForearmLen + 0.022f * s, 0f));

            // Legs (sole lands at y = 0.000: Hips 0.95 - Thigh 0.435 - Shin 0.435 - FootAnkle 0.08 = 0.000)
            ThighL = MakeBone("ThighL", Hips, new Vector3(-0.098f * s, 0f, 0f));
            ShinL = MakeBone("ShinL", ThighL, new Vector3(0f, -ThighLen, 0f));
            FootL = MakeBone("FootL", ShinL, new Vector3(0f, -ShinLen, 0f));
            ToeL = MakeBone("ToeL", FootL, new Vector3(0f, -0.045f * s, 0.135f * s));

            ThighR = MakeBone("ThighR", Hips, new Vector3(0.098f * s, 0f, 0f));
            ShinR = MakeBone("ShinR", ThighR, new Vector3(0f, -ThighLen, 0f));
            FootR = MakeBone("FootR", ShinR, new Vector3(0f, -ShinLen, 0f));
            ToeR = MakeBone("ToeR", FootR, new Vector3(0f, -0.045f * s, 0.135f * s));
        }

        private static Transform MakeBone(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            return go.transform;
        }

        public void ResetToBindPose()
        {
            if (!Hips) return;
            Hips.localPosition = HipsRestPos;
            Hips.localRotation = Quaternion.identity;
            Spine.localRotation = Quaternion.identity;
            Chest.localRotation = Quaternion.identity;
            Neck.localRotation = Quaternion.identity;
            Head.localRotation = Quaternion.identity;

            ClavicleL.localRotation = Quaternion.identity;
            UpperArmL.localRotation = Quaternion.identity;
            ForearmL.localRotation = Quaternion.identity;
            HandL.localRotation = Quaternion.identity;

            ClavicleR.localRotation = Quaternion.identity;
            UpperArmR.localRotation = Quaternion.identity;
            ForearmR.localRotation = Quaternion.identity;
            HandR.localRotation = Quaternion.identity;

            ThighL.localRotation = Quaternion.identity;
            ShinL.localRotation = Quaternion.identity;
            FootL.localRotation = Quaternion.identity;
            ToeL.localRotation = Quaternion.identity;

            ThighR.localRotation = Quaternion.identity;
            ShinR.localRotation = Quaternion.identity;
            FootR.localRotation = Quaternion.identity;
            ToeR.localRotation = Quaternion.identity;

            SetHandPose(true, HandPoseType.Relaxed);
            SetHandPose(false, HandPoseType.Relaxed);
        }

        /// <summary>
        /// Natural breathing: subtle ribcage expansion, gentle clavicle lift, and slight head counter-stabilization.
        /// </summary>
        public void ApplyBreathing(float time, float rateHz = 0.28f, float intensity = 1.0f, float phaseOffset = 0f)
        {
            float raw = Mathf.Sin((time * rateHz * Mathf.PI * 2f) + phaseOffset);
            // Asymmetric human breath curve: inhale slightly sharper than exhale
            float breath = raw > 0f ? Mathf.Pow(raw, 0.85f) : -Mathf.Pow(-raw, 1.15f);
            float chestPitch = -1.25f * intensity * breath;
            Chest.localRotation *= Quaternion.Euler(chestPitch, 0f, 0f);
            ClavicleL.localRotation *= Quaternion.Euler(0f, 0f, -1.35f * intensity * breath);
            ClavicleR.localRotation *= Quaternion.Euler(0f, 0f, 1.35f * intensity * breath);
            // Subtle head stabilization counter-pitch so gaze stays level while breathing
            Head.localRotation *= Quaternion.Euler(0.45f * intensity * breath, 0f, 0f);
        }

        /// <summary>
        /// Rotate upper chest (15% on wide turns), neck (35%), and head (65%) cleanly within anatomical joint limits.
        /// Positive yaw looks right (+X), positive pitch looks down, positive roll tilts right.
        /// </summary>
        public void ApplyHeadLook(float yawDeg, float pitchDeg, float rollDeg = 0f, float spineShare = 0.14f)
        {
            yawDeg = Mathf.Clamp(yawDeg, -72f, 72f);
            pitchDeg = Mathf.Clamp(pitchDeg, -36f, 40f);
            rollDeg = Mathf.Clamp(rollDeg, -22f, 22f);

            float sYaw = yawDeg * Mathf.Clamp(spineShare, 0f, 0.25f);
            float remYaw = yawDeg - sYaw;

            if (Mathf.Abs(sYaw) > 0.01f)
                Chest.localRotation *= Quaternion.Euler(0f, sYaw, 0f);

            Neck.localRotation = Quaternion.Euler(pitchDeg * 0.36f, remYaw * 0.38f, rollDeg * 0.35f);
            Head.localRotation = Quaternion.Euler(pitchDeg * 0.64f, remYaw * 0.62f, rollDeg * 0.65f);
        }

        /// <summary>
        /// Apply realistic seated pose aligned to a vehicle seat hip socket, keeping knees clear of dashboard.
        /// </summary>
        public void ApplySeatedPose(float spineLeanDeg = -6f, float spineTwistDeg = 0f, float kneeSpreadDeg = 8.5f, float kneeBendDeg = 86f)
        {
            ResetToBindPose();
            Hips.localPosition = new Vector3(0f, 0.06f, 0f);
            Hips.localRotation = Quaternion.Euler(-4f, 0f, 0f);
            Spine.localRotation = Quaternion.Euler(spineLeanDeg * 0.55f, spineTwistDeg * 0.45f, 0f);
            Chest.localRotation = Quaternion.Euler(spineLeanDeg * 0.45f, spineTwistDeg * 0.55f, 0f);

            // Thighs slightly angled down into seat cushion so knees stay well below sedan dashboard (z = 0.84)
            ThighL.localRotation = Quaternion.Euler(-80f, -kneeSpreadDeg, -3f);
            ShinL.localRotation = Quaternion.Euler(kneeBendDeg, 0f, 0f);
            FootL.localRotation = Quaternion.Euler(6f, 0f, 0f);

            ThighR.localRotation = Quaternion.Euler(-80f, kneeSpreadDeg, 3f);
            ShinR.localRotation = Quaternion.Euler(kneeBendDeg, 0f, 0f);
            FootR.localRotation = Quaternion.Euler(6f, 0f, 0f);

            // Default resting arms on lap before IK overrides
            UpperArmL.localRotation = Quaternion.Euler(-22f, 8f, -10f);
            ForearmL.localRotation = Quaternion.Euler(-58f, 0f, 0f);
            UpperArmR.localRotation = Quaternion.Euler(-22f, -8f, 10f);
            ForearmR.localRotation = Quaternion.Euler(-58f, 0f, 0f);
        }

        /// <summary>
        /// Analytical 2-bone IK solver for arms (bone rest axis is local -Y, bend pole toward elbow hint).
        /// </summary>
        public void SolveArmIK(bool isLeft, Vector3 targetWorld, Vector3 elbowPoleWorld, Quaternion? handRotWorld = null, float weight = 1f)
        {
            Transform upper = isLeft ? UpperArmL : UpperArmR;
            Transform lower = isLeft ? ForearmL : ForearmR;
            Transform hand = isLeft ? HandL : HandR;
            Transform clav = isLeft ? ClavicleL : ClavicleR;

            if (!upper || !lower || !hand || weight <= 0.001f) return;

            // Gentle clavicle elevation/protraction toward target (clamped conservatively so deltoids never pinch)
            Vector3 toTargetChest = Chest.InverseTransformPoint(targetWorld);
            float clavLift = Mathf.Clamp((toTargetChest.y - 0.04f) * 20f, -6f, 12f);
            float clavFwd = Mathf.Clamp((toTargetChest.z - 0.14f) * 18f, -8f, 12f);
            clav.localRotation = Quaternion.Slerp(
                clav.localRotation,
                Quaternion.Euler(0f, isLeft ? clavFwd : -clavFwd, isLeft ? -clavLift : clavLift),
                weight * 0.65f
            );

            SolveTwoBoneDownY(upper, lower, hand, UpperArmLen, ForearmLen, targetWorld, elbowPoleWorld, weight);

            if (handRotWorld.HasValue)
            {
                hand.rotation = Quaternion.Slerp(hand.rotation, handRotWorld.Value, weight);
            }
        }

        /// <summary>
        /// Analytical 2-bone IK solver for legs (bone rest axis is local -Y, knee pole toward +Z).
        /// </summary>
        public void SolveLegIK(bool isLeft, Vector3 footTargetWorld, Vector3 kneePoleWorld, Quaternion? footRotWorld = null, float weight = 1f)
        {
            Transform upper = isLeft ? ThighL : ThighR;
            Transform lower = isLeft ? ShinL : ShinR;
            Transform foot = isLeft ? FootL : FootR;
            if (!upper || !lower || !foot || weight <= 0.001f) return;

            SolveTwoBoneDownY(upper, lower, foot, ThighLen, ShinLen, footTargetWorld, kneePoleWorld, weight);

            if (footRotWorld.HasValue)
            {
                foot.rotation = Quaternion.Slerp(foot.rotation, footRotWorld.Value, weight);
            }
        }

        /// <summary>
        /// Analytical 2-bone IK where both upper and lower bones extend along local -Y.
        /// </summary>
        public static void SolveTwoBoneDownY(
            Transform upper, Transform lower, Transform end,
            float lenA, float lenB, Vector3 targetWorld, Vector3 poleWorld, float weight)
        {
            Vector3 rootPos = upper.position;
            Vector3 toTarget = targetWorld - rootPos;
            float maxReach = (lenA + lenB) * 0.994f;
            float minReach = Mathf.Abs(lenA - lenB) + 0.02f;
            float dist = Mathf.Clamp(toTarget.magnitude, minReach, maxReach);
            if (dist < 1e-4f) return;

            Vector3 dir = toTarget.normalized;
            Vector3 poleDir = poleWorld - rootPos;
            Vector3 planeNormal = Vector3.Cross(dir, poleDir);
            if (planeNormal.sqrMagnitude < 1e-5f)
            {
                planeNormal = Vector3.Cross(dir, Vector3.up);
                if (planeNormal.sqrMagnitude < 1e-5f) planeNormal = Vector3.right;
            }
            planeNormal.Normalize();
            Vector3 bendDir = Vector3.Cross(planeNormal, dir).normalized;
            if (Vector3.Dot(bendDir, poleDir) < 0f) bendDir = -bendDir;

            float cosA = Mathf.Clamp((lenA * lenA + dist * dist - lenB * lenB) / (2f * lenA * dist), -1f, 1f);
            float sinA = Mathf.Sqrt(Mathf.Max(0f, 1f - cosA * cosA));

            Vector3 elbowPos = rootPos + dir * (lenA * cosA) + bendDir * (lenA * sinA);
            Vector3 upperAxis = (elbowPos - rootPos).normalized;
            Vector3 lowerAxis = (rootPos + dir * dist - elbowPos).normalized;

            Vector3 upperFwd = Vector3.Cross(upperAxis, planeNormal).normalized;
            if (Vector3.Dot(upperFwd, bendDir) < 0f) upperFwd = -upperFwd;
            Quaternion targetUpperRot = Quaternion.LookRotation(upperFwd, -upperAxis);

            Vector3 lowerFwd = Vector3.Cross(lowerAxis, planeNormal).normalized;
            if (Vector3.Dot(lowerFwd, bendDir) < 0f) lowerFwd = -lowerFwd;
            Quaternion targetLowerRot = Quaternion.LookRotation(lowerFwd, -lowerAxis);

            upper.rotation = Quaternion.Slerp(upper.rotation, targetUpperRot, weight);
            lower.rotation = Quaternion.Slerp(lower.rotation, targetLowerRot, weight);
        }

        /// <summary>
        /// Articulate fingers for convincing hand contact on steering wheels, glass, latches, weapons, props, and tools.
        /// </summary>
        public void SetHandPose(bool isLeft, HandPoseType pose)
        {
            ApplyHandPoseToTransforms(
                isLeft,
                isLeft ? ThumbL : ThumbR,
                isLeft ? IndexL : IndexR,
                isLeft ? MiddleL : MiddleR,
                isLeft ? RingPinkyL : RingPinkyR,
                pose);
        }

        public static void ApplyHandPoseToTransforms(
            bool isLeft, Transform thumb, Transform index, Transform middle, Transform rp, HandPoseType pose)
        {
            if (!thumb || !index || !middle || !rp) return;

            float side = isLeft ? 1f : -1f; // curl inward toward palm (+X for left hand, -X for right hand)
            float tCurl = 18f, iCurl = 22f, mCurl = 28f, rCurl = 34f;
            float tSpread = 16f;
            float iSpreadY = 0f;

            switch (pose)
            {
                case HandPoseType.Relaxed:
                    tCurl = 16f; iCurl = 20f; mCurl = 26f; rCurl = 32f; tSpread = 16f;
                    break;
                case HandPoseType.Fist:
                case HandPoseType.KnockFist:
                    tCurl = 62f; iCurl = 86f; mCurl = 90f; rCurl = 92f; tSpread = 24f;
                    break;
                case HandPoseType.GripSteering:
                case HandPoseType.HoldCase:
                    tCurl = 46f; iCurl = 68f; mCurl = 72f; rCurl = 76f; tSpread = 22f;
                    break;
                case HandPoseType.DoorLatch:
                    tCurl = 30f; iCurl = 52f; mCurl = 56f; rCurl = 60f; tSpread = 18f;
                    break;
                case HandPoseType.Pistol:
                    tCurl = 42f; iCurl = 22f; mCurl = 78f; rCurl = 84f; tSpread = 20f;
                    break;
                case HandPoseType.RifleSupport:
                    tCurl = 34f; iCurl = 46f; mCurl = 52f; rCurl = 56f; tSpread = 28f;
                    break;
                case HandPoseType.FlatGlassWipe:
                case HandPoseType.OpenPalm:
                    tCurl = 6f; iCurl = 4f; mCurl = 6f; rCurl = 8f; tSpread = 24f;
                    break;
                case HandPoseType.Cuffed:
                    tCurl = 22f; iCurl = 34f; mCurl = 40f; rCurl = 46f; tSpread = 14f;
                    break;
                case HandPoseType.Pointing:
                case HandPoseType.PressButton:
                    tCurl = 50f; iCurl = 5f; mCurl = 80f; rCurl = 86f; tSpread = 18f;
                    break;
                case HandPoseType.WatchCheck:
                    tCurl = 12f; iCurl = 14f; mCurl = 18f; rCurl = 22f; tSpread = 16f;
                    break;
                case HandPoseType.TorchGrip:
                    // Cylindrical grip around flashlight body with thumb resting on top tail/side switch
                    tCurl = 18f; iCurl = 72f; mCurl = 76f; rCurl = 80f; tSpread = 10f;
                    break;
                case HandPoseType.RadioGrip:
                    // Cupped grip around 2006 handheld radio with thumb poised on PTT button
                    tCurl = 28f; iCurl = 64f; mCurl = 70f; rCurl = 74f; tSpread = 16f;
                    break;
                case HandPoseType.BandageWrap:
                    // Soft pinching fingers holding gauze roll / pressing compress
                    tCurl = 34f; iCurl = 42f; mCurl = 36f; rCurl = 30f; tSpread = 22f;
                    break;
                case HandPoseType.CrowbarGrip:
                    // Heavy steel shaft grip, locked thumb & tight knuckles
                    tCurl = 66f; iCurl = 82f; mCurl = 86f; rCurl = 88f; tSpread = 14f;
                    break;
            }

            thumb.localRotation = Quaternion.Euler(tSpread, side * tCurl * 0.35f, side * tCurl * 0.65f);
            index.localRotation = Quaternion.Euler(0f, iSpreadY, side * iCurl);
            middle.localRotation = Quaternion.Euler(0f, 0f, side * mCurl);
            rp.localRotation = Quaternion.Euler(0f, 0f, side * rCurl);
        }

        /// <summary>
        /// Drive full-body bipedal locomotion (idle weight shift, walk, jog, sprint, turn banking)
        /// with grounded foot height, natural hip roll, and realistic weight transfer.
        /// </summary>
        public void ApplyLocomotion(float time, float speedMps, float turnRateDegPerSec, bool crouch = false, bool alert = false, float cadenceScale = 1.0f)
        {
            ResetToBindPose();

            float walkBlend = Mathf.Clamp01(speedMps / 1.75f);
            float runBlend = Mathf.Clamp01((speedMps - 2.2f) / 2.8f);
            float crouchT = crouch ? 1f : 0f;

            float strideFreq = Mathf.Lerp(1.62f, 2.80f, runBlend) * Mathf.Clamp(cadenceScale, 0.78f, 1.25f);
            float phase = time * strideFreq * Mathf.PI * 2f;

            float hipDrop = crouchT * 0.24f + walkBlend * (0.014f + runBlend * 0.024f) * (1f - Mathf.Abs(Mathf.Cos(phase)));
            float hipSway = Mathf.Sin(phase) * (0.020f * walkBlend + 0.007f * (1f - walkBlend));
            float forwardLean = (walkBlend * 4.5f + runBlend * 10.5f) + crouchT * 14f + (alert ? 4f : 0f);
            float bankRoll = Mathf.Clamp(-turnRateDegPerSec * 0.08f, -10f, 10f) * walkBlend;

            Hips.localPosition = HipsRestPos + new Vector3(hipSway, -hipDrop, 0f);
            Hips.localRotation = Quaternion.Euler(forwardLean * 0.35f, Mathf.Sin(phase) * 6.5f * walkBlend, bankRoll);
            Spine.localRotation = Quaternion.Euler(forwardLean * 0.35f, -Mathf.Sin(phase) * 4.5f * walkBlend, 0f);
            Chest.localRotation = Quaternion.Euler(forwardLean * 0.30f, -Mathf.Sin(phase) * 7.5f * walkBlend, 0f);

            if (walkBlend > 0.03f)
            {
                float strideAmp = Mathf.Lerp(25f, 52f, runBlend) * walkBlend;
                float kneeLift = Mathf.Lerp(30f, 70f, runBlend) * walkBlend;

                float sL = Mathf.Sin(phase);
                float liftL = Mathf.Max(0f, Mathf.Cos(phase));
                ThighL.localRotation = Quaternion.Euler(-sL * strideAmp - crouchT * 32f, -3f, -2f);
                ShinL.localRotation = Quaternion.Euler(liftL * kneeLift + crouchT * 52f + 5f, 0f, 0f);
                FootL.localRotation = Quaternion.Euler(sL * 13f - liftL * 11f, 0f, 0f);

                float sR = -sL;
                float liftR = Mathf.Max(0f, -Mathf.Cos(phase));
                ThighR.localRotation = Quaternion.Euler(-sR * strideAmp - crouchT * 32f, 3f, 2f);
                ShinR.localRotation = Quaternion.Euler(liftR * kneeLift + crouchT * 52f + 5f, 0f, 0f);
                FootR.localRotation = Quaternion.Euler(sR * 13f - liftR * 11f, 0f, 0f);

                // Opposite arm swing with relaxed wrist drag
                float armSwing = Mathf.Lerp(20f, 54f, runBlend) * walkBlend;
                float elbowBend = Mathf.Lerp(15f, 74f, runBlend);
                UpperArmL.localRotation = Quaternion.Euler(-sR * armSwing, 0f, -7f);
                ForearmL.localRotation = Quaternion.Euler(-elbowBend - Mathf.Max(0f, sR) * 22f, 0f, 0f);
                UpperArmR.localRotation = Quaternion.Euler(-sL * armSwing, 0f, 7f);
                ForearmR.localRotation = Quaternion.Euler(-elbowBend - Mathf.Max(0f, sL) * 22f, 0f, 0f);
            }
            else
            {
                // Alive idle stance: asymmetric weight shift & natural shoulder drop
                float shift = Mathf.Sin(time * 0.52f) * 0.014f;
                Hips.localPosition = HipsRestPos + new Vector3(shift, -crouchT * 0.24f, 0f);
                Hips.localRotation = Quaternion.Euler(0f, Mathf.Sin(time * 0.31f) * 1.8f, -shift * 80f);
                ThighL.localRotation = Quaternion.Euler(-crouchT * 34f, -5f, -2f);
                ShinL.localRotation = Quaternion.Euler(crouchT * 58f + 3f, 0f, 0f);
                ThighR.localRotation = Quaternion.Euler(-crouchT * 34f, 5f, 2f);
                ShinR.localRotation = Quaternion.Euler(crouchT * 58f + 3f, 0f, 0f);

                UpperArmL.localRotation = Quaternion.Euler(alert ? -32f : 3f, 0f, -8f);
                ForearmL.localRotation = Quaternion.Euler(alert ? -60f : -14f, 0f, 0f);
                UpperArmR.localRotation = Quaternion.Euler(alert ? -40f : 2f, 0f, 8f);
                ForearmR.localRotation = Quaternion.Euler(alert ? -66f : -14f, 0f, 0f);
            }

            ApplyBreathing(time, alert ? 0.52f : 0.28f, alert ? 1.35f : 1.0f);
        }

        /// <summary>
        /// Grounded Down / incapacitated pose for guards and civilians when Animator Down == true.
        /// </summary>
        public void ApplyDownPose(float progress01)
        {
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress01));
            ResetToBindPose();
            Hips.localPosition = Vector3.Lerp(HipsRestPos, new Vector3(0f, 0.14f, -0.18f), t);
            Hips.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(-84f, 14f, 18f), t);
            Spine.localRotation = Quaternion.Euler(10f * t, -8f * t, 0f);
            Chest.localRotation = Quaternion.Euler(8f * t, -6f * t, 0f);
            Head.localRotation = Quaternion.Euler(-16f * t, 28f * t, 14f * t);

            UpperArmL.localRotation = Quaternion.Euler(-22f * t, 15f * t, -58f * t);
            ForearmL.localRotation = Quaternion.Euler(-38f * t, 0f, 0f);
            UpperArmR.localRotation = Quaternion.Euler(-30f * t, -20f * t, 48f * t);
            ForearmR.localRotation = Quaternion.Euler(-28f * t, 0f, 0f);

            ThighL.localRotation = Quaternion.Euler(-18f * t, -14f * t, -10f * t);
            ShinL.localRotation = Quaternion.Euler(34f * t, 0f, 0f);
            ThighR.localRotation = Quaternion.Euler(-8f * t, 12f * t, 8f * t);
            ShinR.localRotation = Quaternion.Euler(14f * t, 0f, 0f);
        }
    }
}
