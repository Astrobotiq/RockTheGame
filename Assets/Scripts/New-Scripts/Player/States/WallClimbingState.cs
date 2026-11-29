using New_Scripts.Platform;
using UnityEngine;

namespace New_Scripts.Player.States
{
    /// <summary>
    /// Karakterin duvara tutunma, tirmanma, duvardan ziplama limitlerini ve yuzey hizalama (snap) islemlerini ScriptableObject uzerinden yoneten durum sinifi.
    /// </summary>
    public class WallClimbingState : IPlayerState
    {
        private readonly PlayerController context;
        private readonly PlayerStatsSO stats;
        private readonly int wallDirection; 
        
        private bool warningTriggered;
        private float ledgeClimbTimer;
        private bool isLedgeDetected;

        public WallClimbingState(PlayerController context, int wallDirection)
        {
            this.context = context;
            this.stats = context.Stats;
            this.wallDirection = wallDirection;
        }

        public void EnterState()
        {
            context.PhysicsHandler.ClingingWallDirection = wallDirection;
            warningTriggered = context.CurrentWallStamina <= stats.StaminaWarningThreshold;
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
            context.ConsumeWallStamina(Time.deltaTime);

            if (!warningTriggered && context.CurrentWallStamina <= stats.StaminaWarningThreshold)
            {
                warningTriggered = true;
                // Ileride UI barini kirmizi yapip yanip sondurmek istersen cagriyi buraya ekleyebilirsin.
            }

            if (context.CurrentWallStamina <= 0f)
            {
                context.TransitionToState(new NormalState(context, Vector2.zero,
                    AirEntry.WallDrop(CurrentCarrierVelocity(), wallClimbLockout: 0.5f)));
                return;
            }

            // Check ledge climb
            var ledgeResult = context.CheckLedge(wallDirection);
            isLedgeDetected = ledgeResult.LedgeDetected;
            if (isLedgeDetected)
            {
                // Stick ekran-yönlü; kenardan çıkış yerçekimine karşı yöndedir (ters yerçekiminde stick aşağı).
                if (context.Input.LeftStick.y * context.GravitySign > 0.5f)
                {
                    ledgeClimbTimer += Time.deltaTime;
                    context.LedgeHoldTimerProgress = ledgeClimbTimer;
                    if (ledgeClimbTimer >= stats.LedgeClimbHoldTime)
                    {
                        context.TransitionToState(new LedgeClimbState(context, context.PlayerRigidbody.position, ledgeResult.ClimbTarget));
                        return;
                    }
                }
                else
                {
                    ledgeClimbTimer = 0f;
                    context.LedgeHoldTimerProgress = 0f;
                }
            }
            else
            {
                ledgeClimbTimer = 0f;
                context.LedgeHoldTimerProgress = 0f;
            }

            CheckInputTransitions();
        }

        public void FixedUpdateState()
        {
            float inputY = context.Input.LeftStick.y;
            if (isLedgeDetected && inputY * context.GravitySign > 0f)
            {
                inputY = 0f; // Lock upward climbing when at a ledge
            }
            // Duvar tolerans icinde uzaklastiysa (hareketli duvar, hizasiz collider) bu adimda duvara yapis.
            float pullX = 0f;
            if (context.TryMeasureWallGap(wallDirection, out float gap))
            {
                pullX = wallDirection * WallClingMath.ClosingSpeed(gap, stats.WallSnapSafetyOffset,
                    stats.WallClimbContactTolerance, Time.fixedDeltaTime);
            }

            context.Velocity = new Vector2(pullX, inputY * stats.ClimbSpeed);
        }

        private void CheckInputTransitions()
        {
            if (context.Input.IsDashPressed && context.HasDashCharge)
            {
                context.TransitionToState(new DashState(context, context.Input.LeftStick));
                return;
            }

            if (context.JumpBufferTimer > 0f)
            {
                context.ConsumeJumpBuffer();
                if (context.Audio != null) context.Audio.PlayJump();
                if (context.VibrationSettings != null && HapticManager.Instance != null)
                {
                    HapticManager.Instance.Vibrate(context.VibrationSettings.Jump);
                }
                Vector2 jumpVelocity = new Vector2(0f, stats.ClimbVerticalJumpVelocity * context.GravitySign);
                
                IMovingSurface movingSurface = wallDirection == -1 
                    ? context.PhysicsHandler.CurrentLeftMovingSurface 
                    : context.PhysicsHandler.CurrentRightMovingSurface;
                
                // Boost'lu yüzeyde eski formül jumpVelocity'ye eklenir; değilse yüzeyin hızı referans çerçevesi olarak taşınır.
                Vector2 surfaceAddition = SurfaceCarry.JumpAddition(movingSurface, Time.fixedDeltaTime, out bool bypassJumpGravity);
                Vector2 carriedVelocity = Vector2.zero;
                if (bypassJumpGravity) jumpVelocity += surfaceAddition;
                else carriedVelocity = surfaceAddition;

                context.TransitionToState(new NormalState(context, jumpVelocity,
                    AirEntry.ClimbJump(boostedSurface: bypassJumpGravity, carriedVelocity)));
                return;
            }

            bool isBumperHeld = wallDirection == -1 ? context.Input.IsLeftBumperHeld : context.Input.IsRightBumperHeld;
            if (!isBumperHeld)
            {
                // Oyuncu bumper'i biraktı: 0.2 sn tekrar tutunma kilidi.
                context.TransitionToState(new NormalState(context, Vector2.zero,
                    AirEntry.WallDrop(CurrentCarrierVelocity(), wallClimbLockout: 0.2f)));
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

        private Vector2 CurrentCarrierVelocity()
        {
            return SurfaceCarry.Velocity(context.PhysicsHandler.CurrentCarrier, Time.fixedDeltaTime);
        }

        public void ExitState()
        {
            context.PhysicsHandler.ClingingWallDirection = 0;
            context.LatestLedgeResult = default;
            context.LedgeHoldTimerProgress = 0f;
            context.UIController.StopStaminaWarning();

            if (HapticManager.Instance != null)
            {
                HapticManager.Instance.StopContinuousVibration();
            }
        }
    }
}