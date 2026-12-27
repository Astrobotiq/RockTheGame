using UnityEngine;

namespace New_Scripts.Tutorial
{
    /// <summary>
    /// Oda 10 sapan tutorial'ının zaman ve dash yardımı ayarları. Tüm süreler unscaled saniyedir.
    /// Değerler his kararıdır: Play Mode'da asset'i değiştirip gamepad ile dene (docs/systems/slingshot-tutorial.md).
    /// </summary>
    [CreateAssetMenu(fileName = "SlingshotTutorialSettings", menuName = "RockTheGame/Tutorial/Slingshot Tutorial Settings")]
    public class SlingshotTutorialSettingsSO : ScriptableObject
    {
        [Header("Zaman ölçeği")]
        [Tooltip("Node menzile girince yükselişte ulaşılan yavaş zaman ölçeği.")]
        [SerializeField, Range(0f, 1f)] private float slowScale = 0.1f;
        [Tooltip("Bekleme adımlarının ölçeği. 0 = zaman durur.")]
        [SerializeField, Range(0f, 1f)] private float holdScale = 0f;

        [Header("Rampalar (unscaled sn)")]
        [SerializeField, Min(0f)] private float rampInDuration = 0.15f;

        [Header("Kelebeğe dash yardımı")]
        [Tooltip("Sol stick kelebeğin yönünden en çok bu kadar saparsa dash tam kelebeğe gider (derece).")]
        [SerializeField, Range(0f, 90f)] private float aimToleranceDeg = 45f;

        public float SlowScale => slowScale;
        public float HoldScale => holdScale;
        public float RampInDuration => rampInDuration;
        public float AimToleranceDeg => aimToleranceDeg;
    }
}
