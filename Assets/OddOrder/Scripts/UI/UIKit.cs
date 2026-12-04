using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OddOrder.UI
{
    /// <summary>Interface colours, matched to the diner's teal / coral / amber palette.</summary>
    public static class UITheme
    {
        public static readonly Color Ink = Palette.Hex("2A2136");
        public static readonly Color InkSoft = Palette.Hex("5A4E6B");
        public static readonly Color Paper = Palette.Hex("FFF4E0");
        public static readonly Color PaperDim = Palette.Hex("EBDCC0");
        public static readonly Color Panel = Palette.Hex("241C3A");
        public static readonly Color PanelSoft = Palette.Hex("3A2F57");
        public static readonly Color Teal = Palette.Teal;
        public static readonly Color TealDeep = Palette.TealDeep;
        public static readonly Color Coral = Palette.Coral;
        public static readonly Color CoralDeep = Palette.CoralDeep;
        public static readonly Color Amber = Palette.Amber;
        public static readonly Color Butter = Palette.Butter;
        public static readonly Color Good = Palette.Hex("2FAE6B");
        public static readonly Color Warn = Palette.Hex("F2A32C");
        public static readonly Color Bad = Palette.Hex("E5484D");
        public static readonly Color Scrim = new Color(0.05f, 0.04f, 0.12f, 0.72f);

        /// <summary>Minimum comfortable touch target in canvas units (about 9 mm on a phone).</summary>
        public const float MinTouch = 110f;

        public static Color Patience(float ratio)
        {
            return ratio > 0.5f ? Color.Lerp(Warn, Good, (ratio - 0.5f) * 2f) : Color.Lerp(Bad, Warn, ratio * 2f);
        }
    }

    /// <summary>Tells a slider's owner when the finger lifts, so the value is saved once instead of on every drag step.</summary>
    public class SliderRelease : MonoBehaviour, UnityEngine.EventSystems.IPointerUpHandler
    {
        public UnityAction onReleased;
        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData eventData) => onReleased?.Invoke();
    }

    /// <summary>Small factory for building the whole interface from code with consistent styling.</summary>
    public static class UIKit
    {
        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static Image Image(string name, Transform parent, Sprite sprite, Color color, bool raycast = false)
        {
            var rt = Rect(name, parent);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = raycast;
            if (sprite != null && sprite.border.sqrMagnitude > 0f) image.type = UnityEngine.UI.Image.Type.Sliced;
            return image;
        }

        /// <summary>Rounded rectangle. cornerScale above 1 = tighter corners.</summary>
        public static Image Panel(string name, Transform parent, Color color, float cornerScale = 1f, bool raycast = false)
        {
            var image = Image(name, parent, UISprites.Rounded, color, raycast);
            image.pixelsPerUnitMultiplier = cornerScale;
            return image;
        }

        public static TextMeshProUGUI Text(string name, Transform parent, string text, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center, bool bold = true)
        {
            var rt = Rect(name, parent);
            var label = rt.gameObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = align;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.richText = true;
            return label;
        }

        /// <summary>Chunky button with a darker "lip" underneath and a press animation.</summary>
        public static Button Button(string name, Transform parent, string label, Color fill, Color textColor, float fontSize, UnityAction onClick,
            Sfx sound = Sfx.UiTap)
        {
            var root = Rect(name, parent);
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;

            var lip = Panel("Lip", root, fill.Darker(0.35f));
            lip.rectTransform.Fill(0f, 0f, 0f, 10f);
            var face = Panel("Face", root, fill);
            face.rectTransform.Fill(0f, 10f, 0f, 0f);

            if (!string.IsNullOrEmpty(label))
            {
                var text = Text("Label", face.transform, label, fontSize, textColor);
                text.rectTransform.Fill(16f, 4f, 16f, 4f);
                text.enableAutoSizing = true;
                text.fontSizeMax = fontSize;
                text.fontSizeMin = fontSize * 0.6f;
            }

            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
            colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.7f);
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;

            var press = root.gameObject.AddComponent<PressFeel>();
            press.face = face.rectTransform;
            press.sound = sound;
            if (onClick != null) button.onClick.AddListener(onClick);
            return button;
        }

        /// <summary>Invisible, tappable area (for bubbles and tags that draw their own background).</summary>
        public static Button HitArea(GameObject target, Graphic graphic, UnityAction onClick)
        {
            graphic.raycastTarget = true;
            var button = target.AddComponent<Button>();
            button.targetGraphic = graphic;
            button.transition = Selectable.Transition.None;
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            if (onClick != null) button.onClick.AddListener(onClick);
            return button;
        }

        public static Image Bar(string name, Transform parent, Color back, Color fill, out Image fillImage)
        {
            var track = Panel(name, parent, back, 3f);
            fillImage = Panel("Fill", track.transform, fill, 3f);
            fillImage.rectTransform.anchorMin = new Vector2(0f, 0f);
            fillImage.rectTransform.anchorMax = new Vector2(1f, 1f);
            fillImage.rectTransform.offsetMin = new Vector2(3f, 3f);
            fillImage.rectTransform.offsetMax = new Vector2(-3f, -3f);
            return track;
        }

        /// <summary>
        /// Chunky horizontal slider (0..1) with a big round handle: the whole row is the touch target.
        /// onChanged fires while dragging; onReleased once when the finger lifts (a good moment to save).
        /// </summary>
        public static UnityEngine.UI.Slider Slider(string name, Transform parent, float value, Color fill,
            UnityAction<float> onChanged, UnityAction onReleased)
        {
            const float inset = 84f;
            const float barHeight = 30f;
            const float handleSize = 84f;

            var root = Rect(name, parent);
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;

            var track = Panel("Track", root, new Color(0f, 0f, 0f, 0.18f), 3f);
            track.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            track.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            track.rectTransform.offsetMin = new Vector2(inset - 6f, -barHeight * 0.5f);
            track.rectTransform.offsetMax = new Vector2(-(inset - 6f), barHeight * 0.5f);

            var fillArea = Rect("Fill Area", root);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.offsetMin = new Vector2(inset, -barHeight * 0.5f);
            fillArea.offsetMax = new Vector2(-inset, barHeight * 0.5f);
            var fillImage = Panel("Fill", fillArea, fill, 3f);
            fillImage.rectTransform.anchorMin = new Vector2(0f, 0f);
            fillImage.rectTransform.anchorMax = new Vector2(0f, 1f);
            fillImage.rectTransform.offsetMin = new Vector2(-6f, 0f);
            fillImage.rectTransform.offsetMax = new Vector2(6f, 0f);

            var handleArea = Rect("Handle Area", root);
            // Unity's Slider stretches the handle over the full height of its container, so the container is exactly
            // handle-sized and centred: the handle stays a circle.
            handleArea.anchorMin = new Vector2(0f, 0.5f);
            handleArea.anchorMax = new Vector2(1f, 0.5f);
            handleArea.offsetMin = new Vector2(inset, -handleSize * 0.5f);
            handleArea.offsetMax = new Vector2(-inset, handleSize * 0.5f);
            var handle = Image("Handle", handleArea, UISprites.Circle, Color.white);
            handle.rectTransform.sizeDelta = new Vector2(handleSize, 0f);
            var ring = Image("Ring", handle.transform, UISprites.Circle, fill.Darker(0.1f));
            ring.rectTransform.Fill(18f, 18f, 18f, 18f);

            var slider = root.gameObject.AddComponent<UnityEngine.UI.Slider>();
            slider.fillRect = fillImage.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.transition = Selectable.Transition.None;
            var navigation = slider.navigation;
            navigation.mode = Navigation.Mode.None;
            slider.navigation = navigation;
            slider.SetValueWithoutNotify(value);
            if (onChanged != null) slider.onValueChanged.AddListener(onChanged);

            var release = root.gameObject.AddComponent<SliderRelease>();
            release.onReleased = onReleased;
            return slider;
        }

        /// <summary>Sets how full a bar made with Bar() is (0..1).</summary>
        public static void SetBar(Image fillImage, float ratio)
        {
            var rt = fillImage.rectTransform;
            rt.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
            rt.offsetMax = new Vector2(ratio >= 0.999f ? -3f : 0f, -3f);
            fillImage.enabled = ratio > 0.01f;
        }

        // ---------------------------------------------------------- layout helpers

        /// <summary>Stretch to the parent with insets (left, bottom, right, top).</summary>
        public static RectTransform Fill(this RectTransform rt, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>Fixed-size box attached to a point of the parent.</summary>
        public static RectTransform Pin(this RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>Stretch horizontally with insets; fixed height attached to top (1) or bottom (0).</summary>
        public static RectTransform Strip(this RectTransform rt, float edge, float offset, float height, float left = 0f, float right = 0f)
        {
            rt.anchorMin = new Vector2(0f, edge);
            rt.anchorMax = new Vector2(1f, edge);
            rt.pivot = new Vector2(0.5f, edge);
            rt.offsetMin = new Vector2(left, 0f);
            rt.offsetMax = new Vector2(-right, 0f);
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, edge > 0.5f ? -offset : offset);
            return rt;
        }

        public static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        public static readonly Vector2 Top = new Vector2(0.5f, 1f);
        public static readonly Vector2 Bottom = new Vector2(0.5f, 0f);
        public static readonly Vector2 Left = new Vector2(0f, 0.5f);
        public static readonly Vector2 Right = new Vector2(1f, 0.5f);
        public static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        public static readonly Vector2 TopRight = new Vector2(1f, 1f);
        public static readonly Vector2 BottomLeft = new Vector2(0f, 0f);
        public static readonly Vector2 BottomRight = new Vector2(1f, 0f);
    }
}
