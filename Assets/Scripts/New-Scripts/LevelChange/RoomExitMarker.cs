using New_Scripts.Death;
using UnityEngine;

namespace New_Scripts.LevelChange
{
    /// <summary>
    /// Odanın altında isteğe bağlı çıkış istisnası (docs/oda-gecis-plani.md §5). Oyuncunun geçiş anındaki noktası
    /// kutunun içindeyse uygulanır. Wall: görünmez duvar (RoomWall katmanı, tırmanılmaz); NoTransition: geçiş yok;
    /// ToRoom: hedef oda elle seçilir. Checkpoint alanı doluysa geçişte en yakın yerine o etkinleşir.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class RoomExitMarker : MonoBehaviour
    {
        /// <summary>Fizik katmanı: oyuncuyu durdurur ama duvar/tırmanma algısına girmez.</summary>
        public const string WallLayerName = "RoomWall";

        [SerializeField] private ExitMarkerMode mode = ExitMarkerMode.NoTransition;
        [SerializeField] private Room targetRoom;
        [SerializeField] private Checkpoint checkpointOverride;

        public ExitMarkerMode Mode => mode;
        public Room TargetRoom => targetRoom;
        public Checkpoint CheckpointOverride => checkpointOverride;

        private BoxCollider2D _box;

        private void Awake() => Apply();

#if UNITY_EDITOR
        // Inspector'da mod değişince kutu ve katman hemen güncellensin. Katman değişimi OnValidate içinde
        // SendMessage uyarısı verdiği için bir editör adımı ertelenir.
        private void OnValidate()
        {
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this != null) Apply();
            };
        }
#endif

        /// <summary>Kodla kurulum (testler, editör araçları).</summary>
        public void Configure(ExitMarkerMode newMode, Room target = null, Checkpoint checkpoint = null)
        {
            mode = newMode;
            targetRoom = target;
            checkpointOverride = checkpoint;
            Apply();
        }

        private void Apply()
        {
            if (_box == null) _box = GetComponent<BoxCollider2D>();
            bool wall = mode == ExitMarkerMode.Wall;
            _box.isTrigger = !wall;
            if (wall)
            {
                int layer = LayerMask.NameToLayer(WallLayerName);
                if (layer >= 0) gameObject.layer = layer;
                else Debug.LogWarning($"RoomExitMarker: '{WallLayerName}' katmanı yok, duvar oyuncuyu durdurmaz.");
            }
            else if (gameObject.layer == LayerMask.NameToLayer(WallLayerName))
            {
                gameObject.layer = 0; // duvar modundan çıkınca Default
            }
        }

        /// <summary>Dünya noktası kutunun içinde mi (dönmemiş kutu varsayımı).</summary>
        public bool Contains(Vector2 point)
        {
            if (_box == null) _box = GetComponent<BoxCollider2D>();
            Bounds b = _box.bounds;
            return point.x >= b.min.x && point.x <= b.max.x && point.y >= b.min.y && point.y <= b.max.y;
        }
    }
}
