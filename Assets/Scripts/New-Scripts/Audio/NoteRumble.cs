using New_Scripts.Player;
using UnityEngine;

namespace New_Scripts.Audio
{
    /// <summary>
    /// Bounce pad notasını titreşime çeviren saf matematik. Motorlar perdeyi çalamaz: klibin şiddet zarfı motor
    /// gücüne, perdenin yüksekliği ise sol (ağır, pes) / sağ (ince, tiz) motor dağılımına çevrilir.
    /// </summary>
    public static class NoteRumble
    {
        private const float WindowSeconds = 0.03f;
        private const float SampleRate = 100f;      // birleşik profilin anahtar sıklığı
        private const float FadeStart = 0.6f;       // kuyruk süresinin bu oranından sonra söner
        private const float LowMidi = 69f;          // palet aralığı A4..G6
        private const float HighMidi = 91f;
        private const float Spread = 0.8f;          // perdenin motorlar arasında kaydırdığı pay

        /// <summary>Örneklerin 30 ms'lik RMS zarfı (saniye → 0..1, tepe 1). Sessiz ya da boşsa boş eğri.</summary>
        public static AnimationCurve Envelope(float[] samples, int samplesPerSecond)
        {
            int window = Mathf.Max(1, Mathf.RoundToInt(samplesPerSecond * WindowSeconds));
            int count = (samples.Length + window - 1) / window;
            var rms = new float[count];
            float peak = 0f;
            for (int w = 0; w < count; w++)
            {
                int start = w * window;
                int end = Mathf.Min(samples.Length, start + window);
                double sum = 0;
                for (int i = start; i < end; i++) sum += (double)samples[i] * samples[i];
                rms[w] = Mathf.Sqrt((float)(sum / (end - start)));
                peak = Mathf.Max(peak, rms[w]);
            }
            if (peak <= 0f) return new AnimationCurve();

            var times = new float[count];
            for (int w = 0; w < count; w++)
            {
                times[w] = w * window / (float)samplesPerSecond;
                rms[w] /= peak;
            }
            return Linear(times, rms);
        }

        /// <summary>
        /// Vuruş profili ile nota kuyruğunu tek profilde birleştirir (her motorda büyük olan kazanır).
        /// Zarf yoksa ya da güç/süre sıfırsa vuruş aynen döner.
        /// </summary>
        public static RumbleProfile Compose(RumbleProfile thump, AnimationCurve envelope, float pitch, int midi,
            float strength, float tailDuration)
        {
            if (envelope == null || envelope.length == 0 || strength <= 0f || tailDuration <= 0f) return thump;

            float duration = Mathf.Max(thump.duration, tailDuration);
            int count = Mathf.CeilToInt(duration * SampleRate) + 1;
            var times = new float[count];
            var left = new float[count];
            var right = new float[count];

            float height = Mathf.InverseLerp(LowMidi, HighMidi, midi);
            float leftGain = strength * (1f - Spread * height);
            float rightGain = strength * (1f - Spread * (1f - height));
            float clipEnd = envelope[envelope.length - 1].time;

            for (int i = 0; i < count; i++)
            {
                float seconds = duration * i / (count - 1);
                float clipTime = seconds * pitch; // tizleşen klip daha çabuk biter
                float fade = Mathf.Clamp01((tailDuration - seconds) / (tailDuration * (1f - FadeStart)));
                float tail = clipTime <= clipEnd ? envelope.Evaluate(clipTime) * fade : 0f;

                times[i] = seconds / duration; // HapticManager eğrileri 0..1 zamanda okur
                left[i] = Mathf.Max(At(thump.leftMotorCurve, seconds, thump.duration), tail * leftGain);
                right[i] = Mathf.Max(At(thump.rightMotorCurve, seconds, thump.duration), tail * rightGain);
            }

            return new RumbleProfile
            {
                duration = duration,
                leftMotorCurve = Linear(times, left),
                rightMotorCurve = Linear(times, right),
            };
        }

        private static float At(AnimationCurve curve, float seconds, float duration)
        {
            if (curve == null || curve.length == 0 || duration <= 0f || seconds > duration) return 0f;
            return curve.Evaluate(seconds / duration);
        }

        /// <summary>Noktaları doğrusal parçalarla bağlayan eğri (varsayılan yumuşatma taşma yapar).</summary>
        private static AnimationCurve Linear(float[] times, float[] values)
        {
            var keys = new Keyframe[times.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                float into = i > 0 ? (values[i] - values[i - 1]) / (times[i] - times[i - 1]) : 0f;
                float outOf = i < keys.Length - 1 ? (values[i + 1] - values[i]) / (times[i + 1] - times[i]) : 0f;
                keys[i] = new Keyframe(times[i], values[i], into, outOf);
            }
            return new AnimationCurve(keys);
        }
    }
}
