using System.Collections.Generic;
using New_Scripts.Flower;
using New_Scripts.LevelChange;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Çiçek zamanlayıcısı: bir odadaki çiçeklerin açılış/kapanış döngülerini satır satır zaman şeridi olarak gösterir.
    /// Cetvele tıklayıp sürükleyerek zamanı seçersin; Edit Mode'da sahnedeki çiçekler o anki hâline geçer (yaysız yaklaşık
    /// önizleme, bkz. <see cref="FlowerCycleMath.PreviewOpen"/>). Şeridi yatay sürüklemek çiçeğin faz kaymasını değiştirir.
    /// Play Mode'da canlı döngü saati gösterilir.
    ///
    /// t = 0 odanın uyandığı andır: çiçekler <c>OnEnable</c>'da döngülerine faz kaymasından başlar, oda komşu olunca uyanır.
    /// </summary>
    public class FlowerTimelineWindow : EditorWindow
    {
        private const float LabelWidth = 170f;
        private const float RowHeight = 22f;
        private const float RulerHeight = 20f;
        private const float SummaryHeight = 30f;
        private static readonly float[] Speeds = { 0.25f, 0.5f, 1f };
        private static readonly string[] SpeedNames = { "0.25x", "0.5x", "1x" };

        [SerializeField] private GameObject scope;
        [SerializeField] private float viewSeconds = 12f;
        [SerializeField] private bool previewInScene = true;
        [SerializeField] private int speedIndex = 2;

        private float _time;
        private bool _playing;
        private double _lastTick;
        private bool _listDirty = true;
        private readonly List<FlowerCycle> _flowers = new List<FlowerCycle>();
        private readonly Dictionary<FlowerBloom, float> _savedOpen = new Dictionary<FlowerBloom, float>();
        private Vector2 _scroll;

        private bool _scrubbing;
        private FlowerCycle _dragFlower;
        private float _dragStartX;
        private float _dragStartOffset;
        private int _undoGroup;
        private int _controlId;

        [MenuItem("Tools/Çiçek Zamanlayıcı")]
        public static FlowerTimelineWindow Open()
        {
            var w = GetWindow<FlowerTimelineWindow>();
            w.titleContent = new GUIContent("Çiçek Zamanlayıcı", EditorGUIUtility.IconContent("UnityEditor.AnimationWindow").image);
            return w;
        }

        /// <summary>Pencereyi bu çiçeğin odasıyla açar.</summary>
        public static void OpenFor(FlowerCycle flower)
        {
            var w = Open();
            w.scope = FindRoomRoot(flower.gameObject);
            w._listDirty = true;
            w.Repaint();
        }

        private static GameObject FindRoomRoot(GameObject go)
        {
            if (go == null) return null;
            var room = go.GetComponentInParent<Room>(true);
            if (room != null) return room.gameObject;
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null && stage.IsPartOfPrefabContents(go)) return stage.prefabContentsRoot;
            return go.transform.root.gameObject;
        }

        private void OnEnable()
        {
            _lastTick = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick;
            EditorApplication.hierarchyChanged += MarkListDirty;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorSceneManager.sceneSaving += OnSceneSaving;
            PrefabStage.prefabSaving += OnPrefabSaving;
            PrefabStage.prefabStageClosing += OnStageClosing;
        }

        private void OnDisable()
        {
            RestorePreview();
            EditorApplication.update -= Tick;
            EditorApplication.hierarchyChanged -= MarkListDirty;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorSceneManager.sceneSaving -= OnSceneSaving;
            PrefabStage.prefabSaving -= OnPrefabSaving;
            PrefabStage.prefabStageClosing -= OnStageClosing;
        }

        private void MarkListDirty() => _listDirty = true;
        private void OnSelectionChange() => Repaint();
        private void OnSceneSaving(Scene scene, string path) => RestorePreview();
        private void OnPrefabSaving(GameObject root) => RestorePreview();
        private void OnStageClosing(PrefabStage stage) { RestorePreview(); _listDirty = true; }

        private void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode) { RestorePreview(); _playing = false; }
            _listDirty = true;
        }

        private void OnInspectorUpdate()
        {
            // İnspector'da süre/kayma değişince şerit ve sahne önizlemesi güncel kalsın.
            if (!_playing && !EditorApplication.isPlaying) ApplyPreview();
            Repaint();
        }

        private void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            float dt = (float)(now - _lastTick);
            _lastTick = now;

            if (EditorApplication.isPlaying) { Repaint(); return; }
            if (!_playing) return;

            _time = Mathf.Repeat(_time + dt * Speeds[Mathf.Clamp(speedIndex, 0, Speeds.Length - 1)], viewSeconds);
            ApplyPreview();
            Repaint();
        }

        // --- Çiçek listesi ---

        private void RefreshList()
        {
            _listDirty = false;
            _flowers.Clear();

            IEnumerable<FlowerCycle> found;
            if (scope != null) found = scope.GetComponentsInChildren<FlowerCycle>(true);
            else
            {
                var stage = PrefabStageUtility.GetCurrentPrefabStage();
                found = stage != null
                    ? stage.prefabContentsRoot.GetComponentsInChildren<FlowerCycle>(true)
                    : FindObjectsByType<FlowerCycle>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            }

            foreach (var f in found)
                if (f != null && !EditorUtility.IsPersistent(f)) _flowers.Add(f);

            // Soldan sağa, aynı sütunda yukarıdan aşağıya: odayı okuma sırası.
            _flowers.Sort((a, b) =>
            {
                Vector3 pa = a.transform.position, pb = b.transform.position;
                int c = pa.x.CompareTo(pb.x);
                return c != 0 ? c : pb.y.CompareTo(pa.y);
            });

            // Listeden çıkan çiçeklerin önizlemesini geri al.
            var gone = new List<FlowerBloom>();
            foreach (var kv in _savedOpen)
                if (kv.Key == null || !_flowers.Exists(f => f != null && f.gameObject == kv.Key.gameObject)) gone.Add(kv.Key);
            foreach (var b in gone)
            {
                if (b != null) b.PreviewPose(_savedOpen[b], 0f);
                _savedOpen.Remove(b);
            }
        }

        // --- Sahne önizlemesi ---

        private void ApplyPreview()
        {
            if (!previewInScene || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (_listDirty) RefreshList();

            foreach (var f in _flowers)
            {
                if (f == null) continue;
                var bloom = f.GetComponent<FlowerBloom>();
                if (bloom == null) continue;
                if (!_savedOpen.ContainsKey(bloom)) _savedOpen[bloom] = bloom.Open;

                var tm = f.Timings;
                var s = FlowerCycleMath.Evaluate(_time + f.PhaseOffset, tm);
                float warnCurl = bloom.Style != null ? bloom.Style.style.warnCurlTarget : 0.6f;
                bloom.PreviewPose(FlowerCycleMath.PreviewOpen(s, tm, warnCurl), s.Warn01);
            }

            SceneView.RepaintAll();
        }

        private void RestorePreview()
        {
            foreach (var kv in _savedOpen)
                if (kv.Key != null) kv.Key.PreviewPose(kv.Value, 0f);
            _savedOpen.Clear();
            SceneView.RepaintAll();
        }

        // --- Çizim ---

        private void OnGUI()
        {
            if (_listDirty) RefreshList();
            bool live = EditorApplication.isPlaying;
            _controlId = GUIUtility.GetControlID(FocusType.Passive);

            DrawToolbar(live);

            EditorGUILayout.LabelField(
                live
                    ? "Play Mode: canlı döngü saati. Faz kayması ve önizleme Edit Mode'da."
                    : "t = 0: oda uyandığı an. Cetvel: zamanı seç · Şerit sürükle: faz kayması (Shift: serbest) · Ad: seç, çift tık: sahnede göster",
                EditorStyles.miniLabel);

            if (_flowers.Count == 0)
            {
                EditorGUILayout.HelpBox(
                    "Bu kapsamda çiçek yok. Oda alanına bir oda sürükle ya da sahnede bir çiçek seçip 'Seçimden'e bas. " +
                    "Oda boşken açık sahnedeki (ya da açık prefab'daki) bütün çiçekler listelenir.",
                    MessageType.Info);
                return;
            }

            float liveElapsed = 0f;
            if (live)
            {
                var first = _flowers.Find(f => f != null && f.isActiveAndEnabled);
                if (first != null) liveElapsed = first.CycleTime - first.PhaseOffset;
            }
            float t0 = live ? Mathf.Floor(liveElapsed / viewSeconds) * viewSeconds : 0f;
            float t1 = t0 + viewSeconds;
            float cursor = live ? liveElapsed : _time;

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            float height = RulerHeight + _flowers.Count * RowHeight + SummaryHeight + 4f;
            Rect content = GUILayoutUtility.GetRect(10f, height, GUILayout.ExpandWidth(true));
            float barX = content.x + LabelWidth;
            float barW = Mathf.Max(50f, content.width - LabelWidth - 8f);
            float TimeToX(float t) => barX + (t - t0) / viewSeconds * barW;
            float XToTime(float x) => t0 + Mathf.Clamp01((x - barX) / barW) * viewSeconds;

            var ruler = new Rect(barX, content.y, barW, RulerHeight);
            DrawRuler(ruler, t0, t1);

            float y = content.y + RulerHeight;
            var e = Event.current;
            foreach (var f in _flowers)
            {
                if (f == null) { y += RowHeight; continue; }
                var row = new Rect(content.x, y, content.width, RowHeight);
                bool selected = Selection.Contains(f.gameObject);
                if (selected) EditorGUI.DrawRect(row, new Color(0.24f, 0.48f, 0.90f, 0.25f));

                var labelRect = new Rect(content.x + 4f, y, LabelWidth - 8f, RowHeight);
                GUI.Label(labelRect, new GUIContent(RowLabel(f), RowTooltip(f)), selected ? EditorStyles.boldLabel : EditorStyles.label);

                var barRect = new Rect(barX, y + 3f, barW, RowHeight - 6f);
                FlowerTimelineDrawing.DrawBar(barRect, f.Timings, f.PhaseOffset, t0, t1, labels: barW / viewSeconds > 60f);
                EditorGUIUtility.AddCursorRect(barRect, live ? MouseCursor.Arrow : MouseCursor.SlideArrow);

                if (e.type == EventType.MouseDown && e.button == 0)
                {
                    if (labelRect.Contains(e.mousePosition))
                    {
                        Selection.activeGameObject = f.gameObject;
                        if (e.clickCount == 2 && SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();
                        e.Use();
                    }
                    else if (barRect.Contains(e.mousePosition) && !live)
                    {
                        Selection.activeGameObject = f.gameObject;
                        _dragFlower = f;
                        _dragStartX = e.mousePosition.x;
                        _dragStartOffset = f.PhaseOffset;
                        Undo.IncrementCurrentGroup();
                        _undoGroup = Undo.GetCurrentGroup();
                        GUIUtility.hotControl = _controlId;
                        e.Use();
                    }
                }

                y += RowHeight;
            }

            var summary = new Rect(content.x, y + 4f, content.width, SummaryHeight - 4f);
            DrawGrabSummary(summary, barX, barW, t0, t1);

            // Zaman imleci
            if (cursor >= t0 && cursor <= t1)
            {
                float cx = TimeToX(cursor);
                EditorGUI.DrawRect(new Rect(cx - 1f, content.y, 2f, height), new Color(1f, 0.92f, 0.3f, 0.95f));
            }

            HandleMouse(e, ruler, barW, live, XToTime);
            EditorGUILayout.EndScrollView();

            FlowerTimelineDrawing.DrawLegend();
        }

        private void DrawToolbar(bool live)
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                EditorGUI.BeginChangeCheck();
                scope = (GameObject)EditorGUILayout.ObjectField(scope, typeof(GameObject), true, GUILayout.Width(190f));
                if (EditorGUI.EndChangeCheck()) _listDirty = true;
                if (GUILayout.Button(new GUIContent("Seçimden", "Seçili objenin odasını kapsam yap"), EditorStyles.toolbarButton))
                {
                    scope = FindRoomRoot(Selection.activeGameObject);
                    _listDirty = true;
                }

                GUILayout.Space(10f);
                using (new EditorGUI.DisabledScope(live))
                {
                    var icon = EditorGUIUtility.IconContent(_playing ? "PauseButton" : "PlayButton");
                    icon.tooltip = _playing ? "Durdur" : "Oynat (döngüleri editörde oynatır)";
                    _playing = GUILayout.Toggle(_playing, icon, EditorStyles.toolbarButton, GUILayout.Width(30f));
                    if (GUILayout.Button(new GUIContent("0", "Zamanı başa al"), EditorStyles.toolbarButton, GUILayout.Width(24f)))
                    {
                        _time = 0f;
                        ApplyPreview();
                    }
                    speedIndex = EditorGUILayout.Popup(speedIndex, SpeedNames, EditorStyles.toolbarPopup, GUILayout.Width(50f));
                }

                GUILayout.Label(live ? "canlı" : $"t = {_time:0.00} sn", EditorStyles.miniLabel, GUILayout.Width(70f));
                GUILayout.FlexibleSpace();

                GUILayout.Label("Görünür süre", EditorStyles.miniLabel);
                viewSeconds = Mathf.Clamp(EditorGUILayout.FloatField(viewSeconds, EditorStyles.toolbarTextField, GUILayout.Width(36f)), 2f, 120f);
                _time = Mathf.Min(_time, viewSeconds);

                EditorGUI.BeginChangeCheck();
                previewInScene = GUILayout.Toggle(previewInScene, new GUIContent("Sahnede önizle", "Edit Mode'da sahnedeki çiçekleri seçili zamana göre aç/kapa"), EditorStyles.toolbarButton);
                if (EditorGUI.EndChangeCheck())
                {
                    if (previewInScene) ApplyPreview();
                    else RestorePreview();
                }
            }
        }

        private static string RowLabel(FlowerCycle f) => $"{f.name}   +{f.PhaseOffset:0.00}s";

        private static string RowTooltip(FlowerCycle f)
        {
            var tm = f.Timings;
            FlowerTimelineDrawing.GrabWindow(tm, out float gs, out float ge);
            string source = f.Rhythm != null && f.Timings.Equals(f.Rhythm.timings) ? $"Ritim: {f.Rhythm.name}" : "Özel süre";
            return $"{source}\nDöngü {tm.CycleLength:0.00} sn · tutulabilir {ge - gs:0.00} sn\nFaz kayması {f.PhaseOffset:0.00} sn";
        }

        private static void DrawRuler(Rect r, float t0, float t1)
        {
            EditorGUI.DrawRect(r, new Color(0f, 0f, 0f, 0.15f));
            float pxPerSec = r.width / (t1 - t0);
            float step = pxPerSec > 40f ? 1f : pxPerSec > 15f ? 2f : 5f;
            for (float t = Mathf.Ceil(t0 / step) * step; t <= t1 + 0.001f; t += step)
            {
                float x = r.x + (t - t0) / (t1 - t0) * r.width;
                EditorGUI.DrawRect(new Rect(x, r.yMax - 6f, 1f, 6f), new Color(1f, 1f, 1f, 0.5f));
                GUI.Label(new Rect(x + 2f, r.y, 40f, r.height), $"{t:0}s", EditorStyles.miniLabel);
            }
            if (pxPerSec > 40f)
                for (float t = Mathf.Ceil(t0 / 0.5f) * 0.5f; t <= t1; t += 0.5f)
                {
                    float x = r.x + (t - t0) / (t1 - t0) * r.width;
                    EditorGUI.DrawRect(new Rect(x, r.yMax - 3f, 1f, 3f), new Color(1f, 1f, 1f, 0.3f));
                }
            EditorGUIUtility.AddCursorRect(r, MouseCursor.ResizeHorizontal);
        }

        /// <summary>Alt satır: her an kaç çiçek tutulabilir. Hiçbiri tutulamıyorsa kırmızı (oyuncunun tutunacak yeri yok).</summary>
        private void DrawGrabSummary(Rect row, float barX, float barW, float t0, float t1)
        {
            GUI.Label(new Rect(row.x + 4f, row.y, LabelWidth - 8f, row.height),
                new GUIContent("Tutulabilir çiçek", "Her an kaç çiçeğe tutunulabilir. Kırmızı: hiçbirine."), EditorStyles.miniBoldLabel);
            var r = new Rect(barX, row.y, barW, row.height);
            EditorGUI.DrawRect(r, new Color(0f, 0f, 0f, 0.15f));

            int n = _flowers.Count;
            const float step = 2f;
            for (float x = 0f; x < barW; x += step)
            {
                float t = t0 + (x + step * 0.5f) / barW * (t1 - t0);
                int count = 0;
                foreach (var f in _flowers)
                    if (f != null && FlowerCycleMath.Evaluate(t + f.PhaseOffset, f.Timings).Grabbable) count++;

                if (count == 0)
                    EditorGUI.DrawRect(new Rect(r.x + x, r.y, step, r.height), new Color(0.85f, 0.25f, 0.25f, 0.55f));
                else
                {
                    float h = r.height * count / Mathf.Max(1, n);
                    EditorGUI.DrawRect(new Rect(r.x + x, r.yMax - h, step, h), FlowerTimelineDrawing.GrabColor * new Color(1f, 1f, 1f, 0.8f));
                }
            }
        }

        private void HandleMouse(Event e, Rect ruler, float barW, bool live, System.Func<float, float> xToTime)
        {
            if (live) return;

            switch (e.type)
            {
                case EventType.MouseDown when e.button == 0 && ruler.Contains(e.mousePosition):
                    _scrubbing = true;
                    _playing = false;
                    _time = xToTime(e.mousePosition.x);
                    GUIUtility.hotControl = _controlId;
                    ApplyPreview();
                    e.Use();
                    break;

                case EventType.MouseDrag when _scrubbing:
                    _time = xToTime(e.mousePosition.x);
                    ApplyPreview();
                    e.Use();
                    break;

                case EventType.MouseDrag when _dragFlower != null:
                {
                    float dt = (e.mousePosition.x - _dragStartX) / barW * viewSeconds;
                    float len = Mathf.Max(0.01f, _dragFlower.Timings.CycleLength);
                    float v = Mathf.Repeat(_dragStartOffset - dt, len);
                    v = e.shift ? Mathf.Round(v * 100f) / 100f : Mathf.Round(v * 20f) / 20f;
                    SetPhaseOffset(_dragFlower, Mathf.Repeat(v, len));
                    ApplyPreview();
                    e.Use();
                    break;
                }

                case EventType.MouseUp when _scrubbing || _dragFlower != null:
                    if (_dragFlower != null) Undo.CollapseUndoOperations(_undoGroup);
                    _scrubbing = false;
                    _dragFlower = null;
                    GUIUtility.hotControl = 0;
                    e.Use();
                    break;
            }
        }

        private static void SetPhaseOffset(FlowerCycle f, float value)
        {
            var so = new SerializedObject(f);
            var p = so.FindProperty("phaseOffset");
            if (Mathf.Approximately(p.floatValue, value)) return;
            p.floatValue = value;
            so.ApplyModifiedProperties();   // undo + prefab override kaydı
            Undo.SetCurrentGroupName("Çiçek faz kayması");
        }
    }
}
