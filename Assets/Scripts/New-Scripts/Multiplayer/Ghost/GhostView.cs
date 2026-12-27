using System.Collections.Generic;
using New_Scripts.Multiplayer.Penalty;
using New_Scripts.Player;
using New_Scripts.Player.Visual;
using UnityEngine;

namespace New_Scripts.Multiplayer.Ghost
{
    /// <summary>
    /// Rakibin ya da kaydın hayaleti: tek düz mürekkep renginde ("kâğıt kesik"; <see cref="GhostRole.Screen"/>'de tel kafes) gövde, gözler ve oyuncunun kol koduyla çizilen iki kol. Görsel çalışırken
    /// oyuncunun kendi sprite, animator ve kol kaynaklarından kurulur (karakter değişince hayalet de güncel kalır).
    /// Collider ve oyuncu script'i yok. Gövde ve gözler bir görsel kökte durur; ters yerçekiminde o kök oyuncudaki gibi
    /// 180° takla atar. Sahne kökünde durur; hiçbir Room'un altında olmadığı için oda uyutulunca kapanmaz.
    /// </summary>
    public sealed class GhostView : MonoBehaviour
    {
        public const string ObjectName = "[MP Ghost]";
        /// <summary>Hayaletin bütün sprite'ları bu kadar geri alınır: kendi içindeki sıra korunur, hepsi gerçek oyuncunun arkasında kalır.</summary>
        public const int SortingOrderOffset = 10;
        // Hayalet ekranı: panonun (Background 100) üstünde, tuşların (900) altında.
        private const string ScreenSortingLayer = "Background";
        private const int ScreenSortingOrder = 200;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int VerticalVelocityHash = Animator.StringToHash("VerticalVelocity");
        private static readonly int JumpChainHash = Animator.StringToHash("JumpChain");
        private static readonly int IsSwingingHash = Animator.StringToHash("IsSwinging");
        private static readonly int IsDashingHash = Animator.StringToHash("IsDashing");
        private static readonly int IsWallClimbingHash = Animator.StringToHash("IsWallClimbing");
        private static readonly int IsWallSlidingHash = Animator.StringToHash("IsWallSliding");
        private static readonly int DashTriggerHash = Animator.StringToHash("DashTrigger");
        private static readonly int DashPoseHash = Animator.StringToHash("DashPose");
        private static readonly int IsGravityFlippingHash = Animator.StringToHash("IsGravityFlipping");
        private static readonly int JumpTriggerHash = Animator.StringToHash("JumpTrigger");
        private static readonly int IsHopHash = Animator.StringToHash("IsHop");
        private static readonly int HopPhaseHash = Animator.StringToHash("HopPhase");
        private static readonly int SwingPhaseHash = Animator.StringToHash("SwingPhase");
        private static readonly int ClimbPhaseHash = Animator.StringToHash("ClimbPhase");
        private static readonly int IsSlingGatheringHash = Animator.StringToHash("IsSlingGathering");
        private static readonly int IsSlingingHash = Animator.StringToHash("IsSlinging");
        private static readonly int SlingPhaseHash = Animator.StringToHash("SlingPhase");
        private static readonly int SlingReleaseTriggerHash = Animator.StringToHash("SlingReleaseTrigger");
        private static readonly int IsDuckingHash = Animator.StringToHash("IsDucking");
        private static readonly int DuckPhaseHash = Animator.StringToHash("DuckPhase");
        private static readonly int IsSkiddingHash = Animator.StringToHash("IsSkidding");
        private static readonly int IsOnLedgeHash = Animator.StringToHash("IsOnLedge");
        private static readonly int BlendId = Shader.PropertyToID("_Blend");
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        private static readonly int ExhaustedId = Shader.PropertyToID("_Exhausted");
        private static readonly int WireOriginId = Shader.PropertyToID("_WireOrigin");

        /// <summary>Gövde ve gözlerin kökü; yerçekimi taklası bunu döndürür.</summary>
        public const string VisualName = "Visual";

        private SpriteRenderer _body;
        private GhostInkMaterials _materials;
        private float _blend;
        private float _exhausted = -1f; // -1: ilk pozda anında
        private float _colorSeconds = 0.15f;
        private Transform _visual;
        private Transform _squash;
        private Vector2 _squashBase;
        private PlayerSquashSettingsSO _squashSettings;
        private PlayerStatsSO _stats;
        private SlingPoseDetector _slingDetector;
        private float _slingElevation;
        private SlingAnimMath.ShoulderLean _shoulderLean;
        private float _angle;
        private float _targetAngle;
        private int _flipDirection = 1;
        private float _flipSeconds = 0.15f;
        private Animator _animator;
        private bool _visible;
        private byte? _lastDashCount;
        private int _dashPose;
        private JumpPoseDetector _jumpDetector;
        private bool _hop, _fromGround;
        private bool _jumpedThisPose;
        // Tamponlu zıplamanın yer teması tek karedir, mesaja düşmeyebilir: düşüyordu ve altında zemin var.
        private bool _fell, _landedUnseen;
        /// <summary>Zıplama bulunduğunda merkezin bu kadar altındaki zemin, kalkışın yerden olduğunu söyler.</summary>
        private const float TakeoffDepth = 1.5f;
        // Seri zıplama (BA11): yerden ayrılalı geçen süre pozun yerden mi havadan mı kalktığını söyler.
        private JumpChain _chain;
        private float _airSeconds;
        private float _jumpSpeed;
        private float _gravity;
        private float _swingPhase = SwingAnimMath.ForwardBottom;
        private Vector2 _swingPosition;
        private float _climbPhase;
        private GhostPose _pose;
        private bool _ducking;
        private float _duckTime;
        private SkidDetector _skid;
        private int _moveSign;
        // Zemine göre yatay hızın kısa belleği: bakış hızdan önce döner (dönüş kayması).
        private float _runVelocity;
        /// <summary>Bellekteki hız MaxRun'dan sıfıra 1/bu kadar saniyede söner.</summary>
        private const float RunMemoryRate = 4f;
        // Uçurum kenarı (BA6): yerel oyuncunun zemin sorgusu hayaletin konumunda. Ekran hayaletinde yok.
        private KinematicPhysicsHandler _footing;
        private bool _onLedge;
        private GhostMarker _marker;
        private GhostEyes _eyes;
        private GhostArms _arms;
        private GhostEffects _effects;
        private float _leanAngle;
        private float _leanTarget;
        private Vector2 _lastBubblePosition;
        private bool _hasPose;
        private bool _wasShown;
        private PenaltyBubbleView _bubble;
        private PenaltyBubbleSettingsSO _bubbleSettings;
        private float _bubbleSeconds;

        /// <summary>Rakibin ceza balonu şu an hayaletin çevresinde görünüyor.</summary>
        public bool HasBubble => _bubble != null && !_bubble.IsPopping;
        // Hayaletteki balon yerel oyuncununkinden soluk: rakibin cezasını göster, ama oyunu kapatma.
        private const float BubbleAlpha = 0.6f;

        /// <summary>Bu kadardan büyük sıçrama ışınlanmadır (ölüm/respawn, ceza): iz temizlenir.</summary>
        private const float TrailClearDistance = 3f;
        private const float HitchSeconds = 0.1f;

        /// <summary>Kayıt hayaletinin "bizim hayalet" işareti; MP rakibinde yok (null).</summary>
        public GhostMarker Marker => _marker;

        /// <summary>Hayaletin şu an çizdiği iz; efekti yoksa (ekran rolü, kaynak yok) hep None.</summary>
        public GhostTrail ActiveTrail => _effects?.Trail ?? GhostTrail.None;
        /// <summary>Balondaki uçuş pozu: kökün z açısı (oyuncuda PenaltyHandler, ~70°).</summary>
        public float LeanAngle => _leanAngle;

        /// <summary>Gövdenin kendi mürekkep materyali: taç <c>_Blend</c>'i rakibin dash hakkını izler (HG1, HG4).</summary>
        public Material BodyMaterial => _materials?.Body;

        /// <summary>Hayaletin kendi materyalleri; ekran bunlara pano kırpmasını yazar (<c>ApplyClip</c>).</summary>
        public IReadOnlyList<Material> Materials => _materials.All;

        /// <summary>Ekran rolünde bütün telleri beyaza çevirir (dash, sapan). Göz bebeği koyu kalır.</summary>
        public void SetFlash(bool flash)
        {
            if (!_materials.IsScreen) return;
            float value = flash ? 1f : 0f;
            foreach (var material in _materials.All)
                if (material != _materials.Ink) material.SetFloat(FlashId, value);
        }

        /// <summary>Görsel kökün z açısı (0 ya da 180, takla sırasında arası).</summary>
        public float VisualAngle => _angle;

        /// <param name="gravityFlipSeconds">Yarım taklanın süresi (PlayerStatsSO.GravityFlipVisualDuration).</param>
        public static GhostView CreateFrom(SpriteRenderer bodySource, Animator animatorSource,
            GhostEyeSource eyesSource = null, GhostArmSource armsSource = null, GhostEffectSource effectSource = null,
            GhostRole role = GhostRole.Rival, string objectName = null, float gravityFlipSeconds = 0.15f,
            bool withMarker = false, float jumpSpeed = 0f, float gravity = 0f, PlayerStatsSO stats = null)
        {
            var root = new GameObject(objectName ?? ObjectName);
            var view = root.AddComponent<GhostView>();
            view._flipSeconds = gravityFlipSeconds;
            view._jumpSpeed = jumpSpeed;
            view._gravity = gravity;
            view._stats = stats;
            var materials = view._materials = new GhostInkMaterials(GhostVisualSettingsSO.Load(), role);
            // Ekranda yalnız gövde, gözler ve kollar: iz, toz, işaret ve kâğıt kenar yok.
            if (materials.IsScreen)
            {
                effectSource = null;
                withMarker = false;
            }

            if (!materials.IsScreen) view._footing = bodySource.GetComponentInParent<KinematicPhysicsHandler>();

            view._visual = new GameObject(VisualName).transform;
            view._visual.SetParent(root.transform, false);

            // Oyuncuda gövde ve gözler ayak pivotlu Squash altında (KH1): hayalette de aynı ara obje.
            Transform bodyRoot = view._visual;
            var squashSource = bodySource.GetComponentInParent<PlayerSquash>();
            if (squashSource != null)
            {
                view._squash = new GameObject(squashSource.name).transform;
                view._squash.SetParent(view._visual, false);
                view._squash.localPosition = squashSource.transform.localPosition;
                view._squashBase = squashSource.transform.localPosition;
                view._squashSettings = squashSource.Settings;
                bodyRoot = view._squash;
            }

            var bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(bodyRoot, false);
            bodyGo.transform.localPosition = bodySource.transform.localPosition;
            bodyGo.transform.localRotation = bodySource.transform.localRotation;
            bodyGo.transform.localScale = bodySource.transform.localScale;

            view._body = bodyGo.AddComponent<SpriteRenderer>();
            view._body.sprite = bodySource.sprite;
            view._body.sharedMaterial = materials.Body;
            materials.Outline(view._body);
            view._body.sortingLayerID = bodySource.sortingLayerID;
            view._body.sortingOrder = bodySource.sortingOrder - SortingOrderOffset; // gerçek oyuncunun arkasında

            view._animator = bodyGo.AddComponent<Animator>();
            if (animatorSource != null) view._animator.runtimeAnimatorController = animatorSource.runtimeAnimatorController;

            if (eyesSource?.Root != null)
                view._eyes = GhostEyes.Create(eyesSource, bodyRoot, bodyGo.transform, bodySource.transform, materials, SortingOrderOffset);

            if (armsSource != null)
            {
                view._arms = GhostArms.Create(armsSource, root.transform, view._body, materials, SortingOrderOffset);
                view._colorSeconds = armsSource.ColorTransitionSeconds;
            }
            view._effects = GhostEffects.Create(effectSource, materials, SortingOrderOffset);

            if (withMarker) view._marker = GhostMarker.Create(root.transform, view._body, GhostVisualSettingsSO.Load(), role);

            if (materials.IsScreen) MoveToScreenLayer(root);
            else GhostOutlineCasters.Register(root);
            view.SetVisible(false);
            return view;
        }

        // Parçaların kendi sırası korunur, en alttaki ScreenSortingOrder'a oturur.
        private static void MoveToScreenLayer(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            int lowest = int.MaxValue;
            foreach (var renderer in renderers) lowest = Mathf.Min(lowest, renderer.sortingOrder);
            int layer = SortingLayer.NameToID(ScreenSortingLayer);
            foreach (var renderer in renderers)
            {
                renderer.sortingLayerID = layer;
                renderer.sortingOrder += ScreenSortingOrder - lowest;
            }
        }

        // İç teller gövdeye göre çizilir; sprite köşeleri gruplanınca nesne matrisi güvenilmez, konum buradan verilir.
        private void WriteWireOrigin()
        {
            if (_materials.IsScreen) _materials.Body.SetVector(WireOriginId, _body.transform.position);
        }

        public void SetVisible(bool visible)
        {
            _visible = visible;
            UpdateRenderers();
        }

        /// <summary>Sonraki pozu ilk poz sayar: kollar oturur, dash animasyonu sayaç farkından tetiklenmez (ekran döngüsü).</summary>
        public void ResetHistory()
        {
            _hasPose = false;
            _lastDashCount = null;
            _jumpDetector = default;
            _chain = default;
            _hop = _fromGround = false;
            _slingDetector = default;
            _slingElevation = 0f;
            _duckTime = 0f;
            _skid = default;
            _moveSign = 0;
            _runVelocity = 0f;
            _fell = _landedUnseen = false;
            _onLedge = false;
            _exhausted = -1f;
            _effects?.Cut();
        }

        public void Apply(GhostPose pose)
        {
            // Hızlı harekette (sapan 70 birim/sn) takılan bir kare 3 birimi aşar: eşik hızla büyür.
            float step = TrailClearDistance + Mathf.Max(Mathf.Abs(pose.Speed), Mathf.Abs(pose.VerticalVelocity)) * HitchSeconds;
            bool teleported = !_hasPose || Vector2.Distance(_pose.Position, pose.Position) > step
                              || (_pose.IsHidden && !pose.IsHidden); // yakında yeniden doğuş
            if (teleported && _hasPose) _effects?.Cut();
            if (teleported)
            {
                _jumpDetector = default;
                _chain = default;
                _hop = _fromGround = false;
                _slingDetector = default;
                _slingElevation = 0f;
                _duckTime = 0f;
                _skid = default;
                _moveSign = 0;
                _runVelocity = 0f;
                _fell = _landedUnseen = false;
                _onLedge = false;
            }
            else TrackMoveSign(pose);
            ApplyGravity(pose, teleported);
            _hasPose = true;
            _pose = pose;
            transform.position = new Vector3(pose.Position.x, pose.Position.y, transform.position.z);
            if (teleported) _arms?.Snap(pose.Position);
            // Gönderenin flipX'i ters yerçekiminde zaten aynalı (PlayerAnimationController); döndürülen kökte aynen doğru.
            _body.flipX = !pose.FacingRight;
            Vector2 scale = GhostBodyScale.Resolve(pose.BodyScale);
            _ducking = GhostBodyScale.TakeDuck(ref scale);
            if (_squash != null)
            {
                _squash.localScale = new Vector3(scale.x, scale.y, 1f);
                PlaceSquash();
            }
            ApplyAnimator(pose);
            if (teleported) Settle(pose);
            UpdateRenderers();
            WriteWireOrigin();
        }

        private static readonly int IdleState = Animator.StringToHash("Idle");
        private static readonly int FallState = Animator.StringToHash("Fall");

        // İlk beliriş ve ışınlanma: Animator önceki yerden kalma durumdan (ya da boş parametrelerden) iniş oynatmasın.
        private void Settle(GhostPose pose)
        {
            if (_animator.runtimeAnimatorController == null || !_animator.isActiveAndEnabled) return;
            _animator.Play(pose.IsGrounded ? IdleState : FallState, 0, 0f);
        }

        // Pozda yatay hızın yalnız büyüklüğü var; yönü konum farkından, hareketli zeminin payı düşülerek.
        private void TrackMoveSign(GhostPose pose)
        {
            float delta = pose.Position.x - _pose.Position.x;
            if (pose.Carrier is { } carrier && _pose.Carrier is { } previous && carrier.Id == previous.Id)
                delta -= carrier.Position.x - previous.Position.x;
            if (Mathf.Abs(delta) > 1e-4f) _moveSign = delta > 0f ? 1 : -1;
        }

        // Oyuncudaki gibi: duvar pozunda ayaklar duvar yüzeyine değer (gönderen duvara bakar), sapanda gövde eğilir.
        private void PlaceSquash()
        {
            if (_squash == null) return;
            var position = new Vector2(_pose.IsWallClimbing || _pose.IsWallSliding
                ? WallAnimMath.SquashOffsetX(_body.flipX ? -1 : 1, _body.transform.localPosition.x)
                : _squashBase.x, _squashBase.y);
            float angle = SlingAnimMath.Angle(_slingElevation, _body.flipX ^ _pose.GravityFlipped);
            if (angle != 0f) position = SlingAnimMath.RotateAround(position, _squashSettings.SlingLeanPivot, angle);
            _shoulderLean = angle == 0f ? default : new SlingAnimMath.ShoulderLean(
                _visual.localRotation * _squashSettings.SlingLeanPivot, angle,
                _squashSettings.SlingLeanMaxDegrees, _squashSettings.SlingLeanShoulderPull);
            _squash.localRotation = Quaternion.Euler(0f, 0f, angle);
            _squash.localPosition = new Vector3(position.x, position.y, _squash.localPosition.z);
        }

        // Oyuncudaki PlayerGravityVisual: yerçekimi dönünce kök hareket yönüne doğru takla atar; ışınlanmada anında.
        private void ApplyGravity(GhostPose pose, bool snap)
        {
            float target = pose.GravityFlipped ? 180f : 0f;
            if (snap)
            {
                _angle = _targetAngle = target;
                ApplyVisualRotation();
                return;
            }
            if (target == _targetAngle) return;
            bool worldRight = pose.FacingRight ^ pose.GravityFlipped;
            _flipDirection = GravityFlipVisualMath.ChooseDirection(_angle == _targetAngle, worldRight ? 1 : -1, _flipDirection);
            _targetAngle = target;
        }

        private bool IsFlipping => _angle != _targetAngle;

        private void ApplyVisualRotation() => _visual.localRotation = Quaternion.Euler(0f, 0f, _angle);

        // Rakip ölüyken (IsHidden) hayalet aynı odada olsa da görünmez.
        private bool ShouldShow => _visible && !_pose.IsHidden;

        private void UpdateRenderers()
        {
            bool shown = ShouldShow;
            if (!shown) _effects?.Clear(); // yeniden belirince eski konumdan iz çekilmesin
            _wasShown = shown;
            _body.enabled = shown;
            _eyes?.SetVisible(shown && !IsFlipping); // oyuncuda da takla sırasında gözler gizli
            _arms?.SetShown(shown);
            if (!shown) TickMarker(0f);
            RefreshBubble();
        }

        // Baş tarafı: normalde sprite sınırının üstü, ters yerçekiminde altı (görsel kök takla atar, işaret dönmez).
        private void TickMarker(float deltaTime)
        {
            if (_marker == null) return;
            Bounds bounds = _body.bounds;
            bool flipped = _pose.GravityFlipped;
            _marker.Tick(ShouldShow, bounds.center.x, flipped ? bounds.min.y : bounds.max.y, flipped, deltaTime);
        }

        // Rakip balondayken (ve hayalet görünürken) çevresinde balon durur; balon bitince patlar, hayalet gizlenirse hemen kalkar.
        private void RefreshBubble()
        {
            bool want = ShouldShow && _pose.InBubble;
            if (want && !HasBubble)
            {
                _bubbleSettings ??= PenaltyBubbleSettingsSO.Load();
                _bubble = PenaltyBubbleView.Create(_bubbleSettings.bubbleRadius, _body, _bubbleSettings.bubbleMaterial, BubbleAlpha);
                _bubbleSeconds = 0f;
                _lastBubblePosition = _pose.Position;
            }
            else if (!want && _bubble != null)
            {
                if (ShouldShow && HasBubble) _bubble.Pop();
                else if (HasBubble) DestroyView(_bubble);
                _bubble = null;
            }

            if (!HasBubble) return;
            float scale = PenaltyBubbleMath.InflateScale(_bubbleSeconds / Mathf.Max(0.01f, _bubbleSettings.inflateSeconds),
                _bubbleSettings.inflateOvershoot);
            _bubble.Follow(new Vector3(_pose.Position.x, _pose.Position.y, transform.position.z), scale);
        }

        private static void DestroyView(PenaltyBubbleView view)
        {
            if (view == null) return;
            if (Application.isPlaying) Destroy(view.gameObject); else DestroyImmediate(view.gameObject);
        }

        /// <summary>Gözleri pozla günceller; LateUpdate'te, animator EyePosition'ı oynattıktan sonra çağrılır.</summary>
        public void TickEyes(float deltaTime) => _eyes?.Tick(VisualPose(_pose), deltaTime);

        // Görsel kök döndüğünde dikey hız kökün yerelinde ters: + = yerçekimine karşı (PlayerAnimationController gibi).
        private static GhostPose VisualPose(GhostPose pose)
        {
            if (pose.GravityFlipped) pose.VerticalVelocity = -pose.VerticalVelocity;
            return pose;
        }

        /// <summary>Takla, kollar, taç rengi, iz ve tozları ilerletir (LateUpdate'te; testler doğrudan çağırır).</summary>
        public void TickEffects(float deltaTime)
        {
            if (IsFlipping)
            {
                _angle = GravityFlipVisualMath.Step(_angle, _targetAngle, _flipDirection, deltaTime, _flipSeconds);
                ApplyVisualRotation();
                if (!IsFlipping) UpdateRenderers();
            }
            TickClimb(deltaTime);
            TickSling(deltaTime);
            TickDuckAndSkid(deltaTime);
            TickLedge();
            _arms?.Tick(_pose, ShouldShow, deltaTime, _shoulderLean, _squash != null ? _squash.localScale.x : 1f);
            TickCrown(deltaTime);
            TickExhausted(deltaTime);
            TickChain(deltaTime);
            // TickSling'den sonra: sapanın hali bu karenin pozundan.
            if (_hasPose) _effects?.Tick(_pose, ShouldShow, _slingDetector.Gathering, _slingDetector.Launching, deltaTime);
            _bubbleSeconds += deltaTime;
            RefreshBubble();
            TickLean(deltaTime);
            TickMarker(deltaTime);
            WriteWireOrigin();
        }

        // Tırmanma karesi duvarda gidilen yoldan. Yorgunluk pozu yok: mesajda dayanıklılık bilgisi taşınmıyor.
        private void TickClimb(float deltaTime)
        {
            if (_animator.runtimeAnimatorController == null || !_animator.isActiveAndEnabled) return;
            _climbPhase = _hasPose && _pose.IsWallClimbing
                ? WallAnimMath.AdvanceClimbPhase(_climbPhase, VisualPose(_pose).VerticalVelocity, deltaTime)
                : 0f;
            _animator.SetFloat(ClimbPhaseHash, _climbPhase);
        }

        // Çömelik karesi ve dönüş kayması (BA5). Kayma için stick yerine bakış yönü: gönderen bakışı stick'ten alır.
        private void TickDuckAndSkid(float deltaTime)
        {
            if (!_hasPose || _animator.runtimeAnimatorController == null || !_animator.isActiveAndEnabled) return;
            _animator.SetBool(IsDuckingHash, _ducking);
            _animator.SetFloat(DuckPhaseHash, DuckAnimMath.Time(_duckTime));
            _duckTime = _ducking ? _duckTime + deltaTime : 0f;

            if (_stats == null) return;
            bool canSkid = _pose.IsGrounded && !_ducking && !_pose.IsDashing && !_pose.IsSwinging
                           && !_pose.IsWallClimbing && !_pose.IsWallSliding && !_pose.InBubble && !_jumpedThisPose
                           // Anchor varken oyuncu koşu durumunda değildir (salınım ya da sapan).
                           && !_pose.LeftAnchor.HasValue && !_pose.RightAnchor.HasValue && !_slingDetector.Gathering && !_slingDetector.Launching;
            int facing = _pose.FacingRight ^ _pose.GravityFlipped ? 1 : -1;
            float velocityX = _moveSign * _pose.Speed;
            _runVelocity = Mathf.Abs(velocityX) >= Mathf.Abs(_runVelocity) && velocityX * _runVelocity >= 0f
                ? velocityX
                : Mathf.MoveTowards(_runVelocity, velocityX, _stats.MaxRun * RunMemoryRate * deltaTime);
            if (!canSkid) _runVelocity = 0f;
            // Gönderenin bakışı stick'le aynı karede döner, hızı 0,1 sn içinde: örnekler yüksek hızı atlayabilir.
            _animator.SetBool(IsSkiddingHash, _skid.Step(canSkid, facing,
                _runVelocity * facing < 0f ? _runVelocity : velocityX, _stats.MaxRun, deltaTime));
        }

        // Duvarı itme hayalette yok: stick mesajda taşınmıyor, duvarın dibinde boşta durmakla itmek aynı poz.
        // Oda uyurken collider'lar kapalı: arkada zemin bulunmaz, kenar pozu oynamaz.
        private void TickLedge()
        {
            if (_footing == null || !_hasPose || _animator.runtimeAnimatorController == null
                || !_animator.isActiveAndEnabled) return;
            bool still = ShouldShow && !_pose.IsDashing && !_pose.IsSwinging && !_pose.IsWallClimbing
                         && !_pose.IsWallSliding && !_pose.InBubble
                         && LedgeAnimMath.IsStill(_pose.IsGrounded, _ducking, 0, _pose.Speed);
            _onLedge = still && LedgeAnimMath.Probe(_footing, _pose.Position,
                _pose.FacingRight ^ _pose.GravityFlipped ? 1 : -1, _pose.GravityFlipped ? -1 : 1, _onLedge);
            _animator.SetBool(IsOnLedgeHash, _onLedge);
        }

        private void TickSling(float deltaTime)
        {
            if (_stats == null || !_hasPose) return;
            // Hız büyüklükleri: |x| ve dünya y'si; eğim için yön bakıştan geldiğinden bu yeter.
            var speed = new Vector2(_pose.Speed, _pose.VerticalVelocity);
            _slingDetector.Step(_pose.LeftAnchor, _pose.RightAnchor, speed,
                _pose.IsSwinging || _pose.IsDashing || _pose.InBubble,
                // Yerde sapan hakkı hemen dolar: gerilirken harcanmış görünmeyebilir.
                _pose.SlingshotExhausted || _pose.IsGrounded, _stats, deltaTime);

            if (_squashSettings != null)
            {
                float max = _squashSettings.SlingLeanMaxDegrees;
                if (_slingDetector.Launching)
                    _slingElevation = SlingAnimMath.Elevation(speed.x, speed.y, max);
                else if (!_slingDetector.Gathering && !_pose.IsGrounded && !_pose.IsSwinging && !_pose.IsDashing
                         && !_pose.IsWallClimbing && !_pose.IsWallSliding && !_jumpedThisPose)
                    _slingElevation = SlingAnimMath.Return(_slingElevation, max, _squashSettings.SlingLeanReturnSeconds, deltaTime);
                else
                    _slingElevation = 0f;
                PlaceSquash();
            }

            if (_animator.runtimeAnimatorController == null || !_animator.isActiveAndEnabled) return;
            _animator.SetBool(IsSlingGatheringHash, _slingDetector.Gathering);
            _animator.SetBool(IsSlingingHash, _slingDetector.Launching);
            _animator.ResetTrigger(SlingReleaseTriggerHash);
            if (_slingDetector.Released) _animator.SetTrigger(SlingReleaseTriggerHash);
            if (_slingDetector.Gathering)
                _animator.SetFloat(SlingPhaseHash,
                    SlingAnimMath.GatherTime(_slingDetector.Elapsed / _stats.SlingshotAnticipationDuration));
            else if (_slingDetector.Launching)
                _animator.SetFloat(SlingPhaseHash,
                    SlingAnimMath.FlightTime(_slingDetector.Elapsed / _stats.SlingDashDuration));
        }

        private void LateUpdate()
        {
            TickEyes(Time.deltaTime);
            TickEffects(Time.deltaTime);
        }

        // Oyuncu balonda uçuş yönüne ~70° yatar (PenaltyHandler.Fly); hayalet aynı açıyı kendi konum farkından bulur.
        // Balon bitince oyuncu gibi anında dik.
        private void TickLean(float deltaTime)
        {
            float before = _leanAngle;
            if (!HasBubble || _bubbleSettings == null)
            {
                _leanAngle = _leanTarget = 0f;
            }
            else if (deltaTime > 0f)
            {
                Vector2 delta = _pose.Position - _lastBubblePosition;
                float directionX = delta.sqrMagnitude > 1e-8f ? delta.normalized.x : 0f;
                _leanTarget = PenaltyBubbleMath.TargetPoseAngle(directionX, _bubbleSettings.poseAngleDegrees, _leanTarget);
                float rate = _bubbleSettings.poseAngleDegrees / Mathf.Max(0.05f, _bubbleSettings.liftSeconds);
                _leanAngle = Mathf.MoveTowards(_leanAngle, _leanTarget, rate * deltaTime);
            }
            _lastBubblePosition = _pose.Position;
            if (_leanAngle != before) transform.rotation = Quaternion.Euler(0f, 0f, _leanAngle);
        }

        // Dash hakkı bitince taç silüet rengine döner: taç rengi gönderenin dash hakkını izler (PlayerColorController._Blend gibi kısa geçişle).
        private void TickCrown(float deltaTime)
        {
            float target = _pose.DashExhausted ? 1f : 0f;
            if (_blend == target) return;
            _blend = Mathf.MoveTowards(_blend, target, deltaTime / Mathf.Max(0.01f, _colorSeconds));
            _materials.Body.SetFloat(BlendId, _blend);
        }

        // Hayalet ekranında biten sapan hakkı: kollar ve eller taçla aynı hızda söner.
        private void TickExhausted(float deltaTime)
        {
            if (!_materials.IsScreen || !_hasPose) return;
            float target = _pose.SlingshotExhausted ? 1f : 0f;
            if (_exhausted == target) return;
            _exhausted = _exhausted < 0f
                ? target
                : Mathf.MoveTowards(_exhausted, target, deltaTime / Mathf.Max(0.01f, _colorSeconds));
            _materials.Arm.SetFloat(ExhaustedId, _exhausted);
            _materials.Hand.SetFloat(ExhaustedId, _exhausted);
        }

        private void OnDestroy()
        {
            _materials?.Dispose();
            _effects?.Dispose();
            if (_bubble != null) DestroyView(_bubble);
        }

        private void ApplyAnimator(GhostPose pose)
        {
            if (_animator.runtimeAnimatorController == null || !_animator.isActiveAndEnabled) return;

            _animator.SetFloat(SpeedHash, pose.Speed);
            _animator.SetBool(IsGroundedHash, pose.IsGrounded);
            _animator.SetFloat(VerticalVelocityHash, VisualPose(pose).VerticalVelocity);
            _animator.SetBool(IsSwingingHash, pose.IsSwinging);
            _animator.SetBool(IsDashingHash, pose.IsDashing);
            _animator.SetBool(IsWallClimbingHash, pose.IsWallClimbing);
            _animator.SetBool(IsWallSlidingHash, pose.IsWallSliding);
            _animator.SetBool(IsGravityFlippingHash, IsFlipping);
            _animator.SetBool(IsDuckingHash, _ducking);

            // Zıplama mesajda yok: elindeki pozdan bulunur. Önceki uygulamada alınmayan tetik düşer.
            _animator.ResetTrigger(JumpTriggerHash);
            float upSpeed = VisualPose(pose).VerticalVelocity;
            // Sapanda hız 0'dan fırlatış hızına ara değerle geçer: aradaki değer zıplama sanılmasın.
            _jumpedThisPose = _jumpDetector.Step(pose.Position, pose.Speed, upSpeed,
                pose.IsDashing || pose.IsSwinging || _slingDetector.Gathering || _slingDetector.Launching, _jumpSpeed);
            // Zemin sorgusu yoksa (ekran) düşerken dik zıplama yerdendir: duvar zıplaması yataydır, tutunma _fell'i siler.
            _landedUnseen = _jumpedThisPose && _fell && (_footing != null
                ? _footing.HasFooting(pose.Position, pose.GravityFlipped ? -1 : 1, TakeoffDepth)
                : JumpClipMath.PoseKind(false, pose.Speed, _jumpSpeed) != JumpKind.Wall);
            if (_jumpedThisPose || pose.IsGrounded || pose.IsDashing || pose.IsSwinging || pose.IsWallClimbing
                || pose.IsWallSliding) _fell = false;
            else if (upSpeed < -1f) _fell = true;
            ApplyHop(pose, upSpeed);
            if (_jumpedThisPose) ApplyChain(pose);
            if (_jumpedThisPose) _animator.SetTrigger(JumpTriggerHash);
            ApplySwingPhase(pose);

            // Dash sayacı değiştiyse dash başladı (kayıp paket olsa da sayaç farkı görülür).
            bool dashStarted = _lastDashCount.HasValue && pose.DashCount != _lastDashCount.Value;
            if (dashStarted) _animator.SetTrigger(DashTriggerHash);
            // Yön mesajda ayrı alan değil: oyuncu gibi hızdan (DashAnimMath). Dash bitince son yön kalır.
            if (pose.IsDashing)
            {
                _dashPose = DashAnimMath.Pose(pose.Speed, upSpeed, pose.IsGrounded, dashStarted ? 0 : _dashPose);
                _animator.SetInteger(DashPoseHash, _dashPose);
            }
            _lastDashCount = pose.DashCount;
        }

        // Zıplama pozunda zemin bayrağı hâlâ açık olabilir; tamponlu zıplamada yerde poz hiç gelmeyebilir.
        private void ApplyChain(GhostPose pose)
        {
            bool fromGround = pose.IsGrounded || _landedUnseen || _airSeconds <= JumpChain.MaxContactSeconds;
            int foot = _chain.Jump(JumpClipMath.PoseKind(fromGround, pose.Speed, _jumpSpeed), _ducking);
            _animator.SetInteger(JumpChainHash, foot);
            if (foot == 0) return;
            _hop = false;
            _animator.SetBool(IsHopHash, false);
        }

        private void TickChain(float deltaTime)
        {
            if (!_hasPose) return;
            var visual = VisualPose(_pose);
            bool grounded = _pose.IsGrounded && !_jumpedThisPose && visual.VerticalVelocity <= 0.1f;
            _airSeconds = grounded ? 0f : _airSeconds + deltaTime;
            // Hızlı yükseliş: launch pad.
            if (_pose.IsDashing || _pose.IsSwinging || _pose.InBubble || IsFlipping || _slingDetector.Gathering
                || _slingDetector.Launching || visual.VerticalVelocity > _jumpSpeed * 1.2f)
                _chain.Break();
            else
                _chain.Step(grounded, _pose.IsWallClimbing, deltaTime);
        }

        // Stick pozda yok: yerden kalkan (arada düşmemiş, duvara değmemiş) ve yatay hızı olmayan zıplama yerinde sayılır.
        private void ApplyHop(GhostPose pose, float upSpeed)
        {
            bool offGroundOnly = !pose.IsDashing && !pose.IsSwinging && !pose.IsWallClimbing && !pose.IsWallSliding && !IsFlipping;
            if (pose.IsGrounded || _landedUnseen) _fromGround = true;
            else if (upSpeed <= 0f || !offGroundOnly) _fromGround = false;

            if (_jumpedThisPose)
            {
                _hop = _fromGround && offGroundOnly && JumpClipMath.Pick(JumpKind.Ground, _ducking, 0, pose.Speed) == JumpClip.Hop;
                _fromGround = false;
            }
            // Zıplama pozunda zemin bayrağı hâlâ açık olabilir. Üst sınır: launch pad.
            else if (_hop && (!offGroundOnly || pose.Speed >= JumpClipMath.StillSpeed || upSpeed > _jumpSpeed * 1.2f
                              || (pose.IsGrounded && upSpeed <= 0.1f)))
                _hop = false;

            _animator.SetBool(IsHopHash, _hop);
            _animator.SetFloat(HopPhaseHash, JumpClipMath.HopPhase(upSpeed, _jumpSpeed));
        }

        // Pozda hızın yalnız büyüklükleri var; yönleri konum farkından.
        private void ApplySwingPhase(GhostPose pose)
        {
            Vector2 delta = pose.Position - _swingPosition;
            _swingPosition = pose.Position;
            Vector2? left = pose.LeftAnchor, right = pose.RightAnchor;
            if (!pose.IsSwinging || (left ?? right) is not { } anchor)
                _swingPhase = SwingAnimMath.ForwardBottom;
            else if (delta.sqrMagnitude > 1e-8f)
            {
                if (left.HasValue && right.HasValue) anchor = (left.Value + right.Value) * 0.5f;
                var velocity = delta.normalized * new Vector2(pose.Speed, pose.VerticalVelocity).magnitude;
                _swingPhase = SwingAnimMath.Phase(pose.Position - anchor, velocity, _gravity, pose.GravityFlipped ? -1 : 1,
                    pose.FacingRight ^ pose.GravityFlipped ? 1 : -1, _swingPhase);
            }
            _animator.SetFloat(SwingPhaseHash, _swingPhase);
        }
    }
}
