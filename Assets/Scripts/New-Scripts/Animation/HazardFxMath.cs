using UnityEngine;

namespace New_Scripts.Animation
{
    /// <summary>Platform ve tehlike efektlerinin saf hesabı; sayılar Efekt Stüdyosu çizimleriyle aynı.</summary>
    public static class HazardFxMath
    {
        /// <summary>Stüdyonun sabit sözde rastgelesi (core.js rnd), [0,1).</summary>
        /// <summary>Takas pulunun gecikmesi (sn): taranan seridin orta pul satirindan her satir 0,12 cevirme suresi gec doner.</summary>
        public static float ScaleDelay(int row, int minRow, int maxRow, float flipTime) =>
            Mathf.Abs(row - (minRow + maxRow) * 0.5f) * 0.12f * flipTime;

        public static float Rnd(float n)
        {
            double s = System.Math.Sin(n * 127.1 + 3.7) * 43758.5453;
            return (float)(s - System.Math.Floor(s));
        }

        /// <summary>Kırılmadan önce iç karelerin boy çarpanı (k = 0 dış çerçeve, oynamaz).</summary>
        public static float LoosenScale(int k, float age, float gone, float size)
        {
            if (k <= 0 || gone <= 0f) return 1f;
            float u = age / gone;
            return 1f - 0.22f * size * Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI * 2.5f + k) * u;
        }

        /// <summary>Dökülen k. çerçevenin blok merkezine göre yeri, açısı (radyan) ve boyu. b = dökülmeden beri sn.</summary>
        public static void FramePose(int k, int seed, float side, float b, float time, float size, float spread,
            out Vector2 offset, out float angle, out float scale)
        {
            float q = b / time;
            offset = new Vector2(
                side * (0.6f + k * 0.7f) * b * spread * 1.8f + (Rnd(seed * 5 + k) - 0.5f) * b * 5f,
                (5.4f - k * 2.1f) * b * size - 15f * b * b);
            angle = (Rnd(seed * 7 + k) - 0.5f) * 7f * b;
            scale = q > 0.7f ? Mathf.Clamp01((1f - q) / 0.3f) : 1f;
        }

        /// <summary>Boya damlasının boyu, diken boyuna oranla. q = geçen süre / boya süresi, d = ölüm noktasına uzaklık.</summary>
        public static float PaintHeight(float q, float distance)
        {
            float u = Back((q - distance * 0.05f) / 0.12f);
            float dry = q < 0.75f ? 1f : 1f - 0.6f * Mathf.Clamp01((q - 0.75f) / 0.25f);
            return Mathf.Max(0f, 0.62f - distance * 0.16f) * Mathf.Clamp(u, 0f, 1.1f) * dry;
        }

        /// <summary>Sonunda hedefi biraz aşıp dönen yumuşatma (stüdyonun back eğrisi).</summary>
        public static float Back(float u)
        {
            u = Mathf.Clamp01(u) - 1f;
            return 1f + 2.9f * u * u * u + 1.9f * u * u;
        }

        /// <summary>Yırtığın i. noktasındaki yarı açıklığı. q = geçen süre / tuzağın büyüme süresi.</summary>
        public static float TearHeight(int i, int segments, float q, float size)
        {
            float open = 1f - Mathf.Pow(1f - Mathf.Clamp01(q / 0.45f), 3f);
            float ends = Mathf.Min(1f, Mathf.Min(i / 2f, (segments - i) / 2f));
            float close = q < 1f ? 1f : 1f - 0.6f * Mathf.Clamp01((q - 1f) / 0.5f);
            return (0.3f + 0.3f * Rnd(i)) * size * open * ends * close;
        }

        /// <summary>Tuzak dikenlerinin yükselişi (0..1): büyümenin %45'inden sonra, hızlanarak.</summary>
        public static float TrapSpikeRise(float grown)
        {
            float u = Mathf.Clamp01((grown - 0.45f) / 0.55f);
            return u * u;
        }
    }
}
