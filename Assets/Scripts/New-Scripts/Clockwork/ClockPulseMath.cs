using New_Scripts.Collectible;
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

        /// <summary>
        /// Tek vuruşluk nabız: 0 → 1 (sürenin dörtte birinde) → 0. Eğri <see cref="FairyJuiceMath.PopScale"/>'in
        /// 1'i aşan parçasıdır: 1'i 0.65/1.2'de geçer, 1.2'de tepe yapar, sonunda 1'e döner.
        /// </summary>
        public static float Bump(float t01)
        {
            const float crossesOne = 0.65f / 1.2f;
            float pop = FairyJuiceMath.PopScale(Mathf.Lerp(crossesOne, 1f, Mathf.Clamp01(t01)));
            return (pop - 1f) / 0.2f;
        }

        /// <summary>Dalga menzile vardıktan sonraki <paramref name="flashDuration"/> boyunca true.</summary>
        public static bool IsEdgeFlash(float age, float duration, float flashDuration) =>
            age >= duration && age < duration + flashDuration;

        /// <summary>
        /// Tutunmada sarkaç genliğinin çarpanı: <paramref name="rise"/> içinde 1 → <paramref name="multiplier"/>,
        /// sonra <paramref name="duration"/> sonunda yine 1 olacak şekilde söner.
        /// </summary>
        public static float SwingBoost(float age, float rise, float duration, float multiplier)
        {
            if (age < 0f || age >= duration) return 1f;
            if (age < rise) return Mathf.Lerp(1f, multiplier, age / rise);
            float left = 1f - (age - rise) / Mathf.Max(duration - rise, 1e-4f);
            return 1f + (multiplier - 1f) * left * left;
        }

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
