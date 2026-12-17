using New_Scripts.Death;
using New_Scripts.LevelChange;
using UnityEngine;

namespace New_Scripts.FakeReset
{
    /// <summary>
    /// Sayaç odasının kökünde durur. Oyuncu bu odadayken her ölümü sayar; sayı 0'a inince respawn noktasını
    /// sahte odanın noktasına çevirir (<see cref="TransformEventChannelSO"/>). Respawn dizisi noktayı iris
    /// kapandıktan sonra okur (<see cref="RespawnManager"/>), yani yeni bir respawn yolu gerekmez.
    /// </summary>
    [AddComponentMenu("RockTheGame/Fake Reset/Fake Reset Controller")]
    public class FakeResetController : MonoBehaviour
    {
        [SerializeField] private FakeResetStateSO state;
        [Tooltip("RespawnManager'ın dinlediği kayıt noktası kanalı (CheckpointEvent).")]
        [SerializeField] private TransformEventChannelSO checkpointChannel;
        [Tooltip("Ölümler yalnız bu oda şu anki odayken sayılır. Boşsa aynı objedeki Room.")]
        [SerializeField] private Room countingRoom;

        private PlayerHealth _player;

        private void Awake()
        {
            if (countingRoom == null) countingRoom = GetComponent<Room>();
        }

        private void OnEnable() => Subscribe();

        private void Start() => Subscribe();

        private void OnDisable()
        {
            if (_player != null) _player.OnDeath -= HandleDeath;
            _player = null;
        }

        private void Subscribe()
        {
            if (_player != null) return;
            _player = FindFirstObjectByType<PlayerHealth>(FindObjectsInactive.Include);
            if (_player != null) _player.OnDeath += HandleDeath;
        }

        private void HandleDeath()
        {
            if (state == null) return;
            // OnDeath, oyuncunun öldüğü an çalışır: oda hâlâ şu anki odadır.
            if (countingRoom != null && !countingRoom.IsCurrent) return;
            if (!state.NotifyDeath()) return;

            Transform spawn = FakeResetSpawn.Current;
            if (spawn == null)
            {
                Debug.LogWarning("[FakeReset] Sahte oda doğma noktası yok (FakeResetSpawn kayıtlı değil); normal respawn.", this);
                return;
            }
            if (checkpointChannel != null) checkpointChannel.RaiseEvent(spawn);
        }
    }
}
