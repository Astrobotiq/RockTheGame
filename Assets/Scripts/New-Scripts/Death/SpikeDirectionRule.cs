using System.Collections.Generic;
using UnityEngine;

namespace New_Scripts.Death
{
    /// <summary>
    /// Yönlü diken kuralı (docs/superpowers/specs/2026-12-27-yonlu-diken-design.md §3): oyuncu dokunduğu bütün
    /// yüzlerden uzaklaşıyorsa yaşar. Saf mantık.
    /// </summary>
    public static class SpikeDirectionRule
    {
        /// <param name="relativeStep">Oyuncunun bu adımdaki yer değiştirmesi eksi dikeninki.</param>
        /// <param name="facings">Dokunulan yüzlerin baktığı birim yönler; boşsa yön yok demektir ve öldürür.</param>
        /// <param name="awaySpeed">Yaşamak için aşılması gereken uzaklaşma hızı (birim/sn).</param>
        public static bool Kills(Vector2 relativeStep, IReadOnlyList<Vector2> facings, float deltaTime, float awaySpeed)
        {
            if (facings.Count == 0 || deltaTime <= 0f) return true;

            for (int i = 0; i < facings.Count; i++)
                if (Vector2.Dot(relativeStep, facings[i]) / deltaTime <= awaySpeed) return true;
            return false;
        }
    }
}
