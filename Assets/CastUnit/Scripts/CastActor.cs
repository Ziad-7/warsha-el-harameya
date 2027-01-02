using UnityEngine;

namespace Harameya.Cast
{
    /// <summary>
    /// Complete rigged character actor combining CastSkeleton, SkinnedMeshRenderer body,
    /// SkinnedMeshRenderer scanned head with 10 BlendShapes, CastFacialPerformance, and accessories.
    /// </summary>
    public class CastActor : MonoBehaviour
    {
        public string CharacterName;
        public CastSkeleton Skeleton;
        public CastFacialPerformance Facial;
        public SkinnedMeshRenderer BodyRenderer;
        public SkinnedMeshRenderer HeadRenderer;
        public HandcuffBridge Handcuffs;

        public Vector3 EyeLocalOffset = new Vector3(0f, 0.065f, 0.115f);

        private bool _visible = true;

        public void SetBodyVisible(bool visible, bool headVisible = true)
        {
            _visible = visible;
            if (BodyRenderer) BodyRenderer.enabled = visible;
            if (HeadRenderer) HeadRenderer.enabled = headVisible;
        }

        public bool IsVisible => _visible;

        /// <summary>
        /// Align the seated actor inside a vehicle in WORLD SPACE (without reparenting away from CastDirector)
        /// so their EyesAnchor lands at the exact desiredHeadLocalInVehicle coordinate with zero roof/dash clipping.
        /// </summary>
        public void SeatInVehicle(
            Transform vehicleRoot,
            Vector3 desiredHeadLocalInVehicle,
            float bodyYawLocalDeg,
            float spineLeanDeg,
            float spineTwistDeg,
            float kneeSpreadDeg = 9f,
            float kneeBendDeg = 82f,
            bool footwell = true)
        {
            if (!vehicleRoot || !Skeleton) return;

            Quaternion targetWorldRot = vehicleRoot.rotation * Quaternion.Euler(0f, bodyYawLocalDeg, 0f);
            transform.SetPositionAndRotation(vehicleRoot.position, targetWorldRot);

            Skeleton.ApplySeatedPose(spineLeanDeg, spineTwistDeg, kneeSpreadDeg, kneeBendDeg);
            // A car seat is low: knees up, shins reaching into the footwell, so the soles rest on the floor of the cabin.
            for (int side = -1; footwell && side <= 1; side += 2)
            {
                (side < 0 ? Skeleton.ThighL : Skeleton.ThighR).localRotation = Quaternion.Euler(-99f, side * kneeSpreadDeg, side * 3f);
                (side < 0 ? Skeleton.ShinL : Skeleton.ShinR).localRotation = Quaternion.Euler(41f, 0f, 0f);
                (side < 0 ? Skeleton.FootL : Skeleton.FootR).localRotation = Quaternion.Euler(34f, 0f, 0f);
            }

            Vector3 desiredWorldEye = vehicleRoot.TransformPoint(desiredHeadLocalInVehicle);
            Vector3 curWorldEye = Skeleton.EyesAnchor.position;
            transform.position += (desiredWorldEye - curWorldEye);
        }

        /// <summary>
        /// Orient neck & head within anatomical joint limits.
        /// </summary>
        public void ApplyHeadLookWithLead(float yawDeg, float pitchDeg, float rollDeg = 0f)
        {
            if (!Skeleton) return;
            Skeleton.ApplyHeadLook(yawDeg, pitchDeg, rollDeg);
        }
    }
}
