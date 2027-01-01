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
        [System.NonSerialized] public GameObject NeckInsert;

        public Vector3 EyeLocalOffset = new Vector3(0f, 0.065f, 0.115f);

        private bool _visible = true;

        public void SetBodyVisible(bool visible, bool headVisible = true)
        {
            _visible = visible;
            if (NeckInsert && NeckInsert.activeSelf != visible) NeckInsert.SetActive(visible);
            if (BodyRenderer) BodyRenderer.enabled = visible;
            if (HeadRenderer) HeadRenderer.enabled = headVisible;
            if (Facial)
            {
                if (Facial.EyelidL) Facial.EyelidL.gameObject.SetActive(false);
                if (Facial.EyelidR) Facial.EyelidR.gameObject.SetActive(false);
            }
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
            float kneeBendDeg = 82f)
        {
            if (!vehicleRoot || !Skeleton) return;

            Quaternion targetWorldRot = vehicleRoot.rotation * Quaternion.Euler(0f, bodyYawLocalDeg, 0f);
            transform.SetPositionAndRotation(vehicleRoot.position, targetWorldRot);

            Skeleton.ApplySeatedPose(spineLeanDeg, spineTwistDeg, kneeSpreadDeg, kneeBendDeg);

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
