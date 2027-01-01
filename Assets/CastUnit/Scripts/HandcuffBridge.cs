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

        public void SetCuffed(bool cuffed)
        {
            gameObject.SetActive(cuffed);
            if (CuffR) CuffR.SetActive(cuffed);
            if (Link) Link.gameObject.SetActive(cuffed);
        }

        public void SyncPose()
        {
            if (!gameObject.activeSelf || !WristL || !WristR || !Link) return;
            Vector3 a = WristL.position;
            Vector3 b = WristR.position;
            Vector3 mid = (a + b) * 0.5f;
            float dist = Mathf.Max(0.02f, Vector3.Distance(a, b) - 0.04f);
            Link.position = mid;
            Vector3 dir = b - a;
            if (dir.sqrMagnitude > 1e-5f)
            {
                Vector3 fwd = Vector3.Cross(dir, Vector3.up);
                Link.rotation = Quaternion.LookRotation(fwd.sqrMagnitude > 1e-4f ? fwd : Vector3.forward, Vector3.up);
            }
            Link.localScale = new Vector3(dist, 0.012f, 0.016f);
        }

        private void LateUpdate()
        {
            SyncPose();
        }
    }
}
