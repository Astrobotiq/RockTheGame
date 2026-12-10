using UnityEngine;

namespace New_Scripts.LevelDesign
{
    /// <summary>Ulaşım yolundan seviye tasarımında okunacak ölçüleri türetir. Saf: sahneye ve zamana bağlı değil.</summary>
    public static class ReachPathMetrics
    {
        /// <summary>Başlangıçtan bu kadar yükselmeyen yol "zıplamadı" sayılır (düşme, düz dash).</summary>
        public const float RiseEpsilon = 0.01f;

        /// <summary>En yüksek nokta; eşitlikte ilk ulaşılan. Boş yolda sıfır.</summary>
        public static Vector2 Apex(Vector2[] points)
        {
            if (points == null || points.Length == 0) return Vector2.zero;

            Vector2 apex = points[0];
            for (int i = 1; i < points.Length; i++)
                if (points[i].y > apex.y) apex = points[i];
            return apex;
        }

        /// <summary>
        /// Yol tepeden sonra başlangıç yüksekliğine (y = 0) indiği yerin x'i: "aynı yükseklikteki platforma ne kadar
        /// uzağa ulaşırım". Yükselmeyen ya da geri inmeyen yolda false.
        /// </summary>
        public static bool TryDistanceAtStartHeight(Vector2[] points, out float x)
        {
            x = 0f;
            if (points == null || points.Length < 2) return false;

            int apexIndex = 0;
            for (int i = 1; i < points.Length; i++)
                if (points[i].y > points[apexIndex].y) apexIndex = i;
            if (points[apexIndex].y <= RiseEpsilon) return false;

            for (int i = apexIndex + 1; i < points.Length; i++)
            {
                Vector2 a = points[i - 1], b = points[i];
                if (b.y > 0f) continue;
                float t = Mathf.Approximately(a.y, b.y) ? 1f : a.y / (a.y - b.y);
                x = Mathf.Lerp(a.x, b.x, t);
                return true;
            }
            return false;
        }

        /// <summary>İlk noktadan son noktaya geçen süre.</summary>
        public static float Duration(Vector2[] points, float stepSeconds) =>
            points == null || points.Length < 2 ? 0f : (points.Length - 1) * stepSeconds;
    }
}
