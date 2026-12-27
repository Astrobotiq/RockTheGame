using System.Collections.Generic;
using New_Scripts.Player.IFramePauseable;
using New_Scripts.Player.States;
using New_Scripts.Player.Visual;
using UnityEngine;

namespace New_Scripts.Player
{
    /// <summary>
    /// FSM durumlarını dinleyerek TrailRenderer ve Ghost (Afterimage) efektlerini yöneten, obje havuzlama (zero-allocation) kullanan görsel sistem.
    /// Tek vuruşluk efektler (toz, patlama) <see cref="PlayerEffectSettingsSO"/>'dan gelir ve çıktığı yerde kalır.
    /// </summary>
    public class PlayerVFXManager : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private PlayerController playerContext;
        [SerializeField] private SpriteRenderer playerSpriteRenderer;
        [SerializeField] private TrailRenderer movementTrail;

        [Header("Ghost (Afterimage) Settings")]
        [SerializeField] private GameObject ghostPrefab;
        [SerializeField] private float ghostSpawnRate = 0.05f; 
        [SerializeField] private float ghostDuration = 0.5f; 
        [SerializeField] private Color ghostColor = new Color(0.5f, 0.5f, 1f, 0.5f);

        [Header("Tek vuruşluk efektler")]
        [SerializeField] private PlayerEffectSettingsSO effects;

        // Artık kullanılmıyor (eski iz, dash kopyaları ve üç toz); silmek Player.prefab'ı değiştirir.
        [Header("Dust Particles (kullanılmıyor)")]
        [SerializeField] private ParticleSystem runDust;
        [SerializeField] private ParticleSystem jumpDust;
        [SerializeField] private ParticleSystem landDust;

        /// <summary>Multiplayer ve kayıt hayaleti aynı efektlerin gölgesini çizmek için okur.</summary>
        public PlayerEffectSettingsSO Effects => effects;
        public TrailRenderer MovementTrail => movementTrail;

        // Obje Havuzlama listesi.
        private List<GhostAfterimage> ghostPool = new List<GhostAfterimage>();
        private float ghostSpawnTimer;
        
        private Transform staticGhostContainer;

        // Sapanla yere çarpınca hemen ardından gelen iniş tozu çarpmanın üstüne binmesin (sn).
        private const float SlamLandMute = 0.1f;

        private ParticleEffectPool effectPool;
        private PlayerAnimationController playerAnimation;
        private float runTimer;
        private float skidTimer;
        private float skidDirection;
        private float floorSlamTime = float.NegativeInfinity;

        // Her hareket kendi izini çizer; öncekinin sönmesi sürerken başlayan ona bağlanmaz.
        private readonly Dictionary<PaperTrailStyle, List<PaperTrail>> paperTrails = new Dictionary<PaperTrailStyle, List<PaperTrail>>();
        private readonly List<PaperCopy> paperCopies = new List<PaperCopy>();
        private PaperTrail activeTrail;
        private PaperTrailStyle activeStyle;
        private float copyTimer;
        private int copyCount;
        private bool HasPaperTrails => effects != null && effects.TrailMaterial != null;

        private void Awake()
        {
            GameObject containerObj = new GameObject("Ghost_Pool_Container");
            staticGhostContainer = containerObj.transform;
            effectPool = new ParticleEffectPool(staticGhostContainer);
            playerAnimation = playerContext.GetComponentInChildren<PlayerAnimationController>(true);
        }

        private void OnEnable() => playerContext.Respawned += PlayRespawn;
        private void OnDisable() => playerContext.Respawned -= PlayRespawn;

        private void OnDestroy()
        {
            foreach (List<PaperTrail> pool in paperTrails.Values)
                foreach (PaperTrail trail in pool) trail.Dispose();
            foreach (PaperCopy copy in paperCopies) copy.Dispose();
        }

        private void Update()
        {
            HandleTrailEffect();
            HandleGroundDust();
        }

        // LateUpdate: Animator bu karenin sprite'ını yazdıktan sonra; dash izi bir önceki pozu kopyalamasın.
        private void LateUpdate()
        {
            if (HasPaperTrails) HandlePaperTrails();
            else HandleGhostEffect();
        }

        /// <summary>Koşu adımı ve ani dönüş tozu: yerdeyken aralıklarla.</summary>
        private void HandleGroundDust()
        {
            if (effects == null) return;
            runTimer -= Time.deltaTime;
            skidTimer -= Time.deltaTime;

            float velocityX = playerContext.Velocity.x;
            if (playerAnimation != null && playerAnimation.IsSkidding)
            {
                // Kayma sürerken hız işaret değiştirir; toz kaymanın başladığı yönde kalır.
                if (skidDirection == 0f) skidDirection = Mathf.Sign(velocityX);
                runTimer = effects.RunInterval;
                if (skidTimer > 0f) return;
                skidTimer = effects.SkidInterval;
                Play(effects.Skid, Feet + new Vector2(skidDirection * 0.35f, 0f), PlayerEffectMath.OnSurface(Up, skidDirection));
                return;
            }

            skidDirection = 0f;
            if (runTimer > 0f || !playerContext.IsInNormalGround || Mathf.Abs(velocityX) <= 0.1f) return;
            runTimer = effects.RunInterval;
            float back = -Mathf.Sign(velocityX);
            Play(effects.Run, Feet + new Vector2(back * 0.15f, 0f), PlayerEffectMath.OnSurface(Up, back));
        }

        /// <summary>Havaya girişin efekti; efekti olmayan türlerde bir şey yapmaz.</summary>
        public void PlayAirEntry(AirEntryKind kind)
        {
            if (effects == null) return;
            Vector2 velocity = playerContext.Velocity;
            switch (kind)
            {
                case AirEntryKind.Jump:
                case AirEntryKind.Hyper:
                    Play(effects.Jump, Feet, PlayerEffectMath.OnSurface(Up));
                    break;
                case AirEntryKind.WallJump:
                {
                    float wall = -Mathf.Sign(velocity.x);
                    Play(effects.WallJump, WallPoint(wall, 0.35f), PlayerEffectMath.OnSurface(new Vector2(-wall, 0f)));
                    break;
                }
                case AirEntryKind.Wallbounce:
                {
                    // Patlama duvarın içine değil, gidişin tersine (aşağı ve dışarı) açılır.
                    float wall = -Mathf.Sign(velocity.x);
                    Play(effects.Wallbounce, WallPoint(wall, 0.5f) - new Vector2(wall * 0.2f, 0f),
                        PlayerEffectMath.Along(new Vector2(-wall * 0.42f, -0.91f * Up.y)));
                    break;
                }
                case AirEntryKind.SwingRelease:
                case AirEntryKind.SpiralRelease:
                    Play(effects.GrappleRelease, BodyCenter, PlayerEffectMath.Along(-velocity));
                    break;
            }
        }

        public void PlayLand(float fallSpeed)
        {
            if (effects == null || Time.time - floorSlamTime < SlamLandMute) return;
            Play(fallSpeed >= effects.HardLandSpeed ? effects.HardLand : effects.SoftLand, Feet, PlayerEffectMath.OnSurface(Up));
        }

        /// <summary>Dash çıkışı: patlama gidişin tersine açılır.</summary>
        public void PlayDash(Vector2 direction)
        {
            if (effects != null) Play(effects.Dash, BodyCenter, PlayerEffectMath.Along(-direction));
        }

        public void PlaySlingshotLaunch(Vector2 direction)
        {
            if (effects != null) Play(effects.SlingshotLaunch, BodyCenter, PlayerEffectMath.Along(-direction));
        }

        /// <summary>Sapan uçuşu bir yüzeye çarptı: toz o yüzeye oturur.</summary>
        public void PlaySlingshotSlam(Vector2 direction)
        {
            if (effects == null) return;
            bool floorIsDown = Up.y > 0f;
            bool floor = playerContext.IsGrounded, ceiling = playerContext.IsTouchingCeiling;
            Vector2 surface = PlayerEffectMath.HitSurface(direction, playerContext.IsTouchingLeftWall, playerContext.IsTouchingRightWall,
                floorIsDown ? floor : ceiling, floorIsDown ? ceiling : floor);

            Vector2 point;
            if (surface.x != 0f) point = WallPoint(surface.x, 0.9f);
            else if (surface == -Up)
            {
                point = Feet;
                floorSlamTime = Time.time;
            }
            else point = Feet + Up * playerContext.PlayerCollider.bounds.size.y;
            Play(effects.SlingshotSlam, point, PlayerEffectMath.OnSurface(-surface));
        }

        private void PlayRespawn()
        {
            if (effects != null) Play(effects.Respawn, BodyCenter, PlayerEffectMath.OnSurface(Up));
        }

        private Vector2 Up => new Vector2(0f, playerContext.GravitySign);

        private Vector2 Feet
        {
            get
            {
                Bounds bounds = playerContext.PlayerCollider.bounds;
                return (Vector2)bounds.center - Up * bounds.extents.y;
            }
        }

        private Vector2 BodyCenter => Feet + Up * effects.BodyCenterHeight;

        /// <summary>Duvar yüzeyinde, ayaktan <paramref name="height"/> yukarıda. Duvar zıplaması duvara değmeden de olur (WallJumpCheckDistance).</summary>
        private Vector2 WallPoint(float wall, float height)
        {
            Bounds bounds = playerContext.PlayerCollider.bounds;
            float distance = bounds.extents.x;
            RaycastHit2D hit = Physics2D.Raycast(bounds.center, new Vector2(wall, 0f), distance + playerContext.Stats.WallJumpCheckDistance,
                playerContext.GroundLayerMask);
            if (hit.collider != null) distance = hit.distance;
            return Feet + new Vector2(wall * distance, 0f) + Up * height;
        }

        private void Play(ParticleSystem prefab, Vector2 position, Quaternion rotation) =>
            effectPool.Play(prefab, position, rotation);

        private void HandleTrailEffect()
        {
            bool shouldTrail = !HasPaperTrails &&
                               (playerContext.CurrentState is SwingingState || 
                                playerContext.CurrentState is DualSwingingState || 
                                playerContext.CurrentState is DashState ||
                                // Spiral çıkışı (SP8): fren tutma süresince iz kesilmez, hızlanmanın sebebi görünür kalır.
                                playerContext.CurrentState is NormalState { IsInAirBrakeHold: true });
            
            if (movementTrail.emitting != shouldTrail)
            {
                movementTrail.emitting = shouldTrail;
            }
        }

        /// <summary>Şu anki hareketin izi; izi yoksa null.</summary>
        private PaperTrailStyle CurrentTrailStyle()
        {
            switch (playerContext.CurrentState)
            {
                case DashState:
                    return effects.DashTrail;
                case SlingshotState { IsLaunching: true }:
                case NormalState { IsSlingshotFlight: true }:
                    return effects.SlingshotTrail;
                case SwingingState:
                case DualSwingingState:
                // Spiral çıkışı (SP8): fren tutma süresince iz kesilmez, hızlanmanın sebebi görünür kalır.
                case NormalState { IsInAirBrakeHold: true }:
                    return effects.SwingTrail;
                case NormalState { IsOnGround: false } air:
                    float up = playerContext.Velocity.y * playerContext.GravitySign;
                    if (air.LastEntry == AirEntryKind.LaunchPad && up > 0f) return air.IsDashLaunchFlight ? effects.LaunchPadDashTrail : effects.LaunchPadTrail;
                    // Hız koşuya düşünce hyper bitmiştir; uzun düşüşte iz sürmesin.
                    if (air.LastEntry == AirEntryKind.Hyper && air.IsHyperFlight
                        && Mathf.Abs(playerContext.Velocity.x) > playerContext.Stats.MaxRun * 1.02f) return effects.HyperTrail;
                    // Normal düşüş MaxFall'da durur; üstü hızlı düşüştür (stick aşağı ya da aşağı dash).
                    bool fastFall = -up > playerContext.Stats.MaxFall * 1.02f && !air.IsWallSliding;
                    return fastFall ? effects.FastFallTrail : null;
                default:
                    return null;
            }
        }

        /// <summary>Kâğıt izler ve gövde kopyaları (Efekt Stüdyosu). Hit-stop'ta donar; ölüm ve ışınlanmada nokta eklenmez.</summary>
        private void HandlePaperTrails()
        {
            if (!playerContext.IsPaused)
            {
                PaperTrailStyle style = CurrentTrailStyle();
                if (style != activeStyle)
                {
                    activeStyle = style;
                    activeTrail = style != null ? RentTrail(style) : null;
                    copyTimer = style != null ? style.CopyInterval * 0.35f : 0f;
                    copyCount = 0;
                }
                if (activeTrail != null)
                {
                    // Gövdenin ara değerlenmiş (çizilen) konumu; fizik konumu kareler arasında sıçrar.
                    Vector2 bodyOffset = BodyCenter - playerContext.PlayerRigidbody.position;
                    activeTrail.Add((Vector2)playerContext.transform.position + bodyOffset, Time.deltaTime);
                    HandleBodyCopies();
                }
            }

            float age = HitStopEvents.IsActive ? 0f : Time.deltaTime;
            foreach (List<PaperTrail> pool in paperTrails.Values)
            {
                foreach (PaperTrail trail in pool)
                {
                    if (!trail.IsAlive) continue;
                    // Bu karede eklenen uç henüz yaşlanmaz: oyuncunun yanındaki genişlik kare hızına bağlı olmasın.
                    trail.Age(age, trail == activeTrail);
                    trail.Rebuild();
                }
            }
            foreach (PaperCopy copy in paperCopies)
                if (copy.IsAlive) copy.Age(age);
        }

        private void HandleBodyCopies()
        {
            if (activeStyle.CopyInterval <= 0f || effects.TrailCopyMaterial == null) return;
            if (activeStyle.CopyLimit > 0 && copyCount >= activeStyle.CopyLimit) return;
            copyTimer -= Time.deltaTime;
            if (copyTimer > 0f || playerContext.Velocity.magnitude < PaperTrail.SlowSpeed) return;

            copyTimer = activeStyle.CopyInterval;
            RentCopy().Show(playerSpriteRenderer, activeStyle.CopyColor(copyCount), activeStyle.CopySeconds);
            copyCount++;
        }

        private PaperTrail RentTrail(PaperTrailStyle style)
        {
            if (!paperTrails.TryGetValue(style, out List<PaperTrail> pool)) paperTrails[style] = pool = new List<PaperTrail>();
            foreach (PaperTrail trail in pool)
                if (!trail.IsAlive) return trail;
            var created = new PaperTrail(staticGhostContainer, style, effects.TrailMaterial, "Player", -3);
            pool.Add(created);
            return created;
        }

        private PaperCopy RentCopy()
        {
            foreach (PaperCopy copy in paperCopies)
                if (!copy.IsAlive) return copy;
            var created = new PaperCopy(staticGhostContainer, effects.TrailCopyMaterial, "Player", -4);
            paperCopies.Add(created);
            return created;
        }

        private void HandleGhostEffect()
        {
            if (playerContext.CurrentState is DashState)
            {
                ghostSpawnTimer -= Time.deltaTime;
                if (ghostSpawnTimer <= 0f)
                {
                    SpawnGhost();
                    ghostSpawnTimer = ghostSpawnRate;
                }
            }
        }

        private void SpawnGhost()
        {
            GhostAfterimage ghost = null;
            for (int i = 0; i < ghostPool.Count; i++)
            {
                if (!ghostPool[i].gameObject.activeSelf)
                {
                    ghost = ghostPool[i];
                    break;
                }
            }

            if (ghost == null)
            {
                GameObject newGhost = Instantiate(ghostPrefab, staticGhostContainer);
                ghost = newGhost.GetComponent<GhostAfterimage>();
                ghostPool.Add(ghost);
            }

            ghost.Initialize(
                playerSpriteRenderer.sprite, 
                playerSpriteRenderer.transform.position, 
                playerSpriteRenderer.transform.rotation, 
                ghostDuration, 
                ghostColor,
                playerSpriteRenderer.flipX,
                playerSpriteRenderer.flipY,
                playerSpriteRenderer.transform.lossyScale
            );
        }
    }
}