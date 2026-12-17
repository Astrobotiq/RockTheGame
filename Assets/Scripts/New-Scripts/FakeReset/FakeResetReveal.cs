using New_Scripts.LevelChange;
using UnityEngine;

namespace New_Scripts.FakeReset
{
    /// <summary>Şaka odasının kökünde durur: oyuncu odaya girince şakayı açığa çıkarır.</summary>
    [AddComponentMenu("RockTheGame/Fake Reset/Fake Reset Reveal")]
    [RequireComponent(typeof(Room))]
    public class FakeResetReveal : MonoBehaviour
    {
        [SerializeField] private FakeResetStateSO state;

        private Room _room;

        private void Awake() => _room = GetComponent<Room>();

        private void OnEnable() => _room.OnRoomEntered.AddListener(Reveal);

        private void OnDisable() => _room.OnRoomEntered.RemoveListener(Reveal);

        private void Reveal()
        {
            if (state != null) state.Reveal();
        }
    }
}
