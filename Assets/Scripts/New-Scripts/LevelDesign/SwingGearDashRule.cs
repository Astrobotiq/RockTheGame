using UnityEngine;

namespace New_Scripts.LevelDesign
{
    /// <summary>
    /// Vites kolunun saf kararı (docs/sallanma-vitesi-plani.md SV2): dash yönü ve oyuncunun tutamağa göre konumu → vites değişimi.
    /// Üstten aşağı (yerçekimine göre) dash −1, alttan yukarı dash +1; yatay dash ve tutamağın yanından dash 0.
    /// </summary>
    public static class SwingGearDashRule
    {
        /// <summary>Dash'in yerçekimi ekseninde sayılması için en az bileşen (8 yönde çapraz 0,707 sayılır, yatay 0).</summary>
        public const float MinVertical = 0.5f;

        /// <summary>Oyuncunun "üstünde/altında" sayılması için tutamağın yüzeyinden izin verilen taşma.</summary>
        public const float Tolerance = 0.2f;

        /// <returns>+1 bir vites yukarı, −1 bir vites aşağı, 0 değişmez.</returns>
        public static int Decide(Vector2 dashDirection, Vector2 playerPosition, float playerHalfHeight,
            Vector2 handleCenter, float handleHalfHeight, int gravitySign)
        {
            if (dashDirection.sqrMagnitude < 1e-6f) return 0;
            float up = dashDirection.normalized.y * gravitySign;
            float rel = (playerPosition.y - handleCenter.y) * gravitySign;

            bool above = rel - playerHalfHeight > handleHalfHeight - Tolerance;
            bool below = -rel - playerHalfHeight > handleHalfHeight - Tolerance;

            if (above && up <= -MinVertical) return -1;
            if (below && up >= MinVertical) return +1;
            return 0;
        }
    }
}
