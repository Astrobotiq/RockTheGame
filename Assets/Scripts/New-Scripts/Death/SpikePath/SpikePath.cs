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
        private const float MinSize = 0.01f;
        // Şerit iç tarafta merkeze en çok yarıçapın bu oranı kadar yaklaşır.
        private const float InnerLimitFraction = 0.9f;

        private static readonly int StyleId = Shader.PropertyToID("_Style");
        private static readonly int SpikeHeightId = Shader.PropertyToID("_SpikeHeight");
        private static readonly int SpikeHeightInId = Shader.PropertyToID("_SpikeHeightIn");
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
        [Min(0f)] public float spikeHeight = 1.0f;
        [Min(0.05f)] public float spacing = 0.6f;
        [Min(0f)] public float coreThickness = 0.16f;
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
            ? SpikePathMath.KillBand(direction, coreThickness, spikeHeight, InnerHeight, settings.KillFraction(style))
            : Vector2.zero;

        /// <summary>İç taraftaki dikenler yarıçap yüzünden kısaldı (ya da hiç sığmadı).</summary>
        public bool InnerExtentClamped => InnerHeight < spikeHeight;

        /// <summary>Kurulumda kullanılan köşe yarıçapı: şeridin iç uzanımı ve kutu boyuyla sınırlı.</summary>
        public float EffectiveCornerRadius => SpikePathMath.ClampCornerRadius(AngularSize, cornerRadius, ExtentIn);

        private float BareExtent => coreThickness * 0.5f + SpikePathMath.EdgePadding;

        private float ExtentIn => direction == SpikeDirection.Outward ? BareExtent : BareExtent + InnerHeight * SpikePathMath.SpikeReach;

        private Vector2 AngularSize =>
            Vector2.Max(shape == SpikePathShape.RoundedBox ? halfSize : radii, new Vector2(MinSize, MinSize));

        // Merkeze bakan tarafın diken boyu. Dışa yönde o tarafta diken yoktur, sınırlama sayılmaz.
        private float InnerHeight
        {
            get
            {
                if (direction == SpikeDirection.Outward) return spikeHeight;
                Vector2 size = AngularSize;
                float limit = shape == SpikePathShape.Line ? float.PositiveInfinity : InnerLimitFraction * Mathf.Min(size.x, size.y);
                return SpikePathMath.InnerSpikeHeight(spikeHeight, coreThickness, limit);
            }
        }

        private void OnEnable()
        {
            Rebuild();
            if (Application.isPlaying && settings == null)
                Debug.LogWarning($"{name}: SpikePathSettingsSO atanmamış, diken yolu öldürmüyor.", this);
        }

        private void OnDestroy()
        {
            if (_mesh != null) Remove(_mesh);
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

        // SetPoints prefab instance'ında noktaları override olarak yazar; nokta sayısı düşünce dizi dışında kalan
        // eski m_Points.Array.data[i] kayıtları dosyada birikir. RemoveUnusedOverrides bunları da siler.
        private void ScheduleOverrideCleanup()
        {
            if (Application.isPlaying || !UnityEditor.PrefabUtility.IsPartOfPrefabInstance(gameObject)) return;
            UnityEditor.EditorApplication.delayCall -= CleanupDelayed;
            UnityEditor.EditorApplication.delayCall += CleanupDelayed;
        }

        private void CleanupDelayed()
        {
            if (this == null || UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return;
            // Kaydedilmeden önce override listesi eski m_Points.Array.size'ı tutar; yoksa dizi dışı kayıtlar "kullanılıyor" sayılır.
            foreach (var edge in GetComponents<EdgeCollider2D>())
                UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(edge);
            var root = UnityEditor.PrefabUtility.GetOutermostPrefabInstanceRoot(gameObject);
            if (root != null)
                UnityEditor.PrefabUtility.RemoveUnusedOverrides(new[] { root }, UnityEditor.InteractionMode.AutomatedAction);
        }
#endif

        public void Rebuild()
        {
            float extentOut = direction == SpikeDirection.Inward ? BareExtent : BareExtent + spikeHeight * SpikePathMath.SpikeReach;

            _subPaths.Clear();
            // Köşe yarıçapı sınırlanır: iç tarafta şerit kendi üstüne katlanmasın.
            _subPaths.AddRange(SpikePathMath.BuildSubPaths(shape, AngularSize, EffectiveCornerRadius, lineLength, visibleRanges));

            RebuildMesh(extentOut, ExtentIn);
            RebuildColliders();
            ApplyProperties();
#if UNITY_EDITOR
            ScheduleOverrideCleanup();
#endif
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
                    edge.enabled = true;
                    edge.isTrigger = true;
                    edge.offset = Vector2.zero;
                    edge.edgeRadius = band.y;
                    edge.SetPoints(points);
                }
            }

            // DeathZone son Collider2D'nin silinmesine izin vermez: hiç alan kalmadıysa birini kapalı tut.
            if (used == 0 && colliders.Length > 0 && TryGetComponent(out DeathZone _))
            {
                colliders[0].enabled = false;
                used = 1;
            }

            for (int i = used; i < colliders.Length; i++) Remove(colliders[i]);
        }

        private void ApplyProperties()
        {
            var meshRenderer = GetComponent<MeshRenderer>();
            if (_block == null) _block = new MaterialPropertyBlock();
            meshRenderer.GetPropertyBlock(_block);
            _block.SetFloat(StyleId, (float)style);
            _block.SetFloat(SpikeHeightId, spikeHeight);
            _block.SetFloat(SpikeHeightInId, InnerHeight);
            _block.SetFloat(SpacingId, spacing);
            _block.SetFloat(CoreId, coreThickness);
            _block.SetFloat(TaperId, taperLength);
            _block.SetFloat(DirId, (float)direction);
            meshRenderer.SetPropertyBlock(_block);
        }

        private static void Remove(Object target)
        {
            if (Application.isPlaying) Destroy(target);
            else DestroyImmediate(target);
        }
    }
}
