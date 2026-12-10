using UnityEngine;

namespace New_Scripts.Player
{
    /// <summary>Dash yönünün 8 yöne yuvarlanması (bozulmamali-davranislar.md D5).</summary>
    public static class DashDirection
    {
        /// <summary>Bu büyüklüğün altındaki stick boş sayılır; dash bakılan yöne gider.</summary>
        public const float DeadZone = 0.1f;

        /// <summary>
        /// Stick'i 8 yönden birine yuvarlar. Bir eksene <paramref name="axisSnapAngle"/> dereceden yakınsa tam o eksen
        /// (hafif eğik stick çapraz vermez), değilse en yakın çapraz. 22.5 = eşit sektörler; büyüdükçe çaprazlar daralır.
        /// Stick boşsa <paramref name="fallback"/> (bakılan yön). Sonuç normalize.
        /// </summary>
        public static Vector2 Snap8(Vector2 stick, float axisSnapAngle, Vector2 fallback)
        {
            if (stick.sqrMagnitude <= DeadZone * DeadZone) return fallback.normalized;

            float angle = Mathf.Atan2(stick.y, stick.x) * Mathf.Rad2Deg;
            float nearestAxis = Mathf.Round(angle / 90f) * 90f;
            float snapped = Mathf.Abs(Mathf.DeltaAngle(angle, nearestAxis)) <= axisSnapAngle
                ? nearestAxis
                : Mathf.Floor(angle / 90f) * 90f + 45f;

            float rad = snapped * Mathf.Deg2Rad;
            // Bileşenler -1/0/1'e yuvarlanır: eksenler tam (1, 0), çaprazlar tam (0.707, 0.707) olsun.
            return new Vector2(Mathf.Round(Mathf.Cos(rad)), Mathf.Round(Mathf.Sin(rad))).normalized;
        }
    }
}
