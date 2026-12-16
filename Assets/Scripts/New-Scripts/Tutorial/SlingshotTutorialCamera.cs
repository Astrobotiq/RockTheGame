using New_Scripts.Player;
using Unity.Cinemachine;
using UnityEngine;

namespace New_Scripts.Tutorial
{
    public enum SlingshotCameraFocus
    {
        Player,
        Node1,
        Node2,
        Fairy,
        Node3
    }

    /// <summary>
    /// Oda 10 sapan tutorial'ının kamerası: durma adımlarında oyuncu ile durduğu hedefin (node ya da kelebek) orta noktası.
    /// N3 kadrajın üst kenarından girdiği için <c>Freeze4</c>'te kadraj, inişten önce oyuncu ile N3'ün yerine kurulur.
    /// <see cref="CameraController"/>'ın çerçeve override'ını kullanır (<see cref="DashJarTutorialCamera"/> kalıbı); zaman dururken
    /// blend ilerlesin diye odak boyunca <see cref="CinemachineBrain.IgnoreTimeScale"/> açılır.
    /// </summary>
    public class SlingshotTutorialCamera : MonoBehaviour
    {
        private const int OverridePriority = 100;

        [SerializeField] private SlingshotTutorial tutorial;
        [Tooltip("Boşsa sahnedeki PlayerController aranır.")]
        [SerializeField] private PlayerController player;
        [Tooltip("Kameranın odağa varma süresi (sn). Başlangıç önerisi, gamepad ile ayarlanır.")]
        [SerializeField, Min(0.05f)] private float blendTime = 0.35f;

        private Frame _frame;
        private bool _active;
        private CinemachineBrain _brain;
        private bool _brainIgnoredTimeScale;
        private bool _brainChanged;

        /// <summary>Adıma göre kamera odağı (saf tablo, EditMode testli).</summary>
        public static SlingshotCameraFocus FocusFor(SlingshotTutorialStep step)
        {
            switch (step)
            {
                case SlingshotTutorialStep.Slow1:
                case SlingshotTutorialStep.Hold1:
                    return SlingshotCameraFocus.Node1;
                case SlingshotTutorialStep.Slow2:
                case SlingshotTutorialStep.Hold2:
                    return SlingshotCameraFocus.Node2;
                case SlingshotTutorialStep.Freeze3:
                case SlingshotTutorialStep.AimFairy:
                case SlingshotTutorialStep.DashFairy:
                    return SlingshotCameraFocus.Fairy;
                case SlingshotTutorialStep.Freeze4:
                case SlingshotTutorialStep.Hold4:
                    return SlingshotCameraFocus.Node3;
                default:
                    return SlingshotCameraFocus.Player;
            }
        }

        private void Awake()
        {
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            _frame = new Frame(blendTime);
        }

        private void OnEnable()
        {
            if (tutorial == null) return;
            tutorial.StepChanged += OnStepChanged;
            OnStepChanged(tutorial.Step);
        }

        private void OnDisable()
        {
            if (tutorial != null) tutorial.StepChanged -= OnStepChanged;
            Release();
            RestoreBrain();
        }

        private void LateUpdate()
        {
            // Oyuncuya dönüş blend'i bitince Brain eski haline.
            if (_brainChanged && !_active && _brain != null && !_brain.IsBlending && Time.timeScale >= 1f)
                RestoreBrain();
        }

        private void OnStepChanged(SlingshotTutorialStep step)
        {
            SlingshotCameraFocus focus = FocusFor(step);
            if (focus == SlingshotCameraFocus.Player || player == null)
            {
                Release();
                return;
            }

            Vector2 target;
            switch (focus)
            {
                case SlingshotCameraFocus.Node1: target = tutorial.Node1Position; break;
                case SlingshotCameraFocus.Node2: target = tutorial.Node2Position; break;
                case SlingshotCameraFocus.Fairy: target = tutorial.FairyPosition; break;
                default: target = tutorial.Node3Position; break;
            }

            // Yalnız hedef ortalansa oyuncu kadraj dışında kalır: ikisinin ortası.
            Focus((target + player.PlayerRigidbody.position) * 0.5f);
        }

        private void Focus(Vector2 center)
        {
            var controller = CameraController.Instance;
            var main = Camera.main;
            if (controller == null || main == null) return;

            if (!_active)
            {
                // Zoom değişmesin: o anki kamera boyu.
                _frame.Settings.cameraSize = main.orthographicSize;
            }

            _frame.Settings.frame = new Rect(center.x - 0.5f, center.y - 0.5f, 1f, 1f);
            _active = true;

            if (!_brainChanged && main.TryGetComponent(out _brain))
            {
                _brainIgnoredTimeScale = _brain.IgnoreTimeScale;
                _brain.IgnoreTimeScale = true;
                _brainChanged = true;
            }

            controller.RegisterOverride(_frame);
        }

        private void Release()
        {
            if (!_active) return;
            if (CameraController.Instance != null) CameraController.Instance.UnregisterOverride(_frame);
            _active = false;
        }

        private void RestoreBrain()
        {
            if (!_brainChanged) return;
            if (_brain != null) _brain.IgnoreTimeScale = _brainIgnoredTimeScale;
            _brainChanged = false;
        }

        private sealed class Frame : ICameraOverrideProvider
        {
            public Frame(float blendTime)
            {
                Settings = new CameraOverrideSettings
                {
                    focusType = CameraFocusType.FrameArea,
                    overrideZoom = true,
                    blendTime = blendTime
                };
            }

            public int Priority => OverridePriority;
            public bool IsActive => true;
            public CameraOverrideSettings Settings { get; }
            /// <summary>Çerçeve dünya koordinatında verilir.</summary>
            public Transform FrameSpace => null;
        }
    }
}
