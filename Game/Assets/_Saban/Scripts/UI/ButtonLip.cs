using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Saban.UI
{
    /// <summary>Gives a button a plastic-toy press: the face sinks onto its lip while held, and flattens when disabled.</summary>
    public sealed class ButtonLip : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private Button button;
        private Image lip;
        private RectTransform face;
        private TextMeshProUGUI label;
        private Color ink;
        private bool held;
        private int state = -1;

        internal void Configure(Button target, Image lipImage, RectTransform faceRect, TextMeshProUGUI caption, Color labelInk)
        {
            button = target;
            lip = lipImage;
            face = faceRect;
            label = caption;
            ink = labelInk;
        }

        public void OnPointerDown(PointerEventData eventData) => held = button != null && button.interactable;
        public void OnPointerUp(PointerEventData eventData) => held = false;
        public void OnPointerExit(PointerEventData eventData) => held = false;

        private void LateUpdate()
        {
            if (button == null) return;
            bool enabledNow = button.IsInteractable();
            int next = !enabledNow ? 0 : held ? 2 : 1;
            if (next == state) return;
            state = next;
            lip.enabled = enabledNow;
            face.anchoredPosition = new Vector2(0, next == 2 ? -3 : next == 0 ? -2 : 0);
            label.color = enabledNow ? ink : new Color(0.33f, 0.33f, 0.29f, 0.9f);
            // A button disabled while its screen was hidden can keep its old tint when shown again.
            if (!enabledNow && button.targetGraphic != null)
                button.targetGraphic.CrossFadeColor(button.colors.disabledColor * button.colors.colorMultiplier, 0, true, true);
        }

        private void OnDisable()
        {
            held = false;
            state = -1;
        }
    }
}
