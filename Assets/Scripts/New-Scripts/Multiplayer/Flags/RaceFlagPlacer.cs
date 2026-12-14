using System.Collections.Generic;
using System.Text;
using New_Scripts.LevelChange;
using UnityEngine;

namespace New_Scripts.Multiplayer.Flags
{
    /// <summary>
    /// RaceFlagPoint'i olmayan odalara işareti varsayılan yere koyar: odadan RoomId + 1'e giden geçişin hemen önü;
    /// böyle bir geçiş yoksa (son oda, yan oda) oda sınırlarının merkezi. Var olan (taşınmış olabilir) işaretlere dokunmaz.
    /// </summary>
    public static class RaceFlagPlacer
    {
        public sealed class Placement
        {
            public Room Room;
            public RaceFlagPoint Point;
            public bool UsedFallback;
        }

        public sealed class PlacementReport
        {
            public readonly List<Placement> Created = new List<Placement>();
            /// <summary>RoomId'si 0 olduğu için atlanan odalar (sıra bilinmiyor).</summary>
            public readonly List<Room> Skipped = new List<Room>();

            public override string ToString()
            {
                var sb = new StringBuilder($"{Created.Count} işaret kondu");
                foreach (var p in Created)
                    if (p.UsedFallback) sb.Append($"; oda {p.Room.RoomId} ({p.Room.name}) merkezde, elle taşı");
                foreach (var r in Skipped) sb.Append($"; {r.name} atlandı (RoomId 0)");
                return sb.ToString();
            }
        }

        public static PlacementReport PlaceMissing(IEnumerable<Room> rooms)
        {
            var report = new PlacementReport();
            var all = new List<Room>(rooms);
            foreach (var room in all)
            {
                if (room == null || room.GetComponentInChildren<RaceFlagPoint>(true) != null) continue;
                if (room.RoomId == 0)
                {
                    report.Skipped.Add(room);
                    continue;
                }

                bool fallback = !TryFindExitToNext(room, all, out Vector2 position, out bool horizontal);
                if (fallback) position = room.RoomBounds != null
                    ? (Vector2)RaceFlagPlacement.WorldBounds(room.RoomBounds).center
                    : (Vector2)room.transform.position;
                // Dikey çıkışta (kuyu, delik) aşağısı boşluk olabilir; orada zemine indirilmez.
                if (fallback || horizontal) position = SnapToGround(position);

                var go = new GameObject(RaceFlagPoint.ObjectName);
                go.transform.SetParent(room.transform, false);
                go.transform.position = new Vector3(position.x, position.y, room.transform.position.z);
                report.Created.Add(new Placement { Room = room, Point = go.AddComponent<RaceFlagPoint>(), UsedFallback = fallback });
            }
            return report;
        }

        private static bool TryFindExitToNext(Room room, List<Room> all, out Vector2 position, out bool horizontal)
        {
            position = default;
            horizontal = false;

            Room next = all.Find(r => r != null && r.RoomId == room.RoomId + 1);
            if (next == null || !TryGetDoor(room, next, out Vector2 door, out TransitionDirection direction)) return false;

            Vector2 inward = direction switch
            {
                TransitionDirection.Right => Vector2.left,
                TransitionDirection.Left => Vector2.right,
                TransitionDirection.Up => Vector2.down,
                _ => Vector2.up
            };
            position = door + inward * RaceFlagPlacement.Margin;
            horizontal = direction == TransitionDirection.Left || direction == TransitionDirection.Right;
            return true;
        }

        /// <summary>
        /// İki komşu odanın ortak kenarının açık kısmının ortası (karo duvarıyla kapanmamış parça).
        /// Komşu değillerse false; kenar tamamen kapalıysa kenarın ortası verilir.
        /// </summary>
        public static bool TryGetDoor(Room from, Room to, out Vector2 door, out TransitionDirection directionFromA)
        {
            door = default;
            directionFromA = TransitionDirection.Right;
            if (from == null || to == null) return false;

            RoomShape a = from.Shape, b = to.Shape;
            if (a.Areas.Count == 0 || b.Areas.Count == 0) return false;
            if (!RoomGraph.BuildNeighbors(new[] { a, b }).TryGetValue(a.Id, out var list) || !list.Contains(b.Id)) return false;
            if (!RoomGraph.TryGetSharedEdge(a, b, out Vector2 edgeFrom, out Vector2 edgeTo, out directionFromA)) return false;

            Physics2D.SyncTransforms(); // editörde yeni oluşturulan ya da taşınan collider'lar sorguya girsin
            int mask = LayerMask.GetMask("Ground");
            bool opening = RoomGraph.TryGetOpening(edgeFrom, edgeTo, p => Physics2D.OverlapPoint(p, mask) != null, out door);
            if (!opening) door = (edgeFrom + edgeTo) * 0.5f;
            return true;
        }

        /// <summary>Aşağıda MaxGroundDrop içinde Ground/OneWay zemini varsa işareti onun yüzeyine indirir (trigger'lar sayılmaz).</summary>
        private static Vector2 SnapToGround(Vector2 position)
        {
            if (TryFindGround(position, out float y)) position.y = y;
            return position;
        }

        /// <summary>Aşağıda MaxGroundDrop içindeki Ground/OneWay yüzeyinin yüksekliği.</summary>
        public static bool TryFindGround(Vector2 position, out float groundY)
        {
            Physics2D.SyncTransforms(); // editörde yeni oluşturulan ya da taşınan collider'lar sorguya girsin
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(LayerMask.GetMask("Ground", "OneWay"));
            var hits = new RaycastHit2D[1];
            bool found = Physics2D.Raycast(position, Vector2.down, filter, hits, RaceFlagPlacement.MaxGroundDrop) > 0;
            groundY = found ? hits[0].point.y : 0f;
            return found;
        }

        /// <summary>
        /// Bitiş işaretini ana yolun son odasına koyar: bir önceki kimlikten (RoomId − 1) geçişle girilen en büyük kimlikli oda
        /// (yan odalar elenir). Oda merkezine konur, aşağıda zemin varsa iner. Sahnede zaten varsa hiçbir şey yapmaz, null döner.
        /// </summary>
        public static Room PlaceFinishIfMissing(IEnumerable<Room> rooms)
        {
            var list = new List<Room>(rooms);
            foreach (var room in list)
                if (room != null && room.GetComponentInChildren<RaceFinishPoint>(true) != null) return null;

            var shapes = new List<RoomShape>();
            foreach (var room in list) if (room != null) shapes.Add(room.Shape);
            var neighbors = RoomGraph.BuildNeighbors(shapes);

            Room last = null;
            foreach (var room in list)
            {
                if (room == null || room.RoomId <= 0) continue;
                bool enteredFromPrevious = room.RoomId == 1 ||
                    (neighbors.TryGetValue(room.RoomId, out var near) && near.Contains(room.RoomId - 1));
                if (enteredFromPrevious && (last == null || room.RoomId > last.RoomId)) last = room;
            }
            if (last == null) return null;

            Vector2 position = last.RoomBounds != null
                ? (Vector2)RaceFlagPlacement.WorldBounds(last.RoomBounds).center
                : (Vector2)last.transform.position;
            position = SnapToGround(position);
            var go = new GameObject(RaceFinishPoint.ObjectName);
            go.transform.SetParent(last.transform, false);
            go.transform.position = new Vector3(position.x, position.y, last.transform.position.z);
            go.AddComponent<RaceFinishPoint>();
            return last;
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("Rock The Game/Multiplayer/Bitiş çizgisini yerleştir")]
        private static void PlaceFinishInOpenScenes()
        {
            var room = PlaceFinishIfMissing(UnityEngine.Object.FindObjectsByType<Room>(FindObjectsInactive.Include, FindObjectsSortMode.None));
            if (room == null)
            {
                Debug.Log("[MP] Bitiş işareti zaten var (ya da ana yol bulunamadı)");
                return;
            }
            var point = room.GetComponentInChildren<RaceFinishPoint>(true);
            UnityEditor.Undo.RegisterCreatedObjectUndo(point.gameObject, "Bitiş çizgisini yerleştir");
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(room.gameObject.scene);
            Debug.Log($"[MP] Bitiş işareti oda {room.RoomId} ({room.name}) merkezine kondu; elle taşı");
        }

        [UnityEditor.MenuItem("Rock The Game/Multiplayer/Bayrak işaretlerini yerleştir")]
        private static void PlaceMissingInOpenScenes()
        {
            var rooms = UnityEngine.Object.FindObjectsByType<Room>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var report = PlaceMissing(rooms);
            foreach (var p in report.Created)
            {
                UnityEditor.Undo.RegisterCreatedObjectUndo(p.Point.gameObject, "Bayrak işaretlerini yerleştir");
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(p.Room.gameObject.scene);
            }
            Debug.Log($"[MP] {report}");
        }
#endif
    }
}
