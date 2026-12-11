using New_Scripts.Audio;
using New_Scripts.Clockwork;
using New_Scripts.Player;
using New_Scripts.Player.States;
using New_Scripts.UI.Theme;
using TMPro;
using UnityEngine;

namespace New_Scripts.LevelDesign
{
    /// <summary>
    /// Sallanma vites kolu (docs/sallanma-vitesi-plani.md SV2). Dört çentikli dikey ray, üzerinde katı küçük bir tutamak.
    /// Oyuncu tutamağa üstten aşağı dash atarsa tutamak bir çentik iner (vites −1), alttan yukarı dash atarsa çıkar (+1).
    /// Dash'siz temas ve yatay dash değiştirmez; üstüne inmek tutamağı yalnızca hafifçe çökertir. Karar <see cref="SwingGearDashRule"/>'da.
    /// Tutamağın gövdesi (katı) çentiğe sönümlü yayla oturur, görsel çökme/sekme ayrı yaydadır (gövde oyuncuya doğru aşmaz).
    /// Görünüş bir metronom (SV5): tepedeki sarkaç seçili vitesin temposunda sallanır.
    /// </summary>
    public sealed class SwingGearLever : MonoBehaviour
    {
        private const float TouchDistance = 0.12f;
        private const float PlayerSearchInterval = 0.5f;

        [Header("Parçalar")]
        [SerializeField] private Transform handleBody;
        [SerializeField] private BoxCollider2D handleCollider;
        [SerializeField] private Transform handleVisual;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text[] notchLabels = new TMP_Text[SwingGear.MaxLevel];

        [Header("Metronom")]
        [Tooltip("Pivotu z ekseninde döner; çubuk ve ağırlık çocuklarıdır.")]
        [SerializeField] private Transform pendulum;
        [Tooltip("Seçili rakamın arkasındaki mürekkep kutu; tutamakla birlikte kayar.")]
        [SerializeField] private Transform selector;
        [Tooltip("Tutamağın üstündeki aşağı ok: üstten dash ile vites inebiliyorsa görünür.")]
        [SerializeField] private GameObject downArrow;
        [Tooltip("Tutamağın altındaki yukarı ok: alttan dash ile vites çıkabiliyorsa görünür.")]
        [SerializeField] private GameObject upArrow;
        [SerializeField] private float swingAngle = 35.5f;
        [Tooltip("Vites 4'te sarkacın tam salınım süresi (sn). Diğer vitesler √k ile yavaşlar.")]
        [SerializeField] private float basePeriod = 1.24f;

        [Header("Tik")]
        [SerializeField] private AudioCueSO tickCue;
        [SerializeField] private AudioCuePlayEventChannelSO sfxChannel;
        [Tooltip("Sol uçtaki 'tak' perdesi.")]
        [SerializeField] private float takPitch = 0.85f;
        [Tooltip("Oyuncu kola bu kadar yakınken tik tam ses.")]
        [SerializeField] private float tickFullDistance = 6f;
        [Tooltip("Bu uzaklıktan sonra tik hiç çalmaz (yan odalar uyanık kalır).")]
        [SerializeField] private float tickSilentDistance = 20f;

        [Header("Ray")]
        [Tooltip("Vites 1'in çentik merkezinin yerel y'si.")]
        [SerializeField] private float firstNotchY = 2.8f;
        [SerializeField] private float notchSpacing = 1.3f;

        [Header("His")]
        [SerializeField] private Color selectedColor = new Color32(0xFC, 0xAE, 0x04, 255);
        [SerializeField] private Color idleColor = new Color32(0x4E, 0x4A, 0x4E, 255);
        [SerializeField] private float dipDepth = 0.14f;

        private readonly UiSpring _pos = new UiSpring(160f, 30f);          // ~kritik sönüm: gövde oyuncuya doğru aşmaz
        private readonly UiSpring _dip = new UiSpring(420f, 14f);          // görsel çökme/sekme
        private UiSpring[] _labelScale;
        private PlayerController _player;
        private float _nextSearch;
        private bool _wasTouching;
        private IPlayerState _handledDash;
        private float _period;
        private float _phase;

        public float NotchY(int level) => firstNotchY + (Mathf.Clamp(level, 1, SwingGear.MaxLevel) - 1) * notchSpacing;

        private void OnEnable()
        {
            _labelScale = new UiSpring[SwingGear.MaxLevel];
            for (int i = 0; i < _labelScale.Length; i++) _labelScale[i] = new UiSpring(240f, 16f);
            SwingGear.Changed += OnGearChanged;
            _period = SwingMath.GearPeriod(basePeriod, SwingGear.Scale);
            ApplyLevel(SwingGear.Level, snap: true);
        }

        private void OnDisable() => SwingGear.Changed -= OnGearChanged;

        private void OnGearChanged(int level)
        {
            ApplyLevel(level, snap: false);
            SwingGearCornerLabel.Ensure();
        }

        private void ApplyLevel(int level, bool snap)
        {
            _pos.Target = NotchY(level);
            if (snap) { _pos.Value = _pos.Target; _pos.Velocity = 0f; }
            for (int i = 0; i < _labelScale.Length; i++)
            {
                _labelScale[i].Target = i + 1 == level ? 1.5f : 1f;
                if (snap) { _labelScale[i].Value = _labelScale[i].Target; _labelScale[i].Velocity = 0f; }
            }
            if (titleLabel != null) titleLabel.text = $"Sallanma vitesi {level} / {SwingGear.MaxLevel}";
            for (int i = 0; i < notchLabels.Length; i++)
                if (notchLabels[i] != null) notchLabels[i].color = i + 1 == level ? selectedColor : idleColor;
            if (downArrow != null) downArrow.SetActive(level > SwingGear.MinLevel);
            if (upArrow != null) upArrow.SetActive(level < SwingGear.MaxLevel);
            Place();
        }

        private void FixedUpdate()
        {
            if (_player == null)
            {
                if (Time.unscaledTime < _nextSearch) return;
                _nextSearch = Time.unscaledTime + PlayerSearchInterval;
                _player = FindFirstObjectByType<PlayerController>();
                if (_player == null) return;
            }

            var playerCollider = _player.PlayerCollider;
            if (playerCollider == null || handleCollider == null) return;
            ColliderDistance2D d = playerCollider.Distance(handleCollider);
            bool touching = d.isOverlapped || d.distance <= TouchDistance;

            Vector2 center = handleCollider.bounds.center;
            float handleHalf = handleCollider.bounds.extents.y;
            float playerHalf = playerCollider.bounds.extents.y;
            int gravity = _player.GravitySign;

            if (_player.CurrentState is DashState dash)
            {
                if (touching && dash.Elapsed > 0f && !ReferenceEquals(_handledDash, dash))
                {
                    int shift = SwingGearDashRule.Decide(dash.Direction, _player.PlayerRigidbody.position, playerHalf,
                        center, handleHalf, gravity);
                    if (shift != 0)
                    {
                        _handledDash = dash;
                        if (SwingGear.Shift(shift)) Feedback(); // Changed olayı yayı ve yazıları günceller
                        else _dip.Kick(-shift * 2.5f);           // sınırda: tutamak kısaca sarsılır
                    }
                }
            }
            else if (touching && !_wasTouching)
            {
                float rel = (_player.PlayerRigidbody.position.y - center.y) * gravity;
                if (rel - playerHalf > handleHalf - SwingGearDashRule.Tolerance) _dip.Value = -dipDepth;
            }
            _wasTouching = touching;
        }

        private void Feedback()
        {
            if (_player != null && _player.VibrationSettings != null && HapticManager.Instance != null)
                HapticManager.Instance.Vibrate(_player.VibrationSettings.SwingGearShift);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _pos.Step(dt);
            _dip.Step(dt);
            for (int i = 0; i < _labelScale.Length; i++)
            {
                _labelScale[i].Step(dt);
                if (notchLabels[i] != null) notchLabels[i].transform.localScale = Vector3.one * _labelScale[i].Value;
            }
            Swing(Time.deltaTime); // oyun zamanı: sarkaç oyuncunun sallanması gibi yavaşlar/durur
            Place();
        }

        private void Swing(float dt)
        {
            if (pendulum == null) return;
            float target = SwingMath.GearPeriod(basePeriod, SwingGear.Scale);
            _period = Mathf.Lerp(_period, target, 1f - Mathf.Exp(-8f * dt));
            float previous = Mathf.Cos(_phase);
            _phase = Mathf.Repeat(_phase + dt * 2f * Mathf.PI / _period, 2f * Mathf.PI);
            pendulum.localRotation = Quaternion.Euler(0f, 0f, swingAngle * Mathf.Sin(_phase));
            // cos işaret değiştirdi = sarkaç bir uca vardı; sin > 0 sol uç (z ekseninde artı açı).
            if (previous * Mathf.Cos(_phase) < 0f) Tick(Mathf.Sin(_phase) > 0f ? takPitch : 1f);
        }

        private void Tick(float pitch)
        {
            if (_player == null || tickCue == null || sfxChannel == null) return;
            float distance = Vector2.Distance(_player.transform.position, pendulum.position);
            float level = ClockPulseMath.TickVolume(distance, tickFullDistance, tickSilentDistance);
            if (level <= 0f) return;

            AudioCuePlayParams playParams = AudioCuePlayParams.Default;
            playParams.Position = pendulum.position;
            playParams.VolumeMultiplier = level;
            playParams.PitchMultiplier = pitch;
            sfxChannel.RaisePlayEvent(tickCue, playParams);
        }

        private void Place()
        {
            if (handleBody != null)
            {
                Vector3 p = handleBody.localPosition;
                p.y = _pos.Value;
                handleBody.localPosition = p;
            }
            if (selector != null)
            {
                Vector3 s = selector.localPosition;
                s.y = _pos.Value;
                selector.localPosition = s;
            }
            if (handleVisual != null)
            {
                Vector3 v = handleVisual.localPosition;
                v.y = _dip.Value;
                handleVisual.localPosition = v;
            }
        }
    }
}
