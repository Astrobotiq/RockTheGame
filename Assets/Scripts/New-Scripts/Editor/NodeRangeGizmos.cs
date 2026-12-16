using System.Collections.Generic;
using System.Linq;
using New_Scripts.LevelChange;
using New_Scripts.Player;
using UnityEditor;
using UnityEditor.Overlays;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Scene view'da kanca menzili: seçili node'ların etrafında kesik çizgili daire ve soluk dolgu; "Kanca menzili"
    /// overlay'i açıkken görünümün ortasındaki odanın bütün node'ları ve menzilleri kesişen çiftler. Yalnız çizer,
    /// sahneye dokunmaz. Belge: docs/systems/level-tools.md.
    /// </summary>
    [InitializeOnLoad]
    public static class NodeRangeGizmos
    {
        private const string PlayerPrefabPath = "Assets/Prefab/New/Player/Player.prefab";
        private const string ShowAllKey = "RockTheGame.NodeRange.ShowAll";
        private const double RefreshSeconds = 1.0;
        private const int Dashes = 40;
        private const float DashFill = 0.6f;
        private const float CircleWidth = 6f;
        private const float LinkWidth = 2.5f;

        private static readonly Color Cobalt = new Color32(0x23, 0x43, 0xC8, 0xFF);
        private static readonly Color Fill = new Color(Cobalt.r, Cobalt.g, Cobalt.b, 0.06f);

        private static readonly List<Collider2D> Nodes = new List<Collider2D>();
        private static readonly List<RoomShape> Rooms = new List<RoomShape>();
        private static readonly List<Transform> Shown = new List<Transform>();
        private static readonly List<Vector2> RoomNodes = new List<Vector2>();
        private static NodeDetector _detector;
        private static double _lastRefresh = -10;
        private static string _status = "";

        /// <summary>Odadaki bütün node'ların menzili çizilsin mi (overlay düğmesi).</summary>
        public static bool ShowAll
        {
            get => SessionState.GetBool(ShowAllKey, false);
            set
            {
                SessionState.SetBool(ShowAllKey, value);
                NodeRangeOverlay.Sync();
                SceneView.RepaintAll();
            }
        }

        /// <summary>Overlay'de yazan satır: yarıçap, kaynağı ve gösterilen oda.</summary>
        public static string Status => _status;

        static NodeRangeGizmos()
        {
            SceneView.duringSceneGui += OnSceneGui;
            EditorApplication.hierarchyChanged += Invalidate;
            PrefabStage.prefabStageOpened += _ => Invalidate();
            PrefabStage.prefabStageClosing += _ => Invalidate();
        }

        private static void Invalidate() => _lastRefresh = -10;

        private static void OnSceneGui(SceneView view)
        {
            if (Event.current.type != EventType.Repaint) return;

            RefreshIfStale();
            if (_detector == null)
            {
                SetStatus("NodeDetector bulunamadı");
                return;
            }

            float radius = _detector.DetectionRadius;
            string source = EditorUtility.IsPersistent(_detector) ? "Player prefab'ı" : "sahnedeki oyuncu";
            string status = $"Yarıçap {radius:0.##} ({source})";

            Shown.Clear();
            RoomNodes.Clear();
            if (ShowAll) status += "\n" + CollectRoomNodes(view.pivot);
            CollectSelectedNodes();
            SetStatus(status);

            CompareFunction zTest = Handles.zTest;
            Handles.zTest = CompareFunction.Always;

            foreach (Transform node in Shown)
                DrawRange(node.position, radius);

            Handles.color = Cobalt;
            foreach (var (a, b) in NodeRangeMath.LinkedPairs(RoomNodes, radius))
                Handles.DrawLine(RoomNodes[a], RoomNodes[b], LinkWidth);

            Handles.zTest = zTest;
        }

        private static void DrawRange(Vector3 center, float radius)
        {
            Handles.color = Fill;
            Handles.DrawSolidDisc(center, Vector3.forward, radius);

            Handles.color = Cobalt;
            const float step = 360f / Dashes;
            for (int i = 0; i < Dashes; i++)
            {
                Vector3 from = Quaternion.Euler(0f, 0f, i * step) * Vector3.right;
                Handles.DrawWireArc(center, Vector3.forward, from, step * DashFill, radius, CircleWidth);
            }
        }

        /// <summary>Görünümün ortasındaki odanın node'larını ekler; overlay'e yazılacak satırı döndürür.</summary>
        private static string CollectRoomNodes(Vector2 viewCenter)
        {
            int? room = RoomGraph.FindContaining(Rooms, viewCenter);
            if (room == null) return "Görünümün ortası bir odada değil";

            foreach (Collider2D node in Nodes)
            {
                if (!IsLive(node) || Shown.Contains(node.transform)) continue;
                Vector2 position = node.transform.position;
                if (RoomGraph.FindContaining(Rooms, position) != room) continue;
                Shown.Add(node.transform);
                RoomNodes.Add(position);
            }

            return $"Oda {room}: {RoomNodes.Count} node";
        }

        /// <summary>
        /// Seçili objelerin node'ları. Sahne tıklaması prefab kökünü seçtiği için çocuklara da bakılır;
        /// oda (ya da oda taşıyan bir kök) seçiliyse bakılmaz.
        /// </summary>
        private static void CollectSelectedNodes()
        {
            int mask = _detector.NodeLayers;
            foreach (GameObject selected in Selection.gameObjects)
            {
                if (!selected.scene.IsValid()) continue;
                if (selected.GetComponentInChildren<Room>(true) != null)
                {
                    if (selected.TryGetComponent(out Collider2D own)) Add(own);
                    continue;
                }

                foreach (Collider2D collider in selected.GetComponentsInChildren<Collider2D>())
                    Add(collider);
            }

            void Add(Collider2D node)
            {
                if ((mask & (1 << node.gameObject.layer)) == 0 || !IsLive(node)) return;
                if (!Shown.Contains(node.transform)) Shown.Add(node.transform);
            }
        }

        /// <summary>NodeDetector'ın görebileceği collider: açık ve aktif.</summary>
        private static bool IsLive(Collider2D node) => node != null && node.enabled && node.gameObject.activeInHierarchy;

        private static void RefreshIfStale()
        {
            if (EditorApplication.timeSinceStartup - _lastRefresh < RefreshSeconds) return;
            _lastRefresh = EditorApplication.timeSinceStartup;

            _detector = FindDetector();

            Nodes.Clear();
            Rooms.Clear();
            if (_detector == null) return;

            PrefabStage stage = PrefabStageUtility.GetCurrentPrefabStage();
            int mask = _detector.NodeLayers;
            Nodes.AddRange(InView<Collider2D>(stage).Where(c => (mask & (1 << c.gameObject.layer)) != 0));
            Rooms.AddRange(InView<Room>(stage).Select(r => r.Shape).Where(s => s.Areas.Count > 0));
        }

        /// <summary>Node tanımının ve menzilin kaynağı: sahnedeki oyuncu, yoksa Player prefab'ı.</summary>
        public static NodeDetector FindDetector()
        {
            var detector = Object.FindFirstObjectByType<NodeDetector>(FindObjectsInactive.Include);
            if (detector != null) return detector;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            return prefab != null ? prefab.GetComponentInChildren<NodeDetector>(true) : null;
        }

        private static IEnumerable<T> InView<T>(PrefabStage stage) where T : Component
        {
            return stage != null
                ? stage.prefabContentsRoot.GetComponentsInChildren<T>(true)
                : Object.FindObjectsByType<T>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        }

        private static void SetStatus(string status)
        {
            if (status == _status) return;
            _status = status;
            NodeRangeOverlay.Sync();
        }
    }

    /// <summary>"Tüm node menzilleri" düğmesi ve yarıçap yazısı.</summary>
    [Overlay(typeof(SceneView), "Kanca menzili", true)]
    public class NodeRangeOverlay : Overlay
    {
        private static readonly List<NodeRangeOverlay> Open = new List<NodeRangeOverlay>();

        private Toggle _all;
        private Label _status;

        public override void OnCreated() => Open.Add(this);

        public override void OnWillBeDestroyed() => Open.Remove(this);

        public static void Sync()
        {
            foreach (NodeRangeOverlay overlay in Open) overlay.Refresh();
        }

        public override VisualElement CreatePanelContent()
        {
            var root = new VisualElement { style = { width = 220 } };
            _all = new Toggle("Tüm node menzilleri");
            _all.RegisterValueChangedCallback(e => NodeRangeGizmos.ShowAll = e.newValue);
            _status = new Label();
            root.Add(_all);
            root.Add(_status);
            Refresh();
            return root;
        }

        private void Refresh()
        {
            if (_status == null) return;
            _all.SetValueWithoutNotify(NodeRangeGizmos.ShowAll);
            _status.text = NodeRangeGizmos.Status;
        }
    }
}
