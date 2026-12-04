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
        /// <summary>Şeridin dikenli tarafta diken boyunun kaç katı uzandığı (Kuvars prizması, nefes, kontur payı).</summary>
        public const float SpikeReach = 1.4f;
        /// <summary>Şeridin kenarında bırakılan pay (birim).</summary>
        public const float EdgePadding = 0.1f;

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

        /// <summary>
        /// Şekli görünür aralıklarına böler. Yay/kutuda aralıklar derece (x başlangıç, y bitiş), boş liste kapalı
        /// tam halka; çizgide soldan ölçülen birim, boş liste tam çizgi.
        /// </summary>
        public static List<SubPath> BuildSubPaths(SpikePathShape shape, Vector2 size, float cornerRadius, float lineLength, IReadOnlyList<Vector2> visibleRanges)
        {
            var paths = new List<SubPath>();
            if (shape == SpikePathShape.Line)
            {
                if (visibleRanges.Count == 0) paths.Add(LinePath(lineLength, 0f, lineLength));
                foreach (var range in visibleRanges)
                    if (TryClampLineRange(range, lineLength, out var clamped)) paths.Add(LinePath(lineLength, clamped.x, clamped.y));
                return paths;
            }

            if (visibleRanges.Count == 0)
            {
                var loop = SampleAngles(shape, size, cornerRadius, 0f, 360f);
                CloseSeam(loop);
                paths.Add(ToSubPath(loop, true));
                return paths;
            }

            foreach (var range in visibleRanges)
                paths.Add(ToSubPath(SampleAngles(shape, size, cornerRadius, range.x, range.y), false));
            return paths;
        }

        /// <summary>
        /// Çizgi aralığını sıralar (ters girileni çevirir) ve [0, lineLength] içine kırpar.
        /// Geriye uzunluk kalmazsa false döner.
        /// </summary>
        public static bool TryClampLineRange(Vector2 range, float lineLength, out Vector2 clamped)
        {
            float max = Mathf.Max(0f, lineLength);
            clamped = new Vector2(
                Mathf.Clamp(Mathf.Min(range.x, range.y), 0f, max),
                Mathf.Clamp(Mathf.Max(range.x, range.y), 0f, max));
            return clamped.y > clamped.x;
        }

        public static float KillHalfThickness(float core, float spikeHeight, float killFraction)
        {
            return core * 0.5f + spikeHeight * killFraction;
        }

        /// <summary>Öldürme bandı: x = normal yönünde ofset, y = edgeRadius.</summary>
        public static Vector2 KillBand(SpikeDirection dir, float core, float spikeHeight, float killFraction)
        {
            if (dir == SpikeDirection.Both) return new Vector2(0f, KillHalfThickness(core, spikeHeight, killFraction));

            // Tek yönlü bant: gövdenin dikensiz yüzünden dikenli taraftaki dolu dibe kadar.
            float reach = spikeHeight * killFraction;
            float offset = reach * 0.5f;
            return new Vector2(dir == SpikeDirection.Outward ? offset : -offset, (core + reach) * 0.5f);
        }

        /// <summary>
        /// Dış ve iç tarafta farklı diken boyu için öldürme bandı: <paramref name="hOut"/> dışa,
        /// <paramref name="hIn"/> merkeze bakan taraf. Bant iki tarafta da o tarafın dolu dibinde biter.
        /// </summary>
        public static Vector2 KillBand(SpikeDirection dir, float core, float hOut, float hIn, float killFraction)
        {
            if (dir == SpikeDirection.Outward) return KillBand(dir, core, hOut, killFraction);
            if (dir == SpikeDirection.Inward) return KillBand(dir, core, hIn, killFraction);

            float outer = KillHalfThickness(core, hOut, killFraction);
            float inner = KillHalfThickness(core, hIn, killFraction);
            return new Vector2((outer - inner) * 0.5f, (outer + inner) * 0.5f);
        }

        /// <summary>
        /// Merkeze bakan taraftaki diken boyu: şerit <paramref name="innerLimit"/> uzaklığını aşmayacak kadar
        /// kısaltılır (küçük yarıçapta iç kenar katlanmasın). Çizgide sınır sonsuzdur.
        /// </summary>
        public static float InnerSpikeHeight(float spikeHeight, float core, float innerLimit)
        {
            return Mathf.Clamp((innerLimit - core * 0.5f - EdgePadding) / SpikeReach, 0f, spikeHeight);
        }

        /// <summary>
        /// Noktaları normal boyunca kaydırır ve açık yolun iki ucundan, yol uzunluğu (S) boyunca
        /// <paramref name="trimEachEnd"/> keser. Geriye uzunluk kalmazsa boş liste döner.
        /// </summary>
        public static List<Vector2> OffsetAndTrim(SubPath path, float offset, float trimEachEnd)
        {
            float trim = path.Closed ? 0f : trimEachEnd;
            float from = trim;
            float to = path.Length - trim;
            var points = new List<Vector2>();
            if (to <= from) return points;

            var samples = path.Samples;
            for (int i = 1; i < samples.Count; i++)
            {
                PathSample a = samples[i - 1];
                PathSample b = samples[i];
                if (b.S <= from || a.S >= to) continue;

                if (points.Count == 0) points.Add(OffsetPointAt(a, b, offset, from));
                points.Add(OffsetPointAt(a, b, offset, Mathf.Min(b.S, to)));
            }

            return points;
        }

        /// <summary>Öldürme alanının hedefe bakan kenarı hedeften fitGap uzakta olacak orta çizgi boyu.</summary>
        public static float FitCenterline(float targetExtent, float fitGap, SpikeDirection dir, float core, float spikeHeight, float killFraction)
        {
            Vector2 band = KillBand(dir, core, spikeHeight, killFraction);
            return targetExtent + fitGap - band.x + band.y;
        }

        /// <summary>
        /// Artan f için f(x) = target olan x'i ikiye bölerek bulur; start'tan iki yana katlayarak aralık arar.
        /// Aralık bulunamazsa en yakın uç döner.
        /// </summary>
        public static float SolveIncreasing(System.Func<float, float> f, float target, float start, int iterations = 24)
        {
            float lo = start, hi = start;
            for (int i = 0; i < 16 && f(lo) > target; i++) lo *= 0.5f;
            for (int i = 0; i < 16 && f(hi) < target; i++) hi *= 2f;
            for (int i = 0; i < iterations; i++)
            {
                float mid = (lo + hi) * 0.5f;
                if (f(mid) < target) lo = mid;
                else hi = mid;
            }

            return hi;
        }

        private static SubPath LinePath(float lineLength, float from, float to)
        {
            float left = -lineLength * 0.5f;
            var start = new PathSample { Position = new Vector2(left + from, 0f), Normal = Vector2.up, Tangent = Vector2.right, S = 0f };
            var end = start;
            end.Position = new Vector2(left + to, 0f);
            end.S = to - from;
            return ToSubPath(new List<PathSample> { start, end }, false);
        }

        private static SubPath ToSubPath(List<PathSample> samples, bool closed)
        {
            return new SubPath { Samples = samples, Length = samples[samples.Count - 1].S, Closed = closed };
        }

        // Son örneği ilkinin konumuna oturtur; dikişteki teğet/normal iki komşudan merkezi farkla hesaplanır.
        private static void CloseSeam(List<PathSample> loop)
        {
            int last = loop.Count - 1;
            PathSample first = loop[0];
            PathSample previous = loop[last - 1];

            first.Tangent = (loop[1].Position - previous.Position).normalized;
            first.Normal = OutwardNormal(first.Tangent, first.Position);
            loop[0] = first;

            PathSample end = first;
            end.S = previous.S + Vector2.Distance(previous.Position, first.Position);
            loop[last] = end;
        }

        private static Vector2 OffsetPointAt(PathSample a, PathSample b, float offset, float s)
        {
            float t = Mathf.InverseLerp(a.S, b.S, s);
            return Vector2.Lerp(a.Position + a.Normal * offset, b.Position + b.Normal * offset, t);
        }

        private static Vector2 OutwardNormal(Vector2 tangent, Vector2 position)
        {
            var normal = new Vector2(tangent.y, -tangent.x);
            return Vector2.Dot(normal, position) < 0f ? -normal : normal;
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
                samples.Add(new PathSample { Position = points[i], Normal = OutwardNormal(tangent, points[i]), Tangent = tangent, S = s });
            }

            return samples;
        }
    }
}
