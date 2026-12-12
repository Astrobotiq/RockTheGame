using System.Collections.Generic;
using System.Linq;
using New_Scripts.Death;
using New_Scripts.LevelChange;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Menü "Rock The Game/Yeni oda": seçili odanın yanına RoomNew.prefab'dan yeni oda koyar
    /// (sınır kutusu, boş Tilemap'ler, tek checkpoint, sıradaki boş kimlik). docs/systems/room-transition.md.
    /// </summary>
    public class RoomCreator : EditorWindow
    {
        public const string TemplatePath = "Assets/Prefab/New/Room/RoomNew.prefab";
        private const string PrefabFolder = "Assets/Prefab/New/Room";

        // Checkpoint'in yeni odanın giriş kenarından ve tabanından uzaklığı.
        private const float CheckpointSideInset = 6f;
        private const float CheckpointHeight = 4f;

        private static readonly string[] SideNames = { "Sağ", "Sol", "Üst", "Alt" };
        private static readonly TransitionDirection[] Sides =
            { TransitionDirection.Right, TransitionDirection.Left, TransitionDirection.Up, TransitionDirection.Down };

        private Room _neighbor;
        private int _side;
        private Vector2Int _size = new Vector2Int(68, 32);
        private bool _savePrefab = true;

        [MenuItem("Rock The Game/Yeni oda")]
        public static void Open()
        {
            var window = GetWindow<RoomCreator>(true, "Yeni oda");
            window._neighbor = SelectedRoom();
        }

        private static Room SelectedRoom() =>
            Selection.activeGameObject != null ? Selection.activeGameObject.GetComponentInParent<Room>(true) : null;

        private void OnSelectionChange()
        {
            Room room = SelectedRoom();
            if (room == null) return;
            _neighbor = room;
            Repaint();
        }

        private void OnGUI()
        {
            _neighbor = (Room)EditorGUILayout.ObjectField("Komşu oda", _neighbor, typeof(Room), true);
            _side = EditorGUILayout.Popup("Hangi yanına", _side, SideNames);
            _size = EditorGUILayout.Vector2IntField("Boyut (birim)", _size);
            _savePrefab = EditorGUILayout.Toggle(
                new GUIContent("Prefab olarak kaydet", $"RoomNew.prefab variant'ı olarak {PrefabFolder} altına."), _savePrefab);

            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(_neighbor == null || _size.x < 8 || _size.y < 8 || EditorApplication.isPlaying))
            {
                if (GUILayout.Button("Oluştur", GUILayout.Height(28)))
                {
                    Room room = Create(_neighbor, Sides[_side], _size, _savePrefab ? PrefabFolder : null, out string error);
                    if (room == null) EditorUtility.DisplayDialog("Yeni oda", error, "Tamam");
                    else
                    {
                        Selection.activeGameObject = room.gameObject;
                        SceneView.lastActiveSceneView?.FrameSelected();
                    }
                }
            }
        }

        /// <summary>Odayı oluşturur. Başka odayla çakışacaksa hiçbir şey yapmadan null döner ve nedenini yazar.</summary>
        /// <param name="prefabFolder">null: oda yalnız sahnede kalır.</param>
        public static Room Create(Room neighbor, TransitionDirection side, Vector2 size, string prefabFolder, out string error)
        {
            error = null;
            if (!RoomGraph.TryPlaceBeside(neighbor.Shape, side, size, out Rect rect))
            {
                error = $"'{neighbor.name}' odasının sınır kutusu yok.";
                return null;
            }

            var rooms = FindObjectsByType<Room>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(r => r.gameObject.scene == neighbor.gameObject.scene).ToList();
            int id = RoomGraph.NextFreeId(rooms.Select(r => r.RoomId), neighbor.RoomId);

            var shape = new RoomShape(id, new List<Rect> { rect });
            var blocking = rooms.Where(r => RoomGraphValidator.OverlapDepth(shape, r.Shape) > RoomGraphValidator.MaxOverlapDepth)
                .Select(r => r.RoomId).OrderBy(i => i).ToList();
            if (blocking.Count > 0)
            {
                error = $"Orada yer yok: oda {string.Join(", ", blocking)} ile çakışıyor. Başka yan ya da daha küçük boyut dene.";
                return null;
            }

            var template = AssetDatabase.LoadAssetAtPath<GameObject>(TemplatePath);
            if (template == null)
            {
                error = $"Şablon yok: {TemplatePath}";
                return null;
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Yeni oda");
            int group = Undo.GetCurrentGroup();

            var go = (GameObject)PrefabUtility.InstantiatePrefab(template, neighbor.gameObject.scene);
            Undo.RegisterCreatedObjectUndo(go, "Yeni oda");
            go.name = $"RoomNew-{id}";
            go.transform.SetParent(neighbor.transform.parent, true);
            // Tam sayı konum: karolar komşununkiyle aynı ızgaraya oturur; kesir collider offset'inde kalır.
            go.transform.position = new Vector3(Mathf.Round(rect.center.x), Mathf.Round(rect.center.y), 0f);

            var box = go.GetComponent<BoxCollider2D>();
            Undo.RecordObject(box, "Oda sınırı");
            box.size = rect.size;
            box.offset = rect.center - (Vector2)go.transform.position;

            var room = go.GetComponent<Room>();
            Checkpoint checkpoint = StripSamples(room);
            if (checkpoint != null) checkpoint.transform.position = CheckpointPosition(rect, side);

            var so = new SerializedObject(room);
            so.FindProperty("roomId").intValue = id;
            so.FindProperty("initialCheckpoint").objectReferenceValue = checkpoint;
            so.ApplyModifiedProperties();
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(box);
            if (checkpoint != null) PrefabUtility.RecordPrefabInstancePropertyModifications(checkpoint.transform);

            if (!string.IsNullOrEmpty(prefabFolder))
            {
                string path = AssetDatabase.GenerateUniqueAssetPath($"{prefabFolder}/RoomNew-{id} Variant.prefab");
                PrefabUtility.SaveAsPrefabAssetAndConnect(go, path, InteractionMode.UserAction);
            }

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(go.scene);
            return room;
        }

        // Şablondaki örnek node'ları ve fazla checkpoint'i kaldırır; kalan checkpoint'i döndürür.
        private static Checkpoint StripSamples(Room room)
        {
            Checkpoint keep = room.GetComponentInChildren<Checkpoint>(true);
            Transform content = room.DynamicContent != null ? room.DynamicContent.transform : room.transform;
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                GameObject child = content.GetChild(i).gameObject;
                if (child.GetComponent<Grid>() != null) continue;
                if (keep != null && child == keep.gameObject) continue;
                Undo.DestroyObjectImmediate(child);
            }
            return keep;
        }

        private static Vector2 CheckpointPosition(Rect rect, TransitionDirection side)
        {
            float x;
            if (side == TransitionDirection.Right) x = rect.xMin + CheckpointSideInset;
            else if (side == TransitionDirection.Left) x = rect.xMax - CheckpointSideInset;
            else x = rect.center.x;
            return new Vector2(x, rect.yMin + CheckpointHeight);
        }
    }
}
