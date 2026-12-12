using System;
using New_Scripts.Death;
using New_Scripts.Pause;
using New_Scripts.Player;
using New_Scripts.Player.States;
using UnityEngine;

namespace New_Scripts.Tutorial
{
    /// <summary>Tutorial'ın öğrettiği kol: nişan o kolun stick'iyle, ateş o kolun tetiğiyle.</summary>
    public enum SwingTutorialArm
    {
        Right,
        Left
    }

    /// <summary>
    /// Oda 5'teki ilk node için swing tutorial'ı: oyuncu havada ve node erişilebilirken zamanı yavaşlatır,
    /// tepede bekletir, tutununca normale döndürür. Karar mantığı <see cref="SwingTutorialFlow"/>'da; bu bileşen
    /// oyuncudan girdileri toplar, <c>Time.timeScale</c>/<c>fixedDeltaTime</c>'ı yazar ve geri yükler.
    /// Tasarım: docs/swing-tutorial-plani.md.
    /// </summary>
    public class SwingTutorial : MonoBehaviour
    {
        [SerializeField] private SwingTutorialSettingsSO settings;
        [Tooltip("Boşsa sahnedeki PlayerController aranır.")]
        [SerializeField] private PlayerController player;
        [Tooltip("Öğretilen node (katman Grapple).")]
        [SerializeField] private Transform node;
        [Tooltip("Nişan hangi stick ile alınıyor. Tutunma hangi kolla olursa olsun başarılı sayılır.")]
        [SerializeField] private SwingTutorialArm arm = SwingTutorialArm.Right;

        private SwingTutorialFlow _flow;
        private PlayerHealth _health;
        private TutorialTimeScale _time;
        private SwingTutorialStep _lastStep;

        /// <summary>Adım değiştiğinde tetiklenir (ipuçları buna bağlanır).</summary>
        public event Action<SwingTutorialStep> StepChanged;

        public SwingTutorialStep Step => _flow != null ? _flow.Step : SwingTutorialStep.Waiting;

        /// <summary>Oyuncu assisted modda: nişan kendiliğinden, ipucunda stick yok.</summary>
        public bool IsAssistedAim => player != null && player.IsAssistedAim;

        private void Awake()
        {
            if (settings == null || node == null)
            {
                Debug.LogError("[SwingTutorial] settings ya da node atanmamış, tutorial kapalı.", this);
                enabled = false;
                return;
            }

            if (player == null) player = FindFirstObjectByType<PlayerController>();
            _flow = new SwingTutorialFlow(settings);
            _time = new TutorialTimeScale();
        }

        private void OnEnable()
        {
            if (player == null) return;
            _health = player.GetComponent<PlayerHealth>();
            if (_health != null) _health.OnDeath += HandleDeath;
        }

        private void OnDisable()
        {
            if (_health != null) _health.OnDeath -= HandleDeath;
            _health = null;
            // Oda uyutulursa ya da sahne kapanırsa zaman takılı kalmasın.
            _time?.Restore();
        }

        private void Update()
        {
            if (_flow == null || player == null) return;

            // Çok oyunculu yarışta timeScale yerel kalır ama rakibin hayaletini de yavaşlatır: tutorial çalışmaz.
            if (PauseManager.IsPauseBlocked)
            {
                _time.Restore();
                return;
            }

            // Ölüyken (oyuncu kapalı) girdi yok; ölüm HandleDeath'te işlendi.
            if (!player.gameObject.activeInHierarchy) return;

            _flow.Tick(BuildInput());
            PublishStep();

            // Pause'da timeScale'e yazılmaz: PauseManager kendi sakladığı değeri devamda geri verir.
            if (PauseManager.BlocksGameplay) return;

            if (_flow.IsControllingTime) _time.Apply(_flow.TargetTimeScale);
            else _time.Restore();
        }

        private SwingTutorialInput BuildInput()
        {
            Vector2 playerPos = player.PlayerRigidbody.position;
            Vector2 nodePos = node.position;
            float threshold = player.Stats.NodeCoincidenceThreshold;

            Vector2 toNode = nodePos - playerPos;
            bool reachable = toNode.sqrMagnitude > 0.0001f
                             && player.TryCastGrapple(toNode.normalized, out Vector2 found)
                             && Vector2.Distance(found, nodePos) < threshold;

            // Öğretilen kol şimdi atılsa hangi node'u bulurdu: normal modda stick'inin seçtiği, assisted modda
            // otomatik hedef (docs/otomatik-nisan-plani.md §5).
            bool right = arm == SwingTutorialArm.Right;
            Vector2 stick = right ? player.Input.RightStick : player.Input.LeftStick;
            bool aimed = player.TryCastGrapple(right ? ActiveArm.Right : ActiveArm.Left, stick, out Vector2 aimedPoint, out _)
                         && Vector2.Distance(aimedPoint, nodePos) < threshold;

            return new SwingTutorialInput
            {
                IsAirborne = player.IsInNormalAir,
                HasAnyAnchor = player.LeftAnchor.HasValue || player.RightAnchor.HasValue,
                NodeReachable = reachable,
                AimedAtNode = aimed,
                AnchoredToNode = IsAnchoredToNode(player.LeftAnchor, nodePos, threshold)
                                 || IsAnchoredToNode(player.RightAnchor, nodePos, threshold),
                VelocityY = player.Velocity.y,
                UnscaledDt = Time.unscaledDeltaTime,
                Paused = PauseManager.BlocksGameplay
            };
        }

        private static bool IsAnchoredToNode(Vector2? anchor, Vector2 nodePos, float threshold)
        {
            return anchor.HasValue && Vector2.Distance(anchor.Value, nodePos) < threshold;
        }

        private void HandleDeath()
        {
            _flow?.Reset();
            _time?.Restore();
            PublishStep();
        }

        private void PublishStep()
        {
            if (_flow.Step == _lastStep) return;
            _lastStep = _flow.Step;
            StepChanged?.Invoke(_lastStep);
        }
    }
}
