using System;
using System.Collections.Generic;
using New_Scripts.LevelChange;
using New_Scripts.Multiplayer.Ghost;
using New_Scripts.Pause;
using New_Scripts.Player;
using New_Scripts.Player.Visual;
using New_Scripts.SelfRace;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace New_Scripts.GhostScreens
{
    /// <summary>
    /// Öğretici odadaki hayalet ekranı (docs/systems/ghost-screen.md): panoyu kurar, <see cref="GhostDemoSO"/>'daki kaydı
    /// tel kafes hayaletle döngüde oynatır ve geride sönen pozlar bırakır. Odanın altında durur; kayıt ve dikdörtgenler
    /// oda yerelindedir. Hayalet ve iz sahne kökündedir, ekran kapanınca gizlenir, açılınca baştan başlar. Ölçeksiz zamanla
    /// akar (tutorial zamanı durdururken de oynar), pause'da durur.
    /// </summary>
    [ExecuteAlways]
    // Hayalet ve kolları LateUpdate'te çizilir; iz ondan sonra kopyalar.
    [DefaultExecutionOrder(200)]
    [RequireComponent(typeof(GhostScreenPanel), typeof(GhostScreenPrompts))]
    public sealed class GhostScreen : MonoBehaviour
    {
        public const string GhostObjectName = "[Screen Ghost]";
        // Sapan 70 b/sn; SlingshotState kayıtta ayrı bayrak değil.
        private const float FlashSpeed = 60f;
        public const float GrabDistance = 0.6f;

        [SerializeField] private GhostDemoSO demo;
        [Tooltip("Pano dikdörtgenleri, odanın yerelinde")]
        [SerializeField] private Rect[] rects = Array.Empty<Rect>();
        [Tooltip("Ekranda tel karşılığı çizilecek node'lar")]
        [SerializeField] private Transform[] nodes = Array.Empty<Transform>();
        [Tooltip("Tuş satırlarının ilk ikonunun merkezi, odanın yerelinde; iki satırda ikincisi dash'te başlar")]
        [SerializeField] private Vector2[] promptRows = { Vector2.zero };
        [Tooltip("Sapan hakkını yenileyen toplanabilirler (en çok 4): ekranda arkalarına disk çizilir")]
        [SerializeField] private Transform[] refills = Array.Empty<Transform>();
        [Tooltip("Gösterim yalnız oyuncu bu alandayken oynar (odanın yerelinde); boyutu sıfırsa hep oynar")]
        [SerializeField] private Rect activeArea;

        private GhostScreenPanel _panel;
        private GhostScreenPrompts _prompts;
        private Transform _room;
        private PlayerController _player;
        private GhostView _ghost;
        private Animator _ghostAnimator;
        private GhostScreenTrail _trail;
        private bool[] _grabbed = Array.Empty<bool>();
        private bool _flash;
        private bool _emitting;
        private bool _idle;
        private float _elapsed;
        private float _time;
        private float _nextPose;
        private float _delta;

        public GhostDemoSO Demo => demo;
        public Rect[] Rects => rects;
        public Transform[] Nodes => nodes;
        public Transform[] Refills => refills;
        /// <summary>Boyutu sıfırsa hep oynar; değilse yalnız oyuncu içindeyken.</summary>
        public Rect ActiveArea { get => activeArea; set => activeArea = value; }

        /// <summary>Dikdörtgenlerin ve kaydın yerel uzayı: üstteki oda, yoksa ebeveyn, o da yoksa nesnenin kendisi.</summary>
        public Transform RoomTransform
        {
            get
            {
                var room = GetComponentInParent<Room>(true);
                return room != null ? room.transform : transform.parent != null ? transform.parent : transform;
            }
        }

        /// <summary>Oynatan hayalet; kayıt ya da oyuncu yoksa null.</summary>
        public GhostView Ghost => _ghost;
        /// <summary>Bu tekrarın başından beri geçen süre.</summary>
        public float Elapsed => _elapsed;
        public int VisiblePoses => _trail?.Visible ?? 0;
        public IReadOnlyList<SortingGroup> TrailGroups => _trail?.Groups ?? Array.Empty<SortingGroup>();

        private void OnEnable()
        {
            _panel = GetComponent<GhostScreenPanel>();
            _panel.SetShown(true);
            _prompts = GetComponent<GhostScreenPrompts>();
            ApplyLayout();
            Restart();
        }

        private void OnDisable()
        {
#if UNITY_EDITOR
            _recorder = null; // uyuyan odanın son saniyeleri sayılmaz
#endif
            Restart();
            Hide();
            _panel.SetShown(false);
            _prompts.Hide();
        }

        private void OnDestroy() => DestroyGhost();

        public void Configure(GhostDemoSO newDemo, Rect[] newRects, Transform[] newNodes, Vector2[] newPromptRows = null,
            Transform[] newRefills = null)
        {
            promptRows = newPromptRows ?? promptRows;
            refills = newRefills ?? refills;
            demo = newDemo;
            rects = newRects ?? Array.Empty<Rect>();
            nodes = newNodes ?? Array.Empty<Transform>();
            DestroyGhost(); // iz havuzunun boyu demodan gelir
            if (!isActiveAndEnabled) return;
            ApplyLayout();
            Restart();
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            // Ekran oyuncuya bir şey gösteriyor: tutorial zamanı durdurunca da akar, yalnız pause'da durur.
            _delta = PauseManager.BlocksGameplay ? 0f : Mathf.Min(Time.unscaledDeltaTime, Time.maximumDeltaTime);
            _panel.Advance(_delta);
            Advance(_delta);
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying) return;
            TickGhost(_delta);
            SampleTrail();
#if UNITY_EDITOR
            RecordPlayer();
#endif
        }

        /// <summary>Bir kareyi elle ilerletir (Edit Mode testi ve çekimi; Play Mode'da Update/LateUpdate yapar).</summary>
        public void Tick(float deltaTime)
        {
            if (!isActiveAndEnabled) return;
            _panel.Advance(deltaTime);
            Advance(deltaTime);
            TickGhost(deltaTime);
            SampleTrail();
        }

        // Animator da aynı saatle: ölçeksiz akar, pause'da durur.
        private void TickGhost(float deltaTime)
        {
            if (_ghost == null) return;
            _ghostAnimator.speed = deltaTime > 0f ? 1f : 0f;
            _ghost.TickEyes(deltaTime);
            _ghost.TickEffects(deltaTime);
        }

        private void ShowPrompts()
        {
            var origins = new Vector3[promptRows.Length];
            for (int i = 0; i < origins.Length; i++) origins[i] = _room.TransformPoint(promptRows[i]);
            _prompts.Show(demo, origins);
        }

        // Her yenilenme anı, o anda hayalete en yakın yenileyicinindir.
        private void BurstRefills(GhostRecording recording)
        {
            for (int i = 0; i < refills.Length; i++)
            {
                float age = -1f;
                foreach (float time in demo.refillTimes)
                {
                    float since = _time - (time - demo.trimStart);
                    if (since >= 0f && i == NearestRefill(recording, time)) age = since;
                }
                _panel.SetRefillAge(i, age);
            }
        }

        private int NearestRefill(GhostRecording recording, float time)
        {
            if (!GhostRecordingSampler.TrySample(recording, time, out GhostPose pose)) return -1;
            Vector2 at = _room.TransformPoint(pose.Position);
            int nearest = -1;
            float best = float.MaxValue;
            for (int i = 0; i < refills.Length; i++)
            {
                if (refills[i] == null) continue;
                float distance = Vector2.Distance(at, refills[i].position);
                if (distance >= best) continue;
                best = distance;
                nearest = i;
            }
            return nearest;
        }

        // Oyuncu alandan çıkınca gösterim bir kez sıfırlanır: pano ve node'lar kalır, girince baştan başlar.
        private bool OutsideActiveArea()
        {
            bool outside = activeArea.size != Vector2.zero && FindPlayer()
                           && !activeArea.Contains((Vector2)_room.InverseTransformPoint(_player.transform.position));
            if (outside && !_idle)
            {
                Restart();
                Hide();
                ShowPrompts(); // satır ilk oynatma karesinde yeniden kurulur
            }
            _idle = outside;
            return outside;
        }

        private void OnDrawGizmosSelected()
        {
            if (activeArea.size == Vector2.zero) return;
            Gizmos.matrix = RoomTransform.localToWorldMatrix;
            Gizmos.color = new Color(0.38f, 1f, 0.6f);
            Gizmos.DrawWireCube(activeArea.center, activeArea.size);
        }

        private void ApplyLayout()
        {
            _room = RoomTransform;
            _panel.Configure(_room, rects, nodes, refills);
            _grabbed = new bool[nodes.Length];
            ApplyClip();
            ShowPrompts();
        }

        private void ApplyClip()
        {
            if (_ghost == null) return;
            var materials = _ghost.Materials; // foreach arayüz üzerinden her karede ayırma yapar
            for (int i = 0; i < materials.Count; i++) _panel.ApplyClip(materials[i]);
        }

        private void Restart()
        {
            _elapsed = _time = _nextPose = 0f;
            _emitting = false;
            _trail?.Clear();
            if (_prompts != null) _prompts.Restart();
            if (_ghost != null) _ghost.ResetHistory();
            if (_panel != null)
                for (int i = 0; i < refills.Length; i++) _panel.SetRefillAge(i, -1f);
        }

        private void Hide()
        {
            _emitting = false;
            if (_ghost != null) _ghost.SetVisible(false);
            SetFlash(false);
            for (int i = 0; i < _grabbed.Length; i++) SetGrabbed(i, false);
        }

        private void Advance(float deltaTime)
        {
            GhostRecording recording = demo != null ? demo.Recording : null;
            if (recording == null || demo.Length <= 0f || OutsideActiveArea() || !EnsureGhost()) return;
            ApplyClip(); // her karede: bkz. GhostScreenPanel.LateUpdate

            _elapsed += deltaTime;
            float period = GhostDemoClock.Period(demo);
            if (_elapsed >= period)
            {
                float over = _elapsed % period;
                Restart();
                _elapsed = over;
            }

            _time = GhostDemoClock.SampleTime(demo, _elapsed);
            _prompts.Step(_time, deltaTime);
            BurstRefills(recording);
            if (_time > demo.Length || !GhostRecordingSampler.TrySample(recording, demo.trimStart + _time, out GhostPose pose))
            {
                Hide();
                return;
            }

            pose = RoomSpace.ToWorld(_room, pose);
            SetFlash(pose.IsDashing
                     || pose.Speed * pose.Speed + pose.VerticalVelocity * pose.VerticalVelocity >= FlashSpeed * FlashSpeed);
            _ghost.Apply(pose);
            _ghost.SetVisible(true);
            _emitting = !pose.IsHidden;
            for (int i = 0; i < _grabbed.Length; i++)
                SetGrabbed(i, _emitting && nodes[i] != null
                                        && (Holds(pose.LeftAnchor, nodes[i]) || Holds(pose.RightAnchor, nodes[i])));
        }

        private static bool Holds(Vector2? anchor, Transform node) =>
            anchor.HasValue && Vector2.Distance(anchor.Value, node.position) < GrabDistance;

        private void SampleTrail()
        {
            if (_trail == null) return;
            if (_emitting && _time >= _nextPose)
            {
                _trail.Capture(_time);
                float interval = Mathf.Max(0.01f, demo.poseInterval);
                _nextPose = (Mathf.Floor(_time / interval + 1e-3f) + 1f) * interval;
            }
            _trail.Fade(_time, Mathf.Max(0.01f, demo.poseFade));
        }

        private void SetFlash(bool flash)
        {
            if (_ghost == null || flash == _flash) return;
            _flash = flash;
            _ghost.SetFlash(flash);
        }

        private void SetGrabbed(int index, bool grabbed)
        {
            if (_grabbed[index] == grabbed) return;
            _grabbed[index] = grabbed;
            _panel.SetGrabbed(index, grabbed);
        }

        private bool EnsureGhost()
        {
            if (_ghost != null) return true;
            if (!FindPlayer()) return false;
            var animation = _player.GetComponentInChildren<PlayerAnimationController>(true);
            if (animation == null) return false;

            GhostEyeSource eyes = GhostEyeSourceFactory.From(_player);
#if UNITY_EDITOR
            if (!Application.isPlaying) UseCurrentEyePositions(eyes);
#endif
            _ghost = GhostView.CreateFrom(animation.GetComponent<SpriteRenderer>(), animation.GetComponent<Animator>(),
                eyes, GhostEyeSourceFactory.ArmsFrom(_player), null, GhostRole.Screen,
                GhostObjectName, _player.Stats.GravityFlipVisualDuration,
                jumpSpeed: _player.Stats.JumpSpeed, gravity: _player.Stats.CoreGravity, stats: _player.Stats);
            _ghost.gameObject.hideFlags = TemporaryFlags;
            _ghost.enabled = false; // kendi LateUpdate'i ölçekli zamanla ilerler; TickGhost sürer
            _ghostAnimator = _ghost.GetComponentInChildren<Animator>(true);
            _ghostAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
            SceneManager.MoveGameObjectToScene(_ghost.gameObject, gameObject.scene);
            ApplyClip();
            _flash = false;

            int poses = Mathf.CeilToInt(Mathf.Max(0.01f, demo.poseFade) / Mathf.Max(0.01f, demo.poseInterval) - 1e-3f) + 1;
            _trail = new GhostScreenTrail(_ghost.gameObject, poses, gameObject.scene);
            return true;
        }

        private bool FindPlayer()
        {
            if (_player == null) _player = FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
            return _player != null;
        }

        // Edit Mode önizlemesi kullanıcının sahnesine ya da prefab'ına hiçbir şey bırakmamalı.
        internal static HideFlags TemporaryFlags =>
            Application.isPlaying ? HideFlags.DontSave : HideFlags.HideAndDontSave;

#if UNITY_EDITOR
        // ---- Kayıt aracı ve Edit Mode önizlemesi (GhostScreenEditor); build'de yok ----

        private const float RecordSeconds = 8f;
        private const float RecordFrameRate = 60f; // 30 Hz'de sapan bir karede 2,3 birim gider
        private const float PreviewStep = 1f / 60f;

        private RollingGhostRecorder _recorder;
        private PlayerFrameReader _reader;

        /// <summary>Kaydedilecek bir şey var mı (Play Mode, oda açıkken).</summary>
        public bool HasRecentMotion => _recorder != null;

        /// <summary>Son 8 saniye, oda yerelinde; yoksa null.</summary>
        public GhostRecording RecentMotion() => _recorder?.Snapshot();

        private void RecordPlayer()
        {
            var room = GetComponentInParent<Room>(true);
            if (room != null && !room.IsCurrent)
            {
                _recorder = null;
                return;
            }
            if (!FindPlayer()) return;

            _reader ??= new PlayerFrameReader(); // dash sayacı burada: her karede okunur
            _recorder ??= new RollingGhostRecorder(RecordSeconds, RecordFrameRate);
            RecordedFrame frame = _reader.Read(_player, room != null ? room.RoomId : 0);
            _recorder.Tick(Time.deltaTime, RoomSpace.ToLocal(RoomTransform, frame));
        }

        /// <summary>
        /// Edit Mode: kırpılmış kayıt zamanının bir anını gösterir. <see cref="Tick"/> yalnız ileri gittiği için baştan
        /// alıp o ana kadar adımlar; hayalet ve iz sonraki çağrıda yeniden kullanılır.
        /// </summary>
        public void Preview(float time)
        {
            if (Application.isPlaying || !isActiveAndEnabled || demo == null || demo.Length <= 0f) return;

            Restart();
            float goal = GhostDemoClock.Elapsed(demo, Mathf.Clamp(time, 0f, demo.Length - 1e-3f));
            Tick(0f);
            while (_ghost != null && goal - _elapsed > 1e-4f) Tick(Mathf.Min(PreviewStep, goal - _elapsed));
        }

        // Edit Mode'da PlayerEyesController.Awake çalışmaz, "varsayılan" konumlar sıfır kalır: sahnedeki konum kullanılır.
        private static void UseCurrentEyePositions(GhostEyeSource source)
        {
            if (source == null) return;
            source.DefaultRootLocalPosition = null;
            source.DefaultAnchorLocalPosition = null;
            foreach (var eye in source.Eyes)
            {
                eye.DefaultContainerLocalPosition = null;
                eye.DefaultPupilLocalPosition = null;
            }
        }
#endif

        private void DestroyGhost()
        {
            _trail?.Destroy();
            _trail = null;
            if (_ghost == null) return;
            if (Application.isPlaying) Destroy(_ghost.gameObject);
            else
            {
                // Edit Mode'da GhostView.OnDestroy çalışmaz: materyaller burada atılır.
                foreach (var material in _ghost.Materials)
                    if (material != null) DestroyImmediate(material);
                DestroyImmediate(_ghost.gameObject);
            }
            _ghost = null;
        }
    }
}
