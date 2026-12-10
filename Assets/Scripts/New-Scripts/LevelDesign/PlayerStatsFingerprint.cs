using New_Scripts.Player;
using UnityEngine;

namespace New_Scripts.LevelDesign
{
    /// <summary>
    /// PlayerStatsSO değerlerinin kısa parmak izi. Ulaşım yolları ölçülürken kaydedilir; ayarlar sonradan değişirse
    /// prob "ölçüm eski" uyarısını buradan verir.
    /// </summary>
    public static class PlayerStatsFingerprint
    {
        public static string Compute(PlayerStatsSO stats)
        {
            if (stats == null) return string.Empty;
            return Hash(JsonUtility.ToJson(stats));
        }

        /// <summary>FNV-1a 64 bit: string.GetHashCode oturumlar arasında kararlı değil.</summary>
        public static string Hash(string text)
        {
            const ulong offset = 14695981039346656037UL;
            const ulong prime = 1099511628211UL;

            ulong hash = offset;
            foreach (char c in text)
            {
                hash ^= c;
                hash *= prime;
            }
            return hash.ToString("x16");
        }
    }
}
