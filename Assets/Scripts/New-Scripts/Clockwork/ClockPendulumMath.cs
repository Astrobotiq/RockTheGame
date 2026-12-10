using System;

namespace New_Scripts.Clockwork
{
    /// <summary>Sarkacın tik anlarının saf hesabı (EditMode testli).</summary>
    public static class ClockPendulumMath
    {
        /// <summary>
        /// (<paramref name="tPrev"/>, <paramref name="tNow"/>] aralığında sarkacın kaç kez uca vardığı.
        /// Açı <c>sin(2π(t/period + phase))</c> olduğu için uçlar yarım periyotta bir gelir; kare atlamalarında hiçbiri kaybolmaz.
        /// <paramref name="lastDirection"/>: sonuncu uç, +1 sağ, -1 sol; uç yoksa 0.
        /// </summary>
        public static int CountTicks(float tPrev, float tNow, float period, float phase, out int lastDirection)
        {
            long before = EndIndex(tPrev, period, phase);
            long now = EndIndex(tNow, period, phase);
            int count = (int)Math.Max(0L, now - before);
            lastDirection = count == 0 ? 0 : (now & 1L) == 0 ? 1 : -1;
            return count;
        }

        // t anına kadar geçilen son ucun sırası: çift = sağ (faz 0.25), tek = sol (faz 0.75).
        private static long EndIndex(float t, float period, float phase) =>
            (long)Math.Floor(((double)t / period + phase - 0.25) * 2.0);
    }
}
