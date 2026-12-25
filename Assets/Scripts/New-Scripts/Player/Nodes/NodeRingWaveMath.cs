using UnityEngine;

namespace New_Scripts.Player.Nodes
{
    /// <summary>
    /// Node halkalarındaki su dalgasının saf hesabı (tools/efekt-studyosu/js/core.js: wave, rings).
    /// Birim halka genişliğidir: i. halkanın (0..9) dinlenmedeki dış sınırı i + 1. En dış sınır hiç oynamaz.
    /// </summary>
    public static class NodeRingWaveMath
    {
        public const int Rings = 10;
        private const float MinWidth = 0.12f;

        /// <summary>Bir dalganın <paramref name="ring"/> sınırındaki kayması. q: 0..1 ilerleme; direction: +1 dışa, −1 içe.</summary>
        public static float Offset(float ring, float q, int direction, float size, float spread, float hard)
        {
            if (q <= 0f || q >= 1f) return 0f;
            float width = 1.25f * spread;
            float end = 2.4f * width + hard * 1.9f * width;
            float front = direction > 0 ? Mathf.Lerp(0f, Rings + end, q) : Mathf.Lerp(8f, -end, q);
            float d = (ring - front) / width;
            float tail = d + direction * 1.9f;
            float shape = Mathf.Exp(-d * d) - hard * 0.55f * Mathf.Exp(-tail * tail);
            return direction * 0.62f * size * Mathf.Min(1f, q / 0.06f) * (1f - 0.45f * q) * shape;
        }

        /// <summary>Sınıra eklenen toplam kaymayı kırpar: halkalar birbirini geçmez, dış sınıra yaklaşan söner.</summary>
        public static float Boundary(int index, float offsetSum, float previousBoundary)
        {
            if (index >= Rings - 1) return Rings;
            float radius = index + 1f + offsetSum * Mathf.Min(1f, (Rings - 1 - index) / 2f);
            float previous = index > 0 ? previousBoundary : 0.5f;
            return Mathf.Min(Rings - (Rings - 1 - index) * MinWidth, Mathf.Max(radius, previous + MinWidth));
        }
    }
}
