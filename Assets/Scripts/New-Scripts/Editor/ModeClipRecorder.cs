using System.Reflection;
using System.Text;
using New_Scripts.Player;
using New_Scripts.Player.States;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace New_Scripts.EditorTools
{
    /// <summary>
    /// Mod seçim ekranının iki klibini oyundan kaydeder (ON13, docs/otomatik-nisan-plani.md §4b). Play Mode'da NewScene
    /// açıkken çalışır: oyuncuyu odalardan uzak bir sahneye taşır, tek bir node kurar, girdiyi zaman çizelgesinden verir
    /// ve Main Camera'yı (ortho 12, CRT ve seviye arka planı açık) Unity Recorder ile kaydeder. Hedef işareti ya da kol
    /// ipucu değişince menüden yeniden kaydedilir. Sonunda kamerayı, girdiyi ve nişan modunu geri verir.
    /// </summary>
    public static class ModeClipRecorder
    {
        private const string Folder = "Assets/UI/ModeSelect";
        private const string NodePrefabPath = "Assets/Prefab/New/Node/Node-Normal.prefab";
        private const int Width = 960;
        private const int Height = 520;
        private const int Fps = 60;
        private const int Frames = 210; // 3.5 sn
        private const float OrthoSize = 12f;

        // Sahne, kamera merkezine göre (birim).
        private static readonly Vector2 Stage = new Vector2(6000f, 6000f);
        private static readonly Vector2 NodeOffset = new Vector2(1f, 4f);
        private static readonly Vector2 StartOffset = new Vector2(-11f, 8f);
        private static readonly Vector2 StartVelocity = new Vector2(12.8f, 0f);

        private const float AimFrom = 0.25f;
        private const float GrabFrom = 0.65f;
        private const float ReleaseAt = 2.65f;

        private static Take _take;

        public static bool IsRecording => _take != null;
        /// <summary>Son kaydın oyuncu izi (ayar için).</summary>
        public static string LastLog { get; private set; } = "";

        [MenuItem("Rock The Game/Mod seçim kliplerini kaydet (Play Mode)")]
        private static void RecordBoth()
        {
            if (Record(NodeAimMode.Classic, $"{Folder}/clip-normal", false)) _take.Then = () =>
                Record(NodeAimMode.Auto, $"{Folder}/clip-assisted", false);
        }

        /// <summary>
        /// Bir klip kaydeder; kayıt arka planda sürer (<see cref="IsRecording"/>). <paramref name="outputPath"/>
        /// uzantısızdır; <paramref name="stills"/> true ise bakmak için PNG dizisi yazılır.
        /// </summary>
        public static bool Record(NodeAimMode mode, string outputPath, bool stills)
        {
            if (!EditorApplication.isPlaying || SceneManager.GetActiveScene().name != "NewScene")
            {
                Debug.LogError("[ModeClipRecorder] Play Mode'da NewScene açık olmalı.");
                return false;
            }

            if (_take != null) return false;
            var player = Object.FindFirstObjectByType<PlayerController>();
            var camera = Camera.main;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(NodePrefabPath);
            if (player == null || camera == null || prefab == null)
            {
                Debug.LogError("[ModeClipRecorder] Oyuncu, kamera ya da node prefab'ı bulunamadı.");
                return false;
            }

            _take = new Take(player, camera, prefab, mode, outputPath, stills);
            EditorApplication.update += Update;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            return true;
        }

        private static void Update()
        {
            if (_take == null || _take.Tick()) return;
            var then = _take.Then;
            Finish();
            then?.Invoke();
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingPlayMode && _take != null) Finish();
        }

        private static void Finish()
        {
            EditorApplication.update -= Update;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            LastLog = _take.Log.ToString();
            _take.Dispose();
            _take = null;
        }

        /// <summary>Zaman çizelgesinden girdi: ölçekli zaman kayıtta kare başına sabit ilerler.</summary>
        private sealed class ClipInput : IInputReader
        {
            private readonly PlayerController _player;
            private readonly Vector2 _node;
            private readonly bool _aimsWithStick;
            public float Start = float.PositiveInfinity;

            public ClipInput(PlayerController player, Vector2 node, bool aimsWithStick)
            {
                _player = player;
                _node = node;
                _aimsWithStick = aimsWithStick;
            }

            private float Elapsed => Time.time - Start;

            public Vector2 LeftStick => Elapsed >= 0f && (Elapsed < GrabFrom || Elapsed >= ReleaseAt) ? Vector2.right : Vector2.zero;

            public Vector2 RightStick
            {
                get
                {
                    float t = Elapsed;
                    if (_aimsWithStick && t >= AimFrom && !_player.RightAnchor.HasValue && t < ReleaseAt)
                        return (_node - _player.PlayerRigidbody.position).normalized;
                    // Sallanırken sağ kolu pompala.
                    if (_player.RightAnchor.HasValue) return new Vector2(Mathf.Sign(_player.Velocity.x), 0f);
                    return Vector2.zero;
                }
            }

            public bool IsRightTriggerHeld => Elapsed >= GrabFrom && Elapsed < ReleaseAt;
            public bool IsLeftTriggerHeld => false;
            public bool IsJumpPressed => false;
            public bool IsJumpHeld => false;
            public bool IsDashPressed => false;
            public bool IsLeftBumperHeld => false;
            public bool IsRightBumperHeld => false;
        }

        /// <summary>Tek bir kayıt: sahneyi kurar, kaydeder, her şeyi geri verir.</summary>
        private sealed class Take
        {
            private static readonly FieldInfo InputField = typeof(PlayerController).GetField("<Input>k__BackingField",
                BindingFlags.Instance | BindingFlags.NonPublic);

            private readonly PlayerController _player;
            private readonly Camera _camera;
            private readonly CinemachineBrain _brain;
            private readonly GameObject _node;
            private readonly ClipInput _input;
            private readonly IInputReader _previousInput;
            private readonly NodeAimMode _previousMode;
            private readonly float _previousSize;
            private readonly Vector3 _previousPosition;
            private readonly RenderTexture _texture;
            private readonly RecorderController _recorder;
            private readonly RecorderControllerSettings _settings;
            private readonly GameObject _background;
            private readonly bool _backgroundWasActive;
            private int _warmup = 30;
            private int _lastFrame = -1;
            private bool _recording;

            public readonly StringBuilder Log = new StringBuilder();
            public System.Action Then;

            public Take(PlayerController player, Camera camera, GameObject nodePrefab, NodeAimMode mode,
                string outputPath, bool stills)
            {
                _player = player;
                _camera = camera;
                _previousMode = GameplaySettingsSO.Instance.NodeAimMode;
                GameplaySettingsSO.Instance.NodeAimMode = mode;

                _node = Object.Instantiate(nodePrefab, Stage + NodeOffset, Quaternion.identity);
                _input = new ClipInput(player, Stage + NodeOffset, mode == NodeAimMode.Classic);
                _previousInput = player.Input;
                InputField.SetValue(player, _input);

                _brain = camera.GetComponent<CinemachineBrain>();
                if (_brain != null) _brain.enabled = false;
                _previousSize = camera.orthographicSize;
                _previousPosition = camera.transform.position;
                camera.orthographicSize = OrthoSize;
                camera.transform.position = new Vector3(Stage.x, Stage.y, _previousPosition.z);
                // Seviye arka planı kameranın çocuğu; sahnede kapalıysa da klipte görünsün.
                var background = camera.transform.Find("LevelBackground");
                if (background != null)
                {
                    _background = background.gameObject;
                    _backgroundWasActive = _background.activeSelf;
                    _background.SetActive(true);
                }

                _texture = new RenderTexture(Width, Height, 24);
                camera.targetTexture = _texture;

                ResetPlayer();

                _settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
                var input = new RenderTextureInputSettings { RenderTexture = _texture };
                if (stills)
                {
                    var images = ScriptableObject.CreateInstance<ImageRecorderSettings>();
                    images.name = "Mode clip stills";
                    images.Enabled = true;
                    images.OutputFormat = ImageRecorderSettings.ImageRecorderOutputFormat.PNG;
                    images.imageInputSettings = input;
                    images.OutputFile = outputPath + "_<Frame>";
                    _settings.AddRecorderSettings(images);
                }
                else
                {
                    var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
                    movie.name = "Mode clip";
                    movie.Enabled = true;
                    movie.EncoderSettings = new CoreEncoderSettings
                    {
                        Codec = CoreEncoderSettings.OutputCodec.MP4,
                        EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High
                    };
                    movie.CaptureAudio = false;
                    movie.ImageInputSettings = input;
                    movie.OutputFile = outputPath;
                    _settings.AddRecorderSettings(movie);
                }

                _settings.SetRecordModeToFrameInterval(0, Frames - 1);
                _settings.FrameRate = Fps;
                _recorder = new RecorderController(_settings);
            }

            private void ResetPlayer()
            {
                _player.OnStartRespawn();
                Vector2 start = Stage + StartOffset;
                _player.PlayerRigidbody.position = start;
                _player.transform.position = start;
                Physics2D.SyncTransforms();
                _player.OnEndRespawn();
            }

            /// <summary>Kayıt bitene kadar true.</summary>
            public bool Tick()
            {
                if (Time.frameCount == _lastFrame) return true;
                _lastFrame = Time.frameCount;

                if (!_recording)
                {
                    // Isınma: oyuncu başlangıçta tutulur (arka plan, göz ve iz oturur).
                    ResetPlayer();
                    if (--_warmup > 0) return true;
                    _player.TransitionToState(new NormalState(_player, StartVelocity, AirEntry.Fall()));
                    _recorder.PrepareRecording();
                    if (!_recorder.StartRecording())
                    {
                        Debug.LogError("[ModeClipRecorder] Kayıt başlamadı.");
                        return false;
                    }

                    _input.Start = Time.time;
                    _recording = true;
                    return true;
                }

                if (Time.frameCount % 6 == 0)
                {
                    Vector2 p = _player.PlayerRigidbody.position - Stage;
                    Log.Append($"{Time.time - _input.Start:F2}:({p.x:F1},{p.y:F1}){(_player.RightAnchor.HasValue ? "*" : "")} ");
                }

                return _recorder.IsRecording();
            }

            public void Dispose()
            {
                if (_recorder.IsRecording()) _recorder.StopRecording();
                Object.DestroyImmediate(_settings);
                _camera.targetTexture = null;
                _camera.orthographicSize = _previousSize;
                _camera.transform.position = _previousPosition;
                if (_brain != null) _brain.enabled = true;
                if (_background != null) _background.SetActive(_backgroundWasActive);
                _texture.Release();
                InputField.SetValue(_player, _previousInput);
                GameplaySettingsSO.Instance.NodeAimMode = _previousMode;
                if (_node != null) Object.Destroy(_node);
            }
        }
    }
}
