using System;
using System.Collections.Generic;
using UnityEngine;

namespace New_Scripts.Death
{
    /// <summary>Dış hat köşesinin türü. Dolu taraf yürüyüş yönünün sağındadır.</summary>
    public enum SurfaceCornerKind
    {
        /// <summary>Köşe değil: yüzün ortası.</summary>
        None,
        /// <summary>Dış (dışbükey) köşe: karo burada döner, diken dışa yelpaze açar.</summary>
        Outer,
        /// <summary>İç (içbükey) köşe: iki yüz birleşir, önde duvar vardır.</summary>
        Inner
    }

    /// <summary>Açık bir yolun ucunun ne olduğu (plan §6.2 U3 bu ayrımı kullanır).</summary>
    public enum SurfaceEndKind
    {
        /// <summary>Yol kapalı tam döngü; uç yok.</summary>
        None,
        /// <summary>Yüzün ortasında biter (çıplak yüz sürer).</summary>
        Face,
        /// <summary>Dış köşede biter: ötesinde yüz yok, karo dönüyor.</summary>
        OuterCorner,
        /// <summary>Duvara dayanır: önündeki yüz dolu, yol iç köşede biter (incelme yok).</summary>
        Wall
    }

    /// <summary>
    /// Bir dış hat döngüsü: dolu taraf yürüyüş yönünün sağında. Adalar saat yönünde,
    /// delikler saat yönünün tersindedir. Köşeler tam sayı hücre köşeleridir, doğrusal kenarlar birleşiktir.
    /// </summary>
    public sealed class SurfaceLoop
    {
        public Vector2Int[] Corners;
        public SurfaceCornerKind[] CornerKinds;
        /// <summary>Köşe i'nin döngü başından uzaklığı; uzunluğu Corners.Length + 1 (son = Length).</summary>
        public float[] CornerS;
        public float Length;
        /// <summary>Delik (içteki boşluğun hattı); adaların dış hattı değil.</summary>
        public bool IsHole;

        public int EdgeCount => Corners.Length;

        /// <summary>Kenar e'nin yürüyüş yönü (birim, eksen hizalı).</summary>
        public Vector2 EdgeDirection(int e)
        {
            var a = Corners[e];
            var b = Corners[(e + 1) % Corners.Length];
            return new Vector2(Mathf.Sign(b.x - a.x) * (b.x != a.x ? 1f : 0f), Mathf.Sign(b.y - a.y) * (b.y != a.y ? 1f : 0f));
        }

        /// <summary>Kenar e'nin dışa normali = yürüyüş yönünün sol normali.</summary>
        public Vector2 EdgeNormal(int e)
        {
            var d = EdgeDirection(e);
            return new Vector2(-d.y, d.x);
        }
    }

    /// <summary>Dolu hücre kümesinin bütün dış hat döngüleri.</summary>
    public sealed class SurfaceOutline
    {
        public readonly HashSet<Vector2Int> Filled;
        public readonly List<SurfaceLoop> Loops = new List<SurfaceLoop>();

        public SurfaceOutline(HashSet<Vector2Int> filled) { Filled = filled; }

        public bool IsFilled(Vector2Int cell) => Filled.Contains(cell);
    }

    /// <summary>Bir döngü üzerinde 0.5 adımlı konum.</summary>
    public struct SurfacePoint
    {
        public int Loop;
        /// <summary>Döngü başından yürüyüş yönünde uzaklık, [0, Length).</summary>
        public float S;
        public Vector2 Position;
    }

    public struct SurfacePathPoint
    {
        public Vector2 Position;
        public SurfaceCornerKind Corner;
        /// <summary>Yol başından uzaklık.</summary>
        public float Distance;
        /// <summary>Bu noktaya gelen kenarın dışa normali; açık yolun ilk noktasında sıfır.</summary>
        public Vector2 NormalIn;
        /// <summary>Bu noktadan çıkan kenarın dışa normali; açık yolun son noktasında sıfır.</summary>
        public Vector2 NormalOut;
    }

    /// <summary>Başlangıç → bitiş arası sıralı noktalar: uçlar, aradaki bütün köşeler.</summary>
    public sealed class SurfacePath
    {
        public int Loop;
        /// <summary>true: döngünün yürüyüş yönünde (dolu sağda); false: ters yönde.</summary>
        public bool Forward;
        public bool Closed;
        public float Length;
        public List<SurfacePathPoint> Points = new List<SurfacePathPoint>();
    }

    /// <summary>
    /// Duvar şeklinin saf mantığı (plan docs/spikepath-zemin-uyumu-plani.md §6.2): dolu hücrelerden dış hat,
    /// 0.5 adımlı yapışma, iki nokta arası yol ve uç sınıflaması. Yerel uzay: hücre (x,y) = [x,x+1]×[y,y+1].
    /// Çapraz değen iki hücre ayrı döngü sayılır (yol dolu hücreye sarılır, köşeden köşeye atlamaz).
    /// </summary>
    public static class SpikeSurfaceMath
    {
        public const float SnapStep = 0.5f;

        // ---------------------------------------------------------------- dış hat

        public static SurfaceOutline BuildOutline(IEnumerable<Vector2Int> filledCells)
        {
            var filled = new HashSet<Vector2Int>(filledCells);
            var outline = new SurfaceOutline(filled);

            // Yönlü kenarlar, dolu taraf sağda: üst +x, alt -x, sağ -y, sol +y.
            var edges = new Dictionary<Vector2Int, List<Vector2Int>>();
            void Add(Vector2Int a, Vector2Int b)
            {
                if (!edges.TryGetValue(a, out var l)) edges[a] = l = new List<Vector2Int>(2);
                l.Add(b);
            }
            foreach (var c in filled)
            {
                int x = c.x, y = c.y;
                if (!filled.Contains(new Vector2Int(x, y + 1))) Add(new Vector2Int(x, y + 1), new Vector2Int(x + 1, y + 1));
                if (!filled.Contains(new Vector2Int(x, y - 1))) Add(new Vector2Int(x + 1, y), new Vector2Int(x, y));
                if (!filled.Contains(new Vector2Int(x + 1, y))) Add(new Vector2Int(x + 1, y + 1), new Vector2Int(x + 1, y));
                if (!filled.Contains(new Vector2Int(x - 1, y))) Add(new Vector2Int(x, y), new Vector2Int(x, y + 1));
            }

            // Tekrarlanabilir sıra için başlangıçları sırala.
            var starts = new List<Vector2Int>(edges.Keys);
            starts.Sort((a, b) => a.y != b.y ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));

            foreach (var start in starts)
            {
                while (edges[start].Count > 0)
                {
                    var verts = new List<Vector2Int> { start };
                    var cur = start;
                    var next = edges[cur][0];
                    edges[cur].RemoveAt(0);
                    while (true)
                    {
                        verts.Add(next);
                        var din = next - cur;
                        cur = next;
                        if (cur == start) break;
                        var outs = edges[cur];
                        if (outs.Count == 0) break; // kapalı küme için olmaz
                        int pick = 0;
                        if (outs.Count > 1)
                        {
                            // En sağdaki dönüş: aynı hücreye sarılı kal.
                            int best = int.MinValue;
                            for (int i = 0; i < outs.Count; i++)
                            {
                                var dout = outs[i] - cur;
                                int cross = din.x * dout.y - din.y * dout.x; // <0 sağa
                                int score = cross < 0 ? 2 : (cross == 0 ? 1 : 0);
                                if (score > best) { best = score; pick = i; }
                            }
                        }
                        next = outs[pick];
                        outs.RemoveAt(pick);
                    }
                    verts.RemoveAt(verts.Count - 1); // son = ilk
                    outline.Loops.Add(MakeLoop(verts));
                }
            }
            return outline;
        }

        static SurfaceLoop MakeLoop(List<Vector2Int> verts)
        {
            // Doğrusal kenarları birleştir (başlangıç noktası yüz ortasında olabilir).
            var corners = new List<Vector2Int>();
            var kinds = new List<SurfaceCornerKind>();
            int n = verts.Count;
            for (int i = 0; i < n; i++)
            {
                var prev = verts[(i + n - 1) % n];
                var cur = verts[i];
                var next = verts[(i + 1) % n];
                var a = cur - prev;
                var b = next - cur;
                int cross = a.x * b.y - a.y * b.x;
                if (cross == 0) continue;
                corners.Add(cur);
                kinds.Add(cross < 0 ? SurfaceCornerKind.Outer : SurfaceCornerKind.Inner);
            }

            var loop = new SurfaceLoop
            {
                Corners = corners.ToArray(),
                CornerKinds = kinds.ToArray(),
                CornerS = new float[corners.Count + 1]
            };
            float s = 0f;
            long area2 = 0;
            for (int i = 0; i < corners.Count; i++)
            {
                loop.CornerS[i] = s;
                var a = corners[i];
                var b = corners[(i + 1) % corners.Count];
                s += Mathf.Abs(b.x - a.x) + Mathf.Abs(b.y - a.y);
                area2 += (long)a.x * b.y - (long)b.x * a.y;
            }
            loop.CornerS[corners.Count] = s;
            loop.Length = s;
            loop.IsHole = area2 > 0; // saat yönünün tersi = delik
            return loop;
        }

        // ---------------------------------------------------------------- konum

        public static Vector2 PointAt(SurfaceLoop loop, float s)
        {
            s = Wrap(s, loop.Length);
            int e = EdgeStartingAt(loop, s);
            var a = (Vector2)loop.Corners[e];
            return a + loop.EdgeDirection(e) * (s - loop.CornerS[e]);
        }

        /// <summary>s'in tam üstünde bir köşe varsa onun türü; yoksa None.</summary>
        public static SurfaceCornerKind CornerKindAt(SurfaceLoop loop, float s)
        {
            s = Wrap(s, loop.Length);
            for (int i = 0; i < loop.Corners.Length; i++)
                if (loop.CornerS[i] == s) return loop.CornerKinds[i];
            return SurfaceCornerKind.None;
        }

        // ---------------------------------------------------------------- yapışma

        /// <summary>
        /// Noktayı en yakın döngüye yapıştırır: 0.5 birim adım (köşeler tam sayı olduğundan köşe de bir adımdır).
        /// <paramref name="cornerPull"/> &gt; 0 ise nokta bir köşeye bu uzaklıkta ya da daha yakınsa tam köşeye çekilir
        /// (tutamak sürüklemesi için). <paramref name="onlyLoop"/> ≥ 0 ise yalnız o döngüde aranır.
        /// Döngü yoksa false.
        /// </summary>
        public static bool TrySnap(SurfaceOutline outline, Vector2 p, out SurfacePoint result, float cornerPull = 0f, int onlyLoop = -1)
        {
            result = default;
            float bestD = float.MaxValue;
            int bestLoop = -1;
            float bestS = 0f;
            for (int li = 0; li < outline.Loops.Count; li++)
            {
                if (onlyLoop >= 0 && li != onlyLoop) continue;
                var loop = outline.Loops[li];
                for (int e = 0; e < loop.EdgeCount; e++)
                {
                    var a = (Vector2)loop.Corners[e];
                    var d = loop.EdgeDirection(e);
                    float len = loop.CornerS[e + 1] - loop.CornerS[e];
                    float t = Mathf.Clamp(Vector2.Dot(p - a, d), 0f, len);
                    float dist = (a + d * t - p).sqrMagnitude;
                    if (dist < bestD - 1e-7f)
                    {
                        bestD = dist; bestLoop = li; bestS = loop.CornerS[e] + t;
                    }
                }
            }
            if (bestLoop < 0) return false;

            var l = outline.Loops[bestLoop];
            float s = Mathf.Floor(bestS / SnapStep + 0.5f) * SnapStep;
            if (cornerPull > 0f)
            {
                float nearest = cornerPull * cornerPull;
                for (int i = 0; i < l.Corners.Length; i++)
                {
                    float d = (p - (Vector2)l.Corners[i]).sqrMagnitude;
                    if (d > nearest) continue;
                    nearest = d;
                    s = l.CornerS[i];
                }
            }
            s = Wrap(s, l.Length);
            result = new SurfacePoint { Loop = bestLoop, S = s, Position = PointAt(l, s) };
            return true;
        }

        // ---------------------------------------------------------------- çıplak yüz (uç yanındaki cep)

        /// <summary>Yolun bittiği yerden sonra çıplak kalan yüz bu uzunluktan kısaysa oyuncunun durabileceği bir cep olur.</summary>
        public const float PocketLimit = 1f;

        /// <summary>
        /// <paramref name="s"/> noktasından <paramref name="increasing"/> yönünde bir sonraki köşeye kalan uzaklık;
        /// nokta köşenin üstündeyse 0 (ötesinde aynı yüz yoktur).
        /// </summary>
        public static float DistanceToNextCorner(SurfaceLoop loop, float s, bool increasing)
        {
            s = Wrap(s, loop.Length);
            float best = float.MaxValue;
            for (int i = 0; i < loop.Corners.Length; i++)
            {
                float off = increasing ? Wrap(loop.CornerS[i] - s, loop.Length) : Wrap(s - loop.CornerS[i], loop.Length);
                if (off < 1e-4f || loop.Length - off < 1e-4f) return 0f;
                best = Mathf.Min(best, off);
            }
            return best;
        }

        /// <summary>true: 0 &lt; uzaklık &lt; <see cref="PocketLimit"/> (yarım karo gibi dar bir çıplak yüz).</summary>
        public static bool IsPocket(float bareLength) => bareLength > 1e-4f && bareLength < PocketLimit - 1e-4f;

        // ---------------------------------------------------------------- yeniden oturma

        /// <summary>
        /// Kayıtlı başlangıç/bitiş noktalarını (hücre uzayı) güncel dış hatta yeniden yapıştırır. Başarısızlık nedeni
        /// <paramref name="error"/> içinde: döngü yok, nokta dış hattan <paramref name="maxDistance"/>'dan uzak (karo silinmiş
        /// olabilir) ya da iki uç farklı döngüde. Kapalı yolda yalnız başlangıç kullanılır.
        /// </summary>
        public static bool TryResit(SurfaceOutline outline, Vector2 start, Vector2 end, bool closed, float maxDistance,
            out SurfacePoint from, out SurfacePoint to, out string error)
        {
            to = default;
            error = null;
            if (!TrySnap(outline, start, out from))
            {
                error = "Karo haritasında dış hat yok (boş).";
                return false;
            }
            if (Vector2.Distance(from.Position, start) > maxDistance)
            {
                error = $"Başlangıç dış hattan {Vector2.Distance(from.Position, start):0.##} birim uzakta; karo değişmiş olabilir.";
                return false;
            }
            if (closed) return true;

            if (!TrySnap(outline, end, out to))
            {
                error = "Karo haritasında dış hat yok (boş).";
                return false;
            }
            if (Vector2.Distance(to.Position, end) > maxDistance)
            {
                error = $"Bitiş dış hattan {Vector2.Distance(to.Position, end):0.##} birim uzakta; karo değişmiş olabilir.";
                return false;
            }
            if (to.Loop != from.Loop)
            {
                // Bitişi başlangıcın döngüsüne en yakın noktaya al; çok uzaksa yapışamaz.
                if (!TrySnap(outline, end, out to, 0f, from.Loop) || Vector2.Distance(to.Position, end) > maxDistance)
                {
                    error = "Başlangıç ve bitiş artık aynı dış hatta değil.";
                    return false;
                }
            }
            return true;
        }

        // ---------------------------------------------------------------- yol

        /// <summary>
        /// İki nokta arası yol, seçilen yönde (forward: dolu sağda). Aradaki bütün köşeler dahil.
        /// from == to ise tek noktalı, uzunluğu 0 olan yol döner (tam tur için TraceClosed).
        /// </summary>
        public static SurfacePath Trace(SurfaceOutline outline, SurfacePoint from, SurfacePoint to, bool forward)
        {
            if (from.Loop != to.Loop)
                throw new ArgumentException("Başlangıç ve bitiş aynı döngüde olmalı.");
            var loop = outline.Loops[from.Loop];
            float d = forward ? Wrap(to.S - from.S, loop.Length) : Wrap(from.S - to.S, loop.Length);
            return BuildPath(loop, from.Loop, from.S, d, forward, false);
        }

        /// <summary>Başlangıçtan çıkıp aynı noktaya dönen kapalı tam tur.</summary>
        public static SurfacePath TraceClosed(SurfaceOutline outline, SurfacePoint start, bool forward)
        {
            var loop = outline.Loops[start.Loop];
            return BuildPath(loop, start.Loop, start.S, loop.Length, forward, true);
        }

        static SurfacePath BuildPath(SurfaceLoop loop, int loopIndex, float sa, float d, bool forward, bool closed)
        {
            var path = new SurfacePath { Loop = loopIndex, Forward = forward, Closed = closed, Length = d };

            // Aradaki köşeler (başlangıçtan uzaklığa göre).
            var mids = new List<float>();
            for (int i = 0; i < loop.Corners.Length; i++)
            {
                float off = forward ? Wrap(loop.CornerS[i] - sa, loop.Length) : Wrap(sa - loop.CornerS[i], loop.Length);
                if (off > 0f && off < d) mids.Add(off);
            }
            mids.Sort();

            var offsets = new List<float> { 0f };
            offsets.AddRange(mids);
            if (d > 0f) offsets.Add(d);

            for (int i = 0; i < offsets.Count; i++)
            {
                float off = offsets[i];
                float s = Wrap(forward ? sa + off : sa - off, loop.Length);
                int eStart = EdgeStartingAt(loop, s);
                int eEnd = EdgeEndingAt(loop, s);
                int eIn = forward ? eEnd : eStart;
                int eOut = forward ? eStart : eEnd;
                bool first = i == 0, last = i == offsets.Count - 1 && d > 0f;
                path.Points.Add(new SurfacePathPoint
                {
                    Position = PointAt(loop, s),
                    Corner = CornerKindAt(loop, s),
                    Distance = off,
                    NormalIn = !closed && first ? Vector2.zero : loop.EdgeNormal(eIn),
                    NormalOut = !closed && last ? Vector2.zero : loop.EdgeNormal(eOut)
                });
            }
            return path;
        }

        // ---------------------------------------------------------------- uç sınıflaması

        /// <summary>
        /// Yolun ucu: dış köşede mi (ötesinde yüz yok), duvara mı dayanıyor (iç köşe, önü dolu), yoksa yüz ortasında mı.
        /// atEnd=false: başlangıç ucu.
        /// </summary>
        public static SurfaceEndKind ClassifyEnd(SurfacePath path, bool atEnd)
        {
            if (path.Closed || path.Points.Count == 0) return SurfaceEndKind.None;
            var p = atEnd ? path.Points[path.Points.Count - 1] : path.Points[0];
            switch (p.Corner)
            {
                case SurfaceCornerKind.Outer: return SurfaceEndKind.OuterCorner;
                case SurfaceCornerKind.Inner: return SurfaceEndKind.Wall;
                default: return SurfaceEndKind.Face;
            }
        }

        // ---------------------------------------------------------------- yardımcılar

        static float Wrap(float s, float len)
        {
            s %= len;
            if (s < 0f) s += len;
            return s;
        }

        /// <summary>cs[e] ≤ s &lt; cs[e+1] olan kenar (s [0,len) içinde).</summary>
        static int EdgeStartingAt(SurfaceLoop loop, float s)
        {
            for (int e = loop.EdgeCount - 1; e >= 0; e--)
                if (loop.CornerS[e] <= s) return e;
            return 0;
        }

        /// <summary>cs[e] &lt; s ≤ cs[e+1] olan kenar (s == 0 → son kenar).</summary>
        static int EdgeEndingAt(SurfaceLoop loop, float s)
        {
            if (s <= 0f) return loop.EdgeCount - 1;
            for (int e = 0; e < loop.EdgeCount; e++)
                if (s <= loop.CornerS[e + 1]) return e;
            return loop.EdgeCount - 1;
        }
    }
}
