using System.Collections.Generic;
using System.IO;
using System.Linq;
using New_Scripts.LevelChange;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Mekanik damgaları: seçili objeleri tek prefab olarak kaydeder, odaya koyarken dış kabuğu açar (sonuç sıradan
    /// prefab örnekleri). Oda prefab'ı düzenlenirken de çalışır. Sahneyi ve damga olmayan prefab'ları kaydetmez.
    /// Belge: docs/systems/level-tools.md.
    /// </summary>
    public static class MechanicStamps
    {
        private const string UndoName = "Damga";

        /// <summary>Noktaların sınır kutusunun merkezi (damganın kökü burada durur).</summary>
        public static Vector2 CenterOf(IReadOnlyList<Vector2> points)
        {
            if (points.Count == 0) return Vector2.zero;
            Vector2 min = points[0], max = points[0];
            foreach (Vector2 p in points)
            {
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            return (min + max) * 0.5f;
        }

        [MenuItem("Rock The Game/Oda araçları/Damga olarak kaydet")]
        [MenuItem("GameObject/Rock The Game/Oda araçları/Damga olarak kaydet", false, 49)]
        private static void OpenSaveWindow() => StampNameWindow.Open();

        /// <summary>Seçimden damgaya girecek objeler: en üst seviyedeki sahne objeleri, karo katmanları hariç.</summary>
        public static GameObject[] Stampable(IEnumerable<GameObject> selection, out List<string> skipped)
        {
            var selected = new HashSet<Transform>(selection.Where(g => g != null && g.scene.IsValid()).Select(g => g.transform));
            var top = selected.Where(t => !HasAncestorIn(t.parent, selected))
                .OrderBy(t => t.GetSiblingIndex())
                .Select(t => t.gameObject)
                .ToList();

            // Mekanik prefab'ının kendi karosu (ör. SwapBlockPair) mekaniğin parçasıdır; atlanan, sahnede boyanmış karo.
            // Oda (prefab modunda kök, prefab örneği değildir) karo katmanı sayılmaz: Warnings "Room var" der.
            var tiles = top.Where(g => g.GetComponent<Grid>() != null ||
                                       g.GetComponent<Room>() == null &&
                                       !PrefabUtility.IsAnyPrefabInstanceRoot(g) && g.GetComponentInChildren<Tilemap>(true) != null)
                .ToList();
            skipped = tiles.Select(g => g.name).ToList();
            return top.Except(tiles).ToArray();
        }

        /// <summary>Kopyada boş kalacaklar (seçim dışındaki sahne objesine referans) ve damgalanan oda için uyarılar.</summary>
        public static List<string> Warnings(IReadOnlyList<GameObject> objects)
        {
            var warnings = new List<string>();
            var inside = new HashSet<Transform>(objects.Select(g => g.transform));

            foreach (Component component in objects.SelectMany(g => g.GetComponentsInChildren<Component>(true)))
            {
                if (component == null) continue;
                if (component is Room) warnings.Add($"{component.name}: damgada Room var, odanın içine oda konur.");

                var property = new SerializedObject(component).GetIterator();
                while (property.NextVisible(true))
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                    var target = property.objectReferenceValue;
                    Transform to = target is GameObject go ? go.transform : (target as Component)?.transform;
                    if (to == null || !to.gameObject.scene.IsValid() || HasAncestorIn(to, inside)) continue;
                    warnings.Add($"{component.name} ({component.GetType().Name}).{property.propertyPath} → " +
                                 $"{target.name}: seçimde değil, kopyada boş kalır.");
                }
            }
            return warnings;
        }

        private static bool HasAncestorIn(Transform t, HashSet<Transform> set)
        {
            for (; t != null; t = t.parent)
                if (set.Contains(t)) return true;
            return false;
        }

        /// <summary>
        /// Kaydetmeye engel varsa nedeni, yoksa null. <paramref name="stageRoot"/> açık prefab'ın kökü
        /// (prefab modu kapalıysa null): prefab modunda yalnız oda prefab'ında kaydedilir.
        /// </summary>
        public static string SaveBlocker(bool playing, GameObject stageRoot, int objectCount)
        {
            if (playing) return "Play sırasında damga kaydedilmez.";
            if (stageRoot != null && stageRoot.GetComponent<Room>() == null) return "Açık prefab bir oda değil, sahneye dön.";
            return objectCount == 0 ? "Damgalanacak obje seçili değil." : null;
        }

        /// <summary>
        /// Objelerin kopyalarını (iç prefab bağlantıları korunur) merkezlerine göre <paramref name="path"/> prefab'ına
        /// yazar. Sahnedeki geçici kopyalar geri alınır: sahne (ya da açık prefab) ve seçim değişmez.
        /// </summary>
        public static bool Save(GameObject[] objects, string path, out string error)
        {
            PrefabStage stage = PrefabStageUtility.GetCurrentPrefabStage();
            error = SaveBlocker(EditorApplication.isPlayingOrWillChangePlaymode,
                stage != null ? stage.prefabContentsRoot : null, objects.Length);
            if (error != null) return false;

            bool stageWasClean = stage != null && !stage.scene.isDirty;
            var selection = Selection.objects;
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();

            // Kopyalar girdi sırasıyla dönmüyor: hangisinin hangisi olduğu geçici addan okunur (geri alınır).
            var names = objects.Select(g => g.name).ToArray();
            for (int i = 0; i < objects.Length; i++)
            {
                Undo.RecordObject(objects[i], UndoName);
                objects[i].name = $"{i}|";
            }
            var copies = GameObjectUtility.DuplicateGameObjects(objects)
                .OrderBy(c => int.Parse(c.name.Substring(0, c.name.IndexOf('|'))))
                .ToArray();
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            // Prefab modunda kök de açık prefab'ın sahnesinde olmalı (kopyalar sahneler arası taşınmaz).
            if (stage != null) StageUtility.PlaceGameObjectInCurrentStage(root);
            Undo.RegisterCreatedObjectUndo(root, UndoName);
            root.transform.position = CenterOf(objects.Select(g => (Vector2)g.transform.position).ToList());
            for (int i = 0; i < copies.Length; i++)
            {
                copies[i].name = names[i];
                Undo.SetTransformParent(copies[i].transform, root.transform, UndoName);
            }

            CreateFolders(Path.GetDirectoryName(path).Replace('\\', '/'));
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);

            Undo.RevertAllDownToGroup(group);
            // Geçici kopyalar geri alındı: açık prefab kirli görünmesin (Auto Save boşuna yazmasın).
            if (stageWasClean) stage.ClearDirtiness();
            Selection.objects = selection;
            if (!saved) error = $"Kaydedilemedi: {path}";
            return saved;
        }

        private static void CreateFolders(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            CreateFolders(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        /// <summary>
        /// Damgayı <see cref="MechanicPalette.Place"/> kuralıyla koyar, dış kabuğunu açar, çocukları oda ebeveynine
        /// taşır ve boş kökü siler; tek Undo adımı. Konan objeleri döner (seçili kalırlar), koyamazsa null.
        /// </summary>
        public static GameObject[] Place(GameObject prefab, Vector2 point, out string error)
        {
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();

            GameObject root = MechanicPalette.Place(prefab, point, out error);
            if (root == null) return null;

            PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.OutermostRoot, InteractionMode.UserAction);
            Transform parent = root.transform.parent;
            var children = root.transform.Cast<Transform>().ToList();
            foreach (Transform child in children) Undo.SetTransformParent(child, parent, UndoName);
            Undo.DestroyObjectImmediate(root);

            var placed = children.Select(c => c.gameObject).ToArray();
            Selection.objects = placed;
            Undo.SetCurrentGroupName(UndoName);
            Undo.CollapseUndoOperations(group);
            return placed;
        }
    }

    /// <summary>"Damga olarak kaydet" ad penceresi.</summary>
    public class StampNameWindow : EditorWindow
    {
        private string _name = "";

        public static void Open() => GetWindow<StampNameWindow>(true, "Damga olarak kaydet").ShowUtility();

        private void OnSelectionChange() => Repaint();

        private void OnGUI()
        {
            GameObject[] objects = MechanicStamps.Stampable(Selection.gameObjects, out var skipped);
            EditorGUILayout.LabelField($"Seçili obje: {objects.Length}");
            _name = EditorGUILayout.TextField("Damga adı", _name);

            if (skipped.Count > 0)
                EditorGUILayout.HelpBox($"Karo katmanı damgalanmaz: {string.Join(", ", skipped)}", MessageType.Info);
            var warnings = MechanicStamps.Warnings(objects);
            if (warnings.Count > 0)
                EditorGUILayout.HelpBox(string.Join("\n", warnings), MessageType.Warning);

            string name = _name.Trim();
            bool valid = name.Length > 0 && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
            using (new EditorGUI.DisabledScope(!valid || objects.Length == 0))
            {
                if (!GUILayout.Button("Kaydet")) return;
            }

            string path = $"{MechanicPaletteCatalog.StampsFolder}{name}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null &&
                !EditorUtility.DisplayDialog("Damga olarak kaydet", $"\"{name}\" damgası var, üzerine yazılsın mı?", "Üzerine yaz", "Vazgeç"))
                GUIUtility.ExitGUI();

            if (MechanicStamps.Save(objects, path, out string error))
            {
                foreach (string warning in warnings) Debug.LogWarning($"Damga {name}: {warning}");
                Debug.Log($"Damga kaydedildi: {path}", AssetDatabase.LoadAssetAtPath<GameObject>(path));
                Close();
            }
            else
            {
                Debug.LogWarning($"Damga: {error}");
                ShowNotification(new GUIContent(error));
            }
            GUIUtility.ExitGUI();
        }
    }
}
