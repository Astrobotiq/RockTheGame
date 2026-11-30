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

        [Header("Zincir ve sallanma (docs/peri-kavanoz-etkilesim-ses-plani.md A2–A3)")]
        [Tooltip("Zincir başına ip parçası.")]
        [Min(1)] public int RopeSegments = 10;
        [Tooltip("Fizik adımı başına ip kısıt iterasyonu.")]
        [Min(1)] public int RopeIterations = 12;
        [Tooltip("İp ve kavanozun yerçekimi ivmesi (birim/sn²). Sallanmanın hızını belirler.")]
        public float RopeGravity = 30f;
        [Tooltip("Asılı kavanozun hız sönümü (1/sn). Büyük = çabuk durur.")]
        public float JarSwingDamping = 1.2f;
        [Tooltip("Kopmuş / boşta sarkan ipin hız sönümü (1/sn).")]
        public float LooseRopeDamping = 0.8f;
        [Tooltip("Kavanozun asıldığı noktadan en büyük sapması (birim).")]
        public float MaxSwingOffset = 0.5f;
        [Tooltip("Kavanozun sapmaya göre eğilmesi (derece/birim).")]
        public float JarTiltPerUnit = 30f;
        [Tooltip("En büyük eğilme (derece).")]
        public float MaxJarTilt = 18f;

        [Header("Oyuncu itmesi (ölüm kafası kalıbı)")]
        [Tooltip("İçinden geçen oyuncunun kavanozu oyuncudan uzağa ittiği hız (birim/sn).")]
        public float JarPushSpeed = 1.5f;
        [Tooltip("Oyuncu hızının kavanoza geçen payı.")]
        public float JarPushInherit = 0.35f;
        [Tooltip("İtmeden sonra kavanozun en yüksek hızı (birim/sn).")]
        public float JarPushMaxSpeed = 5f;
        [Tooltip("Aynı kavanozun iki itmesi arasında en az süre (sn).")]
        public float JarPushInterval = 0.12f;
        [Tooltip("Oyuncu hızının değdiği zincir noktalarına geçen payı.")]
        public float ChainPushInherit = 0.5f;
        [Tooltip("Zincir noktasının oyuncu kutusuna bu kadar yakını değmiş sayılır (birim).")]
        public float ChainTouchRadius = 0.15f;
        [Tooltip("Zincir noktasının itmeden sonraki en yüksek hızı (birim/sn).")]
        public float ChainPushMaxSpeed = 6f;
    }
}
