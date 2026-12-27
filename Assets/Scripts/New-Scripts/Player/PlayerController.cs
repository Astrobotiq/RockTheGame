using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using New_Scripts.Gravity;
using New_Scripts.LevelChange;
using UnityEngine;
using New_Scripts.Player.IFramePauseable;
using New_Scripts.Player.States;
using New_Scripts.Player.UI;
using New_Scripts.Player.Visual;

namespace New_Scripts.Player
{
    public enum ActiveArm
    {
        None,
        Left,
        Right,
        Both
    }

    /// <summary>
    /// Karakterin temel fizik bilesenlerini barindiran, girdi okuyan ve FSM gecislerini koordine eden ana baglam sinifi.
    /// Tum bagimli degerleri merkezi ScriptableObject (PlayerStatsSO) uzerinden okur.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class PlayerController : MonoBehaviour, IFramePausable, IPlayerTransitionable
    {
        [Header("Data")] public PlayerStatsSO Stats;
        [SerializeField] private PlayerVibrationSettingsSO vibrationSettings;
        public PlayerVibrationSettingsSO VibrationSettings => vibrationSettings;

        [Header("System References")] [SerializeField]
        private NodeDetector nodeDetector;

        [SerializeField] private KinematicPhysicsHandler physicsHandler;
        [SerializeField] private PlayerUIController uiController;
        [SerializeField] private PlayerColorController colorController;
        [SerializeField] private PlayerAudioController audioController;
        [SerializeField] private PlayerVFXManager vfxManager;
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Header("Visual References")] [SerializeField]
        private ArmController leftArm;

        [SerializeField] private ArmController rightArm;
        [SerializeField] private PlayerSquash squash;

        [Header("Environment Settings")] [SerializeField]
        private LayerMask groundLayerMask;

        [SerializeField] private LayerMask grappleLayerMask;

        [SerializeField] private LayerMask deathLayerMask;

        // --- Core Components ---
        public Rigidbody2D PlayerRigidbody { get; private set; }
        public BoxCollider2D PlayerCollider { get; private set; }
        public IInputReader Input { get; private set; }
        public float JumpBufferTimer { get; private set; }
        public SpriteRenderer SpriteRenderer => spriteRenderer;
        
        public Vector2 Velocity { get; set; }

        // --- Accessors ---
        public KinematicPhysicsHandler PhysicsHandler => physicsHandler;
        public ArmController LeftArm => leftArm;
        public ArmController RightArm => rightArm;
        public PlayerSquash Squash => squash;
        public PlayerColorController ColorController => colorController;
        public PlayerUIController UIController => uiController;
        public PlayerAudioController Audio => audioController;
        public PlayerVFXManager VFX => vfxManager;
        public LayerMask GroundLayerMask => groundLayerMask;
        public LayerMask DeathLayerMask => deathLayerMask;

        /// <summary>
        /// Duvar pozu sprite'ı duvara çevirirken oynanışın bakış yönü burada tutulur (flipX karşılığı); diğer zamanlarda
        /// null ve bakış yönü flipX'ten okunur. PlayerAnimationController yazar.
        /// </summary>
        public bool? GameplayFlipX { get; set; }

        /// <summary>Yerçekimi döndü ama görsel takla henüz başlamadı: sprite eski yönünde. PlayerAnimationController yazar;
        /// hayalete ve kayda giden flipX bununla çevrilir.</summary>
        public bool FlipPending { get; set; }

        public Vector2 FacingDirection
        {
            get
            {
                if (SpriteRenderer != null)
                {
                    // Ters yerçekiminde görsel kök 180° döner (X de aynalanır), flipX bunu telafi eder.
                    return (GameplayFlipX ?? SpriteRenderer.flipX) ^ (GravitySign < 0) ? Vector2.left : Vector2.right;
                }
                return Vector2.right;
            }
        }

        // --- Sensor Data ---
        public bool IsGrounded => physicsHandler.IsGrounded;
        public bool IsTouchingLeftWall => physicsHandler.IsTouchingLeftWall;
        public bool IsTouchingRightWall => physicsHandler.IsTouchingRightWall;
        public bool IsTouchingCeiling => physicsHandler.IsTouchingCeiling;

        // --- State Management ---
        public IPlayerState CurrentState { get; private set; }
        /// <summary>Normal hareket durumunda ve yerde (kanca, duvar, dash değil). Yer/hava durumlarının nasıl
        /// bölündüğünden bağımsız soru (yer-hava-birlestirme-plani.md Aşama 2).</summary>
        public bool IsInNormalGround => CurrentState is NormalState { IsOnGround: true };
        /// <summary>Normal hareket durumunda ve havada (kanca, duvar, dash değil).</summary>
        public bool IsInNormalAir => CurrentState is NormalState { IsOnGround: false };
        /// <summary>Ham nokta atamak sabit anchor demektir: o kolun izlenen node'u silinir.
        /// Hareketli node'a tutunmak için <see cref="AttachAnchor"/> (docs/hareketli-node-tasarimi.md).</summary>
        public Vector2? LeftAnchor
        {
            get => _leftAnchor;
            set { _leftAnchor = value; LeftAnchorNode = null; _leftAnchorDelta = Vector2.zero; _leftSimulatedVelocity = Vector2.zero; RefreshAutoTarget(); }
        }
        public Vector2? RightAnchor
        {
            get => _rightAnchor;
            set { _rightAnchor = value; RightAnchorNode = null; _rightAnchorDelta = Vector2.zero; _rightSimulatedVelocity = Vector2.zero; RefreshAutoTarget(); }
        }
        /// <summary>Anchor'ın izlediği node; sabit anchor'da null.</summary>
        public Transform LeftAnchorNode { get; private set; }
        public Transform RightAnchorNode { get; private set; }

        private Vector2? _leftAnchor;
        private Vector2? _rightAnchor;
        private Vector2 _leftAnchorDelta;
        private Vector2 _rightAnchorDelta;
        // Node'un fizik gövdesi ve gövdeye göre konumu: interpolation açık node'un Transform'u adımlar arasında
        // düzgün değişmez, gürültülü kayma ataletle büyüyüp titreme yapar; konum gövdenin fizik pozundan okunur.
        private Rigidbody2D _leftNodeBody;
        private Rigidbody2D _rightNodeBody;
        private Vector2 _leftNodeLocal;
        private Vector2 _rightNodeLocal;
        // Test/tasarım aracı: yerinde duran node'un bırakışta verdiği sahte hız (Nodes.SimulatedNodeVelocity)
        private Vector2 _leftSimulatedVelocity;
        private Vector2 _rightSimulatedVelocity;

        private float? _leftRopeLength;
        private float? _rightRopeLength;

        /// <summary>Çift kancada kolun ip boyu, başka durumlarda null. Yalnızca görsel okur.</summary>
        public float? ArmRopeLength(ActiveArm arm) => arm == ActiveArm.Left ? _leftRopeLength : _rightRopeLength;

        internal void SetArmRopeLengths(float? left, float? right)
        {
            _leftRopeLength = left;
            _rightRopeLength = right;
        }

        /// <summary>Tutorial'ın dash yardımı: doluysa dash 8 yöne yuvarlanmak yerine bu noktaya gider (oda 10 kelebeği).</summary>
        public Vector2? DashAssistPoint { get; set; }
        public bool HasDashCharge { get; private set; } = true;
        public bool CanSlingshot { get; private set; } = true;
        public bool CanWallClimb { get; private set; } = true;
        public float CurrentWallStamina { get; private set; }
        
        public float ActiveSpeedMultiplier { get; set; } = 1f;

        /// <summary>Yerçekimi işareti: +1 aşağı (varsayılan), −1 yukarı. Tek doğruluk kaynağı; dikey hesaplar bununla çarpılır.</summary>
        public int GravitySign { get; private set; } = 1;

        /// <summary>Yerçekimi yönü değişince yeni işaretle tetiklenir (görsel ve testler için).</summary>
        public event Action<int> GravityChanged;

        /// <summary>
        /// Yerçekimi işaretini değiştirir; hıza dokunmaz. ±1 dışını reddeder, aynı değerde bir şey yapmaz.
        /// </summary>
        public void SetGravitySign(int sign)
        {
            if (sign != 1 && sign != -1)
            {
                Debug.LogError($"SetGravitySign: geçersiz işaret {sign}; yalnızca +1/-1.", this);
                return;
            }
            if (sign == GravitySign) return;

            GravitySign = sign;
            ApplyDuckBox(); // ayak tarafı yerçekimiyle döner
            if (physicsHandler != null)
            {
                physicsHandler.GravitySign = sign;
                physicsHandler.RefreshSensors();
            }
            GravityChanged?.Invoke(sign);
        }

        // --- Çömelme (KH6) ---

        /// <summary>Küçük kutu: ayak sabit, boy <see cref="PlayerStatsSO.DuckHeightRatio"/> katı. Kanca ve nişan
        /// noktası (gövde konumu) yerinde kalır.</summary>
        public bool IsDucking { get; private set; }

        private Vector2 _standSize;
        private Vector2 _standOffset;

        public void Duck()
        {
            if (IsDucking) return;
            IsDucking = true;
            ApplyDuckBox();
            if (squash == null) return;
            squash.SetPose(squash.Settings.DuckPose);
            squash.Squash(squash.Settings.DuckEnter);
        }

        /// <summary>Üstte yer varsa kalkar; ayaktaysa (ya da kalktıysa) true. <paramref name="stretch"/> yerden kalkışın esnemesi.</summary>
        public bool TryUnduck(bool stretch = false)
        {
            if (!IsDucking) return true;
            if (!CanStandAt(PlayerRigidbody.position)) return false;
            StandUp();
            if (stretch && squash != null) squash.Squash(squash.Settings.DuckExit);
            return true;
        }

        /// <summary>Gövde <paramref name="position"/>'da olsaydı ayakta kutu sığar mıydı.</summary>
        public bool CanStandAt(Vector2 position) => !physicsHandler.OverlapsSolid(position + _standOffset, _standSize);

        private void StandUp()
        {
            IsDucking = false;
            ApplyDuckBox();
            if (squash != null) squash.SetPose(Vector2.one);
        }

        private void ApplyDuckBox()
        {
            if (_standSize == Vector2.zero) return; // Awake'ten önce
            float height = _standSize.y * (IsDucking ? Stats.DuckHeightRatio : 1f);
            var box = (BoxCollider2D)PlayerCollider;
            box.size = new Vector2(_standSize.x, height);
            box.offset = _standOffset - new Vector2(0f, (_standSize.y - height) * 0.5f * GravitySign);
        }

        /// <summary>Spiral motoru çalışırken sprite'ın baktığı yön: +1 sağ (CCW), −1 sol (CW), 0 = kilit yok.</summary>
        public int SpiralFacingSign { get; set; }

        /// <summary>Spiral motoru çalışırken kameranın çerçevelediği çapa; null = motor çalışmıyor (docs/spiral-kamera-plani.md).</summary>
        public Vector2? SpiralCameraAnchor { get; set; }

        /// <summary>Spiral motoru çalışırken ip uzunluğu (dönüş dairesinin yarıçapı); kamera için.</summary>
        public float SpiralCameraRadius { get; set; }

        /// <summary>Sapan gerilmesinde ve fırlatışında kameranın göstereceği varış noktası; sapan yoksa null.</summary>
        public Vector2? SlingCameraTarget { get; set; }

        /// <summary>Sapanın birim fırlatış yönü (<see cref="SlingCameraTarget"/> ile birlikte dolu).</summary>
        public Vector2? SlingCameraDirection { get; set; }

        // Yönü bölgelerden türetir; sahneye elle eklenmesi gerekmesin diye Awake'te kurulur.
        private GravityZoneTracker _gravityTracker;

        // --- Hit Stop & Frame Pause ---
        private bool _isPaused;
        // _isPaused hem hit-stop'ta hem respawn'da true; zıplama buffer'ı yalnızca hit-stop'ta yazılır.
        private bool _isRespawning;
        /// <summary>Respawn ya da hitstop sırasında true; oyuncu girdi ve fizik işlemez.</summary>
        public bool IsPaused => _isPaused;
        /// <summary>Ölüm ya da ceza doğuşu bitti (<see cref="OnEndRespawn"/>).</summary>
        public event Action Respawned;
        private Vector2 _velocityCache;

        // --- Events ---
        public static event System.Action<Vector3> OnHighImpact;
        public static event System.Action OnStaminaWarning;

        private void Awake()
        {
            PlayerRigidbody = GetComponent<Rigidbody2D>();
            PlayerCollider = GetComponent<BoxCollider2D>();
            Input = GetComponent<IInputReader>();
            
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            _standSize = ((BoxCollider2D)PlayerCollider).size;
            _standOffset = PlayerCollider.offset;
            PlayerRigidbody.bodyType = RigidbodyType2D.Kinematic;
            if (!TryGetComponent(out _gravityTracker)) _gravityTracker = gameObject.AddComponent<GravityZoneTracker>();
            CurrentWallStamina = Stats.ClimbMaxStamina;
            ResetWallSlideTime();
            SwingGear.Configure(Stats.SwingGearScales, Stats.SwingGearDefault);

            TransitionToState(new NormalState(this, Vector2.zero, AirEntry.Fall()));
        }

        private void OnEnable()
        {
            HitStopEvents.HitStopStarted += OnPauseStarted;
            HitStopEvents.HitStopEnded += OnPauseEnded;
        }

        private void OnDisable()
        {
            HitStopEvents.HitStopStarted -= OnPauseStarted;
            HitStopEvents.HitStopEnded -= OnPauseEnded;
            NotifyReleased(ActiveArm.Left);
            NotifyReleased(ActiveArm.Right);
        }

        private void Update()
        {
            if (_isRespawning || New_Scripts.Pause.PauseManager.BlocksGameplay) return;

            // Hit-stop sırasında basılan zıplama kaybolmaz; buffer fizik adımında azalır, donma boyunca azalmaz.
            if (Input.IsJumpPressed)
                JumpBufferTimer = Stats.JumpBufferDuration;
            if (Input.IsDashPressed)
                DashBufferTimer = Stats.DashBufferTime;

            if (_isPaused) return;

            CurrentState?.UpdateState();
        }

        /// <summary>Durum bu adımın hızını belirledikten sonra, hareket çözülmeden hemen önce.</summary>
        public event Action BeforeMove;

        // Bir adımda bundan uzun yer değiştirme ışınlanmadır (oda yerleştirme gibi), hareket sayılmaz.
        private const float MaxFixedStep = 2f;
        private Vector2 _stepStart;
        private bool _hasStepStart;

        /// <summary>
        /// Son fizik adımında gövdenin gerçek yer değiştirmesi; fizik adımından sonra (tetikleyici geri çağrılarında)
        /// anlamlıdır. false: bilinmiyor (hit-stop, respawn, oda geçişi, ışınlanma).
        /// </summary>
        public bool TryGetFixedStep(out Vector2 step)
        {
            step = PlayerRigidbody.position - _stepStart;
            if (_hasStepStart && CurrentState is not PlayerTransitionState && step.sqrMagnitude <= MaxFixedStep * MaxFixedStep)
                return true;
            step = Vector2.zero;
            return false;
        }

        private void FixedUpdate()
        {
            // Durum mantığından önce: sallanma ve tırmanma gövde konumunu kendileri de yazar.
            _stepStart = PlayerRigidbody.position;
            _hasStepStart = !_isPaused && CurrentState is not PlayerTransitionState;
            if (_isPaused) return;

            // Bu adımdaki durum mantığı buffer'ı hâlâ görür; süre kare hızından bağımsız.
            if (JumpBufferTimer > 0f)
                JumpBufferTimer = Mathf.Max(0f, JumpBufferTimer - Time.fixedDeltaTime);
            if (DashBufferTimer > 0f)
                DashBufferTimer = Mathf.Max(0f, DashBufferTimer - Time.fixedDeltaTime);
            if (_dashRefillCooldownTimer > 0f)
                _dashRefillCooldownTimer = Mathf.Max(0f, _dashRefillCooldownTimer - Time.fixedDeltaTime);

            _gravityTracker.Refresh();
            RefreshMovingAnchors();
            ReleaseUngrabbableNodes();
            RefreshAutoTarget();
            TickAutoAimLock();
            // Kanca, duvar, dash: ayakta durulur; yalnızca üstte yer yoksa küçük kutu korunur.
            if (IsDucking && CurrentState is not NormalState) TryUnduck();
            CurrentState?.FixedUpdateState();

            // 2. FSM'in hesapladığı teorik hızı bir delta mesafeye çevirip handler'a veriyoruz.
            // Handler, çarpışmaları çözüp objeyi hareket ettirdikten sonra "Gerçekten ulaştığım hız bu" diyerek gerçeği FSM'e geri döndürür.
            // Kose duzeltmesi yalnizca serbest hareketde (hava, dash); ip ve duvar durumlarinda kaydirma yok.
            bool isDashing = CurrentState is DashState;
            float ceilingCorrection = isDashing || IsInNormalAir ? Stats.CeilingCornerCorrection : 0f;
            float dashCorrection = isDashing ? Stats.DashCornerCorrection : 0f;
            BeforeMove?.Invoke();
            Velocity = physicsHandler.Move(Velocity * Time.fixedDeltaTime, ceilingCorrection, dashCorrection);
            // Adımın sonunda: bu adımda biten dash sıradaki adımda bir adım eski okunur; hit-stop'ta sayılmaz.
            _sinceDashEnd += Time.fixedDeltaTime;
        }

        // --- Dash kaydı (dash'li pad, docs/dash-pad-plani.md) ---

        private Vector2 _endedDashDirection;
        private float _sinceDashEnd = float.PositiveInfinity;

        /// <summary>Dash kendi süresi dolarak bitti.</summary>
        public void RecordDashEnd(Vector2 direction)
        {
            _endedDashDirection = direction;
            _sinceDashEnd = 0f;
        }

        public void ClearDashRecord() => _sinceDashEnd = float.PositiveInfinity;

        /// <summary>Süren dash (geçen süre 0) ya da kaydı silinmemiş son dash'in yönü ve bitişinden geçen süre.</summary>
        public bool TryGetRecentDash(out Vector2 direction, out float sinceEnd)
        {
            if (CurrentState is DashState dash)
            {
                direction = dash.Direction;
                sinceEnd = 0f;
                return true;
            }

            direction = _endedDashDirection;
            sinceEnd = _sinceDashEnd;
            return !float.IsPositiveInfinity(sinceEnd);
        }

        public void TransitionToState(IPlayerState newState)
        {
            // Kanca, sapan, duvar, dash, oda geçişi: normal hareketten çıkmak biten dash'in kaydını siler.
            if (newState is not NormalState) ClearDashRecord();
            CurrentState?.ExitState();
            CurrentState = newState;
            CurrentState?.EnterState();
        }

        // --- Grapple & Core Actions ---

        public bool TryCastGrapple(Vector2 direction, out Vector2 hitPoint)
        {
            return TryCastGrapple(direction, out hitPoint, out _);
        }

        public bool TryCastGrapple(Vector2 direction, out Vector2 hitPoint, out Transform node)
        {
            return nodeDetector.TryFindBestNode(direction, PlayerRigidbody.position, out hitPoint, out node);
        }

        // --- Assisted nişan (docs/otomatik-nisan-plani.md) ---

        /// <summary>Oyuncu assisted modu seçti mi.</summary>
        public bool IsAssistedAim => GameplaySettingsSO.Instance.NodeAimMode == NodeAimMode.Auto;

        /// <summary>
        /// Assisted modda boştaki kolun tutunacağı nokta; normal modda, iki kol bağlıyken ya da aday yokken null.
        /// Fizik adımında ve anchor değişince hesaplanır; işaret de atış da bu değeri okur.
        /// </summary>
        public Vector2? AutoTarget { get; private set; }
        public Transform AutoTargetNode { get; private set; }

        /// <summary>K2: assisted modda eğik sağ stick, sağ kola normal moddaki gibi nişan aldırır.</summary>
        public static bool IsAimOverride(Vector2 rightStick) =>
            rightStick.sqrMagnitude > DashDirection.DeadZone * DashDirection.DeadZone;

        /// <summary>
        /// Kolun nişan stick'i: atış, kol duruşu ve nişangâh bunu okur. Tek kancayla sallanırken "left stick" ayarı
        /// boştaki kola sağ stick'i verir (<see cref="SwingInput.FreeArmAim"/>); assisted nişanda kural yok.
        /// </summary>
        public Vector2 AimStick(ActiveArm arm)
        {
            Vector2 own = arm == ActiveArm.Left ? Input.LeftStick : Input.RightStick;
            if (IsAssistedAim || !(CurrentState is SwingingState)) return own;
            return SwingInput.FreeArmAim(GameplaySettingsSO.Instance.SwingStickMode, own, Input.RightStick);
        }

        private void RefreshAutoTarget()
        {
            if (nodeDetector == null || !IsAssistedAim || (_leftAnchor.HasValue && _rightAnchor.HasValue))
            {
                ClearAutoTarget();
                return;
            }

            if (nodeDetector.TryFindAutoNode(PlayerRigidbody.position, Velocity, _leftAnchor ?? _rightAnchor,
                    Stats.NodeCoincidenceThreshold, AutoTargetNode, Stats.AutoAimVelocityBias,
                    Stats.AutoAimSwitchRatio, out Vector2 position, out Transform node))
            {
                AutoTarget = position;
                AutoTargetNode = node;
            }
            else
            {
                ClearAutoTarget();
            }
        }

        private Transform _lockedNode;

        // Hedef yeni bir node'a geçince hafif tık. Yalnızca fizik adımında: histerezisle birlikte sık çalmaz.
        private void TickAutoAimLock()
        {
            if (AutoTargetNode == _lockedNode) return;
            _lockedNode = AutoTargetNode;
            if (_lockedNode != null && vibrationSettings != null && HapticManager.Instance != null)
                HapticManager.Instance.Vibrate(vibrationSettings.AutoAimLock);
        }

        private void ClearAutoTarget()
        {
            AutoTarget = null;
            AutoTargetNode = null;
        }

        /// <summary>
        /// Bir kolun atışı hangi node'u bulur: normal modda (ve assisted'da eğik sağ stickle sağ kolda) stick yönündeki,
        /// yoksa <see cref="AutoTarget"/>.
        /// </summary>
        public bool TryCastGrapple(ActiveArm arm, Vector2 stick, out Vector2 hitPoint, out Transform node)
        {
            if (!IsAssistedAim || (arm == ActiveArm.Right && IsAimOverride(stick)))
                return TryCastGrapple(stick, out hitPoint, out node);

            hitPoint = AutoTarget ?? Vector2.zero;
            node = AutoTargetNode;
            // Hedef son adımdan kalma olabilir: kapanan çiçek ya da uyutulan oda bu arada tutulamaz olmuş olabilir.
            return node != null && node.gameObject.activeInHierarchy
                   && node.GetComponent<Collider2D>() is { enabled: true };
        }

        /// <summary>Kanca atışının sonucu (<see cref="CastArm"/>).</summary>
        public enum ArmCastResult
        {
            /// <summary>Node bulunamadı, hiçbir şey olmadı.</summary>
            Miss,
            /// <summary>Öbür kol boştu: kol tek kanca olarak bağlandı.</summary>
            Single,
            /// <summary>İki kol da bağlı: başka node'lar ya da aynı node ve sapan hakkı yok (L4). Çağıran çift kancaya geçer.</summary>
            Dual,
            /// <summary>Öbür kolun node'u ve sapan hakkı var: bu kol bağlandı, çağıran sapana geçer (L1).</summary>
            Sling
        }

        /// <summary>
        /// Kolu hedefindeki node'a atar (<see cref="TryCastGrapple(ActiveArm, Vector2, out Vector2, out Transform)"/>). Öbür kolun node'una denk gelirse ve hak varsa sapan; hak yoksa ya da
        /// başka node'sa çift kanca (L4).
        /// </summary>
        public ArmCastResult CastArm(ActiveArm arm, Vector2 aimStick)
        {
            if (!TryCastGrapple(arm, aimStick, out Vector2 hitPoint, out Transform node)) return ArmCastResult.Miss;

            Vector2? other = arm == ActiveArm.Left ? RightAnchor : LeftAnchor;
            ArmCastResult result = ArmCastResult.Single;
            if (other.HasValue)
            {
                bool sameNode = Vector2.Distance(hitPoint, other.Value) < Stats.NodeCoincidenceThreshold;
                result = sameNode && CanSlingshot ? ArmCastResult.Sling : ArmCastResult.Dual;
            }

            AttachAnchor(arm, hitPoint, node);
            return result;
        }

        /// <summary>Kolu bir node'a bağlar: anchor her fizik adımında node'un konumunu izler.</summary>
        public void AttachAnchor(ActiveArm arm, Vector2 point, Transform node)
        {
            // Node'un o anki hızı: tutunma anında da AnchorVelocity geçerli olsun (dünya → node'a göre hız dönüşümü).
            var surface = node != null ? node.GetComponentInParent<New_Scripts.Platform.IMovingSurface>() : null;
            Vector2 delta = surface != null ? surface.DeltaPosition : Vector2.zero;
            var simulatedNode = node != null ? node.GetComponentInParent<Nodes.SimulatedNodeVelocity>() : null;
            Vector2 simulated = simulatedNode != null ? simulatedNode.Velocity : Vector2.zero;
            Rigidbody2D body = BindNodeBody(node, out Vector2 local);
            if (body != null) point = body.GetRelativePoint(local);
            if (arm == ActiveArm.Left)
            {
                LeftAnchor = point;
                LeftAnchorNode = node;
                _leftAnchorDelta = delta;
                _leftNodeBody = body;
                _leftNodeLocal = local;
                _leftSimulatedVelocity = simulated;
            }
            else
            {
                RightAnchor = point;
                RightAnchorNode = node;
                _rightAnchorDelta = delta;
                _rightNodeBody = body;
                _rightNodeLocal = local;
                _rightSimulatedVelocity = simulated;
            }
            NotifyGrabbed(arm == ActiveArm.Left ? ActiveArm.Left : ActiveArm.Right, node, point);
        }

        // --- Tutunma bildirimi (Nodes.IGrabReactive) ---
        // Tutunma AttachAnchor'dan bildirilir; bırakma çok yoldan olduğu için LateUpdate'te kolun node'unun değiştiğine bakılır.
        private Nodes.IGrabReactive _leftReactive;
        private Nodes.IGrabReactive _rightReactive;
        private Transform _leftReactiveNode;
        private Transform _rightReactiveNode;

        private void NotifyGrabbed(ActiveArm arm, Transform node, Vector2 point)
        {
            NotifyReleased(arm);   // aynı kol başka node'a geçtiyse öncekini bırak
            Nodes.IGrabReactive reactive = node != null ? node.GetComponentInParent<Nodes.IGrabReactive>() : null;
            if (reactive == null) return;
            if (arm == ActiveArm.Left) { _leftReactive = reactive; _leftReactiveNode = node; }
            else { _rightReactive = reactive; _rightReactiveNode = node; }
            reactive.OnGrabbed(arm, point);
        }

        private void NotifyReleased(ActiveArm arm)
        {
            Nodes.IGrabReactive reactive = arm == ActiveArm.Left ? _leftReactive : _rightReactive;
            if (arm == ActiveArm.Left) { _leftReactive = null; _leftReactiveNode = null; }
            else { _rightReactive = null; _rightReactiveNode = null; }
            // Çiçek yok edildiyse (oda uyutuldu/yeniden kuruldu) haber verilecek kimse kalmadı.
            if (reactive == null || (reactive is UnityEngine.Object o && o == null)) return;
            reactive.OnReleased(arm);
        }

        private void LateUpdate()
        {
            if (_leftReactive != null && LeftAnchorNode != _leftReactiveNode) NotifyReleased(ActiveArm.Left);
            if (_rightReactive != null && RightAnchorNode != _rightReactiveNode) NotifyReleased(ActiveArm.Right);
        }

        /// <summary>Kolun node'unun bu fizik adımındaki kayması; sabit anchor'da sıfır.</summary>
        public Vector2 AnchorDelta(ActiveArm arm) => arm == ActiveArm.Left ? _leftAnchorDelta : _rightAnchorDelta;

        /// <summary>Kolun node'unun bu fizik adımındaki hızı (<c>AnchorDelta / fixedDeltaTime</c>).</summary>
        public Vector2 AnchorVelocity(ActiveArm arm) => AnchorDelta(arm) / Time.fixedDeltaTime;

        /// <summary>Bırakışta aktarılacak node hızı: gerçek hız + (varsa) <see cref="Nodes.SimulatedNodeVelocity"/>.</summary>
        public Vector2 AnchorReleaseVelocity(ActiveArm arm) =>
            AnchorVelocity(arm) + (arm == ActiveArm.Left ? _leftSimulatedVelocity : _rightSimulatedVelocity);

        /// <summary>Durumdan önce: izlenen node'lar kaydıysa anchor'ı yeniler. Pasif ya da yok olmuş node'da anchor son konumda kalır.</summary>
        private void RefreshMovingAnchors()
        {
            _leftAnchorDelta = FollowNode(LeftAnchorNode, _leftNodeBody, _leftNodeLocal, ref _leftAnchor);
            _rightAnchorDelta = FollowNode(RightAnchorNode, _rightNodeBody, _rightNodeLocal, ref _rightAnchor);
        }

        /// <summary>
        /// Tutulan node tutulamaz hale geldiyse (kapanan çiçek, <see cref="Nodes.IGrabbableNode"/>) o kolu bırakır ve
        /// oyuncuyu node'dan dışa iter. Durum <see cref="INodeReleaseHandler"/> değilse (slingshot vb.) hiçbir şey yapmaz.
        /// Adım başına tek kol: iki kol aynı çiçekteyse ikincisi sonraki adımda bırakılır.
        /// </summary>
        private void ReleaseUngrabbableNodes()
        {
            if (CurrentState is not INodeReleaseHandler handler) return;

            if (TryGetClosedNode(LeftAnchorNode, out Nodes.IGrabbableNode left))
                handler.ReleaseByNode(ActiveArm.Left, PushAwayFromNode(LeftAnchorNode, left));
            else if (TryGetClosedNode(RightAnchorNode, out Nodes.IGrabbableNode right))
                handler.ReleaseByNode(ActiveArm.Right, PushAwayFromNode(RightAnchorNode, right));
        }

        private static bool TryGetClosedNode(Transform node, out Nodes.IGrabbableNode grabbable)
        {
            grabbable = node != null ? node.GetComponentInParent<Nodes.IGrabbableNode>() : null;
            return grabbable != null && !grabbable.IsGrabbable;
        }

        private Vector2 PushAwayFromNode(Transform node, Nodes.IGrabbableNode grabbable)
        {
            Vector2 away = PlayerRigidbody.position - (Vector2)node.position;
            return away.sqrMagnitude > 1e-6f ? away.normalized * grabbable.ReleaseImpulse : Vector2.zero;
        }

        /// <summary>Node'u taşıyan Rigidbody2D ve node'un gövdeye göre (ölçeksiz) konumu; gövde yoksa null.</summary>
        private static Rigidbody2D BindNodeBody(Transform node, out Vector2 local)
        {
            local = Vector2.zero;
            Rigidbody2D body = node != null ? node.GetComponentInParent<Rigidbody2D>() : null;
            if (body == null) return null;
            Transform bodyTransform = body.transform;
            local = Quaternion.Inverse(bodyTransform.rotation) * (node.position - bodyTransform.position);
            return body;
        }

        private static Vector2 FollowNode(Transform node, Rigidbody2D body, Vector2 local, ref Vector2? anchor)
        {
            if (node == null || !anchor.HasValue || !node.gameObject.activeInHierarchy) return Vector2.zero;
            Vector2 current = body != null ? body.GetRelativePoint(local) : (Vector2)node.position;
            Vector2 delta = current - anchor.Value;
            anchor = current;
            return delta;
        }

        public void NotifyImpact(Vector3 velocity)
        {
            ShakeCamera(velocity);
            FreezeForImpact();
        }

        /// <summary>Yalnızca ekran sarsıntısı (dash: yön donmadan sonra belli olur).</summary>
        public void ShakeCamera(Vector3 velocity) => OnHighImpact?.Invoke(velocity);

        /// <summary>Darbe donması ve titreşimi, sarsıntısız.</summary>
        public void FreezeForImpact()
        {
            HitStopEvents.RequestHitStop?.Invoke(Stats.HitStopDuration);
            if (vibrationSettings != null && HapticManager.Instance != null)
            {
                HapticManager.Instance.Vibrate(vibrationSettings.HighImpact);
            }
        }

        // --- Ability & Resource Management ---

        /// <summary>Hak geri gelirse gövde kısaca parlar (KH4); yerde, hyper ve kavanoz yenilemeleri buradan geçer.</summary>
        public void ResetDash()
        {
            if (!HasDashCharge) ColorController.FlashRefill();
            HasDashCharge = true;
        }

        public void UseDash()
        {
            ColorController.SetDashExhausted();
            HasDashCharge = false;
            ConsumeDashBuffer();
            _dashRefillCooldownTimer = Stats.DashRefillCooldown;
        }

        /// <summary>D7: dash basışı DashBufferTime boyunca saklanır (hak yokken ya da hit-stop'ta basılan dash kaybolmaz).
        /// Fizik adımında azalır, donma boyunca azalmaz.</summary>
        public float DashBufferTimer { get; private set; }

        /// <summary>Dash basışı bekliyor ve hak var: durumlar dash'e geçer.</summary>
        public bool WantsDash => DashBufferTimer > 0f && HasDashCharge;

        public void ConsumeDashBuffer() => DashBufferTimer = 0f;

        // D2: dash başladıktan sonra bu süre içinde yere değmek hakkı yenilemez.
        private float _dashRefillCooldownTimer;

        /// <summary>Yerde dururken bekleme bitince hak yenilenir (Celeste: yerdeyken her kare). NormalState yerde çağırır.</summary>
        public void RefillDashOnGround()
        {
            if (HasDashCharge || _dashRefillCooldownTimer > 0f) return;
            ResetDash();
            ColorController.ResetBodyColor();
        }

        public void ResetSlingshot()
        {
            CanSlingshot = true;
            if (colorController != null)
            {
                colorController.ResetArmColors();
            }
        }

        public void UseSlingshot()
        {
            ColorController.SetSlingshotExhausted();
            CanSlingshot = false;
        }

        /// <summary>Yere iniş yenilemesi. Sıra D2/L2/W2'ye bağlı; NormalState.OnLand ve hyper (DashState) ortak kullanır.
        /// Dash hakkı DashRefillCooldown içinde yenilenmez (D2); hyper kendi kuralıyla bunu atlar.</summary>
        public void RefillOnLand(bool ignoreDashCooldown = false)
        {
            bool refillDash = ignoreDashCooldown || _dashRefillCooldownTimer <= 0f;
            if (refillDash) ResetDash();
            ResetSlingshot();
            RefillWallStamina();
            // Dash yenilenmediyse taç bitik kalır; ResetAllColors taçla birlikte yenilenme parlaması da verirdi.
            if (refillDash) ColorController.ResetAllColors();
            else ColorController.ResetArmColors();
            ResetWallSlideTime();
        }

        /// <summary>Oyuncunun her zıplaması (yer, coyote, duvar, tırmanma, hyper/super, wallbounce), havadan havaya da.
        /// Görsel taraf dinler.</summary>
        public event Action<JumpKind> Jumped;

        public void RaiseJumped(JumpKind kind) => Jumped?.Invoke(kind);

        /// <summary>Zıplamanın sesi ve titreşimi (yerden, hyper, super, wallbounce); efekti havaya girişten gelir (PlayAirEntry).</summary>
        public void PlayJumpFeedback()
        {
            if (Audio != null) Audio.PlayJump();
            if (VibrationSettings != null && HapticManager.Instance != null)
            {
                HapticManager.Instance.Vibrate(VibrationSettings.Jump);
            }
        }

        public void ConsumeWallStamina(float amount)
        {
            CurrentWallStamina -= amount;

            if (CurrentWallStamina <= 0f)
            {
                CurrentWallStamina = 0f;
                CanWallClimb = false;
            }

            UIController.UpdateStamina(CurrentWallStamina, Stats.ClimbMaxStamina, Stats.ClimbTiredThreshold);
        }

        /// <summary>W14: tırmanma zıplamasının bedelini geri verir (en fazla ClimbMaxStamina). W2: bu bir dolum sayılmaz.</summary>
        public void RefundWallStamina(float amount)
        {
            CurrentWallStamina = Mathf.Min(Stats.ClimbMaxStamina, CurrentWallStamina + amount);
            if (CurrentWallStamina > 0f) CanWallClimb = true;
            UIController.UpdateStamina(CurrentWallStamina, Stats.ClimbMaxStamina, Stats.ClimbTiredThreshold);
        }

        public void RefillWallStamina()
        {
            CurrentWallStamina = Stats.ClimbMaxStamina;
            CanWallClimb = true;
            UIController.RefillAndHideStaminaBar();
        }

        public void TriggerStaminaWarning()
        {
            OnStaminaWarning?.Invoke();
        }

        // --- IFramePausable Implementation ---

        public void OnPauseStarted()
        {
            _isPaused = true;
            _velocityCache = Velocity;
            Velocity = Vector2.zero;
        }

        public void OnPauseEnded()
        {
            _isPaused = false;
            Velocity = _velocityCache; // Kendi hızımızı geri yüklüyoruz
        }
        
        public void OnStartRespawn(){
            _isPaused = true;
            _isRespawning = true;
            _hasStepStart = false;
            // Ölüm hit-stop'unda yazılan zıplama ya da dash doğunca tetiklenmesin.
            ConsumeJumpBuffer();
            ConsumeDashBuffer();
            ClearDashRecord();
            _dashRefillCooldownTimer = 0f;
            Velocity = Vector2.zero;
            HasDashCharge = true; // respawn yenilemesi parlamaz (ResetDash değil)
            LeftAnchor = null;
            RightAnchor = null;
            ClearAutoTarget();
            ResetSlingshot();
            RefillWallStamina();
            StandUp();
            if (squash != null) squash.ResetScale();
            if (HapticManager.Instance != null)
            {
                HapticManager.Instance.StopContinuousVibration();
            }
            // Spiraldeyken ölünce SwingingState ancak OnEndRespawn'da çıkar; geçiş boyunca yön kilidi ve döngü sesi sürmesin.
            SpiralFacingSign = 0;
            SpiralCameraAnchor = null;
            SlingCameraTarget = null;
            SlingCameraDirection = null;
            if (Audio != null) Audio.StopSpiralLoop();
        }
        
        public void OnEndRespawn(){
            // Işınlanılan konumun yerçekimi, havaya geçmeden önce.
            _gravityTracker.Recompute();
            TransitionToState(new NormalState(this, Vector2.zero, AirEntry.Fall()));
            _isPaused = false;
            _isRespawning = false;
            Respawned?.Invoke();
        }

        public void ConsumeJumpBuffer()
        {
            JumpBufferTimer = 0f;
        }

        public float CurrentWallSlideTime { get; private set; }

        /// <summary>Kayma süresi (W11): dolu iken kayma en yavaş, bitince düşüş normal. Yere iniş, tutunma, launch pad, respawn doldurur.</summary>
        public void ResetWallSlideTime()
        {
            CurrentWallSlideTime = Stats.WallSlideTime;
        }

        public void ConsumeWallSlideTime(float amount)
        {
            CurrentWallSlideTime = Mathf.Max(0f, CurrentWallSlideTime - amount);
        }

        /// <summary>Duvarda kayıyor mu (animasyon, hayalet, kendine karşı yarış).</summary>
        public bool IsWallSliding => CurrentState is NormalState { IsWallSliding: true };
        
        private Vector2 _preTransitionVelocity;

        public void FreezeForTransition()
        {
            _preTransitionVelocity = Velocity; // linearVelocity yerine Velocity
            TransitionToState(new PlayerTransitionState(this));
        }

        public void UnfreezeFromTransition(TransitionDirection direction)
        {
            switch (direction)
            {
                case TransitionDirection.Up:
                    // Yukarı geçişte tam zıplama (tutmalı) verilir: odanın kenarından yukarı çıkılsın.
                    TransitionToState(new NormalState(this,
                        new Vector2(_preTransitionVelocity.x, Stats.JumpSpeed), AirEntry.RoomTransitionUp()));
                    break;

                case TransitionDirection.Right:
                case TransitionDirection.Left:
                case TransitionDirection.Down:
                    TransitionToState(new NormalState(this, _preTransitionVelocity, AirEntry.Fall()));
                    break;
            }
        }
        
        public static event Action OnSlingshotLaunch;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OnHighImpact = null;
            OnStaminaWarning = null;
            OnSlingshotLaunch = null;
        }

        public void NotifySlingshotLaunch()
        {
            OnSlingshotLaunch?.Invoke();
        }

        public struct LedgeDetectionResult
        {
            public bool LedgeDetected;
            public Vector2 ClimbTarget;
            public Vector2 LowerHitPoint;
            public Vector2 UpperHitPoint;
            public Vector2 VerticalRayStart;
            public Vector2 GroundHitPoint;
            public bool SpaceClear;
            public Vector2 UpperStart;
            public Vector2 LowerStart;
        }

        public LedgeDetectionResult LatestLedgeResult { get; set; }

        /// <summary>
        /// wallDirection (-1/1) yonunde, collider kenari ile duvar arasindaki bosluk
        /// <see cref="PlayerStatsSO.WallClimbContactTolerance"/> icindeyse true doner (tirmanma/kayma yapismasi icin).
        /// </summary>
        public bool CanGrabWall(int wallDirection)
        {
            bool touching = wallDirection == -1 ? IsTouchingLeftWall : IsTouchingRightWall;
            return touching || TryMeasureWallGap(wallDirection, out _);
        }

        public bool TryMeasureWallGap(int wallDirection, out float gap)
        {
            gap = 0f;
            if (wallDirection == 0) return false;

            Bounds bounds = PlayerCollider.bounds;
            float extentsX = bounds.extents.x;
            ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(groundLayerMask);

            int count = Physics2D.Raycast(bounds.center, new Vector2(wallDirection, 0f), filter, _wallGapHits,
                extentsX + Stats.WallClimbContactTolerance);
            for (int i = 0; i < count; i++)
            {
                if (_wallGapHits[i].collider == PlayerCollider) continue;
                gap = _wallGapHits[i].distance - extentsX;
                return true;
            }

            return false;
        }

        private readonly RaycastHit2D[] _wallGapHits = new RaycastHit2D[4];

        /// <summary>
        /// Celeste WallJumpCheck: oyuncu kutusu wallDirection yonunde distance icinde bir duvara degiyor mu.
        /// Merkez isini degil tum kutuyu tarar (yalnizca ust ya da alt kismi duvara bakan oyuncu da sayilir);
        /// zemin ve tavana degmemek icin kutu dikeyde 0.1 kucultulur.
        /// </summary>
        public bool IsWallWithin(int wallDirection, float distance)
        {
            if (wallDirection == 0 || distance <= 0f) return false;

            Bounds bounds = PlayerCollider.bounds;
            ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(groundLayerMask);
            Vector2 size = new Vector2(bounds.size.x, bounds.size.y - 0.1f);

            int count = Physics2D.BoxCast(bounds.center, size, 0f, new Vector2(wallDirection, 0f), filter,
                _wallGapHits, distance);
            for (int i = 0; i < count; i++)
            {
                if (_wallGapHits[i].collider != PlayerCollider) return true;
            }

            return false;
        }

        public LedgeDetectionResult CheckLedge(int wallDirection)
        {
            LedgeDetectionResult result = new LedgeDetectionResult();
            if (wallDirection == 0) return result;

            Bounds bounds = PlayerCollider.bounds;
            Vector2 direction = wallDirection == -1 ? Vector2.left : Vector2.right;

            // Look slightly ahead of the collider (extents.x + check offset)
            float horizCheckDist = bounds.extents.x + 0.3f;
            
            // Lower check point at waist/mid body level
            // Kenar yerçekimine göre: "baş" tarafı yerçekimine karşı uçtur (ters yerçekiminde kenar duvarın alt ucudur).
            int g = GravitySign;
            result.LowerStart = new Vector2(bounds.center.x, bounds.center.y - bounds.extents.y * 0.2f * g);
            // Upper check point near head level
            result.UpperStart = new Vector2(bounds.center.x, bounds.center.y + bounds.extents.y * 0.85f * g);

            RaycastHit2D lowerHit = Physics2D.Raycast(result.LowerStart, direction, horizCheckDist, groundLayerMask);
            RaycastHit2D upperHit = Physics2D.Raycast(result.UpperStart, direction, horizCheckDist, groundLayerMask);

            result.LowerHitPoint = lowerHit.collider != null ? lowerHit.point : result.LowerStart + direction * horizCheckDist;
            result.UpperHitPoint = upperHit.collider != null ? upperHit.point : result.UpperStart + direction * horizCheckDist;

            bool lowerTouched = lowerHit.collider != null && !lowerHit.collider.isTrigger;
            bool upperEmpty = upperHit.collider == null || upperHit.collider.isTrigger;

            if (lowerTouched && upperEmpty)
            {
                float wallX = lowerHit.point.x;
                // Üstteki iniş yerinin boş ve güvenli olduğunu sınamak için hedef kutu (W15).
                float targetX = wallX + wallDirection * (bounds.extents.x + 0.05f);
                float startY = bounds.center.y + (bounds.extents.y + 0.5f) * g;
                result.VerticalRayStart = new Vector2(targetX, startY);

                float castDistance = bounds.extents.y + 0.8f;
                RaycastHit2D groundHit = Physics2D.Raycast(result.VerticalRayStart, new Vector2(0f, -g), castDistance, groundLayerMask);

                if (groundHit.collider != null && !groundHit.collider.isTrigger)
                {
                    result.GroundHitPoint = groundHit.point;
                    result.ClimbTarget = new Vector2(targetX, groundHit.point.y + (bounds.extents.y + 0.05f) * g);

                    // Check if ground itself is death layer
                    bool isGroundHazard = ((1 << groundHit.collider.gameObject.layer) & deathLayerMask) != 0;

                    if (!isGroundHazard)
                    {
                        Vector2 boxSize = bounds.size * 0.95f;
                        Collider2D overlap = Physics2D.OverlapBox(result.ClimbTarget, boxSize, 0f, groundLayerMask);
                        
                        // Check if there is an overlapping death layer hazard in the climb target space
                        Collider2D deathOverlap = Physics2D.OverlapBox(result.ClimbTarget, boxSize, 0f, deathLayerMask);

                        if ((overlap == null || overlap.isTrigger) && deathOverlap == null)
                        {
                            result.SpaceClear = true;
                            result.LedgeDetected = true;
                        }
                    }
                }
                else
                {
                    result.GroundHitPoint = result.VerticalRayStart + new Vector2(0f, -g) * castDistance;
                }
            }

            LatestLedgeResult = result;
            return result;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (!Application.isPlaying || PlayerRigidbody == null) return;

            Vector2 position = transform.position;
            Vector2 velocity = Velocity;

            Gizmos.color = Color.green;
            Gizmos.DrawLine(position, position + (velocity * 0.1f));

            Gizmos.color = Color.red;
            Gizmos.DrawSphere(position + (velocity * 0.1f), 0.05f);
        
            string stateName = CurrentState != null ? CurrentState.GetType().Name : "No State";
            string debugText = $"State: {stateName}\nVel: {velocity.x:F1}, {velocity.y:F1}";

            if (LatestLedgeResult.LowerStart != Vector2.zero)
            {
                var ledge = LatestLedgeResult;

                // 1. Lower check
                Gizmos.color = ledge.LedgeDetected ? Color.green : Color.yellow;
                Gizmos.DrawLine(ledge.LowerStart, ledge.LowerHitPoint);
                Gizmos.DrawWireSphere(ledge.LowerHitPoint, 0.04f);

                // 2. Upper check
                Gizmos.color = ledge.LedgeDetected ? Color.green : Color.red;
                Gizmos.DrawLine(ledge.UpperStart, ledge.UpperHitPoint);
                Gizmos.DrawWireSphere(ledge.UpperHitPoint, 0.04f);

                if (ledge.LedgeDetected)
                {
                    // 3. Downward ray
                    Gizmos.color = Color.cyan;
                    Gizmos.DrawLine(ledge.VerticalRayStart, ledge.GroundHitPoint);
                    Gizmos.DrawWireSphere(ledge.GroundHitPoint, 0.04f);

                    // 4. Target Box
                    Gizmos.color = Color.magenta;
                    Gizmos.DrawWireCube(ledge.ClimbTarget, PlayerCollider.bounds.size);

                }
            }

            GUIStyle style = new GUIStyle();
            style.normal.textColor = Color.white;
            style.alignment = TextAnchor.LowerCenter;
            style.fontSize = 12;
            style.fontStyle = FontStyle.Bold;

            UnityEditor.Handles.Label(position + Vector2.up * 1.5f, debugText, style);
        }
#endif
    }
}