using UnityEngine;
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
        private static readonly int IsGravityFlippingHash = Animator.StringToHash("IsGravityFlipping");

        private static readonly int JumpTriggerHash = Animator.StringToHash("JumpTrigger");
        private static readonly int SwingPhaseHash = Animator.StringToHash("SwingPhase");

        private static readonly int IsWallTiredHash = Animator.StringToHash("IsWallTired");
        private static readonly int ClimbPhaseHash = Animator.StringToHash("ClimbPhase");

        private PlayerGravityVisual _gravityVisual;
        private Transform _squash;
        private float _squashBaseX;
        // Duvar pozu: yön (0 = duvarda değil), tırmanma mı kayma mı, yorgun mu ve duvardan çıkılan fizik adımı.
        private int _wallDirection;
        private bool _wallClimbing;
        private bool _wallTired;
        private float _wallExitFixedTime = -1f;
        private float _climbPhase;
        private bool _wasDashing;
        private float _jumpFixedTime = -1f;
        private float _swingPhase = SwingAnimMath.ForwardBottom;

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

            var squash = GetComponentInParent<PlayerSquash>();
            if (squash != null)
            {
                _squash = squash.transform;
                _squashBaseX = _squash.localPosition.x;
            }

            // Awake/OnDestroy: ölüyken (obje kapalı) yön dönse de bakış yönü kaymasın.
            if (playerController != null)
            {
                playerController.GravityChanged += OnGravityChanged;
                playerController.Jumped += OnJumped;
            }
        }

        private void OnDestroy()
        {
            if (playerController == null) return;
            playerController.GravityChanged -= OnGravityChanged;
            playerController.Jumped -= OnJumped;
        }

        private void OnJumped(JumpKind kind)
        {
            if (animator == null) return;
            animator.SetTrigger(JumpTriggerHash);
            _jumpFixedTime = Time.fixedTime;
        }

        // Animator Update ile LateUpdate arasında çalışır: o karede alınmayan tetik sonradan oynamasın.
        private void LateUpdate()
        {
            if (animator != null) animator.ResetTrigger(JumpTriggerHash);
        }

        // Görsel kök 180° dönünce X aynalanır; aynı karede flipX çevrilir ki bakış yönü (dash yönü) korunsun.
        private void OnGravityChanged(int sign)
        {
            if (spriteRenderer != null) spriteRenderer.flipX = !spriteRenderer.flipX;
            if (playerController.GameplayFlipX is { } flip) playerController.GameplayFlipX = !flip;
        }

        private void Update()
        {
            if (playerController == null || animator == null) return;

            UpdateWallPose();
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
            animator.SetFloat(VerticalVelocityHash, justJumped
                ? playerController.Stats.JumpSpeed
                : playerController.Velocity.y * playerController.GravitySign);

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
            _wasDashing = isDashing;

            bool isSwinging = currentState is SwingingState || currentState is DualSwingingState;
            animator.SetBool(IsSwingingHash, isSwinging);
            UpdateSwingPhase(isSwinging);
            animator.SetBool(IsDashingHash, isDashing);
            UpdateWallParameters();
            animator.SetBool(IsGravityFlippingHash, _gravityVisual != null && _gravityVisual.IsFlipping);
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

            bool flip = ResolveFlip(playerController.GameplayFlipX ?? spriteRenderer.flipX);
            bool onWall = _wallDirection != 0;
            playerController.GameplayFlipX = onWall ? flip : (bool?)null;
            if (onWall) flip = FlipFor(_wallDirection < 0);
            spriteRenderer.flipX = flip;

            if (_squash == null) return;
            var position = _squash.localPosition;
            position.x = onWall
                ? WallAnimMath.SquashOffsetX(flip ? -1 : 1, spriteRenderer.transform.localPosition.x)
                : _squashBaseX;
            _squash.localPosition = position;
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
