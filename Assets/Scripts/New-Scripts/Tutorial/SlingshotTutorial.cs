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
    /// Oda 10 sapan tutorial'ı: N1 ve N2'de sapanı iki kez durdurup öğretir, ikinci sapanın bitiminde kelebeği uçurup getirir,
    /// kelebek alınınca N3'ü ekranın üstünden indirir ve son bir kez daha durdurur. Karar mantığı <see cref="SlingshotTutorialFlow"/>'da;
    /// bu bileşen girdileri toplar, zamanı <see cref="TutorialTimeScale"/> ile yazar, kelebeği ve N3'ü yönetir. Zaman kuralları
    /// <see cref="DashJarTutorial"/> ile aynı: pause'u ezmez, çok oyunculu oturumda çalışmaz (kelebek ve N3 baştan görünür), kapanınca
    /// ve ölümde zamanı geri verir. Plan: docs/sapan-tutorial-plani.md, belge: docs/systems/slingshot-tutorial.md.
    /// </summary>
    public class SlingshotTutorial : MonoBehaviour
    {
        private const float StickDeadZone = 0.3f;
        private const float MinFairyOffset = 1.5f;

        [SerializeField] private SlingshotTutorialSettingsSO settings;
        [Tooltip("Boşsa sahnedeki PlayerController aranır.")]
        [SerializeField] private PlayerController player;
        [Tooltip("İlk sapan node'u (başlangıç zemininden).")]
        [SerializeField] private Transform node1;
        [Tooltip("İkinci sapan node'u (sütundan).")]
        [SerializeField] private Transform node2;
        [Tooltip("Üçüncü node: başta gizli, kelebek alınınca üstten iner.")]
        [SerializeField] private TutorialNodeDrop node3;
        [Tooltip("Başta gizli, ikinci sapandan sonra uçarak gelen kelebek.")]
        [SerializeField] private Fairy fairy;
        [Tooltip("Kelebeğin önüne geçen yüzeyler (oyuncunun katı zemin maskesi).")]
        [SerializeField] private LayerMask obstacleMask;

        private SlingshotTutorialFlow _flow;
        private TutorialTimeScale _time;
        private PlayerHealth _health;
        private New_Scripts.Collectible.Collectible _fairyCollectible;
        private bool _fairyCollected;
        private bool _fairyArriving;
        private SlingshotTutorialStep _lastStep;
        private bool _started;

        public event Action<SlingshotTutorialStep> StepChanged;

        public SlingshotTutorialStep Step => _flow != null ? _flow.Step : SlingshotTutorialStep.Wait1;

        /// <summary>Kelebeğin durduğu (ya da duracağı) yer; <c>Freeze3</c> girişinde hesaplanır.</summary>
        public Vector2 FairyPosition { get; private set; }

        public Vector2 Node1Position => node1 != null ? (Vector2)node1.position : Vector2.zero;
        public Vector2 Node2Position => node2 != null ? (Vector2)node2.position : Vector2.zero;
        public Vector2 Node3Position => node3 != null ? (Vector2)node3.RestPosition : Vector2.zero;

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

        // Fairy.Awake'ten sonra: kelebek ve N3 başta gizli. Çok oyunculuda oda herkes için aynı kalır (ikisi de görünür).
        private void Start()
        {
            _started = true;
            if (!PauseManager.IsPauseBlocked) HideProps();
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
            // Oda uyutulursa, sahne kapanırsa ya da pause'dan Retry/Quit seçilirse zaman takılı kalmasın.
            _time?.Restore();
        }

        private void Update()
        {
            if (_flow == null || player == null || !_started) return;

            if (PauseManager.IsPauseBlocked)
            {
                _time.Restore();
                return;
            }

            if (!player.gameObject.activeInHierarchy) return;

            _flow.Tick(BuildInput());
            PublishStep();

            if (PauseManager.BlocksGameplay) return;

            if (_flow.IsControllingTime) _time.Apply(_flow.TargetTimeScale);
            else _time.Restore();
        }

        private SlingshotTutorialInput BuildInput()
        {
            Vector2 playerPos = player.PlayerRigidbody.position;
            float threshold = player.Stats.NodeCoincidenceThreshold;
            Vector2 n3 = Node3Position;

            Vector2 stick = player.Input.LeftStick;
            Vector2 toFairy = FairyPosition - playerPos;
            bool aimed = stick.magnitude >= StickDeadZone && toFairy.sqrMagnitude > 0.0001f
                         && Vector2.Angle(stick, toFairy) <= settings.AimToleranceDeg;

            bool anchoredToNode = IsAnchoredTo(Node1Position, threshold) || IsAnchoredTo(Node2Position, threshold)
                                  || IsAnchoredTo(n3, threshold);

            return new SlingshotTutorialInput
            {
                IsAirborne = player.IsInNormalAir,
                IsOnGround = player.IsInNormalGround,
                HasAnyAnchor = player.LeftAnchor.HasValue || player.RightAnchor.HasValue,
                CanSlingshot = player.CanSlingshot,
                Node1Reachable = CanReach(playerPos, Node1Position, threshold),
                Node2Reachable = CanReach(playerPos, Node2Position, threshold),
                Node3Reachable = node3.IsSettled && CanReach(playerPos, n3, threshold),
                AnchoredToNode = anchoredToNode,
                InSlingshot = player.CurrentState is SlingshotState,
                InSlingshotFlight = player.CurrentState is NormalState { IsSlingshotFlight: true, IsOnGround: false },
                FairyArrived = _fairyArriving && fairy.State == FairyState.Live,
                AimedAtFairy = aimed,
                SkipAim = GameplaySettingsSO.Instance.NodeAimMode == NodeAimMode.Auto,
                IsDashing = player.CurrentState is DashState,
                FairyCollected = _fairyCollected,
                Node3Settled = node3.IsSettled,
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

        // ---- Kelebek ve N3 ----

        private void HideProps()
        {
            fairy.Hide();
            node3.Hide();
            _fairyArriving = false;
            _fairyCollected = false;
        }

        /// <summary>
        /// Kelebek, sapan dash'inin bittiği yerden fırlatış yönünde (8 yöne yuvarlanmış, dash'in gideceği yön) durur:
        /// ham yönde durursa dash ıskalar. Önünde zemin varsa mesafe kısalır. Kadraj dışından, arkadan ve yukarıdan uçarak gelir.
        /// </summary>
        private void PlaceFairy()
        {
            Vector2 origin = player.PlayerRigidbody.position;
            Vector2 dir = DashDirection.Snap8(player.Velocity, player.Stats.DashAxisSnapAngle, player.FacingDirection);

            float offset = settings.FairyOffset;
            RaycastHit2D hit = Physics2D.Raycast(origin, dir, offset + 0.5f, obstacleMask);
            if (hit.collider != null) offset = Mathf.Max(MinFairyOffset, hit.distance - 0.5f);

            FairyPosition = origin + dir * offset;
            float far = settings.FairyStartDistance;
            Vector2 from = FairyPosition + new Vector2(-dir.x * 0.8f, 0.6f) * far;
            fairy.ArriveFrom(from, FairyPosition, settings.FairyArriveDuration);
            _fairyArriving = true;
        }

        private void HandleFairyCollected(New_Scripts.Collectible.Collectible _) => _fairyCollected = true;

        private void HandleDeath()
        {
            _flow?.Reset();
            _time?.Restore();
            // Bittiyse kelebek ve N3 yerinde kalır (oda normal bir bölüm olur); değilse yeniden gizlenir.
            if (_flow != null && _flow.Step != SlingshotTutorialStep.Done && !PauseManager.IsPauseBlocked) HideProps();
            if (_flow != null) PublishStep();
        }

        private void PublishStep()
        {
            if (_flow.Step == _lastStep) return;
            _lastStep = _flow.Step;

            // Önce kelebek ve N3, sonra dinleyiciler (kamera ve ipuçları konumları okur).
            if (_lastStep == SlingshotTutorialStep.Freeze3) PlaceFairy();
            else if (_lastStep == SlingshotTutorialStep.Freeze4) node3.Drop();

            StepChanged?.Invoke(_lastStep);
        }
    }
}
