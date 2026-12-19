using UnityEngine;

namespace New_Scripts.GhostScreens
{
    /// <summary>
    /// Duvar saatini kırpılmış kayıt zamanına çevirir: <see cref="GhostDemoSO.slowWindow"/> içinde zaman
    /// <see cref="GhostDemoSO.slowScale"/> hızında akar. Bir tekrar: oynatma, izin sönmesi, bekleme.
    /// </summary>
    public static class GhostDemoClock
    {
        public static float Period(GhostDemoSO demo)
        {
            Window(demo, out float from, out float to, out float scale);
            return demo.Length + (to - from) * (1f / scale - 1f) + demo.poseFade + demo.waitSeconds;
        }

        /// <summary><see cref="GhostDemoSO.Length"/>'i aşan sonuç: oynatma bitti.</summary>
        public static float SampleTime(GhostDemoSO demo, float elapsed)
        {
            Window(demo, out float from, out float to, out float scale);
            if (elapsed <= from) return elapsed;

            float slowed = (to - from) / scale;
            if (elapsed <= from + slowed) return from + (elapsed - from) * scale;
            return to + (elapsed - from - slowed);
        }

        /// <summary><see cref="SampleTime"/>'ın tersi: kaydın bu anı kaçıncı saniyede oynar.</summary>
        public static float Elapsed(GhostDemoSO demo, float sampleTime)
        {
            Window(demo, out float from, out float to, out float scale);
            if (sampleTime <= from) return sampleTime;
            if (sampleTime <= to) return from + (sampleTime - from) / scale;
            return from + (to - from) / scale + (sampleTime - to);
        }

        // Pencerenin yalnız oynatılan kısmı sayılır.
        private static void Window(GhostDemoSO demo, out float from, out float to, out float scale)
        {
            float length = demo.Length;
            from = Mathf.Clamp(demo.slowWindow.x, 0f, length);
            to = Mathf.Clamp(demo.slowWindow.y, from, length);
            scale = Mathf.Clamp(demo.slowScale, 0.05f, 1f);
        }
    }
}
