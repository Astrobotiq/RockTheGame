namespace New_Scripts.Gravity
{
    public enum GravityDirection
    {
        Down,
        Up
    }

    public static class GravityDirectionExtensions
    {
        /// <summary>PlayerController.GravitySign karşılığı: Down → +1, Up → −1.</summary>
        public static int ToSign(this GravityDirection direction) => direction == GravityDirection.Up ? -1 : 1;

        public static GravityDirection Opposite(this GravityDirection direction) =>
            direction == GravityDirection.Up ? GravityDirection.Down : GravityDirection.Up;
    }
}
