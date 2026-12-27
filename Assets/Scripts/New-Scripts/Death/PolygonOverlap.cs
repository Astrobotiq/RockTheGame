using UnityEngine;

namespace New_Scripts.Death
{
    /// <summary>Diken temas testlerinin ortak çokgen kesişimi (spike path ve karo diken).</summary>
    internal static class PolygonOverlap
    {
        // Çokgen kesişimi: kenarlar kesişiyor ya da biri ötekinin içinde. Yelpazede papyon olan dilimde de çalışır.
        public static bool Overlaps(Vector2[] a, Vector2[] b)
        {
            for (int i = 0; i < a.Length; i++)
                for (int j = 0; j < b.Length; j++)
                    if (SegmentsCross(a[i], a[(i + 1) % a.Length], b[j], b[(j + 1) % b.Length])) return true;
            foreach (Vector2 p in b)
                if (Inside(p, a)) return true;
            return Inside(a[0], b);
        }

        private static bool SegmentsCross(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            float d1 = Cross(b - a, c - a), d2 = Cross(b - a, d - a);
            float d3 = Cross(d - c, a - c), d4 = Cross(d - c, b - c);
            return d1 * d2 < 0f && d3 * d4 < 0f;
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        private static bool Inside(Vector2 p, Vector2[] polygon)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                Vector2 a = polygon[i], b = polygon[j];
                if (a.y > p.y != b.y > p.y && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }

            return inside;
        }
    }
}
