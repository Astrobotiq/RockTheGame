using New_Scripts.Pause;
using New_Scripts.Player.IFramePauseable;
using New_Scripts.Player.Nodes.Rotation;
using UnityEngine;

namespace New_Scripts.Player.Nodes.Spiral
{
    public enum SpinDirection
    {
        Clockwise,
        CounterClockwise
    }

    /// <summary>
    /// Tek kancayla tutunulan oyuncuyu kendi yönünde döndüren node (docs/spiral-node-tasarimi.md).
    /// Motoru SwingingState çalıştırır; bu bileşen yönü, hedef hızı ve ters dönen spiralin durumunu taşır.
    /// reverseEveryDegrees > 0 ise ters dönen spiraldir: tutunurken o kadar dönünce yön değiştirir.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class SpiralNode : MonoBehaviour, IGrabReactive
    {
        [Tooltip("Başlangıç dönüş yönü. Ters dönen spiral bırakılınca bu yöne döner.")]
        [SerializeField] private SpinDirection direction = SpinDirection.CounterClockwise;

        [Tooltip("Oyuncuyu döndürdüğü teğet hız (birim/sn).")]
        [SerializeField] private float targetSpeed = 32f;

        [Tooltip("0 = normal spiral (hiç yön değiştirmez). > 0 = ters dönen spiral: tutunurken bu kadar derece dönünce yön değiştirir.")]
        [SerializeField] private float reverseEveryDegrees = 0f;

        [Tooltip("Kimse tutunmuyorken görselin dönüş hızını hesaplamak için varsayılan ip boyu.")]
        [SerializeField] private float idleReferenceRadius = 3f;

        [Header("Görsel")]
        [Tooltip("UI/SpiralNode materyalli renderer. Açı script'ten sürülür: hit-stop ve pause'da durur.")]
        [SerializeField] private Renderer visual;

        [Tooltip("Ters dönen spiral: çevrildikten (ya da bırakıldıktan) sonra düz koldan tam kıvrıma sarılma süresi (sn).")]
        [SerializeField] private float rewindDuration = 0.4f;

        private static readonly int AngleId = Shader.PropertyToID("_Angle");
        private static readonly int DirectionId = Shader.PropertyToID("_Direction");
        private static readonly int CurlId = Shader.PropertyToID("_Curl");
        private static readonly int GlowId = Shader.PropertyToID("_Glow");
        private static readonly int PulsePosId = Shader.PropertyToID("_PulsePos");
        private static readonly int PulseAmpId = Shader.PropertyToID("_PulseAmp");
        private static readonly int DotScaleId = Shader.PropertyToID("_DotScale");
        private static readonly int PulseSizeId = Shader.PropertyToID("_PulseSize");
        private static readonly int PulseTimeId = Shader.PropertyToID("_PulseTime");
        private const float DimGlow = -0.6f;

        // Çizgide yürüyen şişkinlik (tutunma dışa, bırakma içe). Yaş < 0 iken yok.
        private float _pulseAge = -1f;
        private int _pulseDirection;
        private int _heldArms;

        private MaterialPropertyBlock _block;
        private float _visualAngle;
        private float _glow;
        private bool _dimmed;
        // Görsel kıvrım: 1 = tam spiral, 0 = düz kol. Ters dönen spiralde 1 − ReverseProgress'i izler.
        private float _curl = 1f;
        private int _visualSign;

        private bool _flipped;
        private SpiralReverseCounter _reverseCounter;

        public int SpinSign => (direction == SpinDirection.CounterClockwise ? 1 : -1) * (_flipped ? -1 : 1);
        public float TargetSpeed => targetSpeed;
        public float ReverseEveryDegrees => reverseEveryDegrees;
        public bool IsReversing => reverseEveryDegrees > 0f;
        public bool IsConnected { get; private set; }

        /// <summary>Bağlı oyuncunun açısal hızı (derece/sn, işaretli); görsel için.</summary>
        public float ReportedAngularSpeed { get; private set; }

        protected PlayerController ConnectedPlayer { get; private set; }

        /// <summary>Ters dönen spiral yön değiştirdiğinde (ses, titreşim, görsel).</summary>
        public event System.Action Reversed;

        /// <summary>Ters dönen spiralde bir sonraki çevrilmeye ilerleme (0..1); normal spiralde 0.</summary>
        public float ReverseProgress => _reverseCounter != null ? _reverseCounter.Progress : 0f;

        public void OnGrabbed(ActiveArm arm, Vector2 worldPoint)
        {
            _heldArms |= 1 << (int)arm;
            StartPulse(1);
        }

        public void OnReleased(ActiveArm arm)
        {
            _heldArms &= ~(1 << (int)arm);
            if (_heldArms == 0) StartPulse(-1);
        }

        private void StartPulse(int direction)
        {
            if (!isActiveAndEnabled) return;
            _pulseDirection = direction;
            _pulseAge = 0f;
        }

        private void OnDisable() => _pulseAge = -1f;

        public void Connect(PlayerController player)
        {
            ConnectedPlayer = player;
            IsConnected = true;
            _dimmed = false;
            _glow = 1f; // tutunma darbesi
            _reverseCounter = IsReversing ? new SpiralReverseCounter(reverseEveryDegrees) : null;
        }

        /// <summary>
        /// Motorun çalıştığı her adımda çağrılır. Ters dönen spiralde spin yönünde reverseEveryDegrees birikince
        /// yön değişir ve Reversed tetiklenir; sayaç sıfırlanıp tekrar saymaya başlar.
        /// </summary>
        public void TickReverse(Vector2 playerPos, Vector2 anchorPos)
        {
            if (!IsConnected || _reverseCounter == null) return;
            if (!_reverseCounter.Tick(playerPos, anchorPos, SpinSign)) return;

            Flip();
            Reversed?.Invoke();
        }

        /// <param name="stillHeld">Kol node'da kaldı mı (örn. çift kancaya geçiş). Görsel için.</param>
        public void Disconnect(bool stillHeld)
        {
            IsConnected = false;
            _flipped = false;
            _reverseCounter = null;
            // Kol node'da kaldıysa (çift kanca, sapan) motor kapalı: soluk görünür, kol ayrılınca normale döner.
            _dimmed = stillHeld;
            if (!stillHeld) ConnectedPlayer = null;
            ReportedAngularSpeed = 0f;
        }

        /// <summary>Parlama darbesi (tutunmadaki ile aynı); spiral çıkışında (SP8) çağrılır.</summary>
        public void PulseGlow()
        {
            _glow = 1f;
        }

        public void Flip()
        {
            _flipped = !_flipped;
        }

        public void ReportAngularSpeed(float degreesPerSecond)
        {
            ReportedAngularSpeed = degreesPerSecond;
        }

        private void Update()
        {
            if (visual == null) return;

            if (!HitStopEvents.IsActive && !PauseManager.BlocksGameplay)
            {
                float radiansPerSecond = IsConnected
                    ? ReportedAngularSpeed * Mathf.Deg2Rad
                    : SpinSign * targetSpeed / Mathf.Max(idleReferenceRadius, 0.1f);
                _visualAngle = Mathf.Repeat(_visualAngle + radiansPerSecond * Time.deltaTime, Mathf.PI * 2f);

                // Yön değişince desen aynalanır; düz kol yerinde kalsın diye açı yarım tur kayar.
                if (_visualSign != 0 && _visualSign != SpinSign)
                    _visualAngle = Mathf.Repeat(_visualAngle + Mathf.PI, Mathf.PI * 2f);
                _visualSign = SpinSign;

                // Açılma sayacı birebir izler; yeniden sarılma (çevrilme, bırakış) rewindDuration içinde.
                float targetCurl = IsReversing && IsConnected ? 1f - ReverseProgress : 1f;
                _curl = targetCurl < _curl
                    ? targetCurl
                    : Mathf.MoveTowards(_curl, targetCurl, Time.deltaTime / Mathf.Max(rewindDuration, 0.01f));

                if (_dimmed && !IsHeldBy(ConnectedPlayer))
                {
                    _dimmed = false;
                    ConnectedPlayer = null;
                }
                _glow = Mathf.MoveTowards(_glow, _dimmed ? DimGlow : 0f, Time.deltaTime * 3f);
                if (_pulseAge >= 0f) _pulseAge += Time.deltaTime;
            }

            ApplyVisual();
        }

        private bool IsHeldBy(PlayerController player)
        {
            if (player == null) return false;
            return IsThisNode(player.LeftAnchorNode) || IsThisNode(player.RightAnchorNode);
        }

        private bool IsThisNode(Transform node) => node != null && node.GetComponentInParent<SpiralNode>() == this;

        private void ApplyVisual()
        {
            if (visual == null) return;
            _block ??= new MaterialPropertyBlock();
            visual.GetPropertyBlock(_block);
            _block.SetFloat(AngleId, _visualAngle);
            _block.SetFloat(DirectionId, SpinSign);
            _block.SetFloat(CurlId, _curl);
            _block.SetFloat(GlowId, _glow);
            ApplyPulse();
            visual.SetPropertyBlock(_block);
        }

        private void ApplyPulse()
        {
            float position = 0f, amplitude = 0f, dotScale = 1f;
            Material material = visual.sharedMaterial;
            // Ters dönen spiralin shader'ı şişkinliği bilmez.
            if (_pulseAge >= 0f && material != null && material.HasProperty(PulseSizeId))
            {
                float q = _pulseAge / Mathf.Max(material.GetFloat(PulseTimeId), 0.01f);
                if (q >= SpiralPulseMath.End) _pulseAge = -1f;
                else
                {
                    float size = material.GetFloat(PulseSizeId);
                    position = SpiralPulseMath.Position(q, _pulseDirection);
                    amplitude = 0.75f * size;
                    dotScale = SpiralPulseMath.DotScale(q, _pulseDirection, size);
                }
            }

            _block.SetFloat(PulsePosId, position);
            _block.SetFloat(PulseAmpId, amplitude);
            _block.SetFloat(DotScaleId, dotScale);
        }

        private void OnValidate()
        {
            ApplyVisual();

            if (GetComponentInParent<FullRotationNode>() != null || GetComponentInChildren<FullRotationNode>() != null)
                Debug.LogWarning($"{name}: SpiralNode ve FullRotationNode aynı node'da kullanılamaz; spiral varken dönüş sayacı çalışmaz.", this);
        }

        private void OnDrawGizmos()
        {
            Vector3 center = transform.position;
            int sign = SpinSign;
            Gizmos.color = IsReversing ? new Color(1f, 0.6f, 0.1f) : new Color(0.2f, 0.9f, 1f);

            // Yön oku: R=1 çember yayı + ok ucu
            const int segments = 24;
            Vector3 previous = center + Vector3.right;
            for (int i = 1; i <= segments; i++)
            {
                float a = sign * (i / (float)segments) * Mathf.PI * 1.5f;
                Vector3 p = center + new Vector3(Mathf.Cos(a), Mathf.Sin(a));
                Gizmos.DrawLine(previous, p);
                previous = p;
            }
            float end = sign * Mathf.PI * 1.5f;
            Vector3 tangent = new Vector3(-Mathf.Sin(end), Mathf.Cos(end)) * sign;
            Vector3 radial = new Vector3(Mathf.Cos(end), Mathf.Sin(end));
            Gizmos.DrawLine(previous, previous - tangent * 0.3f + radial * 0.15f);
            Gizmos.DrawLine(previous, previous - tangent * 0.3f - radial * 0.15f);

#if UNITY_EDITOR
            if (targetSpeed <= 0f) return;
            string label = "";
            foreach (float r in new[] { 2f, 5f, 10f })
                label += $"R{r}: {2f * Mathf.PI * r / targetSpeed:0.0} sn\n";
            UnityEditor.Handles.Label(center + new Vector3(1.2f, 1.2f), label.TrimEnd());
#endif
        }
    }
}
