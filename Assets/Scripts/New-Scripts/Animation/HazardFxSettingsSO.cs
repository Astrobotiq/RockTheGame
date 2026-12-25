using UnityEngine;

namespace New_Scripts.Animation
{
    /// <summary>Platform ve tehlike efektlerinin ayarları (Resources/VFX/HazardFxSettings). Değerler stüdyo onayından.</summary>
    [CreateAssetMenu(menuName = "RockTheGame/VFX/Hazard Fx Settings")]
    public sealed class HazardFxSettingsSO : ScriptableObject
    {
        public const string ResourcePath = "VFX/HazardFxSettings";
        private static HazardFxSettingsSO _instance;

        [Header("Kırılan blok: dökülen çerçeveler")]
        [Tooltip("Gevşeme ve sıçrama gücü.")]
        [Min(0f)] public float shatterSize = 0.75f;
        [Tooltip("Collider kapandıktan sonra çerçevelerin dökülme süresi (sn).")]
        [Min(0.05f)] public float shatterTime = 0.5f;
        [Tooltip("Çerçevelerin yana açılması.")]
        [Min(0f)] public float shatterSpread = 1f;

        [Header("Diken: boyanan uçlar")]
        public Color paintColor = new Color32(0xF0, 0x3F, 0xD0, 0xFF);
        [Tooltip("Ölüm noktasından bu uzaklığa kadar (birim) uçlar boyanır.")]
        [Min(0f)] public float paintRadius = 1.7f;
        [Tooltip("Boyanın yayılıp küçülme süresi (sn). Sonunda %40 boyda kalır.")]
        [Min(0.05f)] public float paintTime = 1f;

        [Header("Dash tuzağı: yırtılan kâğıt")]
        [Min(0f)] public float tearSize = 1f;

        public static HazardFxSettingsSO Load()
        {
            if (_instance == null) _instance = Resources.Load<HazardFxSettingsSO>(ResourcePath);
            if (_instance == null) _instance = CreateInstance<HazardFxSettingsSO>();
            return _instance;
        }
    }
}
