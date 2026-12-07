using New_Scripts.Audio;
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

        [Header("Gönderen: dash sonrası soluk kontur")]
        [Min(0f)] public float markerHoldSeconds = 1f;
        [Min(0f)] public float markerFadeSeconds = 0.5f;
        [Range(0f, 1f)] public float markerAlpha = 0.55f;
        [Tooltip("Konturun dash çizgisinden iki yana uzaklığı (dünya birimi).")]
        [Min(0.1f)] public float markerHalfWidth = 0.6f;

        [Header("Gönderen: tuzak patlayınca")]
        public AudioCuePlayEventChannelSO sfxPlayChannel;
        [Tooltip("Yer tutucu: ceza balonunun patlama sesi.")]
        public AudioCueSO sprungCue;
        public DashTrapVibrationSettingsSO vibration;

        public static DashTrapSettingsSO Load() => Resources.Load<DashTrapSettingsSO>(ResourcePath);
    }
}
