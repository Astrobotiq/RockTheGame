using System.Collections.Generic;
using New_Scripts.Death;
using New_Scripts.LevelChange;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Duvar şeklinin editör mantığı (SZ6): odanın Ground'unu bulma, yola oturan diken yolu oluşturma, "Duvara yeniden otur"
    /// ve tutamaç/gizmo için dış hat görünümü. Saf hesaplar <see cref="SpikeSurfaceMath"/>'te; burada Unity nesneleri var.
    /// Hücre uzayı = Tilemap'in hücre koordinatları (hücre 1×1), yerel uzay = SpikePath transform'u.
    /// </summary>
    public static class SpikeSurfaceEditing
    {
        public const float DefaultLength = 3f;
        /// <summary>Tutamak bir köşeye bu kadar yaklaşınca köşeye çekilir (birim).</summary>
        public const float CornerPull = 0.35f;
        /// <summary>Yeniden oturmada kayıtlı uç dış hattan bundan uzaktaysa yapışma reddedilir.</summary>
        public const float MaxResitDistance = 0.75f;

        private const string GroundName = "Ground";
        private const string DynamicContentName = "DynamicContent";
        private const string PrefabPath = "Assets/Prefab/New/Death/SpikePath.prefab";

        // ---- Ground bulma ----

        /// <summary>
        /// Odanın Ground Tilemap'i: bağlamın (seçili obje) odasından; yoksa sahnedeki (ya da prefab sahnesindeki) tek oda,
        /// referans noktasını kapsayan oda ya da tek Ground. Bulamazsa null ve açık bir hata iletisi.
        /// </summary>
        public static Tilemap FindGround(GameObject context, Vector2 reference, out string error)
        {
            error = null;
            Room room = context != null ? context.GetComponentInParent<Room>(true) : null;
            if (room == null)
            {
                List<Room> rooms = StageRooms(context);
                if (rooms.Count == 1) room = rooms[0];
                else if (rooms.Count > 1) room = RoomContaining(rooms, reference);
            }

            if (room != null)
            {
                Tilemap ground = GroundIn(room.transform);
                if (ground != null) return ground;
                error = $"{room.name} odasında \"{GroundName}\" adlı Tilemap yok.";
                return null;
            }

            var all = new List<Tilemap>();
            foreach (Tilemap t in StageHandleOf(context).FindComponentsOfType<Tilemap>())
                if (t.name == GroundName) all.Add(t);
            if (all.Count == 1) return all[0];

            error = all.Count == 0
                ? $"Sahnede \"{GroundName}\" adlı Tilemap bulunamadı. Bir oda ya da onun içinden bir obje seç."
                : $"Sahnede {all.Count} tane \"{GroundName}\" var; hangi oda olduğunu seçerek belirt.";
            return null;
        }

        private static StageHandle StageHandleOf(GameObject context) =>
            context != null ? StageUtility.GetStageHandle(context) : StageUtility.GetCurrentStageHandle();

        private static List<Room> StageRooms(GameObject context)
        {
            var rooms = new List<Room>();
            foreach (Room r in StageHandleOf(context).FindComponentsOfType<Room>()) rooms.Add(r);
            return rooms;
        }

        private static Room RoomContaining(List<Room> rooms, Vector2 reference)
        {
            foreach (Room r in rooms)
            {
                if (r.TryGetComponent(out BoxCollider2D box) && box.bounds.Contains(new Vector3(reference.x, reference.y, box.bounds.center.z)))
                    return r;
            }
            return null;
        }

        private static Tilemap GroundIn(Transform root)
        {
            foreach (Tilemap t in root.GetComponentsInChildren<Tilemap>(true))
                if (t.name == GroundName) return t;
            return null;
        }

        // ---- oluşturma ----

        /// <summary>
        /// <paramref name="worldReference"/>'a en yakın yüze, yürüyüş yönünde <see cref="DefaultLength"/> boyunda Duvar diken yolu koyar
        /// (SpikePath prefab'ından, odanın DynamicContent'i altına). Undo kaydı yapılır. Başarısızlıkta null.
        /// </summary>
        public static SpikePath Create(Tilemap ground, Vector2 worldReference, out string error)
        {
            error = null;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                error = $"{PrefabPath} bulunamadı.";
                return null;
            }

            SurfaceOutline outline = SpikeSurfaceMath.BuildOutline(SpikePath.CollectCells(ground));
            Vector2 cellRef = worldReference - (Vector2)ground.CellToWorld(Vector3Int.zero);
            if (!SpikeSurfaceMath.TrySnap(outline, cellRef, out SurfacePoint from))
            {
                error = $"{ground.name} boş: yola oturacak karo yok.";
                return null;
            }

            SurfaceLoop loop = outline.Loops[from.Loop];
            bool closed = loop.Length <= DefaultLength;
            Vector2 endCell = SpikeSurfaceMath.PointAt(loop, from.S + DefaultLength);

            Transform parent = SpikeParent(ground);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            Undo.RegisterCreatedObjectUndo(go, "Diken Yolu (Duvar)");
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            GameObjectUtility.EnsureUniqueNameForSibling(go);

            var path = go.GetComponent<SpikePath>();
            path.shape = SpikePathShape.Surface;
            path.surfaceTilemap = ground;
            path.surfaceForward = true;
            path.surfaceClosed = closed;
            Vector2 offset = CellOffset(path);
            path.surfaceStart = from.Position + offset;
            path.surfaceEnd = endCell + offset;
            path.Rebuild();
            EditorUtility.SetDirty(path);
            PrefabUtility.RecordPrefabInstancePropertyModifications(path);
            return path;
        }

        private static Transform SpikeParent(Tilemap ground)
        {
            Room room = ground.GetComponentInParent<Room>(true);
            if (room == null) return ground.transform.root;
            Transform dynamic = room.transform.Find(DynamicContentName);
            return dynamic != null ? dynamic : room.transform;
        }

        /// <summary>Hücre uzayının SpikePath yerel uzayındaki kayması (bileşenin dış hattı yerleştirirken kullandığı).</summary>
        public static Vector2 CellOffset(SpikePath path) =>
            path.transform.InverseTransformPoint(path.surfaceTilemap.CellToWorld(Vector3Int.zero));

        // ---- duvara yeniden otur ----

        /// <summary>
        /// Karo değiştiyse dış hattı Tilemap'ten yeniden çıkarır, iki ucu güncel dış hatta yeniden yapıştırır.
        /// Tilemap atanmamışsa odanın Ground'unu bulup atar. Yapışamazsa hiçbir şey değişmez ve neden döner.
        /// </summary>
        public static bool Resit(SpikePath path, out string message)
        {
            Tilemap tilemap = path.surfaceTilemap;
            if (tilemap == null)
            {
                tilemap = FindGround(path.gameObject, path.transform.position, out message);
                if (tilemap == null) return false;
            }

            SurfaceOutline outline = SpikeSurfaceMath.BuildOutline(SpikePath.CollectCells(tilemap));
            Vector2 offset = path.transform.InverseTransformPoint(tilemap.CellToWorld(Vector3Int.zero));
            if (!SpikeSurfaceMath.TryResit(outline, path.surfaceStart - offset, path.surfaceEnd - offset, path.surfaceClosed,
                    MaxResitDistance, out SurfacePoint from, out SurfacePoint to, out message))
                return false;

            Undo.RecordObject(path, "Duvara yeniden otur");
            path.surfaceTilemap = tilemap;
            path.surfaceStart = from.Position + offset;
            if (!path.surfaceClosed) path.surfaceEnd = to.Position + offset;
            path.Rebuild();
            EditorUtility.SetDirty(path);
            PrefabUtility.RecordPrefabInstancePropertyModifications(path);
            message = "Dış hat yeniden çıkarıldı, uçlar yapıştırıldı.";
            return true;
        }

        // ---- tutamak ve gizmo görünümü ----

        /// <summary>Bir Duvar yolunun dış hattı ve uçları. Tutamaçlar ve çıplak yüz gizmosu bunu okur.</summary>
        public sealed class View
        {
            public SurfaceOutline Outline;
            public SurfacePath Path;
            public SurfacePoint From, To;
            public Vector2 Offset;
            public SurfaceEndKind StartKind, EndKind;
            /// <summary>Uçtan sonra aynı yüzde köşeye kalan çıplak uzaklık (0 = köşede; ≥ 1 = cep değil).</summary>
            public float StartBare, EndBare;

            public bool HasPocketAtStart => SpikeSurfaceMath.IsPocket(StartBare);
            public bool HasPocketAtEnd => SpikeSurfaceMath.IsPocket(EndBare);
        }

        private struct Stamp
        {
            public int Tilemap;
            public Vector2 Start, End, Offset;
            public bool Forward, Closed;
        }

        private static readonly Dictionary<int, (Stamp stamp, View view)> Cache = new Dictionary<int, (Stamp, View)>();

        [InitializeOnLoadMethod]
        private static void Init()
        {
            Tilemap.tilemapTileChanged -= OnTilesChanged;
            Tilemap.tilemapTileChanged += OnTilesChanged;
        }

        private static void OnTilesChanged(Tilemap tilemap, Tilemap.SyncTile[] tiles) => Cache.Clear();

        /// <summary>Önbellekli görünüm; Tilemap yoksa, boşsa ya da uçlar çıkarılamıyorsa null.</summary>
        public static View GetView(SpikePath path)
        {
            if (path.shape != SpikePathShape.Surface || path.surfaceTilemap == null) return null;

            var stamp = new Stamp
            {
                Tilemap = path.surfaceTilemap.GetInstanceID(),
                Start = path.surfaceStart,
                End = path.surfaceEnd,
                Offset = CellOffset(path),
                Forward = path.surfaceForward,
                Closed = path.surfaceClosed
            };
            int id = path.GetInstanceID();
            if (Cache.TryGetValue(id, out var cached) && cached.stamp.Equals(stamp)) return cached.view;

            View view = BuildView(path, stamp);
            Cache[id] = (stamp, view);
            return view;
        }

        private static View BuildView(SpikePath path, Stamp stamp)
        {
            SurfaceOutline outline = SpikeSurfaceMath.BuildOutline(SpikePath.CollectCells(path.surfaceTilemap));
            if (!SpikeSurfaceMath.TrySnap(outline, stamp.Start - stamp.Offset, out SurfacePoint from)) return null;

            var view = new View { Outline = outline, From = from, To = from, Offset = stamp.Offset };
            SurfaceLoop loop = outline.Loops[from.Loop];
            if (stamp.Closed)
            {
                view.Path = SpikeSurfaceMath.TraceClosed(outline, from, stamp.Forward);
                return view;
            }

            if (!SpikeSurfaceMath.TrySnap(outline, stamp.End - stamp.Offset, out SurfacePoint to, 0f, from.Loop)) return null;
            view.To = to;
            view.Path = SpikeSurfaceMath.Trace(outline, from, to, stamp.Forward);
            view.StartKind = SpikeSurfaceMath.ClassifyEnd(view.Path, false);
            view.EndKind = SpikeSurfaceMath.ClassifyEnd(view.Path, true);
            // Yürüyüş yönü s'nin artış yönüyse bitişten sonrası artar, başlangıçtan öncesi azalır.
            view.StartBare = SpikeSurfaceMath.DistanceToNextCorner(loop, from.S, !stamp.Forward);
            view.EndBare = SpikeSurfaceMath.DistanceToNextCorner(loop, to.S, stamp.Forward);
            return view;
        }

        public static string EndKindLabel(SurfaceEndKind kind)
        {
            switch (kind)
            {
                case SurfaceEndKind.OuterCorner: return "dış köşe";
                case SurfaceEndKind.Wall: return "duvar";
                case SurfaceEndKind.Face: return "yüz";
                default: return "";
            }
        }
    }
}
