using New_Scripts.Player;
using UnityEngine;

namespace New_Scripts.Tutorial
{
    /// <summary>
    /// Oda 10 sapan tutorial'ının ipuçları: SLINGSHOT / AGAIN! / SLINGSHOT AGAIN (LT + RT), "OUT OF SLINGSHOT" etiketi,
    /// DASH TO THE BUTTERFLY (LS, sonra dash tuşu). <see cref="SlingshotTutorial.StepChanged"/>'e göre <see cref="TutorialHintGroup"/>
    /// ile açılıp kapanır (unscaled). Başta gizli. "OUT OF SLINGSHOT" etiketi açılırken oyuncunun yanına taşınır.
    /// </summary>
    public class SlingshotTutorialHints : MonoBehaviour
    {
        [SerializeField] private SlingshotTutorial tutorial;
        [Tooltip("Boşsa sahnedeki PlayerController aranır (etiket oyuncunun yanına konur).")]
        [SerializeField] private PlayerController player;
        [Tooltip("SLINGSHOT + LT/RT: ikon ve yazı nesneleri (N1).")]
        [SerializeField] private Transform[] slingshotHint;
        [Tooltip("AGAIN! + LT/RT (N2).")]
        [SerializeField] private Transform[] againHint;
        [Tooltip("OUT OF SLINGSHOT yazısı (yalnız yazı).")]
        [SerializeField] private Transform[] outOfHint;
        [Tooltip("Etiketin kökü: açılırken oyuncunun yanına taşınır.")]
        [SerializeField] private Transform outOfRoot;
        [Tooltip("Etiketin oyuncuya göre yeri.")]
        [SerializeField] private Vector2 outOfOffset = new Vector2(0f, 2.6f);
        [Tooltip("DASH TO THE BUTTERFLY + LS.")]
        [SerializeField] private Transform[] aimHint;
        [Tooltip("DASH TO THE BUTTERFLY + dash tuşu.")]
        [SerializeField] private Transform[] dashHint;
        [Tooltip("SLINGSHOT AGAIN + LT/RT (N3).")]
        [SerializeField] private Transform[] againN3Hint;

        [Header("Hareket (başlangıç önerisi, gamepad ile ayarlanır)")]
        [SerializeField] private float stiffness = 340f;
        [SerializeField] private float damping = 22f;

        private TutorialHintGroup _slingshot, _again, _outOf, _aim, _dash, _againN3;

        /// <summary>Adıma göre hangi ipucu görünür (saf tablo, EditMode testli).</summary>
        public static void VisibleHints(SlingshotTutorialStep step, out bool slingshot, out bool again, out bool outOf,
            out bool aim, out bool dash, out bool againN3)
        {
            slingshot = step == SlingshotTutorialStep.Hold1;
            again = step == SlingshotTutorialStep.Hold2;
            outOf = step == SlingshotTutorialStep.Freeze3;
            aim = step == SlingshotTutorialStep.AimFairy;
            dash = step == SlingshotTutorialStep.DashFairy;
            againN3 = step == SlingshotTutorialStep.Hold4;
        }

        private void Awake()
        {
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            _slingshot = TutorialHintGroup.Create(slingshotHint, stiffness, damping);
            _again = TutorialHintGroup.Create(againHint, stiffness, damping);
            _outOf = TutorialHintGroup.Create(outOfHint, stiffness, damping);
            _aim = TutorialHintGroup.Create(aimHint, stiffness, damping);
            _dash = TutorialHintGroup.Create(dashHint, stiffness, damping);
            _againN3 = TutorialHintGroup.Create(againN3Hint, stiffness, damping);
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

        private void Retarget(SlingshotTutorialStep step, bool snap)
        {
            VisibleHints(step, out bool slingshot, out bool again, out bool outOf, out bool aim, out bool dash, out bool againN3);
            if (outOf && outOfRoot != null && player != null)
                outOfRoot.position = (Vector3)(player.PlayerRigidbody.position + outOfOffset) + new Vector3(0f, 0f, outOfRoot.position.z);
            _slingshot?.SetVisible(slingshot, snap);
            _again?.SetVisible(again, snap);
            _outOf?.SetVisible(outOf, snap);
            _aim?.SetVisible(aim, snap);
            _dash?.SetVisible(dash, snap);
            _againN3?.SetVisible(againN3, snap);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _slingshot?.Tick(dt);
            _again?.Tick(dt);
            _outOf?.Tick(dt);
            _aim?.Tick(dt);
            _dash?.Tick(dt);
            _againN3?.Tick(dt);
        }
    }
}
