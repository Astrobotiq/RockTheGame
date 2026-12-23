using UnityEngine;

namespace New_Scripts.Multiplayer.Ghost
{
    /// <summary>
    /// Oyuncunun gövde ölçeği (esneme + çömelik duruş, KH8) kabloda ve yarış kaydında eksen başına bir bayt, 0.01
    /// adımla. Vector2.zero "ölçek verilmedi" = 1, 1 demektir; 1, 1 hiç yazılmaz.
    /// </summary>
    public static class GhostBodyScale
    {
        /// <summary>
        /// Çömelik işareti (BA5): mesajda ve kayıtta çömelme alanı yok, gönderen çömelikken ölçek yerine bunu yazar.
        /// Değer eski DuckPose'dur; eski kayıtlardaki çömelik kareler de böyle okunur.
        /// </summary>
        public static readonly Vector2 DuckMarker = new Vector2(1.15f, 0.6f);

        public static Vector2 Resolve(Vector2 scale) => scale == Vector2.zero ? Vector2.one : scale;

        /// <summary>
        /// Ölçek çömelik işaretiyse ölçeği 1, 1 yapar (poz sprite'ta çizili, iki kez ezilmesin). İki snapshot arasındaki
        /// ara değerler de (1, 1 ↔ işaret doğrusu) tanınır; yarıdan fazlası çömelik sayılır.
        /// </summary>
        public static bool TakeDuck(ref Vector2 scale)
        {
            float t = (1f - scale.y) / (1f - DuckMarker.y);
            if (t <= 0.05f || t > 1.05f || Mathf.Abs(scale.x - Mathf.Lerp(1f, DuckMarker.x, t)) > 0.012f) return false;
            scale = Vector2.one;
            return t >= 0.5f;
        }

        public static byte Pack(float value) => (byte)Mathf.Clamp(Mathf.RoundToInt(value * 100f), 1, 255);

        public static float Unpack(byte value) => value / 100f;

        /// <summary>Yazmaya gerek yok mu (verilmedi ya da 1, 1'e yuvarlanıyor).</summary>
        public static bool IsNeutral(Vector2 scale) => scale == Vector2.zero || (Pack(scale.x) == 100 && Pack(scale.y) == 100);
    }
}
