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
    /// Oda 10 sapan tutorial'ı: yalnız N1'de, ilk sapan için zamanı durdurur. Sütundan sonrasında (N2 sapanı, kelebek, N3)
    /// oyuncu durdurulmaz; ne yapılacağını hayalet ekranı gösterir. İkinci uçuşta sol stick kabaca kelebeğe bakıyorsa dash tam
    /// kelebeğe gider (<see cref="PlayerController.DashAssistPoint"/>), 8 yöne yuvarlanmaz. Karar mantığı
    /// <see cref="SlingshotTutorialFlow"/>'da; zaman kuralları <see cref="DashJarTutorial"/> ile aynı: pause'u ezmez, çok
    /// oyunculu oturumda çalışmaz, kapanınca ve ölümde zamanı geri verir. Belge: docs/systems/slingshot-tutorial.md.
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
        [Tooltip("Kelebek: ikinci sapanın uçuşu dash menzilinden geçmeli.")]
        [SerializeField] private Fairy fairy;

        private SlingshotTutorialFlow _flow;
        private TutorialTimeScale _time;
        private PlayerHealth _health;
        private SlingshotTutorialStep _lastStep;

        public event Action<SlingshotTutorialStep> StepChanged;

        public SlingshotTutorialStep Step => _flow != null ? _flow.Step : SlingshotTutorialStep.Wait1;

        public Vector2 FairyPosition => fairy != null ? (Vector2)fairy.transform.position : Vector2.zero;
        public Vector2 Node1Position => node1 != null ? (Vector2)node1.position : Vector2.zero;
        public Vector2 Node2Position => node2 != null ? (Vector2)node2.position : Vector2.zero;

        private void Awake()
        {
            if (settings == null || node1 == null || node2 == null || fairy == null)
            {
                Debug.LogError("[SlingshotTutorial] settings, node1, node2 ya da fairy atanmamış, tutorial kapalı.", this);
                enabled = false;
                return;
            }

            if (player == null) player = FindFirstObjectByType<PlayerController>();
            _flow = new SlingshotTutorialFlow(settings);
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

            // Dash başlayınca yön hit-stop sonunda bir kez daha okunur: Dashing'de yardım olduğu gibi kalır.
            if (_flow.Step == SlingshotTutorialStep.Sling2) player.DashAssistPoint = AimsAtFairy() ? FairyPosition : (Vector2?)null;
            else if (_flow.Step != SlingshotTutorialStep.Dashing) player.DashAssistPoint = null;

            if (PauseManager.BlocksGameplay) return;

            if (_flow.IsControllingTime) _time.Apply(_flow.TargetTimeScale);
            else _time.Restore();
        }

        private SlingshotTutorialInput BuildInput()
        {
            Vector2 playerPos = player.PlayerRigidbody.position;
            float threshold = player.Stats.NodeCoincidenceThreshold;

            return new SlingshotTutorialInput
            {
                IsAirborne = player.IsInNormalAir,
                IsOnGround = player.IsInNormalGround,
                HasAnyAnchor = player.LeftAnchor.HasValue || player.RightAnchor.HasValue,
                CanSlingshot = player.CanSlingshot,
                Node1Reachable = CanReach(playerPos, Node1Position, threshold),
                Node2Reachable = CanReach(playerPos, Node2Position, threshold),
                AnchoredToNode = IsAnchoredTo(Node1Position, threshold),
                InSlingshot = player.CurrentState is SlingshotState,
                IsDashing = player.CurrentState is DashState,
                // GravitySign +1 = aşağı çekim: yükselirken Velocity.y > 0, çarpım > 0. Ters yerçekiminde ikisi de döner.
                VelocityAlongGravity = player.Velocity.y * player.GravitySign,
                UnscaledDt = Time.unscaledDeltaTime,
                Paused = PauseManager.BlocksGameplay
            };
        }

        /// <summary>Stick kabaca kelebeğe bakıyor; assisted modda oyuncu nişan almadığı için hep true.</summary>
        private bool AimsAtFairy()
        {
            if (GameplaySettingsSO.Instance.NodeAimMode == NodeAimMode.Auto) return true;
            Vector2 stick = player.Input.LeftStick;
            Vector2 toFairy = FairyPosition - player.PlayerRigidbody.position;
            return stick.magnitude >= StickDeadZone && Vector2.Angle(stick, toFairy) <= settings.AimToleranceDeg;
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

        private void HandleDeath()
        {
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
