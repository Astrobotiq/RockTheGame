using System.Collections.Generic;
using UnityEngine;

namespace New_Scripts.LevelDesign
{
    /// <summary>ReachProbe'un çizim hesapları. Saf: sahneye bağlı değil, EditMode'da sınanır.</summary>
    public static class ReachProbeMath
    {
        /// <summary>Yol noktasını dünyaya taşır; sola bakan probda x aynalanır.</summary>
        public static Vector2 ToWorld(Vector2 point, Vector2 origin, bool faceLeft) =>
            origin + new Vector2(faceLeft ? -point.x : point.x, point.y);

        /// <summary>
        /// Hayalet kutuların çizileceği nokta indeksleri: her <paramref name="interval"/> saniyede bir ve her zaman son nokta.
        /// İlk nokta (başlangıç) dahil değil, orada probun kendi kutusu var.
        /// </summary>
        public static List<int> BoxIndices(int pointCount, float stepSeconds, float interval)
        {
            var result = new List<int>();
            if (pointCount < 2 || stepSeconds <= 0f || interval <= 0f) return result;

            int every = Mathf.Max(1, Mathf.RoundToInt(interval / stepSeconds));
            for (int i = every; i < pointCount; i += every) result.Add(i);
            if (result.Count == 0 || result[result.Count - 1] != pointCount - 1) result.Add(pointCount - 1);
            return result;
        }

        /// <summary>Etiket metni: tepe ve aynı yüksekliğe dönüş mesafesi (sola bakan probda da pozitif yazılır).</summary>
        public static string Label(string name, Vector2 apex, bool hasDistance, float distance) =>
            hasDistance
                ? $"{name}\n↑{apex.y:0.0}  ↔{Mathf.Abs(distance):0.0}"
                : $"{name}\n↑{apex.y:0.0}";
    }
}
