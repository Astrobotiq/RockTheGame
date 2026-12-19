using System.Collections.Generic;
using System.Linq;
using New_Scripts.Collectible;
using New_Scripts.Death;
using New_Scripts.Gravity;
using New_Scripts.LevelChange;
using New_Scripts.Platform;
using New_Scripts.Player.Nodes.Rotation;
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
        /// <summary>İki odayı ilgilendiren satırda (çakışma) öteki oda.</summary>
        public int? OtherRoomId;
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
        public const string InvalidIdKind = "GeçersizKimlik";
        public const string BrokenMainPathKind = "AnaYolKopuk";
        public const string UnboundKeyKind = "AnahtarBağsız";
        public const string BrokenEventKind = "OlayKopuk";
        public const string OutsideDynamicKind = "DinamikDışı";
        public const string HazardCheckpointKind = "CheckpointTehlikede";
        public const string NodeOutsideKind = "NodeDışarıda";
        public const string ConvergentGravityKind = "YakınsakYerçekimi";
        public const string SpikePocketKind = "DikenCebi";
        public const string GhostScreenKind = "HayaletEkranı";

        /// <summary>Bu kadar birimden derin çakışma uyarıdır (dikişlerdeki ~2 birim normaldir).</summary>
        public const float MaxOverlapDepth = 3f;

        /// <summary>Ground karoları sınırın bu kadar dışına uzanırsa uyarı (NewScene'de duvar kalınlığı en çok ~8,3 birim).</summary>
        public const float TileOutsideMargin = 10f;

        /// <param name="rotatedRoomIds">Döndürülmüş kutusu olan odalar (sahneden okunur).</param>
        /// <param name="expectedLoneRoomId">Bilerek komşusuz olan oda (ilk oda); uyarı verilmez.</param>
        /// <param name="roomsWithPreviousId">previousRoomId elle verilmiş odalar (ana yol kontrolünden muaf).</param>
        public static List<RoomIssue> Validate(IReadOnlyList<RoomShape> rooms, IReadOnlyCollection<int> rotatedRoomIds = null,
            int expectedLoneRoomId = int.MinValue, IReadOnlyCollection<int> roomsWithPreviousId = null)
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
                        RoomId = rooms[i].Id, OtherRoomId = rooms[j].Id, Kind = OverlapKind,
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

            // Kimlik yarış sıralamasının temeli: 1'den başlar, ana yol = kimlik − 1.
            int firstMainId = rooms.Where(r => r.Id > 0).Select(r => r.Id).DefaultIfEmpty(0).Min();
            foreach (var room in rooms)
            {
                if (room.Id <= 0)
                {
                    issues.Add(new RoomIssue { RoomId = room.Id, Kind = InvalidIdKind, Message = "Kimlik 0 ya da altı; inspector'da \"Sıradaki boş kimlik\"." });
                    continue;
                }
                if (room.Id == firstMainId || room.Id == expectedLoneRoomId) continue;
                if (roomsWithPreviousId != null && roomsWithPreviousId.Contains(room.Id)) continue;
                if (!neighbors[room.Id].Contains(room.Id - 1))
                    issues.Add(new RoomIssue
                    {
                        RoomId = room.Id, Kind = BrokenMainPathKind, InfoOnly = true,
                        Message = $"Oda {room.Id - 1} komşu değil ve previousRoomId boş (yan oda ise normal)."
                    });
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

        /// <summary>
        /// Sahnedeki tüm odaları denetler: saf kurallar + dışarıda kalan Ground karoları + checkpoint'siz odalar +
        /// oda içeriği kuralları (<see cref="RoomAuditRules"/>). Sahneyi değiştirmez.
        /// </summary>
        public static List<RoomIssue> ValidateScene()
        {
            var rooms = Object.FindObjectsByType<Room>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var shapes = new List<RoomShape>();
            var rotated = new List<int>();
            var withPrevious = new HashSet<int>();
            foreach (var room in rooms)
            {
                RoomShape shape = room.Shape;
                if (shape.Areas.Count == 0) continue;
                shapes.Add(shape);
                if (room.PreviousRoomId > 0) withPrevious.Add(room.RoomId);
                foreach (var box in room.GetComponentsInChildren<BoxCollider2D>(true))
                    if (box.compositeOperation != Collider2D.CompositeOperation.None || box == room.RoomBounds)
                        if (Mathf.Abs(Mathf.DeltaAngle(box.transform.eulerAngles.z, 0f)) > 0.01f)
                            if (!rotated.Contains(room.RoomId)) rotated.Add(room.RoomId);
            }

            int firstId = shapes.Count > 0 ? shapes.Min(s => s.Id) : int.MinValue;
            var issues = Validate(shapes, rotated, firstId, withPrevious);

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

            AddContentIssues(issues, rooms, shapes);
            return issues;
        }

        private static void AddContentIssues(List<RoomIssue> issues, Room[] rooms, List<RoomShape> shapes)
        {
            void Warn(int roomId, string kind, string message) =>
                issues.Add(new RoomIssue { RoomId = roomId, Kind = kind, Message = message });

            // Hiyerarşide odanın altında değilse konumdan; hiçbir odada değilse 0.
            int RoomOf(Component c)
            {
                var room = c.GetComponentInParent<Room>(true);
                return room != null ? room.RoomId : RoomGraph.FindContaining(shapes, c.transform.position) ?? 0;
            }

            foreach (var manager in All<RoomKeyManager>())
            {
                string problem = RoomAuditRules.KeyBindingProblem(manager.Keys.Count,
                    manager.Keys.Count(k => k == null), manager.Door != null);
                if (problem != null) Warn(RoomOf(manager), UnboundKeyKind, $"{manager.name}: {problem}.");
            }

            var hazards = new List<HazardArea>();
            foreach (var zone in All<DeathZone>())
            foreach (var collider in zone.GetComponents<Collider2D>())
                RoomAuditRules.AddHazardAreas(collider, hazards);
            // DeathZone'u unutulmuş diken tilemap'i de tehlike sayılır.
            int deathLayer = LayerMask.NameToLayer("Death");
            foreach (var tiles in All<TilemapCollider2D>())
            {
                if (tiles.gameObject.layer != deathLayer || tiles.GetComponent<DeathZone>() != null) continue;
                foreach (var collider in tiles.GetComponents<Collider2D>())
                    RoomAuditRules.AddHazardAreas(collider, hazards);
            }

            foreach (var checkpoint in All<Checkpoint>())
                if (RoomAuditRules.InHazard(checkpoint.transform.position, hazards))
                    Warn(RoomOf(checkpoint), HazardCheckpointKind, $"{checkpoint.name} bir tehlikenin içinde.");

            AddGravityBoundaryIssues(issues, shapes);
            AddSpikePocketIssues(issues, RoomOf);

            foreach (var screen in All<New_Scripts.GhostScreens.GhostScreen>())
            foreach (string warning in GhostScreenAudit.Check(screen))
                Warn(RoomOf(screen), GhostScreenKind, $"{screen.name}: {warning}");

            var detector = NodeRangeGizmos.FindDetector();
            int nodeMask = detector != null ? detector.NodeLayers.value : 0;

            foreach (var room in rooms)
            {
                foreach (string broken in RoomAuditRules.BrokenCalls(room, nameof(Room.OnRoomEntered)))
                    Warn(room.RoomId, BrokenEventKind, $"OnRoomEntered: {broken}.");

                var content = room.DynamicContent;
                var movers = room.GetComponentsInChildren<MovementStrategy>(true)
                    .Select(m => m.gameObject).Distinct()
                    .Select(go => (go.name, content != null && go.transform.IsChildOf(content.transform)))
                    .ToList();
                var outside = RoomAuditRules.OutsideDynamicContent(content != null, movers);
                if (outside.Count > 0)
                    Warn(room.RoomId, OutsideDynamicKind,
                        $"{outside.Count} hareketli obje DynamicContent dışında: {string.Join(", ", outside)}.");

                RoomShape shape = room.Shape;
                if (shape.Areas.Count == 0) continue;
                var nodes = room.GetComponentsInChildren<Collider2D>(true)
                    .Where(c => (nodeMask & (1 << c.gameObject.layer)) != 0 && c.enabled && IsSwitchedOn(c.transform, room))
                    .Select(c => c.transform).Distinct()
                    .Select(t => (t.name, (Vector2)t.position))
                    .ToList();
                var lost = RoomAuditRules.NodesOutside(shape, nodes);
                if (lost.Count > 0)
                    Warn(room.RoomId, NodeOutsideKind, $"{lost.Count} node oda sınırının dışında: {string.Join(", ", lost)}.");
            }
        }

        // Diken ucu yanında küçük güvenli alan (plan zemin-uyumu §6.5). Yalnız etkin yollar taranır (uyuyan odanın
        // collider'ları fizik sahnesinde yok); taramada kayıt Console'a süre yazar.
        private static void AddSpikePocketIssues(List<RoomIssue> issues, System.Func<Component, int> roomOf)
        {
            Physics2D.SyncTransforms();
            var solidsByScene = new Dictionary<UnityEngine.SceneManagement.Scene, List<HazardArea>>();
            foreach (var path in All<SpikePath>())
            {
                if (!path.isActiveAndEnabled) continue;
                var scene = path.gameObject.scene;
                if (!solidsByScene.TryGetValue(scene, out var solids))
                    solidsByScene[scene] = solids = SpikePocketScan.CollectSolids(scene);
                var lines = SpikePocketScan.Warnings(path, scene.GetPhysicsScene2D(), solids, out double seconds);
                if (seconds > 2.0) Debug.Log($"{path.name}: diken cebi taraması {seconds:0.0} sn sürdü.");
                foreach (string line in lines)
                    issues.Add(new RoomIssue { RoomId = roomOf(path), Kind = SpikePocketKind, Message = line });
            }
        }

        // Up bölgesinin üstü Up değilse iki taraf da oyuncuyu sınıra iter; zemin ya da WorldFixedOneWay yoksa titrer.
        private static void AddGravityBoundaryIssues(List<RoomIssue> issues, List<RoomShape> shapes)
        {
            var zoneComponents = All<GravityZone>().Where(z => z.TryGetComponent<BoxCollider2D>(out _)).ToArray();
            if (zoneComponents.Length == 0) return;

            var flippable = new HashSet<GravityZone>(All<GravityFlipRotationEffect>()
                .Select(e => e.Zone).Where(z => z != null));
            var zones = zoneComponents.Select(z =>
            {
                Bounds b = z.GetComponent<BoxCollider2D>().bounds;
                return new GravityZoneBox(new Rect(b.min.x, b.min.y, b.size.x, b.size.y),
                    z.Current == GravityDirection.Up, flippable.Contains(z));
            }).ToArray();

            var supports = new List<Rect>();
            int groundLayer = LayerMask.NameToLayer("Ground");
            foreach (var map in All<Tilemap>())
            {
                if (map.gameObject.layer != groundLayer) continue;
                Vector3 size = Vector3.Scale(map.layoutGrid.cellSize, map.transform.lossyScale);
                foreach (var cell in map.cellBounds.allPositionsWithin)
                {
                    if (!map.HasTile(cell)) continue;
                    Vector2 c = map.GetCellCenterWorld(cell);
                    supports.Add(new Rect(c.x - Mathf.Abs(size.x) / 2f, c.y - Mathf.Abs(size.y) / 2f,
                        Mathf.Abs(size.x), Mathf.Abs(size.y)));
                }
            }
            foreach (var collider in All<Collider2D>())
            {
                if (collider.isTrigger || !collider.enabled || collider is CompositeCollider2D || collider is TilemapCollider2D)
                    continue;
                bool ground = collider.gameObject.layer == groundLayer && collider.GetComponent<Tilemap>() == null;
                if (!ground && collider.GetComponent<WorldFixedOneWay>() == null) continue;
                Bounds b = collider.bounds;
                supports.Add(new Rect(b.min.x, b.min.y, b.size.x, b.size.y));
            }

            foreach (UnsupportedEdge edge in GravityBoundaryAudit.UnsupportedConvergentEdges(zones, supports))
            {
                GravityZone zone = zoneComponents[edge.ZoneIndex];
                var room = zone.GetComponentInParent<Room>(true);
                int roomId = room != null ? room.RoomId : RoomGraph.FindContaining(shapes, zone.transform.position) ?? 0;
                string when = edge.WhenFlipped ? " (node çevirince)" : "";
                issues.Add(new RoomIssue
                {
                    RoomId = roomId, Kind = ConvergentGravityKind,
                    Message = $"{zone.name}: Up bölgesinin üst kenarı{when} Down ya da bölgesiz alana açılıyor, " +
                              $"x {edge.XMin:0.#}..{edge.XMax:0.#} (y {edge.Y:0.#}) boyunca zemin ya da WorldFixedOneWay yok: " +
                              "oyuncu sınırda titrer."
                });
            }
        }

        private static T[] All<T>() where T : Object =>
            Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        /// <summary>Oyunda görünecek mi: oda uyurken kapanan DynamicContent dışında kapatılmış bir ebeveyn yok.</summary>
        private static bool IsSwitchedOn(Transform t, Room room)
        {
            for (; t != null && t != room.transform; t = t.parent)
                if (!t.gameObject.activeSelf && t.gameObject != room.DynamicContent) return false;
            return true;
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
