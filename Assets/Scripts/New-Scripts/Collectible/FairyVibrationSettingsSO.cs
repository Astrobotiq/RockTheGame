using New_Scripts.Player;
using UnityEngine;

namespace New_Scripts.Collectible
{
    /// <summary>
    /// Peri ve kavanoz titreşimi (docs/peri-kavanoz-etkilesim-ses-plani.md C1). Süresi 0 olan profil çalmaz.
    /// <c>HapticManager.Vibrate</c> çalan titreşimlerle motor başına en büyüğü alarak birleşir (FJH2); zayıf bir profil güçlüyü
    /// kesmez. Ölüm/sıfırlama yine titreşmez. Değerler başlangıçtır; his kullanıcının kararı.
    /// </summary>
    [CreateAssetMenu(fileName = "FairyVibrationSettings", menuName = "RockTheGame/Collectible/Fairy Vibration Settings")]
    public class FairyVibrationSettingsSO : ScriptableObject
    {
        [Tooltip("Kavanozu dash ile kırmak (hit-stop dahil). Cam: sağ motor ağır, ≈ 50 ms plato. Hak yenilenmesi ayrıca titreşmez.")]
        public RumbleProfile jarDashBreak;
        [Tooltip("Canlı periyi toplamak: sağ motorda ince çift tık.")]
        public RumbleProfile fairyCollect;

        [Tooltip("Tutorial düğümü (oda 10 N3) ekranın üstünden inip yerine oturunca: kısa, tek vuruş.")]
        public RumbleProfile nodeLand;

        [Tooltip("Düşen kavanoz bir yüzeye çarpıp kırılınca: sol motorda uzak gümleme, mesafeyle azalır.")]
        public RumbleProfile jarFallImpact;
        [Tooltip("Bu mesafeye (birim) kadar tam güç.")]
        [Min(0f)] public float impactNear = 3f;
        [Tooltip("Bu mesafeden ötede titreşim yok.")]
        [Min(0f)] public float impactFar = 10f;

        [Tooltip("Kavanozun içinden geçmek. Varsayılan kapalı (süre 0); A/B testi için açılır.")]
        public RumbleProfile jarTouch;
        [Tooltip("Aynı kavanozun iki dokunma titreşimi arasında en az süre (sn).")]
        [Min(0f)] public float touchCooldown = 0.35f;

        /// <summary>Düşüş çarpmasının güç çarpanı: <paramref name="near"/>'a kadar 1, <paramref name="far"/>'da 0.</summary>
        public static float ImpactScale(float distance, float near, float far)
        {
            if (far <= near) return distance <= near ? 1f : 0f;
            return 1f - Mathf.Clamp01((distance - near) / (far - near));
        }

        /// <summary>Profilin iki motor eğrisini <paramref name="scale"/> ile çarpılmış kopyası.</summary>
        public static RumbleProfile Scaled(RumbleProfile p, float scale)
        {
            return new RumbleProfile
            {
                duration = p.duration,
                leftMotorCurve = ScaleCurve(p.leftMotorCurve, scale),
                rightMotorCurve = ScaleCurve(p.rightMotorCurve, scale)
            };
        }

        /// <summary>Profili çalar; süre 0 ya da HapticManager yoksa sessiz.</summary>
        public static void Play(RumbleProfile p)
        {
            if (p.duration <= 0f || HapticManager.Instance == null) return;
            HapticManager.Instance.Vibrate(p);
        }

        private static AnimationCurve ScaleCurve(AnimationCurve c, float scale)
        {
            if (c == null) return null;
            var keys = c.keys;
            for (int i = 0; i < keys.Length; i++)
            {
                keys[i].value *= scale;
                keys[i].inTangent *= scale;
                keys[i].outTangent *= scale;
            }
            return new AnimationCurve(keys);
        }
    }
}
