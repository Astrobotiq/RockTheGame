using New_Scripts.Platform;
using UnityEngine;

namespace New_Scripts.Player.States
{
    /// <summary>
    /// Duvara tutunma (Celeste StClimb; W1, W10, W12): iki bumper'dan herhangi biri basılıyken tutulur, stick dijital
    /// yukarı/aşağı ClimbUpSpeed/ClimbDownSpeed, dayanıklılık yapılana göre harcanır (ClimbMath). Bitince düşer, kilit yok.
    /// </summary>
    public class ClimbState : IPlayerState
    {
        private readonly PlayerController context;
        private readonly PlayerStatsSO stats;
        private readonly int wallDirection; 
        
        private bool isLedgeDetected;

        public ClimbState(PlayerController context, int wallDirection)
        {
            this.context = context;
            this.stats = context.Stats;
            this.wallDirection = wallDirection;
        }

        public void EnterState()
        {
            context.PhysicsHandler.ClingingWallDirection = wallDirection;
            context.Velocity = Vector2.zero; 
            
            Vector2 direction = wallDirection == -1 ? Vector2.left : Vector2.right;
            RaycastHit2D hit = Physics2D.Raycast(context.PlayerCollider.bounds.center, direction, stats.WallSnapRaycastDistance, context.GroundLayerMask);
            
            if (hit.collider != null)
            {
                float extentsX = context.PlayerCollider.bounds.extents.x;
                float snapX = hit.point.x - (direction.x * (extentsX + stats.WallSnapSafetyOffset));
                
                context.PlayerRigidbody.position = new Vector2(snapX, context.PlayerRigidbody.position.y);
            }
            
            context.UIController.ShowStaminaBar();
            context.ResetWallSlideTime();

            if (context.VibrationSettings != null && HapticManager.Instance != null)
            {
                var profile = wallDirection == -1 
                    ? context.VibrationSettings.WallClimbLeft 
                    : context.VibrationSettings.WallClimbRight;
                HapticManager.Instance.StartContinuousVibration(profile);
            }
        }

        public void UpdateState()
        {
            CheckInputTransitions();
        }

        public void FixedUpdateState()
        {
            // Stick ekran-yönlü; "yukarı" yerçekimine karşı. Dijital, Celeste gibi.
            int moveUp = RunMath.MoveX(context.Input.LeftStick.y * context.GravitySign, stats.MoveXThreshold);

            // W15: kenarda (tepesi güvenli: CheckLedge ölüm katmanını eler) yukarı tırmanmak climb hop'tur.
            isLedgeDetected = context.CheckLedge(wallDirection).LedgeDetected;
            if (ClimbMath.ShouldHop(isLedgeDetected, moveUp))
            {
                ClimbHop();
                return;
            }

            // W1: dayanıklılık yapılana göre; W12: bitince düşer, tutunma kilidi yok (yere inene kadar tutunamaz).
            context.ConsumeWallStamina(ClimbMath.CostPerSecond(moveUp, stats.ClimbUpCost, stats.ClimbStillCost) * Time.fixedDeltaTime);
            if (context.CurrentWallStamina <= 0f)
            {
                context.TransitionToState(new NormalState(context, Vector2.zero, AirEntry.WallDrop(CurrentCarrierVelocity())));
                return;
            }

            // Duvar tolerans icinde uzaklastiysa (hareketli duvar, hizasiz collider) bu adimda duvara yapis.
            float pullX = 0f;
            if (context.TryMeasureWallGap(wallDirection, out float gap))
            {
                pullX = wallDirection * WallClingMath.ClosingSpeed(gap, stats.WallSnapSafetyOffset,
                    stats.WallClimbContactTolerance, Time.fixedDeltaTime);
            }

            float up = ClimbMath.Velocity(moveUp, stats.ClimbUpSpeed, stats.ClimbDownSpeed);
            context.Velocity = new Vector2(pullX, up * context.GravitySign);
        }

        private void CheckInputTransitions()
        {
            if (context.WantsDash)
            {
                context.TransitionToState(new DashState(context, context.Input.LeftStick));
                return;
            }

            if (context.JumpBufferTimer > 0f)
            {
                // W5: stick duvardan uzaksa duvar zıplaması (kayarkenkiyle aynı yol), değilse tırmanma zıplaması.
                int moveX = RunMath.MoveX(context.Input.LeftStick.x, stats.MoveXThreshold);
                if (ClimbMath.IsWallJump(moveX, wallDirection))
                {
                    NormalState.PerformWallJump(context, wallDirection);
                    return;
                }

                context.ConsumeJumpBuffer();
                // W1: tırmanma zıplaması bütçenin 1/4'ü; yerdeyken bedava (Celeste).
                if (!context.IsGrounded) context.ConsumeWallStamina(stats.ClimbJumpCost);
                if (context.Audio != null) context.Audio.PlayJump();
                if (context.VibrationSettings != null && HapticManager.Instance != null)
                {
                    HapticManager.Instance.Vibrate(context.VibrationSettings.Jump);
                }
                Vector2 jumpVelocity = new Vector2(0f, stats.JumpSpeed * context.GravitySign);
                
                IMovingSurface movingSurface = wallDirection == -1 
                    ? context.PhysicsHandler.CurrentLeftMovingSurface 
                    : context.PhysicsHandler.CurrentRightMovingSurface;
                
                // Boost'lu yüzeyde eski formül jumpVelocity'ye eklenir; değilse yüzeyin hızı referans çerçevesi olarak taşınır.
                Vector2 surfaceAddition = SurfaceCarry.JumpAddition(movingSurface, Time.fixedDeltaTime, out bool bypassJumpGravity);
                Vector2 carriedVelocity = Vector2.zero;
                if (bypassJumpGravity) jumpVelocity += surfaceAddition;
                else carriedVelocity = surfaceAddition;

                context.TransitionToState(new NormalState(context, jumpVelocity,
                    AirEntry.ClimbJump(carriedVelocity, ClimbMath.WallBoostDirection(moveX, wallDirection), stats.ClimbJumpBoostTime)));
                return;
            }

            // W10: iki bumper'dan herhangi biri tutar; ikisi de bırakılınca düşer (kilit yok).
            if (!context.Input.IsLeftBumperHeld && !context.Input.IsRightBumperHeld)
            {
                context.TransitionToState(new NormalState(context, Vector2.zero, AirEntry.WallDrop(CurrentCarrierVelocity())));
                return;
            }

            bool isTouching = wallDirection == -1 ? context.IsTouchingLeftWall : context.IsTouchingRightWall;
            if (!isTouching && !context.TryMeasureWallGap(wallDirection, out _))
            {
                // Bumper basili ama duvar tolerans disinda: gercek temas kaybi, kilit yok (duvar donerse hemen tutunulur).
                context.TransitionToState(new NormalState(context, Vector2.zero,
                    AirEntry.WallDrop(CurrentCarrierVelocity())));
            }
        }

        /// <summary>
        /// W15 (Celeste ClimbHop): yukarı ClimbHopY, duvara doğru ClimbHopX. Yatay hız gövde duvarın üstüne çıkınca verilir
        /// (NormalState hop bekleme), ClimbHopForceTime boyunca yatay stick boş sayılır (hava sürtünmesi çalışır, Celeste forceMoveX = 0). Kontrol kilitlenmez: dash ve kanca iptal eder.
        /// </summary>
        private void ClimbHop()
        {
            Vector2 velocity = new Vector2(0f, stats.ClimbHopY * context.GravitySign);
            context.TransitionToState(new NormalState(context, velocity,
                AirEntry.ClimbHop(wallDirection, wallDirection * stats.ClimbHopX, stats.ClimbHopForceTime, CurrentCarrierVelocity())));
        }

        private Vector2 CurrentCarrierVelocity()
        {
            return SurfaceCarry.Velocity(context.PhysicsHandler.CurrentCarrier, Time.fixedDeltaTime);
        }

        public void ExitState()
        {
            context.PhysicsHandler.ClingingWallDirection = 0;
            context.LatestLedgeResult = default;
            context.UIController.StopStaminaWarning();

            if (HapticManager.Instance != null)
            {
                HapticManager.Instance.StopContinuousVibration();
            }
        }
    }
}