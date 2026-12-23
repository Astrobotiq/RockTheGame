using New_Scripts.Player.Nodes.Rotation;
using New_Scripts.Player.Nodes.Spiral;
using New_Scripts.Player.States;
using New_Scripts.UI.Theme;
using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>
    /// Omuzdan ele giden kolu çizer: boşta yaylı ve gevşek, tutunca node'a uzanır. Yalnızca görsel.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class ArmVisual : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private ActiveArm arm;
        [SerializeField] private ArmController armController;
        [SerializeField] private LineRenderer line;
        [Tooltip("Kolun arkasındaki koyu dış çizgi.")]
        [SerializeField] private LineRenderer outlineLine;
        [SerializeField] private Transform hand;
        [SerializeField] private ArmVisualSettingsSO settings;

        /// <summary>Bu kolun ait olduğu oyuncu; hayalet kolunda null.</summary>
        public PlayerController Owner => player;

        public ActiveArm Side => arm;
        /// <summary>Kolun ana çizgisi; slingshot hakkı rengi (<see cref="PlayerColorController"/>) bunu boyar.</summary>
        public LineRenderer Line => line;
        public SpriteRenderer HandRenderer => _handRenderer;

        /// <summary>
        /// Oyuncusuz kol (HG3, hayalet): <paramref name="source"/>'un çizgi, kontur, el ve ayarlarının kopyası. Kendi
        /// LateUpdate'inde çizmez; sahibi her kare <see cref="DrawPose"/> çağırır. Hesap oyuncu koluyla aynı koddur.
        /// </summary>
        public static ArmVisual CreateDetached(ArmVisual source, Transform parent, Vector2 shoulder, Material material,
            int sortingOrderOffset)
        {
            var go = new GameObject(source.name);
            go.SetActive(false); // AddComponent'te Awake boş alanlarla çalışmasın
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(shoulder.x, shoulder.y, source.transform.position.z);

            var view = go.AddComponent<ArmVisual>();
            view.arm = source.arm;
            view.settings = source.settings;
            view.line = CopyLine(source.line, go, material, sortingOrderOffset);
            var outlineGo = new GameObject(source.outlineLine.name);
            outlineGo.transform.SetParent(go.transform, false);
            view.outlineLine = CopyLine(source.outlineLine, outlineGo, material, sortingOrderOffset);

            var srcHand = source.hand.GetComponent<SpriteRenderer>();
            var handGo = new GameObject(source.hand.name);
            handGo.transform.SetParent(go.transform, false);
            handGo.transform.localPosition = new Vector3(0f, 0f, source.hand.localPosition.z);
            var hand = handGo.AddComponent<SpriteRenderer>();
            hand.sprite = srcHand.sprite;
            hand.sharedMaterial = material;
            hand.sortingLayerID = srcHand.sortingLayerID;
            hand.sortingOrder = srcHand.sortingOrder - sortingOrderOffset;
            hand.color = srcHand.color;
            view.hand = handGo.transform;

            view.Init();
            go.SetActive(true);
            return view;
        }

        private static LineRenderer CopyLine(LineRenderer source, GameObject target, Material material, int sortingOrderOffset)
        {
            var copy = target.AddComponent<LineRenderer>();
            copy.sharedMaterial = material;
            copy.alignment = source.alignment;
            copy.textureMode = source.textureMode;
            copy.numCapVertices = source.numCapVertices;
            copy.numCornerVertices = source.numCornerVertices;
            copy.sortingLayerID = source.sortingLayerID;
            copy.sortingOrder = source.sortingOrder - sortingOrderOffset;
            return copy;
        }

        /// <summary>Çizgi, kontur ve el görünürlüğü (hayalet gizlenince).</summary>
        public void SetShown(bool shown)
        {
            line.enabled = shown;
            outlineLine.enabled = shown;
            _handRenderer.enabled = shown;
        }

        /// <summary>Bir kareyi verilen pozla çizer (hayalet kolu).</summary>
        public void DrawPose(in ArmPose pose, float dt) => Draw(pose, dt);

        /// <summary>Gövdenin o anki sprite'ının el pozunu poza yazar (oyuncu, hayalet ve önizleme aynı yolu kullanır).</summary>
        public void AddClipPose(ref ArmPose pose, SpriteRenderer body) => ArmClipPosesSO.Apply(ref pose, settings, body, arm);

        /// <summary>Işınlanmada el omuza oturur, dalgalar silinir.</summary>
        public void Snap(Vector2 shoulder)
        {
            SnapTo(shoulder);
            _wasActive = false;
            _prevAnchor = null;
            _prevNode = null;
        }

        /// <summary>Eli anlık büyütür (0.7 = 1.7 kat), yay geri döndürür.</summary>
        public void Punch(float amount)
        {
            if (_punch == null) return;
            _punch.Value = amount;
            _punch.Velocity = 0f;
        }

        /// <summary>Reverse yalnız kamçı (ters dönen spiral), Reward yalnız yumru (tam tur node).</summary>
        private enum WaveKind { Grab, Release, Snap, Reverse, Reward }

        private struct Wave
        {
            public bool Active;
            public WaveKind Kind;
            public float Age;
        }

        private UiSpring _handX, _handY, _midX, _midY, _punch, _sag, _drag;
        private readonly Wave[] _waves = new Wave[3];
        private bool _slackArmed;
        private AnimationCurve _width, _outlineWidth, _bulgeWidth, _bulgeOutlineWidth;
        private bool _bulging;
        private SpriteRenderer _handRenderer;
        private PlayerAnimationController _animation;
        private SpriteRenderer _body;
        private bool _inClip;
        private float _clipElapsed;
        /// <summary>Poza girişte elin gövdeye göre yeri: hızlı giderken karışım geride kalmasın.</summary>
        private Vector2 _clipStart;
        private Collider2D _playerCollider;
        private Vector2 _handPos;
        private Vector2 _extendStart;
        private float _elapsed;
        private bool _wasActive;
        private bool _wasOnWall;
        private bool _handUp;
        private float _wallPhase;
        private Vector2 _prevBody;
        /// <summary>Son çizimden beri el omuza ışınlandı: <see cref="_prevBody"/> eski yere ait.</summary>
        private bool _snapped;
        private Transform _prevNode;
        private Vector2? _prevAnchor;
        private Vector3[] _points;

        private bool _initialized;

        private static readonly int TensionId = Shader.PropertyToID("_Tension");
        private static readonly int DotColorId = Shader.PropertyToID("_DotColor");
        private static readonly int DotSpacingId = Shader.PropertyToID("_DotSpacing");
        private static readonly int DotMaxRadiusId = Shader.PropertyToID("_DotMaxRadius");
        private static readonly int TensionGainId = Shader.PropertyToID("_TensionGain");
        private static readonly int ShoulderFalloffId = Shader.PropertyToID("_ShoulderFalloff");
        private static readonly int DotBaseId = Shader.PropertyToID("_DotBase");

        // Yüzey katmanları (halftone yük, süpürme izi) yalnız oyuncu kolunda; hayaletinki null kalır.
        private MaterialPropertyBlock _block;
        private ArmSmear _smear;
        private float _tension;

        // Tutulan node'un olayları; bırakınca ayrılınır.
        private Transform _eventNode;
        private SpiralNode _spiralNode;
        private FullRotationNode _rotationNode;

        private void Awake()
        {
            if (settings != null) Init();
        }

        // Hayalet kolu EditMode'da da kurulur (Awake orada çalışmaz); kurulum bir kez yapılır.
        private void Init()
        {
            if (_initialized) return;
            _initialized = true;
            _handX = new UiSpring(settings.HandStiffness, settings.HandDamping);
            _handY = new UiSpring(settings.HandStiffness, settings.HandDamping);
            _midX = new UiSpring(settings.BowStiffness, settings.BowDamping);
            _midY = new UiSpring(settings.BowStiffness, settings.BowDamping);

            line.useWorldSpace = true;
            line.positionCount = settings.Resolution;
            line.widthMultiplier = 1f;
            _width = new AnimationCurve(
                new Keyframe(0f, settings.ShoulderWidth), new Keyframe(1f, settings.HandWidth));
            line.widthCurve = _width;
            line.startColor = line.endColor = settings.ArmColor;
            _points = new Vector3[settings.Resolution];

            outlineLine.useWorldSpace = true;
            outlineLine.positionCount = settings.Resolution;
            outlineLine.widthMultiplier = 1f;
            _outlineWidth = new AnimationCurve(
                new Keyframe(0f, settings.ShoulderWidth + settings.OutlineExtra),
                new Keyframe(1f, settings.HandWidth + settings.OutlineExtra));
            outlineLine.widthCurve = _outlineWidth;
            // Yumru için sabit sayıda anahtar; her kare yerinde güncellenir (GC yok).
            var keys = new Keyframe[settings.Resolution];
            for (int i = 0; i < keys.Length; i++) keys[i] = new Keyframe(i / (float)(keys.Length - 1), 0f);
            _bulgeWidth = new AnimationCurve(keys);
            _bulgeOutlineWidth = new AnimationCurve(keys);
            _sag = new UiSpring(settings.SagStiffness, settings.SagDamping);
            _drag = new UiSpring(settings.DragBowStiffness, settings.DragBowDamping);
            outlineLine.startColor = outlineLine.endColor = settings.OutlineColor;

            _punch = new UiSpring(settings.PunchStiffness, settings.PunchDamping);
            _handRenderer = hand.GetComponent<SpriteRenderer>();
            OutlineMaskFix.Apply(_handRenderer);
            if (player != null) _animation = player.GetComponentInChildren<PlayerAnimationController>(true);
            if (_animation != null) _body = _animation.GetComponent<SpriteRenderer>();
            if (player != null)
            {
                _playerCollider = player.GetComponent<Collider2D>();
                if (settings.LineMaterial != null)
                {
                    // textureMode Stretch: uv.x omuzdan (0) ele (1).
                    line.sharedMaterial = settings.LineMaterial;
                    line.textureMode = LineTextureMode.Stretch;
                    _block = new MaterialPropertyBlock();
                    _smear = new ArmSmear(transform, outlineLine);
                }
            }

            SnapTo(armController != null ? armController.transform.position : transform.position);
        }

        private void OnDisable()
        {
            _smear?.Clear();
            BindNodeEvents(null);
        }

        private void OnDestroy() => _smear?.Dispose();

        private void SnapTo(Vector2 p)
        {
            _handPos = p;
            _snapped = true;
            _inClip = false;
            _handX.Value = _handX.Target = p.x; _handX.Velocity = 0f;
            _handY.Value = _handY.Target = p.y; _handY.Velocity = 0f;
            _midX.Value = _midX.Target = p.x; _midX.Velocity = 0f;
            _midY.Value = _midY.Target = p.y; _midY.Velocity = 0f;
            for (int i = 0; i < _waves.Length; i++) _waves[i].Active = false;
        }

        private static void Rest(UiSpring spring)
        {
            spring.Value = spring.Target = spring.Velocity = 0f;
        }

        /// <summary>Boş yuva yoksa en eski dalganın yerine yazar.</summary>
        private void AddWave(WaveKind kind)
        {
            int slot = 0;
            for (int i = 0; i < _waves.Length; i++)
            {
                if (!_waves[i].Active) { slot = i; break; }
                if (_waves[i].Age > _waves[slot].Age) slot = i;
            }
            _waves[slot] = new Wave { Active = true, Kind = kind };
        }

        private void BindNodeEvents(Transform node)
        {
            if (node == _eventNode) return;
            _eventNode = node;

            if (!ReferenceEquals(_spiralNode, null)) _spiralNode.Reversed -= OnSpiralReversed;
            if (!ReferenceEquals(_rotationNode, null)) _rotationNode.Triggered -= OnRotationTriggered;

            _spiralNode = node != null ? node.GetComponentInParent<SpiralNode>() : null;
            _rotationNode = node != null ? node.GetComponentInParent<FullRotationNode>() : null;

            if (_spiralNode != null) _spiralNode.Reversed += OnSpiralReversed;
            if (_rotationNode != null) _rotationNode.Triggered += OnRotationTriggered;
        }

        private void OnSpiralReversed() => AddWave(WaveKind.Reverse);

        private void OnRotationTriggered() => AddWave(WaveKind.Reward);

        private void AgeWaves(float dt)
        {
            for (int i = 0; i < _waves.Length; i++)
            {
                if (!_waves[i].Active) continue;
                _waves[i].Age += dt;
                if (_waves[i].Age >= settings.WaveLife) _waves[i].Active = false;
            }
        }

        private float WhipAt(float s)
        {
            float sum = 0f;
            foreach (Wave w in _waves)
            {
                if (!w.Active || w.Kind == WaveKind.Reward) continue;
                float amplitude = w.Kind switch
                {
                    WaveKind.Grab => settings.GrabWhipAmplitude,
                    WaveKind.Release => settings.ReleaseWhipAmplitude,
                    WaveKind.Reverse => settings.ReverseWhipAmplitude,
                    _ => settings.SnapWhipAmplitude
                };
                sum += ArmShapeMath.WhipOffset(s, w.Age, w.Kind == WaveKind.Release, amplitude, settings.WhipDecay,
                    settings.WhipTravel, settings.WaveLife, settings.WhipCycles, settings.WhipWidth);
            }
            return sum;
        }

        private static bool HasBulge(WaveKind kind) =>
            kind == WaveKind.Grab || kind == WaveKind.Release || kind == WaveKind.Reward;

        /// <summary>Tutunmada omuzdan ele, bırakmada ve tam tur ödülünde elden omuza yumru; diğerlerinde yok.</summary>
        private void UpdateWidth()
        {
            bool any = false;
            foreach (Wave w in _waves)
                any |= w.Active && HasBulge(w.Kind);

            if (!any)
            {
                if (!_bulging) return;
                _bulging = false;
                line.widthCurve = _width;
                outlineLine.widthCurve = _outlineWidth;
                return;
            }

            _bulging = true;
            int n = _bulgeWidth.length;
            for (int i = 0; i < n; i++)
            {
                float s = i / (float)(n - 1);
                float extra = 0f;
                foreach (Wave w in _waves)
                {
                    if (!w.Active || !HasBulge(w.Kind)) continue;
                    bool reward = w.Kind == WaveKind.Reward;
                    extra += ArmShapeMath.BulgeWidth(s, w.Age, reward || w.Kind == WaveKind.Release,
                        reward ? settings.RotationRewardBulge : settings.BulgeAmount,
                        settings.BulgeTravel, settings.WaveLife, settings.BulgeLength);
                }
                _bulgeWidth.MoveKey(i, new Keyframe(s, _width.Evaluate(s) + extra));
                _bulgeOutlineWidth.MoveKey(i, new Keyframe(s, _outlineWidth.Evaluate(s) + extra));
            }
            line.widthCurve = _bulgeWidth;
            outlineLine.widthCurve = _bulgeOutlineWidth;
        }

        /// <summary>Tutunan kolun sarkma ve sürüklenme yaylarını bu karenin yüküne göre ilerletir.</summary>
        private void StepAttachedShape(in ArmPose pose, Vector2 normal, float length, float dt)
        {
            float gravityAlong = ArmShapeMath.GravityAlong(normal, pose.GravitySign);
            Vector2 anchor = pose.Anchor.Value;
            float sag = 0f;
            _tension = 1f; // sapan ve diğerleri hep gergin

            if (pose.Hold == ArmHold.Swing)
            {
                _tension = ArmShapeMath.SwingTension01(pose.BodyPosition, anchor, pose.Velocity,
                    pose.TensionGravity, pose.GravitySign, settings.TensionReference);
                sag = ArmShapeMath.SagTarget(_tension, length, gravityAlong, settings.SagPerLength, settings.SagMax);
            }

            if (pose.Hold == ArmHold.Dual && pose.RopeLength > 0f)
            {
                float distance = Vector2.Distance(pose.BodyPosition, anchor);
                float slack = ArmShapeMath.Slack(pose.RopeLength, distance);
                _tension = ArmShapeMath.DualTension01(pose.RopeLength, distance, pose.SpringStiffness,
                    pose.TensionGravity, settings.TensionReference);
                sag = ArmShapeMath.SlackSagTarget(slack, _tension, length, gravityAlong,
                    settings.SlackSag, settings.SlackLoosePerLength, settings.SlackSagMax);
                if (ArmShapeMath.SlackSnapped(ref _slackArmed, slack, settings.SnapArmSlack, settings.SnapFireSlack))
                    AddWave(WaveKind.Snap);
            }
            else
            {
                _slackArmed = false;
            }

            _sag.Target = sag;
            _drag.Target = ArmShapeMath.DragBowTarget(pose.Velocity, normal, length,
                settings.BowPerSpeed, settings.BowMax, settings.BowRefLength);
            _sag.Step(dt);
            _drag.Step(dt);
        }

        private void LateUpdate()
        {
            if (player == null) return;
            ArmPose pose = ReadPose();
            float dt = Time.deltaTime;
            BindNodeEvents(pose.Anchor.HasValue ? pose.AnchorNode : null);
            Draw(pose, dt);
            DrawSurface(pose, dt);
        }

        /// <summary>Halftone yük ve süpürme izi; çizimden sonra, bu karenin yüküyle.</summary>
        private void DrawSurface(in ArmPose pose, float dt)
        {
            if (_block == null) return;

            float progress = pose.Anchor.HasValue
                ? ArmShapeMath.ExtendProgress(_elapsed, settings.ExtendDuration) : 0f;
            _block.SetFloat(TensionId, pose.Anchor.HasValue ? _tension * progress : 0f);
            _block.SetColor(DotColorId, settings.DotColor);
            _block.SetFloat(DotSpacingId, settings.DotSpacing);
            _block.SetFloat(DotMaxRadiusId, settings.DotMaxRadius);
            _block.SetFloat(TensionGainId, settings.DotTensionGain);
            _block.SetFloat(ShoulderFalloffId, settings.DotShoulderFalloff);
            _block.SetFloat(DotBaseId, settings.DotBase);
            line.SetPropertyBlock(_block);

            // Uzanırken iz yok; oda geçişinde omuz ışınlanır, eski konumlardan yelpaze açılmasın.
            if (progress < 1f || player.CurrentState is PlayerTransitionState)
            {
                _smear.Clear();
                return;
            }

            Vector2 anchor = pose.Anchor.Value;
            float strength = ArmShapeMath.SmearStrength(
                ArmShapeMath.AngularSpeed(pose.BodyPosition, anchor, pose.Velocity),
                settings.SmearMinAngularSpeed, settings.SmearFullAngularSpeed);
            _smear.Step(anchor, pose.Shoulder, strength * settings.SmearAlpha, dt, settings.SmearDuration,
                settings.ArmColor);
        }

        /// <summary>Oyuncudan okunan tek yer; çizim bundan sonrasında yalnızca pozu bilir.</summary>
        private ArmPose ReadPose()
        {
            bool left = arm == ActiveArm.Left;
            ArmHold hold = player.CurrentState is SwingingState ? ArmHold.Swing
                : player.CurrentState is DualSwingingState ? ArmHold.Dual : ArmHold.Taut;
            float gravity = player.GravitySign;
            float bodyY = player.transform.position.y;
            Bounds bounds = _playerCollider.bounds;
            var pose = new ArmPose
            {
                Shoulder = VisualShoulder(),
                BodyPosition = player.transform.position,
                GroundY = gravity > 0f ? bounds.min.y : 2f * bodyY - bounds.max.y,
                Anchor = left ? player.LeftAnchor : player.RightAnchor,
                AnchorNode = left ? player.LeftAnchorNode : player.RightAnchorNode,
                AimDirection = armController.AimDirection,
                HintTarget = ReadHint(left),
                Velocity = player.Velocity,
                IsGrounded = player.IsGrounded,
                WallDirection = player.PhysicsHandler.ClingingWallDirection,
                IsClimbing = player.CurrentState is ClimbState,
                GravitySign = gravity,
                Hold = hold,
                // Tek kanca dünya yerçekimiyle (S5, sallanma vitesiyle ölçekli), çift kanca SwingGravity ile sallanır.
                TensionGravity = hold == ArmHold.Dual ? player.Stats.SwingGravity
                    : SwingMath.GearGravity(player.Stats.CoreGravity, SwingGear.Scale),
                RopeLength = player.ArmRopeLength(arm) ?? 0f,
                SpringStiffness = player.Stats.DualSpringStiffness,
            };
            AddClipPose(ref pose, _body);
            return pose;
        }

        // Gövde esneyince (zıplama, çömelme) omuz yatayda, sapanda eğilince eğimle birlikte gider; yalnız çizim,
        // ArmController yerinde kalır.
        private Vector2 VisualShoulder()
        {
            Vector2 shoulder = armController.transform.position;
            if (_animation == null) return shoulder;
            Vector2 body = player.transform.position;
            Vector2 offset = shoulder - body;
            offset.x *= _animation.BodyWidth;
            return body + _animation.ShoulderLean.Apply(offset);
        }

        /// <summary>Bu kol şimdi atılsa assisted hedefe gidecekse o nokta (docs/otomatik-nisan-plani.md §4a).</summary>
        private Vector2? ReadHint(bool left)
        {
            if ((left ? player.LeftAnchor : player.RightAnchor).HasValue) return null;
            // Yerde sol tetik atmaz; eğik sağ stickte sağ kol zaten stick yönüne bakar.
            if (left ? player.IsInNormalGround : PlayerController.IsAimOverride(player.Input.RightStick)) return null;
            return player.AutoTarget;
        }

        private void Draw(in ArmPose pose, float dt)
        {
            float gravity = pose.GravitySign;
            Vector2 shoulder = pose.Shoulder;
            Vector2? anchor = pose.Anchor;
            Transform node = pose.AnchorNode;
            float progress = 1f;
            bool dragging = false;
            bool onWall = false;
            bool wallGrip = false;
            bool clip = false;
            bool drawOnWall = false;
            float wallSide = pose.WallDirection;
            AgeWaves(dt);

            if (anchor.HasValue)
            {
                if (ArmShapeMath.IsNewGrab(_wasActive, _prevNode, node, _prevAnchor, anchor.Value))
                {
                    _extendStart = _handPos;
                    _elapsed = 0f;
                    _punch.Kick(settings.GrabPunch);
                    AddWave(WaveKind.Grab);
                    Rest(_sag);
                    Rest(_drag);
                    _slackArmed = false;
                    _smear?.Clear();
                }
                _elapsed += dt;
                progress = ArmShapeMath.ExtendProgress(_elapsed, settings.ExtendDuration);
                _handPos = Vector2.Lerp(_extendStart, anchor.Value, progress);
                // Bırakınca el buradan yayla geri döner.
                _handX.Value = _handPos.x; _handX.Velocity = 0f;
                _handY.Value = _handPos.y; _handY.Velocity = 0f;
                _inClip = false;
            }
            else
            {
                // Dalga snap'ten önce eklenir: ışınlanmada (respawn) SnapTo temizler.
                if (_wasActive) AddWave(WaveKind.Release);
                Rest(_sag);
                Rest(_drag);
                _slackArmed = false;

                if (ArmShapeMath.ShouldSnap(_handPos, shoulder, settings.IdleReach))
                    SnapTo(shoulder);

                // Serbest elin hedefi yerçekimi uzayında (aşağı = yerçekimi) hesaplanır, sonda dünyaya aynalanır.
                // Omuz gövde merkezinin yüksekliğinde olduğu için kendisi aynalanmaz.
                Vector2 aim = pose.AimDirection;
                Vector2 velocity = pose.Velocity;
                aim.y *= gravity;
                velocity.y *= gravity;
                Vector2 target = ArmShapeMath.IdleHandTarget(shoulder, aim, velocity, settings.IdleReach, settings.DroopTrail);
                float side = arm == ActiveArm.Left ? -1f : 1f;
                int wallDir = pose.WallDirection;
                float bodyY = pose.BodyPosition.y;
                dragging = pose.AimDirection.sqrMagnitude < 0.01f && pose.IsGrounded;
                if (wallDir != 0)
                {
                    // Duvarda eller duvara yapışır: tırmanırken dönüşümlü tutunur, kayarken düz basar.
                    bool climbing = pose.IsClimbing;
                    if (!_wasOnWall) _wallPhase = arm == ActiveArm.Right ? 0.5f : 0f;
                    if (climbing)
                        _wallPhase = ArmShapeMath.WallPhaseStep(_wallPhase, (bodyY - _prevBody.y) * gravity,
                            settings.WallHandLow, settings.WallHandHigh);
                    float rel = climbing
                        ? ArmShapeMath.WallHandOffsetY(_wallPhase, settings.WallHandLow, settings.WallHandHigh)
                        : settings.WallSlideHandY;
                    wallGrip = climbing && ArmShapeMath.IsWallGrip(_wallPhase);
                    onWall = true;
                    target = new Vector2(pose.BodyPosition.x + wallDir * settings.WallHandX, bodyY + rel);
                }
                else if (dragging)
                {
                    // Yerdeyken kol zeminde sürünür, hızın gerisinde kalır.
                    target = ArmShapeMath.GroundDragTarget(shoulder, side, pose.GroundY,
                        settings.GroundHandHeight, settings.IdleSpread, pose.Velocity.x,
                        settings.GroundTrail, settings.IdleReach);
                }
                else if (pose.AimDirection.sqrMagnitude < 0.01f)
                {
                    // Eller zemine gömülmesin: yana açık, omuzdan en fazla IdleDrop kadar aşağıda.
                    target.x += side * settings.IdleSpread;
                    target.y = Mathf.Max(target.y, shoulder.y - settings.IdleDrop);
                }
                if (gravity < 0f) target.y = 2f * bodyY - target.y;
                // Klip pozu nişandan sonra gelir. Duvarda nişan yok sayılır (duvar eli de saymıyor); yerde sol kolun
                // nişanı hareket stick'idir, itme ve çömelmede zaten basılıdır: pozu bozmaz.
                clip = pose.ClipTarget.HasValue && (wallDir != 0 || pose.AimDirection.sqrMagnitude < 0.01f
                                                    || (arm == ActiveArm.Left && pose.IsGrounded));
                drawOnWall = onWall;
                if (clip)
                {
                    // _handPos önceki çizimden: o karenin gövdesine göre alınır.
                    if (!_inClip) { _clipStart = _handPos - (_snapped ? pose.BodyPosition : _prevBody); _clipElapsed = 0f; }
                    _clipElapsed += dt;
                    _handPos = Vector2.Lerp(pose.BodyPosition + _clipStart, pose.ClipTarget.Value,
                        ArmShapeMath.ExtendProgress(_clipElapsed, settings.ClipBlendSeconds));
                    // Poz bitince yay eldeki yerden, hızsız devam etsin.
                    _handX.Value = _handX.Target = _handPos.x; _handX.Velocity = 0f;
                    _handY.Value = _handY.Target = _handPos.y; _handY.Velocity = 0f;

                    drawOnWall = pose.ClipHand == ArmClipHand.WallFlat || pose.ClipHand == ArmClipHand.WallGrip;
                    wallGrip = pose.ClipHand == ArmClipHand.WallGrip;
                    dragging = pose.ClipHand == ArmClipHand.Ground;
                    wallSide = pose.ClipFacing;
                }
                else
                {
                    if (pose.HintTarget.HasValue && !onWall)
                    {
                        Vector2 toward = (pose.HintTarget.Value - shoulder).normalized;
                        target = Vector2.Lerp(target, shoulder + toward * settings.IdleReach, settings.AutoAimHintAmount);
                    }
                    _handX.Target = target.x; _handY.Target = target.y;
                    _handX.Step(dt); _handY.Step(dt);
                    _handPos = new Vector2(_handX.Value, _handY.Value);
                }
                _inClip = clip;
            }

            _wasOnWall = onWall;
            _prevBody = pose.BodyPosition;
            _snapped = false;
            _wasActive = anchor.HasValue;
            _prevNode = node;
            _prevAnchor = anchor;

            Vector2 dir = _handPos - shoulder;
            float len = dir.magnitude;
            Vector2 perp = len < 1e-4f ? Vector2.up : new Vector2(-dir.y, dir.x) / len;
            Vector2 midTarget = (shoulder + _handPos) * 0.5f
                                + perp * (ArmShapeMath.BowForLength(len, settings.IdleReach, settings.IdleBow) * gravity);

            _midX.Target = midTarget.x; _midY.Target = midTarget.y;
            _midX.Step(dt); _midY.Step(dt);
            if (anchor.HasValue)
            {
                // Gerilince düzleşsin.
                _midX.Value = Mathf.Lerp(_midX.Value, midTarget.x, progress);
                _midY.Value = Mathf.Lerp(_midY.Value, midTarget.y, progress);
            }

            // Serbest kol Bezier; tutunan kol düz çizgi + dik kayma. Uzanırken birinden ötekine geçer.
            if (anchor.HasValue) StepAttachedShape(pose, perp, len, dt);
            float offset = _sag.Value + _drag.Value;

            var mid = new Vector2(_midX.Value, _midY.Value);
            int n = _points.Length;
            for (int i = 0; i < n; i++)
            {
                float s = i / (float)(n - 1);
                Vector2 p = ArmShapeMath.Bezier(shoulder, mid, _handPos, s);
                if (anchor.HasValue)
                {
                    Vector2 attached = Vector2.Lerp(shoulder, _handPos, s) + perp * (offset * ArmShapeMath.Envelope(s));
                    p = Vector2.Lerp(p, attached, progress);
                }
                p += perp * WhipAt(s);
                _points[i] = new Vector3(p.x, p.y, 0f);
            }
            if (anchor.HasValue && progress >= 1f)
            {
                // Bırakınca serbest kol buradaki sarkmadan devam etsin (Bezier ortası kontrol kaymasının yarısıdır).
                Vector2 control = (shoulder + _handPos) * 0.5f + perp * (2f * offset);
                _midX.Value = control.x; _midX.Velocity = 0f;
                _midY.Value = control.y; _midY.Velocity = 0f;
            }
            UpdateWidth();
            line.SetPositions(_points);
            outlineLine.SetPositions(_points);

            _punch.Step(dt);
            hand.position = new Vector3(_handPos.x, _handPos.y, hand.position.z);
            hand.localScale = Vector3.one * (1f + _punch.Value);
            // Yerde sürünen el düz yatar ve gövdeden dışarı bakar.
            Vector2 handDir = dragging ? new Vector2(Mathf.Sign(_handPos.x - shoulder.x), 0f) : dir;
            // Duvardaki el parmakları yukarı bakar; flipY ile avuç duvara döner.
            if (drawOnWall) handDir = new Vector2(wallSide * 0.001f, gravity);
            // Tutunan elde yön kolun son parçasından; avuç/ayna kararı kirişten (dalga eldiveni çevirmesin).
            Vector2 look = anchor.HasValue ? (Vector2)(_points[n - 1] - _points[n - 2]) : handDir;
            if (look.sqrMagnitude > 1e-8f) hand.right = look;
            // El yukarı mı aşağı mı bakıyor (yerçekimine göre, yatay civarında önceki hâl kalır).
            // Havadaki açık el yukarıdayken avuç içi, aşağıdayken dışı; duvarda ve yerde dışı.
            _handUp = ArmShapeMath.ShowPalm(_handUp, handDir.normalized.y * gravity);
            bool palm = !drawOnWall && !dragging && _handUp;
            Sprite open = palm && settings.OpenHandPalm != null ? settings.OpenHandPalm : settings.OpenHand;
            bool fist = clip && pose.ClipHand == ArmClipHand.Fist;
            _handRenderer.sprite = anchor.HasValue || fist ? settings.ClosedHand
                : wallGrip ? settings.WallGripHand : open;
            // Başparmak hep gövdeye (içeri) bakar: sol kol yukarıdayken aynalı, aşağıdayken değil; sağ kol tersi.
            // Değişim yatayda, avuç içi/dışı değişimiyle aynı anda olur; el tepeden/dipten geçerken sıçramaz.
            // Yerde el düz yatar, başparmak yukarıda. Duvarda iki el aynı duvarda olduğundan flip duvar yönünden gelir (avuç duvara döner).
            bool left = arm == ActiveArm.Left;
            // Poz eli omzun iki yanına da gidebilir: yerde yatan elde flip yönden gelir, başparmak yukarıda kalır.
            bool flip = drawOnWall || (clip && dragging) ? handDir.x < 0f : dragging ? left : left ^ !_handUp;
            _handRenderer.flipY = flip ^ gravity < 0f;
        }
    }
}
