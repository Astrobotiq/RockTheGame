using UnityEngine;
using UnityEngine.Rendering;

namespace CRTEffect
{
    /// <summary>
    /// Halkaları sahnenin sıralaması içinde çizen gizli, kaydedilmeyen renderer. Shader köşeleri doğrudan ekrana
    /// yayar; mesh sınırı çok büyük olduğu için kamera nerede olursa olsun culling'e takılmaz.
    /// </summary>
    public sealed class PlayerOutlineRing : System.IDisposable
    {
        private const string SortingLayerName = "Player";

        private static readonly int PaperColorId = Shader.PropertyToID("_PaperColor");
        private static readonly int InkColorId = Shader.PropertyToID("_InkColor");
        private static readonly int PaperWidthId = Shader.PropertyToID("_PaperWidth");
        private static readonly int InkWidthId = Shader.PropertyToID("_InkWidth");
        private static readonly int ShadowColorId = Shader.PropertyToID("_ShadowColor");
        private static readonly int ShadowOffsetId = Shader.PropertyToID("_ShadowOffset");

        private readonly Material _material;
        private readonly Mesh _mesh;
        private readonly GameObject _gameObject;
        private readonly MeshRenderer _renderer;

        /// <summary>Maske pass'i maskeyi buraya bağlar.</summary>
        public Material Material => _material;

        public PlayerOutlineRing(Shader shader)
        {
            _material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };

            _mesh = new Mesh { name = "PlayerOutlineRing", hideFlags = HideFlags.HideAndDontSave };
            _mesh.vertices = new Vector3[3]; // konumlar shader'da SV_VertexID'den gelir
            _mesh.triangles = new[] { 0, 1, 2 };
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e7f);

            _gameObject = new GameObject("[PlayerOutlineRing]") { hideFlags = HideFlags.HideAndDontSave };
            _gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;

            _renderer = _gameObject.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = _material;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.sortingLayerName = SortingLayerName;
        }

        public void Prepare(PlayerOutlineFeature.Settings settings, bool show)
        {
            if (_renderer == null) return;

            _renderer.forceRenderingOff = !show;
            _renderer.sortingOrder = settings.sortingOrder;
            _material.SetColor(ShadowColorId, settings.shadowColor);
            _material.SetVector(ShadowOffsetId, new Vector4(settings.shadowOffset.x, settings.shadowOffset.y, 0f, 0f));
            _material.SetColor(PaperColorId, settings.paperColor);
            _material.SetColor(InkColorId, settings.inkColor);
            _material.SetInteger(PaperWidthId, settings.paperWidth);
            _material.SetInteger(InkWidthId, settings.inkWidth);
        }

        public void Dispose()
        {
            CoreUtils.Destroy(_gameObject);
            CoreUtils.Destroy(_mesh);
            CoreUtils.Destroy(_material);
        }
    }
}
