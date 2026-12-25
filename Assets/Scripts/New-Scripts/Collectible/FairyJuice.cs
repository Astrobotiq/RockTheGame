using New_Scripts.Player;
using New_Scripts.Player.IFramePauseable;
using UnityEngine;

namespace New_Scripts.Collectible
{
    /// <summary>
    /// Perinin game feel katmanı. Yalnızca görsel çocuğu (<see cref="Collectible.VisualObject"/>) oynatır; kök (collider) ve
    /// kurallar <see cref="Fairy"/>'de kalır. Kavanozda düzensiz atılma ve atalet; kavanoz dışında kanat pulları (prefab'daki
    /// TrailRenderer kapatılır); uçuşta yıldız ve uzama; boşta nefes alan
    /// yörünge ve oyuncuyu fark edip hoplama; toplanınca patlama; yeniden doğmadan önce toplanan yıldızlar ve "pop".
    /// </summary>
    [RequireComponent(typeof(Fairy), typeof(Collectible))]
    public class FairyJuice : MonoBehaviour
    {
        private Fairy _fairy;
        private Collectible _collectible;
        private Transform _visual;
        private FairyJarJuice _jarJuice;
        private PlayerController _player;
        private Vector3 _baseScale;
        private Vector3 _basePosition;
        private float _flakeIn;
        private int _flakeIndex;
        private float _flakeAlpha = 1f;

        private Vector2 _offset;
        private Vector2 _offsetVelocity;
        private Vector2 _dartTarget;
        private float _dartIn;
        private Vector2 _previousRoot;

        private float _flightTime;
        private float _sparkIn;
        private bool _spent;
        private float _popTime = -1f;
        private float _respawnAt = -1f;
        private bool _gathered;
        private float _hopPhase;

        private Transform _ghost;
        private SpriteRenderer[] _ghostRenderers;
        private float _ghostTime;

        private static readonly Color FlakeRed = new Color32(0xFC, 0x1E, 0x00, 0xFF);
        private static readonly Color FlakeYellow = new Color32(0xFF, 0xC4, 0x00, 0xFF);
        private static readonly int InGlassId = Shader.PropertyToID("_InGlass");
        private SpriteRenderer _body;
        private MaterialPropertyBlock _bodyBlock;

        private FairySettingsSO S => _fairy.SettingsAsset;

        private void Awake()
        {
            _fairy = GetComponent<Fairy>();
            _collectible = GetComponent<Collectible>();
            GameObject visual = _collectible.VisualObject;
            if (visual == null || visual == gameObject) return; // Görsel çocuk yoksa juice yok.

            _visual = visual.transform;
            _baseScale = _visual.localScale;
            _basePosition = _visual.localPosition;
            if (visual.TryGetComponent(out TrailRenderer strip)) strip.enabled = false; // yerini kanat pulları aldı
            _jarJuice = GetComponentInParent<FairyJarJuice>(true);
            Transform body = _visual.Find("Body");
            if (body != null) _body = body.GetComponent<SpriteRenderer>();
            _bodyBlock = new MaterialPropertyBlock();

            _fairy.Released += HandleReleased;
            _fairy.Respawned += HandleRespawned;
            _fairy.WasReset += HandleReset;
            _fairy.RespawnScheduled += HandleCollected;
        }

        private void OnDestroy()
        {
            if (_fairy != null)
            {
                _fairy.Released -= HandleReleased;
                _fairy.Respawned -= HandleRespawned;
                _fairy.WasReset -= HandleReset;
                _fairy.RespawnScheduled -= HandleCollected;
            }
            DestroyGhost();
        }

        // Fairy.Awake'in durumu kurmuş olması için Start.
        private void Start() => SetInGlass(_body, _fairy.State == FairyState.InJar);

        private void OnEnable() => _previousRoot = transform.position;

        // Cam içi ve serbest hâlin renk takımı farklı (FairyBody shader'ı).
        private void SetInGlass(SpriteRenderer body, bool inGlass)
        {
            if (body == null) return;
            body.GetPropertyBlock(_bodyBlock);
            _bodyBlock.SetFloat(InGlassId, inGlass ? 1f : 0f);
            body.SetPropertyBlock(_bodyBlock);
        }

        private void OnDisable() => DestroyGhost();

        private void LateUpdate()
        {
            if (_visual == null) return;
            float dt = _fairy.UsesUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            TickGhost(dt);

            Vector2 root = transform.position;
            Vector2 moved = root - _previousRoot;
            _previousRoot = root;

            Vector2 offsetLocal = Vector2.zero;
            Vector2 stretch = Vector2.one;
            switch (_fairy.State)
            {
                case FairyState.InJar:
                    offsetLocal = TickInJar(dt, moved);
                    break;
                case FairyState.Flying:
                    stretch = TickFlight(dt, root);
                    break;
                case FairyState.Live:
                    offsetLocal = TickLive(dt, root);
                    break;
            }

            float pop = 1f;
            if (_popTime >= 0f)
            {
                _popTime += dt;
                float t = S.RespawnPopTime > 0f ? _popTime / S.RespawnPopTime : 1f;
                pop = FairyJuiceMath.PopScale(t);
                if (t >= 1f) _popTime = -1f;
            }

            _visual.localPosition = _basePosition + (Vector3)offsetLocal;
            _visual.localScale = new Vector3(_baseScale.x * stretch.x * pop, _baseScale.y * stretch.y * pop, _baseScale.z);

            TickGather();
            TickFlakes(dt);
        }

        // Kavanozun içinde pul yok; uçuşta ve serbest yörüngede.
        private void TickFlakes(float dt)
        {
            bool emits = _fairy.State == FairyState.Flying
                         || (_fairy.State == FairyState.Live && !_collectible.IsCollected);
            if (!emits || _body == null || !_body.isVisible || S.FlakeSize <= 0f || HitStopEvents.IsActive) return;
            _flakeIn -= dt;
            if (_flakeIn > 0f) return;
            _flakeIn = CollectFxMath.FlakeInterval;
            _flakeIndex++;
            Color color = _flakeIndex % 2 != 0 ? FlakeRed : FlakeYellow;
            color.a = _flakeAlpha;
            FairyFx.Instance.Flake(S.FxFlake, _visual.position, _flakeIndex, CollectFxMath.FlakeLife * S.FlakeLifeScale,
                S.FlakeSize, color, _fairy.UsesUnscaledTime);
        }

        // Kavanoz içinde: düzensiz aralıkla yeni noktaya atılır; kavanoz hareket edince geride kalır, sınırda cama çarpar.
        private Vector2 TickInJar(float dt, Vector2 movedWorld)
        {
            if (dt <= 0f) return _offset;
            _dartIn -= dt;
            if (_dartIn <= 0f)
            {
                _dartIn = Random.Range(S.DartInterval.x, S.DartInterval.y);
                _dartTarget = new Vector2(Random.Range(-S.DartRadius, S.DartRadius), Random.Range(-S.DartRadius, S.DartRadius * 0.5f));
            }

            _offset -= (Vector2)transform.InverseTransformVector(movedWorld) * S.DartInertia;
            FairyJuiceMath.Spring(ref _offset, ref _offsetVelocity, _dartTarget, S.DartStiffness, S.DartDamping, dt);

            if (_offset.magnitude > S.DartMaxOffset)
            {
                _offset = _offset.normalized * S.DartMaxOffset;
                float speed = _offsetVelocity.magnitude;
                _offsetVelocity *= -0.6f;
                if (speed > 0.4f && _jarJuice != null) _jarJuice.Bump();
            }
            return _offset;
        }

        private Vector2 TickFlight(float dt, Vector2 root)
        {
            _flightTime += dt;
            _sparkIn -= dt;
            if (_sparkIn <= 0f && dt > 0f)
            {
                _sparkIn = S.FlightSparkInterval;
                FairyFx.Instance.Burst(S.FxStar, root + Random.insideUnitCircle * 0.12f, Vector2.zero, 0.3f, 0.26f * S.FxSizeScale, FairyColors.Light);
            }

            _flakeAlpha = _spent && S.FlightDuration > 0f ? 1f - Mathf.Clamp01(_flightTime / S.FlightDuration) : 1f;

            if (!_spent || _flightTime > 0.3f) return Vector2.one;
            return new Vector2(1f / S.EscapeStretch, S.EscapeStretch);
        }

        // Toplanabilir peri: yörünge nefes alır, oyuncu yaklaşınca hoplar. Collider yolu değişmez.
        private Vector2 TickLive(float dt, Vector2 root)
        {
            if (_collectible.IsCollected) return Vector2.zero;

            Vector2 world = Vector2.zero;
            Transform target = _fairy.Target;
            if (target != null)
            {
                Vector2 radial = root - (Vector2)target.position;
                world += radial * (S.OrbitBreath * Mathf.Sin(Time.time * 3f));
            }

            if (_player == null) _player = FindFirstObjectByType<PlayerController>();
            if (_player != null && Vector2.Distance(_player.transform.position, root) < S.NoticeRadius)
            {
                _hopPhase += dt * 14f;
                world.y += Mathf.Abs(Mathf.Sin(_hopPhase)) * S.HopHeight;
            }
            else _hopPhase = 0f;

            return transform.InverseTransformVector(world);
        }

        private void HandleReleased(bool spent)
        {
            SetInGlass(_body, _fairy.State == FairyState.InJar);
            _spent = spent;
            _flightTime = 0f;
            _sparkIn = 0f;
            _offset = _offsetVelocity = _dartTarget = Vector2.zero;
            _visual.localPosition = _basePosition;
            _flakeAlpha = 1f;
        }

        private void HandleCollected(float respawnSeconds)
        {
            Vector2 at = transform.position;
            _respawnAt = Time.time + respawnSeconds;
            _gathered = false;

            SpawnGhost(at);
            FairyFx fx = FairyFx.Instance;
            fx.Ring(S.FxRing, at, 0.22f, 2.6f, FairyColors.Yellow); // FxSizeScale yok: büyüyünce oyuncunun yüzünü kapatıyor
            for (int i = 0; i < 8; i++)
            {
                Vector2 dir = FairyJuiceMath.ConeDirection(Vector2.up, 180f, i / 8f);
                fx.Burst(S.FxStar, at, dir * 6f, 0.28f, 0.46f * S.FxSizeScale, i % 2 == 0 ? FairyColors.Light : FairyColors.Cream);
            }

            if (_player == null) _player = FindFirstObjectByType<PlayerController>();
            fx.RefillStream(S, at, _player);
        }

        // Görselin kopyası: büyüyerek söner (asıl görseli Collectible hemen gizler).
        private void SpawnGhost(Vector2 at)
        {
            DestroyGhost();
            if (S.CollectPopTime <= 0f || S.FxStar == null) return;
            GameObject copy = Instantiate(_visual.gameObject, at, Quaternion.identity);
            copy.name = "FairyGhost";
            foreach (TrailRenderer trail in copy.GetComponentsInChildren<TrailRenderer>(true)) Destroy(trail);
            copy.transform.localScale = _visual.lossyScale;
            copy.SetActive(true);
            _ghost = copy.transform;
            Transform ghostBody = _ghost.Find("Body"); // Instantiate özellik bloğunu taşımaz
            if (ghostBody != null) SetInGlass(ghostBody.GetComponent<SpriteRenderer>(), false);
            _ghostRenderers = copy.GetComponentsInChildren<SpriteRenderer>(true);
            foreach (SpriteRenderer r in _ghostRenderers) r.sortingLayerName = FairyFx.SortingLayerName; // oyuncunun üstünde
            _ghostTime = 0f;
        }

        private void TickGhost(float dt)
        {
            if (_ghost == null) return;
            _ghostTime += dt;
            float t = Mathf.Clamp01(_ghostTime / S.CollectPopTime);
            _ghost.localScale = Vector3.Scale(_baseScale, transform.lossyScale) * Mathf.Lerp(1f, S.CollectPopScale, t);
            foreach (SpriteRenderer r in _ghostRenderers)
            {
                Color c = r.color;
                c.a = 1f - t * t;
                r.color = c;
            }
            if (t >= 1f) DestroyGhost();
        }

        private void DestroyGhost()
        {
            if (_ghost == null) return;
            Destroy(_ghost.gameObject);
            _ghost = null;
        }

        private void TickGather()
        {
            if (_respawnAt < 0f || _gathered || _respawnAt - Time.time > S.RespawnGatherTime) return;
            _gathered = true;
            float time = Mathf.Max(0.05f, _respawnAt - Time.time);
            for (int i = 0; i < 7; i++)
            {
                float angle = i * Mathf.PI * 2f / 7f;
                Vector2 from = (Vector2)transform.position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 1.6f;
                FairyFx.Instance.Mote(S.FxStar, from, transform, from, 0f, time, 0.3f * S.FxSizeScale, 0.4f, FairyColors.Light);
            }
        }

        private void HandleRespawned()
        {
            _respawnAt = -1f;
            _popTime = 0f;
        }

        // Ölüm / kavanoz sıfırlaması: hiçbir efekt yok, yalnızca temizlik.
        private void HandleReset()
        {
            SetInGlass(_body, _fairy.State == FairyState.InJar);
            _respawnAt = -1f;
            _popTime = -1f;
            _offset = _offsetVelocity = _dartTarget = Vector2.zero;
            _previousRoot = transform.position;
            _visual.localPosition = _basePosition;
            _visual.localScale = _baseScale;
            _flakeAlpha = 1f;
            DestroyGhost();
        }
    }
}
