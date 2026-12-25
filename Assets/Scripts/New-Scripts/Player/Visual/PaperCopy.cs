using UnityEngine;
using UnityEngine.Rendering;

namespace New_Scripts.Player.Visual
{
    /// <summary>
    /// İzin arkasında kalan gövde kopyası: tek renk, kâğıt kenarlı silüet (PaperSilhouette shader'ı). Sprite'ın kendi mesh'i kenarı
    /// keseceği için bütün kareyi kaplayan dörtgen çizer. Ömrünün %60'ında tam, sonra söner.
    /// </summary>
    public sealed class PaperCopy
    {
        private const float SolidPart = 0.6f;
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int[] Quad = { 0, 1, 2, 2, 1, 3 };

        private readonly Transform _transform;
        private readonly MeshRenderer _renderer;
        private readonly Mesh _mesh;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private readonly Vector3[] _vertices = new Vector3[4];
        private readonly Vector2[] _uvs = new Vector2[4];
        private readonly Vector4[] _frames = new Vector4[4];
        private readonly Color[] _colors = new Color[4];
        private Color _color;
        private float _age;
        private float _seconds;

        public PaperCopy(Transform parent, Material material, string sortingLayer, int sortingOrder)
        {
            var go = new GameObject("PaperCopy");
            _transform = go.transform;
            _transform.SetParent(parent, false);
            _mesh = new Mesh { name = "PaperCopy", hideFlags = HideFlags.HideAndDontSave };
            go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = go.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = material;
            _renderer.sortingLayerName = sortingLayer;
            _renderer.sortingOrder = sortingOrder;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.enabled = false;
        }

        public bool IsAlive => _renderer.enabled;

        public void Dispose()
        {
            if (Application.isPlaying) Object.Destroy(_mesh);
            else Object.DestroyImmediate(_mesh);
        }

        public void Show(SpriteRenderer body, Color color, float seconds)
        {
            Sprite sprite = body.sprite;
            if (sprite == null) return;
            _color = color;
            _seconds = seconds;
            _age = 0f;

            Transform source = body.transform;
            _transform.SetPositionAndRotation(source.position, source.rotation);
            Vector3 scale = source.lossyScale;
            _transform.localScale = new Vector3(body.flipX ? -scale.x : scale.x, body.flipY ? -scale.y : scale.y, scale.z);

            Rect rect = sprite.rect;
            Vector2 min = -sprite.pivot / sprite.pixelsPerUnit, max = min + rect.size / sprite.pixelsPerUnit;
            var texel = new Vector2(1f / sprite.texture.width, 1f / sprite.texture.height);
            var frame = new Vector4(rect.xMin * texel.x, rect.yMin * texel.y, rect.xMax * texel.x, rect.yMax * texel.y);
            for (int i = 0; i < 4; i++)
            {
                bool right = (i & 1) != 0, top = (i & 2) != 0;
                _vertices[i] = new Vector3(right ? max.x : min.x, top ? max.y : min.y);
                _uvs[i] = new Vector2(right ? frame.z : frame.x, top ? frame.w : frame.y);
                _frames[i] = frame;
            }
            _mesh.Clear();
            _mesh.vertices = _vertices;
            _mesh.uv = _uvs;
            _mesh.SetUVs(1, _frames);
            _mesh.triangles = Quad;
            ApplyColor();

            _block.SetTexture(MainTexId, sprite.texture);
            _renderer.SetPropertyBlock(_block);
            _renderer.enabled = true;
        }

        public void Age(float deltaTime)
        {
            _age += deltaTime;
            if (_age >= _seconds) _renderer.enabled = false;
            else ApplyColor();
        }

        private void ApplyColor()
        {
            Color color = _color;
            color.a *= Mathf.Clamp01((1f - _age / _seconds) / (1f - SolidPart));
            for (int i = 0; i < 4; i++) _colors[i] = color;
            _mesh.colors = _colors;
        }
    }
}
