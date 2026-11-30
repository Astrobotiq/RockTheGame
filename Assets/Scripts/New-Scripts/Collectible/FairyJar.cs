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
    /// <item>Geçirgendir (ölüm kafaları gibi): collider hep trigger'dır ve kavanoz <c>Default</c> katmanında durur. Oyuncunun
    /// zemin, duvar ve kanca engeli sorguları yalnızca <c>Ground</c>/<c>OneWay</c>'e baktığı için dash'siz oyuncu içinden geçer,
    /// kavanoz kırılmaz. (Proje <c>queriesHitTriggers</c> açık: kavanoz <c>Ground</c>'da kalırsa trigger da olsa oyuncuyu durdurur.)</item>
    /// <item>Dash ile kırılır: slingshot hakkı hemen yenilenir, peri toplanamaz hâlde uçup gider. Tarama oyuncunun
    /// <see cref="PlayerController.BeforeMove"/> olayında, hız belli olduktan ve hareket çözülmeden hemen önce yapılır.</item>
    /// <item>Bölge node ile çevrilince (<see cref="GravityZone.Flipped"/>) zincir kopar, kavanoz yeni yönde kinematik düşer ve
    /// değdiği ilk yüzeyde kırılır. Hak yenilenmez, peri canlı uçar. Oyuncuyu itmez, öldürmez.</item>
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
        [SerializeField] private FairyJarAudioSettingsSO audioSettings;
        [SerializeField] private FairyVibrationSettingsSO vibrationSettings;

        private const float DashSkinWidth = 0.02f;

        private BoxCollider2D _box;
        private PlayerController _player;
        private PlayerHealth _playerHealth;
        private Vector3 _startPosition;
        private Vector2 _fallDirection;
        private float _fallSpeed;
        private float _fallTravelled;
        private bool _hitStopPending;
        private float _nextTouchSoundAt;
        private float _nextTouchRumbleAt;
        private readonly RaycastHit2D[] _hits = new RaycastHit2D[8];

        public FairyJarState State { get; private set; }

        /// <summary>Kavanoz kırılınca; ikinci parametre dash ile mi kırıldığı. Oda 6 tutorial'ı dinler.</summary>
        public event Action<FairyJar, bool> Broken;

        /// <summary>Bölge çevrilip kavanoz düşmeye başlayınca. <see cref="FairyJarSwing"/> dinler.</summary>
        public event Action<FairyJar> FallStarted;

        /// <summary>
        /// Düşüşü ip mi sürüyor (FJB1)? <see cref="FairyJarSwing"/> açar: zincir kopmaz, kavanoz ipte yeni yerçekimiyle düşer,
        /// <see cref="MoveFalling"/> ile ilk değdiği yüzeyde kırılır ve ip ancak o zaman ayrılır. Kapalıysa (zincirsiz kavanoz)
        /// eski kinematik düşüş.
        /// </summary>
        public bool RopeDriven { get; set; }

        /// <summary>Kavanozun bölgesindeki güncel yerçekimi yönü (bölge yoksa aşağı). Sarkan ip de bunu okur (FJB2).</summary>
        public Vector2 GravityDirectionNow => zone != null ? FairyJarFallMath.Direction(zone.Current.ToSign()) : Vector2.down;

        /// <summary>Düşen kavanozun kırıldığı katı yüzeyler (ip çarpışması da bunu kullanır, FJB3).</summary>
        public LayerMask SurfaceMask => surfaceMask;

        /// <summary>Ölüm ya da ceza sıfırlamasından sonra (kavanoz asılı hâlde, başlangıç konumunda).</summary>
        public event Action<FairyJar> WasReset;

        /// <summary>Oyuncu asılı kavanozun içinden geçip ittiğinde; parametre oyuncunun hızı. <see cref="FairyJarJuice"/> dinler.</summary>
        public event Action<float> Touched;

        /// <summary>Son kırılma bir yüzeye çarparak mı oldu (<see cref="Broken"/> dinleyicileri için).</summary>
        public bool LastBreakOnSurface { get; private set; }

        public FairySettingsSO SettingsAsset => Settings;
        public FairyJarAudioSettingsSO AudioSettings => audioSettings;
        public AudioCuePlayEventChannelSO SfxChannel => sfxPlayChannel;

        /// <summary>Kavanoz kutusu dünya uzayında.</summary>
        public Rect WorldRect => JarRect();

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
                // İmza kırılmadan bir fizik adımı (≈ 20 ms) sonra: cam çatlağıyla üst üste binmez, ayrı duyulur.
                if (audioSettings != null)
                    FairyJarAudio.Play(sfxPlayChannel, audioSettings.slingshotRefillCue, transform.position, spatial: false);
            }

            if (State != FairyJarState.Falling || HitStopEvents.IsActive || RopeDriven) return;

            float dt = Time.fixedDeltaTime;
            _fallSpeed = FairyJarFallMath.Step(_fallSpeed, Settings.JarFallGravity, Settings.JarMaxFallSpeed, dt);
            float step = _fallSpeed * dt;

            if (CastSurface(step, out float hitDistance))
            {
                transform.position += (Vector3)(_fallDirection * hitDistance);
                Break(false, onSurface: true);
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
            WasReset?.Invoke(this);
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
            // İpte düşen kavanozun zinciri kopmaz; kopma sesi yalnızca zincirsiz (kinematik) düşüşte.
            if (audioSettings != null && !RopeDriven)
                FairyJarAudio.Play(sfxPlayChannel, audioSettings.chainSnapCue, transform.position, spatial: true);
            FallStarted?.Invoke(this);
        }

        /// <summary>
        /// İpte düşen kavanozu <paramref name="delta"/> kadar taşır (<see cref="FairyJarSwing"/>). Yol üstünde bir yüzey varsa
        /// oraya kadar gider ve yüzeyde kırılır (hak yok, peri canlı); kırıldıysa true.
        /// </summary>
        public bool MoveFalling(Vector2 delta)
        {
            if (State != FairyJarState.Falling) return false;
            float dist = delta.magnitude;
            if (dist < 1e-6f) return false;

            Vector2 saved = _fallDirection;
            _fallDirection = delta / dist; // CastSurface tek yönlü platformu bu yöne göre değerlendirir.
            bool hit = CastSurface(dist, out float hitDistance);
            Vector2 dir = _fallDirection;
            _fallDirection = saved;
            if (hit)
            {
                transform.position += (Vector3)(dir * hitDistance);
                Break(false, onSurface: true);
                return true;
            }
            transform.position += (Vector3)delta;
            return false;
        }

        /// <summary>Oyuncu kavanozun içinden geçti (<see cref="FairyJarSwing"/>). Dokunma sesi, kavanoz başına soğumalı.</summary>
        public void NotifyTouched(float playerSpeed)
        {
            if (State != FairyJarState.Hanging) return;
            Touched?.Invoke(playerSpeed);
            // Dokunma titreşimi varsayılan kapalı (süre 0); açılırsa kavanoz başına soğumalı.
            if (vibrationSettings != null && vibrationSettings.jarTouch.duration > 0f && Time.time >= _nextTouchRumbleAt)
            {
                _nextTouchRumbleAt = Time.time + vibrationSettings.touchCooldown;
                FairyVibrationSettingsSO.Play(vibrationSettings.jarTouch);
            }
            if (audioSettings == null || Time.time < _nextTouchSoundAt) return;
            float volume = FairyJarAudio.TouchVolume(playerSpeed, audioSettings.touchMinSpeed, audioSettings.touchFullSpeed,
                audioSettings.touchVolume);
            if (volume <= 0f) return;
            _nextTouchSoundAt = Time.time + audioSettings.touchCooldown;
            FairyJarAudio.Play(sfxPlayChannel, audioSettings.jarTouchCue, transform.position, spatial: true, volume);
        }

        private void Break(bool byDash, bool onSurface = false)
        {
            State = FairyJarState.Broken;
            LastBreakOnSurface = onSurface;
            _box.enabled = false;
            if (intactVisual != null) intactVisual.SetActive(false);
            if (brokenVisual != null) brokenVisual.SetActive(true);

            if (audioSettings != null)
            {
                // Dash ile: oyuncunun eylemi, 2D tam ses. Düşüp kırılma: uzamlı; yüzeyde tok vuruş eklenir, havada daha kısık.
                float volume = byDash || onSurface ? 1f : audioSettings.midAirBreakVolume;
                FairyJarAudio.Play(sfxPlayChannel, audioSettings.jarBreakCue, transform.position, spatial: !byDash, volume);
                if (onSurface) FairyJarAudio.Play(sfxPlayChannel, audioSettings.jarThumpCue, transform.position, spatial: true);
            }

            // Düşüp yüzeyde kırılma: oyuncunun eyleminin uzaktaki sonucu, mesafeyle azalan gümleme. Havada kırılma titreşmez.
            if (onSurface && vibrationSettings != null && _player != null)
            {
                float d = Vector2.Distance(_player.transform.position, transform.position);
                float k = FairyVibrationSettingsSO.ImpactScale(d, vibrationSettings.impactNear, vibrationSettings.impactFar);
                if (k > 0f) FairyVibrationSettingsSO.Play(FairyVibrationSettingsSO.Scaled(vibrationSettings.jarFallImpact, k));
            }

            if (byDash)
            {
                _player.ResetSlingshot();
                // BeforeMove içinde hit-stop başlatılırsa PlayerController.OnPauseStarted hızı bu adımın Move'undan hemen önce
                // sıfırlar ve dash bir adım kaybeder (J2). Bir sonraki fizik adımında istenir.
                _hitStopPending = true;
                if (vibrationSettings != null) FairyVibrationSettingsSO.Play(vibrationSettings.jarDashBreak);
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
            _box.isTrigger = true; // Geçirgen: oyuncuyu durdurmaz (sınıf özeti).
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
