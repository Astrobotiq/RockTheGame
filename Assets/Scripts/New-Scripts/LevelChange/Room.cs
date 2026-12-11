using System.Collections.Generic;
using New_Scripts.Death;
using New_Scripts.Player;
using UnityEngine;
using UnityEngine.Events;

namespace New_Scripts.LevelChange
{
    public class Room : MonoBehaviour, ICameraOverrideProvider
    {
        [SerializeField] private int roomId;
        [Tooltip("Oda başlık kartında sarı kirişin üstünde yazan kısa ad (ör. \"swing & slingshot\"). Boşsa kirişte yazı olmaz.")]
        [SerializeField] private string roomTitle;
        [SerializeField] private Collider2D roomBounds;
        [SerializeField] private List<RoomTransitionTrigger> triggers;
        [SerializeField] private Checkpoint initialCheckpoint;
        
        [Header("Optimization Settings")]
        [Tooltip("Odanın içindeki platformlar, düşmanlar ve efektler bu objenin içinde olmalı.")]
        [SerializeField] private GameObject dynamicContent;
        
        [Tooltip("Bu odadan doğrudan geçilebilen komşu odalar.")]
        [SerializeField] private List<Room> neighborRooms;
        
        [Header("Camera Override Settings")]
        [SerializeField] private bool useRoomCameraOverride = false;
        [SerializeField] private CameraOverrideSettings cameraOverrideSettings;
        [SerializeField] private int cameraOverridePriority = 0;

        public int Priority => cameraOverridePriority;
        public bool IsActive => useRoomCameraOverride;
        public CameraOverrideSettings Settings => cameraOverrideSettings;
        public Transform FrameSpace => transform;

        [Header("Room Events")]
        [Tooltip("Oyuncu bu odaya tam olarak girdiğinde tetiklenir.")]
        public UnityEvent OnRoomEntered;
        
        [Tooltip("Oyuncu bu odadan çıktığında tetiklenir.")]
        public UnityEvent OnRoomExited;

        public int RoomId => roomId;
        public string RoomTitle => roomTitle;
        public Collider2D RoomBounds => roomBounds;
        /// <summary>Oda uyuyunca kapanan içerik; yoksa null. Multiplayer dash tuzağı buraya eklenir.</summary>
        public GameObject DynamicContent => dynamicContent;
        
        public Checkpoint InitialCheckpoint => initialCheckpoint;

        /// <summary>Noktayı içeren çıkış işareti (odanın altındakiler); yoksa null.</summary>
        public RoomExitMarker FindExitMarker(Vector2 point)
        {
            foreach (var marker in GetComponentsInChildren<RoomExitMarker>(false))
                if (marker.Contains(point)) return marker;
            return null;
        }

        /// <summary>Girişe en yakın checkpoint (odanın altındakiler); yoksa null.</summary>
        public Checkpoint FindNearestCheckpoint(Vector2 entry)
        {
            var checkpoints = GetComponentsInChildren<Checkpoint>(true);
            var points = new List<Vector2>(checkpoints.Length);
            foreach (var c in checkpoints) points.Add(c.transform.position);
            int index = RoomGraph.NearestIndex(entry, points);
            return index < 0 ? null : checkpoints[index];
        }
        
        public List<Room> NeighborRooms => neighborRooms;

        /// <summary>RoomManager grafikten hesaplanan komşuları yazar (serialize alan OG8'de silinir).</summary>
        internal void SetNeighbors(List<Room> neighbors) => neighborRooms = neighbors;

        /// <summary>
        /// Oda sınırının dünya dikdörtgenleri: tek BoxCollider2D ya da CompositeCollider2D altındaki
        /// (usedByComposite) kutular. Döndürülmüş kutu desteklenmez (denetim uyarır). Sınır yoksa boş liste.
        /// </summary>
        public RoomShape Shape => new RoomShape(roomId, CollectAreas());

        private List<Rect> CollectAreas()
        {
            var areas = new List<Rect>();
            if (roomBounds == null) return areas;

            if (roomBounds is CompositeCollider2D)
            {
                foreach (var box in roomBounds.GetComponentsInChildren<BoxCollider2D>(true))
                    if (box.compositeOperation != Collider2D.CompositeOperation.None)
                        areas.Add(BoxToRect(box));
            }
            else if (roomBounds is BoxCollider2D single)
            {
                areas.Add(BoxToRect(single));
            }
            else
            {
                Bounds b = roomBounds.bounds;
                areas.Add(new Rect(b.min.x, b.min.y, b.size.x, b.size.y));
            }
            return areas;
        }

        private static Rect BoxToRect(BoxCollider2D box)
        {
            // bounds fizik adımına kadar sıfır dönebilir (yeni eklenen kutu, editör): boyut ve konumdan hesapla.
            Transform t = box.transform;
            Vector3 center = t.TransformPoint(box.offset);
            Vector3 scale = t.lossyScale;
            Vector2 size = new Vector2(box.size.x * Mathf.Abs(scale.x), box.size.y * Mathf.Abs(scale.y));
            return new Rect(center.x - size.x * 0.5f, center.y - size.y * 0.5f, size.x, size.y);
        }

        public bool OverrideDynamicZoom => useRoomCameraOverride && cameraOverrideSettings != null && cameraOverrideSettings.overrideZoom;
        public float OverrideCameraSize => (useRoomCameraOverride && cameraOverrideSettings != null) ? cameraOverrideSettings.cameraSize : 8f;

        private bool _isCurrent = false;

        /// <summary>Oyuncu şu anda bu odada mı.</summary>
        public bool IsCurrent => _isCurrent;

        private void Awake()
        {
            if (triggers == null)
                triggers = new List<RoomTransitionTrigger>();

            foreach (var trigger in GetComponentsInChildren<RoomTransitionTrigger>(true))
            {
                if (!triggers.Contains(trigger))
                {
                    triggers.Add(trigger);
                }
            }
        }

        // 1. Durum: Oyuncu bu odanın içindeyken (Her şey aktif)
        public void SetAsCurrent()
        {
            _isCurrent = true;

            if (dynamicContent != null)
                dynamicContent.SetActive(true);

            // Kapı tetikleyicileri artık açılmaz: geçişi RoomTracker oda sınırından verir (OG3).
            
            if (useRoomCameraOverride && New_Scripts.Player.CameraController.Instance != null)
            {
                New_Scripts.Player.CameraController.Instance.RegisterOverride(this);
            }

            OnRoomEntered?.Invoke();
        }

        // 2. Durum: Oyuncu komşu odadayken (Ön yükleme: İçerik aktif, kapılar kapalı)
        public void SetAsNeighbor()
        {
            bool wasCurrent = _isCurrent;
            _isCurrent = false;

            if (dynamicContent != null)
                dynamicContent.SetActive(true);

            // Oyuncu henüz bu odada değil, kapı tetikleyicileri yanlışlıkla çalışmasın
            foreach (var trigger in triggers)
                trigger.Disable();

            // Yalnız şu anki oda kamera override'ı taşır; komşuda kalırsa geri dönülen odanın zoom'unu ezer.
            if (useRoomCameraOverride && New_Scripts.Player.CameraController.Instance != null)
            {
                New_Scripts.Player.CameraController.Instance.UnregisterOverride(this);
            }

            if (wasCurrent)
            {
                OnRoomExited?.Invoke();
            }
        }

        // 3. Durum: Oyuncu uzaktayken (Her şey kapalı, 0 performans harcaması)
        public void Sleep()
        {
            bool wasCurrent = _isCurrent;
            _isCurrent = false;

            if (dynamicContent != null)
                dynamicContent.SetActive(false);

            foreach (var trigger in triggers)
                trigger.Disable();
            
            if (useRoomCameraOverride && New_Scripts.Player.CameraController.Instance != null)
            {
                New_Scripts.Player.CameraController.Instance.UnregisterOverride(this);
            }

            if (wasCurrent)
            {
                OnRoomExited?.Invoke();
            }
        }
    }
}