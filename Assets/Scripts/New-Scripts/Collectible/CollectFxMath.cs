using UnityEngine;

namespace New_Scripts.Collectible
{
    /// <summary>
    /// Toplanan nesne efektlerinin hesabı (tools/efekt-studyosu/js/dunya.js: D.geri "Folyo izi", D.birles "Kabaran
    /// kâğıt kenar", D.peri "Kanat pulları").
    /// </summary>
    public static class CollectFxMath
    {
        public const int FoilSamples = 15;
        public const float FoilWindow = 0.2f;
        public const float FoilFade = 0.18f;

        /// <summary>Kâğıt kenar kabarmasının bittiği an (yaş / süre çarpanı).</summary>
        public const float SwellEnd = 1.2f;
        /// <summary>Stüdyo yıldızının dış yarıçapı; kabarma oyundaki yarıçapa bununla oranlanır.</summary>
        public const float StudioStarRadius = 0.86f;

        public const float FlakeInterval = 0.055f;
        public const float FlakeLife = 0.7f;

        /// <summary>Folyo izinin <paramref name="index"/>. örneğinin yol zamanı; eksiyse iz orada biter.</summary>
        public static float FoilTime(float age, float flight, int index, float life) =>
            Mathf.Min(age, flight) - index / (FoilSamples - 1f) * FoilWindow * life;

        /// <summary>Varıştan sonra izin kalan oranı (1 tam, 0 yok).</summary>
        public static float FoilRemain(float age, float flight, float life)
        {
            float after = age - flight;
            return after < 0f ? 1f : 1f - Mathf.Clamp01(after / (FoilFade * life));
        }

        /// <summary>Kabaran kenarın, normal kenarın üstüne eklenen kalınlığı (birim).</summary>
        /// <param name="q">Açılmadan beri geçen süre / süre çarpanı.</param>
        /// <param name="radius">Oyundaki yıldızın yarıçapı.</param>
        public static float Swell(float q, float size, float radius)
        {
            if (q <= 0f || q >= SwellEnd) return 0f;
            // Studyo lineWidth konturun iki yanina yayilir; kagit kenari tamamen disarida, o yuzden yarisi.
            return 0.5f * 0.75f * size * Mathf.Exp(-q * 5f) * Mathf.Clamp01(q / 0.05f) * (1f + 0.35f * Mathf.Cos(q * 26f))
                   * (radius / StudioStarRadius);
        }

        /// <summary>Pulun doğduğu yerden kayması: bir sağa bir sola ayrılıp salınarak süzülür.</summary>
        /// <param name="age">Pulun yaşı (sn).</param>
        public static Vector2 FlakeOffset(int index, float age)
        {
            float side = index % 2 != 0 ? 1f : -1f;
            return new Vector2(side * (0.35f + 0.35f * age) + Mathf.Sin(age * 9f + index) * 0.16f, -0.9f * age);
        }

        public static float FlakeAngle(int index, float age) => Mathf.Sin(age * 9f + index) * 0.8f;

        /// <summary>Pulun yarı uzunluğu: ömrün son 0,4'ünde küçülür.</summary>
        public static float FlakeRadius(float q, float size) => 0.24f * size * (q < 0.6f ? 1f : (1f - q) / 0.4f);
    }
}
