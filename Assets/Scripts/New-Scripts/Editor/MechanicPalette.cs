using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using New_Scripts.LevelChange;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Mekanik prefab'larını küçük resimlerinden odaya koyan pencere: Scene view'un ortasındaki noktayı içeren
    /// odanın DynamicContent'i altına. Oda prefab'ı düzenlenirken açık prefab'ın içine koyar. Tek Undo adımı;
    /// sahneyi ve prefab'ı kaydetmez.
    /// Belge: docs/systems/level-tools.md.
    /// </summary>
    public class MechanicPalette : EditorWindow
    {
        private const string Title = "Mekanik paleti";
        private const string RecentKey = "RockTheGame.MechanicPalette.Recent";
        private const string OpenKey = "RockTheGame.MechanicPalette.Open.";
        private const float CellWidth = 96f;
        private const float CellHeight = 100f;

        private IReadOnlyList<(string group, IReadOnlyList<string> paths)> _groups;
        private List<string> _recent = new List<string>();
        private string _search = "";
        private Vector2 _scroll;
        private GUIStyle _cell;

        [MenuItem("Rock The Game/Oda araçları/Mekanik paleti")]
        public static void Open() => GetWindow<MechanicPalette>(Title);

        private void OnEnable()
        {
            AssetPreview.SetPreviewTextureCacheSize(256);
            _recent = EditorPrefs.GetString(RecentKey, "").Split('\n').Where(p => p.Length > 0).ToList();
            Reload();
        }

        private void OnProjectChange()
        {
            Reload();
            Repaint();
        }

        private void Reload()
        {
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { MechanicPaletteCatalog.Root.TrimEnd('/') })
                .Select(AssetDatabase.GUIDToAssetPath);
            _groups = MechanicPaletteCatalog.Group(paths);
        }

        // Küçük resimler arka planda üretilir; bitene kadar yeniden çiz.
        private void OnInspectorUpdate()
        {
            if (AssetPreview.IsLoadingAssetPreviews()) Repaint();
        }

        private void OnGUI()
        {
            _cell ??= new GUIStyle(GUI.skin.button)
                { imagePosition = ImagePosition.ImageAbove, fontSize = 9, wordWrap = true };

            _search = EditorGUILayout.TextField(_search, EditorStyles.toolbarSearchField);
            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            // Silinmiş ya da taşınmış prefab'lar gösterilmez.
            var listed = new HashSet<string>(_groups.SelectMany(g => g.paths));
            DrawGroup("Son kullanılanlar", _recent.Where(listed.Contains));
            foreach (var (group, paths) in _groups) DrawGroup(group, paths);

            EditorGUILayout.EndScrollView();
        }

        private void DrawGroup(string title, IEnumerable<string> paths)
        {
            var shown = paths.Where(p => MechanicPaletteCatalog.Matches(p, _search)).ToList();
            if (shown.Count == 0) return;

            if (!DrawHeader(title)) return;
            int columns = Mathf.Max(1, Mathf.FloorToInt((position.width - 20f) / CellWidth));
            for (int i = 0; i < shown.Count; i += columns)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    for (int j = i; j < Mathf.Min(i + columns, shown.Count); j++) DrawButton(shown[j]);
                    GUILayout.FlexibleSpace();
                }
            }
        }

        /// <summary>
        /// Grup başlığı; grubun içeriği çizilecekse true. Yalnız Bauhaus grupları açılıp kapanır (arka plan kapalı
        /// başlar); arama sırasında hepsi açıktır.
        /// </summary>
        private bool DrawHeader(string title)
        {
            bool background = title == MechanicPaletteCatalog.BackgroundGroup;
            if (!string.IsNullOrWhiteSpace(_search) || !background && title != MechanicPaletteCatalog.BlocksGroup)
            {
                EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
                return true;
            }

            bool open = EditorPrefs.GetBool(OpenKey + title, !background);
            bool next = EditorGUILayout.Foldout(open, title, true, EditorStyles.foldoutHeader);
            if (next != open) EditorPrefs.SetBool(OpenKey + title, next);
            return next;
        }

        private void DrawButton(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) return;

            Texture image = AssetPreview.GetAssetPreview(prefab);
            if (image == null) image = AssetPreview.GetMiniThumbnail(prefab);
            var content = new GUIContent(Path.GetFileNameWithoutExtension(path), image, path);
            if (GUILayout.Button(content, _cell, GUILayout.Width(CellWidth - 4f), GUILayout.Height(CellHeight)))
                // Yerleştirme listeyi (son kullanılanlar) değiştirir: çizim bittikten sonra yap.
                EditorApplication.delayCall += () => PlaceAtViewCenter(prefab);
        }

        private void PlaceAtViewCenter(GameObject prefab)
        {
            SceneView view = SceneView.lastActiveSceneView;
            GameObject placed = null;
            string error = "Açık bir Scene view yok.";
            if (view != null)
                placed = MechanicPaletteCatalog.IsStamp(AssetDatabase.GetAssetPath(prefab))
                    ? MechanicStamps.Place(prefab, view.pivot, out error)?.FirstOrDefault()
                    : Place(prefab, view.pivot, out error);

            if (placed == null)
            {
                Debug.LogWarning($"{Title}: {error}");
                ShowNotification(new GUIContent(error));
                return;
            }

            _recent = MechanicPaletteCatalog.PushRecent(_recent, AssetDatabase.GetAssetPath(prefab));
            EditorPrefs.SetString(RecentKey, string.Join("\n", _recent));
            Repaint();
        }

        /// <summary>
        /// Prefab'ı yarım birime yuvarlanmış <paramref name="point"/> noktasına, o noktayı içeren odanın
        /// DynamicContent'i (yoksa oda kökü) altına bağlantılı örnek olarak koyar, seçer; tek Undo adımı.
        /// Prefab düzenlemede hedef açık prefab'ın kökündeki odadır (<see cref="TryGetStageTarget"/>).
        /// Nokta odada değilse ya da Play'de hiçbir şey yapmadan null döner ve nedenini yazar.
        /// </summary>
        public static GameObject Place(GameObject prefab, Vector2 point, out string error)
        {
            error = null;
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                error = "Play sırasında yerleştirilmez (çıkınca kaybolur).";
                return null;
            }

            Vector2 snapped = MechanicPaletteCatalog.SnapToHalf(point);
            Transform parent;
            PrefabStage stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null)
            {
                if (!TryGetStageTarget(stage.prefabContentsRoot, snapped, out parent, out error)) return null;
            }
            else
            {
                Room room = FindRoom(snapped);
                if (room == null)
                {
                    error = $"{snapped} hiçbir odanın içinde değil.";
                    return null;
                }
                parent = ContentParent(room);
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName(Title);
            int group = Undo.GetCurrentGroup();

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            Undo.RegisterCreatedObjectUndo(go, Title);
            go.transform.position = new Vector3(snapped.x, snapped.y, go.transform.position.z);
            Selection.activeGameObject = go;

            Undo.CollapseUndoOperations(group);
            return go;
        }

        /// <summary>
        /// Prefab düzenlemede yerleştirme hedefi: açık prefab'ın kökü bir oda ve <paramref name="point"/> o odanın
        /// sınırı içindeyse DynamicContent'i (yoksa oda kökü). RoomManager aranmaz.
        /// </summary>
        public static bool TryGetStageTarget(GameObject prefabRoot, Vector2 point, out Transform parent, out string error)
        {
            parent = null;
            error = null;
            if (!prefabRoot.TryGetComponent(out Room room))
                error = "Açık prefab bir oda değil, sahneye dön.";
            else if (!RoomGraph.Contains(room.Shape, point))
                error = $"{point} açık odanın ({room.name}) sınırı dışında.";
            else
                parent = ContentParent(room);
            return error == null;
        }

        private static Transform ContentParent(Room room) =>
            room.DynamicContent != null ? room.DynamicContent.transform : room.transform;

        private static Room FindRoom(Vector2 point)
        {
            var rooms = FindObjectsByType<Room>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var shapes = Array.ConvertAll(rooms, r => r.Shape);
            int? id = RoomGraph.FindContaining(shapes, point);
            if (id == null) return null;
            // Kimlik tekrar ediyor olabilir (denetim uyarır): o kimlikli odalardan noktayı içeren.
            return rooms.Where((r, i) => shapes[i].Id == id && RoomGraph.Contains(shapes[i], point)).First();
        }
    }
}
