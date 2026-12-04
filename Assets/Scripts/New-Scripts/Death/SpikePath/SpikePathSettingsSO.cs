using UnityEngine;

namespace New_Scripts.Death
{
    /// <summary>Diken yollarının ortak öldürme payları.</summary>
    [CreateAssetMenu(menuName = "RockTheGame/Hazard/Spike Path Settings")]
    public class SpikePathSettingsSO : ScriptableObject
    {
        [Tooltip("Yumuşak stilde öldürme bandının diken boyuna oranı.")]
        [Range(0f, 1f)] public float softKillFraction = 0.55f;

        [Tooltip("Kuvars stilde öldürme bandının diken boyuna oranı (kümeler seyrek, gövdeye yakın).")]
        [Range(0f, 1f)] public float quartzKillFraction = 0.25f;

        [Tooltip("Collider'ın her açık uçtan, bant yarıçapına ek olarak kısaltıldığı pay (birim).")]
        [Min(0f)] public float endInset = 0.45f;

        public float KillFraction(SpikeStyle style)
        {
            return style == SpikeStyle.Quartz ? quartzKillFraction : softKillFraction;
        }
    }
}
