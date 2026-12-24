using System.Linq;
using New_Scripts.Editor;
using New_Scripts.Multiplayer.Ghost;
using New_Scripts.Player;
using New_Scripts.Player.Visual;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace RockTheGame.Tests
{
    /// <summary>
    /// Kol animasyon pozu (docs/kol-animasyonlari-plani.md, KL1). Pozlar testte kurulur: projedeki asset'ler değişmez,
    /// kopya ayarlar yalnız testteki oyuncu örneğinin kollarına takılır.
    /// </summary>
    public class ArmClipPoseTests
    {
        private const string PlayerPrefabPath = "Assets/Prefab/New/Player/Player.prefab";
        private const string SettingsPath = "Assets/Scripts/New-Scripts/Player/SO/ArmVisualSettings.asset";
        private const float Dt = 1f / 60f;

        private static readonly Vector2 FrontPixel = new Vector2(44f, 40f);
        private static readonly Vector2 BackPixel = new Vector2(20f, 26f);

        private ArmClipPosesSO _poses;
        private ArmVisualSettingsSO _settings;
        private PlayerController _player;
        private SpriteRenderer _body;
        private Transform _root;
        private GhostArmSource _arms;
        private ArmVisual _left, _right;
        private Sprite[] _sprites;
        private GhostView _ghost;

        [SetUp]
        public void SetUp()
        {
            _sprites = BardaClipBuilder.LoadFrames(new BardaClipBuilder.Strip { name = "duvari-itme" });
            _poses = ScriptableObject.CreateInstance<ArmClipPosesSO>();
            SetHands(ArmClipHand.Free, ArmClipHand.Free);
            _settings = Object.Instantiate(AssetDatabase.LoadAssetAtPath<ArmVisualSettingsSO>(SettingsPath));
            var serialized = new SerializedObject(_settings);
            serialized.FindProperty("<ClipPoses>k__BackingField").objectReferenceValue = _poses;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            _player = Object.Instantiate(prefab).GetComponent<PlayerController>();
            foreach (var visual in _player.GetComponentsInChildren<ArmVisual>(true))
            {
                var arm = new SerializedObject(visual);
                arm.FindProperty("settings").objectReferenceValue = _settings;
                arm.ApplyModifiedPropertiesWithoutUndo();
            }
            _arms = GhostEyeSourceFactory.ArmsFrom(_player);

            _root = new GameObject("Root").transform;
            var bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(_root, false);
            _body = bodyGo.AddComponent<SpriteRenderer>();
            _body.sprite = _sprites[0];

            _left = Detached(_arms.Left);
            _right = Detached(_arms.Right);
        }

        [TearDown]
        public void TearDown()
        {
            if (_ghost != null) Object.DestroyImmediate(_ghost.gameObject);
            Object.DestroyImmediate(_root.gameObject);
            Object.DestroyImmediate(_player.gameObject);
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_poses);
        }

        private ArmVisual Detached(GhostArmSource.Side side) =>
            ArmVisual.CreateDetached(side.Visual, _root, side.ShoulderOffset, side.Visual.Line.sharedMaterial, 0);

        private void SetHands(ArmClipHand front, ArmClipHand back) => _poses.SetClips(new ArmClip("duvari-itme",
            new ArmClipFrame(_sprites[0], new ArmClipHandPose(FrontPixel.x, FrontPixel.y, front),
                new ArmClipHandPose(BackPixel.x, BackPixel.y, back)),
            new ArmClipFrame(_sprites[1], new ArmClipHandPose(FrontPixel.x + 2f, FrontPixel.y, front),
                new ArmClipHandPose(BackPixel.x + 2f, BackPixel.y, back))));

        // Havada, nişansız, duran gövde.
        private ArmPose Pose(ArmVisual arm, bool grounded = false) => new ArmPose
        {
            Shoulder = (arm == _left ? _arms.Left : _arms.Right).ShoulderOffset,
            GroundY = -0.5f,
            IsGrounded = grounded,
            GravitySign = 1f,
            TensionGravity = 30f
        };

        private void Draw(ArmVisual arm, ArmPose pose, int frames = 1)
        {
            for (int i = 0; i < frames; i++)
            {
                arm.AddClipPose(ref pose, _body);
                arm.DrawPose(pose, Dt);
            }
        }

        private static Vector2 Hand(ArmVisual arm) => arm.HandRenderer.transform.position;

        private Vector2 World(Vector2 pixel) => ArmClipPosesSO.ToWorld(_body, pixel);

        private static void AreClose(Vector2 expected, Vector2 actual, string message = null) =>
            Assert.Less(Vector2.Distance(expected, actual), 1e-3f, $"{message} beklenen {expected:F3}, gelen {actual:F3}");

        // ---------------- Veri ve dünyaya çevirme ----------------

        [Test]
        public void UnlistedSprite_PoseStaysEmpty_ArmMovesAsBefore()
        {
            _body.sprite = _sprites[5];
            var pose = Pose(_right);
            _right.AddClipPose(ref pose, _body);
            Assert.IsNull(pose.ClipTarget);

            var other = Detached(_arms.Right);
            for (int i = 0; i < 20; i++)
            {
                _right.DrawPose(pose, Dt);
                var plain = Pose(_right);
                other.DrawPose(plain, Dt);
                AreClose(Hand(other), Hand(_right), $"kare {i}");
            }
        }

        [Test]
        public void ToWorld_MirrorsWithFlipX_AndRotatesWithBodyTransform()
        {
            _root.position = new Vector3(3f, 5f, 0f);
            var offset = new Vector2(12f / 24f, 8f / 24f);

            AreClose((Vector2)_root.position + offset, World(FrontPixel), "sağa");
            _body.flipX = true;
            AreClose((Vector2)_root.position + new Vector2(-offset.x, offset.y), World(FrontPixel), "sola");
            _root.rotation = Quaternion.Euler(0f, 0f, 180f);
            AreClose((Vector2)_root.position + new Vector2(offset.x, -offset.y), World(FrontPixel), "ters yerçekimi, sağa");
        }

        [Test]
        public void ToWorld_FollowsSquashScale()
        {
            _body.transform.localScale = new Vector3(1.5f, 0.5f, 1f);
            AreClose(new Vector2(0.75f, 1f / 6f), World(FrontPixel));
        }

        // flipX, kökün açısı, sprite dünyada sağa mı bakıyor.
        [TestCase(false, 0f, true)]
        [TestCase(true, 0f, false)]
        [TestCase(true, 180f, true)]
        [TestCase(false, 180f, false)]
        public void FrontArm_IsTheOneOnTheSideTheSpriteFaces(bool flipX, float angle, bool facesRight)
        {
            _body.flipX = flipX;
            _root.rotation = Quaternion.Euler(0f, 0f, angle);
            var front = Pose(_right);
            var back = Pose(_left);

            (facesRight ? _right : _left).AddClipPose(ref front, _body);
            (facesRight ? _left : _right).AddClipPose(ref back, _body);

            AreClose(World(FrontPixel), front.ClipTarget.Value, "ön");
            AreClose(World(BackPixel), back.ClipTarget.Value, "arka");
            Assert.AreEqual(facesRight ? 1f : -1f, front.ClipFacing);
        }

        [Test]
        public void HandWithoutShape_IsNotPosed_OtherHandIs()
        {
            SetHands(ArmClipHand.Free, ArmClipHand.None);
            var right = Pose(_right);
            var left = Pose(_left);
            _right.AddClipPose(ref right, _body);
            _left.AddClipPose(ref left, _body);

            Assert.IsNotNull(right.ClipTarget);
            Assert.IsNull(left.ClipTarget);
        }

        // ---------------- Giriş, kilit, çıkış ----------------

        [Test]
        public void Entry_BlendsFromCurrentHand_ThenLocksToFrame_WithoutReblending()
        {
            _body.sprite = _sprites[5];
            Draw(_right, Pose(_right), 60);
            var start = Hand(_right);

            _body.sprite = _sprites[0];
            var target = World(FrontPixel);
            Draw(_right, Pose(_right), 2); // 0,033 sn < 0,08 sn
            Assert.Greater(Vector2.Distance(Hand(_right), start), 0.01f, "yola çıktı");
            Assert.Greater(Vector2.Distance(Hand(_right), target), 0.01f, "henüz varmadı");

            Draw(_right, Pose(_right), 4);
            AreClose(target, Hand(_right), "süre dolunca hedefte");

            _body.sprite = _sprites[1];
            Draw(_right, Pose(_right));
            AreClose(World(FrontPixel + new Vector2(2f, 0f)), Hand(_right), "sonraki kare aynı anda");
        }

        [Test]
        public void Entry_MovingBody_BlendStartTravelsWithBody()
        {
            _body.sprite = _sprites[5];
            Draw(_right, Pose(_right), 60);
            var startOffset = Hand(_right); // gövde başta orijinde

            _body.sprite = _sprites[0];
            var targetOffset = World(FrontPixel);
            var segment = targetOffset - startOffset;
            for (int i = 1; i <= 3; i++)
            {
                var moved = new Vector2(0.2f * i, 0f);
                _root.position = moved;
                var pose = Pose(_right);
                pose.Shoulder += moved;
                pose.BodyPosition = moved;
                Draw(_right, pose);

                var offset = Hand(_right) - moved;
                float t = Mathf.Clamp01(Vector2.Dot(offset - startOffset, segment) / segment.sqrMagnitude);
                AreClose(startOffset + segment * t, offset, $"kare {i}: el geride kalmadı");
            }
        }

        [Test]
        public void Exit_SpringContinuesFromHand_NoJump()
        {
            Draw(_right, Pose(_right), 10);
            var locked = Hand(_right);

            _body.sprite = _sprites[5];
            Draw(_right, Pose(_right));
            float first = Vector2.Distance(locked, Hand(_right));
            Draw(_right, Pose(_right), 90);
            float total = Vector2.Distance(locked, Hand(_right));

            Assert.Greater(total, 0.3f, "boştaki yerine döndü");
            Assert.Less(first, total * 0.15f, "ilk karede sıçramadı");
        }

        [Test]
        public void Snap_RestartsBlendFromShoulder()
        {
            Draw(_right, Pose(_right), 10);
            var pose = Pose(_right);

            _right.Snap(pose.Shoulder);
            Draw(_right, pose);

            var target = World(FrontPixel);
            Assert.Greater(Vector2.Distance(Hand(_right), target), 0.01f, "karışım yeniden başladı");
            Assert.Less(Vector2.Distance(Hand(_right), target), Vector2.Distance(pose.Shoulder, target));
        }

        // ---------------- Öncelik ----------------

        [Test]
        public void Hook_BeatsClip_AndExtendsFromCurrentHand()
        {
            Draw(_right, Pose(_right), 10);
            var locked = Hand(_right);
            var pose = Pose(_right);
            pose.Anchor = new Vector2(4f, 4f);

            Draw(_right, pose);
            Assert.Greater(Vector2.Distance(Hand(_right), locked), 0.05f, "aynı karede uzanmaya başladı");
            Draw(_right, pose, 30);

            AreClose(pose.Anchor.Value, Hand(_right));
            Assert.AreEqual(_settings.FlyBigFist, _right.HandRenderer.sprite);
        }

        // kol sağ mı, yerde mi, duvarda mı, klip pozu kalır mı.
        [TestCase(true, false, false, false)]
        [TestCase(true, true, false, false)]
        [TestCase(false, false, false, false)]
        [TestCase(false, true, false, true)]
        [TestCase(true, false, true, true)]
        [TestCase(false, false, true, true)]
        public void Aim_Priority(bool rightArm, bool grounded, bool onWall, bool clipStays)
        {
            var arm = rightArm ? _right : _left;
            var pose = Pose(arm, grounded);
            pose.AimDirection = Vector2.down;
            pose.WallDirection = onWall ? 1 : 0;

            Draw(arm, pose, 60);

            var target = World(rightArm ? FrontPixel : BackPixel);
            if (clipStays) AreClose(target, Hand(arm));
            else Assert.Greater(Vector2.Distance(Hand(arm), target), 0.3f, "nişan pozu bozdu");
        }

        [Test]
        public void Hint_DoesNotShiftClipPose()
        {
            var pose = Pose(_right);
            pose.HintTarget = new Vector2(-5f, 5f);
            Draw(_right, pose, 30);
            AreClose(World(FrontPixel), Hand(_right));
        }

        [Test]
        public void WallClip_ReplacesWallHandTarget()
        {
            var pose = Pose(_right);
            pose.WallDirection = 1;
            pose.IsClimbing = true;
            Draw(_right, pose, 30);
            AreClose(World(FrontPixel), Hand(_right));

            // Poz bitince duvar eli kaldığı yerden sürer.
            _body.sprite = _sprites[5];
            Draw(_right, pose, 90);
            Assert.AreEqual(_settings.WallHandX, Hand(_right).x, 0.02f);
        }

        // ---------------- El biçimleri ----------------

        [Test]
        public void HandShapes_UseFlyingHandSprites()
        {
            var pose = Pose(_right);
            SpriteRenderer hand = _right.HandRenderer;

            SetHands(ArmClipHand.Fist, ArmClipHand.Fist);
            Draw(_right, pose, 10);
            Assert.AreEqual(_settings.FlyFist, hand.sprite, "yumruk");

            SetHands(ArmClipHand.WallGrip, ArmClipHand.WallGrip);
            Draw(_right, pose, 10);
            Assert.AreEqual(_settings.FlyGripHand, hand.sprite, "tutunan");
            Assert.AreEqual(1f, hand.transform.right.y, 1e-3f, "parmak yukarı");

            SetHands(ArmClipHand.WallFlat, ArmClipHand.WallFlat);
            Draw(_right, pose, 10);
            Assert.AreEqual(_settings.FlyFlatPalm, hand.sprite, "avuç duvarda");
            Assert.AreEqual(1f, hand.transform.right.y, 1e-3f);

            SetHands(ArmClipHand.Ground, ArmClipHand.Ground);
            Draw(_right, pose, 10);
            Assert.AreEqual(_settings.FlyFlatHand, hand.sprite, "yerde");
            Assert.AreEqual(1f, Mathf.Abs(hand.transform.right.x), 1e-3f, "yatay");
            Assert.AreEqual(hand.transform.right.x < 0f, hand.flipY, "başparmak yukarıda");

            SetHands(ArmClipHand.Free, ArmClipHand.Free);
            Draw(_right, pose, 10);
            Assert.AreEqual(_settings.FlyFlatHand, hand.sprite, "alçaktaki serbest el: düz dış");

            _poses.SetClips(new ArmClip("duvari-itme", new ArmClipFrame(_sprites[0],
                new ArmClipHandPose(FrontPixel.x, 56f, ArmClipHand.Free),
                new ArmClipHandPose(BackPixel.x, 56f, ArmClipHand.Free))));
            Draw(_right, pose, 10);
            Assert.AreEqual(_settings.FlyOpenPalm, hand.sprite, "yukarıdaki serbest el: avuç içi");
        }

        // ---------------- Süzülen eller ve kolun görünmesi (docs/ucan-eller-plani.md) ----------------

        private static void AssertLines(ArmVisual arm, bool shown, string message)
        {
            foreach (var line in arm.GetComponentsInChildren<LineRenderer>(true))
                Assert.AreEqual(shown, line.enabled, $"{message}: {line.name}");
        }

        private static float EndWidth(ArmVisual arm) => arm.Line.widthCurve.Evaluate(1f);

        [Test]
        public void Free_NoArm_Aim_ThinArm_Hook_FullArm_ThenGoneAfterRelease()
        {
            _body.sprite = _sprites[5];
            var pose = Pose(_right);
            Draw(_right, pose, 30);
            AssertLines(_right, false, "boşta");

            var aim = pose;
            aim.AimDirection = Vector2.right;
            Draw(_right, aim, 30);
            AssertLines(_right, true, "nişanda");
            Assert.AreEqual(_settings.ThinHandWidth, EndWidth(_right), 1e-4f);
            Assert.AreEqual(_settings.FlyPointHand, _right.HandRenderer.sprite);

            var hook = pose;
            hook.Anchor = new Vector2(3f, 1f);
            Draw(_right, hook, 60); // yumru da sönsün
            Assert.AreEqual(_settings.HandWidth, EndWidth(_right), 1e-4f);
            Assert.AreEqual(_settings.ShoulderWidth, _right.Line.widthCurve.Evaluate(0f), 1e-4f);
            Assert.AreEqual(1f, _right.HandRenderer.transform.localScale.x, 0.01f);

            Draw(_right, pose, Mathf.CeilToInt(_settings.GripOutSeconds / Dt) + 1);
            AssertLines(_right, false, "bırakınca");
        }

        // Uzaktan bırakınca el omuza ışınlanır: büyük yumruk gövdenin üstünde kalmamalı.
        [Test]
        public void Release_FarAnchor_NoBigFistOrLineAtShoulder()
        {
            _body.sprite = _sprites[5];
            var pose = Pose(_right);
            var hook = pose;
            hook.Anchor = new Vector2(8f, 0f);
            Draw(_right, hook, 30);

            Draw(_right, pose);

            Assert.AreNotEqual(_settings.FlyBigFist, _right.HandRenderer.sprite);
            AssertLines(_right, false, "uzak bırakma");
        }

        [Test]
        public void Release_NearAnchor_ShrinksOverGripOutTime()
        {
            _body.sprite = _sprites[5];
            var pose = Pose(_right);
            var hook = pose;
            hook.Anchor = new Vector2(2f, 0f);
            Draw(_right, hook, 60);

            Draw(_right, pose);
            Assert.AreEqual(_settings.FlyBigFist, _right.HandRenderer.sprite, "ilk kare");
            AssertLines(_right, true, "ilk kare");

            Draw(_right, pose, Mathf.CeilToInt(_settings.GripOutSeconds / Dt));
            Assert.AreNotEqual(_settings.FlyBigFist, _right.HandRenderer.sprite);
            AssertLines(_right, false, "süre dolunca");
        }

        [Test]
        public void SetShownFalse_HidesEverything_EvenWhileHooked()
        {
            var hook = Pose(_right);
            hook.Anchor = new Vector2(3f, 1f);
            Draw(_right, hook, 20);
            _right.SetShown(false);
            _right.DrawPose(hook, Dt);

            AssertLines(_right, false, "gizli");
            Assert.IsFalse(_right.HandRenderer.enabled);
        }

        [Test]
        public void FreeHand_SitsBehindBody_AimingHandInFront()
        {
            _body.sprite = _sprites[5];
            int front = _arms.Right.Visual.GetComponentInChildren<SpriteRenderer>(true).sortingOrder;
            Draw(_right, Pose(_right), 2);
            Assert.AreEqual(front - 2, _right.HandRenderer.sortingOrder);

            var aim = Pose(_right);
            aim.AimDirection = Vector2.right;
            Draw(_right, aim);
            Assert.AreEqual(front, _right.HandRenderer.sortingOrder);
        }

        // Ön el pozda önde, Behind işaretli arka el gövdenin arkasında.
        private void SetBackHandBehind() => _poses.SetClips(new ArmClip("duvari-itme", new ArmClipFrame(_sprites[0],
            new ArmClipHandPose(FrontPixel.x, FrontPixel.y, ArmClipHand.WallFlat),
            new ArmClipHandPose(BackPixel.x, BackPixel.y, ArmClipHand.WallFlat, behind: true))));

        [Test]
        public void ClipHand_Behind_SitsBehindBody_OthersStayInFront()
        {
            SetBackHandBehind();
            int front = _arms.Right.Visual.GetComponentInChildren<SpriteRenderer>(true).sortingOrder;
            int leftFront = _arms.Left.Visual.GetComponentInChildren<SpriteRenderer>(true).sortingOrder;
            Draw(_right, Pose(_right), 10);
            Draw(_left, Pose(_left), 10);
            Assert.AreEqual(front, _right.HandRenderer.sortingOrder, "ön el");
            Assert.AreEqual(leftFront - 2, _left.HandRenderer.sortingOrder, "arka el");

            var hook = Pose(_left);
            hook.Anchor = new Vector2(-3f, 1f);
            Draw(_left, hook);
            Assert.AreEqual(leftFront, _left.HandRenderer.sortingOrder, "kanca pozu yener");
        }

        // Hayalet kolu o an önde ya da arkada duran bir koldan kopyalanabilir.
        [TestCase(false)]
        [TestCase(true)]
        public void CopiedArm_HasSameOrders_WhetherSourceHandIsBehindOrInFront(bool sourceBehind)
        {
            _body.sprite = _sprites[5];
            int front = _arms.Right.Visual.GetComponentInChildren<SpriteRenderer>(true).sortingOrder;
            var aim = Pose(_right);
            aim.AimDirection = Vector2.right;
            Draw(_right, sourceBehind ? Pose(_right) : aim, 2);

            var copy = ArmVisual.CreateDetached(_right, _root, _arms.Right.ShoulderOffset, _right.Line.sharedMaterial, 10);

            Draw(copy, aim);
            Assert.AreEqual(front - 10, copy.HandRenderer.sortingOrder, "nişanda önde");
            Draw(copy, Pose(_right));
            Assert.AreEqual(front - 12, copy.HandRenderer.sortingOrder, "boşta arkada");
        }

        // Durma, yükselme, düşme, koşu yerleri; ters yerçekiminde dikey aynalanır.
        [TestCase(1f)]
        [TestCase(-1f)]
        public void FreeHands_SettleAtPlannedPlaces(float gravity)
        {
            _body.sprite = _sprites[5];
            var idle = new Vector2(_settings.IdleHandPos.x, _settings.IdleHandPos.y * gravity);
            var rise = new Vector2(_settings.RiseHandPos.x, _settings.RiseHandPos.y * gravity);
            var fall = new Vector2(_settings.FallHandPos.x, _settings.FallHandPos.y * gravity);

            var pose = Pose(_right, grounded: true);
            pose.GravitySign = gravity;
            Draw(_right, pose, 90);
            Assert.AreEqual(idle.x, Hand(_right).x, 0.02f, "durma x");
            Assert.AreEqual(idle.y, Hand(_right).y, _settings.IdleBobAmount + 0.02f, "durma y");

            pose.IsGrounded = false;
            pose.Velocity = new Vector2(0f, 5f * gravity);
            Draw(_right, pose, 90);
            AreClose(rise, Hand(_right), "yükselme");

            pose.Velocity = new Vector2(0f, -5f * gravity);
            Draw(_right, pose, 90);
            AreClose(fall, Hand(_right), "düşme");
            Assert.AreEqual(_settings.FlyOpenPalm, _right.HandRenderer.sprite);
            Assert.AreEqual(gravity, _right.HandRenderer.transform.right.y, 1e-3f, "parmak yukarı");

            pose.IsGrounded = true;
            pose.Velocity = new Vector2(10f, 0f);
            Draw(_right, pose, 90);
            Assert.AreEqual(_settings.RunHandPos.x, Hand(_right).x, _settings.RunSwingX + 0.02f, "koşu x");
            Assert.AreEqual(_settings.RunHandPos.y * gravity, Hand(_right).y, _settings.RunBobY + 0.02f, "koşu y");
            Assert.AreEqual(_settings.FlyFist, _right.HandRenderer.sprite);
        }

        [Test]
        public void Teleport_HandIsNotDraggedAlong()
        {
            _body.sprite = _sprites[5];
            var pose = Pose(_right);
            Draw(_right, pose, 30);

            var far = new Vector2(100f, 50f);
            pose.Shoulder += far;
            pose.BodyPosition = far;
            Draw(_right, pose);

            Assert.Less(Vector2.Distance(Hand(_right), far), 2f);
        }

        // ---------------- Hayalet ----------------

        [Test]
        public void Ghost_ReadsSameTargetFromItsOwnBodySprite()
        {
            var animation = _player.GetComponentInChildren<PlayerAnimationController>(true);
            _ghost = GhostView.CreateFrom(animation.GetComponent<SpriteRenderer>(), animation.GetComponent<Animator>(),
                null, _arms);
            _ghost.SetVisible(true);
            var body = _ghost.GetComponentsInChildren<SpriteRenderer>(true).First(r => r.name == "Body");

            foreach (bool facingRight in new[] { true, false })
            {
                var pose = new GhostPose { Position = new Vector2(2f, 1f), FacingRight = facingRight };
                _ghost.ResetHistory();
                for (int i = 0; i < 20; i++)
                {
                    _ghost.Apply(pose);
                    body.sprite = _sprites[0]; // EditMode'da Animator ilerlemez
                    _ghost.TickEffects(Dt);
                }

                foreach (var arm in _ghost.GetComponentsInChildren<ArmVisual>(true))
                {
                    bool front = (arm.Side == ActiveArm.Right) == facingRight;
                    AreClose(ArmClipPosesSO.ToWorld(body, front ? FrontPixel : BackPixel), Hand(arm), $"{arm.Side}");
                }
            }
        }

        [Test]
        public void Ghost_DrawsBehindHandBehind()
        {
            SetBackHandBehind();
            var animation = _player.GetComponentInChildren<PlayerAnimationController>(true);
            _ghost = GhostView.CreateFrom(animation.GetComponent<SpriteRenderer>(), animation.GetComponent<Animator>(),
                null, _arms);
            _ghost.SetVisible(true);
            var body = _ghost.GetComponentsInChildren<SpriteRenderer>(true).First(r => r.name == "Body");
            var arms = _ghost.GetComponentsInChildren<ArmVisual>(true);

            var pose = new GhostPose { Position = new Vector2(2f, 1f), FacingRight = true };
            _ghost.ResetHistory();
            for (int i = 0; i < 20; i++)
            {
                _ghost.Apply(pose);
                body.sprite = _sprites[0]; // EditMode'da Animator ilerlemez
                _ghost.TickEffects(Dt);
            }

            var front = arms.First(a => a.Side == ActiveArm.Right).HandRenderer;
            var back = arms.First(a => a.Side == ActiveArm.Left).HandRenderer;
            int frontSource = _arms.Right.Visual.GetComponentInChildren<SpriteRenderer>(true).sortingOrder;
            int backSource = _arms.Left.Visual.GetComponentInChildren<SpriteRenderer>(true).sortingOrder;
            int shift = frontSource - front.sortingOrder; // hayaletin katman kaydırması
            Assert.AreEqual(backSource - shift - 2, back.sortingOrder, "arka el gövde arkasında");
        }

        // ---------------- Projedeki asset ----------------

        [Test]
        public void ProjectAsset_IsLinked_ClipsMatchStrips_NoEmptySprite()
        {
            var poses = AssetDatabase.LoadAssetAtPath<ArmVisualSettingsSO>(SettingsPath).ClipPoses;
            Assert.IsNotNull(poses, "ArmVisualSettings → ClipPoses");
            var strips = BardaClipBuilder.LoadStrips();
            foreach (var clip in poses.Clips)
            {
                var strip = strips.FirstOrDefault(s => s.name == clip.Name);
                Assert.IsNotNull(strip, $"klip adı şerit adı olmalı: {clip.Name}");
                CollectionAssert.AreEqual(BardaClipBuilder.LoadFrames(strip), clip.Frames.Select(f => f.Sprite).ToArray(),
                    clip.Name);
            }
        }

        [TestCase("duvari-itme", 8)]
        [TestCase("bekleme-tac", 14)]
        [TestCase("bekleme-esneme", 14)]
        [TestCase("ucurum-kenari", 8)]
        [TestCase("duvarda-yorulma", 8)]
        [TestCase("bekleme-bakinma", 14)]
        [TestCase("donus-kaymasi", 5)]
        [TestCase("comelme", 8)]
        public void PlannedStrips_HaveTheFrameCountsOfThePlan(string name, int count)
        {
            var frames = BardaClipBuilder.LoadFrames(new BardaClipBuilder.Strip { name = name });
            Assert.AreEqual(count, frames.Length);
            CollectionAssert.AllItemsAreNotNull(frames);
        }
    }
}
