using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using New_Scripts.Death;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Debug = UnityEngine.Debug;

namespace New_Scripts.Editor
{
    /// <summary>
    /// "Diken ucu yanında küçük güvenli alan" denetiminin fizik tarafı (plan docs/spikepath-zemin-uyumu-plani.md §6.5).
    /// 1×1 oyuncu kutusunu diken bandının çevresinde 0.1 ızgarada gezer; ızgara sonuçlarının bileşen/uyarı kararı
    /// saftır (<see cref="RoomAuditRules.FindPockets"/>). Sahneyi değiştirmez.
    /// </summary>
    public static class SpikePocketScan
    {
        /// <summary>Izgara adımı.</summary>
        public const float Step = 0.1f;
        /// <summary>Bandın (collider sınır kutusunun) çevresinde kutu merkezlerinin taranacağı pay.</summary>
        public const float ScanMargin = 1.5f;
        /// <summary>Kutunun açık alana ulaşıp ulaşamadığına (kapalı niş) bakılan, bandın çevresindeki geniş pay.</summary>
        public const float FloodMargin = 6f;
        /// <summary>Tutunma/basma teması payı.</summary>
        public const float ContactGap = 0.05f;
        // Kutu yüzeye teğet dururken sayısal olarak değmeyebilir; sorgu kutuları bu kadar içeri girer.
        private const float Overlap = 0.02f;
        private const float Skin = 0.02f;
        // Temas kutularının uzunluğu yüzün uçlarından bu kadar kısalır: kutunun köşesine ya da tavana/zemine teğet bir
        // karo (physics2D çokgen yarıçapı ≈ 0.01) yan temas gibi görünmesin.
        private const float ContactTrim = 0.2f;

        public struct Result
        {
            public List<RoomAuditRules.Pocket> Pockets;
            public List<RoomAuditRules.PocketGroup> Groups;
            public int Queries;
            public double Seconds;
        }

        /// <summary>Yolun öldürme bandı çevresini <paramref name="physics"/> sahnesinde tarar; yalnız uyarı olan alanları değil hepsini döndürür.</summary>
        public static Result Scan(SpikePath path, PhysicsScene2D physics, IReadOnlyList<HazardArea> solids = null)
        {
            solids ??= CollectSolids(path.gameObject.scene);
            var watch = Stopwatch.StartNew();
            var result = new Result { Pockets = new List<RoomAuditRules.Pocket>(), Groups = new List<RoomAuditRules.PocketGroup>() };

            var bands = new List<Collider2D>();
            foreach (var poly in path.GetComponents<PolygonCollider2D>())
                if (poly.enabled && poly.pathCount > 0) bands.Add(poly);
            if (bands.Count == 0) return result;

            var rects = new List<Rect>();
            var floodRects = new List<Rect>();
            Rect all = default;
            for (int i = 0; i < bands.Count; i++)
            {
                Bounds b = bands[i].bounds;
                var r = Rect.MinMaxRect(b.min.x - ScanMargin, b.min.y - ScanMargin, b.max.x + ScanMargin, b.max.y + ScanMargin);
                rects.Add(r);
                var fr = Rect.MinMaxRect(b.min.x - FloodMargin, b.min.y - FloodMargin, b.max.x + FloodMargin, b.max.y + FloodMargin);
                floodRects.Add(fr);
                all = i == 0 ? fr : Rect.MinMaxRect(Mathf.Min(all.xMin, fr.xMin), Mathf.Min(all.yMin, fr.yMin),
                    Mathf.Max(all.xMax, fr.xMax), Mathf.Max(all.yMax, fr.yMax));
            }

            // Izgara dünya koordinatında 0.1'in katlarına oturur (karo kenarları ızgaraya denk gelir).
            int x0 = Mathf.CeilToInt(all.xMin / Step), y0 = Mathf.CeilToInt(all.yMin / Step);
            int nx = Mathf.FloorToInt(all.xMax / Step) - x0 + 1, ny = Mathf.FloorToInt(all.yMax / Step) - y0 + 1;
            if (nx <= 0 || ny <= 0) return result;
            Vector2 origin = new Vector2(x0, y0) * Step;

            var cells = new RoomAuditRules.PocketCell[nx * ny];
            var inScan = new bool[nx * ny];
            var inEval = new bool[nx * ny];

            int groundMask = LayerMask.GetMask("Ground");
            int floorMask = LayerMask.GetMask("Ground", "OneWay");
            var solid = Filter(groundMask, false);
            var floor = Filter(floorMask, false);
            var death = Filter(LayerMask.GetMask("Death"), true);
            var hits = new Collider2D[32];
            int queries = 0;

            for (int y = 0; y < ny; y++)
            for (int x = 0; x < nx; x++)
            {
                Vector2 c = origin + new Vector2(x, y) * Step;
                bool inside = false, evalCell = false;
                foreach (Rect r in floodRects)
                    if (r.Contains(c)) { inside = true; break; }
                if (!inside) continue;
                foreach (Rect r in rects)
                    if (r.Contains(c)) { evalCell = true; break; }
                int index = x + y * nx;
                inScan[index] = true;
                inEval[index] = evalCell;

                queries++;
                if (physics.OverlapBox(c, Vector2.one * (1f - 2f * Skin), 0f, death, hits) > 0) continue; // öldürür

                ref var cell = ref cells[index];
                // Kutu burada duruyor mu (ulaşılabilirlik için); tamamen içeride kalan hücre buradan sızmaz: içeri girmek
                // için kenarı kesmek gerekir.
                queries++;
                // Yalnız karo/bileşik collider kapatır: kırılan blok, kapı ve platform gibi sonradan açılabilenler
                // niş "kapalı" sayılmasın diye geçilir (gerçek cebi kaçırmamak için).
                int blocking = physics.OverlapBox(c, Vector2.one * (1f - 2f * Skin), 0f, solid, hits);
                cell.Free = true;
                for (int i = 0; i < blocking && cell.Free; i++)
                    if (hits[i] is CompositeCollider2D || hits[i] is TilemapCollider2D) cell.Free = false;
                if (!evalCell) continue;
                float reach = ContactGap + Overlap;
                Vector2 side = new Vector2(reach, 1f - ContactTrim);
                Vector2 under = new Vector2(1f - ContactTrim, reach);
                queries += 3;
                cell.Floor = physics.OverlapBox(c + Vector2.down * (0.5f + reach * 0.5f - Overlap), under, 0f, floor, hits) > 0;
                cell.WallLeft = physics.OverlapBox(c + Vector2.left * (0.5f + reach * 0.5f - Overlap), side, 0f, solid, hits) > 0;
                cell.WallRight = physics.OverlapBox(c + Vector2.right * (0.5f + reach * 0.5f - Overlap), side, 0f, solid, hits) > 0;
                if (!cell.Floor && !cell.WallLeft && !cell.WallRight) continue;

                // Katıyla iç içe mi: kenar şekilleri (Outlines bileşik collider) kutu tamamen içerideyken değmez, o yüzden
                // merkez dolu bölgede mi diye de bakılır. Pahalı olduğu için yalnız temas eden hücrelerde.
                queries++;
                if (physics.OverlapBox(c, Vector2.one * (1f - 2f * Skin), 0f, solid, hits) > 0 ||
                    RoomAuditRules.InHazard(c, solids))
                {
                    cell = default;
                    continue;
                }

                // Bu yolun bandına kutu kenarından 0.6 içinde mi (kutuyu her yöne 0.6 büyütmek).
                queries++;
                int count = physics.OverlapBox(c, Vector2.one * (1f + 2f * RoomAuditRules.PocketNearBand), 0f, death, hits);
                for (int i = 0; i < count && !cell.NearBand; i++)
                    if (bands.Contains(hits[i])) cell.NearBand = true;
            }

            result.Pockets = RoomAuditRules.FindPockets(cells, inScan, nx, ny, origin, Step, inEval);
            result.Groups = RoomAuditRules.GroupWarnings(result.Pockets);
            result.Queries = queries;
            result.Seconds = watch.Elapsed.TotalSeconds;
            return result;
        }

        /// <summary>Sahnedeki katı (Ground, trigger olmayan) collider'ların dolu bölgeleri; tek taramada bir kez toplanır.</summary>
        public static List<HazardArea> CollectSolids(Scene scene)
        {
            var areas = new List<HazardArea>();
            int ground = LayerMask.NameToLayer("Ground");
            foreach (GameObject root in scene.GetRootGameObjects())
            foreach (var collider in root.GetComponentsInChildren<Collider2D>(false))
                if (collider.gameObject.layer == ground && !collider.isTrigger && collider.enabled)
                    RoomAuditRules.AddHazardAreas(collider, areas);
            return areas;
        }

        private static ContactFilter2D Filter(int mask, bool triggers) => new ContactFilter2D
        {
            useLayerMask = true, layerMask = mask, useTriggers = triggers
        };

        /// <summary>Uyarı satırları (yol adı, konum, tür, uzunluk) ve tarama süresi.</summary>
        public static List<string> Warnings(SpikePath path, PhysicsScene2D physics, IReadOnlyList<HazardArea> solids, out double seconds)
        {
            var lines = new List<string>();
            Result r = Scan(path, physics, solids);
            seconds = r.Seconds;
            foreach (var group in r.Groups) lines.Add(RoomAuditRules.PocketMessage(path.name, group));
            return lines;
        }

        /// <summary>
        /// Oda prefab'larını ("24,4-New") sonraki editör turunda tarar, raporu dosyaya yazar (eval'in zaman aşımına
        /// takılmamak için).
        /// </summary>
        public static void QueueRooms(string csv, bool includeAll, string reportFile)
        {
            EditorApplication.delayCall += () =>
            {
                string text;
                try
                {
                    var paths = new List<string>();
                    foreach (string n in csv.Split(',')) paths.Add($"Assets/Prefab/New/Room/RoomNew-{n.Trim()} Variant.prefab");
                    text = ScanPrefabs(paths, includeAll);
                }
                catch (Exception e) { text = e.ToString(); }
                File.WriteAllText(reportFile, text);
            };
        }

        /// <summary>
        /// Prefab'ları kaydetmeden önizleme sahnesine örnekler, diken yollarını yeniden kurar ve tarar; raporu dosyaya
        /// yazar (SZ8 önce/sonra çıktısı). Editörü birkaç saniye kilitler; ana thread'den, delayCall ile çağır.
        /// </summary>
        public static string ScanPrefabs(IEnumerable<string> prefabPaths, bool includeAll = false)
        {
            var report = new StringBuilder();
            Scene scene = EditorSceneManager.NewPreviewScene();
            try
            {
                foreach (string prefabPath in prefabPaths)
                {
                    var asset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                    if (asset == null) { report.AppendLine($"{prefabPath}\tBULUNAMADI"); continue; }
                    var watch = Stopwatch.StartNew();
                    GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
                    foreach (var composite in instance.GetComponentsInChildren<CompositeCollider2D>(true))
                        composite.GenerateGeometry();
                    var paths = instance.GetComponentsInChildren<SpikePath>(false);
                    foreach (var p in paths) p.Rebuild();
                    Physics2D.SyncTransforms();

                    PhysicsScene2D physics = scene.GetPhysicsScene2D();
                    var solids = CollectSolids(scene);
                    int warnings = 0;
                    foreach (var p in paths)
                    {
                        Result r = Scan(p, physics, solids);
                        foreach (var g in r.Groups)
                        {
                            warnings++;
                            Vector2 c = g.Center;
                            report.AppendLine($"{asset.name}\t{p.name}\t{g.Kind}\t{g.Extent:0.0}\t({c.x:0.0}, {c.y:0.0})\tUYARI\tparça={g.Fragments}");
                        }
                        if (includeAll)
                            foreach (var pocket in r.Pockets)
                            {
                                if (pocket.IsWarning || !pocket.NearBand || pocket.TouchesBorder || pocket.Extent >= RoomAuditRules.PocketMaxExtent) continue;
                                Vector2 c = pocket.Center;
                                string why = !pocket.Reachable ? "kapalı niş" : "teğet";
                                report.AppendLine($"{asset.name}\t{p.name}\t{pocket.Kind}\t{pocket.Extent:0.0}\t({c.x:0.0}, {c.y:0.0})\tELENDİ {why}");
                            }
                        report.AppendLine($"# {asset.name}\t{p.name}\t{r.Queries} sorgu\t{r.Seconds:0.00} sn");
                    }
                    report.AppendLine($"# {asset.name}\t{paths.Length} yol\t{warnings} uyarı\t{watch.Elapsed.TotalSeconds:0.00} sn");
                    UnityEngine.Object.DestroyImmediate(instance);
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
            return report.ToString();
        }
    }
}
