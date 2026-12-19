using New_Scripts.UI.Shapes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace New_Scripts.UI.ModeSelect
{
    /// <summary>Kodla kurulan mod ekranının küçük uGUI kurucuları. Uzunluklar canvas birimi, y yukarı.</summary>
    internal static class ModeUi
    {
        public static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public static Image Box(Transform parent, string name, Color color, Vector2 size, Vector2 position = default)
        {
            var image = Rect(name, parent, position, size).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static Image Sprite(Transform parent, string name, Sprite sprite, Color color, Vector2 size,
            Vector2 position = default)
        {
            Image image = Box(parent, name, color, size, position);
            image.sprite = sprite;
            return image;
        }

        /// <param name="innerRatio">0 = dolu daire; halkada iç yarıçapın dışa oranı.</param>
        public static UiArc Disc(Transform parent, string name, float radius, Color color, Vector2 position = default,
            float innerRatio = 0f)
        {
            var arc = Rect(name, parent, position, Vector2.one * (radius * 2f)).gameObject.AddComponent<UiArc>();
            arc.InnerRadiusRatio = innerRatio;
            arc.color = color;
            arc.raycastTarget = false;
            return arc;
        }

        public static TextMeshProUGUI Label(Transform parent, string name, TMP_FontAsset font, float size, Color color,
            TextAlignmentOptions alignment, Vector2 box, Vector2 position = default)
        {
            var label = Rect(name, parent, position, box).gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) label.font = font;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
            return label;
        }
    }
}
