using New_Scripts.Platform;
using New_Scripts.Player.Visual;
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

        /// <summary>Son havaya girişin türü (inişten sonra da kalır); seri zıplama launch pad'i buradan görür.</summary>
        public AirEntryKind LastEntry { get; private set; }

        /// <summary>Spiral çıkışının fren tutma süresi sürüyor mu (SP8); iz efekti bunu okur.</summary>
        public bool IsInAirBrakeHold => !IsOnGround && _airBrakeHoldTimer > 0f;

        /// <summary>Slingshot fırlatışı hâlâ <see cref="PlayerStatsSO.SlingshotSwapMinSpeed"/> üstünde mi (takas bloğu okur).
        /// Bir kez altına inince geri açılmaz: düşerken yeniden hızlanmak fırlatış sayılmaz.</summary>
        public bool IsSlingshotFlight { get; set; }

        /// <summary>Duvarda kayıyor (W11; Celeste'teki gibi ayrı durum değil, havadaki düşüş sınırı). Animasyon ve hayalet okur.</summary>
        public bool IsWallSliding => !IsOnGround && _wallSlideDir != 0;
        // Kayılan duvarın yönü (−1 sol, 1 sağ, 0 kaymıyor); her hava adımında yeniden hesaplanır.
        private int _wallSlideDir;

        /// <summary>Hyper uçuşu sürüyor (AirEntry.IsHyper); yere inince biter.</summary>
        public bool IsHyperFlight => !IsOnGround && _isHyperFlight;
        private bool _isHyperFlight;

        /// <summary>Dash'li pad uçuşu sürüyor (AirEntry.IsDashLaunch); yere inince biter.</summary>
        public bool IsDashLaunchFlight => !IsOnGround && _isDashLaunchFlight;
        private bool _isDashLaunchFlight;

        // ---- Hava alanları: her havaya girişte BeginAir sıfırlar ----
        private Vector2 _currentVelocity;
        private float _grappleLockoutTimer;
        private float _coyoteTimer;
        private float _horizontalInputLockoutTimer;
        // W14 iade penceresi (Celeste wallBoostTimer / wallBoostDir).
        private float _wallBoostTimer;
        private int _wallBoostDir;
        // W15 hop bekleme (Celeste hopWaitX / hopWaitXSpeed).
        private int _hopWaitDir;
        private float _hopWaitSpeed;
        // Celeste forceMoveX = 0: yatay stick boş sayılır (climb hop).
        private float _neutralInputTimer;
        // Düşüş sınırı (K6): stick yerçekimi yönündeyken FastMaxFall'a açılır.
        private float _maxFall;
        // Taşıyan yüzeyden devralınan yatay hız. Hava sürtünmesi/ivmesi yalnızca oyuncunun kendi hızına
        // işler (yüzeyin referans çerçevesi); aksi halde 0.2 sn içinde sönüp duvar kaçardı.
        private float _carriedVelocityX;
        // Taşınan yatay hızın saniyedeki sönme miktarı (AirEntry.CarriedDecayTime); 0 = sönmez.
        private float _carriedDecayRate;
        private WallSpeedRetention _wallSpeedRetention;
        // Spiral çıkışı (SP8): kalan süre boyunca havadaki fren uygulanmaz (AirEntry.AirBrakeHoldTime).
        private float _airBrakeHoldTimer;
        // S12: yerden kanca. İp gevşek: yerdeyken boyu o anki mesafe, yerden ayrılınca kilitli; mesafe boya ulaşınca
        // salınım o boyla başlar.
        private bool _tethered;
        private float _tetherLength;
        public bool IsTethered => _tethered;
        // Kenardan yürüyerek, node boşluk tarafındayken düşüldü: salınımda ip kısalır (TetherReelLength).
        private bool _tetherReelIn;
        // Celeste AutoJump: zıplama tutması ve tepe yarım yerçekimi tuştan bağımsız (yukarı oda geçişi); yere inince biter.
        private bool _autoJump;
        // Zıplama tutması (H1): JumpHoldTime boyunca yukarı hız sabit; ShortHopEnabled açıkken yalnızca tuş basılıyken.
        private float _varJumpTimer;
        private float _varJumpSpeed;
        // Gövde esnemesi için son havaya giriş; EnterState bir kez tüketir.
        private AirEntryKind? _pendingSquash;
        // Tavan kenarından çıkmak için bu adımda verilen yana kayma (Celeste DuckCorrectSlide) sürüyor.
        private bool _duckSliding;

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
            else
            {
                ApplyAirVelocity();
                ApplyEntrySquash();
            }
        }

        private void ApplyEntrySquash()
        {
            if (_pendingSquash is not { } kind) return;
            _pendingSquash = null;
            if (_context.VFX != null) _context.VFX.PlayAirEntry(kind);
            // Yalnızca yerden zıplama çömelik kalabilir (Celeste); diğer girişlerde yer varsa kalkılır.
            if (kind != AirEntryKind.Jump) _context.TryUnduck();
            var squash = _context.Squash;
            if (squash != null && squash.Settings.TryGetEntryScale(kind, _context.Velocity, _context.GravitySign, out Vector2 scale))
            {
                if (_isDashLaunchFlight) squash.Squash(squash.Settings.DashLaunchContact, scale);
                else squash.Squash(scale);
            }
            // Esnemeden sonra: dinleyen (seri zıplama) ölçeği değiştirebilir.
            if (JumpSignal.FromEntry(kind) is { } jump) _context.RaiseJumped(jump);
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
            // İp salınıma ya da kanca durumuna geçmeden bu durumdan çıkılırsa (dash, tırmanma ...) bırakılır.
            if (_tethered) ReleaseTether();
            _context.GravityChanged -= OnGravityChanged;
            SetWallSlide(0);
        }

        /// <summary>Yerçekimine göre "yukarı" bileşeni: +1'de y, −1'de −y.</summary>
        private float Up(float worldY) => worldY * _context.GravitySign;

        /// <summary>Yerdeyken yön dönerse kenardan düşmüş gibi sayılır (tasarım §5.5b): coyote başlar, tamponlu zıplama
        /// korunur, hiçbir hak yenilenmez. Havadayken yalnızca değişken zıplama tutması biter.</summary>
        private void OnGravityChanged(int sign)
        {
            if (IsOnGround) LeaveGround(_context.Velocity, AirEntry.WalkOff(_stats.CoyoteTimeDuration));
            else _varJumpTimer = 0f;

            // G6: kayarken yön dönerse duvarda kalınır. Eski yöndeki kayma hızı yeni yönde "yükseliş" sayılıp kaymayı
            // keserdi; kayma hızı küçük olduğundan dikeyi sıfırlamak yeterli, kayma yeni yönde baştan hızlanır.
            if (_wallSlideDir != 0)
            {
                _currentVelocity.y = 0f;
                _context.Velocity = new Vector2(_context.Velocity.x, 0f);
            }
        }

        // =====================================================================
        // Yer ↔ hava sınırı
        // =====================================================================

        /// <summary>Yere iniş: hızın y'si sıfırlanır, kancalar bırakılır, kaynaklar yenilenir, iniş sesi/tozu/titreşimi.
        /// Sıra D2/W2/L2 kurallarına bağlı; değiştirme.</summary>
        private void OnLand(float fallSpeed = 0f)
        {
            var squash = _context.Squash;
            if (squash != null && fallSpeed > 0f)
                squash.Squash(SquashMath.LandingScale(fallSpeed, _stats.FastMaxFall, squash.Settings.Land));

            SetWallSlide(0);
            IsOnGround = true;
            IsSlingshotFlight = false;
            _autoJump = false;
            _context.ClearDashRecord();

            Vector2 currentVelocity = _context.Velocity;
            currentVelocity.y = 0f;
            _context.Velocity = currentVelocity;

            _context.LeftAnchor = null;
            // S12: yerden atılmış gevşek ip zıplayıp inince de kalır (tetik basılıyken).
            if (!_tethered) _context.RightAnchor = null;
            _context.RefillOnLand();

            if (Time.timeSinceLevelLoad > 0.1f)
            {
                if (_context.Audio != null) _context.Audio.PlayLand();
                if (_context.VFX != null) _context.VFX.PlayLand(fallSpeed);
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
            _isDashLaunchFlight = entry.IsDashLaunch;
            if (entry.Kind == AirEntryKind.WallJump) _context.ClearDashRecord();
            _currentVelocity = inheritedVelocity + new Vector2(0f, entry.CarriedVelocity.y);
            _carriedVelocityX = entry.CarriedVelocity.x;
            _carriedDecayRate = entry.CarriedDecayTime > 0f ? Mathf.Abs(_carriedVelocityX) / entry.CarriedDecayTime : 0f;
            _grappleLockoutTimer = entry.GrappleLockout;
            _coyoteTimer = entry.Coyote;
            _horizontalInputLockoutTimer = entry.HorizontalLockout;
            _wallBoostTimer = entry.WallBoostTime;
            _wallBoostDir = entry.WallBoostDirection;
            _hopWaitDir = entry.HopWaitDirection;
            _hopWaitSpeed = entry.HopWaitSpeed;
            _neutralInputTimer = entry.NeutralInputTime;
            _maxFall = _stats.MaxFall;
            _wallSpeedRetention = default;
            _airBrakeHoldTimer = entry.AirBrakeHoldTime;
            _autoJump = entry.AutoJump;
            _pendingSquash = entry.Kind;
            LastEntry = entry.Kind;
            _varJumpTimer = 0f;
            _varJumpSpeed = 0f;

            if (entry.VariableJump) BeginJumpHold(entry.JumpHoldTime > 0f ? entry.JumpHoldTime : _stats.JumpHoldTime);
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
            UpdateTether();
            _context.RefillDashOnGround();
            UpdateDuck();
            // K1–K3: dijital koşu, hedefe ivmeyle; yere inişte gelen hız kesilmez, buradan söner (K4).
            int moveX = IsEditorArmPosing ? 0 : RunMath.MoveX(_context.Input.LeftStick.x, _stats.MoveXThreshold);
            float velocityX = _context.IsDucking
                ? DuckedVelocityX()
                : RunMath.Step(_context.Velocity.x, moveX, _stats.MaxRun, _stats.RunAccel, _stats.RunReduce,
                    1f, Time.fixedDeltaTime);
            _context.Velocity = new Vector2(velocityX, _context.Velocity.y);
        }

        private bool HoldsDown => RunMath.MoveX(Up(_context.Input.LeftStick.y), _stats.MoveXThreshold) == -1;

        /// <summary>KH6 (Celeste): yerde stick aşağıdayken çömelir, bırakınca yer varsa kalkar.</summary>
        private void UpdateDuck()
        {
            if (!HoldsDown) _context.TryUnduck(stretch: true);
            else if (!IsEditorArmPosing) _context.Duck();
        }

        /// <summary>Çömelikken yürünmez, kayarak durulur. Durmuşken tavan kenarında sıkışıldıysa açık tarafa kayılır.</summary>
        private float DuckedVelocityX()
        {
            float velocityX = _duckSliding ? 0f : _context.Velocity.x;
            _duckSliding = false;
            velocityX = Mathf.MoveTowards(velocityX, 0f, _stats.DuckFriction * Time.fixedDeltaTime);
            if (velocityX != 0f || HoldsDown) return velocityX;

            const int steps = CornerCorrectionMath.Steps;
            Vector2 position = _context.PlayerRigidbody.position;
            for (int i = steps; i > 0; i--)
            {
                Vector2 offset = new Vector2(_stats.DuckCorrectCheck * i / steps, 0f);
                int side = _context.CanStandAt(position + offset) ? 1 : _context.CanStandAt(position - offset) ? -1 : 0;
                if (side == 0) continue;
                _duckSliding = true;
                return side * _stats.DuckCorrectSlide;
            }

            return 0f;
        }

        private void HandleGroundArmRouting()
        {
            // Sol stik yürümek içindir; sol kol yerdeyken nişan almaz.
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
                return _context.Input.IsLeftBumperHeld && GrabDirection() == 0;
#else
                return false;
#endif
            }
        }

        /// <summary>S12: yerden yalnızca sağ tetik; sıçrama yok, ip gevşek bağlanır ve oyuncu yerde serbest kalır.</summary>
        private void CheckGroundGrappleInput()
        {
            if (_tethered || !_context.Input.IsRightTriggerHeld || _context.RightAnchor.HasValue) return;
            if (_context.TryCastGrapple(ActiveArm.Right, _context.Input.RightStick, out Vector2 hitPoint, out Transform node))
            {
                _context.AttachAnchor(ActiveArm.Right, hitPoint, node);
                _tethered = true;
                _tetherLength = Vector2.Distance(_context.PlayerRigidbody.position, hitPoint);
            }
        }

        /// <summary>
        /// S12: gevşek ip. Tetik bırakılınca ip kopar. Yerdeyken boyu o anki mesafe (oyuncu serbestçe koşar); yerden
        /// ayrıldığı andaki boyda kilitlenir, mesafe boya ulaşınca salınım o boyla başlar. Salınıma geçildiyse true.
        /// </summary>
        private bool UpdateTether()
        {
            if (!_tethered) return false;
            if (!_context.Input.IsRightTriggerHeld || !_context.RightAnchor.HasValue)
            {
                ReleaseTether();
                return false;
            }

            Vector2 fromAnchor = _context.PlayerRigidbody.position - _context.RightAnchor.Value;
            float distance = fromAnchor.magnitude;
            if (IsOnGround)
            {
                // Sensör yerden kesildiyse durum henüz havaya geçmemiş olabilir (Update'i bekliyor): boy artık uzamaz.
                if (_context.IsGrounded) _tetherLength = distance;
                return false;
            }

            // İp ancak boyuna ulaşmışken ve oyuncu node'dan uzaklaşıyorken gerilir: kalkış anında mesafe boya eşittir,
            // node'a doğru zıplayan oyuncu gevşek ipte yükselir.
            bool movingAway = Vector2.Dot(_context.Velocity, fromAnchor) > 0f;
            if (distance < _tetherLength - 0.001f || !movingAway) return false;
            _tethered = false;
            float reel = _tetherReelIn ? _stats.TetherReelLength : 0f;
            _context.TransitionToState(new SwingingState(_context, ActiveArm.Right, _tetherLength, reel));
            return true;
        }

        private void ReleaseTether()
        {
            _tethered = false;
            _context.RightAnchor = null;
        }

        private void CheckLeaveGround()
        {
            if (_context.JumpBufferTimer > 0f)
            {
                _context.ConsumeJumpBuffer();
                _context.PlayJumpFeedback();
                // Aşağı bırakıldıysa zıplamadan önce kalkılır; basılıysa (ya da yer yoksa) çömelik zıplanır.
                UpdateDuck();

                float jumpX = JumpMath.HBoost(_context.Velocity.x, RunMath.MoveX(_context.Input.LeftStick.x, _stats.MoveXThreshold), _stats.JumpHBoost);
                Vector2 jumpVelocityVector = new Vector2(jumpX, _stats.JumpSpeed * _context.GravitySign);

                IMovingSurface movingSurface = _context.PhysicsHandler.CurrentMovingSurface;
                // Yerden zıplarken yalnızca boost'lu yüzeyde (JumpBoostMultiplier > 0) yüzey hızı eklenir.
                // Boost'suz yüzeyin hızı aktarılmaz: stick'in hava hızının üstüne binip çok hızlandırıyordu.
                if (movingSurface != null && movingSurface.JumpBoostMultiplier > 0f)
                    jumpVelocityVector += movingSurface.SurfaceVelocity * movingSurface.JumpBoostMultiplier;

                _tetherReelIn = false;
                LeaveGround(jumpVelocityVector, AirEntry.Jump());
            }
            else if (!_context.IsGrounded)
            {
                OnLeaveGround();
            }
        }

        /// <summary>Kenardan yürüyerek düşme: coyote açık (zıplanırsa coyote zıplaması).</summary>
        private void OnLeaveGround()
        {
            _tetherReelIn = _tethered && _context.RightAnchor.HasValue &&
                (_context.RightAnchor.Value.x - _context.PlayerRigidbody.position.x) * _context.Velocity.x > 0f;
            LeaveGround(_context.Velocity, AirEntry.WalkOff(_stats.CoyoteTimeDuration));
        }

        private void CheckGroundWallClimb()
        {
            int wall = GrabDirection();
            if (wall != 0) _context.TransitionToState(new ClimbState(_context, wall));
        }

        /// <summary>W10: iki bumper'dan herhangi biri; önce baktığı yöndeki duvar, yoksa diğeri. Dayanıklılık bittiyse 0.</summary>
        private int GrabDirection()
        {
            // Celeste: çömelikken duvara tutunulmaz.
            if (!_context.CanWallClimb || _context.IsDucking) return 0;
            bool held = _context.Input.IsLeftBumperHeld || _context.Input.IsRightBumperHeld;
            int facing = _context.FacingDirection.x < 0f ? -1 : 1;
            return ClimbMath.GrabDirection(held, facing, _context.CanGrabWall);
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
            if (UpdateTether()) return;
            DecrementTimers();
            // Celeste "falling unducking".
            if (Up(_currentVelocity.y) < 0f) _context.TryUnduck();

            if (_context.IsGrounded && Up(_currentVelocity.y) <= 0.01f)
            {
                // Hyper dahil inişte yatay hız korunur ve yerde söner (K4, HY7).
                OnLand(-Up(_currentVelocity.y));
                return;
            }

            HandleHorizontalObstructions();
            ApplyWallBoost();
            ApplyHopWait();
            UpdateWallSlide();
            ApplyCustomGravity();
            if (_wallSlideDir != 0) _context.ConsumeWallSlideTime(Time.fixedDeltaTime);
            ApplyAirMovement();
            HandleVerticalObstructions();
            if (_carriedDecayRate > 0f)
                _carriedVelocityX = Mathf.MoveTowards(_carriedVelocityX, 0f, _carriedDecayRate * Time.fixedDeltaTime);

            ApplyAirVelocity();
            if (_context.Velocity.magnitude < _stats.SlingshotSwapMinSpeed) IsSlingshotFlight = false;
        }

        /// <summary>Zıplama tutmasını şimdiki yukarı hızla başlatır (H1; yüzey boost'u dahil, Celeste varJumpSpeed).</summary>
        private void BeginJumpHold() => BeginJumpHold(_stats.JumpHoldTime);

        private void BeginJumpHold(float holdTime)
        {
            if (Up(_currentVelocity.y) <= 0f) return;
            _varJumpSpeed = _currentVelocity.y;
            _varJumpTimer = holdTime;
        }

        // Celeste gibi (PF-5): coyote once (HandleCoyoteJump buffer'i tuketir), sonra duvar yakinsa duvar ziplamasi;
        // temas, stick yonu ve dusus sart degil. Iki yanda duvar varsa once sag (Celeste WallJumpCheck(1)).
        private bool HandleAirWallJump()
        {
            if (_context.JumpBufferTimer <= 0f) return false;

            float distance = _stats.WallJumpCheckDistance;
            int wallDirection = _context.IsWallWithin(1, distance) ? 1
                : _context.IsWallWithin(-1, distance) ? -1 : 0;
            // Celeste: duvar zıplaması ayakta yapılır.
            if (wallDirection == 0 || !_context.TryUnduck()) return false;

            PerformWallJump(_context, wallDirection);
            return true;
        }

        /// <summary>
        /// W14 (Celeste wallBoost): stick boşken yapılan tırmanma zıplamasından sonraki pencerede duvardan uzağa basmak
        /// zıplamayı duvar zıplamasına çevirir ve tırmanma zıplamasının dayanıklılığını geri verir. Dikey hız değişmez.
        /// </summary>
        private void ApplyHopWait()
        {
            if (_hopWaitDir == 0) return;
            bool wallAhead = _context.IsWallWithin(_hopWaitDir, _stats.WallClimbContactTolerance);
            int step = ClimbMath.HopWaitStep(Up(_currentVelocity.y), wallAhead);
            if (step == 0) return;
            if (step > 0) _currentVelocity.x = _hopWaitSpeed;
            _hopWaitDir = 0;
        }

        private void ApplyWallBoost()
        {
            if (_wallBoostTimer <= 0f) return;
            int moveX = RunMath.MoveX(_context.Input.LeftStick.x, _stats.MoveXThreshold);
            if (!ClimbMath.TriggersWallBoost(_wallBoostTimer, _wallBoostDir, moveX)) return;

            _currentVelocity.x = _wallBoostDir * _stats.WallJumpHSpeed;
            _context.RefundWallStamina(_stats.ClimbJumpCost);
            _wallBoostTimer = 0f;
        }

        /// <summary>
        /// Duvardan dışarı zıplama (W5, W7, W9; Celeste WallJump): yatay WallJumpHSpeed, dikey tam zıplama (tutmalı),
        /// stick yatay basılıysa WallJumpForceTime boyunca yatay girdi kilitli, boşsa kilit yok (W13 neutral jump).
        /// Kayma süresini yenilemez (W4). Tutunurken stick duvardan uzaksa ClimbState de bunu çağırır (W5).
        /// </summary>
        internal static void PerformWallJump(PlayerController _context, int wallDirection)
        {
            PlayerStatsSO _stats = _context.Stats;
            _context.ConsumeJumpBuffer();
            if (_context.VibrationSettings != null && HapticManager.Instance != null)
                HapticManager.Instance.Vibrate(_context.VibrationSettings.Jump);

            Vector2 jumpVelocity = new Vector2(-wallDirection * _stats.WallJumpHSpeed, _stats.JumpSpeed * _context.GravitySign);

            IMovingSurface movingSurface = wallDirection == -1
                ? _context.PhysicsHandler.CurrentLeftMovingSurface
                : _context.PhysicsHandler.CurrentRightMovingSurface;

            // Boost'lu yüzeyde eski formül zıplama hızına eklenir; değilse yüzeyin hızı referans çerçevesi olarak taşınır.
            Vector2 surfaceAddition = SurfaceCarry.JumpAddition(movingSurface, Time.fixedDeltaTime, out bool boostedSurface);
            Vector2 carriedVelocity = Vector2.zero;
            if (boostedSurface) jumpVelocity += surfaceAddition;
            else carriedVelocity = surfaceAddition;

            _context.TransitionToState(new NormalState(_context, jumpVelocity,
                AirEntry.WallJump(ClimbMath.WallJumpForceTime(
                    RunMath.MoveX(_context.Input.LeftStick.x, _stats.MoveXThreshold), _stats.WallJumpForceTime), carriedVelocity)));
        }

        /// <summary>W11: stick duvara doğru, düşüyorken ve kayma süresi varken düşüş sınırı daralır (Celeste wallSlideDir).</summary>
        private void UpdateWallSlide()
        {
            int moveX = RunMath.MoveX(_context.Input.LeftStick.x, _stats.MoveXThreshold);
            bool stickTowardGravity = RunMath.MoveX(Up(_context.Input.LeftStick.y), _stats.MoveXThreshold) == -1;
            bool wall = moveX != 0 && _context.CanGrabWall(moveX);
            bool slide = WallSlideMath.ShouldSlide(Up(_currentVelocity.y), moveX, stickTowardGravity, wall,
                _context.CurrentWallSlideTime);
            SetWallSlide(slide ? moveX : 0);
        }

        /// <summary>Kayma bayrağı değişince taşıyan duvar ve sürekli titreşim (eski WallSlidingState Enter/Exit).</summary>
        private void SetWallSlide(int direction)
        {
            if (direction == _wallSlideDir) return;
            bool wasSliding = _wallSlideDir != 0;
            _wallSlideDir = direction;
            _context.PhysicsHandler.ClingingWallDirection = direction;

            if (HapticManager.Instance == null) return;
            if (direction != 0 && _context.VibrationSettings != null)
            {
                HapticManager.Instance.StartContinuousVibration(direction == -1
                    ? _context.VibrationSettings.WallSlideLeft
                    : _context.VibrationSettings.WallSlideRight);
            }
            else if (direction == 0 && wasSliding)
            {
                HapticManager.Instance.StopContinuousVibration();
            }
        }

        // Fizik adiminda sayilir (PF-6): sureler kare hizindan bagimsiz, her zaman ayni adim sayisi.
        private void DecrementTimers()
        {
            float dt = Time.fixedDeltaTime;
            if (_coyoteTimer > 0f) _coyoteTimer -= dt;
            if (_horizontalInputLockoutTimer > 0f) _horizontalInputLockoutTimer -= dt;
            if (_wallBoostTimer > 0f) _wallBoostTimer -= dt;
            if (_neutralInputTimer > 0f) _neutralInputTimer -= dt;
            if (_grappleLockoutTimer > 0f) _grappleLockoutTimer -= dt;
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
                if (_context.Audio != null) _context.Audio.PlayJump();
                if (_context.VibrationSettings != null && HapticManager.Instance != null)
                {
                    HapticManager.Instance.Vibrate(_context.VibrationSettings.Jump);
                }

                float jumpX = JumpMath.HBoost(_currentVelocity.x, RunMath.MoveX(_context.Input.LeftStick.x, _stats.MoveXThreshold), _stats.JumpHBoost);
                Vector2 jumpVelocityVector = new Vector2(jumpX, _stats.JumpSpeed * _context.GravitySign);

                IMovingSurface lastSurface = _context.PhysicsHandler.LastMovingSurface;
                if (lastSurface != null && lastSurface.JumpBoostMultiplier > 0f)
                {
                    // Boost taban hızın yerine geçer (platforms.md): devralınan hız tekrar eklenmesin.
                    _carriedVelocityX = 0f;
                    jumpVelocityVector += lastSurface.SurfaceVelocity * lastSurface.JumpBoostMultiplier;
                }

                _currentVelocity = jumpVelocityVector;
                _tetherReelIn = false;
                BeginJumpHold();
                if (_context.Squash != null) _context.Squash.Squash(_context.Squash.Settings.Jump);
                _context.RaiseJumped(JumpKind.Coyote);
            }
        }

        private void HandleAirTransitions()
        {
            if (CheckDashTransition()) return;

            if (_grappleLockoutTimer <= 0f)
            {
                ProcessGrappleInput();
            }

            ProcessWallInteraction();
        }

        private bool CheckDashTransition()
        {
            if (!_context.WantsDash) return false;

            _context.TransitionToState(new DashState(_context, _context.Input.LeftStick));
            return true;
        }

        // H1, H2, K6: bütün havaya girişlerde tek kural; ShortHopEnabled kapalıyken tuş hiçbir şeyi değiştirmez.
        private void ApplyCustomGravity()
        {
            float dt = Time.fixedDeltaTime;
            bool holdsJump = _autoJump || JumpMath.HoldsJump(_stats.ShortHopEnabled, _context.Input.IsJumpHeld);
            float up = Up(_currentVelocity.y);
            bool stickTowardGravity = RunMath.MoveX(Up(_context.Input.LeftStick.y), _stats.MoveXThreshold) == -1;

            _maxFall = JumpMath.MaxFallStep(_maxFall, stickTowardGravity, up, _stats.MaxFall, _stats.FastMaxFall,
                _stats.FastMaxAccel, dt);
            // W11: kayarken sınır bu adım için daralır (alanı değişmez, Celeste gibi).
            float fallLimit = _wallSlideDir != 0
                ? WallSlideMath.MaxFall(_context.CurrentWallSlideTime, _stats.WallSlideTime, _stats.WallSlideStartMax, _stats.MaxFall)
                : _maxFall;
            up = JumpMath.GravityStep(up, fallLimit, _stats.CoreGravity, _stats.HalfGravThreshold, holdsJump, dt);

            // Zıplama tutması: süre boyunca yukarı hız düşmez; kısa zıplamada tuş bırakılınca süre biter.
            if (_varJumpTimer > 0f)
            {
                if (holdsJump) up = JumpMath.HoldStep(up, Up(_varJumpSpeed));
                else _varJumpTimer = 0f;
                // Tutmadan sonra düşer: JumpHoldTime tam adım sayısı kadar tutar (0.2 sn = 12 adım, Celeste ile aynı).
                _varJumpTimer -= dt;
                if (_varJumpTimer < 1e-4f) _varJumpTimer = 0f; // float birikimi 13. adımı tutmasın
            }

            _currentVelocity.y = up * _context.GravitySign;

            // Hızlı düşüşte gövde uzar (Celeste spriteLerp).
            if (stickTowardGravity && _context.Squash != null)
            {
                float amount = SquashMath.FastFallAmount(-up, _stats.MaxFall, _stats.FastMaxFall);
                if (amount > 0f) _context.Squash.Squash(Vector2.Lerp(Vector2.one, _context.Squash.Settings.FastFall, amount));
            }
        }

        private void ApplyAirMovement()
        {
            if (_horizontalInputLockoutTimer > 0f) return;

            // K2–K3: yerdeki kuralın aynısı, ivme AirMult katı.
            int moveX = _neutralInputTimer > 0f ? 0 : RunMath.MoveX(_context.Input.LeftStick.x, _stats.MoveXThreshold);

            // Spiral çıkışı (SP8): tutma süresinde fren yok; stick'le hızlanma ve ters yöne basma çalışır.
            if (_airBrakeHoldTimer > 0f && RunMath.IsBraking(_currentVelocity.x, moveX, _stats.MaxRun)) return;

            _currentVelocity.x = RunMath.Step(_currentVelocity.x, moveX, _stats.MaxRun, _stats.RunAccel, _stats.RunReduce,
                _stats.AirMult, Time.fixedDeltaTime);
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
            PlayerController.ArmCastResult result = _context.CastArm(arm, direction);
            if (result == PlayerController.ArmCastResult.Miss) return;

            // Gevşek ip artık gerçek bir kol: kanca durumu onu kullanır, ExitState bırakmasın.
            _tethered = false;

            if (result == PlayerController.ArmCastResult.Sling)
                _context.TransitionToState(new SlingshotState(_context));
            else if (result == PlayerController.ArmCastResult.Dual)
                _context.TransitionToState(new DualSwingingState(_context));
            else
                _context.TransitionToState(new SwingingState(_context, arm));
        }

        private void ProcessWallInteraction()
        {
            // Celeste: havada yalnızca yükselmiyorken tutunulur. Tırmanma zıplamasının hemen geri tutunmaması bundan
            // (eski 0.2 sn kilit kalktı).
            if (Up(_currentVelocity.y) > 0f) return;
            int wall = GrabDirection();
            if (wall != 0) _context.TransitionToState(new ClimbState(_context, wall));
            // Kayma artık ayrı durum değil: UpdateWallSlide (CM9).
        }
    }
}
