using System.Collections.Generic;
using System.Linq;
using New_Scripts.Death;
using New_Scripts.LevelChange;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.ShortcutManagement;
using UnityEngine;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Sahnedeki noktadan (ya da seçili checkpoint'ten) Play'e girer: Scene view sağ tık menüsü ve Shift+P.
    /// Nokta SessionState ile LevelBootstrapper'a iletilir; sahne değiştirilmez, kaydedilmez.
    /// Belge: docs/systems/level-tools.md.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayFromHere
    {
        // Unity'nin Scene view sağ tık menüsü CONTEXT/GameObjectToolContext öğelerini kendisi ekler.
        private const string MousePath = "CONTEXT/GameObjectToolContext/Rock The Game/Oda araçları/Buradan oyna";
        private const string CheckpointPath = "CONTEXT/GameObjectToolContext/Rock The Game/Oda araçları/Seçili checkpoint'ten oyna";

        private static Vector2? _mouse;       // farenin Scene view'daki son dünya konumu (kısayol)
        private static Vector2? _rightClick;  // menüyü açan sağ tıkın dünya konumu (menü açıkken fare başka yerde)

        static PlayFromHere() => SceneView.duringSceneGui += TrackMouse;

        private static void TrackMouse(SceneView view)
        {
            Event e = Event.current;
            // rawType: sağ tık menü kısayolu olayı tüketmiş olabilir.
            bool rightDown = e.rawType == EventType.MouseDown && e.button == 1;
            if (!rightDown && e.type != EventType.MouseMove && e.type != EventType.MouseDrag && e.type != EventType.KeyDown) return;

            Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
            if (!new Plane(Vector3.forward, Vector3.zero).Raycast(ray, out float distance)) return;

            _mouse = ray.GetPoint(distance);
            if (rightDown) _rightClick = _mouse;
        }

        [MenuItem(MousePath)]
        private static void PlayFromMouse() => Play(_rightClick);

        [MenuItem(MousePath, true)]
        private static bool CanPlayFromMouse() => SelectedCheckpoint() == null;

        [MenuItem(CheckpointPath)]
        private static void PlayFromCheckpoint() => Play(null);

        [MenuItem(CheckpointPath, true)]
        private static bool CanPlayFromCheckpoint() => SelectedCheckpoint() != null;

        [Shortcut("Rock The Game/Buradan oyna", typeof(SceneView), KeyCode.P, ShortcutModifiers.Shift)]
        private static void PlayShortcut() => Play(_mouse);

        private static Checkpoint SelectedCheckpoint()
        {
            var active = Selection.activeGameObject;
            if (active != null && active.scene.IsValid() && active.TryGetComponent(out Checkpoint checkpoint)) return checkpoint;
            return Selection.gameObjects.Where(g => g.scene.IsValid())
                .Select(g => g.GetComponent<Checkpoint>())
                .FirstOrDefault(c => c != null);
        }

        private static void Play(Vector2? mouse)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorUtility.scriptCompilationFailed)
            {
                Debug.LogWarning("Buradan oyna: derleme hatası var, Play'e girilemiyor.");
                return;
            }
            if (PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                Debug.LogWarning("Buradan oyna: prefab düzenleme açıkken çalışmaz, sahneye dön.");
                return;
            }
            if (Object.FindFirstObjectByType<LevelBootstrapper>() == null)
            {
                Debug.LogWarning("Buradan oyna: açık sahnede LevelBootstrapper yok.");
                return;
            }

            Checkpoint checkpoint = SelectedCheckpoint();
            Vector2? checkpointPos = checkpoint != null ? (Vector2?)checkpoint.transform.position : null;
            if (!PlayFromHereLogic.TryResolve(checkpointPos, mouse, SceneShapes(), out Vector2 start))
            {
                Debug.LogWarning(checkpointPos.HasValue || mouse.HasValue
                    ? $"Buradan oyna: {start} hiçbir odanın içinde değil."
                    : "Buradan oyna: fare konumu yok, imleci Scene view'da gezdir.");
                return;
            }

            SessionState.EraseInt(LevelBootstrapper.EditorStartRoomKey);
            SessionState.SetVector3(LevelBootstrapper.EditorStartPosKey, start);
            EditorApplication.isPlaying = true;
        }

        private static List<RoomShape> SceneShapes()
        {
            return Object.FindObjectsByType<Room>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Select(r => r.Shape)
                .Where(s => s.Areas.Count > 0)
                .ToList();
        }
    }
}
