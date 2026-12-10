using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Projedeki tüm sahneleri tek listede gösterir: Favoriler, Son açılanlar, Build Settings, Diğer.
    /// Tıkla = sahneyi aç (kaydetme sorulur), "+" = ek (additive) aç, ☆ = favori.
    /// Arama kutusunda Enter ilk eşleşeni açar. Kısayol: Ctrl+Alt+S (Shortcut Manager'dan değiştirilebilir).
    /// Favori/son açılan listesi EditorPrefs'te GUID ile tutulur, repoya girmez.
    /// </summary>
    public class SceneSwitcherWindow : EditorWindow
    {
        private const string FavoritesKey = "RockTheGame.SceneSwitcher.Favorites";
        private const string SearchControl = "SceneSwitcherSearch";

        private string _filter = "";
        private Vector2 _scroll;
        private bool _focusSearch = true;
        private List<string> _allPaths;

        [MenuItem("Tools/Sahne Değiştirici %&s")]
        public static void ShowWindow()
        {
            var window = GetWindow<SceneSwitcherWindow>("Sahneler");
            window.minSize = new Vector2(240, 200);
            window._focusSearch = true;
            window.Show();
        }

        private void OnEnable()
        {
            EditorApplication.projectChanged += RefreshPaths;
            EditorSceneManager.sceneOpened += OnSceneOpened;
            RefreshPaths();
        }

        private void OnDisable()
        {
            EditorApplication.projectChanged -= RefreshPaths;
            EditorSceneManager.sceneOpened -= OnSceneOpened;
        }

        private void OnSceneOpened(Scene scene, OpenSceneMode mode) => Repaint();

        private void RefreshPaths()
        {
            _allPaths = AssetDatabase.FindAssets("t:Scene", new[] { "Assets" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".unity"))
                .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                .ToList();
            Repaint();
        }

        private void OnGUI()
        {
            if (_allPaths == null) RefreshPaths();

            var favorites = GuidsToPaths(LoadGuids(FavoritesKey));
            var recent = GuidsToPaths(SceneSwitcherRecent.Load()).Except(favorites).ToList();
            var build = EditorBuildSettings.scenes.Select(s => s.path)
                .Where(p => !string.IsNullOrEmpty(p) && File.Exists(p))
                .Except(favorites).Except(recent).ToList();
            var others = _allPaths.Except(favorites).Except(recent).Except(build).ToList();

            DrawToolbar(favorites, recent, build, others);

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                DrawSection("Favoriler", favorites, favorites);
                DrawSection("Son açılanlar", recent, favorites);
                DrawSection("Build Settings", build, favorites);
                DrawSection("Diğer", others, favorites);
            }
            EditorGUILayout.EndScrollView();
        }

        private void DrawToolbar(params List<string>[] sections)
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                // Enter: arama kutusundayken ilk eşleşeni aç.
                var e = Event.current;
                if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
                    && GUI.GetNameOfFocusedControl() == SearchControl && !string.IsNullOrEmpty(_filter))
                {
                    var first = sections.SelectMany(s => s).FirstOrDefault(Matches);
                    if (first != null)
                    {
                        e.Use();
                        OpenScene(first, OpenSceneMode.Single);
                        GUIUtility.ExitGUI();
                    }
                }

                GUI.SetNextControlName(SearchControl);
                _filter = EditorGUILayout.TextField(_filter, EditorStyles.toolbarSearchField);
                if (_focusSearch && e.type == EventType.Repaint)
                {
                    EditorGUI.FocusTextInControl(SearchControl);
                    _focusSearch = false;
                }

                if (GUILayout.Button(new GUIContent("↻", "Sahne listesini yenile"), EditorStyles.toolbarButton, GUILayout.Width(24)))
                    RefreshPaths();
            }

            if (EditorApplication.isPlaying)
                EditorGUILayout.HelpBox("Oyun çalışıyor; sahne değiştirmek için durdur.", MessageType.None);
        }

        private void DrawSection(string title, List<string> paths, List<string> favorites)
        {
            var shown = paths.Where(Matches).ToList();
            if (shown.Count == 0) return;

            GUILayout.Label(title, EditorStyles.boldLabel);
            string activePath = SceneManager.GetActiveScene().path;

            foreach (var path in shown)
            {
                bool isFavorite = favorites.Contains(path);
                bool isLoaded = SceneManager.GetSceneByPath(path).isLoaded;
                string name = Path.GetFileNameWithoutExtension(path);
                string folder = Path.GetDirectoryName(path)?.Replace('\\', '/');

                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button(new GUIContent(isFavorite ? "★" : "☆", isFavorite ? "Favorilerden çıkar" : "Favorilere ekle"),
                            EditorStyles.label, GUILayout.Width(18)))
                        ToggleFavorite(path);

                    var style = path == activePath ? EditorStyles.boldLabel : EditorStyles.label;
                    var label = new GUIContent(isLoaded ? $"{name}  ●" : name, path);
                    if (GUILayout.Button(label, style, GUILayout.ExpandWidth(true)))
                    {
                        if (Event.current.button == 1) EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<SceneAsset>(path));
                        else OpenScene(path, OpenSceneMode.Single);
                        GUIUtility.ExitGUI();
                    }

                    GUILayout.Label(folder, EditorStyles.miniLabel, GUILayout.MaxWidth(160));

                    using (new EditorGUI.DisabledScope(isLoaded))
                    {
                        if (GUILayout.Button(new GUIContent("+", "Ek sahne olarak aç (additive)"), EditorStyles.miniButton, GUILayout.Width(22)))
                        {
                            OpenScene(path, OpenSceneMode.Additive);
                            GUIUtility.ExitGUI();
                        }
                    }
                }
            }
            GUILayout.Space(6);
        }

        private bool Matches(string path)
        {
            if (string.IsNullOrEmpty(_filter)) return true;
            return path.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void OpenScene(string path, OpenSceneMode mode)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (mode == OpenSceneMode.Single && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(path, mode);
        }

        private static void ToggleFavorite(string path)
        {
            string guid = AssetDatabase.AssetPathToGUID(path);
            var guids = LoadGuids(FavoritesKey);
            if (!guids.Remove(guid)) guids.Add(guid);
            SaveGuids(FavoritesKey, guids);
        }

        internal static List<string> LoadGuids(string key) =>
            EditorPrefs.GetString(key, "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).ToList();

        internal static void SaveGuids(string key, List<string> guids) =>
            EditorPrefs.SetString(key, string.Join(";", guids));

        private static List<string> GuidsToPaths(IEnumerable<string> guids) =>
            guids.Select(AssetDatabase.GUIDToAssetPath).Where(p => !string.IsNullOrEmpty(p) && File.Exists(p)).ToList();
    }

    /// <summary>Editörde açılan sahneleri (pencere kapalıyken de) en yeni başta olacak şekilde kaydeder.</summary>
    [InitializeOnLoad]
    internal static class SceneSwitcherRecent
    {
        private const string Key = "RockTheGame.SceneSwitcher.Recent";
        private const int MaxCount = 6;

        static SceneSwitcherRecent()
        {
            EditorSceneManager.sceneOpened += (scene, _) => Push(scene.path);
        }

        public static List<string> Load() => SceneSwitcherWindow.LoadGuids(Key);

        private static void Push(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            string guid = AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(guid)) return;

            var guids = Load();
            guids.Remove(guid);
            guids.Insert(0, guid);
            if (guids.Count > MaxCount) guids.RemoveRange(MaxCount, guids.Count - MaxCount);
            SceneSwitcherWindow.SaveGuids(Key, guids);
        }
    }
}
