using New_Scripts.Audio;
using New_Scripts.Death;
using New_Scripts.Player;
using New_Scripts.Player.IFramePauseable;
using New_Scripts.Player.States;
using UnityEngine;

namespace New_Scripts.Collectible
{
    /// <summary>
    /// Kavanozun zincirde sallanması ve zincirin kendisi (docs/peri-kavanoz-etkilesim-ses-plani.md A2–A3).
    /// <list type="bullet">
    /// <item>Zincir(ler) <see cref="FairyJarRope"/> ile simüle edilir; tavan uçları <see cref="FairyJarChain"/>'den okunur.</item>
    /// <item>İçinden geçen oyuncu kavanozu iter (ölüm kafası kalıbı, <see cref="DeathBurstMath.HeadPush"/>); değdiği zincir
    /// noktalarını da sürükler. Dash'te itme yok, dash kavanozu kırar.</item>
    /// <item>Asılı kavanozun konumu (collider dahil) ipin ucunu izler; dash nereye bakıyorsa oraya çarpar. Görsel hafifçe eğilir.</item>
    /// <item>Kırılınca ya da zincir kopunca ip kavanozdan ayrılır, tavandan sarkar ve sallanarak durulur. Kopmada ip bölgenin
    /// yerçekimi yönüne sarkar.</item>
    /// <item>Ölüm / ceza sıfırlamasında (<see cref="FairyJar.WasReset"/>) ip dinlenme pozuna döner. Hit-stop'ta donar.</item>
    /// <item>Boncuk tıkı (FJS4): asılı kavanozun ya da sarkan ip uçlarının her yatay dönüşünde, tepe hıza göre ses; perde boncuk
    /// rengine göre pentatonik. Kavanoz başına <see cref="NoteGate"/> ile seyreltilir, zincir ekranda değilse çalmaz.</item>
    /// </list>
    /// </summary>
    [RequireComponent(typeof(FairyJar))]
    public class FairyJarSwing : MonoBehaviour
    {
        [SerializeField] private FairyJarChain chain;
        [Tooltip("Sallanırken eğilen görsel (kavanozun Intact objesi). Boşsa eğilme yok.")]
        [SerializeField] private Transform tiltVisual;

        private FairyJar _jar;
        private FairySettingsSO _settings;
        private FairyJarRope _rope;
        private LineRenderer[] _lines;
        private Vector2 _attachToRoot;
        private Vector2 _tiltPivotLocal;
        private Vector3 _tiltBaseLocalPosition;
        private Quaternion _tiltBaseLocalRotation;
        private PlayerController _player;
        private float _nextJarPushAt;
        private readonly RaycastHit2D[] _castHits = new RaycastHit2D[4];
        private const float NoOffsetLimit = 1e4f;
        private Vector2[] _points = new Vector2[0];
        private SwingTurnTracker[] _turns = new SwingTurnTracker[0];
        private NoteGate _beadGate;
        private int _beadIndex;

        private void Awake()
        {
            _jar = GetComponent<FairyJar>();
            if (chain == null) chain = GetComponent<FairyJarChain>();
            if (tiltVisual != null)
            {
                _tiltBaseLocalPosition = tiltVisual.localPosition;
                _tiltBaseLocalRotation = tiltVisual.localRotation;
            }
        }

        private void Start()
        {
            _settings = _jar.SettingsAsset;
            _player = FindFirstObjectByType<PlayerController>();
            Build();
        }

        private void OnEnable()
        {
            _jar = GetComponent<FairyJar>();
            _jar.Broken += HandleBroken;
            _jar.FallStarted += HandleFallStarted;
            _jar.WasReset += HandleReset;
        }

        private void OnDisable()
        {
            _jar.Broken -= HandleBroken;
            _jar.FallStarted -= HandleFallStarted;
            _jar.WasReset -= HandleReset;
        }

        private void Build()
        {
            if (chain == null || chain.AnchorCount == 0 || chain.Line == null) return;

            var anchors = new Vector2[chain.AnchorCount];
            for (int i = 0; i < anchors.Length; i++) anchors[i] = chain.GetAnchorWorld(i);
            Vector2 attach = chain.AttachPoint;
            _attachToRoot = (Vector2)transform.position - attach;
            _rope = new FairyJarRope(anchors, attach, _settings.RopeSegments);
            _jar.RopeDriven = true;
            _points = new Vector2[_rope.RopePointCapacity];
            _turns = new SwingTurnTracker[_rope.RopeCount];
            FairyJarAudioSettingsSO audio = _jar.AudioSettings;
            if (audio != null) _beadGate = new NoteGate(0f, audio.beadMinInterval, audio.beadMaxVoices, 0.15f);
            if (tiltVisual != null)
                _tiltPivotLocal = tiltVisual.parent.InverseTransformPoint(attach);

            // İp başına bir çizgi. V'de ikinci çizgi ilk çizginin kopyası, onun çocuğu (zincir görseliyle birlikte açılıp kapanır).
            _lines = new LineRenderer[_rope.RopeCount];
            _lines[0] = chain.Line;
            for (int r = 1; r < _lines.Length; r++)
            {
                LineRenderer copy = Instantiate(chain.Line, chain.Line.transform);
                copy.name = $"{chain.Line.name} {r + 1}";
                copy.transform.localPosition = Vector3.zero;
                copy.transform.localRotation = Quaternion.identity;
                copy.transform.localScale = Vector3.one;
                _lines[r] = copy;
            }
            Draw();
        }

        private void FixedUpdate()
        {
            if (_rope == null || HitStopEvents.IsActive) return;
            float dt = Time.fixedDeltaTime;
            bool hanging = _jar.State == FairyJarState.Hanging;

            PushFromPlayer(dt, hanging);

            // Asılı kavanoz yerleştirildiği gibi aşağı sarkar (sapma sınırlı). Düşen kavanoz ve sarkan ip bölgenin güncel
            // yerçekimini izler (FJB2): sonraki her çevirmede ip de döner.
            bool falling = _jar.State == FairyJarState.Falling && _rope.JarAttached;
            Vector2 down = hanging ? Vector2.down : _jar.GravityDirectionNow;
            float damping = _rope.JarAttached ? _settings.JarSwingDamping : _settings.LooseRopeDamping;
            _rope.Step(dt, down * _settings.RopeGravity, damping, _settings.RopeIterations,
                falling ? NoOffsetLimit : _settings.MaxSwingOffset);
            _rope.ResolveCollisions(CastSurface, _settings.RopeSurfaceRadius, _settings.RopeSurfaceFriction);

            if (_rope.JarAttached && (hanging || falling))
            {
                Vector3 target = (Vector3)(_rope.JarPosition + _attachToRoot) + Vector3.forward * transform.position.z;
                // Düşen kavanoz ipin ucunu izler; yolda yüzeye değerse kırılır, ip ayrılır (FJB1).
                if (falling) _jar.MoveFalling(target - transform.position);
                else transform.position = target;
                if (_rope.JarAttached) ApplyTilt(_rope.JarPosition.x - _rope.JarRest.x);
            }

            TrackBeadClicks(dt);
        }

        // Asılıyken kavanoz, değilse her ipin serbest ucu izlenir; yön dönünce boncuk tıkı.
        private void TrackBeadClicks(float dt)
        {
            FairyJarAudioSettingsSO audio = _jar.AudioSettings;
            if (audio == null || audio.beadClickCue == null || _beadGate == null) return;
            bool attached = _rope.JarAttached;
            int tracked = attached ? 1 : _rope.RopeCount;
            for (int r = 0; r < tracked; r++)
            {
                int index = attached ? FairyJarRope.JarIndex : _rope.RopeParticle(r, _rope.RopePointCapacity - 2);
                if (!_turns[r].Step(_rope.GetVelocity(index, dt).x, out float peak)) continue;
                float volume = FairyJarAudio.BeadVolume(peak, audio.beadMinSpeed, audio.beadFullSpeed);
                if (volume <= 0f || !ChainVisible() || !_beadGate.TryAcquire(Time.time, out _)) continue;
                int semis = FairyJarAudio.BeadSemitone(_beadIndex++, audio.beadSemitones, !attached, audio.looseBeadSemitones);
                FairyJarAudio.Play(_jar.SfxChannel, audio.beadClickCue, _rope.GetPosition(index), spatial: true, volume,
                    NoteMath.PitchRatio(semis));
            }
        }

        private bool ChainVisible()
        {
            foreach (LineRenderer line in _lines)
                if (line != null && line.isVisible) return true;
            return false;
        }

        private void ResetTurns()
        {
            for (int i = 0; i < _turns.Length; i++) _turns[i].Reset();
        }

        private void LateUpdate()
        {
            if (_rope != null) Draw();
        }

        private void PushFromPlayer(float dt, bool hanging)
        {
            if (_player == null || _player.IsPaused || _player.PlayerCollider == null || !_player.PlayerCollider.isActiveAndEnabled) return;
            if (_player.CurrentState is DashState) return;

            Bounds pb = _player.PlayerCollider.bounds;
            var playerRect = new Rect(pb.min, pb.size);
            Vector2 playerVelocity = _player.Velocity;

            if (hanging && _rope.JarAttached && Time.time >= _nextJarPushAt && _jar.WorldRect.Overlaps(playerRect))
            {
                Vector2 push = DeathBurstMath.HeadPush(_jar.WorldRect.center - playerRect.center, _settings.JarPushSpeed,
                    playerVelocity, _settings.JarPushInherit, _settings.JarPushMaxSpeed);
                Vector2 v = DeathBurstMath.AddCapped(_rope.GetVelocity(FairyJarRope.JarIndex, dt), push, _settings.JarPushMaxSpeed);
                _rope.SetVelocity(FairyJarRope.JarIndex, v, dt);
                _nextJarPushAt = Time.time + _settings.JarPushInterval;
                _jar.NotifyTouched(playerVelocity.magnitude);
            }

            // Değilen zincir noktaları oyuncunun hızına doğru sürüklenir.
            float r = _settings.ChainTouchRadius;
            Rect touch = Rect.MinMaxRect(playerRect.xMin - r, playerRect.yMin - r, playerRect.xMax + r, playerRect.yMax + r);
            for (int i = 1; i < _rope.ParticleCount; i++)
            {
                if (!_rope.IsFree(i) || !touch.Contains(_rope.GetPosition(i))) continue;
                Vector2 cur = _rope.GetVelocity(i, dt);
                Vector2 v = Vector2.ClampMagnitude(Vector2.Lerp(cur, playerVelocity, _settings.ChainPushInherit),
                    _settings.ChainPushMaxSpeed);
                _rope.SetVelocity(i, v, dt);
            }
        }

        private void ApplyTilt(float offsetX)
        {
            if (tiltVisual == null) return;
            float deg = Mathf.Clamp(offsetX * _settings.JarTiltPerUnit, -_settings.MaxJarTilt, _settings.MaxJarTilt);
            Quaternion rot = Quaternion.Euler(0f, 0f, deg);
            Vector3 pivot = _tiltPivotLocal;
            tiltVisual.localPosition = pivot + rot * (_tiltBaseLocalPosition - pivot);
            tiltVisual.localRotation = rot * _tiltBaseLocalRotation;
        }

        private void Draw()
        {
            for (int r = 0; r < _lines.Length; r++)
            {
                LineRenderer line = _lines[r];
                if (line == null) continue;
                int n = _rope.GetRopePoints(r, _points);
                Transform space = line.transform;
                line.useWorldSpace = false;
                line.positionCount = n;
                for (int k = 0; k < n; k++)
                {
                    Vector3 p = space.InverseTransformPoint(_points[k]);
                    line.SetPosition(k, new Vector3(p.x, p.y, 0f));
                }
            }
        }

        private void HandleBroken(FairyJar _, bool byDash)
        {
            _rope?.ReleaseJar();
            ResetTurns();
            ApplyTilt(0f);
        }

        // Zincir kopmaz: kavanoz ipte düşer (FJB1). Yalnızca dönüş izleyicileri sıfırlanır.
        private void HandleFallStarted(FairyJar _) => ResetTurns();

        // İp noktası için yüzey araması (FJB3): kavanozun katı yüzey maskesi; içinden başlanan yüzey yok sayılır (takılmasın).
        private bool CastSurface(Vector2 from, Vector2 to, out Vector2 point, out Vector2 normal)
        {
            point = default;
            normal = default;
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(_jar.SurfaceMask);
            int count = Physics2D.Linecast(from, to, filter, _castHits);
            float best = float.MaxValue;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                RaycastHit2D h = _castHits[i];
                if (h.collider == null || h.fraction <= 0f || h.collider.transform.IsChildOf(transform)) continue;
                if (h.fraction < best)
                {
                    best = h.fraction;
                    point = h.point;
                    normal = h.normal;
                    found = true;
                }
            }
            return found;
        }

        private void HandleReset(FairyJar _)
        {
            _nextJarPushAt = 0f;
            _rope?.Reset();
            ResetTurns();
            ApplyTilt(0f);
            if (_rope != null) Draw();
        }
    }
}
