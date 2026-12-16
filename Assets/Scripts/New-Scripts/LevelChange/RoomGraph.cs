using System;
using System.Collections.Generic;
using UnityEngine;

namespace New_Scripts.LevelChange
{
    /// <summary>Bir odanın sınırı: kimlik + eksene hizalı dikdörtgenler (ek alanlar dahil).</summary>
    public readonly struct RoomShape
    {
        public readonly int Id;
        public readonly IReadOnlyList<Rect> Areas;

        public RoomShape(int id, IReadOnlyList<Rect> areas)
        {
            Id = id;
            Areas = areas;
        }
    }

    public enum ExitMarkerMode { Wall, NoTransition, ToRoom }

    /// <summary>Oda komşuluğu, hedef seçimi ve çıkış yönü: MonoBehaviour'dan bağımsız saf mantık.</summary>
    public static class RoomGraph
    {
        /// <summary>Bu kadar boşluk bitişik sayılır.</summary>
        public const float AdjacencyTolerance = 0.5f;

        public static bool Contains(RoomShape room, Vector2 p)
        {
            if (room.Areas == null) return false;
            for (int i = 0; i < room.Areas.Count; i++)
                if (room.Areas[i].Contains(p)) return true;
            return false;
        }

        /// <summary>
        /// Noktayı içeren odanın kimliği; yoksa null. Dikişte (iki oda) liste sırasından bağımsız olarak
        /// en küçük kimlik (editör araçlarının "nokta hangi odada" kuralı, docs/systems/level-tools.md).
        /// </summary>
        public static int? FindContaining(IReadOnlyList<RoomShape> rooms, Vector2 p)
        {
            int? best = null;
            for (int i = 0; i < rooms.Count; i++)
                if (Contains(rooms[i], p) && (best == null || rooms[i].Id < best)) best = rooms[i].Id;
            return best;
        }

        /// <summary>İçerdiği alanların kenarına en büyük uzaklık; dışındaysa 0.</summary>
        public static float Depth(RoomShape room, Vector2 p)
        {
            float best = 0f;
            if (room.Areas == null) return best;
            for (int i = 0; i < room.Areas.Count; i++)
            {
                var r = room.Areas[i];
                if (!r.Contains(p)) continue;
                float d = Mathf.Min(Mathf.Min(p.x - r.xMin, r.xMax - p.x), Mathf.Min(p.y - r.yMin, r.yMax - p.y));
                if (d > best) best = d;
            }
            return best;
        }

        // Eksen başına boşluk: negatifse o eksende çakışıyor.
        private static void Gaps(Rect a, Rect b, out float dx, out float dy)
        {
            dx = Mathf.Max(a.xMin - b.xMax, b.xMin - a.xMax);
            dy = Mathf.Max(a.yMin - b.yMax, b.yMin - a.yMax);
        }

        private static bool AreAdjacent(Rect a, Rect b)
        {
            Gaps(a, b, out float dx, out float dy);
            // Yalnız köşe değen çiftler komşu değil: en az bir eksende gerçek çakışma gerekir.
            return dx <= AdjacencyTolerance && dy <= AdjacencyTolerance && (dx < 0f || dy < 0f);
        }

        public static Dictionary<int, List<int>> BuildNeighbors(IReadOnlyList<RoomShape> rooms)
        {
            var result = new Dictionary<int, List<int>>();
            for (int i = 0; i < rooms.Count; i++)
                if (!result.ContainsKey(rooms[i].Id)) result[rooms[i].Id] = new List<int>();

            for (int i = 0; i < rooms.Count; i++)
            for (int j = i + 1; j < rooms.Count; j++)
            {
                if (rooms[i].Id == rooms[j].Id || !ShapesAdjacent(rooms[i], rooms[j])) continue;
                AddUnique(result[rooms[i].Id], rooms[j].Id);
                AddUnique(result[rooms[j].Id], rooms[i].Id);
            }
            return result;
        }

        private static void AddUnique(List<int> list, int id)
        {
            if (!list.Contains(id)) list.Add(id);
        }

        private static bool ShapesAdjacent(RoomShape a, RoomShape b)
        {
            if (a.Areas == null || b.Areas == null) return false;
            for (int i = 0; i < a.Areas.Count; i++)
            for (int j = 0; j < b.Areas.Count; j++)
                if (AreAdjacent(a.Areas[i], b.Areas[j])) return true;
            return false;
        }

        /// <summary>İki komşu odanın ortak kenarı (en uzun parça). from → to artan eksen yönünde.</summary>
        public static bool TryGetSharedEdge(RoomShape a, RoomShape b, out Vector2 from, out Vector2 to, out TransitionDirection dirFromA)
        {
            from = to = Vector2.zero;
            dirFromA = TransitionDirection.Right;
            if (a.Areas == null || b.Areas == null) return false;

            float bestLen = 0f;
            bool found = false;
            for (int i = 0; i < a.Areas.Count; i++)
            for (int j = 0; j < b.Areas.Count; j++)
            {
                Rect ra = a.Areas[i], rb = b.Areas[j];
                Gaps(ra, rb, out float dx, out float dy);
                float overlapY = Mathf.Min(ra.yMax, rb.yMax) - Mathf.Max(ra.yMin, rb.yMin);
                float overlapX = Mathf.Min(ra.xMax, rb.xMax) - Mathf.Max(ra.xMin, rb.xMin);

                bool vertical = overlapY > 0f && dx <= AdjacencyTolerance;
                bool horizontal = overlapX > 0f && dy <= AdjacencyTolerance;
                if (!vertical && !horizontal) continue;

                // İkisi de olursa (çakışma) daha uzun kenar kazanır.
                bool useVertical = vertical && (!horizontal || overlapY >= overlapX);
                float len = useVertical ? overlapY : overlapX;
                if (found && len <= bestLen) continue;

                found = true;
                bestLen = len;
                if (useVertical)
                {
                    bool right = rb.center.x >= ra.center.x;
                    float x = right ? ra.xMax : ra.xMin;
                    from = new Vector2(x, Mathf.Max(ra.yMin, rb.yMin));
                    to = new Vector2(x, Mathf.Min(ra.yMax, rb.yMax));
                    dirFromA = right ? TransitionDirection.Right : TransitionDirection.Left;
                }
                else
                {
                    bool up = rb.center.y >= ra.center.y;
                    float y = up ? ra.yMax : ra.yMin;
                    from = new Vector2(Mathf.Max(ra.xMin, rb.xMin), y);
                    to = new Vector2(Mathf.Min(ra.xMax, rb.xMax), y);
                    dirFromA = up ? TransitionDirection.Up : TransitionDirection.Down;
                }
            }
            return found;
        }

        /// <summary>
        /// p güncel odanın dışındaysa geçilecek odanın Id'si; geçiş yoksa -1.
        /// Nokta güncel odanın içindeyken hiçbir aday aranmaz (dikişte titreme olmaz).
        /// </summary>
        public static int PickTarget(int currentId, Vector2 p, IReadOnlyList<RoomShape> rooms,
            ExitMarkerMode? marker = null, int markerTargetId = -1)
        {
            for (int i = 0; i < rooms.Count; i++)
                if (rooms[i].Id == currentId && Contains(rooms[i], p)) return -1;

            if (marker.HasValue)
            {
                if (marker.Value == ExitMarkerMode.ToRoom) return markerTargetId;
                return -1; // Wall ve NoTransition
            }

            int best = -1;
            float bestDepth = -1f;
            for (int i = 0; i < rooms.Count; i++)
            {
                if (rooms[i].Id == currentId || !Contains(rooms[i], p)) continue;
                float d = Depth(rooms[i], p);
                if (d > bestDepth)
                {
                    bestDepth = d;
                    best = rooms[i].Id;
                }
            }
            return best;
        }

        /// <summary>Oyuncunun güncel odanın hangi kenarından çıktığı. Eşitlikte hızın büyük ekseni.</summary>
        public static TransitionDirection ExitDirection(RoomShape current, Vector2 p, Vector2 velocity)
        {
            float bestSq = float.MaxValue;
            float ox = 0f, oy = 0f;
            if (current.Areas != null)
            {
                for (int i = 0; i < current.Areas.Count; i++)
                {
                    var r = current.Areas[i];
                    float dx = p.x < r.xMin ? p.x - r.xMin : (p.x > r.xMax ? p.x - r.xMax : 0f);
                    float dy = p.y < r.yMin ? p.y - r.yMin : (p.y > r.yMax ? p.y - r.yMax : 0f);
                    float sq = dx * dx + dy * dy;
                    if (sq < bestSq)
                    {
                        bestSq = sq;
                        ox = dx;
                        oy = dy;
                    }
                }
            }

            float ax = Mathf.Abs(ox), ay = Mathf.Abs(oy);
            bool horizontal;
            if (Mathf.Abs(ax - ay) < 0.01f)
            {
                if (Mathf.Abs(velocity.x) == Mathf.Abs(velocity.y)) horizontal = true;
                else horizontal = Mathf.Abs(velocity.x) > Mathf.Abs(velocity.y);
                if (horizontal) return (ox != 0f ? ox : velocity.x) >= 0f ? TransitionDirection.Right : TransitionDirection.Left;
                return (oy != 0f ? oy : velocity.y) >= 0f ? TransitionDirection.Up : TransitionDirection.Down;
            }

            horizontal = ax > ay;
            if (horizontal) return ox >= 0f ? TransitionDirection.Right : TransitionDirection.Left;
            return oy >= 0f ? TransitionDirection.Up : TransitionDirection.Down;
        }

        /// <summary>
        /// Kenar boyunca 0,25 birimde bir örnekler; kapalı olmayan en uzun parçanın ortasını verir
        /// (kenarın ortası duvarın içine düşebilir). Hepsi kapalıysa false.
        /// </summary>
        public static bool TryGetOpening(Vector2 from, Vector2 to, Func<Vector2, bool> isBlocked, out Vector2 mid)
        {
            const float step = 0.25f;
            mid = default;
            float length = Vector2.Distance(from, to);
            int count = Mathf.Max(1, Mathf.CeilToInt(length / step));

            int bestStart = -1, bestLen = 0, runStart = -1;
            for (int i = 0; i <= count; i++)
            {
                Vector2 p = Vector2.Lerp(from, to, (float)i / count);
                if (!isBlocked(p))
                {
                    if (runStart < 0) runStart = i;
                    int len = i - runStart + 1;
                    if (len > bestLen) { bestLen = len; bestStart = runStart; }
                }
                else runStart = -1;
            }
            if (bestStart < 0) return false;

            float t = (bestStart + (bestLen - 1) * 0.5f) / count;
            mid = Vector2.Lerp(from, to, t);
            return true;
        }

        /// <summary>
        /// Yan oda için elle verilen "önceki oda": verilmişse bu odadan küçük diğer komşular elenir, o oda eklenir.
        /// 0 ya da altı = otomatik (liste aynen döner).
        /// </summary>
        public static List<int> ApplyPreviousRoom(int roomId, IEnumerable<int> neighborIds, int previousRoomId)
        {
            var list = new List<int>(neighborIds);
            if (previousRoomId <= 0) return list;
            list.RemoveAll(id => id < roomId && id != previousRoomId);
            if (!list.Contains(previousRoomId)) list.Add(previousRoomId);
            return list;
        }

        /// <summary>
        /// Oda alanları ve dikiş köprüleri. Her alan kenarından içeri söndürülerek çizilir (halo kırpma); iki alanın
        /// değdiği yerde çizgi kalmasın diye ortak kenarın üstüne <paramref name="bridgeHalf"/> yarı kalınlıkta köprü eklenir.
        /// </summary>
        public static List<Rect> ClipRects(IReadOnlyList<Rect> areas, float bridgeHalf)
        {
            var rects = new List<Rect>(areas);
            const float touch = 0.01f;
            for (int i = 0; i < areas.Count; i++)
            for (int j = 0; j < areas.Count; j++)
            {
                if (i == j) continue;
                Rect a = areas[i], b = areas[j];
                float xMin = Mathf.Max(a.xMin, b.xMin), xMax = Mathf.Min(a.xMax, b.xMax);
                float yMin = Mathf.Max(a.yMin, b.yMin), yMax = Mathf.Min(a.yMax, b.yMax);
                // a solda/altta, b onun kenarından başlıyor ya da içine giriyor.
                if (yMax - yMin > 0f && a.xMin < b.xMin && a.xMax < b.xMax && b.xMin - a.xMax <= touch)
                    rects.Add(Rect.MinMaxRect(b.xMin - bridgeHalf, yMin, a.xMax + bridgeHalf, yMax));
                if (xMax - xMin > 0f && a.yMin < b.yMin && a.yMax < b.yMax && b.yMin - a.yMax <= touch)
                    rects.Add(Rect.MinMaxRect(xMin, b.yMin - bridgeHalf, xMax, a.yMax + bridgeHalf));
            }
            return rects;
        }

        /// <summary><paramref name="view"/> tamamen alanların birleşimi içinde mi.</summary>
        public static bool Covers(IReadOnlyList<Rect> areas, Rect view) => Covers(areas, view, 0);

        private static bool Covers(IReadOnlyList<Rect> areas, Rect view, int from)
        {
            const float slack = 0.001f;
            if (view.width <= slack || view.height <= slack) return true;

            // İlk kesişen alanı çıkar, kalan (en çok dört) parçayı sonraki alanlarla dene.
            for (int i = from; i < areas.Count; i++)
            {
                Rect a = areas[i];
                if (!a.Overlaps(view)) continue;
                float xMin = Mathf.Max(a.xMin, view.xMin), xMax = Mathf.Min(a.xMax, view.xMax);
                return Covers(areas, Rect.MinMaxRect(view.xMin, view.yMin, xMin, view.yMax), i + 1)
                    && Covers(areas, Rect.MinMaxRect(xMax, view.yMin, view.xMax, view.yMax), i + 1)
                    && Covers(areas, Rect.MinMaxRect(xMin, view.yMin, xMax, Mathf.Max(a.yMin, view.yMin)), i + 1)
                    && Covers(areas, Rect.MinMaxRect(xMin, Mathf.Min(a.yMax, view.yMax), xMax, view.yMax), i + 1);
            }
            return false;
        }

        /// <summary>Yeni oda ile komşusu bu kadar iç içe durur (mevcut sahnelerdeki dikiş).</summary>
        public const float NewRoomSeam = 1f;

        /// <summary>
        /// Komşunun verilen yanına yapışık yeni oda dikdörtgeni. Komşunun o yöne en çok uzanan alanı esas alınır
        /// (L biçimli odada da bitişiklik garanti). Yan odalar alttan hizalanır (zeminler aynı yükseklikte),
        /// üst/alt odalar ortalanır. Komşunun alanı yoksa false.
        /// </summary>
        public static bool TryPlaceBeside(RoomShape neighbor, TransitionDirection side, Vector2 size, out Rect rect)
        {
            rect = default;
            if (neighbor.Areas == null || neighbor.Areas.Count == 0) return false;

            bool sideways = side == TransitionDirection.Left || side == TransitionDirection.Right;
            Rect anchor = neighbor.Areas[0];
            float best = Reach(anchor, side);
            for (int i = 1; i < neighbor.Areas.Count; i++)
            {
                Rect a = neighbor.Areas[i];
                float reach = Reach(a, side);
                // Eşitlikte yanlarda en alttaki, üst/altta en geniş alan.
                bool tie = Mathf.Approximately(reach, best) && (sideways ? a.yMin < anchor.yMin : a.width > anchor.width);
                if (!tie && (reach < best || Mathf.Approximately(reach, best))) continue;
                anchor = a;
                best = reach;
            }

            Vector2 min;
            switch (side)
            {
                case TransitionDirection.Right: min = new Vector2(anchor.xMax - NewRoomSeam, anchor.yMin); break;
                case TransitionDirection.Left: min = new Vector2(anchor.xMin + NewRoomSeam - size.x, anchor.yMin); break;
                case TransitionDirection.Up: min = new Vector2(anchor.center.x - size.x * 0.5f, anchor.yMax - NewRoomSeam); break;
                default: min = new Vector2(anchor.center.x - size.x * 0.5f, anchor.yMin + NewRoomSeam - size.y); break;
            }
            rect = new Rect(min, size);
            return true;
        }

        private static float Reach(Rect r, TransitionDirection side)
        {
            switch (side)
            {
                case TransitionDirection.Right: return r.xMax;
                case TransitionDirection.Left: return -r.xMin;
                case TransitionDirection.Up: return r.yMax;
                default: return -r.yMin;
            }
        }

        /// <summary>
        /// <paramref name="after"/> kimliğinden sonraki ilk boş kimlik (ana yol = kimlik − 1: komşunun kimliği verilir).
        /// </summary>
        public static int NextFreeId(IEnumerable<int> usedIds, int after = 0)
        {
            var used = new HashSet<int>(usedIds);
            int id = Mathf.Max(after, 0) + 1;
            while (used.Contains(id)) id++;
            return id;
        }

        /// <summary>
        /// Bir oda için önerilen kimlik: en büyük komşu kimliğinden sonraki ilk boş olan (ana yol = kimlik − 1).
        /// Komşusu yoksa en küçük boş kimlik. <paramref name="others"/> odanın kendisini içermez.
        /// </summary>
        public static int SuggestId(RoomShape self, IReadOnlyList<RoomShape> others)
        {
            var used = new List<int>(others.Count);
            int after = 0;
            foreach (var other in others)
            {
                used.Add(other.Id);
                if (other.Id > after && ShapesAdjacent(self, other)) after = other.Id;
            }
            return NextFreeId(used, after);
        }

        /// <summary>Girişe en yakın noktanın indeksi; liste boşsa -1.</summary>
        public static int NearestIndex(Vector2 entry, IReadOnlyList<Vector2> points)
        {
            int best = -1;
            float bestSq = float.MaxValue;
            for (int i = 0; points != null && i < points.Count; i++)
            {
                float sq = (points[i] - entry).sqrMagnitude;
                if (sq < bestSq)
                {
                    bestSq = sq;
                    best = i;
                }
            }
            return best;
        }
    }
}
