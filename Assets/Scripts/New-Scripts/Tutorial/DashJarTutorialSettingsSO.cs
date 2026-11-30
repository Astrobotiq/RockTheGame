using UnityEngine;

namespace New_Scripts.Tutorial
{
    /// <summary>
    /// Oda 6 kavanoz tutorial'ının zaman ve nişan ayarları. Tüm süreler unscaled saniyedir.
    /// Değerler his kararıdır: Play Mode'da asset'i değiştirip gamepad ile dene (docs/systems/dash-jar-tutorial.md).
    /// </summary>
    [CreateAssetMenu(fileName = "DashJarTutorialSettings", menuName = "RockTheGame/Tutorial/Dash Jar Tutorial Settings")]
    public class DashJarTutorialSettingsSO : ScriptableObject
    {
        [Header("Zaman ölçeği")]
        [Tooltip("Kavanoz menzile girince yükselişte ulaşılan yavaş zaman ölçeği.")]
        [SerializeField, Range(0f, 1f)] private float slowScale = 0.1f;
        [Tooltip("Nişan, dash ve 'slingshot hazır' adımlarındaki bekleme ölçeği. 0 = zaman durur.")]
        [SerializeField, Range(0f, 1f)] private float holdScale = 0f;

        [Header("Rampalar (unscaled sn)")]
        [SerializeField, Min(0f)] private float rampInDuration = 0.15f;
        [SerializeField, Min(0f)] private float rampOutDuration = 0.3f;
        [Tooltip("Kavanoz kırılıp dash bitince zamanın 1'den bekleme ölçeğine inme süresi.")]
        [SerializeField, Min(0f)] private float refillFreezeDuration = 0.08f;

        [Header("Nişan")]
        [Tooltip("Sol stick kavanoza bu kadar süre doğru kalırsa dash adımına geçilir (unscaled sn).")]
        [SerializeField, Min(0f)] private float aimConfirmTime = 0.2f;
        [Tooltip("Dash adımında nişan bu kadar süre kaybolursa nişan adımına dönülür (unscaled sn).")]
        [SerializeField, Min(0f)] private float aimLostGrace = 0.3f;
        [Tooltip("Sol stick ile kavanoz yönü arasındaki en büyük açı (derece).")]
        [SerializeField, Range(0f, 90f)] private float aimToleranceDeg = 20f;

        public float SlowScale => slowScale;
        public float HoldScale => holdScale;
        public float RampInDuration => rampInDuration;
        public float RampOutDuration => rampOutDuration;
        public float RefillFreezeDuration => refillFreezeDuration;
        public float AimConfirmTime => aimConfirmTime;
        public float AimLostGrace => aimLostGrace;
        public float AimToleranceDeg => aimToleranceDeg;
    }
}
