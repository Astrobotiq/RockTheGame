using UnityEngine;
using UnityEngine.Rendering;

namespace New_Scripts.Player.Visual
{
    /// <summary>
    /// Kolun süpürme izi: anchor merkezli, kenarı omzun son konumları olan solan üçgen yelpaze. Kolun altında
    /// çizilir ve PlayerOutline bitini taşımaz (yarı saydam). Yalnızca görsel.
    /// </summary>
    public sealed class ArmSmear
    {
        private const int History = 9;

        private readonly GameObject _go;
        private readonly Transform _transform;
        private readonly MeshRenderer _renderer;
        private readonly Mesh _mesh;

        // 0 = en yeni kayıt.
        private readonly Vector2[] _positions = new Vector2[History];
        private readonly float[] _ages = new float[History];
        private int _count;
        private float _sinceCommit;

        private readonly Vector3[] _vertices = new Vector3[History * 3];
        private readonly Color[] _colors = new Color[History * 3];
        private readonly int[] _triangles = new int[History * 3];

        /// <param name="under">İz bu çizginin materyalini alır ve onun bir sıra altında durur.</param>
        public ArmSmear(Transform parent, LineRenderer under)
        {
            _go = new GameObject("Smear");
            _transform = _go.transform;
            _transform.SetParent(parent, false);

            _mesh = new Mesh { name = "ArmSmear", hideFlags = HideFlags.HideAndDontSave };
            _mesh.MarkDynamic();
            _go.AddComponent<MeshFilter>().sharedMesh = _mesh;

            _renderer = _go.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = under.sharedMaterial;
            _renderer.sortingLayerID = under.sortingLayerID;
            _renderer.sortingOrder = under.sortingOrder - 1;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.enabled = false;
        }

        public void Clear()
        {
            _count = 0;
            _sinceCommit = 0f;
            _renderer.enabled = false;
        }

        public void Dispose()
        {
            if (Application.isPlaying)
            {
                Object.Destroy(_mesh);
                Object.Destroy(_go);
            }
            else
            {
                Object.DestroyImmediate(_mesh);
                Object.DestroyImmediate(_go);
            }
        }

        /// <summary>
        /// Bir kare ilerletir. strength (0..1) yelpazenin tümünü soldurur; 0 iken konumlar yine kaydedilir ki
        /// eşik aşılınca iz hazır olsun.
        /// </summary>
        public void Step(Vector2 anchor, Vector2 shoulder, float strength, float dt, float duration, Color color)
        {
            if (duration <= 0f)
            {
                Clear();
                return;
            }

            for (int i = 0; i < _count; i++) _ages[i] += dt;
            while (_count > 0 && _ages[_count - 1] >= duration) _count--;

            Rebuild(anchor, shoulder, strength, duration, color);

            float interval = duration / History;
            _sinceCommit += dt;
            if (_count > 0 && _sinceCommit < interval) return;
            _sinceCommit = Mathf.Min(Mathf.Max(0f, _sinceCommit - interval), interval);

            _count = Mathf.Min(_count + 1, History);
            for (int i = _count - 1; i > 0; i--)
            {
                _positions[i] = _positions[i - 1];
                _ages[i] = _ages[i - 1];
            }
            _positions[0] = shoulder;
            _ages[0] = 0f;
        }

        private void Rebuild(Vector2 anchor, Vector2 shoulder, float strength, float duration, Color color)
        {
            bool visible = strength > 0f && _count > 0;
            _renderer.enabled = visible;
            if (!visible) return;

            Vector3 center = _transform.InverseTransformPoint(anchor);
            Vector2 previous = shoulder;
            float previousFade = 1f;
            int v = 0;
            for (int i = 0; i < _count; i++)
            {
                float fade = 1f - _ages[i] / duration;
                Add(ref v, center, color, strength * (previousFade + fade) * 0.5f);
                Add(ref v, _transform.InverseTransformPoint(previous), color, strength * previousFade);
                Add(ref v, _transform.InverseTransformPoint(_positions[i]), color, strength * fade);
                previous = _positions[i];
                previousFade = fade;
            }

            _mesh.Clear();
            _mesh.SetVertices(_vertices, 0, v);
            _mesh.SetColors(_colors, 0, v);
            _mesh.SetTriangles(_triangles, 0, v, 0);
        }

        private void Add(ref int v, Vector3 position, Color color, float alpha)
        {
            _vertices[v] = position;
            color.a *= alpha;
            _colors[v] = color;
            _triangles[v] = v;
            v++;
        }
    }
}
