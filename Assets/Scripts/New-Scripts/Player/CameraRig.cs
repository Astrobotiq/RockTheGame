using UnityEngine;

namespace New_Scripts.Player
{
    /// <summary><see cref="CameraRig.Step"/> girdisi. Varsayılan değerler "yok" demektir.</summary>
    public struct CameraRigInput
    {
        /// <summary>Kameranın takip ettiği nokta: normalde oyuncunun interpolasyonlu transform.position'ı.</summary>
        public Vector2 FollowPoint;
        public Vector2 Velocity;

        /// <summary>Tutulan node'lar; ikisi de doluysa odak ortalarıdır.</summary>
        public Vector2? NodeA, NodeB;
        public float RopeLength;

        /// <summary>Negatifse ters yerçekimi.</summary>
        public int GravitySign;

        /// <summary>Dash ya da sapan gerilmesi: hız <see cref="MaxRun"/>'a kırpılır.</summary>
        public bool Burst;
        public float MaxRun;

        /// <summary>Sapanın varış noktası (gerilme ve fırlatış boyunca) ve birim fırlatış yönü.</summary>
        public Vector2? SlingTarget;
        public Vector2 SlingDirection;

        /// <summary>Çekim bölgesi; bölge dışında ağırlık 0.</summary>
        public Vector2 PullPoint;
        public float PullWeight;

        public float OrthoSize;
        public float Aspect;

        /// <summary>Oda sınırı; null ise uygulanmaz.</summary>
        public Rect? RoomBounds;

        /// <summary>Takip noktası sabit bir odak (spiral, oda/bölge odağı): serbest pencere, öne bakış ve sakin pencere uygulanmaz.</summary>
        public bool ExactFocus;

        public bool Calm;
        public bool DisableSafeArea;
    }

    /// <summary>
    /// Tek yaylı takip kamerasının saf hesabı: serbest takip, node çerçevesi, sapan varışı, çekim, sakin mod,
    /// oda sınırı, kritik sönümlü yay ve güvenli alan. Sahneye ya da kameraya bağımlı değil.
    /// Ayrıntı: docs/kamera-yenileme-plani.md "Tasarım".
    /// </summary>
    public class CameraRig
    {
        private const float DefaultAspect = 16f / 9f;

        // Güvenli alan sınırı sapana girerken hızlı açılır, çıkışta yavaş kapanır.
        private const float SafeLimitOpenT = 0.02f;
        private const float SafeLimitCloseT = 0.25f;

        // Takip noktası bir adımda bundan fazla yer değiştirdiyse hareket etmemiş, başka yere alınmıştır.
        private const float JumpSpeed = 100f;
        private const float JumpSlack = 2f;

        private readonly CameraFeelSO _feel;

        private Vector2 _velocity;
        private Vector2 _filteredVelocity;
        private Vector2 _window;
        private Vector2 _calmPoint;
        private Vector2 _lastFollow;
        private Vector2 _nodePoint;
        private float _ropeLength;
        private int _nodeGravity = 1;
        private Vector2 _pullPoint;
        private float _pullWeight;
        private float _safeLimit;
        private bool _safeArmed;
        private bool _hasFollow;
        private bool _snapped;

        public Vector2 Position { get; private set; }
        public Vector2 Velocity => _velocity;
        public float NodeWeight { get; private set; }

        public CameraRig(CameraFeelSO feel)
        {
            _feel = feel;
            _safeLimit = feel.SafeLimit;
        }

        /// <summary>Kamerayı noktaya oturtur ve hızı sıfırlar; oyuncu serbest penceredeyse kamera orada kalır.</summary>
        public void Snap(Vector2 position)
        {
            Position = position;
            _window = position;
            _calmPoint = position;
            _velocity = Vector2.zero;
            _filteredVelocity = Vector2.zero;
            NodeWeight = 0f;
            _pullWeight = 0f;
            _safeLimit = _feel.SafeLimit;
            _safeArmed = false;
            _hasFollow = false;
            _snapped = true;
        }

        public void Step(in CameraRigInput input, float dt)
        {
            if (!_snapped) Snap(input.FollowPoint);
            if (dt <= 0f) return;

            Vector2 follow = input.FollowPoint;
            int gravity = input.GravitySign < 0 ? -1 : 1;
            bool hasNode = input.NodeA.HasValue || input.NodeB.HasValue;
            bool aim = input.SlingTarget.HasValue;

            // 1. Serbest takip (node tutarken süzülmüş hız söner)
            Vector2 velocity = hasNode ? Vector2.zero : input.Velocity;
            if (input.Burst) velocity = Vector2.ClampMagnitude(velocity, input.MaxRun);
            _filteredVelocity = Vector2.Lerp(_filteredVelocity, velocity, Ease(_feel.VelocityFilterT, dt));

            float fallVelocity = _filteredVelocity.y * gravity; // negatif = düşüş yönü
            bool fastFall = fallVelocity < -_feel.FallSpeed;
            float leadY = Lead(fallVelocity);
            if (fastFall)
                leadY = Mathf.Max(leadY + (fallVelocity + _feel.FallSpeed) * _feel.FallLead, -_feel.FallCap);

            var wanted = follow + new Vector2(Lead(_filteredVelocity.x), leadY * gravity);
            _window = input.ExactFocus ? follow : ClampAround(_window, wanted, _feel.FreeWindow);
            bool calm = input.Calm && !input.ExactFocus;

            // 5. Sakin mod öne bakışlı takibin yerine geçer; node, sapan ve çekim üstüne aynen biner.
            _calmPoint = calm ? ClampAround(_calmPoint, follow, _feel.CalmWindow) : Position;
            Vector2 target = calm ? _calmPoint : _window;

            // 2. Node çerçevesi (bırakışta son odak saklanır)
            if (hasNode)
            {
                Vector2 a = input.NodeA ?? input.NodeB.Value;
                Vector2 b = input.NodeB ?? a;
                _nodePoint = (a + b) * 0.5f;
                _ropeLength = input.RopeLength;
                _nodeGravity = gravity;
            }

            NodeWeight = Mathf.Lerp(NodeWeight, hasNode ? 1f : 0f, Ease(hasNode ? _feel.NodeInT : _feel.NodeOutT, dt));
            var nodeFocus = new Vector2(
                Mathf.Lerp(_nodePoint.x, follow.x, _feel.NodePlayerBias.x),
                Mathf.Lerp(_nodePoint.y - _ropeLength * _feel.RopeDrop * _nodeGravity, follow.y, _feel.NodePlayerBias.y));
            target = Vector2.Lerp(target, nodeFocus, NodeWeight);

            // 3. Sapan
            if (aim) target = input.SlingTarget.Value + Vector2.Scale(input.SlingDirection, _feel.AimLead);

            // 4. Çekim
            float pull = hasNode ? 0f : Mathf.Clamp01(input.PullWeight);
            if (pull > 0f) _pullPoint = input.PullPoint;
            _pullWeight = Mathf.Lerp(_pullWeight, pull, Ease(_feel.PullT, dt));
            target = Vector2.Lerp(target, _pullPoint, _pullWeight);

            // 6. Oda sınırı
            var half = new Vector2(input.OrthoSize * ValidAspect(input.Aspect), input.OrthoSize);
            target = ClampToRoom(target, half, input.RoomBounds);

            // 7. Kritik sönümlü yay
            Vector2 position = Position;
            float tx = aim ? _feel.AimT : _feel.Tx;
            float ty = aim ? _feel.AimT : fastFall ? Mathf.Min(_feel.Ty, _feel.FallT) : _feel.Ty;
            Spring(ref position.x, ref _velocity.x, target.x, tx, dt);
            Spring(ref position.y, ref _velocity.y, target.y, ty, dt);

            // 8. Güvenli alan. Takip noktası başka yere alınırsa kamera oraya çekilmez, yayla gider;
            // nokta yeniden alanın içine girince güvenli alan tekrar devreye girer.
            _safeLimit = Mathf.Lerp(_safeLimit, aim ? _feel.SafeLimitAim : _feel.SafeLimit,
                Ease(aim ? SafeLimitOpenT : SafeLimitCloseT, dt));
            Vector2 safe = half * _safeLimit;
            bool jumped = _hasFollow && (follow - _lastFollow).magnitude > JumpSpeed * dt + JumpSlack;
            if (input.DisableSafeArea || jumped) _safeArmed = false;
            if (!input.DisableSafeArea)
            {
                if (Mathf.Abs(position.x - follow.x) <= safe.x && Mathf.Abs(position.y - follow.y) <= safe.y)
                    _safeArmed = true;
                if (_safeArmed) position = ClampAround(position, follow, safe);
            }

            Position = ClampToRoom(position, half, input.RoomBounds);
            _lastFollow = follow;
            _hasFollow = true;
        }

        private float Lead(float velocity) =>
            Mathf.Clamp(velocity * _feel.LeadPerSpeed, -_feel.LeadCap, _feel.LeadCap);

        /// <summary>Kare hızından bağımsız üstel yaklaşma katsayısı.</summary>
        private static float Ease(float time, float dt) => 1f - Mathf.Exp(-dt / Mathf.Max(time, 0.0001f));

        /// <summary>Kritik sönümlü yayın tam çözümü.</summary>
        private static void Spring(ref float x, ref float v, float target, float time, float dt)
        {
            float omega = 2f / Mathf.Max(time, 0.0001f);
            float d = x - target;
            float e = Mathf.Exp(-omega * dt);
            float t = (v + omega * d) * dt;
            v = (v - omega * t) * e;
            x = target + (d + t) * e;
        }

        private static Vector2 ClampAround(Vector2 value, Vector2 center, Vector2 half) => new Vector2(
            Mathf.Clamp(value.x, center.x - half.x, center.x + half.x),
            Mathf.Clamp(value.y, center.y - half.y, center.y + half.y));

        /// <summary>Görüşü oda içinde tutar; oda bir eksende görüşten darsa yalnız o eksen ortalanır.</summary>
        private static Vector2 ClampToRoom(Vector2 p, Vector2 half, Rect? bounds)
        {
            if (!bounds.HasValue) return p;
            Rect r = bounds.Value;
            return new Vector2(
                r.width <= half.x * 2f ? r.center.x : Mathf.Clamp(p.x, r.xMin + half.x, r.xMax - half.x),
                r.height <= half.y * 2f ? r.center.y : Mathf.Clamp(p.y, r.yMin + half.y, r.yMax - half.y));
        }

        private static float ValidAspect(float aspect) =>
            aspect <= 0f || float.IsNaN(aspect) ? DefaultAspect : aspect;
    }
}
