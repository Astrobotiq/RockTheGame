using New_Scripts.Player;
using UnityEngine;

namespace New_Scripts.Collectible
{
    /// <summary>
    /// Kavanozun game feel katmanı (docs/superpowers/specs/2026-11-30-fairy-jar-juice-design.md). Yalnızca görsel: cam ezilmesi,
    /// düşerken uzama, dash'te çatlak karesi + yönlü parçalar + kamera itmesi + hak onayı, yüzeye çarpınca toz ve yelpaze.
    /// <see cref="FairyJar"/>'ın kurallarına dokunmaz.
    /// </summary>
    [RequireComponent(typeof(FairyJar))]
    public class FairyJarJuice : MonoBehaviour
    {
        [Tooltip("Ezilip yaylanan cam (Intact altındaki SpriteRenderer).")]
        [SerializeField] private SpriteRenderer glass;
        [SerializeField] private GameObject intactVisual;
        [Tooltip("Cam parçaları (Broken). Patlaması kodla verilir; emisyonu Awake'te kapatılır.")]
        [SerializeField] private ParticleSystem shards;
        [SerializeField] private ParticleSystem lidPiece;

        private static readonly int CrackId = Shader.PropertyToID("_Crack");
        private static readonly int LensOriginId = Shader.PropertyToID("_LensOrigin");

        private FairyJar _jar;
        private PlayerController _player;
        private CameraController _camera;
        private MaterialPropertyBlock _block;
        private Vector3 _glassBaseScale;
        private float _squash;
        private float _squashVelocity;
        private float _fallSpeed;
        private Vector3 _previousPosition;
        private bool _releasePending;
        private float _releaseAt;
        private Vector2 _releaseDirection;

        private FairySettingsSO S => _jar.SettingsAsset;

        private void Awake()
        {
            _jar = GetComponent<FairyJar>();
            _block = new MaterialPropertyBlock();
            if (glass != null) _glassBaseScale = glass.transform.localScale;
            DisableEmission(shards);
            DisableEmission(lidPiece);
        }

        private static void DisableEmission(ParticleSystem ps)
        {
            if (ps == null) return;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false;
        }

        private void OnEnable()
        {
            _jar = GetComponent<FairyJar>();
            _jar.Broken += HandleBroken;
            _jar.Touched += HandleTouched;
            _jar.WasReset += HandleReset;
            _previousPosition = transform.position;
        }

        private void OnDisable()
        {
            _jar.Broken -= HandleBroken;
            _jar.Touched -= HandleTouched;
            _jar.WasReset -= HandleReset;
        }

        /// <summary>İçerideki peri cama çarptı (<see cref="FairyJuice"/>).</summary>
        public void Bump() => _squashVelocity += S.BumpSquashKick;

        private void Update()
        {
            if (_releasePending && Time.unscaledTime >= _releaseAt)
            {
                _releasePending = false;
                Release(_releaseDirection, S.DashConeHalfAngle);
            }

            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            if (dt <= 0f || glass == null) return;

            // Kavanoz fizik adımında hareket eder: kare kare ölçülen hız yumuşatılır, uzama titremesin.
            float speed = (transform.position - _previousPosition).magnitude / dt;
            _previousPosition = transform.position;
            _fallSpeed = Mathf.Lerp(_fallSpeed, speed, 1f - Mathf.Exp(-20f * dt));

            _squashVelocity += (-S.SquashStiffness * _squash - S.SquashDamping * _squashVelocity) * dt;
            _squash += _squashVelocity * dt;

            // Negatif ezilme = dikey uzama.
            float stretch = _jar.State == FairyJarState.Falling ? Mathf.Min(S.MaxFallStretch, _fallSpeed * S.FallStretchPerSpeed) : 0f;
            float q = _squash - stretch;
            glass.transform.localScale = new Vector3(_glassBaseScale.x * (1f + q), _glassBaseScale.y * (1f - 0.8f * q),
                _glassBaseScale.z);
        }

        // Cam içindeki desen kavanozun dünya konumuna göre kayar (mercek). Aynı blok _Crack'i de taşır: önce okunur.
        private void LateUpdate()
        {
            if (glass == null) return;
            glass.GetPropertyBlock(_block);
            _block.SetVector(LensOriginId, transform.position);
            glass.SetPropertyBlock(_block);
        }

        private void HandleTouched(float playerSpeed)
        {
            _squashVelocity += S.TouchSquashKick;
            Rect r = _jar.WorldRect;
            for (int i = 0; i < S.TouchGlints; i++)
            {
                Vector2 p = new Vector2(Random.Range(r.xMin, r.xMax), Random.Range(r.yMin, r.yMax));
                FairyFx.Instance.Burst(S.FxStar, p, (p - r.center) * 1.5f, 0.22f, Random.Range(0.22f, 0.34f) * S.FxSizeScale, Color.white);
            }
        }

        private void HandleBroken(FairyJar _, bool byDash)
        {
            _squash = _squashVelocity = 0f;
            if (glass != null) glass.transform.localScale = _glassBaseScale;
            if (_player == null) _player = FindFirstObjectByType<PlayerController>();

            if (byDash)
            {
                Vector2 dir = _player != null && _player.Velocity.sqrMagnitude > 0.01f ? _player.Velocity.normalized : Vector2.right;
                if (_camera == null) _camera = FindFirstObjectByType<CameraController>();
                if (_camera != null && S.BreakCameraImpulse > 0f) _camera.ShakeImpulse(dir * S.BreakCameraImpulse);

                // Çatlak karesi: cam kısa süre görünür kalır, parçalar hit-stop'tan sonra saçılır.
                _releaseDirection = dir;
                _releaseAt = Time.unscaledTime + S.CrackHold;
                _releasePending = true;
                if (intactVisual != null) intactVisual.SetActive(true);
                SetCrack(1f);

                FairyFx.Instance.RefillStream(S, _jar.WorldRect.center, _player);
                return;
            }

            Vector2 down = _jar.GravityDirectionNow;
            if (_jar.LastBreakOnSurface)
            {
                Dust(down);
                Release(-down, S.ImpactConeHalfAngle);
            }
            else Release(-down, 180f);
        }

        private void Release(Vector2 axis, float halfAngle)
        {
            SetCrack(0f);
            if (intactVisual != null) intactVisual.SetActive(false);
            if (shards == null) return;

            Rect r = _jar.WorldRect;
            // Parçalar bölgenin yerçekimi yönüne düşer.
            ParticleSystem.MainModule main = shards.main;
            float gravity = Mathf.Abs(main.gravityModifier.constant) * (_jar.GravityDirectionNow.y > 0f ? -1f : 1f);
            main.gravityModifier = gravity;

            shards.Play(false);
            EmitShards(r, axis, halfAngle, S.BigShards, S.BigShardSize, 0.8f);
            EmitShards(r, axis, halfAngle, S.SmallShards, S.SmallShardSize, 1.15f);

            if (lidPiece != null)
            {
                ParticleSystem.MainModule lidMain = lidPiece.main;
                lidMain.gravityModifier = gravity;
                lidPiece.Play(false);
                lidPiece.Emit(1);
            }

            for (int i = 0; i < S.BreakGlints; i++)
            {
                Vector2 p = r.center + new Vector2(Random.Range(-0.5f, 0.5f) * r.width, Random.Range(-0.5f, 0.5f) * r.height);
                FairyFx.Instance.Burst(S.FxStar, p, (p - r.center) * 4f, 0.2f, Random.Range(0.28f, 0.52f) * S.FxSizeScale, FairyColors.Cream);
            }
        }

        private void EmitShards(Rect r, Vector2 axis, float halfAngle, int count, Vector2 size, float speedScale)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 dir = FairyJuiceMath.ConeDirection(axis, halfAngle, Random.value);
                var emit = new ParticleSystem.EmitParams
                {
                    applyShapeToPosition = false,
                    position = r.center + new Vector2(Random.Range(-0.3f, 0.3f) * r.width, Random.Range(-0.3f, 0.3f) * r.height),
                    velocity = dir * (Random.Range(S.ShardSpeed.x, S.ShardSpeed.y) * speedScale),
                    startSize = Random.Range(size.x, size.y) * S.FxSizeScale,
                    startLifetime = Random.Range(S.ShardLife.x, S.ShardLife.y),
                    rotation = Random.Range(0f, 360f),
                    angularVelocity = Random.Range(-520f, 520f)
                };
                shards.Emit(emit, 1);
            }
        }

        private void Dust(Vector2 down)
        {
            Rect r = _jar.WorldRect;
            Vector2 surface = r.center + down * (r.height * 0.5f);
            Vector2 along = new Vector2(-down.y, down.x);
            for (int i = 0; i < S.ImpactDust; i++)
            {
                float side = Random.Range(-1f, 1f);
                Vector2 velocity = along * (side * Random.Range(2f, 4.5f)) - down * Random.Range(0.5f, 2f);
                FairyFx.Instance.Burst(S.FxDot, surface + along * (side * r.width * 0.4f), velocity, 0.45f,
                    Random.Range(0.14f, 0.28f) * S.FxSizeScale, FairyColors.Ink);
            }
        }

        private void SetCrack(float amount)
        {
            if (glass == null) return;
            glass.GetPropertyBlock(_block);
            _block.SetFloat(CrackId, amount);
            glass.SetPropertyBlock(_block);
        }

        private void HandleReset(FairyJar _)
        {
            _releasePending = false;
            _squash = _squashVelocity = _fallSpeed = 0f;
            if (glass != null) glass.transform.localScale = _glassBaseScale;
            _previousPosition = transform.position;
            SetCrack(0f);
            FairyFx.ClearIfAny();
        }
    }
}
