using New_Scripts.Platform;
using UnityEngine;

namespace New_Scripts.Player.States
{
    /// <summary>
    /// Normal hareket (Celeste StNormal): yerde koşu ve havadaki fizik tek durumda. Yerde olmak bir alandır
    /// (<see cref="IsOnGround"/>); yere iniş <see cref="OnLand"/>, yerden ayrılış <see cref="LeaveGround"/> ile olur,
    /// durum değişmez (docs/yer-hava-birlestirme-plani.md Aşama 2). Havaya giriş kuralı <see cref="AirEntry"/> profilidir.
    /// </summary>
    public class NormalState : IPlayerState
    {
        private readonly PlayerController _context;
        private readonly PlayerStatsSO _stats;

        public bool IsOnGround { get; private set; }

        /// <summary>Spiral çıkışının fren tutma süresi sürüyor mu (SP8); iz efekti bunu okur.</summary>
        public bool IsInAirBrakeHold => !IsOnGround && _airBrakeHoldTimer > 0f;

        /// <summary>Slingshot fırlatışı hâlâ <see cref="PlayerStatsSO.SlingshotSwapMinSpeed"/> üstünde mi (takas bloğu okur).
        /// Bir kez altına inince geri açılmaz: düşerken yeniden hızlanmak fırlatış sayılmaz.</summary>
        public bool IsSlingshotFlight { get; set; }

        /// <summary>Hyper uçuşu sürüyor (AirEntry.IsHyper); yere inince biter.</summary>
        public bool IsHyperFlight => !IsOnGround && _isHyperFlight;
        private bool _isHyperFlight;

        // ---- Hava alanları: her havaya girişte BeginAir sıfırlar ----
        private Vector2 _currentVelocity;
        private float _grappleLockoutTimer;
        private float _wallClimbLockoutTimer;
        private float _coyoteTimer;
        private float _horizontalInputLockoutTimer;
        private bool _isJumping;
        private bool _bypassJumpGravity;
        // Yalnızca boost'lu yüzeyden coyote zıplamasında açılır (HandleCoyoteJump).
        private bool _bypassApexHangGravity;
        private float _endEarlyGravityMultiplier;
        // Taşıyan yüzeyden devralınan yatay hız. Hava sürtünmesi/ivmesi yalnızca oyuncunun kendi hızına
        // işler (yüzeyin referans çerçevesi); aksi halde 0.2 sn içinde sönüp duvar kaçardı.
        private float _carriedVelocityX;
        // Taşınan yatay hızın saniyedeki sönme miktarı (AirEntry.CarriedDecayTime); 0 = sönmez.
        private float _carriedDecayRate;
        private WallSpeedRetention _wallSpeedRetention;
        // Spiral çıkışı (SP8): kalan süre boyunca havadaki fren uygulanmaz (AirEntry.AirBrakeHoldTime).
        private float _airBrakeHoldTimer;
        // Celeste değişken zıplaması (PlayerStatsSO.CelesteVariableJump): tuş basılıyken bu süre boyunca yukarı hız sabit.
        private bool _holdJump;
        private float _varJumpTimer;
        private float _varJumpSpeed;

        /// <summary>Yerde başlar: girişte iniş yan etkileri (<see cref="OnLand"/>) çalışır.</summary>
        public NormalState(PlayerController context)
        {
            _context = context;
            _stats = context.Stats;
            IsOnGround = true;
        }

        /// <summary>Havaya adı olan bir profille girer (<see cref="AirEntry"/>). Profil taşıma hızı içeriyorsa
        /// (<see cref="SurfaceCarry"/>) Y bileşeni normal hıza eklenir (yerçekimi sönümler), X bileşeni referans çerçevesi olarak taşınır.</summary>
        public NormalState(PlayerController context, Vector2 inheritedVelocity, AirEntry entry)
        {
            _context = context;
            _stats = context.Stats;
            BeginAir(inheritedVelocity, entry);
        }

        public void EnterState()
        {
            // LeaveGround aynı durumu yeniden EnterState'e sokar; çift abonelik olmasın.
            _context.GravityChanged -= OnGravityChanged;
            _context.GravityChanged += OnGravityChanged;
            if (IsOnGround) OnLand();
            else ApplyAirVelocity();
        }

        public void UpdateState()
        {
            if (IsOnGround) UpdateGround();
            else UpdateAir();
        }

        public void FixedUpdateState()
        {
            if (IsOnGround) FixedUpdateGround();
            else FixedUpdateAir();
        }

        public void ExitState()
        {
            _context.GravityChanged -= OnGravityChanged;
        }

        /// <summary>Yerçekimine göre "yukarı" bileşeni: +1'de y, −1'de −y.</summary>
        private float Up(float worldY) => worldY * _context.GravitySign;

        /// <summary>Yerdeyken yön dönerse kenardan düşmüş gibi sayılır (tasarım §5.5b): coyote başlar, tamponlu zıplama
        /// korunur, hiçbir hak yenilenmez. Havadayken yalnızca değişken zıplama tutması biter.</summary>
        private void OnGravityChanged(int sign)
        {
            if (IsOnGround) LeaveGround(_context.Velocity, AirEntry.WalkOff(_stats.CoyoteTimeDuration));
            else _varJumpTimer = 0f;
        }

        // =====================================================================
        // Yer ↔ hava sınırı
        // =====================================================================

        /// <summary>Yere iniş: hızın y'si sıfırlanır, kancalar bırakılır, kaynaklar yenilenir, iniş sesi/tozu/titreşimi.
        /// Sıra D2/W2/L2 kurallarına bağlı; değiştirme.</summary>
        private void OnLand()
        {
            IsOnGround = true;
            IsSlingshotFlight = false;

            Vector2 currentVelocity = _context.Velocity;
            currentVelocity.y = 0f;
            _context.Velocity = currentVelocity;

            _context.LeftAnchor = null;
            _context.RightAnchor = null;
            _context.RefillOnLand();

            if (Time.timeSinceLevelLoad > 0.1f)
            {
                if (_context.Audio != null) _context.Audio.PlayLand();
                if (_context.VFX != null) _context.VFX.PlayLandDust();
                if (_context.VibrationSettings != null && HapticManager.Instance != null)
                {
                    HapticManager.Instance.Vibrate(_context.VibrationSettings.Land);
                }
            }
        }

        /// <summary>Yerden havaya: profil uygulanır ve hız verilir. Aynı karede başka bir duruma geçilmişse
        /// (örneğin kanca) eskiden olduğu gibi bu durum geri gelir.</summary>
        private void LeaveGround(Vector2 velocity, AirEntry entry)
        {
            BeginAir(velocity, entry);
            if (_context.CurrentState == this) EnterState();
            else _context.TransitionToState(this);
        }

        /// <summary>Hava alanlarını profile göre baştan kurar (eskiden her seferinde yeni AirborneState).</summary>
        private void BeginAir(Vector2 inheritedVelocity, AirEntry entry)
        {
            IsOnGround = false;
            IsSlingshotFlight = false;
            _isHyperFlight = entry.IsHyper;
            _currentVelocity = inheritedVelocity + new Vector2(0f, entry.CarriedVelocity.y);
            _carriedVelocityX = entry.CarriedVelocity.x;
            _carriedDecayRate = entry.CarriedDecayTime > 0f ? Mathf.Abs(_carriedVelocityX) / entry.CarriedDecayTime : 0f;
            _isJumping = entry.IsJumping;
            _grappleLockoutTimer = entry.GrappleLockout;
            _wallClimbLockoutTimer = entry.WallClimbLockout;
            _coyoteTimer = entry.Coyote;
            _horizontalInputLockoutTimer = entry.HorizontalLockout;
            _bypassJumpGravity = entry.BypassJumpGravity;
            _bypassApexHangGravity = false;
            _endEarlyGravityMultiplier = Mathf.Clamp01(entry.EndEarlyGravityMultiplier);
            _wallSpeedRetention = default;
            _airBrakeHoldTimer = entry.AirBrakeHoldTime;
            _holdJump = false;
            _varJumpTimer = 0f;
            _varJumpSpeed = 0f;

            if (entry.VariableJump) TryBeginHoldJump(inheritedVelocity.y, entry.CarriedVelocity.y);
        }

        private void ApplyAirVelocity()
        {
            _context.Velocity = _currentVelocity + new Vector2(_carriedVelocityX, 0f);
        }

        // =====================================================================
        // Yerde
        // =====================================================================

        private void UpdateGround()
        {
            // Sıra eski GroundedState ile aynı: zıplama havaya geçirse de dash ve duvar kontrolü bu karede çalışır.
            HandleGroundArmRouting();
            CheckGroundGrappleInput();
            CheckLeaveGround();
            CheckDashTransition();
            CheckGroundWallClimb();
        }

        private void FixedUpdateGround()
        {
            float targetVelocityX = IsEditorArmPosing ? 0f : _context.Input.LeftStick.x * _stats.MoveSpeed;
            _context.Velocity = new Vector2(targetVelocityX, _context.Velocity.y);
        }

        private void HandleGroundArmRouting()
        {
            // Sol stik yürümek içindir; sol kol yerdeyken nişan almaz, zeminde sürünür.
            _context.LeftArm.UpdateArmRotation(IsEditorArmPosing ? _context.Input.LeftStick : Vector2.zero);
            _context.RightArm.UpdateArmRotation(_context.Input.RightStick);
        }

        /// <summary>
        /// Yalnızca editörde, tanıtım/gösterim için: yerde LB basılıyken ve sola tutunulacak duvar yokken
        /// sol stik yürütmez, sol kolu oynatır. Build'de her zaman false.
        /// </summary>
        private bool IsEditorArmPosing
        {
            get
            {
#if UNITY_EDITOR
                return _context.Input.IsLeftBumperHeld
                       && !(_context.CanWallClimb && _context.CanGrabWall(-1));
#else
                return false;
#endif
            }
        }

        private void CheckGroundGrappleInput()
        {
            if (_context.Input.IsRightTriggerHeld && !_context.RightAnchor.HasValue)
            {
                if (_context.TryCastGrapple(_context.Input.RightStick, out Vector2 hitPoint, out Transform node))
                {
                    _context.AttachAnchor(ActiveArm.Right, hitPoint, node);
                    _context.TransitionToState(new SwingingState(_context, ActiveArm.Right, wasGrounded: true));
                }
            }
        }

        private void CheckLeaveGround()
        {
            if (_context.JumpBufferTimer > 0f)
            {
                _context.ConsumeJumpBuffer();
                _context.PlayJumpFeedback();

                Vector2 jumpVelocityVector = new Vector2(_context.Velocity.x, _stats.JumpVelocity * _context.GravitySign);

                IMovingSurface movingSurface = _context.PhysicsHandler.CurrentMovingSurface;
                // Yerden zıplarken yalnızca boost'lu yüzeyde (JumpBoostMultiplier > 0) yüzey hızı eklenir.
                // Boost'suz yüzeyin hızı aktarılmaz: stick'in hava hızının üstüne binip çok hızlandırıyordu.
                bool boostedSurface = false;
                if (movingSurface != null && movingSurface.JumpBoostMultiplier > 0f)
                {
                    jumpVelocityVector += movingSurface.SurfaceVelocity * movingSurface.JumpBoostMultiplier;
                    boostedSurface = true;
                }

                LeaveGround(jumpVelocityVector, AirEntry.Jump(boostedSurface));
            }
            else if (!_context.IsGrounded)
            {
                OnLeaveGround();
            }
        }

        /// <summary>Kenardan yürüyerek düşme: coyote açık (zıplanırsa coyote zıplaması).</summary>
        private void OnLeaveGround()
        {
            LeaveGround(_context.Velocity, AirEntry.WalkOff(_stats.CoyoteTimeDuration));
        }

        private void CheckGroundWallClimb()
        {
            if (!_context.CanWallClimb) return;

            if (_context.Input.IsLeftBumperHeld && _context.CanGrabWall(-1))
            {
                _context.TransitionToState(new WallClimbingState(_context, -1));
                return;
            }

            if (_context.Input.IsRightBumperHeld && _context.CanGrabWall(1))
            {
                _context.TransitionToState(new WallClimbingState(_context, 1));
            }
        }

        // =====================================================================
        // Havada
        // =====================================================================

        private void UpdateAir()
        {
            HandleAirArmRouting();
            HandleCoyoteJump();
            if (HandleAirWallJump()) return;
            HandleAirTransitions();
        }

        private void FixedUpdateAir()
        {
            DecrementTimers();

            if (_context.IsGrounded && Up(_currentVelocity.y) <= 0.01f)
            {
                // Hyper hızı inişte korunmaz: yoksa iniş anında zıplayınca hızın kalması kare hızına bağlı olurdu.
                if (_isHyperFlight)
                    _context.Velocity = new Vector2(_context.Input.LeftStick.x * _stats.MoveSpeed, _context.Velocity.y);
                OnLand();
                return;
            }

            HandleHorizontalObstructions();
            ApplyCustomGravity();
            ApplyAirMovement();
            HandleVerticalObstructions();
            if (_carriedDecayRate > 0f)
                _carriedVelocityX = Mathf.MoveTowards(_carriedVelocityX, 0f, _carriedDecayRate * Time.fixedDeltaTime);

            ApplyAirVelocity();
            if (_context.Velocity.magnitude < _stats.SlingshotSwapMinSpeed) IsSlingshotFlight = false;
        }

        /// <summary>Celeste modunda zıplamanın başlangıç hızını düşürür ve tutma süresini başlatır (tam yükseklik aynı kalır).</summary>
        private void TryBeginHoldJump(float jumpSpeed, float carriedY)
        {
            float upSpeed = Up(jumpSpeed);
            if (!_stats.CelesteVariableJump || upSpeed <= 0f) return;

            _holdJump = true;
            _currentVelocity.y = PlayerStatsSO.HoldJumpSpeed(upSpeed, Mathf.Abs(_stats.Gravity), _stats.VarJumpTime) * _context.GravitySign + carriedY;
            _varJumpSpeed = _currentVelocity.y;
            _varJumpTimer = _stats.VarJumpTime;
        }

        // Celeste gibi (PF-5): coyote once (HandleCoyoteJump buffer'i tuketir), sonra duvar yakinsa duvar ziplamasi;
        // temas, stick yonu ve dusus sart degil. Iki yanda duvar varsa once sag (Celeste WallJumpCheck(1)).
        private bool HandleAirWallJump()
        {
            if (_context.JumpBufferTimer <= 0f) return false;

            float distance = _stats.WallJumpCheckDistance;
            int wallDirection = _context.IsWallWithin(1, distance) ? 1
                : _context.IsWallWithin(-1, distance) ? -1 : 0;
            if (wallDirection == 0) return false;

            WallSlidingState.PerformWallJump(_context, wallDirection);
            return true;
        }

        // Fizik adiminda sayilir (PF-6): sureler kare hizindan bagimsiz, her zaman ayni adim sayisi.
        private void DecrementTimers()
        {
            float dt = Time.fixedDeltaTime;
            if (_coyoteTimer > 0f) _coyoteTimer -= dt;
            if (_horizontalInputLockoutTimer > 0f) _horizontalInputLockoutTimer -= dt;
            if (_grappleLockoutTimer > 0f) _grappleLockoutTimer -= dt;
            if (_wallClimbLockoutTimer > 0f) _wallClimbLockoutTimer -= dt;
            if (_varJumpTimer > 0f) _varJumpTimer -= dt;
            if (_airBrakeHoldTimer > 0f) _airBrakeHoldTimer -= dt;
        }

        private void HandleAirArmRouting()
        {
            _context.LeftArm.UpdateArmRotation(_context.Input.LeftStick);
            _context.RightArm.UpdateArmRotation(_context.Input.RightStick);
        }

        private void HandleCoyoteJump()
        {
            if (_coyoteTimer > 0f && _context.JumpBufferTimer > 0f)
            {
                _context.ConsumeJumpBuffer();
                _coyoteTimer = 0f;
                _isJumping = true;
                if (_context.Audio != null) _context.Audio.PlayJump();
                if (_context.VibrationSettings != null && HapticManager.Instance != null)
                {
                    HapticManager.Instance.Vibrate(_context.VibrationSettings.Jump);
                }

                Vector2 jumpVelocityVector = new Vector2(_currentVelocity.x, _stats.JumpVelocity * _context.GravitySign);

                IMovingSurface lastSurface = _context.PhysicsHandler.LastMovingSurface;
                if (lastSurface != null && lastSurface.JumpBoostMultiplier > 0f)
                {
                    // Boost taban hızın yerine geçer (platforms.md): devralınan hız tekrar eklenmesin.
                    _carriedVelocityX = 0f;
                    jumpVelocityVector += lastSurface.SurfaceVelocity * lastSurface.JumpBoostMultiplier;
                    _bypassApexHangGravity = true;
                }

                _currentVelocity = jumpVelocityVector;
                if (!_bypassApexHangGravity) TryBeginHoldJump(jumpVelocityVector.y, 0f);
            }
        }

        private void HandleAirTransitions()
        {
            if (CheckDashTransition()) return;

            if (_grappleLockoutTimer <= 0f)
            {
                ProcessGrappleInput();
            }

            if (_wallClimbLockoutTimer <= 0f)
            {
                ProcessWallInteraction();
            }
        }

        private bool CheckDashTransition()
        {
            if (!_context.Input.IsDashPressed || !_context.HasDashCharge) return false;

            _context.TransitionToState(new DashState(_context, _context.Input.LeftStick));
            return true;
        }

        private void ApplyCustomGravity()
        {
            float gravityMultiplier = 1f;
            // Yükselme/düşme koşulları yerçekimine göre: up > 0 = yerçekimine karşı gidiyor.
            float up = Up(_currentVelocity.y);

            if (_isJumping)
            {
                if (_bypassJumpGravity)
                {
                    if (up < 0f)
                    {
                        gravityMultiplier = _stats.FallGravityMultiplier;
                    }
                    else if (up > 0f)
                    {
                        gravityMultiplier = _stats.JumpEndEarlyGravityMultiplier * _endEarlyGravityMultiplier;
                    }
                }
                else
                {
                    if (up < 0f)
                    {
                        gravityMultiplier = _stats.FallGravityMultiplier;
                    }
                    else if (!_holdJump && up > 0f && !_context.Input.IsJumpHeld)
                    {
                        gravityMultiplier = _stats.JumpEndEarlyGravityMultiplier * _endEarlyGravityMultiplier;
                    }
                    else if (!_bypassApexHangGravity && (!_holdJump || _context.Input.IsJumpHeld)
                             && Mathf.Abs(_currentVelocity.y) < _stats.ApexThreshold)
                    {
                        gravityMultiplier = _stats.ApexHangGravityMultiplier;
                    }
                }
            }

            float gravityStep = _stats.Gravity * gravityMultiplier * Time.fixedDeltaTime * _context.GravitySign;
            _currentVelocity.y += gravityStep;
            _currentVelocity.y = _context.GravitySign * Mathf.Max(Up(_currentVelocity.y), _stats.TerminalVelocity);

            // Celeste: tuş basılıyken yukarı hız tutma süresi boyunca düşmez; bırakınca süre biter.
            if (_varJumpTimer > 0f)
            {
                if (_context.Input.IsJumpHeld)
                    _currentVelocity.y = _context.GravitySign * Mathf.Max(Up(_currentVelocity.y), Up(_varJumpSpeed));
                else _varJumpTimer = 0f;
            }
        }

        private void ApplyAirMovement()
        {
            if (_horizontalInputLockoutTimer > 0f) return;

            float moveInput = _context.Input.LeftStick.x;
            float targetX = moveInput * _stats.MoveSpeed * _stats.AirControlMultiplier;
            float maxX = _stats.MoveSpeed * _stats.AirControlMultiplier;
            bool hasInput = Mathf.Abs(moveInput) >= 0.05f;
            float accel = !hasInput ? _stats.AirDrag : _stats.AirAcceleration;
            bool braking = !hasInput;

            // Celeste RunReduce: sinirin ustundeyken ayni yone basmak momentumu daha yavas sondurur (3.4 #3).
            if (hasInput && Mathf.Abs(_currentVelocity.x) > maxX && Mathf.Sign(_currentVelocity.x) == Mathf.Sign(moveInput))
            {
                accel = _stats.AirOverspeedReduce;
                braking = true;
            }

            // Spiral çıkışı (SP8): tutma süresinde fren yok; stick'le hızlanma ve ters yöne basma çalışır.
            if (braking && _airBrakeHoldTimer > 0f) return;

            _currentVelocity.x = Mathf.MoveTowards(_currentVelocity.x, targetX, accel * Time.fixedDeltaTime);
        }

        // Duvara carpan yatay hiz sifirlanir; duvar WallSpeedRetentionTime icinde biterse geri verilir (PF-4).
        private void HandleHorizontalObstructions()
        {
            _currentVelocity.x = _wallSpeedRetention.Step(_currentVelocity.x, _context.IsTouchingLeftWall,
                _context.IsTouchingRightWall, _stats.WallSpeedRetentionTime, Time.fixedDeltaTime);
        }

        private void HandleVerticalObstructions()
        {
            if (Up(_currentVelocity.y) > 0f && _context.IsTouchingCeiling)
            {
                _currentVelocity.y = 0f;
                _varJumpTimer = 0f;
            }
        }

        private void ProcessGrappleInput()
        {
            if (_context.Input.IsLeftTriggerHeld && !_context.LeftAnchor.HasValue)
            {
                AttemptGrappleTransition(_context.Input.LeftStick, ActiveArm.Left);
            }
            else if (_context.Input.IsRightTriggerHeld && !_context.RightAnchor.HasValue)
            {
                AttemptGrappleTransition(_context.Input.RightStick, ActiveArm.Right);
            }
        }

        private void AttemptGrappleTransition(Vector2 direction, ActiveArm arm)
        {
            if (_context.TryCastGrapple(direction, out Vector2 hitPoint, out Transform node))
            {
                _context.AttachAnchor(arm, hitPoint, node);

                EvaluateFinalGrappleState();
            }
        }

        private void EvaluateFinalGrappleState()
        {
            if (_context.LeftAnchor.HasValue && _context.RightAnchor.HasValue)
            {
                if (_context.CheckNodeCoincidence() && _context.CanSlingshot)
                {
                    _context.TransitionToState(new SlingshotState(_context));
                }
                else
                {
                    _context.TransitionToState(new DualSwingingState(_context));
                }
            }
            else if (_context.LeftAnchor.HasValue)
            {
                _context.TransitionToState(new SwingingState(_context, ActiveArm.Left));
            }
            else if (_context.RightAnchor.HasValue)
            {
                _context.TransitionToState(new SwingingState(_context, ActiveArm.Right));
            }
        }

        private void ProcessWallInteraction()
        {
            if (_context.CanWallClimb)
            {
                if (_context.Input.IsLeftBumperHeld && _context.CanGrabWall(-1))
                {
                    _context.TransitionToState(new WallClimbingState(_context, -1));
                    return;
                }

                if (_context.Input.IsRightBumperHeld && _context.CanGrabWall(1))
                {
                    _context.TransitionToState(new WallClimbingState(_context, 1));
                    return;
                }
            }

            if (Up(_currentVelocity.y) < 0f && _context.CurrentWallSlideTime > 0f)
            {
                if (_context.Input.LeftStick.x < -0.1f && _context.CanGrabWall(-1))
                {
                    _context.TransitionToState(new WallSlidingState(_context, -1));
                }
                else if (_context.Input.LeftStick.x > 0.1f && _context.CanGrabWall(1))
                {
                    _context.TransitionToState(new WallSlidingState(_context, 1));
                }
            }
        }
    }
}
