using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

namespace Saban.Combat
{
    /// <summary>
    /// Tilted sand-table camera for DevCombat: WASD/arrow pan, wheel zoom, kept over the board. Reads the "Pan" and
    /// "Zoom" actions from the session's Combat map.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CombatCamera : MonoBehaviour
    {
        [SerializeField] private LocalCombatSession session;
        [SerializeField] private float pitch = 56;
        [SerializeField] private float distance = 50;
        [SerializeField] private float minDistance = 16;
        [SerializeField] private float maxDistance = 64;

        private InputAction pan, zoom;
        private Vector3 focus;
        private bool placed;
        private ICombatPresentation remote;
        private ICombatPresentation Source => remote ?? session;

        public void Configure(LocalCombatSession session) => this.session = session;

        public void ConfigureRemote(ICombatPresentation source)
        {
            remote = source;
            BindCameraActions();
        }

        /// <summary>Moves the view instantly, for the review driver and the start of a match.</summary>
        public void Look(Vector2 fieldPoint, float atDistance)
        {
            focus = new Vector3(fieldPoint.x, 0, fieldPoint.y);
            distance = Mathf.Clamp(atDistance, minDistance, maxDistance);
            placed = true;
            Apply();
        }

        private void OnEnable() => BindCameraActions();

        private void BindCameraActions()
        {
            InputActionMap map = Source?.Controls?.FindActionMap(LocalCombatSession.MapName);
            pan = map?.FindAction("Pan");
            zoom = map?.FindAction("Zoom");
        }

        private void LateUpdate()
        {
            if (Source?.Board == null)
                return;
            Vector2 size = Source.Board.Map.Size;
            if (!placed)
                Look(size / 2 - new Vector2(0, 1.5f), distance);
            if (Source.KeyboardEnabled)
            {
                Vector2 move = pan?.ReadValue<Vector2>() ?? Vector2.zero;
                focus += new Vector3(move.x, 0, move.y) * (distance * .9f * Time.unscaledDeltaTime);
                bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                float wheel = overUi ? 0 : zoom?.ReadValue<float>() ?? 0;
                if (Mathf.Abs(wheel) > .01f)
                    distance = Mathf.Clamp(distance * (wheel > 0 ? .9f : 1.1f), minDistance, maxDistance);
            }
            focus.x = Mathf.Clamp(focus.x, 0, size.x);
            focus.z = Mathf.Clamp(focus.z, -4, size.y);
            Apply();
        }

        private void Apply()
        {
            Quaternion tilt = Quaternion.Euler(pitch, 0, 0);
            transform.rotation = tilt;
            transform.position = focus - tilt * Vector3.forward * distance;
        }
    }
}
