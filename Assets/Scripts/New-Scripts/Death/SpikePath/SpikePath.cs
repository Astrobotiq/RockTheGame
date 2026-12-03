using System.Collections.Generic;
using UnityEngine;

namespace New_Scripts.Death
{
    /// <summary>
    /// Yay/oval, yuvarlak kutu ya da çizgi boyunca diken yolu: değerlerden şerit mesh, alt yol başına trigger
    /// EdgeCollider2D ve shader parametreleri üretir. Kurulum yerel uzaydadır; transform ölçeği hesaba katılmaz.
    /// Objedeki bütün EdgeCollider2D'ler bu bileşene aittir.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class SpikePath : MonoBehaviour
    {
        // Dikenli tarafta Kuvars'ın uzun orta prizması, nefes ve kontur için pay.
        private const float SpikeReach = 1.4f;
        private const float EdgePadding = 0.1f;
        private const float MinSize = 0.01f;

        private static readonly int StyleId = Shader.PropertyToID("_Style");
        private static readonly int SpikeHeightId = Shader.PropertyToID("_SpikeHeight");
        private static readonly int SpacingId = Shader.PropertyToID("_Spacing");
        private static readonly int CoreId = Shader.PropertyToID("_Core");
        private static readonly int TaperId = Shader.PropertyToID("_Taper");
        private static readonly int DirId = Shader.PropertyToID("_Dir");

        [Header("Şekil")]
        public SpikePathShape shape = SpikePathShape.Arc;
        [Tooltip("Yay/oval yarıçapları.")]
        public Vector2 radii = new Vector2(2f, 2f);
        [Tooltip("Yuvarlak kutunun yarı boyu.")]
        public Vector2 halfSize = new Vector2(3f, 2f);
        [Min(0f)] public float cornerRadius = 1f;
        [Min(0f)] public float lineLength = 4f;
        [Tooltip("Yay/kutuda derece (başlangıç, bitiş), çizgide soldan birim. Boş = tam şekil.")]
        public List<Vector2> visibleRanges = new List<Vector2>();

        [Header("Görünüş")]
        public SpikeStyle style = SpikeStyle.Soft;
        public SpikeDirection direction = SpikeDirection.Both;
        [Min(0f)] public float spikeHeight = 0.6f;
        [Min(0.05f)] public float spacing = 0.45f;
        [Min(0f)] public float coreThickness = 0.24f;
        [Min(0f)] public float taperLength = 1.2f;

        [Header("Hedefe otur")]
        public Component fitTarget;
        public float fitGap = 0.5f;

        [Header("Ortak ayarlar")]
        public SpikePathSettingsSO settings;

        private readonly List<SubPath> _subPaths = new List<SubPath>();
        private Mesh _mesh;
        private MaterialPropertyBlock _block;

        public IReadOnlyList<SubPath> SubPaths => _subPaths;

        /// <summary>x = normal yönünde ofset, y = edgeRadius. Ayar atanmamışsa sıfır.</summary>
        public Vector2 CurrentKillBand => settings != null
            ? SpikePathMath.KillBand(direction, coreThickness, spikeHeight, settings.KillFraction(style))
            : Vector2.zero;

        private void OnEnable()
        {
            Rebuild();
            if (Application.isPlaying && settings == null)
                Debug.LogWarning($"{name}: SpikePathSettingsSO atanmamış, diken yolu öldürmüyor.", this);
        }

        private void OnDestroy()
        {
            if (_mesh != null) DestroyObject(_mesh);
        }

#if UNITY_EDITOR
        // OnValidate içinde bileşen eklenip silinemez: kurulum bir sonraki editör adımına ertelenir.
        private void OnValidate()
        {
            UnityEditor.EditorApplication.delayCall -= RebuildDelayed;
            UnityEditor.EditorApplication.delayCall += RebuildDelayed;
        }

        private void RebuildDelayed()
        {
            if (this != null && isActiveAndEnabled) Rebuild();
        }
#endif

        public void Rebuild()
        {
            float spiky = coreThickness * 0.5f + spikeHeight * SpikeReach + EdgePadding;
            float bare = coreThickness * 0.5f + EdgePadding;
            float extentOut = direction == SpikeDirection.Inward ? bare : spiky;
            float extentIn = direction == SpikeDirection.Outward ? bare : spiky;

            Vector2 size = Vector2.Max(shape == SpikePathShape.RoundedBox ? halfSize : radii, new Vector2(MinSize, MinSize));
            // İç tarafta şerit kendi üstüne katlanmasın.
            float corner = SpikePathMath.ClampCornerRadius(size, cornerRadius, extentIn);

            _subPaths.Clear();
            _subPaths.AddRange(SpikePathMath.BuildSubPaths(shape, size, corner, lineLength, visibleRanges));

            RebuildMesh(extentOut, extentIn);
            RebuildColliders();
            ApplyProperties();
        }

        private void RebuildMesh(float extentOut, float extentIn)
        {
            // Mesh asset olarak ya da sahneye kaydedilmez; her uyanışta yeniden kurulur.
            if (_mesh == null) _mesh = new Mesh { name = "SpikePath", hideFlags = HideFlags.DontSave };
            SpikePathMeshBuilder.Build(_mesh, _subPaths, extentOut, extentIn);
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        private void RebuildColliders()
        {
            var colliders = GetComponents<EdgeCollider2D>();
            int used = 0;

            if (settings != null)
            {
                Vector2 band = CurrentKillBand;
                foreach (var path in _subPaths)
                {
                    // edgeRadius uçlarda yuvarlak taşar: o kadar ve ayrıca endInset kadar kısalt.
                    var points = SpikePathMath.OffsetAndTrim(path, band.x, band.y + settings.endInset);
                    if (points.Count < 2) continue;

                    var edge = used < colliders.Length ? colliders[used] : gameObject.AddComponent<EdgeCollider2D>();
                    used++;
                    edge.isTrigger = true;
                    edge.offset = Vector2.zero;
                    edge.edgeRadius = band.y;
                    edge.SetPoints(points);
                }
            }

            for (int i = used; i < colliders.Length; i++) DestroyObject(colliders[i]);
        }

        private void ApplyProperties()
        {
            var meshRenderer = GetComponent<MeshRenderer>();
            if (_block == null) _block = new MaterialPropertyBlock();
            meshRenderer.GetPropertyBlock(_block);
            _block.SetFloat(StyleId, (float)style);
            _block.SetFloat(SpikeHeightId, spikeHeight);
            _block.SetFloat(SpacingId, spacing);
            _block.SetFloat(CoreId, coreThickness);
            _block.SetFloat(TaperId, taperLength);
            _block.SetFloat(DirId, (float)direction);
            meshRenderer.SetPropertyBlock(_block);
        }

        private static void DestroyObject(Object target)
        {
            if (Application.isPlaying) Destroy(target);
            else DestroyImmediate(target);
        }
    }
}
