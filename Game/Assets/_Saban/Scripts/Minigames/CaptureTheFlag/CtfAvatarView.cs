using Saban.Visuals;
using UnityEngine;

namespace Saban.Ctf
{
    /// <summary>
    /// Schoolyard character of one slot. Shows the general chosen in the lobby as a miniature, a faction ring and a
    /// marker over the local player. Reads snapshots only; it never moves the authoritative character.
    /// </summary>
    public sealed class CtfAvatarView : MonoBehaviour
    {
        private const float FigureScale = .56f;

        [SerializeField] private Transform figureRoot;
        [SerializeField] private Renderer ring;
        [SerializeField] private Transform carrySocket;
        [SerializeField] private Transform localMarker;

        private Transform figure;
        private Vector3 lastPosition;
        private float stride, yaw;
        private bool placed;

        public int Slot { get; private set; }
        public Transform CarrySocket => carrySocket;

        public void Bind(int slot, int general)
        {
            Slot = slot;
            name = $"Student {slot}";
            if (figure != null)
                Destroy(figure.gameObject);

            var holder = new GameObject("General").transform;
            holder.SetParent(figureRoot, false);
            Generals.Place(holder, general, Vector3.zero, Quaternion.identity, FigureScale, Factions.Tint(slot));
            figure = holder;
            if (ring != null)
                ring.sharedMaterial = Palette.Get(Factions.Tint(slot), .3f);
            BuildMarker(slot);
            placed = false;
        }

        public void Apply(CtfPlayerView view, bool local, float time, float deltaTime)
        {
            var target = new Vector3(view.Position.x, 0, view.Position.y);
            // Local snapshots are exact; networked ones will be sparser, so smooth gently and snap big corrections.
            // Arena-local coordinates, so the arena can sit anywhere in a shared world.
            Vector3 position = !placed || (target - transform.localPosition).sqrMagnitude > 2.25f
                ? target
                : Vector3.Lerp(transform.localPosition, target, 1 - Mathf.Exp(-30 * deltaTime));
            transform.localPosition = position;

            float speed = deltaTime > 0 ? (position - lastPosition).magnitude / deltaTime : 0;
            lastPosition = position;
            placed = true;
            stride = speed > .2f ? stride + deltaTime * 14 : Mathf.MoveTowards(stride, Mathf.Round(stride / Mathf.PI) * Mathf.PI, deltaTime * 10);

            if (view.Facing.sqrMagnitude > 1e-4f)
                yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(view.Facing.x, view.Facing.y) * Mathf.Rad2Deg, 900 * deltaTime);
            bool reduced = Saban.Core.PlayerInputGate.ReduceMotion;
            float wobble = view.Stunned && !reduced ? Mathf.Sin(time * 34) * 14 : 0;
            float slump = view.Connected ? 0 : 24;
            figureRoot.localRotation = Quaternion.Euler(slump, yaw, reduced ? 0 : wobble + Mathf.Sin(stride) * 4);
            figureRoot.localPosition = new Vector3(0, reduced ? 0 : Mathf.Abs(Mathf.Sin(stride)) * .07f, 0);

            if (localMarker != null)
            {
                localMarker.gameObject.SetActive(local);
                localMarker.localPosition = new Vector3(0, 1.75f + (reduced ? 0 : Mathf.Sin(time * 4) * .1f), 0);
                localMarker.localRotation = Quaternion.Euler(0, reduced ? 0 : time * 90, 0);
            }
            if (ring != null)
                ring.transform.localScale = local ? new Vector3(1.08f, .02f, 1.08f) : new Vector3(.8f, .02f, .8f);
        }

        private void BuildMarker(int slot)
        {
            if (localMarker == null)
                return;
            for (int i = localMarker.childCount - 1; i >= 0; i--)
                Destroy(localMarker.GetChild(i).gameObject);
            var mesh = new MeshBuilder();
            Color32 tint = Factions.Tint(slot);
            // Point-down pyramid with a cream cap, readable from the angled camera.
            mesh.Cylinder(tint, Vector3.zero, 0, .28f, .46f, 4, Quaternion.identity);
            mesh.Cylinder(new Color32(255, 243, 206, 255), new Vector3(0, .46f, 0), .28f, .18f, .08f, 4, Quaternion.identity);
            mesh.Emit("Arrow", localMarker, false);
        }
    }
}
