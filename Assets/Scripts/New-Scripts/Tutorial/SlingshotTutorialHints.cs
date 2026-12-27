using UnityEngine;

namespace New_Scripts.Tutorial
{
    /// <summary>
    /// Oda 10 sapan tutorial'ının ipucu: N1'de zaman dururken LT + RT. <see cref="SlingshotTutorial.StepChanged"/>'e göre
    /// <see cref="TutorialHintGroup"/> ile açılıp kapanır (unscaled). Başta gizli.
    /// </summary>
    public class SlingshotTutorialHints : MonoBehaviour
    {
        [SerializeField] private SlingshotTutorial tutorial;
        [Tooltip("SLINGSHOT + LT/RT: ikon ve yazı nesneleri (N1).")]
        [SerializeField] private Transform[] slingshotHint;

        [Header("Hareket (başlangıç önerisi, gamepad ile ayarlanır)")]
        [SerializeField] private float stiffness = 340f;
        [SerializeField] private float damping = 22f;

        private TutorialHintGroup _slingshot;

        /// <summary>İpucu bu adımda görünür mü (saf tablo, EditMode testli).</summary>
        public static bool IsHintVisible(SlingshotTutorialStep step) => step == SlingshotTutorialStep.Hold1;

        private void Awake()
        {
            _slingshot = TutorialHintGroup.Create(slingshotHint, stiffness, damping);
        }

        private void OnEnable()
        {
            if (tutorial == null) return;
            tutorial.StepChanged += OnStepChanged;
            Retarget(tutorial.Step, snap: true);
        }

        private void OnDisable()
        {
            if (tutorial != null) tutorial.StepChanged -= OnStepChanged;
        }

        private void OnStepChanged(SlingshotTutorialStep step) => Retarget(step, snap: false);

        private void Retarget(SlingshotTutorialStep step, bool snap) => _slingshot?.SetVisible(IsHintVisible(step), snap);

        private void Update() => _slingshot?.Tick(Time.unscaledDeltaTime);
    }
}
