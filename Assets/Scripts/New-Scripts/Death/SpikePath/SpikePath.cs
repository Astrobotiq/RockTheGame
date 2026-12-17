using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace New_Scripts.Death
{
    /// <summary>
    /// Yay/oval, yuvarlak kutu, çizgi ya da karo dış hattı (Duvar) boyunca diken yolu: değerlerden şerit mesh, alt yol başına trigger
    /// PolygonCollider2D öldürme bandı (<see cref="SpikeKillBand"/>) ve shader parametreleri üretir. Kurulum yerel uzaydadır;
    /// transform ölçeği hesaba katılmaz. Objedeki bütün PolygonCollider2D (ve eski EdgeCollider2D) bu bileşene aittir.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class SpikePath : MonoBehaviour
    {
        private const float MinSize = 0.01f;
        // Şerit iç tarafta merkeze en çok yarıçapın bu oranı kadar yaklaşır.
        private const float InnerLimitFraction = 0.9f;
        /// <summary>Duvar şeklinde açık uçta dikenlerin incelme boyu (U3); <see cref="taperLength"/> orada kullanılmaz.</summary>
        public const float SurfaceTaperLength = 0.8f;
        // Shader _Dir: 0 iki yana, 1 dışa, 2 içe, 3 duvar (dışa diken, gövde yüzeyden tam kalınlıkla dışarıda).
        private const float SurfaceDirValue = 3f;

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

        [Header("Duvar")]
        [Tooltip("Dış hattı izlenecek karolar (odanın Ground'u). Yalnız Duvar şeklinde.")]
        public Tilemap surfaceTilemap;
        [Tooltip("Yolun başı, SpikePath yerel uzayında; en yakın dış hat noktasına 0.5 adımla yapışır.")]
        public Vector2 surfaceStart;
        [Tooltip("Yolun sonu, SpikePath yerel uzayında; başlangıçla aynı döngüde olmalı.")]
        public Vector2 surfaceEnd;
        [Tooltip("Dış hattı hangi yönde dolaşacağı: açık = dolu taraf yürüyüşün sağında.")]
        public bool surfaceForward = true;
        [Tooltip("Başlangıçtan çıkıp dış hattın tamamını dolaş (bitiş yok sayılır).")]
        public bool surfaceClosed;

        [Header("Görünüş")]
        public SpikeStyle style = SpikeStyle.Soft;
        [Tooltip("Duvar şeklinde yok sayılır: diken daima dışa.")]
        public SpikeDirection direction = SpikeDirection.Both;
        [Min(0f)] public float spikeHeight = 1.0f;
        [Min(0.05f)] public float spacing = 0.6f;
        [Min(0f)] public float coreThickness = 0.16f;
        [Tooltip("Açık uçta dikenlerin incelme boyu. Duvar şeklinde yok sayılır (0.8).")]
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
            ? SpikePathMath.KillBand(EffectiveDirection, coreThickness, spikeHeight, InnerHeight, settings.KillFraction(style))
            : Vector2.zero;

        /// <summary>İç taraftaki dikenler yarıçap yüzünden kısaldı (ya da hiç sığmadı).</summary>
        public bool InnerExtentClamped => InnerHeight < spikeHeight;

        /// <summary>
        /// Diken boyunun uçlarda inceldiği uzunluk: shader (_Taper) ve öldürme bandı aynı değeri okur;
        /// SZ5 incelme boyunu değiştirince bant da izler.
        /// </summary>
        public float EffectiveTaperLength => shape == SpikePathShape.Surface ? SurfaceTaperLength : taperLength;

        /// <summary>Kurulumda kullanılan köşe yarıçapı: şeridin iç uzanımı ve kutu boyuyla sınırlı.</summary>
        public float EffectiveCornerRadius => SpikePathMath.ClampCornerRadius(AngularSize, cornerRadius, ExtentIn);

        /// <summary>Duvar şeklinde diken daima dışadır; <see cref="direction"/> alanı orada kullanılmaz.</summary>
        public SpikeDirection EffectiveDirection => shape == SpikePathShape.Surface ? SpikeDirection.Outward : direction;

        private float BareExtent => coreThickness * 0.5f + SpikePathMath.EdgePadding;

        // Duvar şeklinde şerit yüzeyde biter (orta çizgi yüzeyden gövde/2 dışarıda): karonun içine mesh girmez.
        private float ExtentIn => shape == SpikePathShape.Surface ? coreThickness * 0.5f
            : direction == SpikeDirection.Outward ? BareExtent : BareExtent + InnerHeight * SpikePathMath.SpikeReach;

        private Vector2 AngularSize =>
            Vector2.Max(shape == SpikePathShape.RoundedBox ? halfSize : radii, new Vector2(MinSize, MinSize));

        // Merkeze bakan tarafın diken boyu. Dışa yönde o tarafta diken yoktur, sınırlama sayılmaz.
        private float InnerHeight
        {
            get
            {
                if (EffectiveDirection == SpikeDirection.Outward) return spikeHeight;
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

        // SetPath prefab instance'ında noktaları override olarak yazar; nokta sayısı düşünce dizi dışında kalan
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
            foreach (var edge in GetComponents<PolygonCollider2D>())
                UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(edge);
            var root = UnityEditor.PrefabUtility.GetOutermostPrefabInstanceRoot(gameObject);
            if (root != null)
                UnityEditor.PrefabUtility.RemoveUnusedOverrides(new[] { root }, UnityEditor.InteractionMode.AutomatedAction);
        }
#endif

        public void Rebuild()
        {
            float extentOut = EffectiveDirection == SpikeDirection.Inward ? BareExtent : BareExtent + spikeHeight * SpikePathMath.SpikeReach;

            _subPaths.Clear();
            if (shape == SpikePathShape.Surface)
            {
                if (TryBuildSurface(out SubPath surface)) _subPaths.Add(surface);
            }
            else
            {
                // Köşe yarıçapı sınırlanır: iç tarafta şerit kendi üstüne katlanmasın.
                _subPaths.AddRange(SpikePathMath.BuildSubPaths(shape, AngularSize, EffectiveCornerRadius, lineLength, visibleRanges));
            }

            RebuildMesh(extentOut, ExtentIn);
            RebuildColliders();
            ApplyProperties();
#if UNITY_EDITOR
            ScheduleOverrideCleanup();
#endif
        }

        /// <summary>Tilemap'in dolu hücreleri (HasTile), hücre uzayında.</summary>
        public static List<Vector2Int> CollectCells(Tilemap tilemap)
        {
            var cells = new List<Vector2Int>();
            foreach (Vector3Int cell in tilemap.cellBounds.allPositionsWithin)
                if (tilemap.HasTile(cell)) cells.Add(new Vector2Int(cell.x, cell.y));
            return cells;
        }

        // Karolar Tilemap'ten (HasTile) hücre uzayında okunur; hücre uzayı yerel uzaya yalnız kayar (ölçek 1, dönüş yok).
        private bool TryBuildSurface(out SubPath subPath)
        {
            subPath = null;
            if (surfaceTilemap == null) return false;

            List<Vector2Int> cells = CollectCells(surfaceTilemap);
            if (cells.Count == 0) return false;

            Vector2 offset = transform.InverseTransformPoint(surfaceTilemap.CellToWorld(Vector3Int.zero));
            SpikeSurfaceCenterline.TryBuild(cells, offset, surfaceStart, surfaceEnd, surfaceForward, surfaceClosed,
                coreThickness * 0.5f, spikeHeight, out subPath);
#if UNITY_EDITOR
            if (!Application.isPlaying) WarnNonSquareTiles(cells);
#endif
            return subPath != null;
        }

#if UNITY_EDITOR
        // Dış hat tam kare karo varsayar. Collider'ı sprite şeklinden gelen ve birim kare olmayan karo yola oturmaz.
        private void WarnNonSquareTiles(List<Vector2Int> cells)
        {
            var shape = new List<Vector2>();
            var checkedSprites = new HashSet<Sprite>();
            foreach (Vector2Int c in cells)
            {
                var cell = new Vector3Int(c.x, c.y, 0);
                if (surfaceTilemap.GetColliderType(cell) != Tile.ColliderType.Sprite) continue;
                Sprite sprite = surfaceTilemap.GetSprite(cell);
                if (sprite == null || !checkedSprites.Add(sprite)) continue;

                for (int i = 0; i < sprite.GetPhysicsShapeCount(); i++)
                {
                    sprite.GetPhysicsShape(i, shape);
                    if (SpikeSurfaceCenterline.IsUnitSquareShape(shape, surfaceTilemap.cellSize.x)) continue;
                    Debug.LogWarning($"{name}: {surfaceTilemap.name} karosu {c} tam kare collider değil ({sprite.name}); duvar dikeni ona oturmaz.", this);
                    break;
                }
            }
        }
#endif

        private void RebuildMesh(float extentOut, float extentIn)
        {
            // Mesh asset olarak ya da sahneye kaydedilmez; her uyanışta yeniden kurulur.
            if (_mesh == null) _mesh = new Mesh { name = "SpikePath", hideFlags = HideFlags.DontSave };
            SpikePathMeshBuilder.Build(_mesh, _subPaths, extentOut, extentIn, coreThickness * 0.5f);
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        private SpikeKillBand.Profile BandProfile()
        {
            float kill = settings != null ? settings.KillFraction(style) : 0f;
            SpikeDirection dir = EffectiveDirection;
            Vector2 size = AngularSize;
            return new SpikeKillBand.Profile
            {
                HalfCore = coreThickness * 0.5f,
                OutSpike = dir != SpikeDirection.Inward ? spikeHeight * kill : 0f,
                InSpike = dir != SpikeDirection.Outward ? InnerHeight * kill : 0f,
                TaperLength = EffectiveTaperLength,
                Surface = shape == SpikePathShape.Surface,
                InnerLimit = shape == SpikePathShape.Line || shape == SpikePathShape.Surface
                    ? float.PositiveInfinity
                    : InnerLimitFraction * Mathf.Min(size.x, size.y)
            };
        }

        // Alt yol başına bir PolygonCollider2D trigger bant. Eski sürümün EdgeCollider2D'leri yenisi kurulduktan sonra
        // kaldırılır (DeathZone son Collider2D'nin silinmesine izin vermez); ikisi birden öldürmesin.
        private void RebuildColliders()
        {
            var colliders = GetComponents<PolygonCollider2D>();
            var legacy = GetComponents<EdgeCollider2D>();
            int used = 0;

            if (settings != null)
            {
                SpikeKillBand.Profile profile = BandProfile();
                foreach (var path in _subPaths)
                {
                    var loops = SpikeKillBand.Build(path, profile);
                    if (loops.Count == 0) continue;

                    var poly = used < colliders.Length ? colliders[used] : gameObject.AddComponent<PolygonCollider2D>();
                    used++;
                    poly.enabled = true;
                    poly.isTrigger = true;
                    poly.offset = Vector2.zero;
                    poly.pathCount = loops.Count;
                    for (int i = 0; i < loops.Count; i++) poly.SetPath(i, loops[i]);
                }
            }

            // DeathZone son Collider2D'nin silinmesine izin vermez: hiç alan kalmadıysa birini kapalı tut.
            int keep = 0;
            if (used == 0 && TryGetComponent(out DeathZone _))
            {
                if (colliders.Length > 0) { colliders[0].enabled = false; keep = 1; }
                else if (legacy.Length > 0) { legacy[0].enabled = false; keep = -1; }
            }

            for (int i = Mathf.Max(used, keep > 0 ? 1 : 0); i < colliders.Length; i++) Remove(colliders[i]);
            for (int i = keep < 0 ? 1 : 0; i < legacy.Length; i++) Remove(legacy[i]);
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
            _block.SetFloat(TaperId, EffectiveTaperLength);
            _block.SetFloat(DirId, shape == SpikePathShape.Surface ? SurfaceDirValue : (float)direction);
            meshRenderer.SetPropertyBlock(_block);
        }

        private static void Remove(Object target)
        {
            if (Application.isPlaying) Destroy(target);
            else DestroyImmediate(target);
        }
    }
}
