using System.Collections.Generic;
using UnityEngine;

namespace New_Scripts.Player.Nodes
{
    /// <summary>
    /// Halka birleşmesinin komşu seçimi (NodeHaloLink kullanır, EditMode'da test edilir).
    /// </summary>
    public static class NodeHaloLinkMath
    {
        /// <summary>Shader'daki _Nbr dizisinin boyu.</summary>
        public const int MaxNeighbours = 4;

        // Aynı merkezdeki iki halka (aynı node'un iki görseli) komşu sayılmaz: büyüğü küçüğü tümden silerdi.
        private const float ConcentricDistance = 0.05f;

        public struct Halo
        {
            public int Id;
            public int Room;
            public Vector2 Centre;
            public float Radius;
        }

        /// <summary>
        /// Aynı odada, halkaları yapışkanlık mesafesinden yakın olanlardan kenar boşluğu en küçük olanlar.
        /// result'a candidates indislerini yakından uzağa yazar, sayısını döndürür. Bellek ayırmaz.
        /// </summary>
        public static int SelectNeighbours(Halo self, IReadOnlyList<Halo> candidates, float stickiness, int[] result)
        {
            int count = 0;
            for (int i = 0; i < candidates.Count; i++)
            {
                Halo other = candidates[i];
                if (other.Id == self.Id || other.Room != self.Room) continue;

                float gap = Gap(self, other);
                if (gap >= stickiness) continue;
                if (Vector2.Distance(self.Centre, other.Centre) < ConcentricDistance) continue;

                // Sıralı ekleme: result her zaman yakından uzağa
                int at = count;
                while (at > 0 && gap < Gap(self, candidates[result[at - 1]])) at--;
                if (at >= result.Length) continue;
                if (count < result.Length) count++;
                for (int j = count - 1; j > at; j--) result[j] = result[j - 1];
                result[at] = i;
            }
            return count;
        }

        private static float Gap(Halo a, Halo b)
        {
            return Vector2.Distance(a.Centre, b.Centre) - a.Radius - b.Radius;
        }
    }
}
