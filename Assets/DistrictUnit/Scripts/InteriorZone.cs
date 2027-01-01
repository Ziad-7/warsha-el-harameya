using UnityEngine;

namespace Harameya.District
{
    public enum RoofMaterialType
    {
        None,
        Concrete,
        SheetMetal,
        Wood
    }

    /// <summary>
    /// Marks an enterable interior shelter volume for rain occlusion and spatial acoustics.
    /// Does not require rigidbodies or physics trigger callbacks; sampled directly by camera position.
    /// </summary>
    public sealed class InteriorZone : MonoBehaviour
    {
        public string zoneName = "Interior";
        public Vector3 size = new(10, 4, 10);
        public RoofMaterialType roofType = RoofMaterialType.Concrete;
        [Range(0f, 1f)] public float muffling = 0.72f;
        [Range(400f, 8000f)] public float lowPassHz = 1400f;
        public bool isCoveredExterior;

        public bool ContainsWorldPoint(Vector3 worldPos)
        {
            Vector3 local = transform.InverseTransformPoint(worldPos);
            Vector3 h = size * 0.5f;
            return Mathf.Abs(local.x) <= h.x && Mathf.Abs(local.y) <= h.y && Mathf.Abs(local.z) <= h.z;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = isCoveredExterior ? new Color(0.2f, 0.75f, 1f, 0.35f) : new Color(1f, 0.65f, 0.2f, 0.35f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, size);
        }
    }
}
