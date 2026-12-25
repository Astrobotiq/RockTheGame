using New_Scripts.Player;
using UnityEngine;

namespace New_Scripts.Door
{
    /// <summary>Telli kapının bütün ayarları. Değerler gamepad testine kadar başlangıç değeridir.</summary>
    [CreateAssetMenu(fileName = "DoorVisualSettings", menuName = "Door/Door Visual Settings")]
    public class DoorVisualSettingsSO : ScriptableObject
    {
        [Header("Pena uçuşu")]
        [Tooltip("Toplanan penanın kapıya varma süresi; kapı bu anda hareket eder. Mesafeden bağımsız.")]
        public float pickFlightSeconds = 0.4f;
        public float pickFlightArc = 1.5f;

        [Header("Teller")]
        public float stringWidth = 0.2f;
        public float rotationStringWidth = 0.35f;
        public float twangAmplitude = 0.14f;
        public float twangFrequencyHz = 7f;
        public float twangDecay = 4f;
        public float snapSeconds = 0.33f;

        [Header("Akor vuruşu (pena uçarken)")]
        [Tooltip("Akor tellerinin ve penanın sallanmasının gücü; 0 = kapalı.")]
        public float chordSize = 1f;
        [Tooltip("Akor telinin süre çarpanı.")]
        public float chordLife = 1f;

        [Header("Vuruş çizgileri (kapı çarpınca)")]
        [Tooltip("Çizgilerin gücü; 0 = kapalı.")]
        public float strikeSize = 1f;
        [Tooltip("Çizgilerin süre çarpanı.")]
        public float strikeLife = 1f;

        [Header("Renkler")]
        public Color paperColor = new Color32(0xF1, 0xE6, 0xC7, 0xFF);
        [Tooltip("Pena sırasıyla tel (ve pena) renkleri. Yeşil kullanma: ölüm rengi.")]
        public Color[] stringColors =
        {
            new Color32(0xFC, 0x1E, 0x00, 0xFF),
            new Color32(0xFC, 0xAE, 0x04, 0xFF),
            new Color32(0x59, 0x7D, 0xCE, 0xFF)
        };

        [Header("Titreşim")]
        public RumbleProfile snapRumble;
        public RumbleProfile slamRumble;

        public Color ColorFor(int index)
        {
            if (stringColors == null || stringColors.Length == 0) return paperColor;
            return stringColors[index % stringColors.Length];
        }
    }
}
