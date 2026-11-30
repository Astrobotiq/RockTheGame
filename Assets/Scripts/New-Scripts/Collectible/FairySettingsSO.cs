using UnityEngine;

namespace New_Scripts.Collectible
{
    /// <summary>
    /// Peri ve cam kavanoz ayarları (docs/superpowers/specs/2026-11-29-fairy-jar-design.md). Değerler başlangıç önerisidir,
    /// gamepad testiyle ayarlanır (CLAUDE.md kural 4).
    /// </summary>
    [CreateAssetMenu(fileName = "FairySettings", menuName = "RockTheGame/Collectible/Fairy Settings")]
    public class FairySettingsSO : ScriptableObject
    {
        [Header("Yörünge")]
        [Tooltip("Hedef etrafındaki yörünge yarıçapı (birim).")]
        public float OrbitRadius = 1.2f;
        [Tooltip("Yörünge açısal hızı (derece/sn).")]
        public float OrbitSpeedDeg = 120f;

        [Header("Süzülme")]
        [Tooltip("Süzülmenin merkezden en büyük uzaklığı (birim).")]
        public float HoverAmplitude = 0.15f;
        [Tooltip("Süzülme frekansı (Hz).")]
        public float HoverFrequency = 1.5f;

        [Header("Uçuş")]
        [Tooltip("Kavanozdan hedefe uçuş süresi (sn).")]
        public float FlightDuration = 0.6f;
        [Tooltip("Uçuş kavisinin yüksekliği (birim).")]
        public float FlightArcHeight = 1.5f;

        [Header("Yeniden doğma")]
        [Tooltip("Toplanan perinin yeniden toplanabilir olma süresi (sn). Bugünkü çilekle aynı.")]
        public float RespawnDelay = 3f;
        [Tooltip("Dash ile kırılan kavanozdan çıkan perinin solarak yukarı uçtuğu mesafe (birim); uçuş süresi FlightDuration.")]
        public float FlyAwayDistance = 6f;

        [Header("Kavanoz")]
        [Tooltip("Zinciri kopan kavanozun düşüş ivmesi (birim/sn²).")]
        public float JarFallGravity = 40f;
        [Tooltip("Düşen kavanozun en yüksek hızı (birim/sn).")]
        public float JarMaxFallSpeed = 30f;
        [Tooltip("Dash ile kırılınca hit-stop süresi (sn). Yerçekimiyle kırılınca hit-stop yok.")]
        public float JarBreakHitStop = 0.05f;
    }
}
