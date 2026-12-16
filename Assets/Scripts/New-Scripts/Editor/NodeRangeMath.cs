using System.Collections.Generic;
using UnityEngine;

namespace New_Scripts.Editor
{
    /// <summary>Kanca menzili çiziminin saf kuralları.</summary>
    public static class NodeRangeMath
    {
        /// <summary>
        /// Menzil daireleri kesişen (ya da değen) node çiftleri: uzaklık ≤ 2 × <paramref name="radius"/>.
        /// Sıra kararlıdır: (0,1), (0,2), …, (1,2), …
        /// </summary>
        public static List<(int, int)> LinkedPairs(IReadOnlyList<Vector2> nodes, float radius)
        {
            var pairs = new List<(int, int)>();
            float reach = 2f * radius;
            for (int i = 0; i < nodes.Count; i++)
            for (int j = i + 1; j < nodes.Count; j++)
                if ((nodes[j] - nodes[i]).sqrMagnitude <= reach * reach)
                    pairs.Add((i, j));
            return pairs;
        }
    }
}
