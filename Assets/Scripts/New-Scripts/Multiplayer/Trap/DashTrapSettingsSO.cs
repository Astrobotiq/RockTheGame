using New_Scripts.Death;
using UnityEngine;

namespace New_Scripts.Multiplayer.Trap
{
    /// <summary>Dash tuzağının ayarları (Resources/Multiplayer/DashTrapSettings). Değerler başlangıç önerisi.</summary>
    [CreateAssetMenu(menuName = "RockTheGame/Multiplayer/Dash Trap Settings")]
    public sealed class DashTrapSettingsSO : ScriptableObject
    {
        public const string ResourcePath = "Multiplayer/DashTrapSettings";

        [Header("Diken yolu")]
        [Tooltip("Görünüm, öldürme payı ve DeathZone bu prefab'dan gelir (SpikePath.prefab).")]
        public SpikePath prefab;
        [Min(0.1f)] public float spikeHeight = 1f;

        [Header("Süreler (sn)")]
        [Tooltip("Alıcının o anki odasına kurulan tuzağın büyüme süresi; bu sürede öldürmez.")]
        [Min(0f)] public float growSeconds = 0.6f;
        [Tooltip("Öldürdükten sonra kırılıp kaybolma süresi.")]
        [Min(0f)] public float breakSeconds = 0.35f;

        public static DashTrapSettingsSO Load() => Resources.Load<DashTrapSettingsSO>(ResourcePath);
    }
}
