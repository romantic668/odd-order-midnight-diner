using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OddOrder.UI
{
    /// <summary>Press-down feel and click sound for buttons. Runs on unscaled time so it works while paused.</summary>
    public class PressFeel : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public RectTransform face;
        public Sfx sound = Sfx.UiTap;
        private bool down;
        private float depth;

        public void OnPointerDown(PointerEventData eventData) => down = true;
        public void OnPointerUp(PointerEventData eventData) => down = false;

        public void OnPointerClick(PointerEventData eventData)
        {
            var selectable = GetComponent<Selectable>();
            if (selectable != null && !selectable.interactable) return;
            AudioManager.PlaySfx(sound);
        }

        private void OnDisable()
        {
            down = false;
            depth = 0f;
            Apply();
        }

        private void Update()
        {
            float target = down ? 1f : 0f;
            if (Mathf.Approximately(depth, target)) return;
            depth = Mathf.MoveTowards(depth, target, Time.unscaledDeltaTime * 14f);
            Apply();
        }

        private void Apply()
        {
            if (face == null) return;
            face.offsetMin = new Vector2(0f, 10f - depth * 7f);
            face.offsetMax = new Vector2(0f, -depth * 7f);
        }
    }
}
