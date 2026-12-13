using UnityEngine;

namespace Saban.Ctf
{
    /// <summary>
    /// Angled overview that always frames the whole arena, leaning slightly towards the local character so it stays
    /// near the centre of attention. Fits the arena width to any aspect ratio.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CtfCameraRig : MonoBehaviour
    {
        private const float Pitch = 52, Lean = .18f, MaxLean = 1.4f;

        [SerializeField] private CtfSessionSource session;
        [SerializeField] private Transform origin;
        private Camera view;
        private Vector3 focus;

        public void Configure(CtfSessionSource session, Transform origin = null)
        {
            this.session = session;
            this.origin = origin;
        }

        private void Awake()
        {
            view = GetComponent<Camera>();
            Place(true);
        }

        private void LateUpdate() => Place(false);

        private void Place(bool snap)
        {
            Vector3 target = Vector3.zero;
            if (session != null)
            {
                CtfSnapshot state = session.Snapshot;
                foreach (CtfPlayerView player in state.Players)
                    if (player.Slot == state.LocalSlot)
                        target = Vector3.ClampMagnitude(new Vector3(player.Position.x, 0, player.Position.y) * Lean, MaxLean);
            }
            focus = snap ? target : Vector3.Lerp(focus, target, 1 - Mathf.Exp(-3 * Time.deltaTime));

            // Distance so the fenced court (plus margin) fits horizontally and vertically.
            float halfWidth = CtfArena.HalfWidth + 1.1f, halfDepth = CtfArena.HalfDepth + 1.2f;
            float vertical = view.fieldOfView * .5f * Mathf.Deg2Rad;
            float horizontal = Mathf.Atan(Mathf.Tan(vertical) * Mathf.Max(view.aspect, .1f));
            float fitWidth = halfWidth / Mathf.Tan(horizontal);
            float fitDepth = halfDepth * Mathf.Sin(Pitch * Mathf.Deg2Rad) / Mathf.Tan(vertical) +
                halfDepth * Mathf.Cos(Pitch * Mathf.Deg2Rad);
            float distance = Mathf.Max(fitWidth, fitDepth);

            Quaternion rotation = Quaternion.Euler(Pitch, 0, 0);
            Vector3 pivot = (origin != null ? origin.position : Vector3.zero) + focus + new Vector3(0, 0, -.35f);
            transform.SetPositionAndRotation(pivot - rotation * Vector3.forward * distance, rotation);
        }
    }
}
