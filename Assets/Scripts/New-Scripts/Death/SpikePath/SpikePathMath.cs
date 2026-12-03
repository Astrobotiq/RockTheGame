using System.Collections.Generic;
using UnityEngine;

namespace New_Scripts.Death
{
    /// <summary>
    /// Diken yolu için saf geometri: şekil → orta çizgi örnekleri. Merkez yerel orijindir;
    /// açılar kutupsaldır (0° sağ, 90° yukarı, saat yönünün tersi).
    /// </summary>
    public static class SpikePathMath
    {
        /// <summary>Ardışık iki örnek arasındaki en büyük açı adımı.</summary>
        public const float MaxAngleStepDeg = 5f;
        /// <summary>Ardışık iki örnek arasındaki en büyük kiriş uzunluğu.</summary>
        public const float MaxSegmentLength = 0.5f;

        public static Vector2 OvalPointAtPolarAngle(float radiusX, float radiusY, float angleDeg)
        {
            Vector2 dir = Direction(angleDeg);
            float x = dir.x / radiusX;
            float y = dir.y / radiusY;
            return dir / Mathf.Sqrt(x * x + y * y);
        }

        /// <summary>Merkezden o açıda çıkan ışının yuvarlak kutu çevresini kestiği nokta.</summary>
        public static Vector2 RoundedBoxPointAtPolarAngle(Vector2 halfSize, float cornerRadius, float angleDeg)
        {
            Vector2 dir = Direction(angleDeg);
            // Kutu simetrik: birinci çeyrekte çöz, işareti sonra geri ver.
            var abs = new Vector2(Mathf.Abs(dir.x), Mathf.Abs(dir.y));
            var corner = new Vector2(halfSize.x - cornerRadius, halfSize.y - cornerRadius);

            float t = halfSize.x / abs.x;
            if (!(t * abs.y <= corner.y))
            {
                t = halfSize.y / abs.y;
                if (!(t * abs.x <= corner.x))
                {
                    float along = Vector2.Dot(abs, corner);
                    t = along + Mathf.Sqrt(Mathf.Max(0f, along * along - corner.sqrMagnitude + cornerRadius * cornerRadius));
                }
            }

            return dir * t;
        }

        public static float ClampCornerRadius(Vector2 halfSize, float cornerRadius, float minRadius)
        {
            // Kutu minRadius'tan küçükse üst sınır kazanır: köşe kutudan büyük olamaz.
            return Mathf.Min(Mathf.Max(cornerRadius, minRadius), Mathf.Min(halfSize.x, halfSize.y));
        }

        /// <summary>
        /// Yay/oval ya da yuvarlak kutu çevresini iki açı arasında örnekler (uçlar dahil).
        /// <paramref name="size"/> yayda (rx, ry), kutuda halfSize.
        /// </summary>
        public static List<PathSample> SampleAngles(SpikePathShape shape, Vector2 size, float cornerRadius, float startDeg, float endDeg)
        {
            while (endDeg < startDeg) endDeg += 360f;

            int steps = Mathf.Max(1, Mathf.CeilToInt((endDeg - startDeg) / MaxAngleStepDeg));
            var points = new List<Vector2> { PointAt(shape, size, cornerRadius, startDeg) };
            float previousDeg = startDeg;
            for (int i = 1; i <= steps; i++)
            {
                float deg = Mathf.Lerp(startDeg, endDeg, (float)i / steps);
                AppendSegment(points, shape, size, cornerRadius, previousDeg, deg);
                previousDeg = deg;
            }

            return BuildSamples(points);
        }

        private static Vector2 Direction(float angleDeg)
        {
            float rad = angleDeg * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
        }

        private static Vector2 PointAt(SpikePathShape shape, Vector2 size, float cornerRadius, float angleDeg)
        {
            return shape == SpikePathShape.RoundedBox
                ? RoundedBoxPointAtPolarAngle(size, cornerRadius, angleDeg)
                : OvalPointAtPolarAngle(size.x, size.y, angleDeg);
        }

        // Açı aralığının sonundaki noktayı ekler; kiriş uzunsa önce araya açı koyar.
        private static void AppendSegment(List<Vector2> points, SpikePathShape shape, Vector2 size, float cornerRadius, float fromDeg, float toDeg)
        {
            Vector2 end = PointAt(shape, size, cornerRadius, toDeg);
            float midDeg = (fromDeg + toDeg) * 0.5f;
            if (Vector2.Distance(points[points.Count - 1], end) > MaxSegmentLength && midDeg > fromDeg && midDeg < toDeg)
            {
                AppendSegment(points, shape, size, cornerRadius, fromDeg, midDeg);
                AppendSegment(points, shape, size, cornerRadius, midDeg, toDeg);
                return;
            }

            points.Add(end);
        }

        // Teğet merkezi farkla (uçlarda tek yönlü), normal teğetin merkezden uzağa bakan dikmesi.
        private static List<PathSample> BuildSamples(List<Vector2> points)
        {
            var samples = new List<PathSample>(points.Count);
            float s = 0f;
            for (int i = 0; i < points.Count; i++)
            {
                if (i > 0) s += Vector2.Distance(points[i - 1], points[i]);

                Vector2 tangent = (points[Mathf.Min(i + 1, points.Count - 1)] - points[Mathf.Max(i - 1, 0)]).normalized;
                var normal = new Vector2(tangent.y, -tangent.x);
                if (Vector2.Dot(normal, points[i]) < 0f) normal = -normal;

                samples.Add(new PathSample { Position = points[i], Normal = normal, Tangent = tangent, S = s });
            }

            return samples;
        }
    }
}
