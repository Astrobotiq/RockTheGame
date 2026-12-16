using System.Collections.Generic;
using System.Linq;
using New_Scripts.LevelChange;
using New_Scripts.Platform;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Zaman kaydırıcının platform tarafı: Scene view'un ortasındaki odadaki her <see cref="PlatformController"/> için
    /// <see cref="ClockDropPreview.Time"/> anındaki hayalet ve bir tam devrin yol çizgisi. Konum oyunla aynı eşlemeden
    /// (<see cref="PlatformController.EvaluatePosition"/>) okunur. Yalnız çizer, sahneye dokunmaz.
    /// Belge: docs/systems/level-tools.md.
    /// </summary>
    [InitializeOnLoad]
    public static class PlatformMotionPreview
    {
        private const float GhostAlpha = 0.65f;
        private const float LineWidth = 4f;
        private const float CasingExtra = 2.5f;
        private const float MarkRadius = 0.25f;
        private const int PathSamples = 96;

        private static readonly Color Cobalt = new Color32(0x23, 0x43, 0xC8, 0xFF);
        private static readonly Color Casing = new Color(1f, 1f, 1f, 0.7f);

        private static readonly List<PlatformController> Platforms = new List<PlatformController>();
        private static readonly List<PlatformController> Shown = new List<PlatformController>();
        private static readonly List<RoomShape> Rooms = new List<RoomShape>();
        private static readonly Vector3[] Path = new Vector3[PathSamples + 1];
        private static bool _dirty = true;
        private static float _longestPeriod;

        /// <summary>Sahnede (ya da açık prefab'da) zamanla hareket eden platform var mı.</summary>
        public static bool Any
        {
            get
            {
                Refresh();
                return Platforms.Count > 0;
            }
        }

        /// <summary>Son çizilen odadaki en uzun devir (saniye); kaydırıcının üst sınırına girer.</summary>
        public static float LongestPeriod => _longestPeriod;

        static PlatformMotionPreview()
        {
            SceneView.duringSceneGui += OnSceneGui;
            EditorApplication.hierarchyChanged += () => _dirty = true;
            EditorSceneManager.sceneOpened += (_, _) => _dirty = true;
            PrefabStage.prefabStageOpened += _ => _dirty = true;
            PrefabStage.prefabStageClosing += _ => _dirty = true;
        }

        private static void Refresh()
        {
            if (_dirty)
            {
                _dirty = false;
                Platforms.Clear();
                Rooms.Clear();
                PrefabStage stage = PrefabStageUtility.GetCurrentPrefabStage();
                if (stage != null)
                {
                    Platforms.AddRange(stage.prefabContentsRoot.GetComponentsInChildren<PlatformController>(true));
                }
                else
                {
                    Platforms.AddRange(Object.FindObjectsByType<PlatformController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None));
                    Rooms.AddRange(Object.FindObjectsByType<Room>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                        .Select(r => r.Shape).Where(s => s.Areas.Count > 0));
                }
            }
            Platforms.RemoveAll(p => p == null || p.Strategy == null);
        }

        /// <summary>Görünümün ortasındaki odanın platformları; prefab düzenlemede hepsi.</summary>
        private static void CollectShown(Vector2 viewCenter)
        {
            Refresh();
            Shown.Clear();
            bool prefab = PrefabStageUtility.GetCurrentPrefabStage() != null;
            int? current = prefab ? null : RoomGraph.FindContaining(Rooms, viewCenter);
            if (!prefab && current == null) return;

            foreach (PlatformController platform in Platforms)
            {
                if (!platform.gameObject.activeInHierarchy) continue;
                if (prefab || RoomIdOf(platform) == current) Shown.Add(platform);
            }
        }

        private static int? RoomIdOf(PlatformController platform)
        {
            Room room = platform.GetComponentInParent<Room>(true);
            return room != null ? room.RoomId : RoomGraph.FindContaining(Rooms, platform.transform.position);
        }

        private static void OnSceneGui(SceneView view)
        {
            if (Event.current.type != EventType.Repaint || EditorApplication.isPlaying) return;

            CollectShown(view.pivot);
            float longest = 0f;
            foreach (PlatformController platform in Shown)
                longest = Mathf.Max(longest, Mathf.Abs(platform.Strategy.Period));
            if (!Mathf.Approximately(longest, _longestPeriod))
            {
                _longestPeriod = longest;
                // Overlay arayüzü çizim sırasında değiştirilmez.
                EditorApplication.delayCall += ClockDropTimeOverlay.Sync;
            }

            if (!ClockDropPreview.ShowNow) return;

            CompareFunction zTest = Handles.zTest;
            Color color = Handles.color;
            Handles.zTest = CompareFunction.Always;
            foreach (PlatformController platform in Shown)
                Draw(platform, view.camera);
            Handles.zTest = zTest;
            Handles.color = color;
        }

        private static void Draw(PlatformController platform, Camera camera)
        {
            Transform root = platform.transform;
            float z = root.position.z;

            float period = Mathf.Abs(platform.Strategy.Period);
            if (period > 0f)
            {
                for (int i = 0; i <= PathSamples; i++)
                {
                    Vector2 point = platform.EvaluatePosition(period * i / PathSamples);
                    Path[i] = new Vector3(point.x, point.y, z);
                }
                Handles.color = Casing;
                Handles.DrawAAPolyLine(LineWidth + CasingExtra, Path);
                Handles.color = Cobalt;
                Handles.DrawAAPolyLine(LineWidth, Path);
            }

            Vector2 at = platform.EvaluatePosition(ClockDropPreview.Time);
            var position = new Vector3(at.x, at.y, z);
            float angle = root.eulerAngles.z;
            float ghostAngle = platform.EvaluateRotation(ClockDropPreview.Time) ?? angle;

            Matrix4x4 shift = Matrix4x4.TRS(position, Quaternion.Euler(0f, 0f, ghostAngle), Vector3.one)
                              * Matrix4x4.TRS(root.position, Quaternion.Euler(0f, 0f, angle), Vector3.one).inverse;
            ClockDropPreview.DrawGhost(root, shift, GhostAlpha, camera, true);

            // Merkez işareti: hayalet küçükse ya da sprite'sızsa da o anki yer okunur.
            Handles.color = Casing;
            Handles.DrawWireDisc(position, Vector3.forward, MarkRadius, LineWidth + CasingExtra);
            Handles.color = Cobalt;
            Handles.DrawWireDisc(position, Vector3.forward, MarkRadius, LineWidth);
        }
    }
}
