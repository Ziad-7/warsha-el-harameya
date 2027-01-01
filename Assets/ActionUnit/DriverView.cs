using UnityEngine;
using static UnityEngine.Vector3;
namespace Harameya.Gameplay
{
    public sealed partial class ActionRig
    {
        Transform driverPose;
        bool external, preferChase, history;
        float followYaw, followPitch, boom, lastLook;
        Vector3 lastCar;
        readonly RaycastHit[] lensHits = new RaycastHit[32];
        readonly Collider[] lensOverlap = new Collider[32];

        void DriverAnchor()
        {
            if (!driverPose) driverPose = Node("DriverPose", transform);
            FilmLink.Register("DriverPose", driverPose);
        }

        void Hip()
        {
            driverPose.SetPositionAndRotation(current.hip ? current.hip.position : seat.TransformPoint(-.4f, .52f, .32f), seat.rotation);
        }

        void Mode(bool outside)
        {
            external = outside;
            // Preserve exact world look direction across V toggle (no jarring yaw/pitch jump!)
            followYaw = yaw;
            followPitch = Mathf.Clamp(12 + pitch, -3, 45);
            history = false;
            if (!outside) { hands.localPosition = zero; hands.localRotation = Quaternion.identity; }
            Hip();
            FilmLink.Send(outside ? "DriverViewExternal" : "DriverViewCabin", seat.position);
        }

        void ClearDriver(bool reset)
        {
            if (reset) preferChase = false;
            if (external)
            {
                external = false;
                if (hands) { hands.localPosition = zero; hands.localRotation = Quaternion.identity; }
                FilmLink.Send("DriverViewCabin", seat ? seat.position : lastCar);
            }
            history = false;
        }

        bool IgnoreLens(Transform t) => t.IsChildOf(seat) || t.IsChildOf(player) || t.IsChildOf(escort);
        float LensDistance(Vector3 pivot, Vector3 dir, float reach)
        {
            float radius = .16f + cam.nearClipPlane * cam.aspect;
            int n = Physics.SphereCastNonAlloc(pivot, radius, dir, lensHits, reach, Mask, Solid);
            for (int i = 0; i < n; i++) if (!IgnoreLens(lensHits[i].collider.transform))
                reach = Mathf.Min(reach, Mathf.Max(.04f, lensHits[i].distance - .08f));
            for (int j = 0; j < 8; j++)
            {
                n = Physics.OverlapSphereNonAlloc(pivot + dir * reach, radius, lensOverlap, Mask, Solid);
                bool blockedLens = false;
                for (int i = 0; i < n; i++) if (!IgnoreLens(lensOverlap[i].transform)) { blockedLens = true; break; }
                if (!blockedLens) break;
                reach *= .77f;
            }
            return reach;
        }

        void DriverCamera()
        {
            Hip();
            if (Press(KeyCode.V)) { preferChase = !external; Mode(preferChase); }
            if (Mathf.Abs(Axis("Mouse X")) + Mathf.Abs(Axis("Mouse Y")) > .015f) lastLook = clock;
            float bearing = seat.eulerAngles.y;
            yaw = bearing + Mathf.Clamp(Mathf.DeltaAngle(bearing, yaw), -115, 115);
            if (clock - lastLook > 1.15f && Mathf.Abs(current.speed) > 1)
            {
                float ease = 1 - Mathf.Exp(-dt * 3);
                yaw = Mathf.LerpAngle(yaw, bearing, ease);
                pitch = Mathf.Lerp(pitch, 0, ease);
            }
            var eye = current.eye ? current.eye.position : seat.TransformPoint(-.4f, 1.18f, .32f);
            player.SetPositionAndRotation(seat.position, seat.rotation);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fieldOfView, 1 - Mathf.Exp(-9 * dt));
            var inside = Quaternion.Euler(pitch + (current != null ? current.suspPitch : 0f), yaw, current != null ? current.suspRoll * .45f : 0f);
            if (!external) { cam.transform.SetPositionAndRotation(eye, inside); return; }

            bool snap = !history || reducedMotion || (lastCar - seat.position).sqrMagnitude > 36;
            history = true; lastCar = seat.position;
            float targetYaw = yaw + (current.speed < -.65f ? 180 : 0);
            followYaw = Mathf.LerpAngle(followYaw, targetYaw, snap ? 1 : 1 - Mathf.Exp(-8 * dt));
            followPitch = Mathf.Lerp(followPitch, Mathf.Clamp(15 + pitch, -3, 45), snap ? 1 : 1 - Mathf.Exp(-7 * dt));
            var axis = Quaternion.Euler(followPitch, followYaw, 0);
            var pivot = seat.position + up * (current.height + .18f);
            float desired = current.length * .78f + 2.8f + (reducedMotion ? 0 : Mathf.Abs(current.speed) * .038f);
            float limit = LensDistance(pivot, axis * back, desired);
            boom = snap || limit < boom ? limit : Mathf.Lerp(boom, limit, 1 - Mathf.Exp(-dt * 3.2f));
            var pos = pivot + axis * back * boom;
            var look = pivot + Quaternion.Euler(0, followYaw, 0) * forward * (2.15f + Mathf.Abs(current.speed) * .11f);
            if (boom < current.length * .46f)
            {
                // In a tight garage use the unobstructed driver eye until the boom clears.
                cam.transform.SetPositionAndRotation(eye, inside);
            }
            else cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos, up));
            // Legacy cast follows these targets independently of camera ownership.
            hands.SetPositionAndRotation(eye, seat.rotation);
        }
    }
}
