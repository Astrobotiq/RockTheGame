using New_Scripts.Player;
using UnityEngine;

namespace New_Scripts.Multiplayer.Trap
{
    /// <summary>Dash tuzağının titreşimi (sistem başına bir ayar SO'su deseni). Eğri zamanı 0–1; his testi DT5'te.</summary>
    [CreateAssetMenu(fileName = "DashTrapVibrationSettings", menuName = "Rock The Game/Multiplayer/Dash Trap Vibration Settings")]
    public sealed class DashTrapVibrationSettingsSO : ScriptableObject
    {
        [Tooltip("Gönderende: kurduğun tuzak rakibi öldürdü.")]
        public RumbleProfile SprungProfile;
    }
}
