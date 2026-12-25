using UnityEngine;

namespace New_Scripts.Door
{
    /// <summary>
    /// Kapının iki efektinin hesabı (tools/efekt-studyosu: js/nesne.js door() "Akor vuruşu", js/dunya.js D.kapi
    /// "Vuruş çizgileri"). Açılar radyan, uzunluklar birim.
    /// </summary>
    public static class DoorHitMath
    {
        public const int ChordStrings = 3;
        public const int ChordPoints = 13;
        public const float ChordLife = 0.32f;
        public const float RockPeriod = 0.12f;
        public const int StrikesPerSide = 3;
        public const float StrikeWindow = 0.45f;

        /// <summary>Uçuş sırasında akorun duyulduğu anlar (sn).</summary>
        public static readonly float[] ChordTimes = { 0.03f, 0.15f, 0.27f };

        /// <summary>Akor telinin noktası: x uçuş yönünde, y ona dik.</summary>
        /// <param name="k">Tel: -1, 0, 1.</param>
        /// <param name="q">Vuruşun yaşı / ömrü (0..1).</param>
        public static Vector2 ChordPoint(int k, int point, float q, float size)
        {
            float length = 0.8f * size * (1f - 0.25f * Mathf.Abs(k)) * (1f - q * q);
            float u = point / (ChordPoints - 1f) * 2f - 1f;
            float x = k * 0.36f + 0.22f * size * (1f - q) * Mathf.Cos(u * Mathf.PI * 0.5f) * Mathf.Cos(q * 26f + k);
            return new Vector2(x, u * length);
        }

        /// <summary>Uçan penanın sallanması (radyan).</summary>
        public static float Rock(float age, float size) => -Mathf.Sin(age / RockPeriod * 2f * Mathf.PI) * 0.65f * size;

        /// <summary>Çarpma çizgisi: x kapının kapanan ucu boyunca, y kapının açılma yönünde.</summary>
        /// <param name="side">-1 ya da 1.</param>
        /// <param name="index">0..2, alttan üste.</param>
        /// <param name="q">Çarpmadan beri geçen süre / süre çarpanı; <see cref="StrikeWindow"/>'a kadar görünür.</param>
        public static void Strike(int side, int index, float q, float size, out Vector2 from, out Vector2 to)
        {
            float u = q / StrikeWindow;
            float out3 = 1f - Mathf.Pow(1f - Mathf.Clamp01(u), 3f);
            float angle = 0.25f + index * 0.42f;
            float r0 = 0.65f + 0.9f * out3 * size;
            float r1 = r0 + 0.75f * size * (1f - u);
            var direction = new Vector2(side * Mathf.Cos(angle), Mathf.Sin(angle));
            var lift = new Vector2(0f, 0.1f);
            from = lift + direction * r0;
            to = lift + direction * r1;
        }
    }
}
