using System.Collections.Generic;
using New_Scripts.Player.Visual;
using UnityEngine;

namespace New_Scripts.GhostScreens
{
    /// <summary>
    /// Hayalet ekranının panosu: zemin, çerçeve ve tel node'lar (docs/systems/ghost-screen.md). Hepsi tek mesh ve
    /// tek shader; çizim dünya koordinatında yapılır. Açıkken ekranı <see cref="GhostScreenCasters"/>'a yazar.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class GhostScreenPanel : MonoBehaviour
    {
        // RoomClip.cginc ve GhostScreenPanel.shader'daki dizi boyu.
        private const int Max = 8;
        private const int MaxRefills = 4;
        private const uint RenderingLayer = 1u << 3; // "GhostScreen"
        private const string ShaderName = "Unlit/GhostScreenPanel";

        private static readonly int RectsId = Shader.PropertyToID("_RoomClipRects");
        private static readonly int RectCountId = Shader.PropertyToID("_RoomClipRectCount");
        private static readonly int SoftnessId = Shader.PropertyToID("_RoomClipSoftness");
        private static readonly int NodesId = Shader.PropertyToID("_GhostNodes");
        private static readonly int NodeCountId = Shader.PropertyToID("_GhostNodeCount");
        private static readonly int RampId = Shader.PropertyToID("_RampTex");
        private static readonly int ClockId = Shader.PropertyToID("_GhostTime");
        private static readonly int RefillsId = Shader.PropertyToID("_GhostRefills");
        private static readonly int RefillCountId = Shader.PropertyToID("_GhostRefillCount");
        private static readonly int RefillDiscId = Shader.PropertyToID("_GhostRefillDisc");

        [SerializeField] private Shader shader;
        [Tooltip("Gerçek node halkasının renk rampası (RampTex_10Rings).")]
        [SerializeField] private Texture2D ramp;
        [Tooltip("Yenileyicilerin arkasındaki koyu yeşil disk (kelebeğin siyah çizgileri zeminde kaybolmasın)")]
        [SerializeField] private bool refillDisc = true;

        private readonly Vector4[] _rects = new Vector4[Max];
        private readonly Vector4[] _nodeData = new Vector4[Max];
        private readonly Transform[] _nodes = new Transform[Max];
        private readonly bool[] _grabbed = new bool[Max];
        private int _rectCount;
        private int _nodeCount;
        private readonly Vector4[] _refillData = new Vector4[MaxRefills];
        private readonly Transform[] _refills = new Transform[MaxRefills];
        private readonly float[] _refillAges = new float[MaxRefills];
        private int _refillCount;
        private Material _material;
        private Mesh _mesh;
        private bool _hidden;
        private float _clock;

#if UNITY_EDITOR
        private void Reset()
        {
            shader = Shader.Find(ShaderName);
            ramp = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Textures/RampTex_10Rings.png");
        }
#endif

        private void OnEnable()
        {
            if (!_hidden) GhostScreenCasters.Register(gameObject);
        }

        private void OnDisable() => GhostScreenCasters.Unregister(gameObject);

        // Kırpma da her karede yazılır: editörde bir asset içe aktarılınca materyalin Properties'te olmayan değerleri
        // silinir, pano baştan sona mürekkep rengine döner.
        private void LateUpdate()
        {
            if (_material == null) return;
            ApplyClip(_material);
            WriteNodes();
        }

        private void OnDestroy()
        {
            Release(_material);
            Release(_mesh);
        }

        /// <summary>Pano dikdörtgenleri odanın yerelinde; node'lar her karede Transform'dan okunur.</summary>
        public void Configure(Transform room, IReadOnlyList<Rect> localRects, IReadOnlyList<Transform> nodes,
            IReadOnlyList<Transform> refills = null)
        {
            _refillCount = Clamp(refills?.Count ?? 0, MaxRefills, "yenileyici");
            for (int i = 0; i < MaxRefills; i++)
            {
                _refills[i] = i < _refillCount ? refills[i] : null;
                _refillAges[i] = -1f;
            }

            _rectCount = Clamp(localRects.Count, Max, "dikdörtgen");
            for (int i = 0; i < Max; i++)
            {
                if (i >= _rectCount)
                {
                    _rects[i] = Vector4.zero;
                    continue;
                }

                Vector2 min = room.TransformPoint(localRects[i].min);
                Vector2 max = room.TransformPoint(localRects[i].max);
                _rects[i] = new Vector4(min.x, min.y, max.x, max.y);
            }

            _nodeCount = Clamp(nodes.Count, Max, "node");
            for (int i = 0; i < Max; i++)
            {
                _nodes[i] = i < _nodeCount ? nodes[i] : null;
                _grabbed[i] = false;
            }

            BuildMesh();
            BuildMaterial();
            ApplyClip(_material);
            WriteNodes();
        }

        /// <summary>
        /// Panonun hareketlerinin (ışınlar, küre) saati. Shader'ın <c>_Time</c>'ı ölçeklidir; ekran zaman
        /// durdurulunca da aktığı için süreyi <see cref="GhostScreen"/> verir.
        /// </summary>
        public void Advance(float deltaTime) => _clock += deltaTime;

        /// <summary>Panoyu nesneyi kapatmadan gizler (<see cref="GhostScreen"/> kapatılınca): çizilmez, ekran sayılmaz.</summary>
        public void SetShown(bool shown)
        {
            _hidden = !shown;
            GetComponent<MeshRenderer>().forceRenderingOff = _hidden;
            if (shown && isActiveAndEnabled) GhostScreenCasters.Register(gameObject);
            else GhostScreenCasters.Unregister(gameObject);
        }

        public void SetGrabbed(int nodeIndex, bool grabbed)
        {
            if (nodeIndex < 0 || nodeIndex >= _nodeCount) return;
            _grabbed[nodeIndex] = grabbed;
            WriteNodes();
        }

        /// <summary>Yenileyicinin hayalet tarafından alınmasından beri geçen süre; negatifse henüz alınmadı.</summary>
        public void SetRefillAge(int index, float age)
        {
            if (index < 0 || index >= _refillCount) return;
            _refillAges[index] = age;
        }

        /// <summary>Panonun dünya dikdörtgenlerini RoomClip.cginc kullanan materyale yazar (kenar sert).</summary>
        public void ApplyClip(Material material)
        {
            material.SetVectorArray(RectsId, _rects); // hep sabit boy
            material.SetFloat(RectCountId, _rectCount);
            material.SetFloat(SoftnessId, 0f);
        }

        private int Clamp(int count, int max, string what)
        {
            if (count <= max) return count;
            Debug.LogWarning($"{name}: hayalet ekranı {count} {what} istiyor, ilk {max} tanesi kullanılıyor.", this);
            return max;
        }

        private void BuildMesh()
        {
            if (_mesh == null) _mesh = new Mesh { name = "GhostScreenPanel", hideFlags = HideFlags.HideAndDontSave };

            var vertices = new Vector3[_rectCount * 4];
            var triangles = new int[_rectCount * 6];
            for (int i = 0; i < _rectCount; i++)
            {
                Vector4 r = _rects[i];
                int v = i * 4;
                vertices[v] = transform.InverseTransformPoint(new Vector3(r.x, r.y));
                vertices[v + 1] = transform.InverseTransformPoint(new Vector3(r.x, r.w));
                vertices[v + 2] = transform.InverseTransformPoint(new Vector3(r.z, r.w));
                vertices[v + 3] = transform.InverseTransformPoint(new Vector3(r.z, r.y));

                int t = i * 6;
                triangles[t] = v;
                triangles[t + 1] = v + 1;
                triangles[t + 2] = v + 2;
                triangles[t + 3] = v;
                triangles[t + 4] = v + 2;
                triangles[t + 5] = v + 3;
            }

            _mesh.Clear();
            _mesh.vertices = vertices;
            _mesh.triangles = triangles;
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        private void BuildMaterial()
        {
            if (_material == null)
            {
                _material = new Material(shader != null ? shader : Shader.Find(ShaderName))
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
                if (ramp != null) _material.SetTexture(RampId, ramp);
            }

            var target = GetComponent<MeshRenderer>();
            target.sharedMaterial = _material;
            target.sortingLayerName = "Background";
            target.sortingOrder = 100;
            target.renderingLayerMask |= RenderingLayer;
        }

        private void WriteNodes()
        {
            if (_material == null) return;

            for (int i = 0; i < Max; i++)
            {
                if (_nodes[i] == null)
                {
                    // Yok edilen node çizilmez (w = 1).
                    _nodeData[i] = new Vector4(0f, 0f, 0f, 1f);
                    continue;
                }

                Vector3 p = _nodes[i].position;
                _nodeData[i] = new Vector4(p.x, p.y, _grabbed[i] ? 1f : 0f, 0f);
            }

            _material.SetVectorArray(NodesId, _nodeData);
            _material.SetFloat(NodeCountId, _nodeCount);
            _material.SetFloat(ClockId, _clock);

            for (int i = 0; i < MaxRefills; i++)
            {
                Vector3 p = _refills[i] != null ? _refills[i].position : Vector3.zero;
                _refillData[i] = new Vector4(p.x, p.y, _refillAges[i], _refills[i] == null ? 1f : 0f);
            }
            _material.SetVectorArray(RefillsId, _refillData);
            _material.SetFloat(RefillCountId, _refillCount);
            _material.SetFloat(RefillDiscId, refillDisc ? 1f : 0f);
        }

        private static void Release(Object asset)
        {
            if (asset == null) return;
            if (Application.isPlaying) Destroy(asset);
            else DestroyImmediate(asset);
        }
    }
}
