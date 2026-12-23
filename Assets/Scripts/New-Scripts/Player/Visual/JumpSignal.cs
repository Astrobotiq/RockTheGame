using New_Scripts.Player.States;

namespace New_Scripts.Player.Visual
{
    /// <summary>Oyuncunun kendi zıplamasının türü (<see cref="PlayerController.Jumped"/>).</summary>
    public enum JumpKind { Ground, Coyote, Wall, Climb, Hyper, Wallbounce }

    public static class JumpSignal
    {
        /// <summary>Havaya giriş bir zıplama mı; kenardan düşme, launch pad, kanca bırakışı ve climb hop değildir.</summary>
        public static JumpKind? FromEntry(AirEntryKind kind) => kind switch
        {
            AirEntryKind.Jump => JumpKind.Ground,
            AirEntryKind.WallJump => JumpKind.Wall,
            AirEntryKind.ClimbJump => JumpKind.Climb,
            AirEntryKind.Hyper => JumpKind.Hyper,
            AirEntryKind.Wallbounce => JumpKind.Wallbounce,
            _ => null
        };
    }
}
