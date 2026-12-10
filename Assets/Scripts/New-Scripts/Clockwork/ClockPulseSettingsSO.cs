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

        [Header("Güvenli alan (docs/saat-guvenli-alan-plani.md)")]
        [Tooltip("Güvenli yarıçap bunun altındaysa yeni dalga atılmaz (dünya birimi).")]
        [Min(0f)] public float minSafeRadius = 0.3f;
        [Tooltip("Oyuncunun yarı boyu okunamazsa kullanılan değer (dünya birimi).")]
        [Min(0f)] public float playerHalfHeightFallback = 0.5f;

        [Tooltip("Dibe varmış saatte her kaçıncı tikte dalga atılır (0 = hiç). Yalnız güvenli yarıçap minSafeRadius üstündeyse.")]
        [Min(0)] public int bottomTickEvery = 2;

        [Header("Tik sesi")]
        [Tooltip("Oyuncu bu uzaklıktan ötede tiki duymaz; menzil içinde tam ses (dünya birimi).")]
        [Min(0.1f)] public float tickSilentDistance = 30f;
        [Tooltip("Sol uçtaki 'tak'ın perdesi; sağ uçtaki 'tik' 1.")]
        [Range(0.5f, 1.5f)] public float takPitch = 0.92f;

        [Header("J1/J5: kadran halkasının nabzı (her tikte ve bırakınca)")]
        [Tooltip("Nabzın tepesinde halka ölçeği çarpanı (1 = kapalı).")]
        [Range(1f, 1.3f)] public float dialPulseScale = 1.08f;
        [Min(0.02f)] public float dialPulseDuration = 0.18f;

        [Header("J2: gövdenin geri tepmesi (her tikte)")]
        [Tooltip("Görselin aşağı itildiği mesafe (dünya birimi; 0 = kapalı).")]
        [Range(0f, 0.2f)] public float bodyRecoil = 0.03f;
        [Min(1f)] public float bodyStiffness = 400f;
        [Min(0f)] public float bodyDamping = 22f;

        [Header("J3: dalga menzile vardığında parlama")]
        [Min(0f)] public float edgeFlashDuration = 0.06f;
        [Tooltip("Halka renginin beyaza karışma payı (0 = kapalı).")]
        [Range(0f, 1f)] public float edgeFlashMix = 0.4f;

        [Header("J4: tutunma vurgusu")]
        [Tooltip("Sarkaç genliği çarpanı (1 = kapalı).")]
        [Range(1f, 3f)] public float grabSwingMultiplier = 1.6f;
        [Min(0f)] public float grabSwingRise = 0.12f;
        [Min(0.1f)] public float grabSwingDuration = 1.2f;
        [Tooltip("Tutunma tikinin ses çarpanı (1.41 = +3 dB).")]
        [Range(0f, 3f)] public float grabTickVolume = 1.41f;
        [Range(0.5f, 2f)] public float grabTickPitch = 1.12f;

        [Header("İnen saat dibe varıp çalınca (ClockDrop)")]
        [Tooltip("Sarkaç genliği çarpanı (1 = kapalı).")]
        [Range(1f, 3f)] public float ringSwingMultiplier = 2f;
        [Min(0f)] public float ringSwingRise = 0.1f;
        [Min(0.1f)] public float ringSwingDuration = 1.5f;
    }
}
