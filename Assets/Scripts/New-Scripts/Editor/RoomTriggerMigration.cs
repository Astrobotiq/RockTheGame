using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using New_Scripts.Death;
using New_Scripts.LevelChange;
using UnityEditor;
using UnityEngine;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Tek seferlik: kapı tetikleyicili odaları otomatik komşuluğa çevirir (docs/oda-gecis-uygulama-plani.md → OG8).
    /// Kuru çalıştırma hiçbir şeyi değiştirmez; yalnız docs/oda-gecis-cevirme-raporu.md yazar.
    /// </summary>
    public static class RoomTriggerMigration
    {
        private const string ReportPath = "docs/oda-gecis-cevirme-raporu.md";

        [MenuItem("Rock The Game/Oda geçişi/Tetikleyicileri çevir (kuru çalıştırma raporu)")]
        public static void DryRunMenu()
        {
            string path = DryRun();
            Debug.Log($"Oda geçişi kuru çalıştırma raporu yazıldı: {path}");
        }

        public static string DryRun()
        {
            var rooms = Object.FindObjectsByType<Room>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .OrderBy(r => r.RoomId).ToList();
            var byId = rooms.Where(r => r.Shape.Areas.Count > 0).GroupBy(r => r.RoomId).ToDictionary(g => g.Key, g => g.First());
            var shapes = byId.Values.Select(r => r.Shape).ToList();
            var graph = RoomGraph.BuildNeighbors(shapes);

            var sb = new StringBuilder();
            sb.AppendLine("# Oda geçişi çevirme raporu (kuru çalıştırma)");
            sb.AppendLine();
            sb.AppendLine($"*Sahne: {rooms.FirstOrDefault()?.gameObject.scene.name} · {System.DateTime.Now:yyyy-MM-dd} · hiçbir şey değiştirilmedi*");
            sb.AppendLine();

            // 1. Tetikleyici karşılaştırması
            sb.AppendLine("## 1. Tetikleyiciler: bugünkü değer ↔ yeni sistemin seçimi");
            sb.AppendLine();
            sb.AppendLine("Yeni sistem: hedef = ortak kenarın karşısındaki oda, yön = ortak kenarın yönü, checkpoint = tetikleyici konumuna en yakın.");
            sb.AppendLine();
            sb.AppendLine("| Oda | Hedef | Bugünkü yön | Yeni yön | Bugünkü checkpoint | Yeni checkpoint | Sonuç |");
            sb.AppendLine("|---|---|---|---|---|---|---|");

            var existingEdges = new HashSet<(int, int)>();
            int diffCount = 0, triggerCount = 0;
            foreach (var room in rooms)
            {
                foreach (var trigger in room.GetComponentsInChildren<RoomTransitionTrigger>(true))
                {
                    triggerCount++;
                    var so = new SerializedObject(trigger);
                    var target = so.FindProperty("targetRoom").objectReferenceValue as Room;
                    var cp = so.FindProperty("associatedCheckpoint").objectReferenceValue as Checkpoint;
                    if (target == null) { sb.AppendLine($"| {room.RoomId} | (yok) | | | | | **hedefsiz tetikleyici** |"); diffCount++; continue; }
                    existingEdges.Add((room.RoomId, target.RoomId));

                    string newDir = "—";
                    string result = "";
                    bool adjacent = graph.TryGetValue(room.RoomId, out var near) && near.Contains(target.RoomId);
                    if (!adjacent) result = "**komşu değil** (kutular değmiyor)";
                    else if (RoomGraph.TryGetSharedEdge(room.Shape, target.Shape, out _, out _, out var dir))
                    {
                        newDir = dir.ToString();
                        if (dir != trigger.Direction) result += $"yön farkı; ";
                    }

                    Checkpoint nearest = target.FindNearestCheckpoint(trigger.transform.position);
                    string oldCp = cp != null ? cp.name + " (oda " + (cp.GetComponentInParent<Room>()?.RoomId.ToString() ?? "?") + ")" : "**yok**";
                    string newCp = nearest != null ? nearest.name : "—";
                    if (cp != null && nearest != null && cp != nearest) result += "checkpoint farkı: işaret öner; ";
                    if (cp == null) result += "bugün checkpoint yok; ";
                    if (result == "") result = "aynı";
                    else diffCount++;

                    sb.AppendLine($"| {room.RoomId} | {target.RoomId} | {trigger.Direction} | {newDir} | {oldCp} | {newCp} | {result.TrimEnd(' ', ';')} |");
                }
            }
            sb.AppendLine();
            sb.AppendLine($"Toplam {triggerCount} tetikleyici, {diffCount} satırda fark/uyarı var.");
            sb.AppendLine();

            // 2. Yeni açılan yönler
            sb.AppendLine("## 2. Yeni açılacak yönler (bugün tetikleyicisi yok, grafikte komşu)");
            sb.AppendLine();
            sb.AppendLine("| Yön | Kenar | Açıklık | Ulaşılabilirlik tahmini |");
            sb.AppendLine("|---|---|---|---|");
            int ground = LayerMask.GetMask("Ground");
            Physics2D.SyncTransforms();
            foreach (var kv in graph.OrderBy(k => k.Key))
            foreach (int other in kv.Value.OrderBy(x => x))
            {
                if (existingEdges.Contains((kv.Key, other))) continue;
                var a = byId[kv.Key]; var b = byId[other];
                if (!RoomGraph.TryGetSharedEdge(a.Shape, b.Shape, out var from, out var to, out var dir)) continue;
                bool open = RoomGraph.TryGetOpening(from, to, p => Physics2D.OverlapPoint(p, ground) != null, out var mid);
                string estimate = !open ? "kenar tamamen karo ile kapalı: fiziksel geçiş yok"
                    : dir == TransitionDirection.Down ? "aşağı: düşerek ulaşılır"
                    : dir == TransitionDirection.Up ? "yukarı: slingshot/tırmanma gerekir, çoğu yerde ulaşılamaz"
                    : "yan: açıklığa yürünüyorsa ulaşılır";
                sb.AppendLine($"| {kv.Key} → {other} ({dir}) | ({from.x:0.#},{from.y:0.#})–({to.x:0.#},{to.y:0.#}) | {(open ? $"orta ({mid.x:0.#},{mid.y:0.#})" : "yok")} | {estimate} |");
            }
            sb.AppendLine();

            // 3. Çakışmalar
            sb.AppendLine("## 3. Sınır sorunları (denetim çıktısı)");
            sb.AppendLine();
            foreach (var issue in RoomGraphValidator.ValidateScene().Where(i => !i.InfoOnly))
                sb.AppendLine($"- Oda {issue.RoomId}, {issue.Kind}: {issue.Message}");
            sb.AppendLine();
            sb.AppendLine("Öneriler:");
            sb.AppendLine("- **8/10:** 8 → y 132.2–150.2, 10 → y 121.2–132.2 (ortak duvarın ortasından böl).");
            sb.AppendLine("- **19↔20:** oda 20'nin sol kenarını ~1.1 birim sola uzat (boşluk 1.03 > tolerans 0.5).");
            sb.AppendLine("- **15↔16 (3.1), 17↔18 (3.2):** eşiği ucu ucuna aşıyor; dikişte 1–2 birim çakışma normal, istersen kutuyu kıs.");
            sb.AppendLine();

            // 4. Komşuluk farkı
            sb.AppendLine("## 4. Eski `neighborRooms` ↔ yeni grafik");
            sb.AppendLine();
            foreach (var room in rooms)
            {
                var old = (room.NeighborRooms ?? new List<Room>()).Where(n => n != null).Select(n => n.RoomId).OrderBy(x => x).ToList();
                // RoomManager.Awake çalıştıysa NeighborRooms zaten grafiktir; ham eski listeyi serialize alandan oku.
                var raw = new SerializedObject(room).FindProperty("neighborRooms");
                var oldRaw = new List<int>();
                for (int i = 0; i < raw.arraySize; i++)
                {
                    var n = raw.GetArrayElementAtIndex(i).objectReferenceValue as Room;
                    if (n != null) oldRaw.Add(n.RoomId);
                }
                oldRaw.Sort();
                var now = graph.TryGetValue(room.RoomId, out var l) ? l.OrderBy(x => x).ToList() : new List<int>();
                if (oldRaw.SequenceEqual(now)) continue;
                sb.AppendLine($"- Oda {room.RoomId}: eski [{string.Join(",", oldRaw)}] → yeni [{string.Join(",", now)}] " +
                              $"(+{string.Join(",", now.Except(oldRaw))} −{string.Join(",", oldRaw.Except(now))})");
            }

            string full = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ReportPath));
            File.WriteAllText(full, sb.ToString(), new UTF8Encoding(false));
            return ReportPath;
        }
    }
}
