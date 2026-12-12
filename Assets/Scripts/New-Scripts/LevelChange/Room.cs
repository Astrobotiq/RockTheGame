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
        [SerializeField] private Checkpoint initialCheckpoint;
        [Tooltip("Yarış cezası ve sıralaması için \"önceki oda\". 0 = otomatik (roomId − 1 komşuysa o, değilse daha küçük en büyük komşu). Duvar paylaşan yan odalarda elle ver.")]
        [SerializeField] private int previousRoomId;
        
        [Header("Optimization Settings")]
        [Tooltip("Odanın içindeki platformlar, düşmanlar ve efektler bu objenin içinde olmalı.")]
        [SerializeField] private GameObject dynamicContent;
        
        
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
        /// <summary>Elle verilen "önceki oda"; 0 = otomatik.</summary>
        public int PreviousRoomId => previousRoomId;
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
        
        /// <summary>Komşu odalar; RoomManager oda sınırlarından hesaplar (docs/systems/room-transition.md).</summary>
        public List<Room> NeighborRooms => _neighborRooms;

        private List<Room> _neighborRooms = new List<Room>();

        /// <summary>Yarış kurallarının (ceza, sıralama) gördüğü komşu kimlikleri.</summary>
        public List<int> RaceNeighborIds()
        {
            var ids = new List<int>();
            foreach (var n in _neighborRooms)
                if (n != null) ids.Add(n.RoomId);
            return RoomGraph.ApplyPreviousRoom(roomId, ids, previousRoomId);
        }

        /// <summary>RoomManager grafikten hesaplanan komşuları yazar.</summary>
        internal void SetNeighbors(List<Room> neighbors) => _neighborRooms = neighbors;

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

        // 1. Durum: Oyuncu bu odanın içindeyken (Her şey aktif)
        public void SetAsCurrent()
        {
            _isCurrent = true;

            if (dynamicContent != null)
                dynamicContent.SetActive(true);

            if (useRoomCameraOverride && New_Scripts.Player.CameraController.Instance != null)
            {
                New_Scripts.Player.CameraController.Instance.RegisterOverride(this);
            }

            OnRoomEntered?.Invoke();
        }

        // 2. Durum: Oyuncu komşu odadayken (Ön yükleme: İçerik aktif)
        public void SetAsNeighbor()
        {
            bool wasCurrent = _isCurrent;
            _isCurrent = false;

            if (dynamicContent != null)
                dynamicContent.SetActive(true);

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