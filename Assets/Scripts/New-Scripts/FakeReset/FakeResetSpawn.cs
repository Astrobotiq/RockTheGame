using UnityEngine;

namespace New_Scripts.FakeReset
{
    /// <summary>
    /// Sahte "1. seviye" odasının doğma noktası işareti. Odalar ayrı prefab olduğu için sayaç odası bu noktaya
    /// sahne referansıyla ulaşamaz; işaret kendini kaydeder. Oda kökünde durmalı (oda uyuyunca kapanan
    /// içerikte değil), yoksa uyuyan odada kayıt düşer.
    /// </summary>
    [AddComponentMenu("RockTheGame/Fake Reset/Fake Reset Spawn")]
    public class FakeResetSpawn : MonoBehaviour
    {
        [Tooltip("Oyuncunun doğacağı nokta (genelde odanın Checkpoint'i).")]
        [SerializeField] private Transform spawnPoint;

        public static Transform Current { get; private set; }

        private void OnEnable() => Current = spawnPoint != null ? spawnPoint : transform;

        private void OnDisable()
        {
            if (Current == (spawnPoint != null ? spawnPoint : transform)) Current = null;
        }
    }
}
