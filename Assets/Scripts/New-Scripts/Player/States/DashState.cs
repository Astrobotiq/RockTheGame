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
        private Vector2 _dashDirection;
        // D6: yön hit-stop bittikten sonraki ilk fizik adımında stick'ten yeniden okunur.
        private bool _directionRead;
        
        private float _dashTimer;
        private bool _resisted;

        /// <summary>Dash'in (8 yöne oturmuş, hit-stop sonrası okunmuş) yönü.</summary>
        public Vector2 Direction => _dashDirection;

        /// <summary>Dash'in fizik adımında sayılan süresi (sn); hit-stop sayılmaz.</summary>
        public float Elapsed => _dashTimer;

        /// <summary>Son fizik adımında dash hızına uygulanan çarpan (1 = dirençsiz).</summary>
        public float SpeedScale { get; private set; } = 1f;

        /// <summary>Bu fizik adımında dash bir malzemeyi yarıyor; oyuncunun FixedUpdate'inden önce çağrılır.</summary>
        public void Resist() => _resisted = true;

        /// <summary>Dash yönü yerçekimine göre çapraz aşağı mı; <paramref name="direction"/> normalize.</summary>
        public static bool IsHyperDirection(Vector2 direction, int gravitySign, float minAxis) =>
            -direction.y * gravitySign >= minAxis && Mathf.Abs(direction.x) >= minAxis;

        /// <summary>HY9: super yönü, yatay dash (yön dikey bileşeni yok).</summary>
        public static bool IsSuperDirection(Vector2 direction) =>
            Mathf.Abs(direction.y) < 1e-3f && Mathf.Abs(direction.x) > 0.5f;

        /// <summary>HY10: wallbounce yönü, dümdüz yukarı (yerçekimine karşı).</summary>
        public static bool IsWallbounceDirection(Vector2 direction, int gravitySign) =>
            Mathf.Abs(direction.x) < 1e-3f && direction.y * gravitySign > 0.5f;

        /// <summary>HY10: duvardan dışarı yatay, yerçekimine karşı dikey (Celeste SuperWallJump).</summary>
        public static Vector2 WallbounceVelocity(int wallDirection, float speedX, float speedUp, int gravitySign) =>
            new Vector2(-wallDirection * speedX, speedUp * gravitySign);

        /// <summary>Hyper'ın çıkış hızı: yatayda yalnızca yön işareti, dikeyde yerçekimine karşı.</summary>
        public static Vector2 HyperVelocity(float directionX, float speedX, float jumpVelocity, float yMultiplier, int gravitySign) =>
            new Vector2(Mathf.Sign(directionX) * speedX, jumpVelocity * yMultiplier * gravitySign);

        /// <summary>
        /// Dash bitiş hızı (Celeste): aşağı olmayan dash'ler <paramref name="endSpeed"/> ile biter, yukarı bileşen
        /// <paramref name="upMult"/> katı; aşağı dash'ler o anki hızı korur (yerçekimi düşüş sınırına çeker).
        /// <paramref name="speedScale"/> malzeme içinde biten dash'in yavaş çıkması içindir (SB7).
        /// </summary>
        public static Vector2 EndVelocity(Vector2 direction, Vector2 currentVelocity, float endSpeed, float upMult,
            float speedScale, int gravitySign)
        {
            float up = direction.y * gravitySign;
            if (up < -1e-4f) return currentVelocity;

            Vector2 velocity = direction * (endSpeed * speedScale);
            if (up > 1e-4f) velocity.y *= upMult;
            return velocity;
        }

        public DashState(PlayerController context, Vector2 direction)
        {
            _context = context;
            _stats = context.Stats;
            
            // D5: 8 yön; hyper kontrolü (IsHyperDirection) da bu yuvarlanmış yönü okur.
            _dashDirection = ResolveDirection(direction, context.FacingDirection);
        }

        /// <summary>Tutorial yardımı varsa o noktaya doğru (yuvarlamadan), yoksa D5 8 yön.</summary>
        private Vector2 ResolveDirection(Vector2 stick, Vector2 fallback)
        {
            if (_context.DashAssistPoint.HasValue)
            {
                Vector2 to = _context.DashAssistPoint.Value - _context.PlayerRigidbody.position;
                if (to.sqrMagnitude > 0.01f) return to.normalized;
            }
            return DashDirection.Snap8(stick, _stats.DashAxisSnapAngle, fallback);
        }

        public void EnterState()
        {
            _context.UseDash();
            _dashTimer = 0f;
            
            _context.Velocity = _dashDirection * _stats.DashSpeed;
            _context.FreezeForImpact();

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
            ReadDirectionAfterFreeze();

            // Bitişten önce: son dash adımında basılan zıplama da hyper/super/wallbounce'tur.
            if (TryHyper() || TrySuper() || TryWallbounce()) return;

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

        /// <summary>D6: hit-stop sırasında çevrilen stick dash'i o yöne gönderir. Stick boşsa basış anındaki yön kalır.
        /// Ekran sarsıntısı yön kesinleşince, dash başına bir kez (KH3, Celeste DirectionalShake).</summary>
        private void ReadDirectionAfterFreeze()
        {
            if (_directionRead) return;
            _directionRead = true;
            if (_context.DashAssistPoint.HasValue || _context.Input.LeftStick.sqrMagnitude > DashDirection.DeadZone * DashDirection.DeadZone)
                _dashDirection = ResolveDirection(_context.Input.LeftStick, _dashDirection);
            _context.ShakeCamera(_dashDirection * _stats.DashImpactMultiplier);
            if (_context.VFX != null) _context.VFX.PlayDash(_dashDirection);
        }

        public void ExitState() { }

        // Celeste hyper / wavedash: yerde, çapraz aşağı dash sırasında zıplama (specs/2026-12-01-hyper-dash-design.md).
        private bool TryHyper()
        {
            if (!_stats.HyperEnabled || !_context.IsGrounded || _context.JumpBufferTimer <= 0f
                || !IsHyperDirection(_dashDirection, _context.GravitySign, _stats.HyperMinAxis)) return false;

            _context.ConsumeJumpBuffer();
            // Hyper'ın kendi yenileme kuralı (HyperRefillDelay) DashRefillCooldown'dan bağımsız (D2).
            if (_dashTimer + 1e-4f >= _stats.HyperRefillDelay) _context.RefillOnLand(ignoreDashCooldown: true);
            _context.PlayJumpFeedback();

            Vector2 velocity = HyperVelocity(_dashDirection.x, _stats.HyperSpeedX, _stats.JumpSpeed,
                _stats.HyperJumpYMultiplier, _context.GravitySign);
            _context.TransitionToState(new NormalState(_context, velocity, AirEntry.Hyper()));
            return true;
        }

        /// <summary>HY9 (Celeste SuperJump): yerde yatay dash sırasında zıplama; yatay SuperJumpH, dikey normal zıplama.
        /// Hak kuralları hyper'la aynı (HY3).</summary>
        private bool TrySuper()
        {
            if (!_context.IsGrounded || _context.JumpBufferTimer <= 0f || !IsSuperDirection(_dashDirection)) return false;

            _context.ConsumeJumpBuffer();
            if (_dashTimer + 1e-4f >= _stats.HyperRefillDelay) _context.RefillOnLand(ignoreDashCooldown: true);
            _context.PlayJumpFeedback();

            Vector2 velocity = HyperVelocity(_dashDirection.x, _stats.SuperJumpH, _stats.JumpSpeed, 1f, _context.GravitySign);
            _context.TransitionToState(new NormalState(_context, velocity, AirEntry.Hyper()));
            return true;
        }

        /// <summary>HY10 (Celeste SuperWallJump): duvar WallJumpCheckDistance içindeyken yukarı dash sırasında zıplama.
        /// Hak yenilemez. İki yanda duvar varsa önce sağdaki (W7 ile aynı sıra).</summary>
        private bool TryWallbounce()
        {
            if (_context.JumpBufferTimer <= 0f || !IsWallbounceDirection(_dashDirection, _context.GravitySign)) return false;

            float distance = _stats.WallJumpCheckDistance;
            int wallDirection = _context.IsWallWithin(1, distance) ? 1 : _context.IsWallWithin(-1, distance) ? -1 : 0;
            if (wallDirection == 0) return false;

            _context.ConsumeJumpBuffer();
            _context.PlayJumpFeedback();

            Vector2 velocity = WallbounceVelocity(wallDirection, _stats.SuperWallJumpH, _stats.SuperWallJumpSpeed, _context.GravitySign);
            _context.TransitionToState(new NormalState(_context, velocity, AirEntry.Wallbounce(_stats.SuperWallJumpVarTime)));
            return true;
        }

        private void ExitDashSequence()
        {
            Vector2 exitVelocity = EndVelocity(_dashDirection, _context.Velocity, _stats.EndDashSpeed, _stats.EndDashUpMult,
                SpeedScale, _context.GravitySign);
            _context.RecordDashEnd(_dashDirection);
            _context.TransitionToState(new NormalState(_context, exitVelocity, AirEntry.Fall()));
        }
    }
}