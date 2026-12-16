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

#if UNITY_EDITOR
        /// <summary>"Buradan oyna"nın seçtiği dünya noktası (SessionState); Play'e bir kez uygulanır, sonra silinir.</summary>
        public const string EditorStartPosKey = "RockTheGame.LevelLauncher.StartPos";
#endif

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

            // Nokta verildiyse oda kimliğinin yerine noktayı içeren oda geçer.
            Vector2? editorStart = TakeEditorStartPos();
            if (editorStart.HasValue)
            {
                int? id = RoomGraph.FindContaining(roomManager.Shapes, editorStart.Value);
                if (id.HasValue) startingRoom = roomManager.GetRoom(id.Value);
                else
                {
                    Debug.LogWarning($"Bootstrapper: {editorStart.Value} hiçbir odanın içinde değil, varsayılan başlangıç kullanılıyor.");
                    editorStart = null;
                }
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
#if UNITY_EDITOR
            if (editorStart.HasValue)
            {
                spawnPos = editorStart.Value;
                // Ölünce aynı noktaya dönülsün; yeni bir checkpoint'e dokununca normal kural sürer.
                var spawnPoint = new GameObject("EditorSpawnPoint") { hideFlags = HideFlags.HideInHierarchy };
                spawnPoint.transform.position = spawnPos;
                respawnManager.OverrideInitialSpawnPoint(spawnPoint.transform);
            }
#endif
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

#if UNITY_EDITOR
        private static Vector2? TakeEditorStartPos()
        {
            var none = new Vector3(0f, 0f, float.MinValue);
            Vector3 value = UnityEditor.SessionState.GetVector3(EditorStartPosKey, none);
            if (value.z == none.z) return null;
            UnityEditor.SessionState.EraseVector3(EditorStartPosKey);
            return value;
        }
#endif
    }
}