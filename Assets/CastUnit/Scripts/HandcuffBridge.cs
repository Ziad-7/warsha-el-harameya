using UnityEngine;
namespace Harameya.Cast
{
    /// <summary>
    /// Keeps Hesham's handcuff chain visually connected between left and right wrists and toggles cleanly on Rescue.
    /// </summary>
    public class HandcuffBridge : MonoBehaviour
    {
        public Transform WristL;
        public Transform WristR;
        public GameObject CuffR;
        public Transform Link;
        public Transform[] Links;

        public void SetCuffed(bool cuffed)
        {
            gameObject.SetActive(cuffed);
            if (CuffR) CuffR.SetActive(cuffed);
            if (Link) Link.gameObject.SetActive(cuffed);
        }

        public void SyncPose()
        {
            if (!gameObject.activeSelf || !WristL || !WristR || !Link) return;
            // Chain starts at the facing sides of the two rings and hangs by whatever length is left.
            Vector3 a = WristL.position, b = WristR.position, dir = b - a;
            float gap = dir.magnitude;
            if (gap < 1e-4f || Links == null) return;
            dir /= gap; a += dir * Mathf.Min(.036f, gap * .45f); b -= dir * Mathf.Min(.036f, gap * .45f);
            float span = Vector3.Distance(a, b), sag = Mathf.Sqrt(Mathf.Max(0, .15f * .15f - span * span)) * .42f;
            for (int i = 0; i < Links.Length; i++)
            {
                float u = (i + .5f) / Links.Length, e = .5f / Links.Length;
                Vector3 P(float k) => Vector3.Lerp(a, b, k) + Vector3.down * (4 * k * (1 - k) * sag);
                var along = P(Mathf.Min(1, u + e)) - P(Mathf.Max(0, u - e));
                if (!Links[i] || along.sqrMagnitude < 1e-9f) continue;
                Links[i].position = P(u);
                // Neighbouring links always overlap, also when he pulls the chain tight.
                Links[i].localScale = new Vector3(1, 1, Mathf.Clamp(along.magnitude * 1.5f / .0243f, .85f, 1.5f));   // the modelled link is 24 mm long
                Links[i].rotation = Quaternion.LookRotation(along, Vector3.up) * Quaternion.Euler(0, 0, i % 2 * 90);
            }
        }

        private void LateUpdate()
        {
            SyncPose();
        }
    }
}
