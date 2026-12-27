using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>
    /// Dash pozunun yönü: yalnız görünüm. Yatayı sprite'ın aynalanması verir, burası dikeyi seçer.
    /// Yön çarpışma çözülmüş hızdan okunur; hız mesajda ve kayıtta da olduğu için oyuncu ve hayalet aynı pozu bulur.
    /// </summary>
    public static class DashAnimMath
    {
        /// <summary>Bundan yavaşsa (engele dayandı) yön okunmaz, önceki poz kalır.</summary>
        private const float MinSpeed = 1f;

        /// <summary>
        /// -2 aşağı, -1 aşağı çapraz, 0 ileri, 1 yukarı çapraz, 2 yukarı; yukarı = yerçekimine karşı.
        /// Yerdeyken aşağı poz yok: gövde zeminde yatay kayar.
        /// </summary>
        /// <param name="speedX">Yatay hız; işareti önemsiz.</param>
        /// <param name="upSpeed">Yerçekimine karşı hız.</param>
        /// <param name="previous">Önceki poz; hız okunamazsa bu kalır.</param>
        public static int Pose(float speedX, float upSpeed, bool grounded, int previous)
        {
            if (grounded && upSpeed <= 0f) return 0;
            speedX = Mathf.Abs(speedX);
            if (speedX * speedX + upSpeed * upSpeed < MinSpeed * MinSpeed) return previous;
            return Mathf.RoundToInt(Mathf.Atan2(upSpeed, speedX) * Mathf.Rad2Deg / 45f);
        }
    }
}
