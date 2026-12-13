using System;
using System.Collections.Generic;
using System.Linq;
using New_Scripts.LevelChange;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Sahnelerdeki odaları listeler; ▶ ile sahneyi açar ve o odadan Play'e girer.
    /// Başlangıç odası SessionState ile LevelBootstrapper'a iletilir, sahne değiştirilmez/kaydedilmez.
    /// </summary>
    public class LevelLauncherWindow : EditorWindow
    {
        private Vector2 _scroll;
        private string _filter = "";
        private readonly HashSet<string> _collapsed = new HashSet<string>();

        [MenuItem("Tools/Seviye Başlatıcı")]
        public static void ShowWindow()
        {
            var window = GetWindow<LevelLauncherWindow>("Seviyeler");
            window.minSize = new Vector2(280, 200);
            window.Show();
        }

        private void OnEnable()
        {
            EditorSceneManager.sceneOpened += OnSceneOpened;
            EditorSceneManager.sceneSaved += OnSceneSaved;
            LevelLauncherCache.instance.UpdateFromLoadedScenes();
        }

        private void OnDisable()
        {
            EditorSceneManager.sceneOpened -= OnSceneOpened;
            EditorSceneManager.sceneSaved -= OnSceneSaved;
        }

        private void OnFocus()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode)
                LevelLauncherCache.instance.UpdateFromLoadedScenes();
        }

        private void OnSceneOpened(Scene scene, OpenSceneMode mode) { LevelLauncherCache.instance.UpdateFrom(scene); Repaint(); }
        private void OnSceneSaved(Scene scene) { LevelLauncherCache.instance.UpdateFrom(scene); Repaint(); }

        private void OnGUI()
        {
            var cache = LevelLauncherCache.instance;

            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                _filter = EditorGUILayout.TextField(_filter, EditorStyles.toolbarSearchField);
                using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                {
                    if (GUILayout.Button(new GUIContent("Tüm sahneleri tara", "Assets altındaki sahneleri sırayla açıp odalarını okur."), EditorStyles.toolbarButton, GUILayout.Width(120)))
                        ScanAllScenes();
                }
            }

            if (EditorApplication.isPlaying)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.HelpBox("Oyun çalışıyor.", MessageType.None);
                    if (GUILayout.Button("■ Durdur", GUILayout.Width(80), GUILayout.Height(38)))
                        EditorApplication.isPlaying = false;
                }
            }

            if (cache.scenes.Count == 0)
            {
                EditorGUILayout.HelpBox("Henüz oda bulunamadı. Bir oyun sahnesi aç ya da \"Tüm sahneleri tara\"ya bas.", MessageType.Info);
                return;
            }

            string activePath = SceneManager.GetActiveScene().path;
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                foreach (var scene in cache.scenes.OrderBy(s => s.path))
                    DrawScene(scene, scene.path == activePath);
            }
            EditorGUILayout.EndScrollView();
        }

        private void DrawScene(LevelLauncherCache.SceneEntry scene, bool isActive)
        {
            var rooms = scene.rooms.Where(Matches).OrderBy(r => r.id).ToList();
            if (!string.IsNullOrEmpty(_filter) && rooms.Count == 0) return;

            string sceneName = System.IO.Path.GetFileNameWithoutExtension(scene.path);
            using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
            {
                bool open = !_collapsed.Contains(scene.path);
                bool newOpen = EditorGUILayout.Foldout(open, $"{sceneName}{(isActive ? "  (açık)" : "")}   ·  {scene.rooms.Count} oda", true, EditorStyles.foldoutHeader);
                if (newOpen != open)
                {
                    if (newOpen) _collapsed.Remove(scene.path); else _collapsed.Add(scene.path);
                }
                if (GUILayout.Button(new GUIContent("▶", "Sahnenin kendi başlangıç odasıyla oyna"), GUILayout.Width(28)))
                    Launch(scene.path, null);
            }

            if (_collapsed.Contains(scene.path) && string.IsNullOrEmpty(_filter)) return;

            foreach (var room in rooms)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Space(14);
                    string label = $"{room.id,4}   {room.DisplayName}";
                    if (room.id == scene.startingRoomId) label += "   ★";
                    GUILayout.Label(new GUIContent(label, room.objectName), GUILayout.ExpandWidth(true));
                    if (GUILayout.Button(new GUIContent("▶", $"{room.DisplayName} odasından oyna"), GUILayout.Width(28)))
                        Launch(scene.path, room.id);
                }
            }
            GUILayout.Space(4);
        }

        private bool Matches(LevelLauncherCache.RoomEntry room)
        {
            if (string.IsNullOrEmpty(_filter)) return true;
            return room.DisplayName.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) >= 0
                   || room.objectName.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) >= 0
                   || room.id.ToString().Contains(_filter);
        }

        private static void Launch(string scenePath, int? roomId)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (SceneManager.GetActiveScene().path != scenePath || SceneManager.sceneCount > 1)
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            if (roomId.HasValue) SessionState.SetInt(LevelBootstrapper.EditorStartRoomKey, roomId.Value);
            else SessionState.EraseInt(LevelBootstrapper.EditorStartRoomKey);
            SessionState.EraseVector3(LevelBootstrapper.EditorStartPosKey);

            EditorApplication.isPlaying = true;
        }

        private static void ScanAllScenes()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var setup = EditorSceneManager.GetSceneManagerSetup();
            var paths = AssetDatabase.FindAssets("t:Scene", new[] { "Assets" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".unity"))
                .ToList();
            var cache = LevelLauncherCache.instance;
            try
            {
                for (int i = 0; i < paths.Count; i++)
                {
                    EditorUtility.DisplayProgressBar("Seviye Başlatıcı", paths[i], (float)i / paths.Count);
                    var scene = EditorSceneManager.OpenScene(paths[i], OpenSceneMode.Single);
                    cache.UpdateFrom(scene, save: false);
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                cache.Persist();
                if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }
    }

    /// <summary>Sahne başına oda listesi; Library'de tutulur (repoya girmez).</summary>
    [FilePath("Library/LevelLauncherCache.asset", FilePathAttribute.Location.ProjectFolder)]
    internal class LevelLauncherCache : ScriptableSingleton<LevelLauncherCache>
    {
        [Serializable]
        public class RoomEntry
        {
            public int id;
            public string title;
            public string objectName;
            public string DisplayName => string.IsNullOrWhiteSpace(title) ? objectName : title;
        }

        [Serializable]
        public class SceneEntry
        {
            public string path;
            public int startingRoomId = int.MinValue;
            public List<RoomEntry> rooms = new List<RoomEntry>();
        }

        public List<SceneEntry> scenes = new List<SceneEntry>();

        public void UpdateFromLoadedScenes()
        {
            bool changed = false;
            for (int i = 0; i < SceneManager.sceneCount; i++)
                changed |= UpdateFrom(SceneManager.GetSceneAt(i), save: false);
            if (changed) Persist();
        }

        /// <summary>Sahnede LevelBootstrapper varsa oda listesini yeniler, yoksa sahneyi listeden çıkarır.</summary>
        public bool UpdateFrom(Scene scene, bool save = true)
        {
            if (!scene.IsValid() || !scene.isLoaded || string.IsNullOrEmpty(scene.path)) return false;

            var roots = scene.GetRootGameObjects();
            var bootstrapper = roots.SelectMany(r => r.GetComponentsInChildren<LevelBootstrapper>(true)).FirstOrDefault();
            int index = scenes.FindIndex(s => s.path == scene.path);

            if (bootstrapper == null)
            {
                if (index < 0) return false;
                scenes.RemoveAt(index);
                if (save) Persist();
                return true;
            }

            var startRoom = new SerializedObject(bootstrapper).FindProperty("startingRoom").objectReferenceValue as Room;
            var entry = new SceneEntry
            {
                path = scene.path,
                startingRoomId = startRoom != null ? startRoom.RoomId : int.MinValue,
                rooms = roots.SelectMany(r => r.GetComponentsInChildren<Room>(true))
                    .Select(r => new RoomEntry { id = r.RoomId, title = r.RoomTitle, objectName = r.name })
                    .ToList()
            };

            if (index >= 0)
            {
                if (JsonUtility.ToJson(scenes[index]) == JsonUtility.ToJson(entry)) return false;
                scenes[index] = entry;
            }
            else scenes.Add(entry);

            if (save) Persist();
            return true;
        }

        public void Persist() => Save(true);
    }
}
