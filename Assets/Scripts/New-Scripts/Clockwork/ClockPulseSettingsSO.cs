using UnityEngine;

namespace New_Scripts.Clockwork
{
    /// <summary>Saat node'unun menzil dalgası ayarları; bütün saatler aynı asset'i kullanır (docs/saat-node-dalga-plani.md).</summary>
    [CreateAssetMenu(fileName = "ClockPulseSettings", menuName = "Clockwork/Clock Pulse Settings")]
    public class ClockPulseSettingsSO : ScriptableObject
    {
        [Header("Dalga (stil A)")]
        [Tooltip("Merkezden menzile yayılma süresi (sn).")]
        [Min(0.05f)] public float spreadDuration = 0.85f;
        [Tooltip("Menzilde kalınlaşıp parlayarak sönme süresi (sn).")]
        [Min(0.01f)] public float edgeHold = 0.25f;
        [Tooltip("Pirinç halkanın kalınlığı (dünya birimi).")]
        [Min(0.01f)] public float width = 0.3f;
        [Tooltip("Menzilde kalınlık çarpanı.")]
        [Min(1f)] public float edgeWidthMultiplier = 1.4f;
        [Tooltip("Mürekkep kontur, kenar başına (dünya birimi).")]
        [Min(0f)] public float inkWidth = 0.11f;
        public Color color = new Color32(0xFC, 0xAE, 0x04, 0xFF);
        public Color edgeColor = new Color32(0xFF, 0xE0, 0x8A, 0xFF);
        public Color inkColor = new Color32(0x14, 0x0C, 0x1C, 0xFF);
        [Tooltip("NodeDetector bulunamazsa kullanılan menzil.")]
        [Min(0.1f)] public float fallbackRange = 10f;

        [Header("Tik sesi")]
        [Tooltip("Oyuncu bu uzaklıktan ötede tiki duymaz; menzil içinde tam ses (dünya birimi).")]
        [Min(0.1f)] public float tickSilentDistance = 30f;
        [Tooltip("Sol uçtaki 'tak'ın perdesi; sağ uçtaki 'tik' 1.")]
        [Range(0.5f, 1.5f)] public float takPitch = 0.92f;
    }
}
