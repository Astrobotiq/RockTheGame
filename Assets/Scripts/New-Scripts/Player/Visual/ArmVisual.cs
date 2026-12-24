using New_Scripts.Player.Nodes.Rotation;
using New_Scripts.Player.Nodes.Spiral;
using New_Scripts.Player.States;
using New_Scripts.UI.Theme;
using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>
    /// Eli ve omuzdan ele giden kolu çizer: boşta el gövdenin yanında süzülür (kol yok), nişanda, duvarda ve pozda ince
    /// kol, tutunca node'a uzanan kalın kol. Yalnızca görsel.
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
            // Kaynak el şu an gövde arkasında olsa da öndeki sırasından kaydırılır.
            hand.sortingOrder = (source._frontOrder ?? srcHand.sortingOrder) - sortingOrderOffset;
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
            _shown = shown;
            ApplyLineVisibility();
            _handRenderer.enabled = shown;
        }

        private void ApplyLineVisibility()
        {
            line.enabled = outlineLine.enabled = _shown && _lineOn;
        }

        /// <summary>Bir kareyi verilen pozla çizer (hayalet kolu).</summary>
        public void DrawPose(in ArmPose pose, float dt) => Draw(pose, dt);

        /// <summary>Gövdenin o anki sprite'ının el pozunu poza yazar (oyuncu, hayalet ve önizleme aynı yolu kullanır).</summary>
        public void AddClipPose(ref ArmPose pose, SpriteRenderer body) => ArmClipPosesSO.Apply(ref pose, settings, body, arm);

        /// <summary>Işınlanmada el omuza oturur, dalgalar silinir.</summary>
        public void Snap(Vector2 shoulder)
        {
            SnapTo(shoulder);
            _grip = 0f;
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
        /// <summary>Kolun görünürlüğü: 0 = taban (ince kol ya da hiç), 1 = kancadaki kalın kol.</summary>
        private float _grip;
        /// <summary>Son boşta karede ince kol vardı (nişan, duvar, poz); tutunurken aynen kalır.</summary>
        private bool _thin;
        private float _shoulderWidth, _handWidth;
        private bool _lineOn = true;
        private bool _shown = true;
        private bool _behind;
        /// <summary>Elin öndeki sırası. İlk çizimde alınır: hayalet sırayı Init'ten sonra katmanına kaydırabiliyor.</summary>
        private int? _frontOrder;
        private float _time;
        private float _runPhase;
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

        /// <summary>Pozdaki açık el gövde merkezinden bu kadar yukarıdaysa avuç içi görünür.</summary>
        private const float PalmHeight = 0.5f;

        /// <summary>Boşta el, prefab sırasının bu kadar altında (gövde arkası).</summary>
        private const int BehindOrderOffset = 2;

        /// <summary>Tutunmayan elin bu karedeki duruşu.</summary>
        private enum Stance { Idle, Run, Rise, Fall, Aim, Wall }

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
            _shoulderWidth = settings.ShoulderWidth;
            _handWidth = settings.HandWidth;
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
            _grip = 0f; // ölüp doğunca büyük yumruk eski değerde kalmasın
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

        /// <summary>
        /// Taban (ince kol ya da hiç) ile kalın kol arasında <see cref="_grip"/> karışımı; eğri yerinde güncellenir.
        /// Üstüne yumru: tutunmada omuzdan ele, bırakmada ve tam tur ödülünde elden omuza. Çizgi kapalıyken eklenmez.
        /// </summary>
        private void UpdateWidth()
        {
            float shoulder = Mathf.Lerp(_thin ? settings.ThinShoulderWidth : 0f, settings.ShoulderWidth, _grip);
            float end = Mathf.Lerp(_thin ? settings.ThinHandWidth : 0f, settings.HandWidth, _grip);
            bool changed = shoulder != _shoulderWidth || end != _handWidth;
            if (changed)
            {
                _shoulderWidth = shoulder;
                _handWidth = end;
                _width.MoveKey(0, new Keyframe(0f, shoulder));
                _width.MoveKey(1, new Keyframe(1f, end));
                _outlineWidth.MoveKey(0, new Keyframe(0f, shoulder + settings.OutlineExtra));
                _outlineWidth.MoveKey(1, new Keyframe(1f, end + settings.OutlineExtra));
            }

            _lineOn = Mathf.Max(shoulder, end) >= settings.LineHideWidth;
            ApplyLineVisibility();

            bool any = false;
            foreach (Wave w in _waves)
                any |= w.Active && HasBulge(w.Kind);

            if (!any || !_lineOn)
            {
                if (!_bulging && !changed) return;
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
            Vector2 body = pose.BodyPosition;
            Vector2? anchor = pose.Anchor;
            Transform node = pose.AnchorNode;
            float progress = 1f;
            var stance = Stance.Idle;
            bool wallGrip = false;
            bool clip = false;
            float wallSide = pose.WallDirection;
            AgeWaves(dt);
            _time += dt;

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
                {
                    SnapTo(shoulder);
                    _grip = 0f; // ışınlanan elde büyük yumruk gövdenin üstünde kalmasın
                }

                // Gövdenin bu karedeki yer değişimi; ışınlanınca önceki konum eski yere ait.
                Vector2 moved = _snapped ? Vector2.zero : body - _prevBody;
                float side = arm == ActiveArm.Left ? -1f : 1f;
                int wallDir = pose.WallDirection;
                Vector2 place;
                if (wallDir != 0)
                {
                    // Duvarda eller duvara yapışır: tırmanırken dönüşümlü tutunur, kayarken düz basar.
                    bool climbing = pose.IsClimbing;
                    if (!_wasOnWall) _wallPhase = arm == ActiveArm.Right ? 0.5f : 0f;
                    if (climbing)
                        _wallPhase = ArmShapeMath.WallPhaseStep(_wallPhase, (body.y - _prevBody.y) * gravity,
                            settings.WallHandLow, settings.WallHandHigh);
                    float rel = climbing
                        ? ArmShapeMath.WallHandOffsetY(_wallPhase, settings.WallHandLow, settings.WallHandHigh)
                        : settings.WallSlideHandY;
                    wallGrip = climbing && ArmShapeMath.IsWallGrip(_wallPhase);
                    stance = Stance.Wall;
                    place = ArmShapeMath.WallFlyTarget(wallDir, settings.WallHandX, rel);
                }
                else if (pose.AimDirection.sqrMagnitude >= 0.01f)
                {
                    stance = Stance.Aim;
                    Vector2 aim = pose.AimDirection;
                    aim.y *= gravity;
                    place = ArmShapeMath.AimFlyTarget(aim, settings.AimCenterY, settings.AimHandDistance);
                }
                else if (!pose.IsGrounded)
                {
                    float upSpeed = pose.Velocity.y * gravity;
                    stance = upSpeed > 0f ? Stance.Rise : Stance.Fall;
                    place = ArmShapeMath.AirFlyTarget(side, settings.RiseHandPos, settings.FallHandPos, upSpeed);
                }
                else if (Mathf.Abs(pose.Velocity.x) > settings.RunSpeedThreshold)
                {
                    stance = Stance.Run;
                    _runPhase = ArmShapeMath.RunPhaseStep(_runPhase, moved.x, settings.RunCycleDistance);
                    place = ArmShapeMath.RunFlyTarget(side, settings.RunHandPos, _runPhase,
                        settings.RunSwingX, settings.RunBobY);
                }
                else
                {
                    place = ArmShapeMath.IdleFlyTarget(side, settings.IdleHandPos, _time,
                        settings.IdleBobSpeed, settings.IdleBobAmount);
                }
                Vector2 target = ArmShapeMath.FromBody(body, place, gravity);
                // Klip pozu nişandan sonra gelir. Duvarda nişan yok sayılır (duvar eli de saymıyor); yerde sol kolun
                // nişanı hareket stick'idir, itme ve çömelmede zaten basılıdır: pozu bozmaz.
                clip = pose.ClipTarget.HasValue && (wallDir != 0 || pose.AimDirection.sqrMagnitude < 0.01f
                                                    || (arm == ActiveArm.Left && pose.IsGrounded));
                if (clip)
                {
                    // _handPos önceki çizimden: o karenin gövdesine göre alınır.
                    if (!_inClip) { _clipStart = _handPos - (_snapped ? body : _prevBody); _clipElapsed = 0f; }
                    _clipElapsed += dt;
                    _handPos = Vector2.Lerp(body + _clipStart, pose.ClipTarget.Value,
                        ArmShapeMath.ExtendProgress(_clipElapsed, settings.ClipBlendSeconds));
                    // Poz bitince yay eldeki yerden, hızsız devam etsin.
                    _handX.Value = _handX.Target = _handPos.x; _handX.Velocity = 0f;
                    _handY.Value = _handY.Target = _handPos.y; _handY.Velocity = 0f;
                    wallSide = pose.ClipFacing;
                }
                else
                {
                    if (pose.HintTarget.HasValue && stance != Stance.Wall)
                    {
                        Vector2 toward = (pose.HintTarget.Value - shoulder).normalized;
                        target = Vector2.Lerp(target, shoulder + toward * settings.IdleReach, settings.AutoAimHintAmount);
                    }
                    // El (ve kolun ortası) yaydan önce gövdeyle taşınır; yoksa koşuda çok geride kalır.
                    Vector2 carry = moved * (stance == Stance.Wall || stance == Stance.Aim ? 1f : settings.FollowShare);
                    _handX.Value += carry.x; _handY.Value += carry.y;
                    _midX.Value += carry.x; _midY.Value += carry.y;
                    _handX.Target = target.x; _handY.Target = target.y;
                    _handX.Step(dt); _handY.Step(dt);
                    _handPos = new Vector2(_handX.Value, _handY.Value);
                }
                _inClip = clip;
                _thin = clip || stance == Stance.Wall || stance == Stance.Aim;
            }

            _grip = Mathf.MoveTowards(_grip, anchor.HasValue ? 1f : 0f,
                dt / Mathf.Max(1e-4f, anchor.HasValue ? settings.GripInSeconds : settings.GripOutSeconds));
            _wasOnWall = stance == Stance.Wall;
            _prevBody = body;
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
            bool bigFist = _grip > settings.BigFistShowGrip;
            float scale = bigFist ? Mathf.Lerp(settings.BigFistStartScale, 1f, _grip) : 1f;
            hand.position = new Vector3(_handPos.x, _handPos.y, hand.position.z);
            hand.localScale = Vector3.one * (scale * (1f + _punch.Value));

            // Parmak yönü ve el biçimi (docs/ucan-eller-plani.md tablosu). drawOnWall: başparmak duvar yönünden gelir;
            // thumbUp: yatay elde başparmak yukarıda.
            Sprite sprite;
            Vector2 handDir = dir;
            bool drawOnWall = false, thumbUp = false;
            Vector2 up = new Vector2(0f, gravity);
            if (anchor.HasValue || bigFist)
            {
                sprite = bigFist ? settings.FlyBigFist : settings.FlyFist;
            }
            else if (clip)
            {
                switch (pose.ClipHand)
                {
                    case ArmClipHand.WallFlat:
                        sprite = settings.FlyFlatPalm;
                        drawOnWall = true;
                        break;
                    case ArmClipHand.WallGrip:
                        sprite = settings.FlyGripHand;
                        drawOnWall = true;
                        break;
                    case ArmClipHand.Fist:
                        sprite = settings.FlyFist;
                        break;
                    default:
                        sprite = (_handPos.y - body.y) * gravity > PalmHeight ? settings.FlyOpenPalm : settings.FlyFlatHand;
                        if (pose.ClipHand == ArmClipHand.Ground)
                        {
                            // Yerde düz yatar ve gövdeden dışarı bakar.
                            handDir = new Vector2(Mathf.Sign(_handPos.x - shoulder.x), 0f);
                            thumbUp = true;
                        }
                        break;
                }
            }
            else
            {
                switch (stance)
                {
                    case Stance.Wall:
                        sprite = !pose.IsClimbing ? settings.FlyFlatHand
                            : wallGrip ? settings.FlyGripHand : settings.FlyOpenHand;
                        drawOnWall = true;
                        break;
                    case Stance.Aim:
                        sprite = settings.FlyPointHand;
                        handDir = pose.AimDirection;
                        break;
                    case Stance.Run:
                        sprite = settings.FlyFist;
                        handDir = new Vector2(Mathf.Sign(pose.Velocity.x), 0f);
                        thumbUp = true;
                        break;
                    case Stance.Fall:
                        sprite = settings.FlyOpenPalm;
                        handDir = up;
                        break;
                    default: // durma, yükselme
                        sprite = settings.FlyFlatHand;
                        handDir = -up;
                        break;
                }
            }
            _handRenderer.sprite = sprite;
            // Duvardaki el parmakları yukarı bakar; flipY ile avuç duvara döner.
            if (drawOnWall) handDir = new Vector2(wallSide * 0.001f, gravity);
            // Tutunan elde yön kolun son parçasından; ayna kararı kirişten (dalga eldiveni çevirmesin).
            Vector2 look = anchor.HasValue ? (Vector2)(_points[n - 1] - _points[n - 2]) : handDir;
            if (look.sqrMagnitude > 1e-8f) hand.right = look;
            // El yukarı mı aşağı mı bakıyor (yerçekimine göre, yatay civarında önceki hâl kalır).
            _handUp = ArmShapeMath.ShowPalm(_handUp, handDir.normalized.y * gravity);
            // Başparmak hep gövdeye (içeri) bakar: sol kol yukarıdayken aynalı, aşağıdayken değil; sağ kol tersi.
            // Değişim yatayda olur; el tepeden/dipten geçerken sıçramaz. Koşuda ve yerde yatan elde başparmak yukarıda.
            // Duvarda iki el aynı duvarda olduğundan flip duvar yönünden gelir (avuç duvara döner).
            bool left = arm == ActiveArm.Left;
            bool flip = drawOnWall || thumbUp ? handDir.x < 0f : left ^ !_handUp;
            _handRenderer.flipY = flip ^ gravity < 0f;

            // Boşta el gövdenin arkasında; pozda yalnız poz isterse.
            _frontOrder ??= _handRenderer.sortingOrder;
            bool behind = !anchor.HasValue && !bigFist && (!_thin || clip && pose.ClipBehind);
            _handRenderer.sortingOrder = _frontOrder.Value - (behind ? BehindOrderOffset : 0);
        }
    }
}
