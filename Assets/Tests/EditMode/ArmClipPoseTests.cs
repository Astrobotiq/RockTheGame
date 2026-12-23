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
            Assert.AreEqual(_settings.ClosedHand, _right.HandRenderer.sprite);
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
        public void HandShapes_UseExistingSprites()
        {
            var pose = Pose(_right);
            SpriteRenderer hand = _right.HandRenderer;

            SetHands(ArmClipHand.Fist, ArmClipHand.Fist);
            Draw(_right, pose, 10);
            Assert.AreEqual(_settings.ClosedHand, hand.sprite, "yumruk");

            SetHands(ArmClipHand.WallGrip, ArmClipHand.WallGrip);
            Draw(_right, pose, 10);
            Assert.AreEqual(_settings.WallGripHand, hand.sprite, "tutunan");
            Assert.AreEqual(1f, hand.transform.right.y, 1e-3f, "parmak yukarı");

            SetHands(ArmClipHand.WallFlat, ArmClipHand.WallFlat);
            Draw(_right, pose, 10);
            Assert.AreEqual(_settings.OpenHand, hand.sprite, "avuç duvarda: dış yüz");
            Assert.AreEqual(1f, hand.transform.right.y, 1e-3f);

            SetHands(ArmClipHand.Ground, ArmClipHand.Ground);
            Draw(_right, pose, 10);
            Assert.AreEqual(_settings.OpenHand, hand.sprite, "yerde");
            Assert.AreEqual(1f, Mathf.Abs(hand.transform.right.x), 1e-3f, "yatay");
            Assert.AreEqual(hand.transform.right.x < 0f, hand.flipY, "başparmak yukarıda");

            SetHands(ArmClipHand.Free, ArmClipHand.Free);
            Draw(_right, pose, 10);
            Assert.AreEqual(_settings.OpenHandPalm, hand.sprite, "yukarıdaki açık el: avuç içi");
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
