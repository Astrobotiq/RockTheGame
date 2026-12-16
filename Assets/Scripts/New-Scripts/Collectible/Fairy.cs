using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using New_Scripts.Audio;
using New_Scripts.Death;
using UnityEngine;

namespace New_Scripts.Collectible
{
    /// <summary>
    /// Slingshot yenileyen peri (eski çileğin yerine). Aynı objedeki <see cref="Collectible"/> + <see cref="SlingshotRefillEffect"/>
    /// toplama, ses ve efekti yapar; bu bileşen hareketi, durumu ve yeniden doğma süresini yönetir.
    /// <para>
    /// Serbest peri (<c>startsInJar</c> false) <see cref="FairyState.Live"/> başlar, toplanınca <c>RespawnDelay</c> sonra canlanır.
    /// Kavanozdaki peri <see cref="FairyState.InJar"/> başlar; <see cref="FairyJar"/> kırılınca <see cref="Release"/> çağrılır:
    /// yerçekimiyle kırıldıysa hedefine uçup canlı kalır, dash ile kırıldıysa (hak zaten verildi) yukarı uçup kaybolur ve kavanoz
    /// sıfırlanana kadar dönmez.
    /// Collectible'ın kendi süreli doğması (<c>respawnsAfterDelay</c>) ve ölüm sıfırlaması (<c>resetOnDeath</c>) prefab'da kapalıdır:
    /// süreyi ve ölümü bu bileşen yönetir, canlandırmak için <see cref="Collectible.ForceReset"/> çağırır.
    /// </para>
    /// <para>
    /// Peri kavanozun çocuğu olabilir: kavanozdayken yerel konumunda durur (kavanozla düşer), bırakılınca dünya konumu her karede yazılır.
    /// </para>
    /// </summary>
    [RequireComponent(typeof(Collectible))]
    public class Fairy : MonoBehaviour
    {
        [Tooltip("Etrafında dönülecek ya da yanında süzülünecek hedef (genelde bir node). Boşsa peri olduğu yerde süzülür.")]
        [SerializeField] private Transform target;
        [SerializeField] private FairyMode mode = FairyMode.Orbit;
        [SerializeField] private FairySettingsSO settings;
        [Tooltip("Kavanozun içinde mi başlıyor? Öyleyse sıfırlamayı kavanoz yapar.")]
        [SerializeField] private bool startsInJar;

        [Header("Ses")]
        [SerializeField] private AudioCuePlayEventChannelSO sfxPlayChannel;
        [Tooltip("Toplanınca hak yenileme imzası + pop çalar; Collectible'ın kendi toplama sesi boş bırakılmalı (çift ses).")]
        [SerializeField] private FairyJarAudioSettingsSO audioSettings;
        [Tooltip("Toplanınca fairyCollect titreşimi.")]
        [SerializeField] private FairyVibrationSettingsSO vibrationSettings;

        private Collectible _collectible;
        private Collider2D _collider;
        private SpriteRenderer[] _renderers;
        private PlayerHealth _playerHealth;
        private CancellationTokenSource _respawnCts;

        private Vector3 _startLocalPosition;
        private Vector2 _anchorPoint;
        private float _motionTime;
        private Vector2 _flightFrom;
        private float _flightElapsed;
        private bool _leaving;
        private bool _unscaledFlight;
        private float _flightDurationOverride;

        // Canlı peri parıltısı (FJS4): bütün periler için ortak ses sınırı, peri başına tekrar etmeyen pentatonik yürüyüş.
        private static NoteGate s_twinkleGate;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => s_twinkleGate = null;

        private NoteSequencer _twinkleNotes;
        private float _twinkleIn;

        public FairyState State { get; private set; }
        public Transform Target => target;
        public FairySettingsSO SettingsAsset => Settings;
        /// <summary>Tutorial uçuşu oyun zamanından bağımsız (unscaled) ilerliyor: FairyJuice de aynı süreyi kullanır.</summary>
        public bool UsesUnscaledTime => State == FairyState.Flying && _unscaledFlight;

        // Görsel geri bildirim için bildirimler (FairyJuice dinler); kuralları etkilemez.
        /// <summary>Kavanozdan çıktı; parametre kullanılmış (dash) olup olmadığı.</summary>
        public event Action<bool> Released;
        /// <summary>Toplandı; parametre yeniden doğmaya kalan süre (sn).</summary>
        public event Action<float> RespawnScheduled;
        /// <summary>Süresi dolup yeniden toplanabilir oldu.</summary>
        public event Action Respawned;
        /// <summary>Ölüm ya da kavanoz sıfırlaması.</summary>
        public event Action WasReset;

        private void Awake()
        {
            _collectible = GetComponent<Collectible>();
            _collider = GetComponent<Collider2D>();
            GameObject visual = _collectible.VisualObject != null ? _collectible.VisualObject : gameObject;
            _renderers = visual.GetComponentsInChildren<SpriteRenderer>(true);
            _startLocalPosition = transform.localPosition;
            _anchorPoint = transform.position;
            State = startsInJar ? FairyState.InJar : FairyState.Live;
            _collectible.OnCollected += HandleCollected;
        }

        // Collectible kalıbı (Start/OnDestroy): oda uyurken de ölümde sıfırlanır.
        private void Start()
        {
            _playerHealth = FindFirstObjectByType<PlayerHealth>(FindObjectsInactive.Include);
            if (_playerHealth != null) _playerHealth.OnDeath += HandlePlayerDeath;
            ApplyColliderRule();
        }

        private void OnDestroy()
        {
            if (_playerHealth != null) _playerHealth.OnDeath -= HandlePlayerDeath;
            if (_collectible != null) _collectible.OnCollected -= HandleCollected;
            CancelRespawn();
        }

        private void Update()
        {
            ApplyColliderRule();
            if (State == FairyState.InJar) return;

            if (State == FairyState.Hidden) return;

            float dt = UsesUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            _motionTime += dt;
            Vector2 rest = RestPosition(_motionTime);

            if (State == FairyState.Flying)
            {
                _flightElapsed += dt;
                float duration = _flightDurationOverride > 0f ? _flightDurationOverride : Settings.FlightDuration;
                float t = duration > 0f ? _flightElapsed / duration : 1f;
                Vector2 to = _leaving ? _flightFrom + Vector2.up * Settings.FlyAwayDistance : rest;
                transform.position = FairyMotionMath.FlyArc(_flightFrom, to, Settings.FlightArcHeight, t);
                if (_leaving) SetAlpha(1f - Mathf.Clamp01(t));
                if (t >= 1f) Arrive();
                return;
            }

            if (State == FairyState.Gone) return;
            transform.position = rest;
            TickTwinkle(dt);
        }

        // Ölçekli zamanla: tutorial'ın zaman donmasında susar. Yalnızca toplanabilir ve ekranda görünen peri parıldar.
        private void TickTwinkle(float dt)
        {
            if (audioSettings == null || audioSettings.fairyTwinkleCue == null || _collectible.IsCollected) return;
            _twinkleIn -= dt;
            if (_twinkleIn > 0f) return;
            Vector2 range = audioSettings.twinkleInterval;
            _twinkleIn = UnityEngine.Random.Range(Mathf.Min(range.x, range.y), Mathf.Max(range.x, range.y));
            if (!IsVisible()) return;

            int[] semis = audioSettings.twinkleSemitones;
            if (semis == null || semis.Length == 0) return;
            if (s_twinkleGate == null) s_twinkleGate = new NoteGate(0f, 0.2f, audioSettings.twinkleMaxVoices, 0.8f);
            if (!s_twinkleGate.TryAcquire(Time.time, out _)) return;
            if (_twinkleNotes == null) _twinkleNotes = new NoteSequencer(semis.Length, 1, () => UnityEngine.Random.value);
            int degree = Mathf.Clamp(_twinkleNotes.Next(chained: false).Degree, 0, semis.Length - 1);
            FairyJarAudio.Play(sfxPlayChannel, audioSettings.fairyTwinkleCue, transform.position, spatial: true, 1f,
                NoteMath.PitchRatio(semis[degree]));
        }

        private bool IsVisible()
        {
            foreach (SpriteRenderer r in _renderers)
                if (r != null && r.isVisible) return true;
            return false;
        }

        /// <summary>
        /// Kavanoz kırılınca çağrılır. <paramref name="spent"/> true (dash ile kırıldı, hak verildi) ise peri hedefe gitmez:
        /// toplanamaz hâlde <c>FlyAwayDistance</c> yukarı uçar, solar ve <see cref="FairyState.Gone"/> olur; kendiliğinden dönmez,
        /// yalnızca <see cref="ResetToJar"/> geri getirir. False ise hedefine uçar, vardığında canlı ve toplanabilir olur.
        /// </summary>
        public void Release(Transform newTarget, bool spent)
        {
            if (State != FairyState.InJar) return;

            target = newTarget;
            _anchorPoint = transform.position;
            _flightFrom = transform.position;
            _flightElapsed = 0f;
            _motionTime = 0f;
            _leaving = spent;
            State = FairyState.Flying;
            if (audioSettings != null)
            {
                if (spent)
                    FairyJarAudio.Play(sfxPlayChannel, audioSettings.fairyFlyAwayCue, transform.position, spatial: false,
                        audioSettings.fairyFlyAwayVolume);
                else FairyJarAudio.Play(sfxPlayChannel, audioSettings.fairyFreedCue, transform.position, spatial: true);
            }
            SetAlpha(1f);
            ApplyColliderRule();
            Released?.Invoke(spent);
        }

        /// <summary>Kavanoz sıfırlanınca çağrılır: bekleyen görev iptal, başlangıç konumu, kavanozda, toplanamaz.</summary>
        public void ResetToJar()
        {
            CancelRespawn();
            _collectible.ForceReset();
            transform.localPosition = _startLocalPosition;
            _leaving = false;
            State = FairyState.InJar;
            SetAlpha(1f);
            ApplyColliderRule();
            WasReset?.Invoke();
        }

        /// <summary>
        /// Tutorial gizler (oda 10 kelebeği): görünmez, toplanamaz, hareketsiz. Bekleyen yeniden doğma iptal, toplanma sıfırlanır.
        /// <see cref="ArriveFrom"/> geri getirir. Ölümde <see cref="HandlePlayerDeath"/> gizli periye dokunmaz.
        /// </summary>
        public void Hide()
        {
            CancelRespawn();
            _collectible.ForceReset();
            _leaving = false;
            _unscaledFlight = false;
            State = FairyState.Hidden;
            SetVisualActive(false);
            ApplyColliderRule();
            WasReset?.Invoke();
        }

        /// <summary>
        /// Gizli (ya da uçuştaki) periyi <paramref name="from"/>'dan <paramref name="to"/>'ya <paramref name="duration"/> saniyede
        /// kavisle uçurur ve orada süzülen canlı peri yapar. Mevcut uçuş yolunu ve yıldız izini kullanır, ama zaman
        /// <c>timeScale</c>'den bağımsızdır (tutorial zamanı durdurmuşken de gelir). Varınca toplanabilir.
        /// </summary>
        public void ArriveFrom(Vector2 from, Vector2 to, float duration)
        {
            CancelRespawn();
            _collectible.ForceReset();
            target = null;
            _anchorPoint = to;
            _flightFrom = from;
            _flightElapsed = 0f;
            _motionTime = 0f;
            _flightDurationOverride = Mathf.Max(0.05f, duration);
            _unscaledFlight = true;
            _leaving = false;
            State = FairyState.Flying;
            transform.position = from;
            SetVisualActive(true);
            SetAlpha(1f);
            ApplyColliderRule();
            Released?.Invoke(false);
        }

        private void SetVisualActive(bool active)
        {
            GameObject visual = _collectible.VisualObject;
            if (visual != null && visual != gameObject) visual.SetActive(active);
            else foreach (SpriteRenderer r in _renderers) if (r != null) r.enabled = active;
        }

        private void Arrive()
        {
            if (_leaving)
            {
                State = FairyState.Gone;
                GameObject visual = _collectible.VisualObject;
                if (visual != null && visual != gameObject) visual.SetActive(false);
            }
            else
            {
                _unscaledFlight = false;
                _flightDurationOverride = 0f;
                State = FairyState.Live;
                if (audioSettings != null)
                    FairyJarAudio.Play(sfxPlayChannel, audioSettings.fairyArriveCue, transform.position, spatial: true);
            }
            ApplyColliderRule();
        }

        private void HandleCollected(Collectible _)
        {
            if (audioSettings != null)
            {
                FairyJarAudio.Play(sfxPlayChannel, audioSettings.slingshotRefillCue, transform.position, spatial: false);
                FairyJarAudio.Play(sfxPlayChannel, audioSettings.fairyCollectPopCue, transform.position, spatial: false);
            }
            if (vibrationSettings != null) FairyVibrationSettingsSO.Play(vibrationSettings.fairyCollect);
            float wait = FairyMotionMath.RespawnWait(Settings.RespawnDelay, 0f);
            StartRespawn(wait);
            RespawnScheduled?.Invoke(wait);
        }

        private void HandlePlayerDeath()
        {
            if (startsInJar) return; // Kavanozdaki periyi kavanoz sıfırlar.
            if (State == FairyState.Hidden) return; // Tutorial gizlemiş: görünmesi onun kararı.
            CancelRespawn();
            _collectible.ForceReset();
            State = FairyState.Live;
            SetAlpha(1f);
            ApplyColliderRule();
            WasReset?.Invoke();
        }

        private void StartRespawn(float seconds)
        {
            CancelRespawn();
            _respawnCts = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
            RespawnAsync(seconds, _respawnCts.Token).Forget();
        }

        private async UniTaskVoid RespawnAsync(float seconds, CancellationToken token)
        {
            try
            {
                await UniTask.Delay(TimeSpan.FromSeconds(seconds), cancellationToken: token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            _respawnCts?.Dispose();
            _respawnCts = null;
            _collectible.ForceReset();
            SetAlpha(1f);
            ApplyColliderRule();
            Respawned?.Invoke();
            if (audioSettings != null && isActiveAndEnabled)
                FairyJarAudio.Play(sfxPlayChannel, audioSettings.fairyRespawnCue, transform.position, spatial: true);
        }

        private void CancelRespawn()
        {
            if (_respawnCts == null) return;
            _respawnCts.Cancel();
            _respawnCts.Dispose();
            _respawnCts = null;
        }

        /// <summary>
        /// Yalnızca canlı peri toplanabilir. Collectible ölümde ya da ForceReset'te collider'ı açabilir; her karede düzeltilir.
        /// Canlı ama toplanmış peride collider'ı Collectible kapalı tutar, ona dokunulmaz.
        /// </summary>
        private void ApplyColliderRule()
        {
            if (_collider == null) return;
            if (State != FairyState.Live) _collider.enabled = false;
            else if (!_collectible.IsCollected) _collider.enabled = true;
        }

        private Vector2 RestPosition(float time)
        {
            Vector2 center = target != null ? (Vector2)target.position : _anchorPoint;
            // Hedef yoksa yörünge anlamsız: olduğu yerde süzülür.
            if (mode == FairyMode.Orbit && target != null)
                return FairyMotionMath.OrbitPosition(center, Settings.OrbitRadius, Settings.OrbitSpeedDeg, time);
            return FairyMotionMath.HoverPosition(center, Settings.HoverAmplitude, Settings.HoverFrequency, time);
        }

        private void SetAlpha(float alpha)
        {
            foreach (SpriteRenderer r in _renderers)
            {
                if (r == null) continue;
                Color c = r.color;
                c.a = alpha;
                r.color = c;
            }
        }

        private FairySettingsSO Settings
        {
            get
            {
                if (settings == null) settings = ScriptableObject.CreateInstance<FairySettingsSO>();
                return settings;
            }
        }
    }
}
