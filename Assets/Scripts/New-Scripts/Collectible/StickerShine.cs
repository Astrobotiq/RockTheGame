using New_Scripts.Player.IFramePauseable;
using UnityEngine;

namespace New_Scripts.Collectible
{
    /// <summary>
    /// Yıldız çıkartmasının görsel tarafı (Collectible'ın <c>visualObject</c>'i): ekran hızına göre holo parıltı, boşta
    /// süzülme, dilim ataması, silüet solması ve "şap" / dalga / beyazlama. Yalnızca görsel çocuk oynar, collider kımıldamaz.
    /// Ölçekli zamanla ilerler ve hit-stop'ta donar.
    /// </summary>
    public sealed class StickerShine : MonoBehaviour
    {
        private const float TeleportDistance = 2f; // tek karede bundan fazlası hız sayılmaz (ölüm, oda geçişi)
        private const float FlashTime = 0.07f;

        private static readonly int SliceFromId = Shader.PropertyToID("_SliceFrom");
        private static readonly int SliceToId = Shader.PropertyToID("_SliceTo");
        private static readonly int RadiusId = Shader.PropertyToID("_Radius");
        private static readonly int ShineId = Shader.PropertyToID("_Shine");
        private static readonly int PhaseId = Shader.PropertyToID("_ShinePhase");
        private static readonly int AngleId = Shader.PropertyToID("_ShineAngle");
        private static readonly int SweepId = Shader.PropertyToID("_Sweep");
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        private static readonly int GhostFadeId = Shader.PropertyToID("_GhostFade");

        [SerializeField] private StarStickerSettingsSO settings;
        [Tooltip("Shader'lı quad. Merkezi yıldızın merkezidir (parçada da).")]
        [SerializeField] private SpriteRenderer face;

        private MaterialPropertyBlock _block;
        private Vector3 _restPosition;
        private Vector3 _restScale;
        private StarSlice _slice = new StarSlice(0f, 360f);
        private Vector2 _lastScreen;
        private bool _hasLast;
        private float _shine, _phase, _bobTime;
        private float _sweepTime, _sweepDuration, _flashTime, _snapTime;
        private static readonly int PaperWidthId = Shader.PropertyToID("_PaperWidth");
        private static readonly int QuadSizeId = Shader.PropertyToID("_QuadSize");

        private float _swellAge = -1f;
        private Vector3 _faceScale;
        private float _paperWidth, _quadSize;
        private Camera _camera;
        private bool _initialized;

        public StarStickerSettingsSO Settings => settings;
        public SpriteRenderer Face => face;
        public StarSlice Slice => _slice;
        public bool IsFrozen { get; set; }
        /// <summary>Parça silüetinin görünürlüğü (1 tam, 0 yok); birleşmede yönetici indirir.</summary>
        public float GhostFade { get; set; } = 1f;

        private void Awake() => Initialize();

        private void Initialize()
        {
            if (_initialized) return;
            _initialized = true;
            _block = new MaterialPropertyBlock();
            _restPosition = transform.localPosition;
            _restScale = transform.localScale;
            if (face == null || face.sharedMaterial == null) return;
            _faceScale = face.transform.localScale;
            _paperWidth = face.sharedMaterial.GetFloat(PaperWidthId);
            _quadSize = face.sharedMaterial.GetFloat(QuadSizeId);
        }

        private void OnEnable()
        {
            Initialize();
            _hasLast = false;
            IsFrozen = false;
            GhostFade = 1f;
            _sweepDuration = _flashTime = _snapTime = 0f;
            _swellAge = -1f;
            _shine = settings != null ? settings.shineIdle : 0f;
            _bobTime = Random.value;
            transform.localPosition = _restPosition;
            transform.localScale = _restScale;
            if (face != null) face.color = Color.white;
            Apply();
        }

        /// <summary>Yıldızı bulmaca parçasına keser: dilim dolu, kalanı silüet; merkez yıldızın merkezinde kalır.</summary>
        public void SetSlice(StarSlice slice)
        {
            Initialize();
            _slice = slice;
            Apply();
        }

        /// <summary>Hız ne olursa olsun tam parlak bir holo dalgası geçirir.</summary>
        public void PlayBurst(float seconds)
        {
            Initialize();
            _sweepDuration = Mathf.Max(0.01f, seconds);
            _sweepTime = 0f;
            _bobTime = 0f; // birleşmede yıldız parçaların bıraktığı yerde açılsın
            transform.localPosition = _restPosition;
            Apply();
        }

        /// <summary>Yıldız açılırken kâğıt kenar kabarıp yaylanır, kısa bir ezilmeyle.</summary>
        public void Swell()
        {
            Initialize();
            if (settings == null || settings.swellSize <= 0f || settings.swellLife <= 0f) return;
            _swellAge = 0f;
            _snapTime = settings.snapDuration;
        }

        /// <summary>"Şap": kâğıt kenar bir an beyaz, küçük ezilme.</summary>
        public void Snap()
        {
            if (settings == null) return;
            _flashTime = FlashTime;
            _snapTime = settings.snapDuration;
        }

        private void Update()
        {
            if (settings == null || HitStopEvents.IsActive) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector2 velocity = ScreenVelocity(dt);
            float target = HoloShineMath.Target(velocity.magnitude, settings.shineIdle, settings.shineGain, settings.shineMax);
            _shine = HoloShineMath.Smooth(_shine, target, dt, target > _shine ? settings.shineRiseTime : settings.shineFallTime);
            _phase = HoloShineMath.AdvancePhase(_phase, velocity, dt, settings.phasePerVelocity, settings.phasePerSpeed,
                settings.phaseIdleDrift);

            if (_sweepDuration > 0f)
            {
                _sweepTime += dt;
                if (_sweepTime >= _sweepDuration) _sweepDuration = 0f;
            }

            if (_flashTime > 0f) _flashTime -= dt;
            if (_swellAge >= 0f)
            {
                _swellAge += dt;
                if (_swellAge >= settings.swellLife * CollectFxMath.SwellEnd) _swellAge = -1f;
            }

            if (!IsFrozen) _bobTime += dt * settings.bobSpeed;
            float bob = IsFrozen ? 0f : Mathf.Sin(_bobTime * 2f * Mathf.PI) * settings.bobAmplitude;
            transform.localPosition = _restPosition + Vector3.up * bob;

            if (_snapTime > 0f)
            {
                _snapTime = Mathf.Max(0f, _snapTime - dt);
                float squash = _snapTime / Mathf.Max(0.01f, settings.snapDuration) * settings.snapSquash;
                transform.localScale = Vector3.Scale(_restScale, new Vector3(1f + squash, 1f - squash, 1f));
            }

            Apply(velocity.x);
        }

        // Dünya hızı − kamera hızı: kamera kayarken duran yıldız da parlar.
        private Vector2 ScreenVelocity(float dt)
        {
            if (_camera == null) _camera = Camera.main;
            Vector2 screen = transform.parent != null ? (Vector2)transform.parent.position : (Vector2)transform.position;
            if (_camera != null) screen -= (Vector2)_camera.transform.position;

            Vector2 delta = screen - _lastScreen;
            bool valid = _hasLast && delta.sqrMagnitude < TeleportDistance * TeleportDistance;
            _lastScreen = screen;
            _hasLast = true;
            return valid ? delta / dt : Vector2.zero;
        }

        private void Apply(float horizontalSpeed = 0f)
        {
            if (face == null || settings == null) return;
            face.GetPropertyBlock(_block);
            _block.SetFloat(SliceFromId, _slice.FromAngle);
            _block.SetFloat(SliceToId, _slice.ToAngle);
            _block.SetFloat(RadiusId, settings.starRadius);
            _block.SetFloat(ShineId, _shine);
            _block.SetFloat(PhaseId, _phase);
            _block.SetFloat(AngleId, settings.shineAngle - Mathf.Clamp(horizontalSpeed * 0.05f, -1f, 1f) * settings.shineTilt);
            _block.SetFloat(SweepId, _sweepDuration > 0f ? _sweepTime / _sweepDuration : -1f);
            _block.SetFloat(FlashId, _flashTime > 0f ? 1f : 0f);
            _block.SetFloat(GhostFadeId, GhostFade);
            ApplySwell();
            face.SetPropertyBlock(_block);
        }

        // Kenar kalınlaşınca quad da büyür, yoksa uçlar kesilir.
        private void ApplySwell()
        {
            if (_quadSize <= 0f) return;
            float extra = _swellAge < 0f
                ? 0f
                : CollectFxMath.Swell(_swellAge / settings.swellLife, settings.swellSize, settings.starRadius);
            float grow = 1f + extra * 2f / _quadSize;
            _block.SetFloat(PaperWidthId, _paperWidth + extra);
            _block.SetFloat(QuadSizeId, _quadSize * grow);
            face.transform.localScale = _faceScale * grow;
        }
    }
}
