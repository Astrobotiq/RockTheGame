using System;
using System.Collections.Generic;
using New_Scripts.LevelChange;
using New_Scripts.Multiplayer.Ghost;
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
    /// oda yerelindedir. Hayalet ve iz sahne kökündedir, ekran kapanınca gizlenir, açılınca baştan başlar. Ölçekli zaman:
    /// pause'da durur.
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
        private const float GrabDistance = 0.6f;

        [SerializeField] private GhostDemoSO demo;
        [Tooltip("Pano dikdörtgenleri, odanın yerelinde")]
        [SerializeField] private Rect[] rects = Array.Empty<Rect>();
        [Tooltip("Ekranda tel karşılığı çizilecek node'lar")]
        [SerializeField] private Transform[] nodes = Array.Empty<Transform>();
        [Tooltip("Tuş sırasının ilk ikonunun merkezi, odanın yerelinde")]
        [SerializeField] private Vector2 promptOrigin;

        private GhostScreenPanel _panel;
        private GhostScreenPrompts _prompts;
        private Transform _room;
        private PlayerController _player;
        private GhostView _ghost;
        private GhostScreenTrail _trail;
        private bool[] _grabbed = Array.Empty<bool>();
        private bool _flash;
        private bool _emitting;
        private float _elapsed;
        private float _time;
        private float _nextPose;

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
            Restart();
            Hide();
            _panel.SetShown(false);
            _prompts.Hide();
        }

        private void OnDestroy() => DestroyGhost();

        public void Configure(GhostDemoSO newDemo, Rect[] newRects, Transform[] newNodes, Vector2? newPromptOrigin = null)
        {
            promptOrigin = newPromptOrigin ?? promptOrigin;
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
            if (Application.isPlaying) Advance(Time.deltaTime);
        }

        private void LateUpdate()
        {
            if (Application.isPlaying) SampleTrail();
        }

        /// <summary>Bir kareyi elle ilerletir (Edit Mode testi ve çekimi; Play Mode'da Update/LateUpdate yapar).</summary>
        public void Tick(float deltaTime)
        {
            if (!isActiveAndEnabled) return;
            Advance(deltaTime);
            if (_ghost != null)
            {
                _ghost.TickEyes(deltaTime);
                _ghost.TickEffects(deltaTime);
            }
            SampleTrail();
        }

        private void ApplyLayout()
        {
            var room = GetComponentInParent<Room>(true);
            _room = room != null ? room.transform : transform.parent != null ? transform.parent : transform;
            _panel.Configure(_room, rects, nodes);
            _grabbed = new bool[nodes.Length];
            ApplyClip();
            _prompts.Show(demo, _room.TransformPoint(promptOrigin));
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
            if (recording == null || demo.Length <= 0f || !EnsureGhost()) return;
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
            if (_player == null) _player = FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
            if (_player == null) return false;
            var animation = _player.GetComponentInChildren<PlayerAnimationController>(true);
            if (animation == null) return false;

            _ghost = GhostView.CreateFrom(animation.GetComponent<SpriteRenderer>(), animation.GetComponent<Animator>(),
                GhostEyeSourceFactory.From(_player), GhostEyeSourceFactory.ArmsFrom(_player), null, GhostRole.Screen,
                GhostObjectName, _player.Stats.GravityFlipVisualDuration);
            _ghost.gameObject.hideFlags = HideFlags.DontSave;
            SceneManager.MoveGameObjectToScene(_ghost.gameObject, gameObject.scene);
            ApplyClip();
            _flash = false;

            int poses = Mathf.CeilToInt(Mathf.Max(0.01f, demo.poseFade) / Mathf.Max(0.01f, demo.poseInterval) - 1e-3f) + 1;
            _trail = new GhostScreenTrail(_ghost.gameObject, poses, gameObject.scene);
            return true;
        }

        private void DestroyGhost()
        {
            _trail?.Destroy();
            _trail = null;
            if (_ghost == null) return;
            if (Application.isPlaying) Destroy(_ghost.gameObject);
            else DestroyImmediate(_ghost.gameObject);
            _ghost = null;
        }
    }
}
