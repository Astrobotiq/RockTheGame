using New_Scripts.Player;
using Unity.Cinemachine;
using UnityEngine;

namespace New_Scripts.Tutorial
{
    public enum DashJarCameraFocus
    {
        Player,
        Jar,
        Slingshot
    }

    /// <summary>
    /// Oda 6 kavanoz tutorial'ının kamerası: nişan ve dash adımlarında kavanoz merkezde, dash ve sonrasında oyuncu kamerası,
    /// "slingshot hazır"da son node ile oyuncu birlikte kadrajda. <see cref="CameraController"/>'ın çerçeve override'ını kullanır;
    /// zaman dururken blend ilerlesin diye odak boyunca <see cref="CinemachineBrain.IgnoreTimeScale"/> açılır.
    /// </summary>
    public class DashJarTutorialCamera : MonoBehaviour
    {
        private const int OverridePriority = 100;

        [SerializeField] private DashJarTutorial tutorial;
        [SerializeField] private Transform jar;
        [SerializeField] private Transform slingshotNode;
        [Tooltip("Boşsa sahnedeki PlayerController aranır.")]
        [SerializeField] private PlayerController player;
        [Tooltip("Kameranın odağa varma süresi (sn). Başlangıç önerisi, gamepad ile ayarlanır.")]
        [SerializeField, Min(0.05f)] private float blendTime = 0.35f;

        private Frame _jarFrame;
        private Frame _slingshotFrame;
        private Frame _active;
        private CinemachineBrain _brain;
        private bool _brainIgnoredTimeScale;
        private bool _brainChanged;

        /// <summary>Adıma göre kamera odağı (saf tablo, EditMode testli).</summary>
        public static DashJarCameraFocus FocusFor(DashJarTutorialStep step)
        {
            switch (step)
            {
                case DashJarTutorialStep.Slowing:
                case DashJarTutorialStep.Aim:
                case DashJarTutorialStep.Dash:
                    return DashJarCameraFocus.Jar;
                case DashJarTutorialStep.Refilled:
                    return DashJarCameraFocus.Slingshot;
                default:
                    return DashJarCameraFocus.Player;
            }
        }

        private void Awake()
        {
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            _jarFrame = new Frame(blendTime);
            _slingshotFrame = new Frame(blendTime);
        }

        private void OnEnable()
        {
            if (tutorial == null || jar == null || slingshotNode == null) return;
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
            if (_brainChanged && _active == null && _brain != null && !_brain.IsBlending && Time.timeScale >= 1f)
                RestoreBrain();
        }

        private void OnStepChanged(DashJarTutorialStep step)
        {
            switch (FocusFor(step))
            {
                case DashJarCameraFocus.Jar:
                    Focus(_jarFrame, jar.position);
                    break;
                case DashJarCameraFocus.Slingshot:
                    // Yalnız node ortalansa aşağıdaki oyuncu kadraj dışında kalır: ikisinin ortası. x node'da, duvar dışı görünmesin.
                    float y = player != null
                        ? (slingshotNode.position.y + player.PlayerRigidbody.position.y) * 0.5f
                        : slingshotNode.position.y;
                    Focus(_slingshotFrame, new Vector2(slingshotNode.position.x, y));
                    break;
                default:
                    Release();
                    break;
            }
        }

        private void Focus(Frame frame, Vector2 center)
        {
            var controller = CameraController.Instance;
            var main = Camera.main;
            if (controller == null || main == null) return;

            if (_active != frame)
            {
                // Zoom değişmesin: o anki kamera boyu.
                float size = _active != null ? _active.Settings.cameraSize : main.orthographicSize;
                Release();
                frame.Settings.cameraSize = size;
            }

            frame.Settings.frame = new Rect(center.x - 0.5f, center.y - 0.5f, 1f, 1f);
            _active = frame;

            if (!_brainChanged && main.TryGetComponent(out _brain))
            {
                _brainIgnoredTimeScale = _brain.IgnoreTimeScale;
                _brain.IgnoreTimeScale = true;
                _brainChanged = true;
            }

            controller.RegisterOverride(frame);
        }

        private void Release()
        {
            if (_active == null) return;
            if (CameraController.Instance != null) CameraController.Instance.UnregisterOverride(_active);
            _active = null;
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
