using New_Scripts.Player;
using UnityEngine;

namespace New_Scripts.Dev.Clip
{
    /// <summary>
    /// Klip çekme aracının ayarları (yalnızca Editör aracı). Titreşimlerin hissi kullanıcının kararı (KC3),
    /// başlangıç değerleri planın önerisi. Asset: Assets/Vibration/ClipCaptureSettings.asset.
    /// </summary>
    [CreateAssetMenu(fileName = "ClipCaptureSettings", menuName = "Dev/Clip Capture Settings")]
    public class ClipCaptureSettingsSO : ScriptableObject
    {
        [Header("OBS")]
        public string obsUrl = "ws://127.0.0.1:4455";

        [Header("Titreşim geri bildirimi (ekrana hiçbir şey çizilmez, klibe girer)")]
        [Tooltip("Son 30 sn kaydedildi: 1 vuruş.")] public RumbleProfile saved;
        [Tooltip("Kayıt başladı: 2 kısa vuruş.")] public RumbleProfile recordStarted;
        [Tooltip("Kayıt bitti: 1 uzun vuruş.")] public RumbleProfile recordStopped;
        [Tooltip("Hata: 3 hızlı vuruş.")] public RumbleProfile error;

        [Header("Dikey kamera (KC5)")]
        [Min(1f)] public float verticalOrtho = 16f;
        [Min(0f)] public float followSmoothTime = 0.15f;

        private void Reset() => ApplyDefaultRumble();

        [ContextMenu("Varsayılan titreşimleri yaz")]
        public void ApplyDefaultRumble()
        {
            saved = ClipRumble.Pulses(0.6f, (0f, 0.12f));
            recordStarted = ClipRumble.Pulses(0.5f, (0f, 0.06f), (0.14f, 0.06f));
            recordStopped = ClipRumble.Pulses(0.5f, (0f, 0.35f));
            error = ClipRumble.Pulses(0.8f, (0f, 0.05f), (0.1f, 0.05f), (0.2f, 0.05f));
        }
    }

    /// <summary>Çok vuruşlu titreşimi tek profile çeviren saf yardımcı (basamaklı eğri).</summary>
    public static class ClipRumble
    {
        private const float Edge = 0.001f;

        /// <summary>Her vuruş (başlangıç sn, süre sn). Eğri normalize zamanda (0..1), iki motor aynı.</summary>
        public static RumbleProfile Pulses(float strength, params (float start, float length)[] pulses)
        {
            float total = 0f;
            foreach (var p in pulses) total = Mathf.Max(total, p.start + p.length);
            var curve = new AnimationCurve();
            float last = -1f;
            void Add(float t, float v)
            {
                if (t < 0f) return;
                t = Mathf.Min(1f, t);
                if (t <= last) return; // Zamanlar kesin artan olmalı.
                curve.AddKey(new Keyframe(t, v, 0f, 0f));
                last = t;
            }
            float edge = Edge / total;
            foreach (var p in pulses)
            {
                float s = p.start / total, e = (p.start + p.length) / total;
                Add(s - edge, 0f);
                Add(s, strength);
                Add(e, strength);
                Add(e + edge, 0f);
            }
            return new RumbleProfile { duration = total, leftMotorCurve = curve, rightMotorCurve = curve };
        }
    }
}
