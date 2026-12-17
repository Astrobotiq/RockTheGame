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

        // endInset kaldırıldı (SZ4): öldürme bandı her açık uca kadar gider, uç kısaltması yok. Alan serileştirilmişti;
        // eski asset'lerdeki değeri Unity sessizce yok sayar, veri kaybı yok.

        public float KillFraction(SpikeStyle style)
        {
            return style == SpikeStyle.Quartz ? quartzKillFraction : softKillFraction;
        }
    }
}
