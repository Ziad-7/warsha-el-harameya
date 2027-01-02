using UnityEngine;
using UnityEngine.Rendering;

namespace Harameya.Cast
{
    /// <summary>
    /// What the local player sees of himself: trunk, legs and shoes, without arms, neck or head, plus a complete figure that only casts a shadow.
    /// The sleeves and hands stay with FirstPersonArmsController, so no limb exists twice on screen.
    /// </summary>
    public class FirstPersonBody : MonoBehaviour
    {
        CastPeer _peer; SkinnedMeshRenderer _seen, _shadow; int _variant = -1; Vector3 _last; bool _has, _driven, _show, _crouch; Vector3 _pos, _vel; Quaternion _rot; float _crouchNow; CharacterController _feet;
        public bool Visible => _seen && _seen.enabled && gameObject.activeInHierarchy;
        public CastSkeleton Skeleton => _peer ? _peer.Skeleton : null;

        static readonly RaycastHit[] Hits = new RaycastHit[12];
        static Vector3 Base(CharacterController c) => c.transform.TransformPoint(c.center) - Vector3.up * (c.height * .5f + c.skinWidth);

        public static FirstPersonBody Create(Transform parent, int variant) { var g = new GameObject("FirstPersonBody"); g.transform.SetParent(parent, false); var b = g.AddComponent<FirstPersonBody>(); b.SetVariant(variant); return b; }

        public void SetVariant(int variant)
        {
            if (variant == _variant) return; _variant = variant; if (_peer) Destroy(_peer.gameObject);
            var prefab = Resources.Load<GameObject>("Film/Local/" + CastModule.Crew[Mathf.Clamp(variant, 0, 6)]); if (!prefab) return;
            var g = Instantiate(prefab, transform); _peer = g.GetComponent<CastPeer>(); foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) _shadow = r; else _seen = r; g.SetActive(true);
        }

        /// <summary>Campaign path: state from the room.</summary>
        public void Drive(bool show, bool seated, Vector3 feet, Quaternion facing, Vector3 velocity, bool crouch) { _driven = true; _show = show && !seated; _pos = feet; _rot = facing; _vel = velocity; _crouch = crouch; }
        /// <summary>Phase 3 path: everything is inferred from the one gameplay camera.</summary>
        public void Infer(bool show) { _driven = false; _show = show; }

        void LateUpdate()
        {
            if (!_peer) return; var view = FilmLink.View; float dt = Time.deltaTime; bool on = _show && view;
            if (!_driven && on)
            {
                if (!_feet) _feet = view.GetComponentInParent<CharacterController>();
                if (_feet && (_feet.transform.position - view.transform.position).sqrMagnitude > 9) _feet = null;
                if (_feet) _pos = Base(_feet);
                else
                {
                    // The ray starts inside the player's own capsule: take the capsule if that is what we meet, otherwise the ground below it.
                    on = false; float best = 9; int n = Physics.RaycastNonAlloc(view.transform.position + Vector3.up * .3f, Vector3.down, Hits, 3, ~0, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < n; i++)
                    {
                        if (Hits[i].collider is CharacterController c) { _feet = c; on = false; break; }
                        float d = Hits[i].distance - .3f; if (d > .75f && d < 2.3f && d < best) { best = d; _pos = Hits[i].point; on = true; }
                    }
                    if (_feet) { _pos = Base(_feet); on = true; }
                }
                _rot = Quaternion.Euler(0, view.transform.eulerAngles.y, 0); if (_has && dt > 1e-4f) { var v = (_pos - _last) / dt; v.y = 0; _vel = Vector3.Lerp(_vel, v.magnitude > 12 ? Vector3.zero : v, 1 - Mathf.Exp(-dt * 14)); } _crouch = view.transform.position.y - _pos.y < 1.32f; _last = _pos; _has = true;
            }
            if (!on) _has = false;
            if (_seen) _seen.enabled = on; if (_shadow) _shadow.enabled = on; _peer.enabled = on; if (!on) return;
            // Hips sit a hand's width behind the lens; looking down shows a chest and shoes, not the inside of a collar.
            _crouchNow = Mathf.MoveTowards(_crouchNow, _crouch ? 1 : 0, dt * 5); float pitch = Mathf.DeltaAngle(0, view.transform.eulerAngles.x); float back = Mathf.Lerp(.10f, .24f, Mathf.InverseLerp(15, 75, pitch)) + .16f * _crouchNow;
            _peer.transform.SetPositionAndRotation(_pos - _rot * Vector3.forward * back, _rot); var local = Quaternion.Inverse(_rot) * _vel; _peer.SetPeerMotion(new Vector3(local.x, _crouchNow, local.z));
        }
    }
}
