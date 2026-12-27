using New_Scripts.Death;
using New_Scripts.LevelChange;
using New_Scripts.Player;
using New_Scripts.Player.States;
using UnityEngine;

namespace New_Scripts.Clockwork
{
    /// <summary>
    /// Odanın süre sınırı: oyuncu odaya girince güneş doğar; batana kadar odadan çıkamazsa ölür.
    /// Ölüm sıfırlaması iris kapalıyken (IResettable), süre ise kontrol oyuncuya geçince başlar.
    /// </summary>
    [RequireComponent(typeof(ClockworkMachine))]
    public class RoomSunTimer : MonoBehaviour, IResettable
    {
        [Tooltip("Doğuştan batışa süre (saniye). Yalnız kontrol oyuncudayken sayar.")]
        [SerializeField, Min(1f)] private float daySeconds = 30f;
        [Tooltip("Süresi tutulan oda. Boşsa üst objedeki Room, o da yoksa sınırı bu objeyi içeren oda.")]
        [SerializeField] private Room room;

        private readonly SunClock _clock = new SunClock();
        private ClockworkMachine _machine;
        private PlayerController _player;
        private PlayerHealth _health;

        /// <summary>Süresi tutulan oda; bulunamadıysa ya da bileşen kapalıysa null.</summary>
        public Room Room => enabled ? room : null;

        private void Awake() => _machine = GetComponent<ClockworkMachine>();

        private void OnEnable() => Register();

        private void Start()
        {
            // LevelResetManager.Awake, OnEnable'dan sonra çalışmış olabilir.
            Register();

            if (room == null) room = FindRoom();
            _player = FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
            if (_player != null) _health = _player.GetComponent<PlayerHealth>();

            if (room == null || _health == null)
            {
                Debug.LogWarning("[RoomSunTimer] Oda ya da oyuncu bulunamadı, güneş saati kapalı.", this);
                enabled = false;
            }
        }

        private void OnDisable()
        {
            if (LevelResetManager.Instance != null) LevelResetManager.Instance.Unregister(this);
            ResetToDefault();
        }

        private void Update()
        {
            // Ölüm, respawn, oda geçişi, hitstop ve balon cezasında güneş bekler.
            bool hasControl = _player.gameObject.activeInHierarchy && !_player.IsPaused &&
                              !(_player.CurrentState is PlayerTransitionState);

            bool sunSet = _clock.Tick(room.IsCurrent, hasControl, Time.deltaTime, daySeconds);
            _machine.SetSunProgress(_clock.Progress(daySeconds));
            if (sunSet)
            {
                _health.NoteCause(PlayerHealth.CauseSun);
                _health.Kill();
            }
        }

        public void ResetToDefault()
        {
            _clock.Reset();
            if (_machine != null) _machine.SetSunProgress(0f);
        }

        private void Register()
        {
            if (LevelResetManager.Instance != null) LevelResetManager.Instance.Register(this);
        }

        private Room FindRoom()
        {
            Room parent = GetComponentInParent<Room>(true);
            if (parent != null) return parent;

            foreach (Room candidate in FindObjectsByType<Room>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (candidate.RoomBounds != null && candidate.RoomBounds.OverlapPoint(transform.position))
                    return candidate;
            return null;
        }
    }
}
