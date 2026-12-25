using UnityEngine;

namespace New_Scripts.Animation
{
    /// <summary>
    /// Mürekkep altlıklı renkli çizgi (Efekt Stüdyosu'nun wire() çizgisi): iki LineRenderer, dünya uzayında.
    /// </summary>
    public sealed class InkWire
    {
        /// <summary>Mürekkebin renkli çizgiden toplamda ne kadar kalın olduğu (birim).</summary>
        public const float InkExtra = 0.13f;

        public static readonly Color Ink = new Color32(0x1D, 0x1A, 0x24, 0xFF);
        public static readonly Color Paper = new Color32(0xFF, 0xF8, 0xE6, 0xFF);
        public static readonly Color Yellow = new Color32(0xFC, 0xAE, 0x04, 0xFF);

        private readonly LineRenderer _ink;
        private readonly LineRenderer _line;

        public InkWire(Transform parent, Material material, string sortingLayer, int inkOrder, int lineOrder)
        {
            _ink = Create(parent, material, sortingLayer, inkOrder);
            _line = Create(parent, material, sortingLayer, lineOrder);
        }

        /// <param name="count"><paramref name="points"/> dizisinden kullanılan nokta sayısı.</param>
        /// <param name="inkWidth">0 ise mürekkep çizilmez.</param>
        /// <param name="width">0 ise renkli çizgi çizilmez.</param>
        public void Draw(Vector3[] points, int count, Color color, float width, float inkWidth)
        {
            Set(_ink, points, count, Ink, inkWidth);
            Set(_line, points, count, color, width);
        }

        public void Draw(Vector3[] points, int count, Color color, float width) =>
            Draw(points, count, color, width, width + InkExtra);

        public void Hide()
        {
            if (_ink != null) _ink.enabled = false;
            if (_line != null) _line.enabled = false;
        }

        private static void Set(LineRenderer line, Vector3[] points, int count, Color color, float width)
        {
            line.enabled = width > 0f && count > 1;
            if (!line.enabled) return;
            line.positionCount = count;
            for (int i = 0; i < count; i++) line.SetPosition(i, points[i]);
            line.widthMultiplier = width;
            line.startColor = line.endColor = color;
        }

        private static LineRenderer Create(Transform parent, Material material, string sortingLayer, int order)
        {
            var go = new GameObject("InkWire");
            go.transform.SetParent(parent, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.numCapVertices = 4;
            line.numCornerVertices = 2;
            line.sharedMaterial = material;
            line.sortingLayerName = sortingLayer;
            line.sortingOrder = order;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            return line;
        }
    }
}
