using UnityEngine;

namespace New_Scripts.Multiplayer.Ghost
{
    /// <summary>
    /// Oyuncunun gövde ölçeği (esneme + çömelik duruş, KH8) kabloda ve yarış kaydında eksen başına bir bayt, 0.01
    /// adımla. Vector2.zero "ölçek verilmedi" = 1, 1 demektir; 1, 1 hiç yazılmaz.
    /// </summary>
    public static class GhostBodyScale
    {
        public static Vector2 Resolve(Vector2 scale) => scale == Vector2.zero ? Vector2.one : scale;

        public static byte Pack(float value) => (byte)Mathf.Clamp(Mathf.RoundToInt(value * 100f), 1, 255);

        public static float Unpack(byte value) => value / 100f;

        /// <summary>Yazmaya gerek yok mu (verilmedi ya da 1, 1'e yuvarlanıyor).</summary>
        public static bool IsNeutral(Vector2 scale) => scale == Vector2.zero || (Pack(scale.x) == 100 && Pack(scale.y) == 100);
    }
}
