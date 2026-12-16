using New_Scripts.Gravity;
using UnityEngine;

namespace New_Scripts.Player.Nodes.Rotation
{
    /// <summary>
    /// Node etrafında bir tur dönülünce atanmış yerçekimi bölgesini (odayı kaplayan tek bölge) çevirir.
    /// Oyuncu bölgenin içinde olduğu için yönü bir sonraki fizik adımında döner.
    /// </summary>
    public class GravityFlipRotationEffect : MonoBehaviour, IFullRotationEffect
    {
        [Tooltip("Odayı kaplayan bölge; sahnedeki her node için ayrıca atanır.")]
        [SerializeField] private GravityZone zone;

        /// <summary>Çevrilen bölge (oda denetimi, yakınsak sınır kontrolü için).</summary>
        public GravityZone Zone => zone;

        public void OnFullRotationCompleted()
        {
            if (zone == null)
            {
                Debug.LogError($"[GravityFlipRotationEffect] '{name}': zone atanmamış.", this);
                return;
            }

            zone.Flip(transform);
        }
    }
}
