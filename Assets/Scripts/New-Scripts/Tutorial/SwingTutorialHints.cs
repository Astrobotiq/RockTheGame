using UnityEngine;

namespace New_Scripts.Tutorial
{
    /// <summary>
    /// Swing tutorial'ının iki ipucunu (1: kolu çevir + RS, 2: ateşle + RT) <see cref="SwingTutorial.StepChanged"/>'e
    /// göre gösterir/gizler. Giriş ve çıkış <see cref="TutorialHintGroup"/> (UiSpring ölçeği), unscaled zamanla (tutorial zamanı
    /// yavaşlatırken/durdururken de çalışmalı). Başta gizli; görünürken düz durur (nefes yok).
    /// <para>
    /// Bir ipucu, grubun yalnızca ikon (<c>Animation</c>) ve yazı (<c>Tutorial-Text</c>) parçalarıdır; grubun kökü
    /// ve içindeki "SWING" yazısı (<c>TextEffect</c>) hep açık kalır, tutorial'dan bağımsız sallanır.
    /// </para>
    /// </summary>
    public class SwingTutorialHints : MonoBehaviour
    {
        [SerializeField] private SwingTutorial tutorial;
        [Tooltip("Move Right Arm + RS animasyonu: ikon ve yazı nesneleri.")]
        [SerializeField] private Transform[] armHint;
        [Tooltip("Right Grapple + RT animasyonu: ikon ve yazı nesneleri.")]
        [SerializeField] private Transform[] fireHint;

        [Header("Hareket (başlangıç önerisi, gamepad ile ayarlanır)")]
        [SerializeField] private float stiffness = 340f;
        [SerializeField] private float damping = 22f;

        private TutorialHintGroup _arm;
        private TutorialHintGroup _fire;

        /// <summary>Adıma göre hangi ipucu görünür (saf tablo, EditMode testli).</summary>
        public static void VisibleHints(SwingTutorialStep step, out bool arm, out bool fire)
        {
            arm = step == SwingTutorialStep.Slowing || step == SwingTutorialStep.Aim;
            fire = step == SwingTutorialStep.Fire;
        }

        private void Awake()
        {
            _arm = TutorialHintGroup.Create(armHint, stiffness, damping);
            _fire = TutorialHintGroup.Create(fireHint, stiffness, damping);
        }

        private void OnEnable()
        {
            if (tutorial == null) return;
            tutorial.StepChanged += OnStepChanged;
            // Oda uyandığında mevcut adıma anında oturur.
            Retarget(tutorial.Step, snap: true);
        }

        private void OnDisable()
        {
            if (tutorial != null) tutorial.StepChanged -= OnStepChanged;
        }

        private void OnStepChanged(SwingTutorialStep step) => Retarget(step, snap: false);

        private void Retarget(SwingTutorialStep step, bool snap)
        {
            VisibleHints(step, out bool arm, out bool fire);
            _arm?.SetVisible(arm, snap);
            _fire?.SetVisible(fire, snap);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _arm?.Tick(dt);
            _fire?.Tick(dt);
        }
    }
}
