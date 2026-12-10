using System.Collections.Generic;
using New_Scripts.Audio;
using New_Scripts.Death;
using UnityEngine;

namespace New_Scripts.Clockwork
{
    /// <summary>
    /// İnen saatin (<see cref="ClockDrop"/>) asite batışı (docs/saat-asit-batis-plani.md, Paket 1 + 2). Oynanışa dokunmaz:
    /// kanca saatle iner, oyuncu asite girerse ölür (kullanıcı kararı). Saatin altındaki asidi (<see cref="AcidReaction"/>)
    /// bulur ve her fizik adımında saatin yüzeye göre yerine bakar:
    /// girişte sıçrama + plop sesi; batarken yüzeyde kalıcı çukur/köpük/kaynama, su çizgisinde fokurdama, buhar, cızırtı,
    /// hafif yalpa ve yüzeyin üstünde aşınma bandı; tamamen batınca glup. Node yüzeyin altındayken tik ve çalma boğuk çalar
    /// (<see cref="ClockTickAudio"/>, <see cref="ClockDrop"/> sorar). Girişteki sekme <see cref="ClockDrop.PositionAt"/>'ın
    /// parçası (<see cref="BounceAt"/>), böylece editör önizlemesi de görür. Ölünce her şey sıfırlanır.
    /// Saatin altında asit yoksa hiçbir şey yapmaz; inmeyen saatlerde de durabilir.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public class ClockAcidSink : MonoBehaviour, IResettable
    {
        private static readonly int CorrodeSurfaceId = Shader.PropertyToID("_CorrodeSurface");
        private static readonly int CorrodeGridId = Shader.PropertyToID("_CorrodeGrid");
        private static readonly int CorrodeWaveId = Shader.PropertyToID("_CorrodeWave");
        private static readonly int CorrodeEdgeId = Shader.PropertyToID("_CorrodeEdge");
        private static readonly int CorrodeTintId = Shader.PropertyToID("_CorrodeTint");

        [SerializeField] private ClockAcidSettingsSO settings;
        [Tooltip("Batışı ölçülen ve yalpalayan görsel kök (Visual). Silüet bunun altındaki sprite'lardan okunur.")]
        [SerializeField] private Transform visual;
        [Tooltip("Kanca node'u: yüzeyin altına inince tik ve çalma boğuklaşır.")]
        [SerializeField] private Transform node;
        [Tooltip("Boşsa saatin altındaki ilk asit (yatayda saati kapsayan, yüzeyi saatin başlangıcının altında).")]
        [SerializeField] private AcidReaction acid;

        private ClockDrop _drop;
        private ClockRangePulse _pulse;
        private readonly List<SpriteRenderer> _sprites = new List<SpriteRenderer>();
        private readonly List<Material> _originalMaterials = new List<Material>();
        private MaterialPropertyBlock _block;
        private Quaternion _visualBaseRotation;
        private float _bottomOffset;   // görsel alt kenarı - kök y (dünya)
        private float _topOffset;
        private bool _shapeKnown;

        private AudioSource _muffled;
        private AudioLowPassFilter _lowPass;
        private AudioSource _ring;
        private AudioLowPassFilter _ringLowPass;
        private float _underwater;   // 0 = node yüzeyin üstünde, 1 = altında (yumuşak geçiş)
        private const float OpenCutoff = 22000f;
        private AudioSource _sizzle;

        private int _slot = -1;
        private bool _initialized;
        private float _lastFraction;
        private bool _entered;
        private float _enteredAge;
        private bool _done;
        private float _doneAge;
        private float _sinkX;
        private float _sinkHalfWidth;
        private float _fizzClock;
        private float _steamClock;
        private int _fizzSeed;

        /// <summary>Kanca node'u asidin yüzeyinin altında mı (tik ve çalma boğuk çalar).</summary>
        public bool NodeSubmerged
        {
            get
            {
                AcidReaction pool = Acid;
                return pool != null && node != null && node.position.y < pool.SurfaceWorldY;
            }
        }

        /// <summary>
        /// Saatin asidinin öldürmeye başladığı üst sınır (dünya y): asidin <see cref="DeathZone"/> trigger collider'ının
        /// <c>bounds.max.y</c> değeri, görünen yüzey (<see cref="AcidReaction.SurfaceWorldY"/>) değil. Asit ya da collider
        /// yoksa false (güvenli yarıçap menzile eşit sayılır).
        /// </summary>
        public bool TryGetDeathTop(out float y)
        {
            y = 0f;
            AcidReaction pool = Acid;
            if (pool == null) return false;
            if (!pool.TryGetComponent(out DeathZone _)) return false;
            if (!pool.TryGetComponent(out Collider2D zone)) return false;
            y = zone.bounds.max.y;
            return true;
        }

        private bool _searched;

        private AcidReaction Acid
        {
            get
            {
                if (acid == null && (!_searched || !Application.isPlaying))
                {
                    _searched = true;
                    acid = FindAcid();
                }
                return acid;
            }
        }

        private void Awake()
        {
            _drop = GetComponent<ClockDrop>();
            _pulse = GetComponent<ClockRangePulse>();
            _block = new MaterialPropertyBlock();
            if (visual != null)
            {
                _visualBaseRotation = visual.localRotation;
                visual.GetComponentsInChildren(true, _sprites);
            }
            MeasureShape();
            if (Application.isPlaying) SetUpRuntime();
        }

        private void SetUpRuntime()
        {
            if (settings == null) return;

            if (settings.corrodeMaterial != null && Acid != null)
            {
                foreach (SpriteRenderer sprite in _sprites)
                {
                    _originalMaterials.Add(sprite.sharedMaterial);
                    sprite.sharedMaterial = settings.corrodeMaterial;
                }
            }

            _muffled = MakeSource("AcidMuffled", false);
            _lowPass = _muffled.gameObject.AddComponent<AudioLowPassFilter>();
            _lowPass.cutoffFrequency = settings.muffleCutoff;
            _muffled.volume = settings.muffleVolume;
            _ring = MakeSource("ClockRing", false);
            _ringLowPass = _ring.gameObject.AddComponent<AudioLowPassFilter>();
            _ringLowPass.cutoffFrequency = OpenCutoff;
            _ring.volume = 1f;
            _sizzle = MakeSource("AcidSizzle", true);
            _sizzle.clip = settings.sizzleLoop;
        }

        private AudioSource MakeSource(string sourceName, bool loop)
        {
            var go = new GameObject(sourceName);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;   // proje kuralı: 2D, düzey elle mesafeden
            source.outputAudioMixerGroup = settings.mixerGroup;
            source.volume = 0f;
            return source;
        }

        private void OnEnable()
        {
            _searched = false;
            Register();
        }

        private void Start() => Register();   // LevelResetManager.Awake, OnEnable'dan sonra çalışmış olabilir.

        private void OnDisable()
        {
            if (LevelResetManager.Instance != null) LevelResetManager.Instance.Unregister(this);
            ResetToDefault();
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _originalMaterials.Count && i < _sprites.Count; i++)
                if (_sprites[i] != null) _sprites[i].sharedMaterial = _originalMaterials[i];
        }

        private void Register()
        {
            if (LevelResetManager.Instance != null) LevelResetManager.Instance.Register(this);
        }

        // --- Sekme (ClockDrop.PositionAt sorar; editörde de çalışır) ---

        /// <summary>İnişin <paramref name="time"/> saniyesinde girişteki sekmenin yukarı payı (dünya birimi).</summary>
        public float BounceAt(float time, Vector2 start, float dropDistance, float duration)
        {
            if (settings == null || dropDistance <= 0f) return 0f;
            AcidReaction pool = Acid;
            if (pool == null) return 0f;
            if (!_shapeKnown) MeasureShape();

            float contact = ClockAcidMath.ContactTime(start.y + _bottomOffset, pool.SurfaceWorldY, dropDistance, duration);
            if (contact <= 0f) return 0f;   // asitte başlıyor ya da hiç varmıyor: sekme yok
            float speed = dropDistance / duration;
            float bob = Mathf.Lerp(settings.bounceBobPx.x, settings.bounceBobPx.y, SplashStrength(speed)) / settings.pixelsPerUnit;
            return ClockAcidMath.SinkBounce(time - contact, speed, settings.bounceLag, settings.bounceLagTime,
                bob, settings.bounceBobFrequency, settings.bounceBobDecay);
        }

        /// <summary>Asite girişin inişteki anı (sn); asitte başlıyorsa ya da hiç varmıyorsa negatif. Editör önizlemesi için.</summary>
        public float ContactTime(Vector2 start, float dropDistance, float duration)
        {
            AcidReaction pool = Acid;
            if (pool == null) return -1f;
            if (!_shapeKnown) MeasureShape();
            float t = ClockAcidMath.ContactTime(start.y + _bottomOffset, pool.SurfaceWorldY, dropDistance, duration);
            return t > 0f ? t : -1f;
        }

        private float SplashStrength(float speed) =>
            AcidImpactMath.Strength(speed, settings.splashMinSpeed, settings.splashMaxSpeed, settings.splashFloor);

        // --- Oyun ---

        private void FixedUpdate()
        {
            AcidReaction pool = Acid;
            if (settings == null || pool == null || !_shapeKnown) return;

            float dt = Time.fixedDeltaTime;
            float surface = pool.SurfaceWorldY;
            Vector2 root = RootPosition();
            float bottom = root.y + _bottomOffset;
            float top = root.y + _topOffset;
            float fraction = ClockAcidMath.SubmergedFraction(bottom, top, surface);

            // İlk adım: saat zaten asitte başlıyorsa giriş sayılmaz (sıçrama yok), yalnız batma sürer.
            if (!_initialized)
            {
                _initialized = true;
                _lastFraction = fraction;
                _entered = fraction > 0f;
                _enteredAge = 1f;
                _done = fraction >= 1f;
            }

            if (!_entered && fraction > 0f && _lastFraction <= 0f)
            {
                _entered = true;
                _enteredAge = 0f;
                float speed = _drop != null && _drop.Duration > 0f ? _drop.DropDistance / _drop.Duration : 1f;
                float strength = SplashStrength(speed);
                UpdateWaterline(surface, root);
                pool.Splash(new Vector2(_sinkX, surface), strength);
                PlayCue(settings.plopCue, Mathf.Lerp(0.6f, 1f, strength));
            }

            if (_entered) _enteredAge += dt;

            if (_entered && !_done)
            {
                if (fraction >= 1f) Glup(pool, surface);
                else
                {
                    UpdateWaterline(surface, root);
                    if (_slot < 0) _slot = pool.AcquireSink();
                    pool.SetSinkLook(settings.sinkDipPx, settings.sinkLipPx, settings.sinkFoamPx, settings.sinkBoilRadiusPx);
                    pool.SetSink(_slot, _sinkX, _sinkHalfWidth, Mathf.Clamp01(_enteredAge / settings.sinkFadeIn), 0f);
                    Fizz(pool, surface, fraction, dt);
                    Steam(surface, dt);
                }
            }

            if (_done) Settle(pool, dt);

            UpdateSizzle(fraction, dt);
            _lastFraction = fraction;
        }

        private void Glup(AcidReaction pool, float surface)
        {
            _done = true;
            _doneAge = 0f;
            var rng = new System.Random(_fizzSeed++);
            for (int i = 0; i < settings.glupCount; i++)
            {
                float x = _sinkX + ((float)rng.NextDouble() - 0.5f) * Mathf.Min(_sinkHalfWidth, 1f) * 2f;
                float speed = Mathf.Lerp(settings.glupSpeed.x, settings.glupSpeed.y, (float)rng.NextDouble());
                float life = Mathf.Lerp(settings.glupLifetime.x, settings.glupLifetime.y, (float)rng.NextDouble());
                pool.EmitDroplet(new Vector3(x, surface, 0f), new Vector3(0f, speed, 0f), 3f,
                    i % 3 == 0 ? settings.foamColor : settings.bubbleColor, life);
            }
            PlayCue(settings.glupCue, 1f);
        }

        /// <summary>Tamamen battıktan sonra: kubbe yükselip iner, çizgi söner, yuva bırakılır.</summary>
        private void Settle(AcidReaction pool, float dt)
        {
            if (_slot < 0) return;
            _doneAge += dt;
            float strength = 1f - Mathf.Clamp01(_doneAge / settings.sinkFadeOut);
            float dome = ClockAcidMath.DomeHeight(_doneAge, settings.domeTime, settings.domePx);
            if (strength <= 0f && dome <= 0f)
            {
                pool.ReleaseSink(_slot);
                _slot = -1;
                return;
            }
            pool.SetSink(_slot, _sinkX, _sinkHalfWidth, strength, dome);
        }

        private void Fizz(AcidReaction pool, float surface, float fraction, float dt)
        {
            _fizzClock += dt;
            float chance = Mathf.Lerp(settings.fizzMinChance, 1f, fraction);
            while (_fizzClock >= settings.fizzInterval)
            {
                _fizzClock -= settings.fizzInterval;
                for (int i = 0; i < settings.fizzPerSlot; i++)
                {
                    if (Random.value > chance) continue;
                    float x = _sinkX + (Random.value * 2f - 1f) * (_sinkHalfWidth + 2f / settings.pixelsPerUnit);
                    float speed = Random.Range(settings.fizzSpeed.x, settings.fizzSpeed.y);
                    float life = Random.Range(settings.fizzLifetime.x, settings.fizzLifetime.y);
                    Color color = Random.value < settings.fizzFoamShare ? settings.foamColor : settings.bubbleColor;
                    EmitFrom(settings.fizzPrefab, ref _fizz, new Vector3(x, surface + 1f / settings.pixelsPerUnit, 0f),
                        new Vector3(0f, speed, 0f), 2f, color, life, pool);
                }
            }
        }

        private void Steam(float surface, float dt)
        {
            if (settings.steamPrefab == null) return;
            _steamClock += dt;
            if (_steamClock < settings.steamInterval) return;
            _steamClock -= settings.steamInterval;
            float x = _sinkX + (Random.value * 2f - 1f) * _sinkHalfWidth;
            EmitFrom(settings.steamPrefab, ref _steam, new Vector3(x, surface + 4f / settings.pixelsPerUnit, 0f),
                new Vector3(0f, Random.Range(settings.steamSpeed.x, settings.steamSpeed.y), 0f), settings.steamSizePx,
                Color.white, Random.Range(settings.steamLifetime.x, settings.steamLifetime.y), null);
        }

        private ParticleSystem _fizz;
        private ParticleSystem _steam;

        /// <summary>Saatin kendi parçacık sistemine (dünya uzayı, saatin child'ı) tek parçacık; prefab yoksa asidin damlalarına.</summary>
        private void EmitFrom(ParticleSystem prefab, ref ParticleSystem system, Vector3 position, Vector3 velocity,
            float sizePx, Color color, float lifetime, AcidReaction fallback)
        {
            if (prefab == null)
            {
                if (fallback != null) fallback.EmitDroplet(position, velocity, sizePx, color, lifetime);
                return;
            }
            if (system == null) system = Instantiate(prefab, transform);
            var emit = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startSize = sizePx / settings.pixelsPerUnit,
                startColor = color,
                startLifetime = lifetime,
                applyShapeToPosition = false
            };
            system.Emit(emit, 1);
        }

        /// <summary>Su çizgisindeki silüetin ortası ve yarı genişliği (dünya), sprite meshlerinden.</summary>
        private void UpdateWaterline(float surface, Vector2 root)
        {
            float min = float.MaxValue, max = float.MinValue;
            foreach (SpriteRenderer sprite in _sprites)
            {
                if (sprite == null || !sprite.enabled || sprite.sprite == null) continue;
                Vector2[] local = sprite.sprite.vertices;
                var world = new Vector2[local.Length];
                Matrix4x4 m = sprite.transform.localToWorldMatrix;
                for (int i = 0; i < local.Length; i++) world[i] = m.MultiplyPoint3x4(local[i]);
                if (!ClockAcidMath.RowExtent(world, sprite.sprite.triangles, surface + 0.5f / settings.pixelsPerUnit,
                        out float a, out float b)) continue;
                min = Mathf.Min(min, a);
                max = Mathf.Max(max, b);
            }
            if (min > max) { min = root.x - 0.5f; max = root.x + 0.5f; }
            _sinkX = (min + max) * 0.5f;
            _sinkHalfWidth = (max - min) * 0.5f + settings.sinkPadPx / settings.pixelsPerUnit;
        }

        private Vector2 RootPosition()
        {
            Rigidbody2D body = _drop != null ? _drop.GetComponent<Rigidbody2D>() : null;
            return body != null ? body.position : (Vector2)transform.position;
        }

        /// <summary>Görselin kökten alt ve üst kenar uzaklığı (sprite meshlerinin sınırı, saydam pay hariç).</summary>
        private void MeasureShape()
        {
            if (visual == null) return;
            if (_sprites.Count == 0) visual.GetComponentsInChildren(true, _sprites);
            float min = float.MaxValue, max = float.MinValue;
            foreach (SpriteRenderer sprite in _sprites)
            {
                if (sprite == null || sprite.sprite == null) continue;
                Matrix4x4 m = sprite.transform.localToWorldMatrix;
                foreach (Vector2 v in sprite.sprite.vertices)
                {
                    float y = m.MultiplyPoint3x4(v).y;
                    min = Mathf.Min(min, y);
                    max = Mathf.Max(max, y);
                }
            }
            if (min > max) return;
            _bottomOffset = min - transform.position.y;
            _topOffset = max - transform.position.y;
            _shapeKnown = true;
        }

        // --- Görsel: yalpa ve aşınma ---

        private void LateUpdate()
        {
            if (settings == null) return;
            UpdateRingMuffle(Time.deltaTime);
            if (Acid == null) return;

            bool sinking = _entered && !_done && _initialized;
            if (visual != null)
            {
                float angle = sinking
                    ? settings.swayDegrees * Mathf.Sin(_enteredAge * settings.swaySpeed) * Mathf.Clamp01(_enteredAge / settings.sinkFadeIn)
                    : 0f;
                visual.localRotation = _visualBaseRotation * Quaternion.Euler(0f, 0f, angle);
            }

            if (_originalMaterials.Count > 0) WriteCorrosion(_entered && !_done ? Mathf.Clamp01(_enteredAge / settings.corrodeGrowTime) : 0f);
        }

        private void WriteCorrosion(float strength)
        {
            AcidReaction pool = Acid;
            pool.GetSurfaceWave(out Vector4 grid, out Vector4 wave);
            float pixel = 1f / settings.pixelsPerUnit;
            grid.w = settings.corrodeCellPx * pixel;
            var surface = new Vector4(pool.SurfaceWorldY, strength, settings.corrodeBandPx, pixel);
            foreach (SpriteRenderer sprite in _sprites)
            {
                if (sprite == null) continue;
                sprite.GetPropertyBlock(_block);
                _block.SetVector(CorrodeSurfaceId, surface);
                _block.SetVector(CorrodeGridId, grid);
                _block.SetVector(CorrodeWaveId, wave);
                _block.SetColor(CorrodeEdgeId, settings.corrodeEdgeColor);
                _block.SetColor(CorrodeTintId, settings.corrodeTintColor);
                sprite.SetPropertyBlock(_block);
            }
        }

        // --- Ses ---

        /// <summary>Oyuncuya uzaklığa göre düzey: saatin menzili içinde tam, <c>silentDistance</c>'ta 0.</summary>
        private float Level()
        {
            if (_pulse == null || _pulse.Player == null || node == null) return 0f;
            float distance = Vector2.Distance(_pulse.Player.position, node.position);
            return ClockPulseMath.TickVolume(distance, _pulse.Range, settings.silentDistance);
        }

        private void PlayCue(AudioCueSO cue, float volume)
        {
            if (cue == null || settings.sfxChannel == null) return;
            float level = Level() * volume;
            if (level <= 0f) return;
            AudioCuePlayParams p = AudioCuePlayParams.Default;
            p.Position = node != null ? node.position : transform.position;
            p.VolumeMultiplier = level;
            settings.sfxChannel.RaisePlayEvent(cue, p);
        }

        /// <summary>
        /// Cue'nun bir klibini alçak geçirerek (su altından duyulur gibi) çalar. <paramref name="volume"/> mesafe düzeyini
        /// içermeli. Kaynak yoksa (editör, ayar yok) false; çağıran normal yoldan çalar.
        /// </summary>
        public bool PlayMuffled(AudioCueSO cue, float volume, float pitch)
        {
            if (_muffled == null || cue == null) return false;
            AudioClip clip = cue.GetRandomClip();
            if (clip == null) return false;
            _muffled.pitch = Random.Range(cue.PitchMin, cue.PitchMax) * pitch;
            _muffled.PlayOneShot(clip, Random.Range(cue.VolumeMin, cue.VolumeMax) * volume);
            return true;
        }

        /// <summary>
        /// Çalmayı saatin kendi kaynağından çalar; süzgeç her kare node'un yüzeye göre yerini izler, böylece çalarken
        /// batan saatin sesi o an boğuklaşır. Node altındaysa üstüne kabarcıklar biner. Kaynak yoksa false.
        /// </summary>
        public bool PlayRing(AudioCueSO ringCue)
        {
            if (_ring == null || ringCue == null) return false;
            AudioClip clip = ringCue.GetRandomClip();
            if (clip == null) return false;
            UpdateRingMuffle(0f);
            _ring.pitch = Random.Range(ringCue.PitchMin, ringCue.PitchMax);
            _ring.PlayOneShot(clip, Random.Range(ringCue.VolumeMin, ringCue.VolumeMax));
            if (NodeSubmerged) PlayCue(settings.bubbleCue, 1f);
            return true;
        }

        /// <summary>Çalma kaynağının süzgecini ve düzeyini node'un yüzeyin altında olup olmamasına göre kaydırır.</summary>
        private void UpdateRingMuffle(float dt)
        {
            if (_ring == null) return;
            float target = NodeSubmerged ? 1f : 0f;
            _underwater = dt <= 0f && !_ring.isPlaying
                ? target
                : Mathf.MoveTowards(_underwater, target, dt / settings.muffleTransition);
            // Frekansta logaritmik geçiş: kulağa düzgün gelir.
            _ringLowPass.cutoffFrequency = OpenCutoff * Mathf.Pow(settings.muffleCutoff / OpenCutoff, _underwater);
            _ring.volume = Mathf.Lerp(1f, settings.muffleVolume, _underwater);
        }

        private void UpdateSizzle(float fraction, float dt)
        {
            if (_sizzle == null || _sizzle.clip == null) return;
            float target = _entered && !_done ? settings.sizzleVolume * Level() * Mathf.Lerp(0.4f, 1f, fraction) : 0f;
            float step = dt / settings.sizzleFadeOut * settings.sizzleVolume;
            _sizzle.volume = Mathf.MoveTowards(_sizzle.volume, target, target > _sizzle.volume ? step * 4f : step);
            if (_sizzle.volume > 0f && !_sizzle.isPlaying) _sizzle.Play();
            else if (_sizzle.volume <= 0f && _sizzle.isPlaying) _sizzle.Stop();
        }

        // --- Sıfırlama ---

        public void ResetToDefault()
        {
            if (acid != null && _slot >= 0) acid.ReleaseSink(_slot);
            _slot = -1;
            _initialized = false;
            _entered = false;
            _done = false;
            _enteredAge = 0f;
            _doneAge = 0f;
            _fizzClock = 0f;
            _steamClock = 0f;
            if (visual != null) visual.localRotation = _visualBaseRotation;
            if (_sizzle != null) { _sizzle.Stop(); _sizzle.volume = 0f; }
            if (_ring != null) _ring.Stop();
            _underwater = 0f;
            if (_fizz != null) _fizz.Clear();
            if (_steam != null) _steam.Clear();
            if (_originalMaterials.Count > 0 && acid != null) WriteCorrosion(0f);
        }

        private AcidReaction FindAcid()
        {
            float x = transform.position.x;
            if (!_shapeKnown) MeasureShape();
            float startTop = (_drop != null ? _drop.StartPosition.y : transform.position.y) + (_shapeKnown ? _topOffset : 0f);
            AcidReaction best = null;
            float bestY = float.MinValue;
            foreach (AcidReaction candidate in FindObjectsByType<AcidReaction>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                Vector2 range = candidate.WorldXRange;
                if (x < range.x || x > range.y) continue;
                float y = candidate.SurfaceWorldY;
                // Saatin başlangıçtaki tepesinin altındaki en yüksek yüzey (kısmen asitte başlayan saat de bulur).
                if (y > startTop || y <= bestY) continue;
                best = candidate;
                bestY = y;
            }
            return best;
        }
    }
}
