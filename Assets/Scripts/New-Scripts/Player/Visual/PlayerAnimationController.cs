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

        private PlayerGravityVisual _gravityVisual;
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
        }

        private void Update()
        {
            if (playerController == null || animator == null) return;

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
            animator.SetBool(IsWallClimbingHash, currentState is ClimbState);
            animator.SetBool(IsWallSlidingHash, currentState is NormalState { IsWallSliding: true });
            animator.SetBool(IsGravityFlippingHash, _gravityVisual != null && _gravityVisual.IsFlipping);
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
        /// Karakterin girdi veya hız yönüne göre sprite görselini sola/sağa çevirir.
        /// </summary>
        private void HandleSpriteFlipping()
        {
            if (!flipSpriteBasedOnDirection || spriteRenderer == null) return;

            // Spiral motoru çalışırken yön spinden gelir (CCW sağ, CW sol); stick ve hız turda sürekli dönerdi.
            if (playerController.SpiralFacingSign != 0)
            {
                SetFacing(playerController.SpiralFacingSign < 0);
                return;
            }

            float horizontalInput = 0f;
            if (playerController.Input != null)
            {
                horizontalInput = playerController.Input.LeftStick.x;
            }

            // Girdi varsa girdiye göre, yoksa anlık hıza göre yön belirle
            if (Mathf.Abs(horizontalInput) > 0.01f)
            {
                SetFacing(horizontalInput < 0f);
            }
            else if (Mathf.Abs(playerController.Velocity.x) > 0.01f)
            {
                SetFacing(playerController.Velocity.x < 0f);
            }
        }

        private void SetFacing(bool left) => spriteRenderer.flipX = left ^ (playerController.GravitySign < 0);
    }
}
