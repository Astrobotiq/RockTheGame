using New_Scripts.Player;
using UnityEngine;

namespace New_Scripts.UI.ModeSelect
{
    /// <summary>
    /// Mod ekranındaki "X try" (docs/mod-ekrani-kumanda-plani.md): üç node'da oyuncunun salladığı sarkaç. Boştaki
    /// kolun tetiği hedef node'u yakalar, öbür kol bırakır. Hesap ve hedef kuralları oyununkidir
    /// (<see cref="SwingMath"/>, <see cref="SwingInput"/>, <see cref="AutoNodeTargeting"/>, <see cref="PlayerStatsSO"/>);
    /// dünya biriminde çalışır, sahne yalnız ölçekler. Düşme yok: tetik basılı tutulmaz.
    /// </summary>
    public sealed class ModeTrySim
    {
        public const float RopeLength = 5f;
        public const float SceneUnitsPerWorld = 30f;
        /// <summary>Sahne birimi: sol, sağ, üst. Tam tur atan karakter de diskin içinde kalır.</summary>
        public static readonly Vector2[] Nodes =
            { new Vector2(-190f, 30f), new Vector2(190f, 30f), new Vector2(0f, 190f) };
        private const int StartNode = 1;
        /// <summary>Girişte ipin düşeyle açısı: durgun ama sallanmaya hazır.</summary>
        private const float StartAngle = 0.35f;
        /// <summary>Yakalayınca ipin sabit boya çekilme süresi (sn).</summary>
        private const float ReelTime = 0.25f;
        private const float MissTime = 0.25f;
        /// <summary>Normal nişanın açı kuralı: NodeDetector'ın sahnedeki minimumDotProduct değeri.</summary>
        private const float MinimumDot = 0.5f;

        private readonly PlayerStatsSO _stats;
        private readonly Vector2[] _nodes = new Vector2[Nodes.Length];
        private float _accumulator;
        private float _rope, _reelSpeed;
        private float _miss;
        private Vector2 _missDirection;
        private bool _leftWasHeld, _rightWasHeld;

        /// <summary>Sahne merkezine göre konum, dünya birimi.</summary>
        public Vector2 Position { get; private set; }
        public float TangentSpeed { get; private set; }
        public ActiveArm Arm { get; private set; }
        public int HeldNode { get; private set; }
        /// <summary>Boştaki kolun tetiğinin yakalayacağı node; yoksa −1.</summary>
        public int TargetNode { get; private set; }

        private Vector2 Anchor => _nodes[HeldNode];

        public ModeTrySim(PlayerStatsSO stats)
        {
            _stats = stats;
            for (int i = 0; i < Nodes.Length; i++) _nodes[i] = Nodes[i] / SceneUnitsPerWorld;
            Reset();
        }

        /// <summary>Sağ kolla asılı başlar: iki swing ayarının farkı yalnız sağ kolda görünür.</summary>
        public void Reset()
        {
            HeldNode = StartNode;
            TargetNode = -1;
            Position = Anchor + new Vector2(Mathf.Sin(StartAngle), -Mathf.Cos(StartAngle)) * RopeLength;
            TangentSpeed = 0f;
            Arm = ActiveArm.Right;
            _rope = RopeLength;
            _accumulator = _miss = 0f;
            // Girişte zaten basılı tetik sayılmaz.
            _leftWasHeld = _rightWasHeld = true;
        }

        /// <param name="step">Sabit fizik adımı: sonuç kare hızından etkilenmez.</param>
        public ModeDemoFrame Advance(float dt, float step, NodeAimMode aim, SwingStickMode mode, Vector2 leftStick,
            Vector2 rightStick, bool leftTrigger, bool rightTrigger)
        {
            ActiveArm free = Other(Arm);
            Vector2 aimStick = AimStick(aim, mode, free, leftStick, rightStick, out bool usesStick);
            TargetNode = usesStick ? PickByStick(aimStick) : PickAuto();

            bool pulled = free == ActiveArm.Left ? leftTrigger && !_leftWasHeld : rightTrigger && !_rightWasHeld;
            _leftWasHeld = leftTrigger;
            _rightWasHeld = rightTrigger;
            if (_miss > 0f) _miss += dt / MissTime;
            if (_miss >= 1f) _miss = 0f;
            if (pulled)
            {
                if (TargetNode >= 0)
                {
                    Grab(TargetNode);
                    free = Other(Arm);
                    aimStick = AimStick(aim, mode, free, leftStick, rightStick, out usesStick);
                    TargetNode = usesStick ? PickByStick(aimStick) : PickAuto();
                }
                else
                {
                    _miss = 0.001f;
                    _missDirection = aimStick.sqrMagnitude > 0.01f
                        ? aimStick.normalized
                        : new Vector2(free == ActiveArm.Left ? -1f : 1f, 1f).normalized;
                }
            }

            Simulate(dt, step, SwingInput.PumpStick(mode, Arm, leftStick, rightStick).x);
            return Picture(mode, free, usesStick, aimStick, leftStick, rightStick, leftTrigger, rightTrigger);
        }

        private static ActiveArm Other(ActiveArm arm) => arm == ActiveArm.Left ? ActiveArm.Right : ActiveArm.Left;

        /// <summary>
        /// Boştaki kolun nişan stick'i. Normal'de oyunun kuralı (<see cref="SwingInput.FreeArmAim"/>); assisted'da
        /// yalnız eğik sağ stick sağ kolu yönlendirir (K2), yoksa hedef kendiliğinden seçilir.
        /// </summary>
        private static Vector2 AimStick(NodeAimMode aim, SwingStickMode mode, ActiveArm free, Vector2 left,
            Vector2 right, out bool usesStick)
        {
            if (aim == NodeAimMode.Auto)
            {
                usesStick = free == ActiveArm.Right && PlayerController.IsAimOverride(right);
                return usesStick ? right : Vector2.zero;
            }

            usesStick = true;
            return SwingInput.FreeArmAim(mode, free == ActiveArm.Left ? left : right, right);
        }

        /// <summary>Stick yönüne en iyi uyan node (NodeDetector.TryFindBestNode'un fiziksiz hali); tutulan sayılmaz.</summary>
        private int PickByStick(Vector2 stick)
        {
            if (stick.sqrMagnitude < 0.01f) return -1;
            int best = -1;
            float bestDot = MinimumDot;
            for (int i = 0; i < _nodes.Length; i++)
            {
                if (i == HeldNode) continue;
                float dot = Vector2.Dot(stick.normalized, (_nodes[i] - Position).normalized);
                if (dot < bestDot) continue;
                bestDot = dot;
                best = i;
            }

            return best;
        }

        private int PickAuto() => AutoNodeTargeting.Pick(Position, Velocity, _nodes, _nodes.Length, TargetNode, Anchor,
            _stats.NodeCoincidenceThreshold, _stats.AutoAimVelocityBias, _stats.AutoAimSwitchRatio);

        private Vector2 Velocity => SwingMath.Tangent(Anchor, Position) * TangentSpeed;

        /// <summary>Konum yerinde kalır, hızın teğet bileşeni korunur (S7); ip sonra sabit boya çekilir.</summary>
        private void Grab(int node)
        {
            Vector2 velocity = Velocity;
            HeldNode = node;
            Arm = Other(Arm);
            TargetNode = -1;
            _rope = Vector2.Distance(Position, Anchor);
            _reelSpeed = Mathf.Abs(_rope - RopeLength) / ReelTime;
            TangentSpeed = SwingMath.EntryTangentSpeed(velocity, Anchor, Position);
        }

        private void Simulate(float dt, float step, float input)
        {
            var gravity = new Vector2(0f, -_stats.CoreGravity);
            _accumulator = Mathf.Min(_accumulator + dt, 0.1f);
            while (_accumulator >= step)
            {
                _accumulator -= step;
                _rope = Mathf.MoveTowards(_rope, RopeLength, _reelSpeed * step);
                float speed = SwingMath.Pump(TangentSpeed, input * _stats.SwingForceMultiplier * step,
                    _stats.MaxSwingSpeed);
                Vector2 position = Position;
                SwingMath.Step(Anchor, ref position, ref speed, _rope, gravity, step);
                Position = position;
                TangentSpeed = speed;
            }
        }

        private ModeDemoFrame Picture(SwingStickMode mode, ActiveArm free, bool usesStick, Vector2 aimStick,
            Vector2 leftStick, Vector2 rightStick, bool leftTrigger, bool rightTrigger)
        {
            Vector2 rope = Position - Anchor;
            bool target = TargetNode >= 0;
            var frame = new ModeDemoFrame
            {
                IsTry = true,
                Position = Position * SceneUnitsPerWorld,
                Lean = Mathf.Atan2(rope.x, -rope.y),
                Drift = Mathf.Clamp(Velocity.x / (_stats.MaxSwingSpeed * 0.5f), -1f, 1f),
                Holding = Arm,
                Caster = free,
                Node = Nodes[HeldNode],
                HasTarget = target,
                Target = target ? Nodes[TargetNode] : default,
                Miss = _miss,
                MissDirection = _missDirection,
                LeftStick = leftStick,
                RightStick = rightStick,
                LeftTrigger = leftTrigger,
                RightTrigger = rightTrigger
            };
            // O an işe yaramayan stick gri kalır; yalnız nişan alan stick hedef bulunca kırmızı, ikisini birden yapan
            // swing renginde kalır ve yalnız yayı kırmızıdır (açıklama "mavi stick'le sallan" diyor).
            if (ModeDemoSim.Drives(mode, Arm, ActiveArm.Left)) frame.LeftRole = ModeStickRole.Swing;
            else frame.RightRole = ModeStickRole.Swing;
            if (target && usesStick)
            {
                if (aimStick == rightStick)
                {
                    if (frame.RightRole == ModeStickRole.Swing) frame.RightAlsoAims = true;
                    else frame.RightRole = ModeStickRole.Aim;
                }
                else if (frame.LeftRole == ModeStickRole.Swing) frame.LeftAlsoAims = true;
                else frame.LeftRole = ModeStickRole.Aim;
            }

            return frame;
        }
    }
}
