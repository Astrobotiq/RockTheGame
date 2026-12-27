using System.Collections.Generic;
using System.IO;
using System.Linq;
using New_Scripts.Death;
using New_Scripts.LevelChange;
using New_Scripts.Multiplayer.Penalty;
using New_Scripts.Player;
using New_Scripts.Playtest;
using New_Scripts.SelfRace;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Playtest ölümleri: Scene view'da ölüm noktaları ve son 10 saniyenin yolu, Play Mode'da aynı süre hayaletle.
    /// Sahneye yazmaz. Belge: docs/systems/playtest-kaydi.md.
    /// </summary>
    public sealed class PlaytestDeathsWindow : EditorWindow
    {
        private static readonly float[] Speeds = { 0.25f, 0.5f, 1f };
        private static readonly string[] SpeedNames = { "¼", "½", "1×" };
        private const float PathWidth = 5f;
        private const float OtherAlpha = 0.45f;
        private const float MaxStep = 0.1f; // editör takılınca kayıt ileri sıçramasın

        // Play'e girince domain yenilenir: seçimler saklanır, kayıtlar yeniden okunur.
        [SerializeField] private int _sessionIndex; // 0 = bütün oturumlar
        [SerializeField] private string _roomKey;
        [SerializeField] private int _deathIndex = -1;
        [SerializeField] private int _speed = 2;
        [SerializeField] private bool _follow = true;

        private List<PlaytestSession> _sessions = new List<PlaytestSession>();
        private List<PlaytestDeath> _deaths = new List<PlaytestDeath>();
        private List<IGrouping<string, PlaytestDeath>> _rooms = new List<IGrouping<string, PlaytestDeath>>();
        private List<PlaytestDeath> _shown = new List<PlaytestDeath>();
        private Vector2 _scroll;

        private readonly Dictionary<int, Transform> _sceneRooms = new Dictionary<int, Transform>();
        private GhostRecording _path;
        private Vector3[] _pathPoints;
        private bool? _roomChanged;

        private PlaytestGhostPlayer _player;
        private bool _playing;
        private double _lastTick;

        [MenuItem("Rock The Game/Playtest/Ölümleri izle")]
        public static void Open() => GetWindow<PlaytestDeathsWindow>("Playtest ölümleri");

        private PlaytestDeath Selected => _deathIndex >= 0 && _deathIndex < _shown.Count ? _shown[_deathIndex] : null;

        private void OnEnable()
        {
            SceneView.duringSceneGui += Draw;
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorSceneManager.activeSceneChangedInEditMode += OnSceneChanged;
            SceneManager.activeSceneChanged += OnSceneChanged;
            Reload();
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= Draw;
            EditorApplication.update -= Tick;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorSceneManager.activeSceneChangedInEditMode -= OnSceneChanged;
            SceneManager.activeSceneChanged -= OnSceneChanged;
            StopWatching();
        }

        private void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingPlayMode) StopWatching();
            else if (change != PlayModeStateChange.ExitingEditMode) RefreshSelection();
        }

        private void OnSceneChanged(Scene from, Scene to)
        {
            StopWatching();
            RefreshSelection();
        }

        // ---- Veri ----

        private void Reload()
        {
            string root = Path.Combine(Directory.GetParent(Application.dataPath).FullName, PlaytestReport.DataFolder);
            _sessions = PlaytestReport.Load(root);
            if (_sessionIndex > _sessions.Count) _sessionIndex = 0;
            Filter();
        }

        private void Filter()
        {
            _deaths = PlaytestReplay.Deaths(_sessionIndex == 0 ? _sessions : new List<PlaytestSession> { _sessions[_sessionIndex - 1] });
            _rooms = _deaths.GroupBy(Key).OrderByDescending(g => g.Count()).ToList();
            var room = _rooms.FirstOrDefault(g => g.Key == _roomKey) ?? _rooms.FirstOrDefault();
            _roomKey = room?.Key;
            _shown = room?.ToList() ?? new List<PlaytestDeath>();
            if (_deathIndex >= _shown.Count) _deathIndex = -1;
            RefreshSelection();
        }

        private static string Key(PlaytestDeath d) => $"{d.Scene}|{d.Event.roomId}|{d.Event.room}";

        private void Select(int index)
        {
            _deathIndex = index;
            RefreshSelection();
            Transform room = Selected != null ? Room(Selected.Event.roomId) : null;
            if (room != null && SceneView.lastActiveSceneView != null)
                SceneView.lastActiveSceneView.LookAt(PlaytestReplay.DeathPoint(Selected, room));
        }

        private void RefreshSelection()
        {
            _path = null;
            _pathPoints = null;
            _roomChanged = null;
            _sceneRooms.Clear();
            PlaytestDeath shown = Selected ?? _shown.FirstOrDefault();
            if (shown != null && SceneManager.GetActiveScene().name == shown.Scene)
                foreach (Room room in FindObjectsByType<Room>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    _sceneRooms[room.RoomId] = room.transform;

            if (Selected != null)
            {
                _path = PlaytestReplay.ToWorld(Selected, Room);
                _pathPoints = _path?.Frames.Select(f => (Vector3)f.Position).ToArray();
                PlaytestEvent start = Selected.Session.Events.FirstOrDefault(e => e.type == PlaytestEvent.Session);
                _roomChanged = PlaytestReplay.RoomChanged(PlaytestBuildInfo.FromJson(start?.build), Selected.Event.room, CurrentHash);
            }
            SceneView.RepaintAll();
            Repaint();
        }

        private Transform Room(int id) => _sceneRooms.TryGetValue(id, out Transform room) ? room : null;

        private static string CurrentHash(string prefab)
        {
            string path = AssetDatabase.FindAssets($"\"{prefab}\" t:Prefab").Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p => p.StartsWith(PlaytestBuild.RoomFolder) && Path.GetFileNameWithoutExtension(p) == prefab);
            return path != null ? PlaytestBuild.HashRoom(path) : null;
        }

        // ---- Pencere ----

        private void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                string[] names = new[] { $"Bütün oturumlar ({_sessions.Count})" }
                    .Concat(_sessions.Select(s => $"{s.Tester}  {s.Name}")).ToArray();
                EditorGUI.BeginChangeCheck();
                _sessionIndex = EditorGUILayout.Popup("Oturum", _sessionIndex, names);
                if (EditorGUI.EndChangeCheck())
                {
                    StopWatching();
                    _deathIndex = -1;
                    Filter();
                }
                if (GUILayout.Button("Yenile", GUILayout.Width(60f)))
                {
                    StopWatching();
                    Reload();
                }
            }

            if (_shown.Count == 0)
            {
                EditorGUILayout.HelpBox(_sessions.Count == 0
                    ? $"Kayıt yok. Gelen klasörleri {PlaytestReport.DataFolder}/<tester adı>/ altına koyup Yenile'ye bas."
                    : "Bu oturumda ölüm yok.", MessageType.Info);
                return;
            }

            int roomIndex = _rooms.FindIndex(g => g.Key == _roomKey);
            int picked = EditorGUILayout.Popup("Oda", roomIndex,
                _rooms.Select(g => $"{g.First().Event.room}  ({g.Count()} ölüm)").ToArray());
            if (picked != roomIndex)
            {
                StopWatching();
                _roomKey = _rooms[picked].Key;
                _deathIndex = -1;
                Filter();
            }

            if (_sceneRooms.Count == 0)
                DrawSceneMissing(_shown[0].Scene);
            else if (Room(_shown[0].Event.roomId) == null)
                EditorGUILayout.HelpBox("Bu oda sahnede artık yok.", MessageType.Warning);

            _scroll = EditorGUILayout.BeginScrollView(_scroll, GUILayout.MinHeight(80f));
            for (int i = 0; i < _shown.Count; i++)
                if (GUILayout.Toggle(i == _deathIndex, Label(_shown[i]), "Button") && i != _deathIndex)
                {
                    bool watching = _player != null;
                    StopWatching();
                    Select(i);
                    if (watching) Watch();
                }
            EditorGUILayout.EndScrollView();

            if (Selected != null) DrawPlayer();
        }

        private static string Label(PlaytestDeath d)
        {
            PlaytestEvent e = d.Event;
            string reason = e.cause == PlayerHealth.CauseRetry ? "menüden Retry" : PlaytestAnalysis.Reason(e);
            return $"{d.Session.Tester}   {Mathf.FloorToInt(e.t / 60f)}:{Mathf.FloorToInt(e.t % 60f):00}   {reason}   " +
                   $"(odada {Mathf.RoundToInt(e.roomSeconds)} sn)";
        }

        private static void DrawSceneMissing(string scene)
        {
            EditorGUILayout.HelpBox($"Bu ölümler {scene} sahnesinden; sahne açık değil.", MessageType.Info);
            if (Application.isPlaying) return;
            string path = EditorBuildSettings.scenes.Select(s => s.path).FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == scene);
            if (path != null && GUILayout.Button($"{scene} sahnesini aç") && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(path);
        }

        private void DrawPlayer()
        {
            if (_roomChanged == true)
                EditorGUILayout.HelpBox("Bu oda kayıttan sonra değişti: yol yeni odaya uymayabilir.", MessageType.Warning);
            else if (_roomChanged == null)
                EditorGUILayout.HelpBox("Odanın kayıttan sonra değişip değişmediği bilinmiyor.", MessageType.None);
            if (_path == null)
            {
                if (_sceneRooms.Count > 0) EditorGUILayout.HelpBox("Bu ölümün hareket kaydı yok.", MessageType.Info);
                return;
            }

            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Son 10 saniyenin yolu Scene view'da. Hayaletle izlemek için Play'e gir.", MessageType.None);
                return;
            }

            if (_player == null)
            {
                if (GUILayout.Button("İzle")) Watch();
                EditorGUILayout.HelpBox("Oyuncuyu bu odanın başına koyar, hayaleti Scene view'da oynatır.", MessageType.None);
                return;
            }

            EditorGUI.BeginChangeCheck();
            float time = EditorGUILayout.Slider("Zaman (sn)", _player.Time, 0f, _player.Duration);
            if (EditorGUI.EndChangeCheck())
            {
                _playing = false;
                _player.Seek(time);
                Follow();
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(_playing ? "Durdur" : "Oynat"))
                {
                    if (!_playing && _player.AtEnd) _player.Seek(0f);
                    _playing = !_playing;
                }
                _speed = GUILayout.Toolbar(_speed, SpeedNames);
                using (new EditorGUI.DisabledScope(_deathIndex + 1 >= _shown.Count))
                    if (GUILayout.Button("Sonraki ölüm"))
                    {
                        StopWatching();
                        Select(_deathIndex + 1);
                        Watch();
                    }
                if (GUILayout.Button("Kapat")) StopWatching();
            }
            _follow = EditorGUILayout.Toggle("Kamera izlesin", _follow);
        }

        // ---- İzleme ----

        private void Watch()
        {
            if (!Application.isPlaying || _path == null) return;
            var player = FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
            // Ölüyken yeniden doğuş sekansı oyuncuyu başka yere taşır.
            if (player == null || !player.gameObject.activeInHierarchy)
            {
                ShowNotification(new GUIContent("Oyuncu yeniden doğunca tekrar dene"));
                return;
            }

            // Uzaktaki odanın içeriği kapalıdır; oyuncu oraya konunca açılır.
            Room room = Room(Selected.Event.roomId).GetComponent<Room>();
            if (!room.IsCurrent)
            {
                player.OnStartRespawn();
                RoomPlacement.PlaceAt(player, room, FindFirstObjectByType<RoomManager>());
                player.OnEndRespawn();
            }

            _player = new PlaytestGhostPlayer(_path, player);
            _playing = true;
            _lastTick = EditorApplication.timeSinceStartup;
            Follow();
        }

        private void StopWatching()
        {
            _player?.Dispose();
            _player = null;
            _playing = false;
        }

        private void Tick()
        {
            if (_player == null) return;
            if (!_player.IsAlive)
            {
                StopWatching();
                return;
            }

            double now = EditorApplication.timeSinceStartup;
            float elapsed = Mathf.Min((float)(now - _lastTick), MaxStep);
            _lastTick = now;
            if (!_playing) return;

            _player.Step(elapsed * Speeds[_speed]);
            if (_player.AtEnd) _playing = false;
            Follow();
            Repaint();
        }

        private void Follow()
        {
            SceneView view = SceneView.lastActiveSceneView;
            if (view == null) return;
            if (_follow) view.pivot = _player.Position;
            view.Repaint();
        }

        private void Draw(SceneView view)
        {
            if (Event.current.type != EventType.Repaint || _shown.Count == 0) return;
            Transform room = Room(_shown[0].Event.roomId);
            if (room == null) return;

            if (_pathPoints != null && _pathPoints.Length > 1) AttemptTrail.Stroke(1f, PathWidth, _pathPoints);
            for (int i = 0; i < _shown.Count; i++)
                AttemptTrail.DrawCross(i == _deathIndex ? 1f : OtherAlpha, PlaytestReplay.DeathPoint(_shown[i], room));
        }
    }
}
