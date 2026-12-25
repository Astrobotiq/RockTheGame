using System.Collections.Generic;
using UnityEngine;

namespace New_Scripts.Animation
{
    /// <summary>
    /// Kodla çizilen düz renk efekt mesh'i (stüdyonun poly/stroke çizimleri). Noktalar objenin yerel uzayında;
    /// çizim sırası ekleme sırasıdır. <see cref="Clear"/> + ekle + <see cref="Apply"/>.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class FxMesh : MonoBehaviour
    {
        private static Material _material;

        private readonly List<Vector3> _vertices = new List<Vector3>(128);
        private readonly List<Color32> _colors = new List<Color32>(128);
        private readonly List<int> _triangles = new List<int>(192);
        private Mesh _mesh;

        public static FxMesh Create(string name, Transform parent, string sortingLayer, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var fx = go.AddComponent<FxMesh>();
            var meshRenderer = go.GetComponent<MeshRenderer>();
            if (_material == null) _material = new Material(Shader.Find("Sprites/Default")) { name = "FxMesh" };
            meshRenderer.sharedMaterial = _material;
            meshRenderer.sortingLayerName = sortingLayer;
            meshRenderer.sortingOrder = order;
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            fx._mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            fx._mesh.MarkDynamic();
            go.GetComponent<MeshFilter>().sharedMesh = fx._mesh;
            return fx;
        }

        public void Clear()
        {
            _vertices.Clear();
            _colors.Clear();
            _triangles.Clear();
        }

        public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 color)
        {
            int first = _vertices.Count;
            Add(a, color);
            Add(b, color);
            Add(c, color);
            Add(d, color);
            Triangle(first, first + 1, first + 2);
            Triangle(first, first + 2, first + 3);
        }

        /// <summary><paramref name="center"/> noktasından yelpaze: merkezden bütün kenarları görünen çokgen.</summary>
        public void Fan(Vector2 center, Vector2[] loop, int count, Color32 color)
        {
            int first = _vertices.Count;
            Add(center, color);
            for (int i = 0; i < count; i++) Add(loop[i], color);
            for (int i = 0; i < count; i++) Triangle(first, first + 1 + i, first + 1 + (i + 1) % count);
        }

        /// <summary>Kapalı döngünün konturu (kenar başına bir dörtgen, uçlar yarım kalınlık uzar).</summary>
        public void Outline(Vector2[] loop, int count, float width, Color32 color)
        {
            float half = width * 0.5f;
            for (int i = 0; i < count; i++)
            {
                Vector2 a = loop[i], b = loop[(i + 1) % count];
                Vector2 along = b - a;
                if (along.sqrMagnitude < 1e-8f) continue;
                along = along.normalized * half;
                var side = new Vector2(-along.y, along.x);
                Quad(a - along + side, b + along + side, b + along - side, a - along - side, color);
            }
        }

        /// <summary>Kapali dongunun yuvarlak birlesimli konturu: kenar dortgenleri ve kosede kucuk bir yelpaze.</summary>
        public void RoundOutline(Vector2[] loop, int count, float width, Color32 color)
        {
            const int Sides = 8;
            float half = width * 0.5f;
            for (int i = 0; i < count; i++)
            {
                Vector2 a = loop[i], b = loop[(i + 1) % count];
                int first = _vertices.Count;
                Add(a, color);
                for (int k = 0; k < Sides; k++)
                {
                    float angle = k * Mathf.PI * 2f / Sides;
                    Add(a + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * half, color);
                }
                for (int k = 0; k < Sides; k++) Triangle(first, first + 1 + k, first + 1 + (k + 1) % Sides);

                Vector2 along = b - a;
                if (along.sqrMagnitude < 1e-8f) continue;
                along = along.normalized * half;
                var side = new Vector2(-along.y, along.x);
                Quad(a + side, b + side, b - side, a - side, color);
            }
        }

        public void Apply()
        {
            _mesh.Clear();
            _mesh.SetVertices(_vertices);
            _mesh.SetColors(_colors);
            _mesh.SetTriangles(_triangles, 0);
        }

        private void Add(Vector2 point, Color32 color)
        {
            _vertices.Add(point);
            _colors.Add(color);
        }

        private void Triangle(int a, int b, int c)
        {
            _triangles.Add(a);
            _triangles.Add(b);
            _triangles.Add(c);
        }

        private void OnDestroy()
        {
            if (_mesh == null) return;
            if (Application.isPlaying) Destroy(_mesh);
            else DestroyImmediate(_mesh);
        }
    }
}
