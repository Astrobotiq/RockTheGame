using UnityEngine;

namespace New_Scripts.Tutorial
{
    /// <summary>
    /// Oda 6 kavanoz tutorial'ının üç ipucunu ("Aim at Jar" + LS, "Dash" + Batı tuşu, "Slingshot Ready" + LT+RT)
    /// <see cref="DashJarTutorial.StepChanged"/>'e göre <see cref="TutorialHintGroup"/> ile açıp kapatır (unscaled). Başta gizli.
    /// </summary>
    public class DashJarTutorialHints : MonoBehaviour
    {
        [SerializeField] private DashJarTutorial tutorial;
        [Tooltip("Aim at Jar + LS: ikon ve yazı nesneleri.")]
        [SerializeField] private Transform[] aimHint;
        [Tooltip("Dash + Batı tuşu: ikon ve yazı nesneleri.")]
        [SerializeField] private Transform[] dashHint;
        [Tooltip("Slingshot Ready + LT+RT: ikon ve yazı nesneleri.")]
        [SerializeField] private Transform[] readyHint;

        [Header("Hareket (başlangıç önerisi, gamepad ile ayarlanır)")]
        [SerializeField] private float stiffness = 340f;
        [SerializeField] private float damping = 22f;

        private TutorialHintGroup _aim, _dash, _ready;

        /// <summary>Adıma göre hangi ipucu görünür (saf tablo, EditMode testli).</summary>
        public static void VisibleHints(DashJarTutorialStep step, out bool aim, out bool dash, out bool ready)
        {
            aim = step == DashJarTutorialStep.Aim;
            dash = step == DashJarTutorialStep.Dash;
            ready = step == DashJarTutorialStep.Refilled;
        }

        private void Awake()
        {
            _aim = TutorialHintGroup.Create(aimHint, stiffness, damping);
            _dash = TutorialHintGroup.Create(dashHint, stiffness, damping);
            _ready = TutorialHintGroup.Create(readyHint, stiffness, damping);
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

        private void OnStepChanged(DashJarTutorialStep step) => Retarget(step, snap: false);

        private void Retarget(DashJarTutorialStep step, bool snap)
        {
            VisibleHints(step, out bool aim, out bool dash, out bool ready);
            _aim?.SetVisible(aim, snap);
            _dash?.SetVisible(dash, snap);
            _ready?.SetVisible(ready, snap);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _aim?.Tick(dt);
            _dash?.Tick(dt);
            _ready?.Tick(dt);
        }
    }
}
