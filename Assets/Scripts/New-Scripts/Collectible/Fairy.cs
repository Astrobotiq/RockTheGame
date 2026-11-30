using System;
using System.Threading;
using Cysharp.Threading.Tasks;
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

        public FairyState State { get; private set; }
        public Transform Target => target;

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

            float dt = Time.deltaTime;
            _motionTime += dt;
            Vector2 rest = RestPosition(_motionTime);

            if (State == FairyState.Flying)
            {
                _flightElapsed += dt;
                float duration = Settings.FlightDuration;
                float t = duration > 0f ? _flightElapsed / duration : 1f;
                Vector2 to = _leaving ? _flightFrom + Vector2.up * Settings.FlyAwayDistance : rest;
                transform.position = FairyMotionMath.FlyArc(_flightFrom, to, Settings.FlightArcHeight, t);
                if (_leaving) SetAlpha(1f - Mathf.Clamp01(t));
                if (t >= 1f) Arrive();
                return;
            }

            if (State == FairyState.Gone) return;
            transform.position = rest;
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
            SetAlpha(1f);
            ApplyColliderRule();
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
        }

        private void Arrive()
        {
            if (_leaving)
            {
                State = FairyState.Gone;
                GameObject visual = _collectible.VisualObject;
                if (visual != null && visual != gameObject) visual.SetActive(false);
            }
            else State = FairyState.Live;
            ApplyColliderRule();
        }

        private void HandleCollected(Collectible _) => StartRespawn(FairyMotionMath.RespawnWait(Settings.RespawnDelay, 0f));

        private void HandlePlayerDeath()
        {
            if (startsInJar) return; // Kavanozdaki periyi kavanoz sıfırlar.
            CancelRespawn();
            _collectible.ForceReset();
            State = FairyState.Live;
            SetAlpha(1f);
            ApplyColliderRule();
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
