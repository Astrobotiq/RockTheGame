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
    /// Oda 6 kavanoz tutorial'ı: son slingshot'tan sonra hakkı bitmiş oyuncu tepedeyken zamanı durdurur, önce "kavanoza dash at",
    /// kavanoz dash ile kırılınca "slingshot at" der. Karar mantığı <see cref="DashJarTutorialFlow"/>'da; bu bileşen oyuncudan ve
    /// kavanozdan girdileri toplar, zamanı <see cref="TutorialTimeScale"/> ile yazar. Zaman kuralları <see cref="SwingTutorial"/> ile aynı:
    /// pause'u ezmez, çok oyunculu oturumda çalışmaz, kapanınca ve ölümde zamanı geri verir.
    /// Tasarım: docs/superpowers/specs/2026-11-29-fairy-jar-design.md, "Oda 6: kavanoz tutorial'ı".
    /// </summary>
    public class DashJarTutorial : MonoBehaviour
    {
        private const float StickDeadZone = 0.3f;

        [SerializeField] private DashJarTutorialSettingsSO settings;
        [Tooltip("Boşsa sahnedeki PlayerController aranır.")]
        [SerializeField] private PlayerController player;
        [SerializeField] private FairyJar jar;
        [Tooltip("Kavanozdan sonra slingshot atılacak node (katman Grapple).")]
        [SerializeField] private Transform slingshotNode;
        [Tooltip("Oyuncu ile kavanoz arasını kapatan yüzeyler (oyuncunun katı zemin maskesi).")]
        [SerializeField] private LayerMask obstacleMask;

        private DashJarTutorialFlow _flow;
        private TutorialTimeScale _time;
        private PlayerHealth _health;
        private bool _jarBrokenByDash;
        private DashJarTutorialStep _lastStep;
        private readonly RaycastHit2D[] _hits = new RaycastHit2D[8];

        public event Action<DashJarTutorialStep> StepChanged;

        public DashJarTutorialStep Step => _flow != null ? _flow.Step : DashJarTutorialStep.Waiting;

        private void Awake()
        {
            if (settings == null || jar == null || slingshotNode == null)
            {
                Debug.LogError("[DashJarTutorial] settings, jar ya da slingshotNode atanmamış, tutorial kapalı.", this);
                enabled = false;
                return;
            }

            if (player == null) player = FindFirstObjectByType<PlayerController>();
            _flow = new DashJarTutorialFlow(settings);
            _time = new TutorialTimeScale();
        }

        private void OnEnable()
        {
            if (jar != null) jar.Broken += HandleJarBroken;
            if (player == null) return;
            _health = player.GetComponent<PlayerHealth>();
            if (_health != null) _health.OnDeath += HandleDeath;
        }

        private void OnDisable()
        {
            if (jar != null) jar.Broken -= HandleJarBroken;
            if (_health != null) _health.OnDeath -= HandleDeath;
            _health = null;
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

            if (PauseManager.BlocksGameplay) return;

            if (_flow.IsControllingTime) _time.Apply(_flow.TargetTimeScale);
            else _time.Restore();
        }

        private DashJarTutorialInput BuildInput()
        {
            Vector2 playerPos = player.PlayerRigidbody.position;
            Vector2 jarPos = jar.transform.position;
            Vector2 nodePos = slingshotNode.position;
            float threshold = player.Stats.NodeCoincidenceThreshold;

            Vector2 toNode = nodePos - playerPos;
            bool nodeReachable = toNode.sqrMagnitude > 0.0001f
                                 && player.TryCastGrapple(toNode.normalized, out Vector2 found)
                                 && Vector2.Distance(found, nodePos) < threshold;

            Vector2 stick = player.Input.LeftStick;
            Vector2 toJar = jarPos - playerPos;
            bool aimed = stick.magnitude >= StickDeadZone && toJar.sqrMagnitude > 0.0001f
                         && Vector2.Angle(stick, toJar) <= settings.AimToleranceDeg;

            bool anchoredToNode = IsNear(player.LeftAnchor, nodePos, threshold) || IsNear(player.RightAnchor, nodePos, threshold);
            bool anchoredElsewhere = (player.LeftAnchor.HasValue && !IsNear(player.LeftAnchor, nodePos, threshold))
                                     || (player.RightAnchor.HasValue && !IsNear(player.RightAnchor, nodePos, threshold));

            return new DashJarTutorialInput
            {
                IsAirborne = player.IsInNormalAir,
                HasAnyAnchor = player.LeftAnchor.HasValue || player.RightAnchor.HasValue,
                CanSlingshot = player.CanSlingshot,
                HasDashCharge = player.HasDashCharge,
                JarIntact = jar.State != FairyJarState.Broken,
                JarInDashReach = JarInDashReach(playerPos, jarPos),
                AimedAtJar = aimed,
                IsDashing = player.CurrentState is DashState,
                JarBrokenByDash = _jarBrokenByDash,
                NodeReachable = nodeReachable,
                NodeDistance = toNode.magnitude,
                JarRise = toJar.y * player.GravitySign,
                AnchoredToSlingshotNode = anchoredToNode,
                AnchoredElsewhere = anchoredElsewhere,
                InSlingshot = player.CurrentState is SlingshotState,
                // GravitySign +1 = aşağı çekim: yükselirken Velocity.y > 0, çarpım > 0. Ters yerçekiminde ikisi de döner.
                VelocityAlongGravity = player.Velocity.y * player.GravitySign,
                UnscaledDt = Time.unscaledDeltaTime,
                Paused = PauseManager.BlocksGameplay
            };
        }

        /// <summary>Mesafe ≤ dash mesafesi + kavanoz kutusunun yarı köşegeni, ve arada kavanozdan başka engel yok.</summary>
        private bool JarInDashReach(Vector2 playerPos, Vector2 jarPos)
        {
            float halfDiagonal = 0f;
            if (jar.TryGetComponent(out BoxCollider2D box))
            {
                Vector3 s = jar.transform.lossyScale;
                halfDiagonal = new Vector2(box.size.x * Mathf.Abs(s.x), box.size.y * Mathf.Abs(s.y)).magnitude / 2f;
            }
            if (Vector2.Distance(playerPos, jarPos) > player.Stats.DashDistance + halfDiagonal) return false;

            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(obstacleMask);
            int count = Physics2D.Linecast(playerPos, jarPos, filter, _hits);
            for (int i = 0; i < count; i++)
            {
                Collider2D c = _hits[i].collider;
                if (c == null || c.transform.IsChildOf(jar.transform) || c.transform.IsChildOf(player.transform)) continue;
                return false;
            }
            return true;
        }

        private static bool IsNear(Vector2? anchor, Vector2 point, float threshold) =>
            anchor.HasValue && Vector2.Distance(anchor.Value, point) < threshold;

        private void HandleJarBroken(FairyJar _, bool byDash)
        {
            if (byDash) _jarBrokenByDash = true;
        }

        private void HandleDeath()
        {
            _jarBrokenByDash = false;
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
