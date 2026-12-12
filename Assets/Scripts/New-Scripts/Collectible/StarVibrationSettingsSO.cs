using New_Scripts.Player;
using UnityEngine;

namespace New_Scripts.Collectible
{
    /// <summary>
    /// Yıldız toplanabiliri titreşimi. Süresi 0 olan profil çalmaz. Değerler başlangıç önerisi (peri toplamadan hafif);
    /// his kullanıcının kararı.
    /// </summary>
    [CreateAssetMenu(fileName = "StarVibrationSettings", menuName = "RockTheGame/Collectible/Star Vibration Settings")]
    public class StarVibrationSettingsSO : ScriptableObject
    {
        [Tooltip("Bütün yıldızı toplamak.")]
        public RumbleProfile starCollect;
        [Tooltip("Bulmaca parçasını toplamak (hafif).")]
        public RumbleProfile pieceCollect;
        [Tooltip("Parçalar birleşip 'şap' diye yapışınca.")]
        public RumbleProfile mergeSnap;
    }
}
