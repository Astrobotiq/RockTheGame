using UnityEngine;

namespace New_Scripts.Tutorial
{
    /// <summary>
    /// Oda 10 sapan tutorial'ının zaman, nişan, kelebek ve N3 ayarları. Tüm süreler unscaled saniyedir.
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
        [SerializeField, Min(0f)] private float rampOutDuration = 0.3f;
        [Tooltip("Sapan dash'i bitince zamanın 1'den durmaya inme süresi .")]
        [SerializeField, Min(0f)] private float freeze3Duration = 0.15f;

        [Tooltip("Kelebek toplanınca zamanın durmaya inme süresi.")]
        [SerializeField, Min(0f)] private float freeze4Duration = 0.08f;

        [Header("Nişan")]
        [Tooltip("Sol stick kelebeğe bu kadar süre doğru kalırsa dash adımına geçilir (unscaled sn).")]
        [SerializeField, Min(0f)] private float aimConfirmTime = 0.2f;
        [Tooltip("Dash adımında nişan bu kadar süre kaybolursa nişan adımına dönülür (unscaled sn).")]
        [SerializeField, Min(0f)] private float aimLostGrace = 0.3f;
        [Tooltip("Sol stick ile kelebek yönü arasındaki en büyük açı (derece).")]
        [SerializeField, Range(0f, 90f)] private float aimToleranceDeg = 20f;

        public float SlowScale => slowScale;
        public float HoldScale => holdScale;
        public float RampInDuration => rampInDuration;
        public float RampOutDuration => rampOutDuration;
        public float Freeze3Duration => freeze3Duration;
        public float Freeze4Duration => freeze4Duration;
        public float AimConfirmTime => aimConfirmTime;
        public float AimLostGrace => aimLostGrace;
        public float AimToleranceDeg => aimToleranceDeg;
    }
}
