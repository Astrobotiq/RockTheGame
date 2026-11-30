using UnityEngine;

namespace New_Scripts.Collectible
{
    /// <summary>Kavanozun kaç zincirle asıldığı.</summary>
    public enum FairyJarChainLayout
    {
        /// <summary>Tek zincir, düz yukarı.</summary>
        Single,
        /// <summary>İki zincir, iki yana açık V; kavanoz ortada.</summary>
        V
    }

    /// <summary>
    /// Kavanozun zinciri, level tasarımı için. Zincirin tavan uçları (<see cref="anchors"/>) odaya göre saklanır, kavanoz ucu
    /// kavanozdan okunur: kavanozu taşıyınca zincir onu izler, oda taşınınca tavan uçları da gelir.
    /// <list type="bullet">
    /// <item><see cref="AutoAttach"/> açıkken kavanoz her taşındığında tavan yeniden bulunur (tek zincir düz yukarı, V iki yana
    /// <c>vAngleDeg</c> açıyla). Scene'de bir tavan ucunu elle sürüklemek otomatiği kapatır; Inspector'daki "Tavana bağla" yeniden açar.</item>
    /// <item>Tavan bulunamazsa eski uçlar korunur.</item>
    /// </list>
    /// Çizim şimdilik bir <see cref="LineRenderer"/>; zincirin son görseli (boncuklu ip) aynı uç noktalarını kullanır.
    /// Oyun sırasında zinciri <see cref="FairyJarSwing"/> simüle eder ve çizer; bu bileşen tavan uçlarının kaynağıdır.
    /// </summary>
    [ExecuteAlways]
    public class FairyJarChain : MonoBehaviour
    {
        [SerializeField] private LineRenderer line;
        [SerializeField] private FairyJarChainLayout layout = FairyJarChainLayout.Single;
        [Tooltip("Açıkken kavanoz taşınınca zincir tavana kendiliğinden yeniden bağlanır. Bir ucu elle sürüklemek kapatır.")]
        [SerializeField] private bool autoAttach = true;
        [Tooltip("Tavan sayılan katmanlar (oyuncunun katı zemin maskesi).")]
        [SerializeField] private LayerMask ceilingMask = 1 << 6;
        [Tooltip("V düzeninde zincirlerin dikeyle yaptığı açı (derece).")]
        [SerializeField, Range(5f, 70f)] private float vAngleDeg = 30f;
        [Tooltip("Tavan aranacak en uzak mesafe (birim).")]
        [SerializeField, Min(1f)] private float maxReach = 30f;
        [Tooltip("Zincirin kavanoza bağlandığı nokta (kavanozun yerel uzayı; kapağın ortası).")]
        [SerializeField] private Vector2 attachOffset = new Vector2(0f, 0.5f);
        [Tooltip("Tavan uçları, kavanozun ebeveynine (odaya) göre. Elle değiştirilebilir ya da Scene'de sürüklenir.")]
        [SerializeField] private Vector2[] anchors = new Vector2[0];
        [SerializeField, HideInInspector] private Vector2 attachedFrom;

        private readonly RaycastHit2D[] _hits = new RaycastHit2D[16];

        public FairyJarChainLayout Layout { get => layout; set => layout = value; }
        public bool AutoAttach { get => autoAttach; set => autoAttach = value; }
        public int AnchorCount => anchors.Length;
        public LineRenderer Line => line;

        /// <summary>Zincirin kavanozdaki ucu, dünya uzayında.</summary>
        public Vector2 AttachPoint => transform.TransformPoint(attachOffset);

        /// <summary>Kodla kurulum (testler).</summary>
        public void Configure(LineRenderer lineRenderer, LayerMask mask, Vector2 offset)
        {
            line = lineRenderer;
            ceilingMask = mask;
            attachOffset = offset;
        }

        public Vector2 GetAnchorWorld(int index) => ToWorld(anchors[index]);

        /// <summary>Bir tavan ucunu dünya konumuna taşır (Scene'de sürükleme). Otomatik bağlamayı kapatır.</summary>
        public void SetAnchorWorld(int index, Vector2 world)
        {
            anchors[index] = ToLocal(world);
            autoAttach = false;
            Redraw();
        }

        /// <summary>Tavanı bulur ve uçları oraya koyar. Bulunamayan uç olursa hiçbir şey değişmez, false döner.</summary>
        public bool AttachToCeiling()
        {
            Vector2 origin = AttachPoint;
            Vector2[] found;
            if (layout == FairyJarChainLayout.Single)
            {
                if (!CastUp(origin, Vector2.up, out Vector2 top)) return false;
                found = new[] { top };
            }
            else
            {
                float a = vAngleDeg * Mathf.Deg2Rad;
                var leftDir = new Vector2(-Mathf.Sin(a), Mathf.Cos(a));
                var rightDir = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                if (!CastUp(origin, leftDir, out Vector2 l) || !CastUp(origin, rightDir, out Vector2 r)) return false;
                found = new[] { l, r };
            }

            anchors = new Vector2[found.Length];
            for (int i = 0; i < found.Length; i++) anchors[i] = ToLocal(found[i]);
            attachedFrom = ToLocal(origin);
            Redraw();
            return true;
        }

        /// <summary>Otomatik açıkken kavanoz taşındıysa yeniden bağlar, sonra çizer.</summary>
        public void Refresh()
        {
            bool layoutChanged = anchors.Length != (layout == FairyJarChainLayout.Single ? 1 : 2);
            bool moved = (ToLocal(AttachPoint) - attachedFrom).sqrMagnitude > 1e-8f;
            if (autoAttach && (moved || layoutChanged)) AttachToCeiling();
            Redraw();
        }

        /// <summary>Çizgiyi tavan uçları ve kavanoz ucundan yeniden kurar (dünya uzayı).</summary>
        public void Redraw()
        {
            if (line == null) return;
            Vector3 jar = AttachPoint;
            Vector3[] points;
            if (anchors.Length == 0) points = new Vector3[0];
            else if (anchors.Length == 1) points = new Vector3[] { ToWorld(anchors[0]), jar };
            else points = new Vector3[] { ToWorld(anchors[0]), jar, ToWorld(anchors[1]) };
            // Çizgi kavanoza göre (yerel) saklanır: prefab ile sahnedeki örneği farklı yerde dursa da aynı değerler, override yok.
            Transform space = line.transform;
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 p = space.InverseTransformPoint(points[i]);
                points[i] = new Vector3(Round(p.x), Round(p.y), 0f);
            }

            // Yalnızca değişince yaz: sahne açılışında boşuna kirli sahne / prefab override üretmesin.
            if (!line.useWorldSpace && line.positionCount == points.Length)
            {
                bool same = true;
                for (int i = 0; i < points.Length && same; i++)
                    same = (line.GetPosition(i) - points[i]).sqrMagnitude < 1e-8f;
                if (same) return;
            }

            line.useWorldSpace = false;
            line.positionCount = points.Length;
            line.SetPositions(points);
            MarkDirty();
        }

        private void OnEnable()
        {
            Redraw();
#if UNITY_EDITOR
            // ExecuteAlways Update'i Edit Mode'da yalnızca sahne değişince ve güvenilmez çalışıyor: editör döngüsüne bağlan.
            UnityEditor.EditorApplication.update -= EditorTick;
            if (!Application.isPlaying) UnityEditor.EditorApplication.update += EditorTick;
#endif
        }

        private void OnDisable()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.update -= EditorTick;
#endif
        }

        // Oyunda kavanoz sabit; zincir yalnızca editörde canlı izlenir.
        private void EditorTick()
        {
            if (this == null || Application.isPlaying || !transform.hasChanged) return;
            transform.hasChanged = false;
            Refresh();
        }

        private void OnValidate()
        {
            if (!isActiveAndEnabled) return;
            Refresh();
        }

        private bool CastUp(Vector2 origin, Vector2 dir, out Vector2 point)
        {
            point = default;
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(ceilingMask);
            int count = gameObject.scene.IsValid()
                ? gameObject.scene.GetPhysicsScene2D().Raycast(origin, dir, maxReach, filter, _hits)
                : Physics2D.Raycast(origin, dir, filter, _hits, maxReach);

            float best = float.MaxValue;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                Collider2D c = _hits[i].collider;
                if (c == null || c.isTrigger || c.transform.IsChildOf(transform)) continue;
                if (_hits[i].distance < best)
                {
                    best = _hits[i].distance;
                    point = _hits[i].point;
                    found = true;
                }
            }
            return found;
        }

        // Float gürültüsü (ör. 251.22168 / 251.22170) prefab ile örnek arasında override üretmesin.
        private static float Round(float v) => Mathf.Round(v * 1000f) / 1000f;

        private Vector2 ToLocal(Vector2 world) => transform.parent != null ? (Vector2)transform.parent.InverseTransformPoint(world) : world;
        private Vector2 ToWorld(Vector2 local) => transform.parent != null ? (Vector2)transform.parent.TransformPoint(local) : local;

        private void MarkDirty()
        {
#if UNITY_EDITOR
            if (Application.isPlaying) return;
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.EditorUtility.SetDirty(line);
            UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(this);
            UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(line);
#endif
        }
    }
}
