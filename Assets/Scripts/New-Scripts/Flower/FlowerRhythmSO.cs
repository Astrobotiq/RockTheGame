using UnityEngine;

namespace New_Scripts.Flower
{
    /// <summary>
    /// Çiçek ritmi: kapalı / açılış / açık / uyarı / snap süreleri. Aynı ritmi kullanan çiçekler aynı hızda döner; level
    /// designer çiçekte ritmi ve faz kaymasını seçer. Tek bir çiçeğe özel süre gerekiyorsa <see cref="FlowerCycle"/>'daki
    /// "özel süre" seçeneği bu SO'yu yok sayar.
    /// </summary>
    [CreateAssetMenu(fileName = "FlowerRhythm", menuName = "RockTheGame/Flower/Ritim (Rhythm)")]
    public class FlowerRhythmSO : ScriptableObject
    {
        public FlowerCycleTimings timings = FlowerCycleTimings.Default;
    }
}
