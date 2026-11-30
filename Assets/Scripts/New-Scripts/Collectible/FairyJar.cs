using System;
using New_Scripts.Audio;
using New_Scripts.Death;
using New_Scripts.Gravity;
using New_Scripts.Platform;
using New_Scripts.Player;
using New_Scripts.Player.IFramePauseable;
using New_Scripts.Player.States;
using UnityEngine;

namespace New_Scripts.Collectible
{
    /// <summary>Kavanozun durumu.</summary>
    public enum FairyJarState
    {
        Hanging,
        Falling,
        Broken
    }

    /// <summary>
    /// Zincirle asılı cam kavanoz; içinde bir <see cref="Fairy"/> durur (docs/superpowers/specs/2026-11-29-fairy-jar-design.md).
    /// <list type="bullet">
    /// <item>Katıdır: dash'siz çarpan oyuncuyu kinematik çözücü durdurur, kırılmaz.</item>
    /// <item>Dash ile kırılır: slingshot hakkı hemen yenilenir, peri kullanılmış hâlde hedefine uçar. Tarama oyuncunun
    /// <see cref="PlayerController.BeforeMove"/> olayında, hız belli olduktan ve hareket çözülmeden hemen önce yapılır; collider
    /// çarpışmadan önce kapandığı için dash kesilmez, yavaşlamaz.</item>
    /// <item>Bölge node ile çevrilince (<see cref="GravityZone.Flipped"/>) zincir kopar, kavanoz yeni yönde kinematik düşer ve
    /// değdiği ilk yüzeyde kırılır. Hak yenilenmez, peri canlı uçar. Düşerken trigger'dır: oyuncuyu itmez, öldürmez.</item>
    /// <item>Ölümde (<see cref="PlayerHealth.OnDeath"/>, uyuyan oda dahil) ve multiplayer cezasında (<c>RoomStateReset</c>) asılı
    /// hâline döner.</item>
    /// </list>
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class FairyJar : MonoBehaviour
    {
        [Header("Peri")]
        [SerializeField] private Fairy fairy;
        [Tooltip("Kırılınca perinin uçacağı hedef (genelde bir node). Boşsa peri kavanozun durduğu yerde süzülür.")]
        [SerializeField] private Transform fairyTarget;
        [SerializeField] private FairySettingsSO settings;

        [Header("Yerçekimi")]
        [Tooltip("Boşsa Start'ta kavanozun konumunu içeren bölge aranır. Bölge yoksa kavanoz yerçekimine tepki vermez.")]
        [SerializeField] private GravityZone zone;
        [Tooltip("Düşen kavanozun kırıldığı yüzeyler: oyuncunun katı zemin maskesi (KinematicPhysicsHandler.groundLayerMask).")]
        [SerializeField] private LayerMask surfaceMask;
        [Tooltip("Tek yönlü platformlar: yalnızca üstlerine düşülünce sayılır.")]
        [SerializeField] private LayerMask oneWayMask;
        [Tooltip("Yön boyunca hiçbir şeye çarpmazsa bu kadar yol alınca havada kırılır (birim).")]
        [SerializeField, Min(0f)] private float maxFallDistance = 20f;

        [Header("Görsel")]
        [SerializeField] private GameObject intactVisual;
        [SerializeField] private GameObject brokenVisual;
        [SerializeField] private GameObject chainVisual;

        [Header("Geri bildirim")]
        [SerializeField] private AudioCuePlayEventChannelSO sfxPlayChannel;
        [SerializeField] private AudioCueSO breakCue;
        [SerializeField] private PlatformVibrationSettingsSO vibrationSettings;

        private const float DashSkinWidth = 0.02f;

        private BoxCollider2D _box;
        private PlayerController _player;
        private PlayerHealth _playerHealth;
        private Vector3 _startPosition;
        private Vector2 _fallDirection;
        private float _fallSpeed;
        private float _fallTravelled;
        private bool _hitStopPending;
        private readonly RaycastHit2D[] _hits = new RaycastHit2D[8];

        public FairyJarState State { get; private set; }

        /// <summary>Kavanoz kırılınca; ikinci parametre dash ile mi kırıldığı. Oda 6 tutorial'ı dinler.</summary>
        public event Action<FairyJar, bool> Broken;

        private void Awake()
        {
            _box = GetComponent<BoxCollider2D>();
            _startPosition = transform.position;
            State = FairyJarState.Hanging;
            ApplyHangingLook();
        }

        // Collectible kalıbı (Start/OnDestroy): oda uyurken de ölümde sıfırlanır.
        private void Start()
        {
            _playerHealth = FindFirstObjectByType<PlayerHealth>(FindObjectsInactive.Include);
            if (_playerHealth != null) _playerHealth.OnDeath += ResetJar;

            if (zone == null) zone = FindZoneAt(transform.position);
            if (zone != null) zone.Flipped += HandleFlipped;
        }

        private void OnDestroy()
        {
            if (_playerHealth != null) _playerHealth.OnDeath -= ResetJar;
            if (zone != null) zone.Flipped -= HandleFlipped;
        }

        private void OnEnable()
        {
            if (_player == null) _player = FindFirstObjectByType<PlayerController>();
            if (_player != null) _player.BeforeMove += SweepDash;
        }

        private void OnDisable()
        {
            if (_player != null) _player.BeforeMove -= SweepDash;
        }

        private void FixedUpdate()
        {
            if (_hitStopPending)
            {
                _hitStopPending = false;
                HitStopEvents.RequestHitStop?.Invoke(Settings.JarBreakHitStop);
            }

            if (State != FairyJarState.Falling || HitStopEvents.IsActive) return;

            float dt = Time.fixedDeltaTime;
            _fallSpeed = FairyJarFallMath.Step(_fallSpeed, Settings.JarFallGravity, Settings.JarMaxFallSpeed, dt);
            float step = _fallSpeed * dt;

            if (CastSurface(step, out float hitDistance))
            {
                transform.position += (Vector3)(_fallDirection * hitDistance);
                Break(false);
                return;
            }

            transform.position += (Vector3)(_fallDirection * step);
            _fallTravelled += step;
            if (FairyJarFallMath.ExceededDistance(_fallTravelled, maxFallDistance)) Break(false);
        }

        /// <summary>Başlangıç konumu, zincir, katı collider, içinde canlı (toplanamaz) peri.</summary>
        public void ResetJar()
        {
            transform.position = _startPosition;
            State = FairyJarState.Hanging;
            _fallSpeed = 0f;
            _fallTravelled = 0f;
            ApplyHangingLook();
            if (fairy != null) fairy.ResetToJar();
            Physics2D.SyncTransforms();
        }

        // Oyuncunun hızı bu adım için belli, hareket henüz çözülmedi. Dash'in bu adımda süpüreceği kutu kavanoza değiyorsa
        // collider çarpışmadan önce kapanır.
        private void SweepDash()
        {
            if (State == FairyJarState.Broken || !isActiveAndEnabled) return;
            if (!(_player.CurrentState is DashState) || _player.IsPaused) return;
            if (_player.PlayerCollider == null || !_player.PlayerCollider.isActiveAndEnabled) return;

            Bounds pb = _player.PlayerCollider.bounds;
            var playerRect = new Rect(pb.min, pb.size);
            SwapBlockSweep.ForPlayer(playerRect, _player.Velocity, Time.fixedDeltaTime, 0f, DashSkinWidth,
                out Rect start, out Vector2 delta);

            Rect jar = JarRect();
            Rect swept = Rect.MinMaxRect(
                Mathf.Min(start.xMin, start.xMin + delta.x), Mathf.Min(start.yMin, start.yMin + delta.y),
                Mathf.Max(start.xMax, start.xMax + delta.x), Mathf.Max(start.yMax, start.yMax + delta.y));
            if (!swept.Overlaps(jar)) return;
            // Kavanoza değerken ondan uzağa atılan dash kırmaz.
            if (Vector2.Dot(delta, jar.center - playerRect.center) <= 0f) return;

            Break(true);
        }

        private void HandleFlipped(GravityZone flippedZone)
        {
            if (State == FairyJarState.Broken) return;

            _fallDirection = FairyJarFallMath.Direction(flippedZone.Current.ToSign());
            _fallSpeed = 0f;
            if (State == FairyJarState.Falling) return; // Kopmuş zincir geri gelmez; yalnızca yön döner.

            State = FairyJarState.Falling;
            _box.isTrigger = true;
            if (chainVisual != null) chainVisual.SetActive(false);
        }

        private void Break(bool byDash)
        {
            State = FairyJarState.Broken;
            _box.enabled = false;
            if (intactVisual != null) intactVisual.SetActive(false);
            if (brokenVisual != null) brokenVisual.SetActive(true);

            if (sfxPlayChannel != null && breakCue != null)
                sfxPlayChannel.RaisePlayEvent(breakCue, transform.position);

            if (byDash)
            {
                _player.ResetSlingshot();
                // BeforeMove içinde hit-stop başlatılırsa PlayerController.OnPauseStarted hızı bu adımın Move'undan hemen önce
                // sıfırlar ve dash bir adım kaybeder (J2). Bir sonraki fizik adımında istenir.
                _hitStopPending = true;
                if (vibrationSettings != null && HapticManager.Instance != null)
                    HapticManager.Instance.Vibrate(vibrationSettings.FairyJarBreakProfile);
            }

            if (fairy != null) fairy.Release(fairyTarget, spent: byDash);
            Broken?.Invoke(this, byDash);
        }

        private bool CastSurface(float distance, out float hitDistance)
        {
            hitDistance = 0f;
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(surfaceMask | oneWayMask);
            Rect jar = JarRect();
            int count = Physics2D.BoxCast(jar.center, jar.size, 0f, _fallDirection, filter, _hits, distance);

            bool found = false;
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                RaycastHit2D hit = _hits[i];
                if (hit.collider == null || hit.collider.isTrigger) continue;
                if (hit.collider.transform.IsChildOf(transform)) continue;
                bool isOneWay = ((1 << hit.collider.gameObject.layer) & oneWayMask) != 0
                                && ((1 << hit.collider.gameObject.layer) & surfaceMask) == 0;
                // Tek yönlü platform yalnızca üstüne (düşüş yönünün karşısından) düşülünce engeldir; içinden başlanırsa sayılmaz.
                if (isOneWay && (hit.distance <= 0f || Vector2.Dot(hit.normal, -_fallDirection) <= 0.5f)) continue;
                if (hit.distance < best)
                {
                    best = hit.distance;
                    found = true;
                }
            }

            if (found) hitDistance = best;
            return found;
        }

        /// <summary>Kavanoz kutusu dünya uzayında; collider kapalıyken de doğru (Collider2D.bounds kapalıyken boş döner).</summary>
        private Rect JarRect()
        {
            Vector2 center = transform.TransformPoint(_box.offset);
            Vector3 scale = transform.lossyScale;
            Vector2 size = new Vector2(_box.size.x * Mathf.Abs(scale.x), _box.size.y * Mathf.Abs(scale.y));
            return new Rect(center - size / 2f, size);
        }

        private void ApplyHangingLook()
        {
            _box.enabled = true;
            _box.isTrigger = false;
            if (intactVisual != null) intactVisual.SetActive(true);
            if (brokenVisual != null) brokenVisual.SetActive(false);
            if (chainVisual != null) chainVisual.SetActive(true);
        }

        private static GravityZone FindZoneAt(Vector2 point)
        {
            var filter = new ContactFilter2D { useTriggers = true };
            filter.NoFilter();
            var results = new Collider2D[16];
            int count = Physics2D.OverlapPoint(point, filter, results);
            for (int i = 0; i < count; i++)
                if (results[i] != null && results[i].TryGetComponent(out GravityZone found))
                    return found;
            return null;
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
