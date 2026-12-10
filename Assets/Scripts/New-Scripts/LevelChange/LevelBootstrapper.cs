using New_Scripts.Death;
using UnityEngine;

namespace New_Scripts.LevelChange
{
    /// <summary>
    /// Sadece oyun başladığında seviyenin kurulumunu yapmakla görevlidir (SRP).
    /// Sistemleri birbirine bağlar ve ilk durumu belirler.
    /// </summary>
    public class LevelBootstrapper : MonoBehaviour
    {
        [Header("Starting Parameters")]
        [SerializeField] private Room startingRoom;

        [Header("System References")]
        [SerializeField] private RoomManager roomManager;
        [SerializeField] private RespawnManager respawnManager;
        [SerializeField] private Transform playerTransform;
        
        [Tooltip("CameraController objesini buraya sürükleyin")]
        [SerializeField] private MonoBehaviour cameraHandlerComponent;
        private ICameraTransitionHandler cameraHandler;

        private void Awake()
        {
            if (cameraHandlerComponent != null)
                cameraHandler = cameraHandlerComponent as ICameraTransitionHandler;
        }

        private void Start()
        {
            SetupLevel();
        }

        /// <summary>
        /// Editördeki Seviye Başlatıcı penceresinin seçtiği oda kimliği (SessionState, sahne kaydedilmez).
        /// Play'e bir kez uygulanır, sonra silinir.
        /// </summary>
        public const string EditorStartRoomKey = "RockTheGame.LevelLauncher.StartRoomId";

        private void SetupLevel()
        {
#if UNITY_EDITOR
            int overrideId = UnityEditor.SessionState.GetInt(EditorStartRoomKey, int.MinValue);
            if (overrideId != int.MinValue)
            {
                UnityEditor.SessionState.EraseInt(EditorStartRoomKey);
                Room overrideRoom = roomManager.FindRoomById(overrideId);
                if (overrideRoom != null) startingRoom = overrideRoom;
                else Debug.LogWarning($"Bootstrapper: {overrideId} kimlikli oda RoomManager listesinde yok, varsayılan oda kullanılıyor.");
            }
#endif
            if (startingRoom == null)
            {
                Debug.LogError("Bootstrapper: Starting Room atanmamış!");
                return;
            }

            // 1. Odaları Güvenli Duruma Getir
            roomManager.InitializeRooms();

            // 2. Oyuncu Pozisyonu ve Checkpoint Kurulumu
            Vector2 spawnPos = startingRoom.transform.position;
            if (startingRoom.InitialCheckpoint != null)
            {
                spawnPos = startingRoom.InitialCheckpoint.transform.position;
                respawnManager.OverrideInitialSpawnPoint(startingRoom.InitialCheckpoint.transform);
            }
            playerTransform.position = spawnPos;

            // 3. Kamerayı Kur
            if (cameraHandler != null)
            {
                cameraHandler.SnapToRoomBounds(startingRoom.RoomBounds, spawnPos, startingRoom.OverrideCameraSize, startingRoom.OverrideDynamicZoom);
            }

            // 4. Sistemi Başlat
            roomManager.TransitionToRoom(startingRoom);
            
            Debug.Log($"Seviye {startingRoom.RoomId} referans alınarak başarıyla kuruldu.");
        }
    }
}