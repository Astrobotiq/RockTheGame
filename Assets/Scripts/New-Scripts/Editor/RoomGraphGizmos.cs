using System.Collections.Generic;
using New_Scripts.LevelChange;
using UnityEditor;
using UnityEngine;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Sahne görünümü: oda kutuları (seçili olmasa da ince), komşuluk çizgileri (merkezden merkeze),
    /// çıkış işaretleri (kapalı kırmızı, geçiş yok turuncu, şu odaya yeşil), denetimin bulduğu sorunlu odalar kırmızı.
    /// </summary>
    [InitializeOnLoad]
    public static class RoomGraphGizmos
    {
        private static readonly Color BoxColor = new Color(0.2f, 0.8f, 1f, 0.55f);
        private static readonly Color LinkColor = new Color(0.4f, 1f, 0.4f, 0.8f);
        private static readonly Color ProblemColor = new Color(1f, 0.15f, 0.15f, 1f);

        private static readonly HashSet<int> Problems = new HashSet<int>();
        private static readonly Dictionary<int, List<int>> Neighbors = new Dictionary<int, List<int>>();
        private static readonly Dictionary<int, Vector2> Centers = new Dictionary<int, Vector2>();
        private static double _lastRefresh = -10;

        static RoomGraphGizmos()
        {
            EditorApplication.hierarchyChanged += () => _lastRefresh = -10;
        }

        public static void SetProblemRooms(IEnumerable<int> ids)
        {
            Problems.Clear();
            foreach (int id in ids) Problems.Add(id);
            SceneView.RepaintAll();
        }

        private static void RefreshIfStale()
        {
            if (EditorApplication.timeSinceStartup - _lastRefresh < 1.0) return;
            _lastRefresh = EditorApplication.timeSinceStartup;

            Neighbors.Clear();
            Centers.Clear();
            var shapes = new List<RoomShape>();
            foreach (var room in Object.FindObjectsByType<Room>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                RoomShape shape = room.Shape;
                if (shape.Areas.Count == 0) continue;
                shapes.Add(shape);
                Centers[room.RoomId] = shape.Areas[0].center;
            }
            foreach (var kv in RoomGraph.BuildNeighbors(shapes)) Neighbors[kv.Key] = kv.Value;
        }

        [DrawGizmo(GizmoType.NonSelected | GizmoType.Selected | GizmoType.Pickable)]
        private static void DrawRoom(Room room, GizmoType type)
        {
            RefreshIfStale();
            RoomShape shape = room.Shape;
            bool problem = Problems.Contains(room.RoomId);

            Gizmos.color = problem ? ProblemColor : BoxColor;
            foreach (var area in shape.Areas)
                Gizmos.DrawWireCube(area.center, area.size);

            if (!Neighbors.TryGetValue(room.RoomId, out var list)) return;
            Gizmos.color = LinkColor;
            foreach (int other in list)
            {
                if (other < room.RoomId) continue; // her çift bir kez
                if (Centers.TryGetValue(room.RoomId, out Vector2 a) && Centers.TryGetValue(other, out Vector2 b))
                    Gizmos.DrawLine(a, b);
            }
        }

        [DrawGizmo(GizmoType.NonSelected | GizmoType.Selected | GizmoType.Pickable)]
        private static void DrawMarker(RoomExitMarker marker, GizmoType type)
        {
            var box = marker.GetComponent<BoxCollider2D>();
            if (box == null) return;

            Color color;
            switch (marker.Mode)
            {
                case ExitMarkerMode.Wall: color = new Color(1f, 0.1f, 0.1f, 0.9f); break;
                case ExitMarkerMode.NoTransition: color = new Color(1f, 0.6f, 0.1f, 0.9f); break;
                default: color = new Color(0.2f, 1f, 0.3f, 0.9f); break;
            }
            Vector3 center = marker.transform.TransformPoint(box.offset);
            Vector3 size = Vector3.Scale(box.size, marker.transform.lossyScale);
            Gizmos.color = new Color(color.r, color.g, color.b, 0.15f);
            Gizmos.DrawCube(center, size);
            Gizmos.color = color;
            Gizmos.DrawWireCube(center, size);
        }
    }
}
