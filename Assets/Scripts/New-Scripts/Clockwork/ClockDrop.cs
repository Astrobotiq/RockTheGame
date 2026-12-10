using New_Scripts.Audio;
using New_Scripts.Death;
using New_Scripts.LevelChange;
using New_Scripts.Platform;
using New_Scripts.Player;
using New_Scripts.Player.IFramePauseable;
using New_Scripts.Player.States;
using UnityEngine;

namespace New_Scripts.Clockwork
{
    /// <summary>
    /// Saati oyuncu odaya girince <c>dropDistance</c> kadar, <c>duration</c> saniyede sabit hızla aşağı indirir; dibe varınca
    /// durur ve tik dalgaları kesilir. Kanca node'una tutununca çalar (<see cref="Ring"/>, <see cref="ClockJuice"/> çağırır).
    /// Moving node gibi <see cref="PlatformController"/>'ı
    /// (stratejisiz) <see cref="PlatformController.MoveTo"/> ile sürer; böylece kanca anchor'ı saati izler ve bırakışta
    /// inişin hızı aktarılır. Süre yalnız kontrol oyuncudayken sayar; ölünce saat başa döner.
    /// </summary>
    [RequireComponent(typeof(PlatformController)), DefaultExecutionOrder(-100)]
    public class ClockDrop : MonoBehaviour, IResettable
    {
        [Tooltip("Başlangıçtan dibe kadar iniş süresi (saniye).")]
        [SerializeField, Min(0.1f)] private float duration = 10f;
        [Tooltip("Ne kadar aşağı ineceği (dünya birimi).")]
        [SerializeField, Min(0f)] private float dropDistance = 10f;
        [Tooltip("Node'a tutununca çalan ses.")]
        [SerializeField] private AudioCueSO ringCue;
        [SerializeField] private AudioCuePlayEventChannelSO sfxChannel;
        [SerializeField] private ClockPulseSettingsSO settings;
        [Tooltip("Çalarken bir an büyük sallanan sarkaç (boş bırakılabilir).")]
        [SerializeField] private ClockPendulum pendulum;
        [Tooltip("Çalarken dalga atan saat (boş bırakılabilir).")]
        [SerializeField] private ClockRangePulse pulse;
        [Tooltip("İnişi başlatan oda. Boşsa üst objedeki Room.")]
        [SerializeField] private Room room;

        private PlatformController _platform;
        private PlayerController _player;
        private Vector2 _start;
        private float _elapsed;

        /// <summary>Başlangıçtan dibe iniş süresi (saniye).</summary>
        public float Duration => duration;

        /// <summary>Toplam iniş mesafesi (dünya birimi).</summary>
        public float DropDistance => dropDistance;

        private ClockAcidSink _acidSink;
        private bool _acidSinkLooked;

        /// <summary>Saatin asite batışı (yoksa null); girişteki sekme ve boğuk çalma için.</summary>
        public ClockAcidSink AcidSink
        {
            get
            {
                if (!_acidSinkLooked || !Application.isPlaying)
                {
                    _acidSink = GetComponent<ClockAcidSink>();
                    _acidSinkLooked = true;
                }
                return _acidSink;
            }
        }

        /// <summary>İnişin başladığı yer: oyunda kaydedilen başlangıç, editörde objenin şimdiki konumu.</summary>
        public Vector2 StartPosition => Application.isPlaying ? _start : (Vector2)transform.position;

        /// <summary>Oyuncu odaya girdikten <paramref name="time"/> saniye sonra saatin kökünün olacağı yer.</summary>
        public Vector2 PositionAt(float time)
        {
            Vector2 start = StartPosition;
            float offset = ClockPulseMath.DropOffset(time, duration, dropDistance);
            ClockAcidSink sink = AcidSink;
            if (sink != null) offset -= sink.BounceAt(time, start, dropDistance, duration);   // asite girişte sekme
            return start + Vector2.down * offset;
        }

        private void Awake()
        {
            _platform = GetComponent<PlatformController>();
            _start = transform.position;
        }

        private void OnEnable() => Register();

        private void Start()
        {
            Register();   // LevelResetManager.Awake, OnEnable'dan sonra çalışmış olabilir.
            if (room == null) room = GetComponentInParent<Room>(true);
            _player = FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
            if (room == null || _player == null)
            {
                Debug.LogWarning("[ClockDrop] Oda ya da oyuncu bulunamadı, saat inmeyecek.", this);
                enabled = false;
            }
        }

        private void OnDisable()
        {
            if (LevelResetManager.Instance != null) LevelResetManager.Instance.Unregister(this);
            ResetToDefault();
        }

        private void FixedUpdate()
        {
            if (HitStopEvents.IsActive)
            {
                _platform.HoldForHitStop();
                return;
            }

            bool hasControl = room.IsCurrent && _player.gameObject.activeInHierarchy && !_player.IsPaused &&
                              !(_player.CurrentState is PlayerTransitionState);
            if (hasControl) _elapsed += Time.fixedDeltaTime;

            _platform.MoveTo(PositionAt(_elapsed));
            if (pulse != null) pulse.Silenced = _elapsed >= duration;
        }

        /// <summary>
        /// Çalar: çalma sesi + sarkaç sallanması + dalga. Asidi olan saatte ses kendi kaynağından çalar; node yüzeyin
        /// altındaysa ya da çalarken altına inerse boğuklaşır.
        /// </summary>
        public void Ring()
        {
            ClockAcidSink sink = AcidSink;
            bool played = sink != null && sink.PlayRing(ringCue);
            if (!played && ringCue != null && sfxChannel != null)
            {
                AudioCuePlayParams playParams = AudioCuePlayParams.Default;
                playParams.Position = transform.position;
                sfxChannel.RaisePlayEvent(ringCue, playParams);
            }
            if (pendulum != null && settings != null)
                pendulum.Swell(settings.ringSwingMultiplier, settings.ringSwingRise, settings.ringSwingDuration);
            if (pulse != null) pulse.Emit();
        }

        public void ResetToDefault()
        {
            _elapsed = 0f;
            if (pulse != null) pulse.Silenced = false;
            if (_platform != null) _platform.TeleportTo(_start);
        }

        private void Register()
        {
            if (LevelResetManager.Instance != null) LevelResetManager.Instance.Register(this);
        }
    }
}
