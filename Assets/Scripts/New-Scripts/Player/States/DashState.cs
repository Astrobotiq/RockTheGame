using UnityEngine;

namespace New_Scripts.Player.States
{
    /// <summary>
    /// Karakterin belirli bir mesafeyi, hedeflenen sürede kat etmesini sağlayan, yerçekimsiz ve kinematik atılma durumu.
    /// Hız hesaplaması tasarımcının belirlediği mesafe ve süre üzerinden dinamik olarak okur.
    /// </summary>
    public class DashState : IPlayerState
    {
        private readonly PlayerController _context;
        private readonly PlayerStatsSO _stats;
        private readonly Vector2 _dashDirection;
        
        private float _dashTimer;
        private bool _resisted;

        /// <summary>Dash'in fizik adımında sayılan süresi (sn); hit-stop sayılmaz.</summary>
        public float Elapsed => _dashTimer;

        /// <summary>Son fizik adımında dash hızına uygulanan çarpan (1 = dirençsiz).</summary>
        public float SpeedScale { get; private set; } = 1f;

        /// <summary>Bu fizik adımında dash bir malzemeyi yarıyor; oyuncunun FixedUpdate'inden önce çağrılır.</summary>
        public void Resist() => _resisted = true;

        /// <summary>Dash yönü yerçekimine göre çapraz aşağı mı; <paramref name="direction"/> normalize.</summary>
        public static bool IsHyperDirection(Vector2 direction, int gravitySign, float minAxis) =>
            -direction.y * gravitySign >= minAxis && Mathf.Abs(direction.x) >= minAxis;

        /// <summary>Hyper'ın çıkış hızı: yatayda yalnızca yön işareti, dikeyde yerçekimine karşı.</summary>
        public static Vector2 HyperVelocity(float directionX, float speedX, float jumpVelocity, float yMultiplier, int gravitySign) =>
            new Vector2(Mathf.Sign(directionX) * speedX, jumpVelocity * yMultiplier * gravitySign);

        public DashState(PlayerController context, Vector2 direction)
        {
            _context = context;
            _stats = context.Stats;
            
            _dashDirection = direction.sqrMagnitude > 0.01f ? direction.normalized : context.FacingDirection;
        }

        public void EnterState()
        {
            _context.UseDash();
            _dashTimer = 0f;
            
            _context.Velocity = _dashDirection * _stats.DashSpeed;
            _context.NotifyImpact(_dashDirection * _stats.DashImpactMultiplier);

            if (_context.VibrationSettings != null && HapticManager.Instance != null)
            {
                HapticManager.Instance.Vibrate(_context.VibrationSettings.Dash);
            }

            if (_context.Audio != null)
            {
                _context.Audio.PlayDash();
            }
        }

        public void UpdateState() { }

        public void FixedUpdateState()
        {
            // Bitişten önce: son dash adımında basılan zıplama da hyper'dır.
            if (TryHyper()) return;

            // Sure fizik adiminda sayilir: dash her zaman ayni adim sayisi kadar (DashDuration / fixedDeltaTime) surer,
            // mesafe frame hizindan bagimsiz. Epsilon, 0.02 * 10 gibi birikimli float hatasinin fazladan adim eklemesini onler.
            if (_dashTimer + 1e-4f >= _stats.DashDuration)
            {
                ExitDashSequence();
                return;
            }

            SpeedScale = _resisted ? _stats.DashMaterialSpeedMultiplier : 1f;
            _resisted = false;
            _context.Velocity = _dashDirection * (_stats.DashSpeed * SpeedScale);
            _dashTimer += Time.fixedDeltaTime;
        }

        public void ExitState() { }

        // Celeste hyper / wavedash: yerde, çapraz aşağı dash sırasında zıplama (specs/2026-12-01-hyper-dash-design.md).
        private bool TryHyper()
        {
            if (!_stats.HyperEnabled || !_context.IsGrounded || _context.JumpBufferTimer <= 0f
                || !IsHyperDirection(_dashDirection, _context.GravitySign, _stats.HyperMinAxis)) return false;

            _context.ConsumeJumpBuffer();
            if (_dashTimer + 1e-4f >= _stats.HyperRefillDelay) _context.RefillOnLand();
            _context.PlayJumpFeedback();

            Vector2 velocity = HyperVelocity(_dashDirection.x, _stats.HyperSpeedX, _stats.JumpVelocity,
                _stats.HyperJumpYMultiplier, _context.GravitySign);
            _context.TransitionToState(new NormalState(_context, velocity, AirEntry.Hyper()));
            return true;
        }

        private void ExitDashSequence()
        {
            Vector2 exitVelocity = _context.Velocity * _stats.DashEndMomentumMultiplier;
            _context.TransitionToState(new NormalState(_context, exitVelocity, AirEntry.Fall()));
        }
    }
}