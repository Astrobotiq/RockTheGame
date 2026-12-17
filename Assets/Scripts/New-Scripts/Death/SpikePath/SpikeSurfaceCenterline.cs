using System.Collections.Generic;
using UnityEngine;

namespace New_Scripts.Death
{
    /// <summary>
    /// Duvar şeklinin orta çizgisi (plan docs/spikepath-zemin-uyumu-plani.md §6.2): SZ2'nin yüzey yolundan
    /// <see cref="SubPath"/> üretir. Saf mantık; Tilemap'i bilmez.
    /// <list type="bullet">
    /// <item>Orta çizgi yüzeyden tam <c>halfBody</c> dışarıdadır; gövde karoya girmez.</item>
    /// <item>Dış köşede merkezi köşe olan, yarıçapı <c>halfBody</c> bir çeyrek yay; S yayda referans yarıçapla
    /// (<c>halfBody + spikeHeight/2</c>) ilerler, böylece dikenler yelpaze gibi açılır.</item>
    /// <item>İç köşede orta çizgi miter noktasındadır; aynı konumda iki örnek (gelen ve giden yüzün teğetiyle)
    /// durur. Normal birim değil, iki yüz normalinin toplamıdır (uzunluk √2): <c>Konum ± Normal * e</c> iki yüze de
    /// tam e uzaklıkta köşegen birleşim verir.</item>
    /// <item>Normal teğetin sağındadır (mevcut şekillerle aynı sözleşme); bu yüzden yol, dolu tarafı solda bırakan
    /// yönde tutulur.</item>
    /// </list>
    /// </summary>
    public static class SpikeSurfaceCenterline
    {
        /// <summary>Dış köşe yayında örnekler arası en büyük açı.</summary>
        public const float ArcStepDeg = 15f;

        /// <summary>Hücre uzayında bir yol kurar; <paramref name="offset"/> sonuca eklenir (hücre → yerel uzay).</summary>
        public static SubPath Build(SurfacePath path, float halfBody, float spikeHeight, Vector2 offset)
        {
            var pts = path.Points;
            int n = pts.Count;
            if (n < 2 || path.Length <= 0f) return null;

            var samples = new List<PathSample>();
            float refRadius = halfBody + spikeHeight * 0.5f;
            float s = 0f;

            void Push(Vector2 position, Vector2 normal, Vector2 tangent, float slide, float advance, float fan)
            {
                if (samples.Count > 0) s += advance >= 0f ? advance : Vector2.Distance(samples[samples.Count - 1].Position, position);
                samples.Add(new PathSample { Position = position, Normal = normal, Tangent = tangent, S = s, Slide = slide, FanRef = fan });
            }

            for (int i = 0; i < n; i++)
            {
                // Kapalı yolda ilk nokta hem gelen hem giden yüze sahiptir; son nokta (ilkinin kopyası) yalnız gelen yüzü kapatır.
                bool hasIn = path.Closed || i > 0;
                bool hasOut = i < n - 1;

                Vector2 tIn = Vector2.zero, tOut = Vector2.zero;
                if (hasIn)
                {
                    int prev = i > 0 ? i - 1 : n - 2;
                    tIn = (pts[i].Position - pts[prev].Position).normalized;
                }
                if (hasOut) tOut = (pts[i + 1].Position - pts[i].Position).normalized;

                EmitPoint(pts[i], tIn, tOut, hasIn, hasOut, halfBody, refRadius, Push);
            }

            var sub = new SubPath { Samples = samples, Length = s, Closed = path.Closed };
            SurfaceEndKind first = SpikeSurfaceMath.ClassifyEnd(path, false);
            SurfaceEndKind last = SpikeSurfaceMath.ClassifyEnd(path, true);
            sub.StartEnd = first;
            sub.EndEnd = last;

            // Dolu taraf yürüyüşün sağındaysa dışa normal solda kalır: sözleşmeyi (normal sağda) korumak için ters çevir.
            if (path.Forward)
            {
                samples.Reverse();
                for (int i = 0; i < samples.Count; i++)
                {
                    PathSample p = samples[i];
                    p.Tangent = -p.Tangent;
                    p.S = s - p.S;
                    p.Slide = -p.Slide;
                    samples[i] = p;
                }
                sub.StartEnd = last;
                sub.EndEnd = first;
            }

            CutAtWall(sub, halfBody);

            for (int i = 0; i < samples.Count; i++)
            {
                PathSample p = samples[i];
                p.Position += offset;
                samples[i] = p;
            }
            return sub;
        }

        /// <summary>
        /// Hücreler, yerel uzay başlangıç/bitiş noktaları ve seçeneklerden alt yol. Dış hat hücre uzayında çıkarılır,
        /// noktalar <paramref name="offset"/> (hücre uzayının yerel uzaydaki kayması) ile çevrilir.
        /// Döngü yoksa ya da açık yol boşsa (başlangıç = bitiş) false.
        /// </summary>
        public static bool TryBuild(IEnumerable<Vector2Int> cells, Vector2 offset, Vector2 startLocal, Vector2 endLocal,
            bool forward, bool closed, float halfBody, float spikeHeight, out SubPath subPath)
        {
            subPath = null;
            SurfaceOutline outline = SpikeSurfaceMath.BuildOutline(cells);
            if (!SpikeSurfaceMath.TrySnap(outline, startLocal - offset, out SurfacePoint from)) return false;

            SurfacePath path;
            if (closed)
            {
                path = SpikeSurfaceMath.TraceClosed(outline, from, forward);
            }
            else
            {
                if (!SpikeSurfaceMath.TrySnap(outline, endLocal - offset, out SurfacePoint to) || to.Loop != from.Loop) return false;
                path = SpikeSurfaceMath.Trace(outline, from, to, forward);
            }

            subPath = Build(path, halfBody, spikeHeight, offset);
            return subPath != null;
        }

        /// <summary>true: 1×1 hücrede (cellSize ölçüsünde) bütün alanı kaplayan tek dikdörtgen fizik şekli.</summary>
        public static bool IsUnitSquareShape(IReadOnlyList<Vector2> points, float cellSize, float tolerance = 0.01f)
        {
            if (points == null || points.Count != 4) return false;
            Vector2 min = points[0], max = points[0];
            for (int i = 1; i < 4; i++) { min = Vector2.Min(min, points[i]); max = Vector2.Max(max, points[i]); }
            if (Mathf.Abs(max.x - min.x - cellSize) > tolerance || Mathf.Abs(max.y - min.y - cellSize) > tolerance) return false;
            // Dört köşe de sınır kutusunun köşesinde olmalı (eğik/üçgen şekil dışarıda kalır).
            foreach (Vector2 p in points)
                if (Mathf.Min(Mathf.Abs(p.x - min.x), Mathf.Abs(p.x - max.x)) > tolerance ||
                    Mathf.Min(Mathf.Abs(p.y - min.y), Mathf.Abs(p.y - max.y)) > tolerance) return false;
            return true;
        }

        /// <summary>
        /// Yol bir iç köşede bitiyorsa (<see cref="SurfaceEndKind.Wall"/>: karşı yüz dikensiz duvar) uç örneği köşegen
        /// (miter) yerine duvar düzleminde, yüze dik bir kesimdir: dikenler incelmeden duvara kadar tam boy sürer, şerit
        /// duvarın içine girmez. Miter noktası duvar düzleminden <paramref name="halfBody"/> uzaktadır; uç o kadar ötelenir,
        /// S ve uzunluk o kadar uzar. Yol içindeki iç köşelerde (iki yüz de dikenli) köşegen kalır.
        /// </summary>
        private static void CutAtWall(SubPath sub, float halfBody)
        {
            var samples = sub.Samples;
            if (sub.StartEnd == SurfaceEndKind.Wall && samples[0].Slide != 0f)
            {
                for (int i = 1; i < samples.Count; i++)
                {
                    PathSample q = samples[i];
                    q.S += halfBody;
                    samples[i] = q;
                }
                samples[0] = WallCut(samples[0], -halfBody, 0f);
                sub.Length += halfBody;
            }

            int last = samples.Count - 1;
            if (sub.EndEnd == SurfaceEndKind.Wall && samples[last].Slide != 0f)
            {
                samples[last] = WallCut(samples[last], halfBody, samples[last].S + halfBody);
                sub.Length = samples[last].S;
            }
        }

        // Miter örneğini aynı yüzde, teğet yönünde shift kadar ötelenmiş, birim normalli dik kesime çevirir.
        private static PathSample WallCut(PathSample miter, float shift, float s)
        {
            Vector2 t = miter.Tangent;
            var perpendicular = new Vector2(-t.y, t.x);
            Vector2 normal = Vector2.Dot(perpendicular, miter.Normal) >= 0f ? perpendicular : -perpendicular;
            miter.Position += t * shift;
            miter.Normal = normal;
            miter.Slide = 0f;
            miter.S = s;
            return miter;
        }

        private delegate void PushSample(Vector2 position, Vector2 normal, Vector2 tangent, float slide, float advance, float fan);

        private static void EmitPoint(SurfacePathPoint p, Vector2 tIn, Vector2 tOut, bool hasIn, bool hasOut,
            float o, float refRadius, PushSample push)
        {
            switch (p.Corner)
            {
                case SurfaceCornerKind.Outer when hasIn && hasOut:
                {
                    float angle = Vector2.SignedAngle(p.NormalIn, p.NormalOut);
                    int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(angle) / ArcStepDeg));
                    for (int k = 0; k <= steps; k++)
                    {
                        float a = angle * k / steps;
                        Vector2 normal = Rotate(p.NormalIn, a);
                        float advance = k == 0 ? -1f : Mathf.Abs(angle) / steps * Mathf.Deg2Rad * refRadius;
                        push(p.Position + normal * o, normal, Rotate(tIn, a), 0f, advance, refRadius);
                    }
                    break;
                }
                case SurfaceCornerKind.Inner:
                {
                    // Önde duvar varsa onun normali yürüyüşün tersi, arkada duvar varsa yürüyüşün kendisidir.
                    if (hasIn)
                    {
                        Vector2 miter = p.NormalIn + (hasOut ? p.NormalOut : -tIn);
                        push(p.Position + miter * o, miter, tIn, -1f, -1f, 0f);
                    }
                    if (hasOut)
                    {
                        Vector2 miter = (hasIn ? p.NormalIn : tOut) + p.NormalOut;
                        push(p.Position + miter * o, miter, tOut, 1f, -1f, 0f);
                    }
                    break;
                }
                default: // yüz ortası ya da açık uçtaki dış köşe: yüze dik düz uç
                {
                    Vector2 normal = hasOut ? p.NormalOut : p.NormalIn;
                    push(p.Position + normal * o, normal, hasOut ? tOut : tIn, 0f, -1f, 0f);
                    break;
                }
            }
        }

        private static Vector2 Rotate(Vector2 v, float degrees)
        {
            float rad = degrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(rad), sn = Mathf.Sin(rad);
            return new Vector2(v.x * c - v.y * sn, v.x * sn + v.y * c);
        }
    }
}
