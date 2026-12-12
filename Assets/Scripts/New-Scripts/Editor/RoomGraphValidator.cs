using System.Collections.Generic;
using System.Linq;
using New_Scripts.Death;
using New_Scripts.LevelChange;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace New_Scripts.Editor
{
    public struct RoomIssue
    {
        public int RoomId;
        public string Kind;
        public string Message;
        /// <summary>true: bilgi satırı (uyarı sayılmaz).</summary>
        public bool InfoOnly;
    }

    /// <summary>
    /// Oda bağlantı denetimi (docs/oda-gecis-plani.md §6). Saf kısım <see cref="Validate"/> EditMode'da test edilir;
    /// sahneye bağlı kontroller menüden çalışır.
    /// </summary>
    public static class RoomGraphValidator
    {
        public const string OverlapKind = "Çakışma";
        public const string NoNeighborsKind = "Komşusuz";
        public const string DuplicateIdKind = "AynıKimlik";
        public const string RotatedKind = "DöndürülmüşKutu";
        public const string TileOutsideKind = "KaroDışarıda";
        public const string NoCheckpointKind = "CheckpointYok";

        /// <summary>Bu kadar birimden derin çakışma uyarıdır (dikişlerdeki ~2 birim normaldir).</summary>
        public const float MaxOverlapDepth = 3f;

        /// <summary>Ground karoları sınırın bu kadar dışına uzanırsa uyarı (NewScene'de duvar kalınlığı en çok ~8,3 birim).</summary>
        public const float TileOutsideMargin = 10f;

        /// <param name="rotatedRoomIds">Döndürülmüş kutusu olan odalar (sahneden okunur).</param>
        /// <param name="expectedLoneRoomId">Bilerek komşusuz olan oda (ilk oda); uyarı verilmez.</param>
        public static List<RoomIssue> Validate(IReadOnlyList<RoomShape> rooms, IReadOnlyCollection<int> rotatedRoomIds = null,
            int expectedLoneRoomId = int.MinValue)
        {
            var issues = new List<RoomIssue>();

            foreach (var group in rooms.GroupBy(r => r.Id).Where(g => g.Count() > 1))
                issues.Add(new RoomIssue { RoomId = group.Key, Kind = DuplicateIdKind, Message = $"{group.Count()} oda aynı kimliği taşıyor." });

            if (rotatedRoomIds != null)
                foreach (int id in rotatedRoomIds)
                    issues.Add(new RoomIssue { RoomId = id, Kind = RotatedKind, Message = "Kutu döndürülmüş; yalnız eksene hizalı kutular desteklenir." });

            for (int i = 0; i < rooms.Count; i++)
            for (int j = i + 1; j < rooms.Count; j++)
            {
                float depth = OverlapDepth(rooms[i], rooms[j]);
                if (depth > MaxOverlapDepth)
                    issues.Add(new RoomIssue
                    {
                        RoomId = rooms[i].Id, Kind = OverlapKind,
                        Message = $"Oda {rooms[i].Id} ile oda {rooms[j].Id} {depth:0.0} birim iç içe (en fazla {MaxOverlapDepth})."
                    });
            }

            var neighbors = RoomGraph.BuildNeighbors(rooms);
            foreach (var room in rooms)
            {
                if (room.Id == expectedLoneRoomId) continue;
                if (neighbors.TryGetValue(room.Id, out var list) && list.Count == 0)
                    issues.Add(new RoomIssue { RoomId = room.Id, Kind = NoNeighborsKind, Message = "Hiçbir komşusu yok." });
            }
            return issues;
        }

        /// <summary>İki odanın alanları arasındaki en derin iç içe geçme (iki eksende çakışmanın küçüğü).</summary>
        public static float OverlapDepth(RoomShape a, RoomShape b)
        {
            float best = 0f;
            foreach (var ra in a.Areas)
            foreach (var rb in b.Areas)
            {
                float ox = Mathf.Min(ra.xMax, rb.xMax) - Mathf.Max(ra.xMin, rb.xMin);
                float oy = Mathf.Min(ra.yMax, rb.yMax) - Mathf.Max(ra.yMin, rb.yMin);
                if (ox > 0f && oy > 0f) best = Mathf.Max(best, Mathf.Min(ox, oy));
            }
            return best;
        }

        // ---- Sahneye bağlı kısım ----

        /// <summary>Sahnedeki tüm odaları denetler: saf kurallar + dışarıda kalan Ground karoları + checkpoint'siz odalar.</summary>
        public static List<RoomIssue> ValidateScene()
        {
            var rooms = Object.FindObjectsByType<Room>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var shapes = new List<RoomShape>();
            var rotated = new List<int>();
            foreach (var room in rooms)
            {
                RoomShape shape = room.Shape;
                if (shape.Areas.Count == 0) continue;
                shapes.Add(shape);
                foreach (var box in room.GetComponentsInChildren<BoxCollider2D>(true))
                    if (box.compositeOperation != Collider2D.CompositeOperation.None || box == room.RoomBounds)
                        if (Mathf.Abs(Mathf.DeltaAngle(box.transform.eulerAngles.z, 0f)) > 0.01f)
                            if (!rotated.Contains(room.RoomId)) rotated.Add(room.RoomId);
            }

            int firstId = shapes.Count > 0 ? shapes.Min(s => s.Id) : int.MinValue;
            var issues = Validate(shapes, rotated, firstId);

            int groundLayer = LayerMask.NameToLayer("Ground");
            foreach (var room in rooms)
            {
                RoomShape shape = room.Shape;
                if (shape.Areas.Count == 0) continue;

                int outside = 0;
                foreach (var map in room.GetComponentsInChildren<Tilemap>(true))
                {
                    if (map.gameObject.layer != groundLayer) continue;
                    foreach (var cell in map.cellBounds.allPositionsWithin)
                    {
                        if (!map.HasTile(cell)) continue;
                        Vector2 center = map.GetCellCenterWorld(cell);
                        if (DistanceOutside(shape, center) > TileOutsideMargin) outside++;
                    }
                }
                if (outside > 0)
                    issues.Add(new RoomIssue { RoomId = room.RoomId, Kind = TileOutsideKind, Message = $"{outside} Ground karosu oda sınırının {TileOutsideMargin} birimden fazla dışında." });

                if (room.GetComponentsInChildren<Checkpoint>(true).Length == 0)
                    issues.Add(new RoomIssue { RoomId = room.RoomId, Kind = NoCheckpointKind, Message = "Checkpoint yok (gizli oda için normal).", InfoOnly = true });
            }

            return issues;
        }

        private static float DistanceOutside(RoomShape shape, Vector2 p)
        {
            float best = float.MaxValue;
            foreach (var a in shape.Areas)
            {
                float dx = Mathf.Max(a.xMin - p.x, 0f, p.x - a.xMax);
                float dy = Mathf.Max(a.yMin - p.y, 0f, p.y - a.yMax);
                best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dy * dy));
            }
            return best;
        }

        [MenuItem("Rock The Game/Oda bağlantılarını denetle")]
        public static void RunMenu()
        {
            var issues = ValidateScene();
            RoomGraphGizmos.SetProblemRooms(issues.Where(i => !i.InfoOnly).Select(i => i.RoomId));

            int warnings = 0;
            foreach (var issue in issues.OrderBy(i => i.RoomId))
            {
                string line = $"[Oda {issue.RoomId}] {issue.Kind}: {issue.Message}";
                if (issue.InfoOnly) Debug.Log(line);
                else { Debug.LogWarning(line); warnings++; }
            }
            Debug.Log($"Oda denetimi bitti: {warnings} uyarı, {issues.Count - warnings} bilgi.");
            EditorUtility.DisplayDialog("Oda bağlantı denetimi",
                warnings == 0 ? "Uyarı yok." : $"{warnings} uyarı var; ayrıntı Console'da, sorunlu odalar sahnede kırmızı.", "Tamam");
        }
    }
}
