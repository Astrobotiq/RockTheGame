using New_Scripts.UI.Theme;
using TMPro;
using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>
    /// Tek bir "Damga" işareti: kesikli halka ve iki yanında LT / RT etiketi. Yalnızca çizim ve hareket; neyi,
    /// nerede göstereceğini <see cref="AssistedAimMarker"/> söyler.
    /// </summary>
    internal sealed class AimMarkerView
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        private static readonly int AngleId = Shader.PropertyToID("_Angle");
        private static readonly int RadiusId = Shader.PropertyToID("_Radius");
        private static readonly int HalfSizeId = Shader.PropertyToID("_HalfSize");

        private readonly AimMarkerSettingsSO _settings;
        private readonly Transform _root;
        private readonly MeshRenderer _ring;
        private readonly Transform _ringTransform;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private readonly Tag _left;
        private readonly Tag _right;

        private readonly UiSpring _scale;
        private readonly UiSpring _offsetX;
        private readonly UiSpring _offsetY;
        private Transform _node;
        private Vector2 _anchor;
        private float _alpha;
        private bool _collapsing;

        public AimMarkerView(AimMarkerSettingsSO settings, Transform parent, string name, Mesh quad, Sprite pixel)
        {
            _settings = settings;
            _root = new GameObject(name).transform;
            _root.SetParent(parent, false);

            var ring = new GameObject("Ring");
            _ringTransform = ring.transform;
            _ringTransform.SetParent(_root, false);
            ring.AddComponent<MeshFilter>().sharedMesh = quad;
            _ring = ring.AddComponent<MeshRenderer>();
            _ring.sharedMaterial = settings.RingMaterial;
            _ring.sortingLayerName = settings.SortingLayer;
            _ring.sortingOrder = settings.SortingOrder;

            _left = new Tag(settings, _root, "LT", pixel);
            _right = new Tag(settings, _root, "RT", pixel);

            _scale = new UiSpring(settings.SpringStiffness, settings.SpringDamping) { Value = 1f, Target = 1f };
            _offsetX = new UiSpring(settings.SpringStiffness, settings.SpringDamping);
            _offsetY = new UiSpring(settings.SpringStiffness, settings.SpringDamping);
            _root.gameObject.SetActive(false);
        }

        public bool Visible => _root.gameObject.activeSelf;
        public Vector2 Position => _root.position;

        /// <summary>İşareti bu node'a kilitler; görünüyorsa eski yerinden yayla kayar.</summary>
        public void Show(Transform node)
        {
            _collapsing = false;
            if (_alpha <= 0.05f)
            {
                _node = node;
                _anchor = node.position;
                Rest(_offsetX);
                Rest(_offsetY);
                _scale.Value = _settings.LockScale;
                _scale.Velocity = 0f;
            }
            else if (node != _node)
            {
                Vector2 shown = Position;
                _node = node;
                _anchor = node.position;
                // Hedef değil kayma yaylanır: hareketli node'un gerisinde kalınmaz.
                _offsetX.Value = shown.x - _anchor.x;
                _offsetY.Value = shown.y - _anchor.y;
                _scale.Kick(-_settings.RetargetKick);
            }
        }

        public void Hide() => _node = null;

        /// <summary>Tutunma: halka olduğu yerde sıkışıp kaybolur.</summary>
        public void Collapse()
        {
            if (_node == null) return;
            _node = null;
            _collapsing = true;
        }

        public void Tick(float dt, float time, in AimMarkerRules.Sides sides, float sizeScale, float opacity)
        {
            bool shown = _node != null;
            if (shown) _anchor = _node.position;
            _alpha = Mathf.MoveTowards(_alpha, shown ? 1f : 0f,
                dt / Mathf.Max(0.01f, shown ? _settings.FadeInTime : _settings.FadeOutTime));
            if (_alpha <= 0f)
            {
                _collapsing = false;
                if (Visible) _root.gameObject.SetActive(false);
                return;
            }
            if (!Visible) _root.gameObject.SetActive(true);

            _scale.Target = _collapsing ? _settings.CollapseScale : 1f;
            _scale.Step(dt);
            _offsetX.Step(dt);
            _offsetY.Step(dt);
            _root.position = new Vector3(_anchor.x + _offsetX.Value, _anchor.y + _offsetY.Value, 0f);

            float breath = 1f + _settings.BreathAmount * Mathf.Sin(time * 2f * Mathf.PI / _settings.BreathPeriod);
            float radius = _settings.Radius * Mathf.Max(0.3f, _scale.Value) * breath * sizeScale;
            float alpha = _alpha * opacity;

            float half = radius + _settings.DashWidth + _settings.OutlineWidth + 0.1f;
            _ringTransform.localScale = new Vector3(half * 2f, half * 2f, 1f);
            _ring.GetPropertyBlock(_block);
            _block.SetColor(ColorId, sides.Sling ? _settings.SlingColor : _settings.RingColor);
            _block.SetFloat(HalfSizeId, half);
            _block.SetFloat(RadiusId, radius);
            _block.SetFloat(AngleId, time * _settings.SpinSpeed);
            _block.SetFloat(AlphaId, alpha);
            _ring.SetPropertyBlock(_block);

            _left.Place(-1f, radius, sides.Left ? alpha : alpha * _settings.DimAlpha, alpha, sides.Sling);
            _right.Place(1f, radius, sides.Right ? alpha : alpha * _settings.DimAlpha, alpha, sides.Sling);
        }

        private static void Rest(UiSpring spring) => spring.Value = spring.Target = spring.Velocity = 0f;

        /// <summary>Halkaya çizgiyle asılı ink etiket.</summary>
        private sealed class Tag
        {
            private readonly AimMarkerSettingsSO _settings;
            private readonly Transform _root;
            private readonly Transform _stem;
            private readonly SpriteRenderer _stemRenderer;
            private readonly SpriteRenderer _shadow;
            private readonly SpriteRenderer _face;
            private readonly TextMeshPro _label;

            public Tag(AimMarkerSettingsSO settings, Transform parent, string text, Sprite pixel)
            {
                _settings = settings;
                _stemRenderer = Box(parent, text + " stem", pixel, settings.SortingOrder + 1);
                _stem = _stemRenderer.transform;

                _root = new GameObject(text).transform;
                _root.SetParent(parent, false);
                _shadow = Box(_root, "Shadow", pixel, settings.SortingOrder + 2);
                _shadow.transform.localPosition = new Vector3(settings.TagShadow, -settings.TagShadow, 0f);
                _shadow.transform.localScale = settings.TagSize;
                _face = Box(_root, "Face", pixel, settings.SortingOrder + 3);
                _face.transform.localScale = settings.TagSize;

                var label = new GameObject("Label");
                label.transform.SetParent(_root, false);
                _label = label.AddComponent<TextMeshPro>();
                _label.font = settings.Font;
                _label.fontSize = settings.TagFontSize;
                _label.alignment = TextAlignmentOptions.Center;
                _label.rectTransform.sizeDelta = settings.TagSize;
                _label.text = text;
                var renderer = _label.GetComponent<MeshRenderer>();
                renderer.sortingLayerName = settings.SortingLayer;
                renderer.sortingOrder = settings.SortingOrder + 4;
            }

            private SpriteRenderer Box(Transform parent, string name, Sprite pixel, int order)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                var sprite = go.AddComponent<SpriteRenderer>();
                sprite.sprite = pixel;
                sprite.sortingLayerName = _settings.SortingLayer;
                sprite.sortingOrder = order;
                return sprite;
            }

            public void Place(float side, float radius, float alpha, float markerAlpha, bool sling)
            {
                var from = new Vector2(side * radius * 0.72f, radius * 0.72f);
                var to = new Vector2(side * (radius + _settings.TagOffset.x), radius + _settings.TagOffset.y);
                Vector2 line = to - from;
                _stem.localPosition = (from + to) * 0.5f;
                _stem.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg);
                _stem.localScale = new Vector3(line.magnitude, _settings.StemWidth, 1f);
                _root.localPosition = to;

                _stemRenderer.color = WithAlpha(_settings.InkColor, alpha);
                _shadow.color = WithAlpha(_settings.InkColor, alpha);
                bool glow = sling && alpha >= markerAlpha;
                _face.color = WithAlpha(glow ? _settings.SlingColor : _settings.InkColor, alpha);
                _label.color = WithAlpha(glow ? _settings.InkColor : _settings.PaperColor, alpha);
            }

            private static Color WithAlpha(Color color, float alpha)
            {
                color.a = alpha;
                return color;
            }
        }
    }
}
