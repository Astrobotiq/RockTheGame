using New_Scripts.Multiplayer.Ghost;
using New_Scripts.Player;
using New_Scripts.Player.States;
using UnityEngine;

namespace New_Scripts.SelfRace
{
    /// <summary>
    /// Oyuncunun o anki pozunu dünya koordinatında bir <see cref="RecordedFrame"/>'e çevirir. Dash sayacını tuttuğu için
    /// her karede aynı örnek kullanılır.
    /// </summary>
    public sealed class PlayerFrameReader
    {
        private byte _dashCount;
        private bool _wasDashing;

        public RecordedFrame Read(PlayerController player, int roomId)
        {
            IPlayerState state = player.CurrentState;
            // Dash sayacı DashState'e her girişte +1; hayalet dash animasyonunu sayaç değişiminden tetikler (GhostView).
            bool dashing = state is DashState;
            if (dashing && !_wasDashing) _dashCount++;
            _wasDashing = dashing;
            SpriteRenderer body = player.SpriteRenderer;
            return new RecordedFrame
            {
                RoomId = roomId,
                Position = player.transform.position,
                FacingRight = body == null || !(body.flipX ^ player.FlipPending),
                Speed = Mathf.Abs(player.Velocity.x),
                IsGrounded = player.IsGrounded,
                VerticalVelocity = player.Velocity.y,
                IsSwinging = state is SwingingState || state is DualSwingingState,
                IsDashing = dashing,
                IsWallClimbing = state is ClimbState,
                IsWallSliding = state is NormalState { IsWallSliding: true },
                DashCount = _dashCount,
                IsHidden = !player.gameObject.activeInHierarchy,
                LeftAnchor = player.LeftAnchor,
                RightAnchor = player.RightAnchor,
                GravityFlipped = player.GravitySign < 0,
                DashExhausted = player.ColorController != null && player.ColorController.DashExhaustedShown,
                SlingshotExhausted = player.ColorController != null && player.ColorController.SlingshotExhaustedShown,
                BodyScale = player.IsDucking ? GhostBodyScale.DuckMarker
                    : player.Squash != null ? (Vector2)player.Squash.transform.localScale : Vector2.zero
            };
        }
    }
}
