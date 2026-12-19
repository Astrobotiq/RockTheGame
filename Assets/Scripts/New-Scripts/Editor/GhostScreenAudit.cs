using System.Collections.Generic;
using New_Scripts.GhostScreens;
using New_Scripts.SelfRace;
using UnityEditor;
using UnityEngine;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Hayalet ekranının denetimi: kayıt odanın bugünkü haline uyuyor mu. Inspector'da ve oda denetiminde gösterilir.
    /// Belge: docs/systems/ghost-screen.md.
    /// </summary>
    public static class GhostScreenAudit
    {
        private const string NormalNodePrefab = "/Node-Normal.prefab";

        /// <param name="nodes">Ekranın node'ları; konum oda yerelinde.</param>
        /// <param name="rects">Pano dikdörtgenleri, oda yerelinde.</param>
        public static List<string> Check(GhostRecording recording, float trimStart, float trimEnd,
            IReadOnlyList<(string name, Vector2 position, bool isNormal)> nodes, IReadOnlyList<Rect> rects)
        {
            var warnings = new List<string>();
            foreach (var node in nodes)
                if (!node.isNormal)
                    warnings.Add($"{node.name}: Node-Normal değil, ekrandaki tel halka gerçek node'a uymaz.");

            if (recording == null) return warnings;

            bool moved = false, outside = false;
            float end = recording.Duration - trimEnd;
            for (int i = 0; i < recording.Frames.Count && !(moved && outside); i++)
            {
                float time = i * recording.FrameInterval;
                if (time < trimStart - 1e-4f || time > end + 1e-4f) continue;
                RecordedFrame frame = recording.Frames[i];
                if (frame.IsHidden) continue;

                if (!outside && !Inside(rects, frame.Position))
                {
                    outside = true;
                    warnings.Add($"Hayalet yolu panonun dışına çıkıyor: {time:0.00}. saniye, oda yerelinde " +
                                 $"({frame.Position.x:0.0}, {frame.Position.y:0.0}).");
                }

                foreach (Vector2? anchor in new[] { frame.LeftAnchor, frame.RightAnchor })
                {
                    if (moved || !anchor.HasValue || NearNode(nodes, anchor.Value)) continue;
                    moved = true;
                    warnings.Add($"Kancanın tutunduğu yerde node yok ({time:0.00}. saniye, oda yerelinde " +
                                 $"({anchor.Value.x:0.0}, {anchor.Value.y:0.0})): node oynatılmış, yeniden kaydet.");
                }
            }
            return warnings;
        }

        /// <summary>Sahnedeki ekranın uyarıları.</summary>
        public static List<string> Check(GhostScreen screen)
        {
            Transform room = screen.RoomTransform;
            var nodes = new List<(string, Vector2, bool)>();
            foreach (var node in screen.Nodes)
                if (node != null)
                    // Play Mode'da sahne nesnesinin prefab bağlantısı okunamaz: tür yalnız Edit Mode'da denetlenir.
                    nodes.Add((node.name, RoomSpace.ToLocal(room, node.position), Application.isPlaying || PrefabUtility
                        .GetPrefabAssetPathOfNearestInstanceRoot(node.gameObject).EndsWith(NormalNodePrefab)));

            GhostDemoSO demo = screen.Demo;
            return demo == null
                ? Check(null, 0f, 0f, nodes, screen.Rects)
                : Check(demo.Recording, demo.trimStart, demo.trimEnd, nodes, screen.Rects);
        }

        private static bool NearNode(IReadOnlyList<(string name, Vector2 position, bool isNormal)> nodes, Vector2 anchor)
        {
            foreach (var node in nodes)
                if (Vector2.Distance(node.position, anchor) < GhostScreen.GrabDistance) return true;
            return false;
        }

        private static bool Inside(IReadOnlyList<Rect> rects, Vector2 point)
        {
            foreach (Rect rect in rects)
                if (rect.Contains(point)) return true;
            return false;
        }
    }
}
