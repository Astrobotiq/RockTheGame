using UnityEngine;

namespace New_Scripts.Clockwork
{
    /// <summary>Saat menzil dalgasının saf hesapları (EditMode testli).</summary>
    public static class ClockPulseMath
    {
        /// <summary>
        /// <paramref name="age"/> saniyelik dalga: <paramref name="duration"/> boyunca yayılır (<paramref name="progress"/> 0→1),
        /// sonra menzilde <paramref name="hold"/> boyunca söner (<paramref name="fade"/> 0→1). Ömrü bittiyse false.
        /// </summary>
        public static bool Evaluate(float age, float duration, float hold, out float progress, out float fade)
        {
            progress = Mathf.Clamp01(age / Mathf.Max(duration, 1e-4f));
            fade = Mathf.Clamp01((age - duration) / Mathf.Max(hold, 1e-4f));
            return age < duration + hold;
        }

        /// <summary>Tik sesinin mesafeye göre düzeyi: <paramref name="fullWithin"/> içinde 1, <paramref name="silentAt"/>'ta 0, arada doğrusal.</summary>
        public static float TickVolume(float distance, float fullWithin, float silentAt) =>
            Mathf.InverseLerp(Mathf.Max(silentAt, fullWithin + 1e-3f), fullWithin, distance);

        /// <summary>Yeni dalganın yuvası: boş (yaşı negatif) ilk yuva, hepsi doluysa en yaşlısı.</summary>
        public static int PickSlot(float[] ages)
        {
            int oldest = 0;
            for (int i = 0; i < ages.Length; i++)
            {
                if (ages[i] < 0f) return i;
                if (ages[i] > ages[oldest]) oldest = i;
            }

            return oldest;
        }
    }
}
