using System.Collections.Generic;
using UnityEngine;

namespace New_Scripts.Editor
{
    /// <summary>Yerçekimi bölgesinin dünya koordinatındaki kutusu. <see cref="Flippable"/>: bir node bölgeyi çevirebilir.</summary>
    public readonly struct GravityZoneBox
    {
        public readonly Rect Bounds;
        public readonly bool Up;
        public readonly bool Flippable;

        public GravityZoneBox(Rect bounds, bool up, bool flippable)
        {
            Bounds = bounds;
            Up = up;
            Flippable = flippable;
        }

        /// <summary>Bölgenin verilen durumdaki yönü: <paramref name="flipped"/> ise yazılanın tersi.</summary>
        public bool UpWhen(bool flipped) => flipped ? !Up : Up;
    }

    /// <summary>Zeminle ya da dünya-sabit tek yönlü platformla desteklenmeyen yakınsak sınır parçası.</summary>
    public readonly struct UnsupportedEdge
    {
        public readonly int ZoneIndex;
        /// <summary>Sınır, bölge çevrilmişken (node) oluşuyor.</summary>
        public readonly bool WhenFlipped;
        public readonly float XMin, XMax, Y;

        public UnsupportedEdge(int zoneIndex, bool whenFlipped, float xMin, float xMax, float y)
        {
            ZoneIndex = zoneIndex;
            WhenFlipped = whenFlipped;
            XMin = xMin;
            XMax = xMax;
            Y = y;
        }
    }

    /// <summary>
    /// "Yakınsak sınır" denetimi (docs/yercekimi-sinir-titreme-plani.md GT5): Up bölgesinin üst kenarının üstü Up değilse
    /// (Down bölgesi ya da bölgesiz) iki taraf da oyuncuyu kenara iter ve salınım sönmez. Kenar boyunca zemin ya da
    /// dünya-sabit tek yönlü platform yoksa uyarır. Saf geometri; sahneden toplama <see cref="RoomGraphValidator"/>'da.
    /// </summary>
    public static class GravityBoundaryAudit
    {
        /// <summary>Desteğin üst yüzü kenardan en çok bu kadar uzakta olabilir (platform kenarın biraz üstünde durur).</summary>
        public const float SupportTolerance = 0.5f;
        /// <summary>Bundan kısa desteksiz parça uyarı sayılmaz (oyuncu kutusu 1 birim).</summary>
        public const float MinGap = 0.5f;

        /// <param name="zones">Odadaki bölgeler.</param>
        /// <param name="supports">Zemin karoları/collider'ları ve dünya-sabit tek yönlü platformlar (dünya kutuları).</param>
        public static List<UnsupportedEdge> UnsupportedConvergentEdges(IReadOnlyList<GravityZoneBox> zones,
            IReadOnlyList<Rect> supports)
        {
            var result = new List<UnsupportedEdge>();
            for (int i = 0; i < zones.Count; i++)
            {
                // Node ile çevrilebilen bölgede iki durum da denetlenir.
                for (int flip = 0; flip < (zones[i].Flippable ? 2 : 1); flip++)
                {
                    bool flipped = flip == 1;
                    if (!zones[i].UpWhen(flipped)) continue;

                    Rect edge = zones[i].Bounds;
                    float y = edge.yMax;
                    var open = new List<Vector2> { new Vector2(edge.xMin, edge.xMax) };

                    // Üstü yine Up olan kısım yakınsak değildir. Çevrilebilen komşu yalnızca iki durumda da Up'sa sayılır
                    // (tek durum varsayılırsa gerçek bir sorun kaçabilir; fazla uyarı daha ucuz).
                    for (int j = 0; j < zones.Count; j++)
                    {
                        if (j == i || !CoversPoint(zones[j].Bounds, y)) continue;
                        bool alwaysUp = zones[j].Flippable
                            ? zones[j].UpWhen(false) && zones[j].UpWhen(true)
                            : zones[j].Up;
                        if (alwaysUp) open = Subtract(open, zones[j].Bounds.xMin, zones[j].Bounds.xMax);
                    }

                    foreach (Rect s in supports)
                        if (s.yMax >= y - SupportTolerance && s.yMax <= y + SupportTolerance)
                            open = Subtract(open, s.xMin, s.xMax);

                    foreach (Vector2 gap in open)
                        if (gap.y - gap.x > MinGap)
                            result.Add(new UnsupportedEdge(i, flipped, gap.x, gap.y, y));
                }
            }
            return result;
        }

        // y'nin hemen üstündeki nokta komşu bölgenin içinde mi (üst kenar komşunun içinden geçiyorsa).
        private static bool CoversPoint(Rect r, float y) => y >= r.yMin && y < r.yMax;

        private static List<Vector2> Subtract(List<Vector2> intervals, float from, float to)
        {
            var result = new List<Vector2>();
            foreach (Vector2 v in intervals)
            {
                if (to <= v.x || from >= v.y) { result.Add(v); continue; }
                if (from > v.x) result.Add(new Vector2(v.x, from));
                if (to < v.y) result.Add(new Vector2(to, v.y));
            }
            return result;
        }
    }
}
