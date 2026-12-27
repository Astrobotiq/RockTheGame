using UnityEngine;
using New_Scripts.Pause;
using New_Scripts.Player.States;

namespace New_Scripts.Player.Visual
{
    /// <summary>
    /// Karakterin hareket durumlarını (hız, havada olma, dikey hız vb.) ve 
    /// özel state durumlarını (dash, swinging, wall climbing) Animator bileşenine aktaran, 
    /// aynı zamanda yönelimine göre sprite görselini çeviren animasyon kontrolcüsü.
    /// </summary>
    [DefaultExecutionOrder(50)] // PlayerController'ın Update'inden sonra: dash ve zıplama aynı karede Animator'a ulaşır.
    public class PlayerAnimationController : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private PlayerController playerController;
        [SerializeField] private Animator animator;

        [Header("Sprite Flipping")]
        [SerializeField] private bool flipSpriteBasedOnDirection = true;
        [SerializeField] private SpriteRenderer spriteRenderer;

        // Animator parametre hash değerleri (Performans optimizasyonu için)
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int VerticalVelocityHash = Animator.StringToHash("VerticalVelocity");
        private static readonly int IsSwingingHash = Animator.StringToHash("IsSwinging");
        private static readonly int IsDashingHash = Animator.StringToHash("IsDashing");
        private static readonly int IsWallClimbingHash = Animator.StringToHash("IsWallClimbing");
        private static readonly int IsWallSlidingHash = Animator.StringToHash("IsWallSliding");
        private static readonly int DashTriggerHash = Animator.StringToHash("DashTrigger");
        private static readonly int DashPoseHash = Animator.StringToHash("DashPose");
        private static readonly int IsGravityFlippingHash = Animator.StringToHash("IsGravityFlipping");

        private static readonly int JumpTriggerHash = Animator.StringToHash("JumpTrigger");
        private static readonly int IsHopHash = Animator.StringToHash("IsHop");
        private static readonly int HopPhaseHash = Animator.StringToHash("HopPhase");
        private static readonly int JumpChainHash = Animator.StringToHash("JumpChain");
        private static readonly int SwingPhaseHash = Animator.StringToHash("SwingPhase");

        private static readonly int IsWallTiredHash = Animator.StringToHash("IsWallTired");
        private static readonly int ClimbPhaseHash = Animator.StringToHash("ClimbPhase");

        private static readonly int IsSlingGatheringHash = Animator.StringToHash("IsSlingGathering");
        private static readonly int IsSlingingHash = Animator.StringToHash("IsSlinging");
        private static readonly int SlingPhaseHash = Animator.StringToHash("SlingPhase");
        private static readonly int SlingReleaseTriggerHash = Animator.StringToHash("SlingReleaseTrigger");

        private static readonly int IsDuckingHash = Animator.StringToHash("IsDucking");
        private static readonly int DuckPhaseHash = Animator.StringToHash("DuckPhase");
        private static readonly int IsSkiddingHash = Animator.StringToHash("IsSkidding");
        private static readonly int IsOnLedgeHash = Animator.StringToHash("IsOnLedge");
        private static readonly int IsPushingHash = Animator.StringToHash("IsPushing");
        private static readonly int IdleFidgetHash = Animator.StringToHash("IdleFidget");

        /// <summary>Stick bu büyüklüğü aşınca bekleme kesilir: drift sayılmaz, hafif bilinçli itme sayılır.</summary>
        public const float FidgetStickDeadzone = 0.15f;

        private PlayerGravityVisual _gravityVisual;
        private Transform _squash;
        private PlayerSquash _squashComponent;
        private JumpChain _chain;
        private Vector2 _squashBase;
        private PlayerSquashSettingsSO _squashSettings;
        // Sapan: izlenen durum, sapan boyunca kilitli bakış yönü (flipX) ve gövdenin eğimi.
        private SlingshotState _sling;
        private bool? _slingFlip;
        private float _leanElevation;
        // Sapandan çıkılan hava durumu: eğim yalnız onun içinde yumuşak döner, yerine başka durum gelince (respawn da) sıfır.
        private IPlayerState _leanState;

        /// <summary>Kol çizimi omzu gövdeyle birlikte eğer (ArmVisual).</summary>
        public SlingAnimMath.ShoulderLean ShoulderLean { get; private set; }
        // Duvar pozu: yön (0 = duvarda değil), tırmanma mı kayma mı, yorgun mu ve duvardan çıkılan fizik adımı.
        private int _wallDirection;
        private bool _wallClimbing;
        private bool _wallTired;
        private float _wallExitFixedTime = -1f;
        private float _climbPhase;
        private float _duckTime;
        private SkidDetector _skid;
        /// <summary>Dönüş kayması sürüyor; toz efekti okur.</summary>
        public bool IsSkidding => _skid.Active;
        // Yerde duvarı itme yönü (0 = itmiyor) ve uçurum kenarında bakılan yön (0 = kenarda değil), BA6.
        private int _pushDirection;
        private int _ledgeDirection;
        private readonly IdleFidgetTimer _fidgets = new IdleFidgetTimer();
        private bool _wasDashing;
        private int _dashPose;
        private float _jumpFixedTime = -1f;
        // Yerinde zıplama (BA8): sürdüğü havadaki durum (null = yok) ve kalkış platformunun verdiği yatay hız.
        private NormalState _hop;
        private float _hopBoostX;
        private float _swingPhase = SwingAnimMath.ForwardBottom;

        /// <summary>Bekleme zamanlaması (süreleri testler kısaltır).</summary>
        public IdleFidgetTimer IdleFidgets => _fidgets;
        /// <summary>Bekleme seçimi ve aralığı için 0..1 sayı (testler sabitler).</summary>
        public System.Func<float> FidgetRandom = () => Random.value;
        /// <summary>Oynayan bekleme hareketi ve 0..1 ilerlemesi; kollar (KL3, KL4, KL7) buradan okur.</summary>
        public IdleFidget CurrentFidget => _fidgets.Current;
        public float FidgetProgress => _fidgets.Current == IdleFidget.None || _fidgets.Duration <= 0f
            ? 0f
            : Mathf.Clamp01(_fidgets.Elapsed / _fidgets.Duration);

        private void Awake()
        {
            _gravityVisual = GetComponentInParent<PlayerGravityVisual>();

            // Eğer inspector üzerinden atanmamışlarsa otomatik olarak bulmaya çalış
            if (playerController == null)
            {
                playerController = GetComponentInParent<PlayerController>() ?? GetComponent<PlayerController>();
            }

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>() ?? GetComponent<Animator>();
            }

            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>() ?? GetComponent<SpriteRenderer>();
            }

            OutlineMaskFix.Apply(spriteRenderer);
            ReadFidgetDurations();

            var squash = GetComponentInParent<PlayerSquash>();
            if (squash != null)
            {
                _squashComponent = squash;
                _squash = squash.transform;
                _squashBase = _squash.localPosition;
                _squashSettings = squash.Settings;
            }

            // Awake/OnDestroy: ölüyken (obje kapalı) yön dönse de bakış yönü kaymasın.
            if (playerController != null)
            {
                playerController.GravityChanged += OnGravityChanged;
                playerController.Jumped += OnJumped;
                playerController.Respawned += OnRespawned;
            }
        }

        // Süre klipten: klip yeniden üretilince zamanlayıcı da uyar.
        private void ReadFidgetDurations()
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;
            foreach (var clip in animator.runtimeAnimatorController.animationClips)
            {
                if (clip.name == "barda-bekleme-bakinma") _fidgets.SetDuration(IdleFidget.LookAround, clip.length);
                else if (clip.name == "barda-bekleme-tac") _fidgets.SetDuration(IdleFidget.Crown, clip.length);
                else if (clip.name == "barda-bekleme-esneme") _fidgets.SetDuration(IdleFidget.Yawn, clip.length);
            }
        }

        private void OnDestroy()
        {
            if (playerController == null) return;
            playerController.GravityChanged -= OnGravityChanged;
            playerController.Jumped -= OnJumped;
            playerController.Respawned -= OnRespawned;
        }

        // Doğuş tek karede de bitebilir: Update'ten izlenmez.
        private void OnRespawned() => _chain.Break();

        private void OnJumped(JumpKind kind)
        {
            if (animator == null) return;
            int foot = _chain.Jump(kind, playerController.IsDucking);
            animator.SetInteger(JumpChainHash, foot);
            // Seri klibi yerinde zıplamadan önce gelir.
            if (foot == 0) StartHop(kind);
            else
            {
                _hop = null;
                animator.SetBool(IsHopHash, false);
                // İniş ezmesinin üstüne yazar ve kendi yumuşak esnemesini verir.
                if (_squashComponent != null) _squashComponent.Squash(_squashSettings.SeriesJump);
            }
            animator.SetTrigger(JumpTriggerHash);
            _jumpFixedTime = Time.fixedTime;
            _leanElevation = 0f;
        }

        // Yerden zıplamada yüzey hızı olaydan önce Velocity'ye eklidir, coyote'ta henüz değil (NormalState).
        private void StartHop(JumpKind kind)
        {
            var physics = playerController.PhysicsHandler;
            var surface = kind == JumpKind.Coyote ? physics.LastMovingSurface : physics.CurrentMovingSurface;
            _hopBoostX = surface is { JumpBoostMultiplier: > 0f }
                ? surface.SurfaceVelocity.x * surface.JumpBoostMultiplier
                : 0f;
            float groundVelocityX = playerController.Velocity.x - (kind == JumpKind.Ground ? _hopBoostX : 0f);
            _hop = JumpClipMath.Pick(kind, playerController.IsDucking, StickX, groundVelocityX) == JumpClip.Hop
                ? playerController.CurrentState as NormalState
                : null;
            animator.SetBool(IsHopHash, _hop != null);
        }

        // İniş, dash, kanca, duvar, sapan ve launch pad (yeni NormalState) durumu değiştirerek bitirir.
        private void UpdateHop(float upSpeed)
        {
            if (_hop != null && (playerController.CurrentState != _hop || _hop.IsOnGround
                                 || !JumpClipMath.KeepsHop(StickX, playerController.Velocity.x - _hopBoostX)))
                _hop = null;
            animator.SetBool(IsHopHash, _hop != null);
            animator.SetFloat(HopPhaseHash, JumpClipMath.HopPhase(upSpeed, playerController.Stats.JumpSpeed));
        }

        // Animator Update ile LateUpdate arasında çalışır: o karede alınmayan tetik sonradan oynamasın.
        private void LateUpdate()
        {
            if (animator == null) return;
            animator.ResetTrigger(JumpTriggerHash);
            animator.ResetTrigger(SlingReleaseTriggerHash);
        }

        // Yeniden doğuşta (obje yeniden açılınca) eğim kalmaz.
        private void OnEnable()
        {
            _sling = null;
            _slingFlip = null;
            _leanElevation = 0f;
            ShoulderLean = default;
            _duckTime = 0f;
            _hop = null;
            _chain.Break();
            _skid = default;
            _pushDirection = 0;
            _ledgeDirection = 0;
            _fidgets.Reset();
            if (_squash == null) return;
            _squash.localRotation = Quaternion.identity;
            _squash.localPosition = new Vector3(_squashBase.x, _squashBase.y, _squash.localPosition.z);
        }

        // Görsel kök 180° dönünce X aynalanır; aynı karede flipX çevrilir ki bakış yönü (dash yönü) korunsun.
        /// <summary>Gövdenin yatay ölçeği (esneme ve çömelme); çizilen omuz bunu izler.</summary>
        public float BodyWidth => _squash != null ? _squash.localScale.x : 1f;

        // Görsel kök sabitlik süresi dolmadan dönmez: o ana kadar sprite eski yönünde kalır, oyunun bakışı hemen döner.
        private int ShownSign => _gravityVisual != null ? _gravityVisual.ShownSign : playerController.GravitySign;

        private void OnGravityChanged(int sign)
        {
            bool pending = sign != ShownSign;
            bool wasPending = playerController.FlipPending;
            playerController.FlipPending = pending;
            if (spriteRenderer != null)
            {
                bool gameplay = playerController.GameplayFlipX ?? spriteRenderer.flipX ^ wasPending;
                if (!pending) spriteRenderer.flipX = !gameplay;
                if (pending || playerController.GameplayFlipX.HasValue) playerController.GameplayFlipX = !gameplay;
            }
            if (_slingFlip is { } slingFlip) _slingFlip = !slingFlip;
            _hop = null;
            _chain.Break();
        }

        private void Update()
        {
            if (playerController == null || animator == null) return;

            UpdateChain();
            UpdateWallPose();
            UpdateSling();
            UpdatePush();
            HandleSpriteFlipping(); // sallanma fazı güncel bakış yönünü okur
            UpdateAnimatorParameters();
        }

        /// <summary>
        /// PlayerController'dan güncel durum ve hız verilerini çekip Animator'a yansıtır.
        /// </summary>
        private void UpdateAnimatorParameters()
        {
            // Temel Hareket Parametreleri
            float horizontalSpeed = Mathf.Abs(playerController.Velocity.x);
            animator.SetFloat(SpeedHash, horizontalSpeed);
            // Zıplamadan sonraki ilk fizik adımına kadar zemin sensörü (coyote'da hız da) henüz eski.
            bool justJumped = Time.fixedTime == _jumpFixedTime;
            animator.SetBool(IsGroundedHash, !justJumped && playerController.IsGrounded);
            // Yerçekimine göre dikey hız: + = yerçekimine karşı (yükseliyor).
            float upSpeed = justJumped
                ? playerController.Stats.JumpSpeed
                : playerController.Velocity.y * playerController.GravitySign;
            animator.SetFloat(VerticalVelocityHash, upSpeed);
            UpdateHop(upSpeed);

            // Gelişmiş State/Yetenek Parametreleri (Gelecekteki animasyon genişletmeleri için)
            var currentState = playerController.CurrentState;
            bool isDashing = currentState is DashState;

            // Dash yeni başladığında Trigger tetikle
            if (isDashing && !_wasDashing)
            {
                animator.SetTrigger(DashTriggerHash);
            }
            // Takla sırasında tüketilemeyen tetik, dash bittikten sonra oynamasın.
            else if (!isDashing && _wasDashing)
            {
                animator.ResetTrigger(DashTriggerHash);
            }
            // Çıkış karesi de son yönde kalsın diye dash bitince yazılmaz. Gövde ekranda duruşuna göre (ShownSign) çizilir.
            if (isDashing)
            {
                _dashPose = DashAnimMath.Pose(playerController.Velocity.x, playerController.Velocity.y * ShownSign,
                    playerController.IsGrounded, _wasDashing ? _dashPose : 0);
                animator.SetInteger(DashPoseHash, _dashPose);
            }
            _wasDashing = isDashing;

            bool isSwinging = currentState is SwingingState || currentState is DualSwingingState;
            animator.SetBool(IsSwingingHash, isSwinging);
            UpdateSwingPhase(isSwinging);
            animator.SetBool(IsDashingHash, isDashing);
            UpdateWallParameters();
            UpdateDuckAndSkid(justJumped);
            animator.SetBool(IsPushingHash, _pushDirection != 0);
            UpdateLedge(justJumped);
            animator.SetBool(IsGravityFlippingHash, _gravityVisual != null && _gravityVisual.IsFlipping);
            UpdateIdleFidget(justJumped);
        }

        // Girdi PlayerController'ın okuduğu aynı kaynaktan: bu kare (order 50) parametre 0 olur, Animator aynı karede keser.
        private void UpdateIdleFidget(bool justJumped)
        {
            bool blocked = justJumped
                           || playerController.IsPaused // respawn, ölüm ve ceza donması, yarış sayacı, hit-stop
                           || PauseManager.BlocksGameplay
                           || !LedgeAnimMath.IsStill(playerController.IsInNormalGround, playerController.IsDucking,
                               StickX, playerController.Velocity.x) // oda geçişi de NormalState değildir
                           || _ledgeDirection != 0 || _pushDirection != 0
                           || (_gravityVisual != null && _gravityVisual.IsFlipping)
                           || HasInput();
            animator.SetInteger(IdleFidgetHash, (int)_fidgets.Step(blocked, Time.deltaTime, FidgetRandom));
        }

        private bool HasInput()
        {
            var input = playerController.Input;
            if (input == null) return false;
            const float deadzone = FidgetStickDeadzone * FidgetStickDeadzone;
            return input.LeftStick.sqrMagnitude > deadzone || input.RightStick.sqrMagnitude > deadzone
                   || input.IsJumpPressed || input.IsJumpHeld || input.IsDashPressed
                   || input.IsLeftTriggerHeld || input.IsRightTriggerHeld
                   || input.IsLeftBumperHeld || input.IsRightBumperHeld;
        }

        private void UpdateDuckAndSkid(bool justJumped)
        {
            bool ducking = playerController.IsDucking;
            animator.SetBool(IsDuckingHash, ducking);
            animator.SetFloat(DuckPhaseHash, DuckAnimMath.Time(_duckTime));
            _duckTime = ducking ? _duckTime + Time.deltaTime : 0f;

            // Velocity zemine göre: hareketli platformun taşıması içinde değil.
            var stats = playerController.Stats;
            int stick = StickX;
            animator.SetBool(IsSkiddingHash, _skid.Step(playerController.IsInNormalGround && !ducking && !justJumped,
                stick, playerController.Velocity.x, stats.MaxRun, Time.deltaTime));
        }

        private int StickX => playerController.Input == null
            ? 0
            : RunMath.MoveX(playerController.Input.LeftStick.x, playerController.Stats.MoveXThreshold);

        private bool OnGroundNow => Time.fixedTime != _jumpFixedTime && playerController.IsInNormalGround;

        // Zıplama bu karede olduysa (tamponlu dahil) OnJumped çoktan çalıştı ve yer teması sayılmaz.
        private void UpdateChain()
        {
            var state = playerController.CurrentState;
            if (state is DashState or SwingingState or DualSwingingState or SlingshotState
                    or PlayerTransitionState or NormalState { LastEntry: AirEntryKind.LaunchPad })
                _chain.Break();
            else if (!playerController.IsPaused)
                _chain.Step(OnGroundNow, state is ClimbState, Time.deltaTime);
        }

        private void UpdatePush()
        {
            var physics = playerController.PhysicsHandler;
            _pushDirection = LedgeAnimMath.PushDirection(OnGroundNow && !playerController.IsDucking, StickX,
                physics.IsTouchingLeftWall, physics.IsTouchingRightWall, playerController.Velocity.x);
        }

        // Sorgu yalnız hareketsizken; yön bakıştan (sırtı dönükken arka nokta boşta kalır, oynamaz).
        private void UpdateLedge(bool justJumped)
        {
            int direction = 0;
            if (!justJumped && LedgeAnimMath.IsStill(playerController.IsInNormalGround, playerController.IsDucking,
                    StickX, playerController.Velocity.x))
            {
                int facing = playerController.FacingDirection.x < 0f ? -1 : 1;
                if (LedgeAnimMath.Probe(playerController.PhysicsHandler, playerController.PlayerRigidbody.position,
                        facing, playerController.GravitySign, _ledgeDirection == facing))
                    direction = facing;
            }
            _ledgeDirection = direction;
            animator.SetBool(IsOnLedgeHash, direction != 0);
        }

        private void UpdateWallPose()
        {
            var state = playerController.CurrentState;
            bool climbing = state is ClimbState;
            if (climbing || state is NormalState { IsWallSliding: true })
            {
                _wallDirection = playerController.PhysicsHandler.ClingingWallDirection;
                _wallClimbing = climbing;
                _wallTired = climbing && playerController.UIController.IsStaminaWarning
                             && !WallAnimMath.IsClimbMoving(AlongWall);
                _wallExitFixedTime = -1f;
                return;
            }
            if (_wallDirection == 0) return;

            // Bumper bırakılınca kayma ancak sonraki fizik adımında başlar: o ana kadar duvar pozu kalır, düşüş pozu
            // ve sırt dönme bir kare görünmez. Zıplama, climb hop ve diğer durumlar pozu anında bitirir.
            if (_wallExitFixedTime < 0f) _wallExitFixedTime = Time.fixedTime;
            bool pending = Time.fixedTime == _wallExitFixedTime && Time.fixedTime != _jumpFixedTime
                           && state is NormalState { IsOnGround: false } && AlongWall <= WallAnimMath.StillSpeed
                           && RunMath.MoveX(playerController.Input.LeftStick.x, playerController.Stats.MoveXThreshold)
                           == _wallDirection; // stick duvara basmıyorsa kayma gelmeyecek
            if (!pending) _wallDirection = 0;
        }

        // Duvara göre hız (hareketli duvarın taşıması Velocity'de yok), + = karakterin yukarısı.
        private float AlongWall => playerController.Velocity.y * playerController.GravitySign;

        private void UpdateWallParameters()
        {
            bool climbing = _wallDirection != 0 && _wallClimbing;
            animator.SetBool(IsWallClimbingHash, climbing);
            animator.SetBool(IsWallSlidingHash, _wallDirection != 0 && !_wallClimbing);
            animator.SetBool(IsWallTiredHash, climbing && _wallTired);

            _climbPhase = climbing
                ? WallAnimMath.AdvanceClimbPhase(_climbPhase, AlongWall, Time.deltaTime)
                : 0f;
            animator.SetFloat(ClimbPhaseHash, _climbPhase);
        }

        // Gerilme ve uçuş karesini durumun kendi sayacı sürer (süre değişince animasyon uyar, hit-stop'ta durur).
        private void UpdateSling()
        {
            var state = playerController.CurrentState;
            var sling = state as SlingshotState;
            animator.SetBool(IsSlingGatheringHash, sling is { IsLaunching: false });
            animator.SetBool(IsSlingingHash, sling is { IsLaunching: true });
            if (sling != null)
            {
                animator.SetFloat(SlingPhaseHash, sling.IsLaunching
                    ? SlingAnimMath.FlightTime(sling.PhaseProgress)
                    : SlingAnimMath.GatherTime(sling.PhaseProgress));
            }
            else if (_sling is { Completed: true } && state is NormalState { IsOnGround: false })
            {
                animator.SetTrigger(SlingReleaseTriggerHash);
            }
            if (sling == null && _sling != null) _leanState = state is NormalState { IsSlingshotFlight: true } ? state : null;
            _sling = sling;

            if (_squashSettings == null) return;
            if (sling != null)
            {
                Vector2 direction = sling.LaunchDirection;
                _leanElevation = sling.IsLaunching
                    ? SlingAnimMath.Elevation(direction.x, direction.y, _squashSettings.SlingLeanMaxDegrees)
                    : 0f;
            }
            // Yalnız havada dikleşir; yer, duvar, dash, kanca, respawn ve oda geçişinde hemen dik.
            else if (state == _leanState && state is NormalState { IsOnGround: false, IsWallSliding: false } && _wallDirection == 0)
            {
                _leanElevation = SlingAnimMath.Return(_leanElevation, _squashSettings.SlingLeanMaxDegrees,
                    _squashSettings.SlingLeanReturnSeconds, Time.deltaTime);
            }
            else
            {
                _leanElevation = 0f;
            }
        }

        private void UpdateSwingPhase(bool isSwinging)
        {
            Vector2? left = playerController.LeftAnchor, right = playerController.RightAnchor;
            if (!isSwinging || (left ?? right) is not { } anchor)
            {
                _swingPhase = SwingAnimMath.ForwardBottom;
            }
            else
            {
                if (left.HasValue && right.HasValue) anchor = (left.Value + right.Value) * 0.5f;
                bool facingLeft = spriteRenderer != null && (spriteRenderer.flipX ^ (playerController.GravitySign < 0));
                _swingPhase = SwingAnimMath.Phase((Vector2)playerController.PlayerRigidbody.position - anchor,
                    playerController.Velocity, playerController.Stats.CoreGravity, playerController.GravitySign,
                    facingLeft ? -1 : 1, _swingPhase);
            }
            animator.SetFloat(SwingPhaseHash, _swingPhase);
        }

        /// <summary>
        /// Karakterin girdi veya hız yönüne göre sprite görselini sola/sağa çevirir. Duvar pozunda gövde duvara bakar;
        /// oynanışın bakış yönü (dash yönü, duvar seçimi) stick'i izlemeye devam eder.
        /// </summary>
        private void HandleSpriteFlipping()
        {
            if (!flipSpriteBasedOnDirection || spriteRenderer == null) return;

            bool pending = ShownSign != playerController.GravitySign;
            bool flip = ResolveFlip(playerController.GameplayFlipX ?? spriteRenderer.flipX ^ playerController.FlipPending);
            playerController.FlipPending = pending;
            bool onWall = _wallDirection != 0;
            // Sapanda gövde fırlatış yönüne bakar ve sapan boyunca stick'le dönmez.
            if (_sling != null)
            {
                float x = _sling.LaunchDirection.x;
                if (Mathf.Abs(x) > SlingAnimMath.FacingDeadZone) _slingFlip = FlipFor(x < 0f);
                else _slingFlip ??= spriteRenderer.flipX;
            }
            else _slingFlip = null;

            playerController.GameplayFlipX = onWall || _slingFlip.HasValue || pending ? flip : (bool?)null;
            if (onWall) flip = FlipFor(_wallDirection < 0);
            else if (_pushDirection != 0) flip = FlipFor(_pushDirection < 0);
            else if (_slingFlip is { } slingFlip) flip = slingFlip;
            flip ^= pending;
            spriteRenderer.flipX = flip;

            PlaceSquash(onWall || _pushDirection != 0, flip);
        }

        // Squash'ın konumunu yalnız burası yazar: duvar kaydırması (BA3, itmede BA6) ve sapan eğimi (BA4).
        private void PlaceSquash(bool onWall, bool flip)
        {
            if (_squash == null) return;
            var position = new Vector2(onWall
                ? WallAnimMath.SquashOffsetX(flip ? -1 : 1, spriteRenderer.transform.localPosition.x)
                : _squashBase.x, _squashBase.y);
            float angle = SlingAnimMath.Angle(_leanElevation, flip ^ (ShownSign < 0));
            if (angle != 0f) position = SlingAnimMath.RotateAround(position, _squashSettings.SlingLeanPivot, angle);
            ShoulderLean = angle == 0f ? default : new SlingAnimMath.ShoulderLean(
                (_gravityVisual != null ? _gravityVisual.transform.localRotation : Quaternion.identity) * _squashSettings.SlingLeanPivot,
                angle, _squashSettings.SlingLeanMaxDegrees, _squashSettings.SlingLeanShoulderPull);
            _squash.localRotation = Quaternion.Euler(0f, 0f, angle);
            _squash.localPosition = new Vector3(position.x, position.y, _squash.localPosition.z);
        }

        private bool ResolveFlip(bool current)
        {
            // Spiral motoru çalışırken yön spinden gelir (CCW sağ, CW sol); stick ve hız turda sürekli dönerdi.
            if (playerController.SpiralFacingSign != 0)
            {
                return FlipFor(playerController.SpiralFacingSign < 0);
            }

            float horizontalInput = 0f;
            if (playerController.Input != null)
            {
                horizontalInput = playerController.Input.LeftStick.x;
            }

            // Girdi varsa girdiye göre, yoksa anlık hıza göre yön belirle
            if (Mathf.Abs(horizontalInput) > 0.01f) return FlipFor(horizontalInput < 0f);
            if (Mathf.Abs(playerController.Velocity.x) > 0.01f) return FlipFor(playerController.Velocity.x < 0f);
            return current;
        }

        private bool FlipFor(bool left) => left ^ (playerController.GravitySign < 0);
    }
}
