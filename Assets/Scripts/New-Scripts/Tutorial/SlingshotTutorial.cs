using System;
using New_Scripts.Collectible;
using New_Scripts.Death;
using New_Scripts.Pause;
using New_Scripts.Player;
using New_Scripts.Player.States;
using UnityEngine;

namespace New_Scripts.Tutorial
{
    /// <summary>
    /// Oda 10 sapan tutorial'ı (oda 6'nın yerini aldı): N1'de ilk sapanı durdurup öğretir, N2'ye sapan serbest, ikinci sapanın bitiminde
    /// zamanı durdurup "kelebeğe dash at" der, kelebek alınınca N3'te bir kez daha durdurup son sapanı bekler. Kelebek ve N3 elle yerleştirilmiş, baştan sahnede; tutorial yalnızca zamanı ve ipuçlarını
    /// yönetir. Dash, kelebek adımlarında kelebeğe yardım eder (<see cref="PlayerController.DashAssistPoint"/>): kelebek oyuncunun
    /// donduğu yerden dash menzilinde olmalı ama yönü 8 yöne yuvarlanmaz. Karar mantığı <see cref="SlingshotTutorialFlow"/>'da;
    /// zaman kuralları <see cref="DashJarTutorial"/> ile aynı: pause'u ezmez, çok oyunculu oturumda çalışmaz, kapanınca ve ölümde zamanı
    /// geri verir. Belge: docs/systems/slingshot-tutorial.md.
    /// </summary>
    public class SlingshotTutorial : MonoBehaviour
    {
        private const float StickDeadZone = 0.3f;

        [SerializeField] private SlingshotTutorialSettingsSO settings;
        [Tooltip("Boşsa sahnedeki PlayerController aranır.")]
        [SerializeField] private PlayerController player;
        [Tooltip("İlk sapan node'u (başlangıç zemininden).")]
        [SerializeField] private Transform node1;
        [Tooltip("İkinci sapan node'u (sütundan).")]
        [SerializeField] private Transform node2;
        [Tooltip("Üçüncü sapan node'u (kelebekten sonra).")]
        [SerializeField] private Transform node3;
        [Tooltip("Kelebek: ikinci sapanın bitişinde oyuncunun dash menzilinde olmalı.")]
        [SerializeField] private Fairy fairy;

        private SlingshotTutorialFlow _flow;
        private TutorialTimeScale _time;
        private PlayerHealth _health;
        private New_Scripts.Collectible.Collectible _fairyCollectible;
        private bool _fairyCollected;
        private SlingshotTutorialStep _lastStep;

        public event Action<SlingshotTutorialStep> StepChanged;

        public SlingshotTutorialStep Step => _flow != null ? _flow.Step : SlingshotTutorialStep.Wait1;

        public Vector2 FairyPosition => fairy != null ? (Vector2)fairy.transform.position : Vector2.zero;
        public Vector2 Node1Position => node1 != null ? (Vector2)node1.position : Vector2.zero;
        public Vector2 Node3Position => node3 != null ? (Vector2)node3.position : Vector2.zero;
        public Vector2 Node2Position => node2 != null ? (Vector2)node2.position : Vector2.zero;

        private void Awake()
        {
            if (settings == null || node1 == null || node2 == null || node3 == null || fairy == null)
            {
                Debug.LogError("[SlingshotTutorial] settings, node1, node2, node3 ya da fairy atanmamış, tutorial kapalı.", this);
                enabled = false;
                return;
            }

            if (player == null) player = FindFirstObjectByType<PlayerController>();
            _flow = new SlingshotTutorialFlow(settings);
            _time = new TutorialTimeScale();
            _fairyCollectible = fairy.GetComponent<New_Scripts.Collectible.Collectible>();
        }

        private void OnEnable()
        {
            if (_fairyCollectible != null) _fairyCollectible.OnCollected += HandleFairyCollected;
            if (player == null) return;
            _health = player.GetComponent<PlayerHealth>();
            if (_health != null) _health.OnDeath += HandleDeath;
        }

        private void OnDisable()
        {
            if (_fairyCollectible != null) _fairyCollectible.OnCollected -= HandleFairyCollected;
            if (_health != null) _health.OnDeath -= HandleDeath;
            _health = null;
            if (player != null) player.DashAssistPoint = null;
            // Oda uyutulursa, sahne kapanırsa ya da pause'dan Retry/Quit seçilirse zaman takılı kalmasın.
            _time?.Restore();
        }

        private void Update()
        {
            if (_flow == null || player == null) return;

            if (PauseManager.IsPauseBlocked)
            {
                _time.Restore();
                return;
            }

            if (!player.gameObject.activeInHierarchy) return;

            _flow.Tick(BuildInput());
            PublishStep();

            // Dash yardımı yalnızca kelebek adımlarında; bittiğinde ya da ölünce hemen kalkar.
            SlingshotTutorialStep step = _flow.Step;
            bool assist = step == SlingshotTutorialStep.AimFairy || step == SlingshotTutorialStep.DashFairy
                          || step == SlingshotTutorialStep.Freeze3 || (step == SlingshotTutorialStep.Dashing && !_fairyCollected);
            player.DashAssistPoint = assist ? FairyPosition : (Vector2?)null;

            if (PauseManager.BlocksGameplay) return;

            if (_flow.IsControllingTime) _time.Apply(_flow.TargetTimeScale);
            else _time.Restore();
        }

        private SlingshotTutorialInput BuildInput()
        {
            Vector2 playerPos = player.PlayerRigidbody.position;
            float threshold = player.Stats.NodeCoincidenceThreshold;

            Vector2 stick = player.Input.LeftStick;
            Vector2 toFairy = FairyPosition - playerPos;
            bool aimed = stick.magnitude >= StickDeadZone && toFairy.sqrMagnitude > 0.0001f
                         && Vector2.Angle(stick, toFairy) <= settings.AimToleranceDeg;

            return new SlingshotTutorialInput
            {
                IsAirborne = player.IsInNormalAir,
                IsOnGround = player.IsInNormalGround,
                HasAnyAnchor = player.LeftAnchor.HasValue || player.RightAnchor.HasValue,
                CanSlingshot = player.CanSlingshot,
                Node1Reachable = CanReach(playerPos, Node1Position, threshold),
                Node2Reachable = CanReach(playerPos, Node2Position, threshold),
                Node3Reachable = CanReach(playerPos, Node3Position, threshold),
                AnchoredToNode = IsAnchoredTo(Node1Position, threshold) || IsAnchoredTo(Node3Position, threshold),
                InSlingshot = player.CurrentState is SlingshotState,
                InSlingshotFlight = player.CurrentState is NormalState { IsSlingshotFlight: true, IsOnGround: false },
                FairyDistance = toFairy.magnitude,
                DashRange = player.Stats.DashDistance,
                AimedAtFairy = aimed,
                SkipAim = GameplaySettingsSO.Instance.NodeAimMode == NodeAimMode.Auto,
                IsDashing = player.CurrentState is DashState,
                FairyCollected = _fairyCollected,
                // GravitySign +1 = aşağı çekim: yükselirken Velocity.y > 0, çarpım > 0. Ters yerçekiminde ikisi de döner.
                VelocityAlongGravity = player.Velocity.y * player.GravitySign,
                UnscaledDt = Time.unscaledDeltaTime,
                Paused = PauseManager.BlocksGameplay
            };
        }

        /// <summary>Oyuncudan node'a kanca atılabiliyor ve vuran, o node (başka bir şey araya girmiyor).</summary>
        private bool CanReach(Vector2 playerPos, Vector2 nodePos, float threshold)
        {
            Vector2 toNode = nodePos - playerPos;
            return toNode.sqrMagnitude > 0.0001f
                   && player.TryCastGrapple(toNode.normalized, out Vector2 found)
                   && Vector2.Distance(found, nodePos) < threshold;
        }

        private bool IsAnchoredTo(Vector2 point, float threshold) =>
            (player.LeftAnchor.HasValue && Vector2.Distance(player.LeftAnchor.Value, point) < threshold)
            || (player.RightAnchor.HasValue && Vector2.Distance(player.RightAnchor.Value, point) < threshold);

        private void HandleFairyCollected(New_Scripts.Collectible.Collectible _) => _fairyCollected = true;

        private void HandleDeath()
        {
            _fairyCollected = false;
            player.DashAssistPoint = null;
            _flow?.Reset();
            _time?.Restore();
            if (_flow != null) PublishStep();
        }

        private void PublishStep()
        {
            if (_flow.Step == _lastStep) return;
            _lastStep = _flow.Step;
            StepChanged?.Invoke(_lastStep);
        }
    }
}
