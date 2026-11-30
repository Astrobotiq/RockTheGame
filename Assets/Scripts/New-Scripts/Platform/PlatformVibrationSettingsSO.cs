using UnityEngine;
using New_Scripts.Player;

namespace New_Scripts.Platform
{
    [CreateAssetMenu(fileName = "PlatformVibrationSettings", menuName = "Platform/Vibration Settings")]
    public class PlatformVibrationSettingsSO : ScriptableObject
    {
        [Header("LaunchPad Profiles")]
        public RumbleProfile LaunchPadProfile;

        [Header("LaunchPad Note Tail")]
        [Tooltip("Vuruşun ardından çalan notanın sönüşünü de titreşim olarak ver.")]
        public bool NoteRumbleEnabled = true;
        [Tooltip("Nota kuyruğunun en yüksek motor gücü.")]
        [Range(0f, 1f)] public float NoteRumbleStrength = 0.2f;
        [Tooltip("Nota kuyruğunun süresi (sn); son %40'ında söner.")]
        [Min(0f)] public float NoteRumbleDuration = 0.5f;

        [Header("Breakable Platform Profiles")]
        public ContinuousRumbleProfile BreakablePlatformProfile;

        [Header("Swap Block Profiles")]
        [Tooltip("Bir dash takas bloğundan hücre taşıdığında dash başına bir kez.")]
        public RumbleProfile SwapBlockProfile;

        [Header("Fairy Jar Profiles")]
        [Tooltip("Dash cam kavanozu kırınca. Yerçekimiyle kırılmada titreşim yok.")]
        public RumbleProfile FairyJarBreakProfile;
    }
}
