using New_Scripts.Player;
using UnityEngine;

namespace New_Scripts.Flower
{
    /// <summary>
    /// Çiçek titreşimi (docs/flower-hareket-plani.md T8). Yalnızca oyuncu çiçeğe tutunurken çalar. Süresi 0 olan profil çalmaz.
    /// <c>HapticManager.Vibrate</c> çalan titreşimlerle motor başına en büyüğü alarak birleşir (2026-11-30); çiçek tıkı dash'i
    /// bölmez. Değerler başlangıçtır; his kullanıcının kararı.
    /// </summary>
    [CreateAssetMenu(fileName = "FlowerVibrationSettings", menuName = "RockTheGame/Flower/Vibration Settings")]
    public class FlowerVibrationSettingsSO : ScriptableObject
    {
        [Tooltip("Tutunma anı: kısa, tok bir tık.")]
        public RumbleProfile grabRumble;
        [Tooltip("Uyarıda her sayaç tıkında (tutulurken): çok kısa ve hafif.")]
        public RumbleProfile warnTickRumble;
        [Tooltip("Çiçek tutulurken kapanırsa (snap): fırlatma darbesi.")]
        public RumbleProfile snapRumble;
    }
}
