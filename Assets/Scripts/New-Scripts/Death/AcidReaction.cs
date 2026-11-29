using New_Scripts.Audio;
using New_Scripts.Player;
using New_Scripts.Player.IFramePauseable;
using UnityEngine;

namespace New_Scripts.Death
{
    /// <summary>
    /// Oyuncu asite değdiğinde asidin tepkisi (docs/asit-tepki-plani.md).
    /// DeathZone.Killing'i dinler (Kill()'den önce, hız henüz sıfırlanmamışken), temas noktasını asidin
    /// piksel ızgarasına çevirir ve tek darbe yuvasını (_AcidImpact) MaterialPropertyBlock ile shader'a yazar.
    /// Darbenin yaşını shader'ın _Time'ı değil bu bileşen sayar (URP'de _Time sahne yüklemede sıfırlanmaz).
    /// Yakından geçen AcidAttractor'lara karşı yüzeyi kabartır, kabuğu sarkıtır ve köprü kurar (yalnızca görsel).
    /// </summary>
    [RequireComponent(typeof(DeathZone))]
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(AcidHazard))]
    public class AcidReaction : MonoBehaviour, IResettable
    {
        private static readonly int AcidImpactId = Shader.PropertyToID("_AcidImpact");
        private static readonly int ImpactDurationId = Shader.PropertyToID("_ImpactDuration");
        private static readonly int AcidLevelId = Shader.PropertyToID("_AcidLevel");
        private static readonly int AcidAttractId = Shader.PropertyToID("_AcidAttract");
        private static readonly int FlashTimeId = Shader.PropertyToID("_FlashTime");
        private static readonly int ImpactFpsId = Shader.PropertyToID("_ImpactFPS");

        private const float DefaultImpactDuration = 0.6f;
        private const float PixelsPerUnit = 16f;
        // Köprünün ucu kabuğun içine bu kadar girer (kabuk üstünü örter).
        private const float BridgeTipDepth = 0.2f;

        [SerializeField] private AcidReactionSettingsSO settings;
        [Tooltip("Damla parçacık sistemi (FX_AcidImpact). İlk temasta bu asidin child'ı olarak bir kez oluşturulur.")]
        [SerializeField] private ParticleSystem impactFxPrefab;
        [Tooltip("Tehlikeye uzanan köprü. İlk ihtiyaçta bu asidin child'ı olarak bir kez oluşturulur.")]
        [SerializeField] private AcidBridge bridgePrefab;
        [Tooltip("Yüzeyi olan asit (PixelArtAcid). Akan asitte (FlowingPixelAcid) kapalı: temas yüzeye kilitlenmez.")]
        [SerializeField] private bool hasSurface = true;
        [Tooltip("SFX-Play kanalı. Asit sesleri 2D çalar (kamera uzak, 3D neredeyse duyulmaz).")]
        [SerializeField] private AudioCuePlayEventChannelSO sfxPlayChannel;

        private DeathZone _deathZone;
        private SpriteRenderer _renderer;
        private Collider2D _collider;
        private AcidHazard _hazard;
        private MaterialPropertyBlock _block;
        private ParticleSystem _fx;

        private Vector4 _impact;   // (x px, y px, yaş, güç)
        private float _duration = DefaultImpactDuration;

        private Vector4 _attract;  // (x px, güç, yükseklik px, genişlik px)
        private AcidBridge _bridge;
        private AcidBridgeState _bridgeState;
        private AcidAttractor _bridgeTarget;

        /// <summary>Doğrulama için: köprü açık mı, boyun kalınlığı (birim) ve en yakın çekim gücü.</summary>
        public bool BridgeOpen => _bridgeState.IsOpen;
        public float BridgeNeck => _bridgeState.Neck;
        public float Attraction => _attract.y;

        private void Awake()
        {
            _deathZone = GetComponent<DeathZone>();
            _renderer = GetComponent<SpriteRenderer>();
            _collider = GetComponent<Collider2D>();
            _hazard = GetComponent<AcidHazard>();
            _block = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            _deathZone.Killing += OnKilling;
            _deathZone.Killed += OnKilled;
            if (LevelResetManager.Instance != null) LevelResetManager.Instance.Register(this);
            ClearAttraction();
            ClearImpact();
            // Oda uyanınca donmuş damla kalmasın
            if (_fx != null) _fx.Clear();
        }

        private void OnDisable()
        {
            _deathZone.Killing -= OnKilling;
            _deathZone.Killed -= OnKilled;
            if (LevelResetManager.Instance != null) LevelResetManager.Instance.Unregister(this);
        }

        /// <summary>
        /// Ölüm sıfırlaması (iris kapalıyken): yalnızca damlalar temizlenir. Darbe yuvası bilerek kalır:
        /// iris açıldığında yüzeyde süren dalgalar "biraz önce burada öldün" der, süresi dolunca kendiliğinden söner.
        /// </summary>
        public void ResetToDefault()
        {
            if (_fx != null) _fx.Clear();
            // Tehlike başa ışınlanır: köprü kopmadan (damla çıkarmadan) kapanır.
            ClearAttraction();
            WriteImpact();
        }

        private void OnKilling(Collider2D other)
        {
            Vector2 position = other.attachedRigidbody != null ? other.attachedRigidbody.position : (Vector2)other.bounds.center;
            Vector2 velocity = other.TryGetComponent(out PlayerController pc) ? pc.Velocity : Vector2.zero;

            // Trigger fizik adımından sonra gelir; bir adım geri sarıp girişten önceki noktadan en yakın sınırı bul.
            Vector2 previous = AcidImpactMath.BacktrackPoint(position, velocity, Time.fixedDeltaTime);
            Vector2 world = _collider.OverlapPoint(previous) ? position : _collider.ClosestPoint(previous);

            float strength = settings != null
                ? AcidImpactMath.Strength(velocity.magnitude, settings.minSpeed, settings.maxSpeed, settings.strengthFloor)
                : 1f;
            TriggerImpact(transform.InverseTransformPoint(world), strength, 0f, velocity);
        }

        /// <summary>
        /// Kill()'den sonra: asit titreşimi genel Death titreşimini ezer (HapticManager çalanı keser),
        /// sesler 2D çalar. Ayar ya da cue boşsa sessiz geçer.
        /// </summary>
        private void OnKilled(Collider2D other)
        {
            if (settings == null) return;
            if (HapticManager.Instance != null) HapticManager.Instance.Vibrate(settings.acidDeathRumble);
            float strength = _impact.w > 0f ? _impact.w : settings.strengthFloor;
            PlayCue(settings.splashCue, strength);
            PlayCue(settings.sizzleCue, strength);
        }

        private void PlayCue(AudioCueSO cue, float strength)
        {
            if (sfxPlayChannel == null || cue == null || cue.AudioClips == null || cue.AudioClips.Length == 0) return;
            var p = AudioCuePlayParams.Default;
            p.VolumeMultiplier = Mathf.Lerp(0.75f, 1f, strength);
            p.PitchMultiplier = Mathf.Lerp(1.05f, 0.95f, strength);   // ağır temas daha pes
            sfxPlayChannel.RaisePlayEvent(cue, p);
        }

        private void TriggerImpact(Vector2 localPoint, float strength, float age, Vector2 playerVelocity)
        {
            Vector2 pixelScale = _hazard.PixelScale;
            Rect rect = SpriteLocalRect();
            Vector2 pixel = AcidImpactMath.LocalToPixel(localPoint, rect, pixelScale);
            pixel = AcidImpactMath.SurfaceContact(pixel, AcidLevel(), pixelScale.y, hasSurface);

            _duration = ImpactDuration();
            _impact = new Vector4(pixel.x, pixel.y, age, strength);
            WriteImpact();

            Vector2 contactLocal = AcidImpactMath.PixelToLocal(pixel, rect, pixelScale);
            EmitDroplets(transform.TransformPoint(contactLocal), contactLocal, strength, playerVelocity);
        }

        private void EmitDroplets(Vector3 worldPoint, Vector2 contactLocal, float strength, Vector2 playerVelocity)
        {
            if (settings == null || impactFxPrefab == null) return;
            if (_fx == null) _fx = Instantiate(impactFxPrefab, transform);

            // Yüzeyli asitte yüzey normali; akan asitte merkezden temas noktasına
            Vector2 normal = hasSurface
                ? (Vector2)transform.up
                : (Vector2)transform.TransformDirection(contactLocal.sqrMagnitude > 1e-6f ? contactLocal.normalized : Vector2.up);

            int small = Mathf.RoundToInt(Mathf.Lerp(settings.dropletCount.x, settings.dropletCount.y, strength));
            int big = Mathf.RoundToInt(Mathf.Lerp(settings.bigDropletCount.x, settings.bigDropletCount.y, strength));
            EmitBatch(worldPoint, normal, small, settings.dropletSpeed, settings.dropletSizePx, strength, playerVelocity);
            EmitBatch(worldPoint, normal, big, settings.bigDropletSpeed, settings.bigDropletSizePx, strength, playerVelocity);
        }

        private void EmitBatch(Vector3 worldPoint, Vector2 normal, int count, Vector2 speedRange, int sizePx,
            float strength, Vector2 playerVelocity)
        {
            var emit = new ParticleSystem.EmitParams
            {
                startSize = sizePx / settings.pixelsPerUnit,
                applyShapeToPosition = false
            };
            for (int i = 0; i < count; i++)
            {
                // Taç şekli: koninin ortasına yakın damlalar daha hızlı (uzun sütunlar), kenarlar kısa
                float r = Random.value;
                float centreBias = 1f - Mathf.Abs(r - 0.5f) * 0.8f;
                float speed = Random.Range(speedRange.x, speedRange.y) * centreBias;
                emit.position = worldPoint;
                emit.velocity = AcidImpactMath.SplashVelocity(normal, settings.coneDeg, r, speed, strength,
                    playerVelocity, settings.inheritX, settings.inheritY, settings.maxDropletSpeed);
                _fx.Emit(emit, 1);
            }
        }

        private void Update()
        {
            UpdateAttraction();
            UpdateImpact();
        }

        private void UpdateImpact()
        {
            // Boştayken iş yok. enabled kapatılmaz: OnDisable aboneliği ve reset kaydını keserdi.
            if (_impact.w <= 0f) return;

            _impact.z += Time.deltaTime;
            if (!AcidImpactMath.ImpactLive(_impact.z, _duration, _impact.w))
            {
                ClearImpact();
                return;
            }
            WriteImpact();
        }

        private struct Link
        {
            public AcidAttractor Target;
            public Vector2 Surface;
            public Vector2 Hazard;
            public float Distance;
        }

        private void UpdateAttraction()
        {
            if (settings == null || !hasSurface) return;

            Link nearest = default;
            Link bridged = default;
            var active = AcidAttractor.Active;
            for (int i = 0; i < active.Count; i++)
            {
                if (!TryLink(active[i], out Link link)) continue;

                float strength = Pull(link.Distance);
                if (strength <= 0f) continue;
                link.Target.Offer(strength, link.Surface - (Vector2)link.Target.Collider.bounds.center);
                if (nearest.Target == null || link.Distance < nearest.Distance) nearest = link;
                if (link.Target == _bridgeTarget) bridged = link;
            }

            UpdateBulge(nearest);

            // Açık köprü kendi tehlikesini izler; yakınında başkası olsa da ona zıplamaz.
            if (_bridgeState.IsOpen && bridged.Target == null) _bridgeState.Reset();
            UpdateBridge(_bridgeState.IsOpen ? bridged : nearest);
        }

        private float Pull(float distance)
        {
            return AcidImpactMath.AttractStrength(distance, settings.attractDistance, settings.contactDistance);
        }

        /// <summary>Tehlikenin yüzeye en yakın noktası. Uzaktaki ya da asidin altındaki tehlike sayılmaz.</summary>
        private bool TryLink(AcidAttractor attractor, out Link link)
        {
            link = default;
            Collider2D hazard = attractor != null ? attractor.Collider : null;
            if (hazard == null || !hazard.enabled) return false;

            Bounds pool = _collider.bounds;
            Bounds other = hazard.bounds;
            float reach = settings.attractDistance;
            if (other.min.x > pool.max.x + reach || other.max.x < pool.min.x - reach
                || other.min.y > pool.max.y + reach || other.max.y < pool.min.y - reach) return false;

            Rect rect = SpriteLocalRect();
            float surfaceY = rect.yMin + AcidLevel() * rect.height;
            if (transform.InverseTransformPoint(other.center).y <= surfaceY) return false;

            Vector2 onHazard = hazard.ClosestPoint(SurfacePoint(other.center, rect, surfaceY));
            Vector2 surface = SurfacePoint(onHazard, rect, surfaceY);
            onHazard = hazard.ClosestPoint(surface);

            link = new Link
            {
                Target = attractor,
                Surface = surface,
                Hazard = onHazard,
                Distance = Vector2.Distance(surface, onHazard)
            };
            return true;
        }

        private Vector2 SurfacePoint(Vector2 world, Rect rect, float surfaceY)
        {
            Vector3 local = transform.InverseTransformPoint(world);
            local.x = Mathf.Clamp(local.x, rect.xMin, rect.xMax);
            local.y = surfaceY;
            return transform.TransformPoint(local);
        }

        private void UpdateBulge(Link nearest)
        {
            Vector4 attract = Vector4.zero;
            if (nearest.Target != null)
            {
                Vector2 pixel = AcidImpactMath.LocalToPixel(transform.InverseTransformPoint(nearest.Surface),
                    SpriteLocalRect(), _hazard.PixelScale);
                attract = new Vector4(pixel.x, Pull(nearest.Distance), settings.bulgeHeightPx, settings.bulgeWidthPx);
            }
            if (attract == _attract) return;
            _attract = attract;
            WriteImpact();
        }

        private void UpdateBridge(Link link)
        {
            if (bridgePrefab == null) return;
            if (link.Target == null)
            {
                CloseBridge();
                return;
            }

            float dt = HitStopEvents.IsActive ? 0f : Time.deltaTime;
            AcidBridgeState.Event result = _bridgeState.Tick(Pull(link.Distance), link.Distance, dt, settings.bridge);
            if (result == AcidBridgeState.Event.Broke) Drip(link);

            if (!_bridgeState.IsOpen)
            {
                _bridgeTarget = null;
                if (_bridge != null) _bridge.Hide();
                return;
            }

            _bridgeTarget = link.Target;
            if (_bridge == null) _bridge = Instantiate(bridgePrefab, transform);

            Vector2 up = link.Distance > 1e-3f ? (link.Hazard - link.Surface) / link.Distance : (Vector2)transform.up;
            Vector2 gridOrigin = transform.TransformPoint(SpriteLocalRect().min);
            _bridge.Show(_renderer, gridOrigin, PixelsPerUnit, link.Surface, link.Hazard + up * BridgeTipDepth,
                settings.bridgeBottomWidth, _bridgeState.Neck, settings.bridgeTopWidth);
        }

        /// <summary>Köprü koptu: boyun noktasından tek damla düşer, yüzeyde küçük bir darbe.</summary>
        private void Drip(Link link)
        {
            if (impactFxPrefab != null)
            {
                if (_fx == null) _fx = Instantiate(impactFxPrefab, transform);
                var emit = new ParticleSystem.EmitParams
                {
                    position = (link.Surface + link.Hazard) * 0.5f,
                    velocity = Vector3.zero,
                    startSize = settings.bigDropletSizePx / settings.pixelsPerUnit,
                    applyShapeToPosition = false
                };
                _fx.Emit(emit, 1);
            }

            // Süren daha güçlü bir darbeyi (ölüm dalgası) ezme.
            if (_impact.w > settings.dripImpactStrength
                && AcidImpactMath.ImpactLive(_impact.z, _duration, _impact.w)) return;

            Vector2 pixel = AcidImpactMath.LocalToPixel(transform.InverseTransformPoint(link.Surface),
                SpriteLocalRect(), _hazard.PixelScale);
            pixel = AcidImpactMath.SurfaceContact(pixel, AcidLevel(), _hazard.PixelScale.y, hasSurface);
            _duration = ImpactDuration();
            _impact = new Vector4(pixel.x, pixel.y, AgeAfterFlash(), settings.dripImpactStrength);
            WriteImpact();
        }

        /// <summary>Damla darbesi temas parlamasından sonraki yaştan başlar: damlada beyaz flaş olmaz.</summary>
        private float AgeAfterFlash()
        {
            Material m = _renderer.sharedMaterial;
            if (m == null || !m.HasProperty(FlashTimeId) || !m.HasProperty(ImpactFpsId)) return 0f;
            return m.GetFloat(FlashTimeId) + 1f / Mathf.Max(m.GetFloat(ImpactFpsId), 1f);
        }

        private void CloseBridge()
        {
            _bridgeState.Reset();
            _bridgeTarget = null;
            if (_bridge != null) _bridge.Hide();
        }

        private void ClearAttraction()
        {
            CloseBridge();
            _attract = Vector4.zero;
        }

        private void ClearImpact()
        {
            _impact = Vector4.zero;
            if (_renderer != null) WriteImpact();
        }

        private void WriteImpact()
        {
            // AcidHazard aynı renderer'a _PixelScale yazıyor: önce oku, sonra yaz.
            _renderer.GetPropertyBlock(_block);
            _block.SetVector(AcidImpactId, _impact);
            _block.SetVector(AcidAttractId, _attract);
            _renderer.SetPropertyBlock(_block);
        }

        private Rect SpriteLocalRect()
        {
            if (_renderer.sprite == null) return new Rect(-0.5f, -0.5f, 1f, 1f);
            Bounds b = _renderer.sprite.bounds;
            return new Rect(b.min.x, b.min.y, b.size.x, b.size.y);
        }

        private float AcidLevel()
        {
            Material m = _renderer.sharedMaterial;
            return m != null && m.HasProperty(AcidLevelId) ? m.GetFloat(AcidLevelId) : 1f;
        }

        private float ImpactDuration()
        {
            Material m = _renderer.sharedMaterial;
            return m != null && m.HasProperty(ImpactDurationId) ? m.GetFloat(ImpactDurationId) : DefaultImpactDuration;
        }

        /// <summary>
        /// Doğrulama için (yalnızca Play Mode): yerel noktaya, verilen yaşta tam güçte bir darbe yazar.
        /// Time.timeScale = 0 iken yaş ilerlemez, kare deterministik olur.
        /// </summary>
        public void DebugImpact(Vector2 localPoint, float age)
        {
            DebugImpact(localPoint, age, Vector2.zero);
        }

        /// <summary>Oyuncu hızıyla (damla yönü için). Damlalar age kadar ileri simüle edilir.</summary>
        public void DebugImpact(Vector2 localPoint, float age, Vector2 playerVelocity)
        {
            if (!Application.isPlaying) return;
            float strength = settings != null
                ? AcidImpactMath.Strength(playerVelocity.magnitude, settings.minSpeed, settings.maxSpeed, settings.strengthFloor)
                : 1f;
            if (_fx != null) _fx.Clear();
            TriggerImpact(localPoint, strength, age, playerVelocity);
            if (_fx != null && age > 0f) _fx.Simulate(age, true, false);
        }

        [ContextMenu("Test Impact (center top)")]
        private void TestImpact()
        {
            DebugImpact(new Vector2(0f, 0.4f), 0f);
        }

        private void OnValidate()
        {
            var sr = GetComponent<SpriteRenderer>();
            if (sr == null) return;
            if (sr.drawMode != SpriteDrawMode.Simple)
                Debug.LogWarning($"{name}: AcidReaction yalnızca Simple draw mode'u destekler (asit shader'ları Tiled'da bozuk).", this);
            if (sr.flipX || sr.flipY)
                Debug.LogWarning($"{name}: asit shader'ları _Flip uygulamıyor; flipX/flipY kapalı olmalı.", this);
        }
    }
}
