using UnityEngine;

namespace New_Scripts.Player.States
{
    /// <summary>
    /// Karakterin iki farkli kanca noktasina ayni anda tutundugu durumu yonetir. 
    /// Verilerini ScriptableObject uzerinden okur ve Hooke yasasi (yay fizigi) kullanarak sarkaç/esneme mekanigini isletir.
    /// </summary>
    public class DualSwingingState : IPlayerState, INodeReleaseHandler
    {
        private readonly PlayerController context;
        private readonly PlayerStatsSO stats;

        private float leftRopeLength;
        private float rightRopeLength;
        private Vector2 currentVelocity;
        // Hareketli node ataleti: iki node'un ortalama hızı, sınırlı ivmeyle yumuşatılmış
        private Vector2 pivotVelocity;

        public DualSwingingState(PlayerController context)
        {
            this.context = context;
            this.stats = context.Stats;
        }

        public void EnterState()
        {
            if (!context.LeftAnchor.HasValue || !context.RightAnchor.HasValue)
            {
                context.TransitionToState(new NormalState(context, context.Velocity, AirEntry.Fall()));
                return;
            }

            leftRopeLength = Vector2.Distance(context.PlayerRigidbody.position, context.LeftAnchor.Value);
            rightRopeLength = Vector2.Distance(context.PlayerRigidbody.position, context.RightAnchor.Value);
            context.SetArmRopeLengths(leftRopeLength, rightRopeLength);
            // Gelen hız dünyaya göre; yaylar node'lara göre çalışır.
            pivotVelocity = MeanAnchorVelocity();
            currentVelocity = context.Velocity - pivotVelocity;
            
            context.ResetDash();

            if (context.Audio != null)
            {
                context.Audio.PlayGrappleConnect();
            }
        }

        public void UpdateState()
        {
            HandleArmRouting();
            CheckInputTransitions();
        }

        public void FixedUpdateState()
        {
            ApplyDualSpringPhysics();
        }

        public void ExitState()
        {
            context.SetArmRopeLengths(null, null);
        }

        private void HandleArmRouting()
        {
            context.LeftArm.UpdateArmRotation((context.LeftAnchor.Value - context.PlayerRigidbody.position).normalized);
            context.RightArm.UpdateArmRotation((context.RightAnchor.Value - context.PlayerRigidbody.position).normalized);
        }

        private void CheckInputTransitions()
        {
            bool leftHeld = context.Input.IsLeftTriggerHeld;
            bool rightHeld = context.Input.IsRightTriggerHeld;

            if (!leftHeld && !rightHeld)
            {
                // Hareketli node'lardan bırakış: node hızlarının ortalaması taşınır.
                Vector2 nodeVelocity = (context.AnchorReleaseVelocity(ActiveArm.Left) + context.AnchorReleaseVelocity(ActiveArm.Right))
                                       * (0.5f * stats.MovingNodeLaunchMultiplier);
                context.LeftAnchor = null;
                context.RightAnchor = null;
                context.TransitionToState(new NormalState(context, currentVelocity, AirEntry.SwingRelease(nodeVelocity, stats.MovingNodeCarryDecayTime)));
                return;
            }

            if (!leftHeld)
            {
                context.LeftAnchor = null;
                context.TransitionToState(new SwingingState(context, ActiveArm.Right));
                return;
            }

            if (!rightHeld)
            {
                context.RightAnchor = null;
                context.TransitionToState(new SwingingState(context, ActiveArm.Left));
                return;
            }
        }

        /// <summary>
        /// Kollardan birinin node'u tutulamaz hale geldi (kapanan çiçek): tetik bırakılmış gibi diğer kolla tek kancaya
        /// düşer, bırakılan kolun node'undan itme hıza eklenir.
        /// </summary>
        public void ReleaseByNode(ActiveArm arm, Vector2 impulse)
        {
            context.Velocity += impulse;

            if (arm == ActiveArm.Left)
            {
                context.LeftAnchor = null;
                context.TransitionToState(new SwingingState(context, ActiveArm.Right));
            }
            else
            {
                context.RightAnchor = null;
                context.TransitionToState(new SwingingState(context, ActiveArm.Left));
            }
        }

        private void ApplyDualSpringPhysics()
        {
            currentVelocity.y -= stats.SwingGravity * Time.fixedDeltaTime * context.GravitySign;

            // Node'ların ivmesi ters yönde yaylara geçer (tek kancayla aynı kural).
            Vector2 previousPivot = pivotVelocity;
            pivotVelocity = Vector2.MoveTowards(pivotVelocity, MeanAnchorVelocity(), stats.MovingNodeMaxPivotAccel * Time.fixedDeltaTime);
            currentVelocity -= (pivotVelocity - previousPivot) * stats.MovingNodeInertia;

            float playerInputX = SwingInput.DualX(GameplaySettingsSO.Instance.SwingStickMode,
                context.Input.LeftStick, context.Input.RightStick);
            currentVelocity.x += playerInputX * stats.DualSwingForceMultiplier * Time.fixedDeltaTime;

            currentVelocity += CalculateSpringForce(context.LeftAnchor.Value, leftRopeLength);
            currentVelocity += CalculateSpringForce(context.RightAnchor.Value, rightRopeLength);

            // Hareketli node: yaylar node'a göre çalışır, oyuncu iki node'un ortalama kaymasıyla taşınır.
            Vector2 carry = (context.AnchorDelta(ActiveArm.Left) + context.AnchorDelta(ActiveArm.Right)) * 0.5f;

            Vector2 playerPos = context.PlayerRigidbody.position;
            Vector2 movementDelta = currentVelocity * Time.fixedDeltaTime + carry;

            RaycastHit2D hit = Physics2D.CircleCast(playerPos, stats.DualSwingCollisionRadius, movementDelta.normalized, movementDelta.magnitude, context.GroundLayerMask);

            if (hit.collider != null)
            {
                float angle = Vector2.Angle(hit.normal, Vector2.up * context.GravitySign);
                if (angle > stats.MaxWallAngle)
                {
                    context.LeftAnchor = null;
                    context.RightAnchor = null;
                    context.TransitionToState(new NormalState(context, currentVelocity, AirEntry.Fall()));
                    return;
                }
                else
                {
                    context.LeftAnchor = null;
                    context.RightAnchor = null;
                    context.TransitionToState(new NormalState(context));
                    return;
                }
            }

            // Pozisyonu burada ilerletmiyoruz: PlayerController.FixedUpdate Velocity'yi KinematicPhysicsHandler.Move ile
            // zaten uyguluyor. Burada da set edersek hareket her adimda iki kez uygulanir.
            context.Velocity = currentVelocity + carry / Time.fixedDeltaTime;
        }

        private Vector2 MeanAnchorVelocity() =>
            (context.AnchorVelocity(ActiveArm.Left) + context.AnchorVelocity(ActiveArm.Right)) * 0.5f;

        private Vector2 CalculateSpringForce(Vector2 anchor, float ropeLength)
        {
            Vector2 direction = anchor - context.PlayerRigidbody.position;
            float distance = direction.magnitude;

            // Ip yalnizca gerildiginde (distance > ropeLength) kuvvet uygular. Gevsek oldugunda sarkan bir ip gibi davranir.
            if (distance > ropeLength)
            {
                Vector2 normalizedDir = direction / distance;
                float displacement = distance - ropeLength;
                
                float springForce = displacement * stats.DualSpringStiffness;
                float relativeVelocity = Vector2.Dot(currentVelocity, normalizedDir);
                float dampingForce = relativeVelocity * stats.DualSpringDamping;

                return normalizedDir * ((springForce - dampingForce) * Time.fixedDeltaTime);
            }

            return Vector2.zero;
        }
    }
}