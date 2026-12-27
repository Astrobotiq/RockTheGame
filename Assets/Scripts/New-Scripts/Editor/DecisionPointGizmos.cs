using System.Collections.Generic;
using System.Linq;
using New_Scripts.LevelChange;
using New_Scripts.Player;
using UnityEditor;
using UnityEditor.Overlays;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Scene view'da "karar noktası" denetimi: seçili node'dan, platformdan ya da imlecin altından oyuncunun göreceği
    /// alan (16:9), menzilde olup kadraj dışında kalan node'lar ve kadraj dışındaki ilk zemin/diken. Yalnız çizer,
    /// sahneye ve prefab'a yazmaz. Belge: docs/systems/level-tools.md.
    /// </summary>
    [InitializeOnLoad]
    public static class DecisionPointGizmos
    {
        private const string CameraPrefabPath = "Assets/Prefab/New/Managers/CameraManager.prefab";
        private const string ShowKey = "RockTheGame.DecisionPoint.Show";
        private const string CursorKey = "RockTheGame.DecisionPoint.Cursor";
        private const string RopeKey = "RockTheGame.DecisionPoint.Rope";
        private const float DefaultRope = 8f;
        private const float HalfPlayer = 0.5f;
        private const float NodePickDistance = 1f;
        private const float FallDistance = 100f;

        private static readonly Color View = new Color(0f, 0.85f, 0.9f);
        private static readonly Color Warning = new Color(0.9f, 0.2f, 0.15f);
        private static readonly RaycastHit2D[] Hits = new RaycastHit2D[16];
        private static string _status = "";

        public static bool Show
        {
            get => SessionState.GetBool(ShowKey, false);
            set { SessionState.SetBool(ShowKey, value); SceneView.RepaintAll(); }
        }

        public static bool FollowCursor
        {
            get => SessionState.GetBool(CursorKey, false);
            set { SessionState.SetBool(CursorKey, value); SceneView.RepaintAll(); }
        }

        public static float RopeLength
        {
            get => SessionState.GetFloat(RopeKey, DefaultRope);
            set { SessionState.SetFloat(RopeKey, Mathf.Max(0f, value)); SceneView.RepaintAll(); }
        }

        public static string Status => _status;

        /// <summary>Bir karar noktasının sonucu.</summary>
        public struct Result
        {
            public Vector2 Player;
            public Vector2 Center;
            public float Ortho;
            public int RoomId;
            public bool Zone;
            public List<Vector2> HiddenNodes;
            /// <summary>Kadraj dışında kalan ilk zemin/diken; görünüyorsa ya da yoksa null.</summary>
            public Vector2? HiddenFloor;
        }

        static DecisionPointGizmos() => SceneView.duringSceneGui += OnSceneGui;

        private static void OnSceneGui(SceneView view)
        {
            if (!Show) return;

            if (FollowCursor && Event.current.type == EventType.MouseMove) view.Repaint();
            if (Event.current.type != EventType.Repaint) return;

            if (!TryGetPoint(out Vector2 point, out bool isNode, out string hint))
            {
                SetStatus(hint);
                return;
            }

            if (!TryCompute(point, isNode, RopeLength, out Result result, out hint))
            {
                SetStatus(hint);
                return;
            }

            Draw(result);
            SetStatus($"{(result.RoomId > 0 ? "Oda " + result.RoomId : "Oda dışında")}, ortho {result.Ortho:0.#}" +
                      (result.Zone ? ", kamera bölgesi" : "") + (isNode ? ", node" : ", duran oyuncu") +
                      $"\nKadraj dışı node: {result.HiddenNodes.Count}" +
                      (result.HiddenFloor.HasValue
                          ? $"\nZemin kadraj dışında ({result.Player.y - result.HiddenFloor.Value.y:0} birim aşağıda)"
                          : ""));
        }

        /// <summary>Seçimden ya da imleçten karar noktası: node'un merkezi ya da oyuncunun duracağı yer.</summary>
        private static bool TryGetPoint(out Vector2 point, out bool isNode, out string hint)
        {
            point = default;
            isNode = false;
            hint = "";

            NodeDetector detector = NodeRangeGizmos.FindDetector();
            if (detector == null)
            {
                hint = "NodeDetector bulunamadı";
                return false;
            }

            if (FollowCursor)
            {
                Ray ray = HandleUtility.GUIPointToWorldRay(Event.current.mousePosition);
                point = Mathf.Abs(ray.direction.z) > 1e-4f
                    ? (Vector2)ray.GetPoint(-ray.origin.z / ray.direction.z)
                    : (Vector2)ray.origin;

                foreach (Collider2D node in InView<Collider2D>())
                {
                    if (!IsNode(node, detector) || Vector2.Distance(node.transform.position, point) > NodePickDistance) continue;
                    point = node.transform.position;
                    isNode = true;
                    return true;
                }

                // Zeminin üstünde dururken: imlecin altındaki ilk zemine oturt.
                if (TryRaycastDown(point, LayerMask.GetMask("Ground", "OneWay"), out Vector2 floor))
                    point = floor + Vector2.up * HalfPlayer;
                return true;
            }

            GameObject selected = Selection.activeGameObject;
            if (selected == null || !selected.scene.IsValid())
            {
                hint = "Bir node ya da platform seç (ya da imleci izle)";
                return false;
            }

            Collider2D[] colliders = selected.GetComponentInChildren<Room>(true) != null
                ? selected.GetComponents<Collider2D>()
                : selected.GetComponentsInChildren<Collider2D>();

            Collider2D picked = colliders.FirstOrDefault(c => IsNode(c, detector));
            if (picked != null)
            {
                point = picked.transform.position;
                isNode = true;
                return true;
            }

            if (selected.GetComponent<Room>() != null || colliders.Any(c => c.usedByComposite || c is CompositeCollider2D
                    || c.GetType().Name == "TilemapCollider2D"))
            {
                hint = "Zemin tilemap'i ya da oda seçili: \"İmleci izle\"yi aç";
                return false;
            }

            Collider2D platform = colliders.FirstOrDefault(c => c.enabled && !c.isTrigger);
            point = platform != null
                ? new Vector2(platform.bounds.center.x, platform.bounds.max.y + HalfPlayer)
                : (Vector2)selected.transform.position;
            return true;
        }

        /// <summary>Sahnedeki (ya da açık prefab'daki) odalar ve bölgelerle kadrajı hesaplar.</summary>
        public static bool TryCompute(Vector2 point, bool isNode, float ropeLength, out Result result, out string hint)
        {
            result = default;
            hint = "";

            NodeDetector detector = NodeRangeGizmos.FindDetector();
            if (!TryGetCamera(out CameraFeelSO feel, out float minOrtho) || detector == null)
            {
                hint = "CameraController/CameraFeel ya da NodeDetector bulunamadı";
                return false;
            }

            Vector2 player = isNode ? DecisionPointMath.HangingPosition(point, ropeLength) : point;

            List<Room> rooms = InView<Room>().ToList();
            List<RoomShape> shapes = rooms.Select(r => r.Shape).Where(s => s.Areas.Count > 0).ToList();
            int? id = RoomGraph.FindContaining(shapes, point);
            Room room = id.HasValue ? rooms.FirstOrDefault(r => r.RoomId == id.Value) : null;

            Rect? bounds = null;
            float baseOrtho = minOrtho;
            CameraOverrideSettings settings = null;
            Transform space = null;
            if (room != null)
            {
                // Birden çok alanlı odada noktanın alanı (oyunda confiner şekli sınırlar; yaklaşık).
                foreach (Rect area in room.Shape.Areas)
                {
                    bounds = area;
                    if (area.Contains(point)) break;
                }

                if (room.IsActive)
                {
                    settings = room.Settings;
                    space = room.FrameSpace;
                    if (room.OverrideDynamicZoom) baseOrtho = room.OverrideCameraSize;
                }
            }

            CameraOverrideZone zone = InView<CameraOverrideZone>()
                .Where(z => z.isActiveAndEnabled && z.Settings != null && Contains(z, player))
                .OrderByDescending(z => z.Priority)
                .FirstOrDefault();
            if (zone != null)
            {
                settings = zone.Settings;
                space = zone.transform;
            }

            (Vector2 center, float ortho) = DecisionPointMath.Frame(feel, player,
                isNode ? point : (Vector2?)null, ropeLength, baseOrtho, bounds, settings, space);

            Rect view = DecisionPointMath.ViewRect(center, ortho, DecisionPointMath.Aspect);
            result = new Result
            {
                Player = player,
                Center = center,
                Ortho = ortho,
                RoomId = id ?? 0,
                Zone = zone != null,
                HiddenNodes = InView<Collider2D>()
                    .Where(c => IsNode(c, detector))
                    .Select(c => (Vector2)c.transform.position)
                    .Where(p => Vector2.Distance(p, player) <= detector.DetectionRadius && !view.Contains(p))
                    .ToList()
            };

            if (TryRaycastDown(player, LayerMask.GetMask("Ground", "OneWay", "Death"), out Vector2 below)
                && !view.Contains(below))
                result.HiddenFloor = below;
            return true;
        }

        private static void Draw(Result result)
        {
            UnityEngine.Rendering.CompareFunction zTest = Handles.zTest;
            Handles.zTest = UnityEngine.Rendering.CompareFunction.Always;

            Rect view = DecisionPointMath.ViewRect(result.Center, result.Ortho, DecisionPointMath.Aspect);
            Handles.color = View;
            Handles.DrawSolidRectangleWithOutline(view, new Color(View.r, View.g, View.b, 0.05f), View);
            Handles.DrawAAPolyLine(4f, new Vector3(view.xMin, view.yMin), new Vector3(view.xMax, view.yMin),
                new Vector3(view.xMax, view.yMax), new Vector3(view.xMin, view.yMax), new Vector3(view.xMin, view.yMin));
            Handles.DrawWireCube(result.Player, new Vector3(HalfPlayer * 2f, HalfPlayer * 2f));

            Handles.color = Warning;
            foreach (Vector2 node in result.HiddenNodes)
            {
                Handles.DrawSolidDisc(node, Vector3.forward, 0.6f);
                Handles.Label(node + Vector2.up, "kadraj dışında");
            }

            if (result.HiddenFloor.HasValue)
            {
                Vector3 floor = result.HiddenFloor.Value;
                Handles.DrawDottedLine(result.Player, floor, 4f);
                Handles.DrawAAPolyLine(5f, floor + new Vector3(-0.7f, -0.7f), floor + new Vector3(0.7f, 0.7f));
                Handles.DrawAAPolyLine(5f, floor + new Vector3(-0.7f, 0.7f), floor + new Vector3(0.7f, -0.7f));
                Handles.Label(floor + Vector3.up, "kadraj dışında");
            }

            Handles.zTest = zTest;
        }

        private static bool TryGetCamera(out CameraFeelSO feel, out float minOrtho)
        {
            feel = null;
            minOrtho = 0f;

            var controller = Object.FindFirstObjectByType<CameraController>(FindObjectsInactive.Include);
            if (controller == null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CameraPrefabPath);
                if (prefab != null) controller = prefab.GetComponentInChildren<CameraController>(true);
            }

            if (controller == null) return false;

            var serialized = new SerializedObject(controller);
            feel = serialized.FindProperty("cameraFeel").objectReferenceValue as CameraFeelSO;
            minOrtho = serialized.FindProperty("minOrthoSize").floatValue;
            return feel != null;
        }

        /// <summary>Kutu bölgede fizik sorgusu yerine hesap: prefab düzenleme sahnesinde de doğru.</summary>
        private static bool Contains(CameraOverrideZone zone, Vector2 point)
        {
            if (!zone.TryGetComponent(out Collider2D collider) || !collider.enabled) return false;
            if (collider is not BoxCollider2D box) return collider.OverlapPoint(point);

            Vector2 local = (Vector2)box.transform.InverseTransformPoint(point) - box.offset;
            return Mathf.Abs(local.x) <= box.size.x * 0.5f && Mathf.Abs(local.y) <= box.size.y * 0.5f;
        }

        /// <summary>Noktanın altındaki ilk yüzey. Zemin katmanlarında trigger sayılmaz, Death katmanında sayılır.</summary>
        private static bool TryRaycastDown(Vector2 from, int mask, out Vector2 hit)
        {
            PrefabStage stage = PrefabStageUtility.GetCurrentPrefabStage();
            PhysicsScene2D physics = stage != null ? stage.scene.GetPhysicsScene2D() : Physics2D.defaultPhysicsScene;
            var filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(mask);

            int count = physics.Raycast(from, Vector2.down, FallDistance, filter, Hits);
            int death = LayerMask.NameToLayer("Death");
            float best = float.PositiveInfinity;
            hit = default;
            for (int i = 0; i < count; i++)
            {
                RaycastHit2D h = Hits[i];
                if (h.distance <= 0f || h.distance >= best) continue;
                if (h.collider.isTrigger && h.collider.gameObject.layer != death) continue;
                best = h.distance;
                hit = h.point;
            }

            return best < float.PositiveInfinity;
        }

        private static bool IsNode(Collider2D collider, NodeDetector detector) =>
            collider != null && collider.enabled && collider.gameObject.activeInHierarchy
            && (detector.NodeLayers & (1 << collider.gameObject.layer)) != 0;

        private static IEnumerable<T> InView<T>() where T : Component
        {
            PrefabStage stage = PrefabStageUtility.GetCurrentPrefabStage();
            return stage != null
                ? stage.prefabContentsRoot.GetComponentsInChildren<T>(true)
                : Object.FindObjectsByType<T>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        }

        private static void SetStatus(string status)
        {
            if (status == _status) return;
            _status = status;
            DecisionPointOverlay.Sync();
        }
    }

    /// <summary>Aracın aç/kapat düğmeleri ve sonuç yazısı.</summary>
    [Overlay(typeof(SceneView), "Karar noktası", true)]
    public class DecisionPointOverlay : Overlay
    {
        private static readonly List<DecisionPointOverlay> Open = new List<DecisionPointOverlay>();

        private Toggle _show;
        private Toggle _cursor;
        private FloatField _rope;
        private Label _status;

        public override void OnCreated() => Open.Add(this);

        public override void OnWillBeDestroyed() => Open.Remove(this);

        public static void Sync()
        {
            foreach (DecisionPointOverlay overlay in Open) overlay.Refresh();
        }

        public override VisualElement CreatePanelContent()
        {
            var root = new VisualElement { style = { width = 220 } };
            _show = new Toggle("Göster");
            _show.RegisterValueChangedCallback(e => DecisionPointGizmos.Show = e.newValue);
            _cursor = new Toggle("İmleci izle");
            _cursor.RegisterValueChangedCallback(e => DecisionPointGizmos.FollowCursor = e.newValue);
            _rope = new FloatField("İp boyu");
            _rope.RegisterValueChangedCallback(e => DecisionPointGizmos.RopeLength = e.newValue);
            _status = new Label();
            root.Add(_show);
            root.Add(_cursor);
            root.Add(_rope);
            root.Add(_status);
            Refresh();
            return root;
        }

        private void Refresh()
        {
            if (_status == null) return;
            _show.SetValueWithoutNotify(DecisionPointGizmos.Show);
            _cursor.SetValueWithoutNotify(DecisionPointGizmos.FollowCursor);
            _rope.SetValueWithoutNotify(DecisionPointGizmos.RopeLength);
            _status.text = DecisionPointGizmos.Status;
        }
    }
}
