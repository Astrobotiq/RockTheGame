using UnityEngine;

namespace New_Scripts.Multiplayer.Trap
{
    /// <summary>Dash çizgisinin saf hesapları (docs/multiplayer-dash-tuzagi-plani.md → "Dash'ten çizgiye").</summary>
    public static class DashTrapMath
    {
        /// <summary>Kırpıldıktan sonra bundan kısa kalan çizgi tuzak sayılmaz, hak harcanmaz.</summary>
        public const float MinLength = 0.5f;

        /// <summary>Çizgiyi dash'in başladığı odaya kırpar (Liang–Barsky); oda dışında ya da kısaysa false.</summary>
        public static bool TryClip(Vector2 start, Vector2 end, Rect room, out Vector2 a, out Vector2 b)
        {
            a = start;
            b = end;
            Vector2 delta = end - start;
            float from = 0f, to = 1f;
            if (!Clip(-delta.x, start.x - room.xMin, ref from, ref to) ||
                !Clip(delta.x, room.xMax - start.x, ref from, ref to) ||
                !Clip(-delta.y, start.y - room.yMin, ref from, ref to) ||
                !Clip(delta.y, room.yMax - start.y, ref from, ref to))
                return false;

            a = start + delta * from;
            b = start + delta * to;
            return Vector2.Distance(a, b) >= MinLength;
        }

        // p * t <= q koşulunu sağlayan t aralığına daraltır.
        private static bool Clip(float p, float q, ref float from, ref float to)
        {
            if (Mathf.Approximately(p, 0f)) return q >= 0f;
            float t = q / p;
            if (p < 0f) from = Mathf.Max(from, t);
            else to = Mathf.Min(to, t);
            return from <= to;
        }
    }
}
