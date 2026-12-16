using System.Collections.Generic;
using System.Linq;
using New_Scripts.LevelChange;
using New_Scripts.Multiplayer.Flags;
using New_Scripts.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Seçili odanın (ya da seçili objenin odasının) kurulum listesi. Yalnız "Düzelt" sahneyi değiştirir, tek Undo
    /// adımıyla; hiçbir şey kaydedilmez ve listenin durumu saklanmaz. Belge: docs/systems/level-tools.md.
    /// </summary>
    public class RoomSetupWindow : EditorWindow
    {
        /// <summary>Sahne değiştikten sonra yeniden okumadan önce beklenen süre (sürüklerken her karede denetlenmesin).</summary>
        private const double RefreshDelay = 0.3;

        private Room _room;
        private IReadOnlyList<ChecklistItem> _items;
        private string _message;
        private double? _refreshAt;
        private bool _keepRoom;
        private Vector2 _scroll;

        [MenuItem("Rock The Game/Oda araçları/Oda kurulumu")]
        public static void Open() => GetWindow<RoomSetupWindow>("Oda kurulumu");

        private void OnEnable()
        {
            Selection.selectionChanged += OnSelectionChanged;
            EditorApplication.hierarchyChanged += Schedule;
            EditorApplication.update += Tick;
            Undo.undoRedoPerformed += Schedule;
            ObjectChangeEvents.changesPublished += OnObjectsChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            Refresh();
        }

        private void OnDisable()
        {
            Selection.selectionChanged -= OnSelectionChanged;
            EditorApplication.hierarchyChanged -= Schedule;
            EditorApplication.update -= Tick;
            Undo.undoRedoPerformed -= Schedule;
            ObjectChangeEvents.changesPublished -= OnObjectsChanged;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        }

        private void OnFocus() => Schedule();

        private void OnSelectionChanged()
        {
            // "Seç" düğmesinin kendi seçimi listedeki odayı değiştirmesin.
            if (!_keepRoom) Refresh();
            _keepRoom = false;
        }

        private void OnObjectsChanged(ref ObjectChangeEventStream stream) => Schedule();

        private void OnPlayModeChanged(PlayModeStateChange change) => Schedule();

        private void Schedule() => _refreshAt = EditorApplication.timeSinceStartup + RefreshDelay;

        private void Tick()
        {
            if (_refreshAt == null || EditorApplication.timeSinceStartup < _refreshAt) return;
            Refresh();
        }

        private void Refresh()
        {
            _refreshAt = null;
            _items = null;
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                _message = "Play sırasında çalışmaz.";
            else if (PrefabStageUtility.GetCurrentPrefabStage() != null)
                _message = "Prefab düzenleme açıkken çalışmaz.";
            else
            {
                Room selected = RoomOf(Selection.activeGameObject);
                if (selected != null) _room = selected;
                if (_room == null)
                    _message = "Bir oda ya da odanın içinden bir obje seç.";
                else
                    _items = RoomSetupChecklist.Evaluate(Gather(_room, RoomGraphValidator.ValidateScene()));
            }
            Repaint();
        }

        /// <summary>Objenin odası: hiyerarşideki ebeveyn, yoksa konumunu içeren oda.</summary>
        public static Room RoomOf(GameObject go)
        {
            if (go == null || !go.scene.IsValid()) return null;
            var parent = go.GetComponentInParent<Room>(true);
            if (parent != null) return parent;

            var rooms = FindObjectsByType<Room>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var shapes = rooms.Select(r => r.Shape).Where(s => s.Areas.Count > 0).ToList();
            int? id = RoomGraph.FindContaining(shapes, go.transform.position);
            return id == null ? null : rooms.FirstOrDefault(r => r.RoomId == id);
        }

        /// <summary>Odanın listede sorulan bilgilerini sahneden okur.</summary>
        public static RoomSetupFacts Gather(Room room, IReadOnlyList<RoomIssue> sceneIssues)
        {
            var flag = room.GetComponentInChildren<RaceFlagPoint>(true);
            bool buried = false;
            float? distance = null;
            if (flag != null) MeasureGround(flag.transform.position, out buried, out distance);

            return new RoomSetupFacts
            {
                RoomId = room.RoomId,
                RoomTitle = room.RoomTitle,
                HasInitialCheckpoint = room.InitialCheckpoint != null,
                HasRaceFlag = flag != null,
                FlagBuried = buried,
                FlagGroundDistance = distance,
                CameraOverride = room.IsActive,
                CameraZoneCount = room.GetComponentsInChildren<CameraOverrideZone>(true).Length,
                ExitMarkerCount = room.GetComponentsInChildren<RoomExitMarker>(true).Length,
                PreviousRoomId = room.PreviousRoomId,
                Issues = RoomSetupChecklist.IssuesFor(sceneIssues, room.RoomId)
            };
        }

        private static void MeasureGround(Vector2 p, out bool buried, out float? distance)
        {
            // Zemin yalnız dış çizgi veren bileşik collider: yüzeyin üstünden atılan ışın o yüzeyi ıskalar,
            // OverlapPoint içini görmez. Önce nokta zemine değiyor mu diye denetimin şekil kuralıyla bakılır.
            Physics2D.SyncTransforms();
            int mask = LayerMask.GetMask("Ground", "OneWay");
            var ground = new List<HazardArea>();
            foreach (var collider in FindObjectsByType<Collider2D>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (!collider.isTrigger && (mask & (1 << collider.gameObject.layer)) != 0)
                    RoomAuditRules.AddHazardAreas(collider, ground);

            buried = false;
            distance = null;
            if (RoomAuditRules.InHazard(p, ground))
            {
                buried = RoomAuditRules.InHazard(p + Vector2.up * RoomSetupChecklist.MaxFlagHeight, ground);
                if (!buried) distance = 0f;
            }
            else if (RaceFlagPlacer.TryFindGround(p, out float y))
                distance = p.y - y;
        }

        /// <summary>Odaya sıradaki boş kimliği yazar (tek Undo adımı).</summary>
        public static void FixRoomId(Room room)
        {
            Undo.IncrementCurrentGroup();
            RoomEditor.AssignNextFreeId(room);
        }

        /// <summary>Odanın bayrağını altındaki zemine indirir (tek Undo adımı). Zemin yoksa dokunmaz.</summary>
        public static bool FixFlag(Room room)
        {
            var flag = room.GetComponentInChildren<RaceFlagPoint>(true);
            if (flag == null) return false;
            Transform t = flag.transform;
            if (!RaceFlagPlacer.TryFindGround(t.position, out float y)) return false;

            Undo.IncrementCurrentGroup();
            Undo.RecordObject(t, "Bayrağı zemine oturt");
            t.position = new Vector3(t.position.x, y, t.position.z);
            PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            return true;
        }

        private void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                string title = _items == null || _room == null
                    ? "Oda kurulumu"
                    : $"Oda {_room.RoomId} · {_room.name}: {_items.Count(i => i.Status == ChecklistStatus.Warning)} uyarı";
                GUILayout.Label(title, EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Yenile", EditorStyles.toolbarButton)) Refresh();
            }

            if (_items == null || _room == null)
            {
                EditorGUILayout.HelpBox(_message ?? "Oda yok.", MessageType.Info);
                return;
            }

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (var item in _items)
                if (DrawRow(item))
                {
                    // Eylem listeyi ya da seçimi değiştirdi; bu karede çizime devam etme.
                    GUIUtility.ExitGUI();
                }
            EditorGUILayout.EndScrollView();
        }

        private bool DrawRow(ChecklistItem item)
        {
            bool acted = false;
            using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
            {
                GUILayout.Label(Icon(item.Status), GUILayout.Width(22), GUILayout.Height(18));
                GUILayout.Label(item.Text, EditorStyles.wordWrappedLabel);
                if (item.Fix != ChecklistFix.None && GUILayout.Button("Düzelt", GUILayout.Width(52)))
                {
                    if (item.Fix == ChecklistFix.RoomId) FixRoomId(_room);
                    else FixFlag(_room);
                    Refresh();
                    acted = true;
                }
                if (GUILayout.Button("Seç", GUILayout.Width(40)))
                {
                    Select(item.Subject);
                    acted = true;
                }
            }
            return acted;
        }

        private static GUIContent Icon(ChecklistStatus status)
        {
            switch (status)
            {
                case ChecklistStatus.Warning: return EditorGUIUtility.IconContent("console.warnicon.sml");
                case ChecklistStatus.Info: return EditorGUIUtility.IconContent("console.infoicon.sml");
                default: return new GUIContent("✓", "Tamam");
            }
        }

        private void Select(ChecklistSubject subject)
        {
            Component target = null;
            switch (subject)
            {
                case ChecklistSubject.Checkpoint: target = _room.InitialCheckpoint; break;
                case ChecklistSubject.Flag: target = _room.GetComponentInChildren<RaceFlagPoint>(true); break;
                case ChecklistSubject.Camera: target = _room.GetComponentInChildren<CameraOverrideZone>(true); break;
                case ChecklistSubject.ExitMarker: target = _room.GetComponentInChildren<RoomExitMarker>(true); break;
            }
            GameObject go = target != null ? target.gameObject : _room.gameObject;
            if (Selection.activeGameObject != go)
            {
                _keepRoom = true;
                Selection.activeGameObject = go;
            }
            EditorGUIUtility.PingObject(go);
        }
    }
}
