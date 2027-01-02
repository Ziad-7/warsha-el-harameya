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
        CrowbarGrip,
        // Phase 3 handset (left hand cradles, right thumb reaches the keypad)
        HandsetCradle,
        HandsetThumb
    }

    /// <summary>
    /// 29-bone humanoid rig, plus appended finger and forearm-twist joints, with analytical 2-bone Arm/Leg IK, anatomical joint limits,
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

        [Header("Appended joints (null on crowd rigs)")]
        public Transform TwistL;
        public Transform TwistR;
        public CastHand LeftHand = new CastHand { Left = true };
        public CastHand RightHand = new CastHand();
        public Transform[] ExtraBones = new Transform[0];

        // Rest local positions (stored for deterministic pose resets)
        [HideInInspector] public Vector3 HipsRestPos = new Vector3(0f, 0.95f, 0f);
        [HideInInspector] public float UpperArmLen = 0.285f;
        [HideInInspector] public float ForearmLen = 0.265f;
        [HideInInspector] public float ThighLen = 0.435f;
        [HideInInspector] public float ShinLen = 0.435f;
        [HideInInspector] public float Scale = 1f;
        [HideInInspector] public float Heel;       // metres the shoe lifts the ankle

        [Header("How this person stands")]
        [Range(-1, 1)] public float Lean;          // + weight on the right leg
        [Range(-1, 1)] public float Slouch;        // + rounded back, - chest out
        [Range(0, 1)] public float ArmsOut;        // heavier build carries the arms wider
        public float Rhythm;

        public Transform[] GetBoneArray()
        {
            var core = new[]
            {
                Hips, Spine, Chest, Neck, Head,           // 0..4
                ClavicleL, UpperArmL, ForearmL, HandL,    // 5..8
                ThumbL, IndexL, MiddleL, RingPinkyL,      // 9..12
                ClavicleR, UpperArmR, ForearmR, HandR,    // 13..16
                ThumbR, IndexR, MiddleR, RingPinkyR,      // 17..20
                ThighL, ShinL, FootL, ToeL,               // 21..24
                ThighR, ShinR, FootR, ToeR                // 25..28
            };
            var all = new System.Collections.Generic.List<Transform>(core);
            foreach (var b in ExtraBones) if (b) all.Add(b);
            return all.ToArray();
        }

        /// <summary>Joint offsets of one tailored body. Crowd templates swap these together with the mesh, so a small woman is not stretched onto a docker's shoulders.</summary>
        [System.Serializable]
        public class Fit { public Vector3[] Local; public float Scale = 1, Heel, UpperArm, Forearm, Thigh, Shin; public Vector3 Hips; }
        public Fit Measure()
        {
            var b = GetBoneArray(); var f = new Fit { Local = new Vector3[b.Length], Scale = Scale, Heel = Heel, UpperArm = UpperArmLen, Forearm = ForearmLen, Thigh = ThighLen, Shin = ShinLen, Hips = HipsRestPos };
            for (int i = 0; i < b.Length; i++) f.Local[i] = b[i].localPosition; return f;
        }
        public void Wear(Fit f)
        {
            if (f?.Local == null) return; var b = GetBoneArray(); if (b.Length != f.Local.Length) return;
            for (int i = 0; i < b.Length; i++) b[i].localPosition = f.Local[i];
            Scale = f.Scale; Heel = f.Heel; UpperArmLen = f.UpperArm; ForearmLen = f.Forearm; ThighLen = f.Thigh; ShinLen = f.Shin; HipsRestPos = f.Hips;
        }

        /// <summary>
        /// Builds the joints from tailored body data. `fingers` adds the middle and end joints; the crowd skips them.
        /// </summary>
        public void BuildHierarchy(CastRigData d, Vector3 eye, bool fingers)
        {
            Scale = d.Scale;
            Vector3 At(string n) => d.Rest[d.Find(n)];
            Transform Bone(string n, Transform parent, string from) => MakeBone(n, parent, from == null ? At(n) : At(n) - At(from));
            HipsRestPos = At("Hips");
            UpperArmLen = At("UpperArmL").y - At("ForearmL").y;
            ForearmLen = At("ForearmL").y - At("HandL").y;
            ThighLen = At("ThighL").y - At("ShinL").y;
            ShinLen = At("ShinL").y - At("FootL").y;
            Heel = Mathf.Max(0, At("FootL").y - .08f * Scale);

            Hips = Bone("Hips", transform, null);
            Spine = Bone("Spine", Hips, "Hips");
            Chest = Bone("Chest", Spine, "Spine");
            Neck = Bone("Neck", Chest, "Chest");
            Head = Bone("Head", Neck, "Neck");
            var back = new Vector3(0, 0, -d.HeadBack);
            HeadSocket = MakeBone("HeadSocket", Head, back);
            EyesAnchor = MakeBone("EyesAnchor", Head, eye + back);

            ClavicleL = Bone("ClavicleL", Chest, "Chest"); UpperArmL = Bone("UpperArmL", ClavicleL, "ClavicleL");
            ForearmL = Bone("ForearmL", UpperArmL, "UpperArmL"); HandL = Bone("HandL", ForearmL, "ForearmL");
            ClavicleR = Bone("ClavicleR", Chest, "Chest"); UpperArmR = Bone("UpperArmR", ClavicleR, "ClavicleR");
            ForearmR = Bone("ForearmR", UpperArmR, "UpperArmR"); HandR = Bone("HandR", ForearmR, "ForearmR");
            ThighL = Bone("ThighL", Hips, "Hips"); ShinL = Bone("ShinL", ThighL, "ThighL"); FootL = Bone("FootL", ShinL, "ShinL"); ToeL = Bone("ToeL", FootL, "FootL");
            ThighR = Bone("ThighR", Hips, "Hips"); ShinR = Bone("ShinR", ThighR, "ThighR"); FootR = Bone("FootR", ShinR, "ShinR"); ToeR = Bone("ToeR", FootR, "FootR");

            TwistL = MakeBone("ForearmTwistL", ForearmL, new Vector3(0, -ForearmLen * .5f, 0));
            TwistR = MakeBone("ForearmTwistR", ForearmR, new Vector3(0, -ForearmLen * .5f, 0));
            LeftHand = BuildHand(d, true, HandL, fingers); RightHand = BuildHand(d, false, HandR, fingers);
            ThumbL = LeftHand.Thumb.A; IndexL = LeftHand.Index.A; MiddleL = LeftHand.Middle.A; RingPinkyL = LeftHand.Ring.A;
            ThumbR = RightHand.Thumb.A; IndexR = RightHand.Index.A; MiddleR = RightHand.Middle.A; RingPinkyR = RightHand.Ring.A;

            // Same order as BONES in ArtSource/Cast/fit.py
            ExtraBones = new[]
            {
                TwistL, LeftHand.Thumb.B, LeftHand.Thumb.C, LeftHand.Index.B, LeftHand.Index.C, LeftHand.Middle.B, LeftHand.Middle.C,
                LeftHand.Ring.B, LeftHand.Ring.C, LeftHand.Pinky.A, LeftHand.Pinky.B, LeftHand.Pinky.C,
                TwistR, RightHand.Thumb.B, RightHand.Thumb.C, RightHand.Index.B, RightHand.Index.C, RightHand.Middle.B, RightHand.Middle.C,
                RightHand.Ring.B, RightHand.Ring.C, RightHand.Pinky.A, RightHand.Pinky.B, RightHand.Pinky.C
            };

            float s = Scale;
            HandSocketL = MakeBone("HandSocketL", HandL, new Vector3(0.022f * s, -0.082f * s, 0.008f * s));
            HandSocketR = MakeBone("HandSocketR", HandR, new Vector3(-0.022f * s, -0.082f * s, 0.008f * s));
            WatchSocketL = MakeBone("WatchSocketL", TwistL, new Vector3(0f, -ForearmLen * .5f + 0.030f * s, 0f));
            CuffSocketL = MakeBone("CuffSocketL", TwistL, new Vector3(0f, -ForearmLen * .5f + 0.014f * s, 0f));
            CuffSocketR = MakeBone("CuffSocketR", TwistR, new Vector3(0f, -ForearmLen * .5f + 0.014f * s, 0f));
            ResetToBindPose();
        }

        public static CastHand BuildHand(CastRigData d, bool left, Transform hand, bool fingers)
        {
            string S = left ? "L" : "R";
            int h = d.Find("Hand" + S);
            var inv = Quaternion.Inverse(d.BindRot[h]);
            var o = new CastHand { Left = left };
            CastHand.Finger Make(string a, string b, string c, bool thumb)
            {
                int i = d.Find(a + S), j = d.Find(b + S), k = d.Find(c + S);
                var f = new CastHand.Finger();
                var rel = inv * d.BindRot[i];
                f.A = MakeBone(a + S, hand, inv * (d.BindPos[i] - d.BindPos[h]));
                // Fingers: keep only the sideways spread of the sculpt, drop its relaxed curl. Thumb: keep its full resting direction.
                var dir = rel * Vector3.down;
                f.RestA = thumb ? rel : Quaternion.Euler(-Mathf.Asin(Mathf.Clamp(dir.z / Mathf.Max(.1f, Mathf.Sqrt(dir.y * dir.y + dir.z * dir.z)), -.5f, .5f)) * Mathf.Rad2Deg, 0, 0);
                f.A.localRotation = f.RestA;
                if (!fingers) return f;
                f.B = MakeBone(b + S, f.A, Quaternion.Inverse(d.BindRot[i]) * (d.BindPos[j] - d.BindPos[i]));
                f.C = MakeBone(c + S, f.B, Quaternion.Inverse(d.BindRot[j]) * (d.BindPos[k] - d.BindPos[j]));
                if (thumb) { f.RestB = Quaternion.Inverse(d.BindRot[i]) * d.BindRot[j]; f.RestC = Quaternion.Inverse(d.BindRot[j]) * d.BindRot[k]; }
                return f;
            }
            o.Thumb = Make("Thumb", "Thumb2", "Thumb3", true); o.Index = Make("Index", "Index2", "Index3", false);
            o.Middle = Make("Middle", "Middle2", "Middle3", false); o.Ring = Make("RingPinky", "Ring2", "Ring3", false);
            if (fingers)
            {
                o.Pinky = Make("Pinky", "Pinky2", "Pinky3", false);
                o.IndexTip = MakeBone("IndexTip" + S, o.Index.C, new Vector3((left ? 1 : -1) * .004f, -.024f * d.Scale, 0));
            }
            // The sculpt decides which way its thumb hinge closes: towards the palm and the index finger.
            var probe = o.Thumb.RestA * Quaternion.Euler(0, 0, 20) * Vector3.down - o.Thumb.RestA * Vector3.down;
            o.ThumbSign = Vector3.Dot(probe, new Vector3(left ? 1 : -1, 0, -.6f)) >= 0 ? 1 : -1;
            return o;
        }

        public static Transform MakeBone(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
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

            Neck.localRotation = Quaternion.Euler(Slouch * 4f + pitchDeg * 0.36f, remYaw * 0.38f, rollDeg * 0.35f);
            Head.localRotation = Quaternion.Euler(Slouch * -11f + pitchDeg * 0.64f, remYaw * 0.62f, rollDeg * 0.65f);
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

            float size = transform.lossyScale.y;
            SolveTwoBoneDownY(upper, lower, hand, UpperArmLen * size, ForearmLen * size, targetWorld, elbowPoleWorld, weight);

            if (handRotWorld.HasValue)
            {
                hand.rotation = Quaternion.Slerp(hand.rotation, handRotWorld.Value, weight);
            }
            SyncTwist(isLeft);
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

            float size = transform.lossyScale.y;
            SolveTwoBoneDownY(upper, lower, foot, ThighLen * size, ShinLen * size, footTargetWorld, kneePoleWorld, weight);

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
            float maxReach = (lenA + lenB) * 0.997f;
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

        /// <summary>Articulated grip for wheels, glass, latches, weapons, tools and the handset.</summary>
        public void SetHandPose(bool isLeft, HandPoseType pose)
        {
            (isLeft ? LeftHand : RightHand).Apply(pose);
            SyncTwist(isLeft);
        }

        /// <summary>Hand rotation from the direction the fingers point and the side the thumb is on.</summary>
        public static Quaternion Aim(Vector3 fingers, Vector3 thumb) => Quaternion.LookRotation(Vector3.ProjectOnPlane(thumb, fingers), -fingers);

        /// <summary>Where the wrist has to be so that the closed fingers wrap `held` instead of the wrist sitting inside the prop.</summary>
        public static Vector3 WristFor(bool left, Quaternion hand, Vector3 held, float thickness = .030f, float reach = .080f) =>
            held - hand * new Vector3(left ? thickness : -thickness, -reach, .002f);

        public void SyncTwist(bool isLeft) => CastHand.Twist(isLeft ? HandL : HandR, isLeft ? TwistL : TwistR);

        float _stride, _strideTime = -1f;

        /// <summary>
        /// Walk, run, crouch and idle with planted feet. The stance foot travels back exactly as fast as the body moves
        /// forward, so soles do not skate, and the stride accumulates so a change of speed never jumps the legs.
        /// </summary>
        public void ApplyLocomotion(float time, float speedMps, float turnRateDegPerSec, bool crouch = false, bool alert = false, float cadenceScale = 1.0f)
            => ApplyGait(time, 0f, speedMps, turnRateDegPerSec, crouch ? 1f : 0f, alert, cadenceScale);

        public void ApplyGait(float time, float sideMps, float forwardMps, float turnRate, float crouch, bool alert, float cadenceScale = 1f)
        {
            ResetToBindPose();
            float s = Scale, speed = Mathf.Sqrt(sideMps * sideMps + forwardMps * forwardMps);
            float move = Mathf.SmoothStep(0, 1, Mathf.Clamp01(speed / .55f)), run = Mathf.Clamp01((speed - 2.1f) / 2.4f);
            float cadence = Mathf.Lerp(Mathf.Lerp(.74f, 1.08f, Mathf.Clamp01(speed / 1.5f)), 1.55f, run) * Mathf.Clamp(cadenceScale, .78f, 1.25f);
            float step = _strideTime < 0 ? -1 : time - _strideTime;
            _stride = step >= 0 && step < .3f ? _stride + step * cadence : time * cadence + Rhythm;
            _stride = Mathf.Repeat(_stride, 1000f); _strideTime = time;

            float duty = Mathf.Lerp(.62f, .36f, run), half = Mathf.Min(speed * duty / (2 * cadence), .44f * s);
            Vector3 heading = speed > .01f ? new Vector3(sideMps, 0, forwardMps) / speed : Vector3.forward;
            float ph = _stride * Mathf.PI * 2, breath = Mathf.Sin(time * 1.7f + Rhythm * 9);

            // Weight moves over the standing leg before the other one leaves the ground.
            float weight = Mathf.Sin(ph - .55f) * move;
            float settle = (Mathf.Clamp(Lean * .8f + Mathf.Sin(time * .23f + Rhythm * 7) * .55f, -1, 1)) * (1 - move) * (1 - crouch);
            // The body vaults over the planted leg: highest at mid-stance when walking, lowest there when running.
            float vault = half * half * .40f / s * (1 - run), mid = Mathf.Cos((_stride - duty * .5f) * Mathf.PI * 4);
            float drop = .010f + move * (.008f + vault) + run * .045f + crouch * .27f;
            float bob = mid * (vault - run * .028f) * move;
            Hips.localPosition = HipsRestPos + new Vector3(weight * .020f + settle * .034f, (-drop + bob - Mathf.Abs(settle) * .006f) * s, -crouch * .05f * s);
            float lean = move * 2.5f + run * 9f + crouch * 20f + (alert ? 3f : 0f);
            float twist = Mathf.Sin(ph) * Mathf.Lerp(4.5f, 9f, run) * move, bank = Mathf.Clamp(-turnRate * .05f, -8, 8) * move;
            Hips.localRotation = Quaternion.Euler(lean * .45f, twist, bank + weight * 2.2f - settle * 3.6f);
            Spine.localRotation = Quaternion.Euler(lean * .30f + Slouch * 4, -twist * .7f, -weight * 1.6f + settle * 3.2f);
            Chest.localRotation = Quaternion.Euler(lean * .15f + Slouch * 5, -twist * 1.1f, settle * 1.6f - bank * .5f);
            Neck.localRotation = Quaternion.Euler(Slouch * 4 - lean * .3f, 0, 0);
            Head.localRotation = Quaternion.Euler(-Slouch * 11 - lean * .5f, twist * .35f, -settle * 1.2f);

            Leg(true, _stride, duty, half, heading, move, run, crouch, settle);
            Leg(false, _stride + .5f, duty, half, heading, move, run, crouch, settle);

            // Arms swing from the shoulder, elbows follow, hands trail.
            float swing = Mathf.Sin(ph + .25f) * Mathf.Lerp(19, 46, run) * move, open = 5f + ArmsOut * 6f;
            float bend = Mathf.Lerp(Mathf.Lerp(13, 20, move), 78, run), carry = alert ? 1f - move * .5f : 0f;
            void Arm(Transform u, Transform f, Transform h, float d, float sw)
            {
                u.localRotation = Quaternion.Euler(-sw - Slouch * 4 - carry * 10 + breath * .5f, d * (8 + carry * 14), d * (open + carry * 3));
                f.localRotation = Quaternion.Euler(-bend - Mathf.Max(0, sw) * .55f - carry * 34, 0, 0);
                h.localRotation = Quaternion.Euler(Mathf.Clamp(-sw * .18f, -9, 9), d * 12, d * -3);
            }
            Arm(UpperArmL, ForearmL, HandL, -1, -swing); Arm(UpperArmR, ForearmR, HandR, 1, swing);
            var grip = run > .4f ? HandPoseType.HoldCase : carry > .6f ? HandPoseType.Cuffed : HandPoseType.Relaxed;
            SetHandPose(true, grip); SetHandPose(false, grip);
            ApplyBreathing(time, alert ? .46f : .26f, alert ? 1.3f : 1f, Rhythm * 5);
        }

        void Leg(bool left, float cycle, float duty, float half, Vector3 heading, float move, float run, float crouch, float settle)
        {
            float d = left ? -1 : 1, s = Scale, u = Mathf.Repeat(cycle, 1f), along, lift, pitch;
            if (u < duty)
            {
                float t = u / duty; along = half * (1 - 2 * t); lift = 0;
                pitch = Mathf.Lerp(-15 * (1 - run * .7f), 0, Mathf.Clamp01(t / .16f)) + 32 * Mathf.Pow(Mathf.Clamp01((t - .58f) / .42f), 1.6f);
            }
            else
            {
                float t = (u - duty) / (1 - duty), e = t * t * (3 - 2 * t); along = half * (2 * e - 1);
                lift = Mathf.Sin(t * Mathf.PI) * Mathf.Lerp(.055f, .20f, run) * s;
                pitch = Mathf.Lerp(32 + run * 22, -15 * (1 - run * .7f), Mathf.Clamp01(t * 1.25f));
            }
            pitch *= move; lift *= move; along *= move;
            // Rotating around the ball of the foot lifts the ankle; rotating around the heel lowers the toe.
            float rise = pitch > 0 ? Mathf.Sin(pitch * Mathf.Deg2Rad) * .125f * s : -Mathf.Sin(pitch * Mathf.Deg2Rad) * .03f * s;
            float stand = (.082f + Mathf.Max(0, settle * d) * .0f + Mathf.Max(0, -settle * d) * .022f) * (1 - move) + .070f * move + crouch * .03f;
            float ahead = (1 - move) * (Mathf.Max(0, -settle * d) * .07f + crouch * (left ? .17f : -.15f));
            var foot = new Vector3(d * stand * s, .08f * s + Heel + lift + rise, ahead * s) + heading * along;
            float yaw = d * Mathf.Lerp(9 + Mathf.Max(0, -settle * d) * 9, 4, move);
            var root = transform; var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            SolveLegIK(left, root.TransformPoint(foot), (left ? ThighL : ThighR).position + root.TransformDirection(fwd * 2f + Vector3.down * .2f),
                root.rotation * Quaternion.Euler(pitch, yaw, 0));
            (left ? ToeL : ToeR).localRotation = Quaternion.Euler(-Mathf.Max(0, pitch) * (lift > 0 ? .25f : .9f), 0, 0);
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
