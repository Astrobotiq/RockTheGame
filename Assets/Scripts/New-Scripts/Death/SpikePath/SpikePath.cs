using System.Collections;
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
    public class SpikePath : MonoBehaviour, IDirectionalHazard
    {
        private const float MinSize = 0.01f;
        // Şerit iç tarafta merkeze en çok yarıçapın bu oranı kadar yaklaşır.
        private const float InnerLimitFraction = 0.9f;
        /// <summary>Duvar şeklinde açık uçta dikenlerin incelme boyu (U3); <see cref="taperLength"/> orada kullanılmaz.</summary>
        public const float SurfaceTaperLength = 0.8f;
        // Shader _Dir: 0 iki yana, 1 dışa, 2 içe, 3 duvar (dışa diken, gövde yüzeyden tam kalınlıkla dışarıda).
        private const float SurfaceDirValue = 3f;
        /// <summary>Diken bir adımda bundan fazla yer değiştirirse sıçramıştır: hareketi bilinmiyor sayılır.</summary>
        public const float MaxHazardStep = 2f;
        // Fizik motoru teması geometriden bu kadar önce bildirebilir; kesin kesişim yoksa kutu bu payla genişletilir.
        private const float ContactSlack = 0.03f;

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
        [Tooltip("Açıkken uzaklaşan oyuncu da ölür: kestirme açan tek yönlü yolu eski kurala döndürür.")]
        public bool alwaysKills;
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

        // Dokunma testi için bant dilimleri (yerel uzay); collider'larla birlikte kurulur, tetikleyicide bellek ayrılmaz.
        private readonly List<Slice> _slices = new List<Slice>();
        private readonly List<SpikeKillBand.CrossSection> _sections = new List<SpikeKillBand.CrossSection>();
        private PieceHit[] _hits = new PieceHit[0];
        private readonly Vector2[] _box = new Vector2[4];
        private readonly Vector2[] _quad = new Vector2[4];
        private Matrix4x4 _stepStartPose;
        private bool _hasStepStartPose;
        private Rigidbody2D _body;
        private static readonly WaitForFixedUpdate EndOfStep = new WaitForFixedUpdate();

        // Parça: iç köşeler arasındaki yol bölümü; her parça tek yön verir.
        private struct Slice
        {
            public SpikeKillBand.CrossSection A, B;
            public int Piece;
        }

        private struct PieceHit
        {
            public bool Hit;
            public float Distance, Alignment;
            public Vector2 Point, Facing;
        }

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

        public bool IsDirectional => EffectiveDirection != SpikeDirection.Both && !alwaysKills;

        public bool TryGetContact(Bounds playerBox, List<Vector2> facings, out Vector2 hazardStep)
        {
            facings.Clear();
            hazardStep = Vector2.zero;
            Vector2 localPoint = Vector2.zero;
            Matrix4x4 correction = PhysicsCorrection();
            Matrix4x4 toTransform = correction.inverse;
            if (FindContacts(playerBox, toTransform, 0f) || FindContacts(playerBox, toTransform, ContactSlack))
            {
                float nearest = float.PositiveInfinity;
                float sign = EffectiveDirection == SpikeDirection.Inward ? -1f : 1f;
                foreach (PieceHit hit in _hits)
                {
                    if (!hit.Hit) continue;
                    AddFacing(facings, ((Vector2)correction.MultiplyVector(transform.TransformDirection(hit.Facing * sign))).normalized);
                    if (hit.Distance >= nearest) continue;
                    nearest = hit.Distance;
                    localPoint = hit.Point;
                }
            }

            return _hasStepStartPose &&
                   TryHazardStep(_stepStartPose, correction * transform.localToWorldMatrix, localPoint, out hazardStep);
        }

        // Interpolation açık gövdenin transform'u kare arasında ara değerlenir, fizik adımının pozunu vermez:
        // transform pozundan gövdenin fizik pozuna düzeltme. Gövde yoksa birim matris.
        private Matrix4x4 PhysicsCorrection()
        {
            if (_body == null || _body.interpolation == RigidbodyInterpolation2D.None) return Matrix4x4.identity;
            Transform t = _body.transform;
            Vector2 position = _body.position;
            return Matrix4x4.TRS(new Vector3(position.x, position.y, t.position.z), Quaternion.Euler(0f, 0f, _body.rotation), Vector3.one)
                   * Matrix4x4.TRS(t.position, t.rotation, Vector3.one).inverse;
        }

        /// <summary>
        /// Yerel noktanın iki poz arasındaki dünya yer değiştirmesi. <see cref="MaxHazardStep"/>'ten büyükse false
        /// (başa saran platform gibi sıçrama) ve sıfır.
        /// </summary>
        public static bool TryHazardStep(in Matrix4x4 previous, in Matrix4x4 current, Vector2 localPoint, out Vector2 step)
        {
            step = current.MultiplyPoint3x4(localPoint) - previous.MultiplyPoint3x4(localPoint);
            if (step.sqrMagnitude <= MaxHazardStep * MaxHazardStep) return true;
            step = Vector2.zero;
            return false;
        }

        private static void AddFacing(List<Vector2> facings, Vector2 facing)
        {
            foreach (Vector2 f in facings)
                if (Vector2.Dot(f, facing) > 0.9999f) return;
            facings.Add(facing);
        }

        // Oyuncunun dünya kutusu yerelde dönük bir dörtgendir; dokunulan her parçada kutu merkezine en yakın nokta tutulur.
        private bool FindContacts(Bounds box, in Matrix4x4 toTransform, float slack)
        {
            Vector3 min = box.min, max = box.max;
            float z = transform.position.z;
            _box[0] = transform.InverseTransformPoint(toTransform.MultiplyPoint3x4(new Vector3(min.x - slack, min.y - slack, z)));
            _box[1] = transform.InverseTransformPoint(toTransform.MultiplyPoint3x4(new Vector3(max.x + slack, min.y - slack, z)));
            _box[2] = transform.InverseTransformPoint(toTransform.MultiplyPoint3x4(new Vector3(max.x + slack, max.y + slack, z)));
            _box[3] = transform.InverseTransformPoint(toTransform.MultiplyPoint3x4(new Vector3(min.x - slack, max.y + slack, z)));
            Vector2 center = (_box[0] + _box[2]) * 0.5f;

            for (int i = 0; i < _hits.Length; i++) _hits[i] = default;
            bool any = false;
            foreach (Slice slice in _slices)
            {
                _quad[0] = slice.A.Outer;
                _quad[1] = slice.B.Outer;
                _quad[2] = slice.B.Inner;
                _quad[3] = slice.A.Inner;
                if (!PolygonOverlap.Overlaps(_box, _quad)) continue;

                Vector2 a = slice.A.Position, ab = slice.B.Position - a;
                float lengthSq = ab.sqrMagnitude;
                // Gövdesiz yelpazede orta çizgi tek noktadır: merkeze bakan uç seçilir.
                float t = lengthSq > 1e-10f
                    ? Mathf.Clamp01(Vector2.Dot(center - a, ab) / lengthSq)
                    : Vector2.Dot(slice.A.FacingOut, center - a) >= Vector2.Dot(slice.B.FacingIn, center - a) ? 0f : 1f;
                Vector2 point = a + ab * t;
                Vector2 facing = Vector2.Lerp(slice.A.FacingOut, slice.B.FacingIn, t).normalized;
                float distance = Vector2.Distance(center, point);
                float alignment = Mathf.Abs(Vector2.Dot(facing, (center - point).normalized));

                PieceHit best = _hits[slice.Piece];
                // Ortak uçta iki dilim eşit uzaklıktaysa normali merkeze daha çok bakan kazanır.
                bool better = !best.Hit || distance < best.Distance - 1e-5f ||
                              (distance < best.Distance + 1e-5f && alignment > best.Alignment);
                if (better)
                    _hits[slice.Piece] = new PieceHit { Hit = true, Distance = distance, Alignment = alignment, Point = point, Facing = facing };
                any = true;
            }

            return any;
        }

        private void AddSlices(SubPath path, in SpikeKillBand.Profile profile, ref int pieceCount)
        {
            _sections.Clear();
            SpikeKillBand.AddCrossSections(path, profile, _sections);

            int first = _slices.Count, corners = 0;
            float cornerS = 0f;
            for (int i = 0; i + 1 < _sections.Count; i++)
            {
                SpikeKillBand.CrossSection a = _sections[i], b = _sections[i + 1];
                // İç köşe: aynı konumda iki miter örneği (duvara dayanan uçta tek örnek var, köşe sayılmaz).
                if (a.Slide != 0f && b.Slide != 0f && (a.Position - b.Position).sqrMagnitude < 1e-8f)
                {
                    corners++;
                    cornerS = a.S;
                    continue;
                }

                if ((a.Outer - b.Outer).sqrMagnitude < 1e-8f && (a.Inner - b.Inner).sqrMagnitude < 1e-8f) continue;
                _slices.Add(new Slice { A = a, B = b, Piece = corners });
            }

            if (path.Closed && corners > 0)
            {
                // Kapalı halkada son parça baştan sona sarar. Tek iç köşede parçanın iki ucu aynı köşededir:
                // köşenin iki yüzü de oy versin diye halka ortasından ikiye bölünür.
                for (int i = first; i < _slices.Count; i++)
                {
                    Slice slice = _slices[i];
                    if (corners == 1)
                        slice.Piece = Mathf.Repeat((slice.A.S + slice.B.S) * 0.5f - cornerS, path.Length) < path.Length * 0.5f ? 0 : 1;
                    else if (slice.Piece == corners)
                        slice.Piece = 0;
                    _slices[i] = slice;
                }
            }

            for (int i = first; i < _slices.Count; i++)
            {
                Slice slice = _slices[i];
                slice.Piece += pieceCount;
                _slices[i] = slice;
            }

            pieceCount += corners + 1;
        }

        // Adımın başı = bir önceki adımın sonu: dikeni FixedUpdate'te de Update'te de taşıyan hareket bu aralıkta kalır.
        // WaitForFixedUpdate tetikleyici geri çağrılarından sonra döner; geri çağrılar önceki pozu görür.
        private IEnumerator TrackStepPose()
        {
            while (true)
            {
                _stepStartPose = PhysicsCorrection() * transform.localToWorldMatrix;
                _hasStepStartPose = true;
                yield return EndOfStep;
            }
        }

        private void OnDisable() => StopAllCoroutines();

        private void OnEnable()
        {
            _hasStepStartPose = false;
            _body = GetComponentInParent<Rigidbody2D>();
            Rebuild();
            if (Application.isPlaying) StartCoroutine(TrackStepPose());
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
            int pieces = 0;
            _slices.Clear();

            if (settings != null)
            {
                SpikeKillBand.Profile profile = BandProfile();
                foreach (var path in _subPaths)
                {
                    var loops = SpikeKillBand.Build(path, profile);
                    if (loops.Count == 0) continue;
                    AddSlices(path, profile, ref pieces);

                    var poly = used < colliders.Length ? colliders[used] : gameObject.AddComponent<PolygonCollider2D>();
                    used++;
                    poly.enabled = true;
                    poly.isTrigger = true;
                    poly.offset = Vector2.zero;
                    poly.pathCount = loops.Count;
                    for (int i = 0; i < loops.Count; i++) poly.SetPath(i, loops[i]);
                }
            }

            _hits = new PieceHit[pieces];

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
