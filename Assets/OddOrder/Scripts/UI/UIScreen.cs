using UnityEngine;

namespace OddOrder.UI
{
    /// <summary>
    /// Base class for a full-screen UI layer. Handles fade in/out on unscaled time (so menus
    /// animate while the game is paused) and switches the layer off when hidden.
    /// </summary>
    public abstract class UIScreen : MonoBehaviour
    {
        protected UIRoot Root { get; private set; }
        protected RectTransform Rect { get; private set; }
        private CanvasGroup group;
        private float target;

        public bool IsShown => target > 0.5f;

        public void Init(UIRoot root)
        {
            Root = root;
            Rect = (RectTransform)transform;
            Rect.Fill();
            group = gameObject.AddComponent<CanvasGroup>();
            Build();
            target = 0f;
            group.alpha = 0f;
            gameObject.SetActive(false);
        }

        /// <summary>Create the screen's widgets. Called once.</summary>
        protected abstract void Build();

        /// <summary>Called every time the screen is shown, before it fades in.</summary>
        protected virtual void OnShow() { }

        protected virtual void OnHide() { }

        public void Show()
        {
            bool wasShown = IsShown;
            target = 1f;
            gameObject.SetActive(true);
            group.blocksRaycasts = true;
            group.interactable = true;
            if (SaveSystem.ReduceMotion) group.alpha = 1f;
            if (!wasShown) OnShow();
        }

        public void Hide()
        {
            if (!IsShown) return;
            target = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
            OnHide();
            if (SaveSystem.ReduceMotion)
            {
                group.alpha = 0f;
                gameObject.SetActive(false);
            }
        }

        protected virtual void Update()
        {
            if (!Mathf.Approximately(group.alpha, target))
                group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime * 7f);
            if (group.alpha <= 0.001f && target <= 0f) gameObject.SetActive(false);
        }

        /// <summary>A centred column that keeps menus a comfortable width on tablets and in landscape.</summary>
        protected RectTransform Column(float width = 1000f)
        {
            var column = UIKit.Rect("Column", transform);
            column.anchorMin = new Vector2(0.5f, 0f);
            column.anchorMax = new Vector2(0.5f, 1f);
            column.pivot = new Vector2(0.5f, 0.5f);
            column.sizeDelta = new Vector2(width, 0f);
            column.anchoredPosition = Vector2.zero;
            return column;
        }
    }
}
