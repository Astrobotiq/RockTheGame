using System.Linq;
using NUnit.Framework;
using New_Scripts.Multiplayer.Ghost;
using UnityEngine;

namespace RockTheGame.Tests.Multiplayer
{
    /// <summary>
    /// Hayalet görseli oyuncunun sprite/animator/ip kaynaklarından kurulur; collider ve oyuncu script'i taşımaz,
    /// sahne kökünde durur. docs/superpowers/plans/2026-11-06-mp4-ghost.md → Task 2.
    /// </summary>
    public class GhostViewTests
    {
        private GameObject _source;
        private SpriteRenderer _body;
        private Animator _animator;
        private GhostView _ghost;

        [SetUp]
        public void SetUp()
        {
            _source = new GameObject("FakePlayer");
            var bodyGo = new GameObject("Animation");
            bodyGo.transform.SetParent(_source.transform, false);
            bodyGo.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            _body = bodyGo.AddComponent<SpriteRenderer>();
            _body.sortingLayerName = "Player";
            _body.sortingOrder = 5;
            _animator = bodyGo.AddComponent<Animator>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_ghost != null) Object.DestroyImmediate(_ghost.gameObject);
            if (_player != null) Object.DestroyImmediate(_player.gameObject);
            // Patlayan balon kendini Update'te siler; EditMode'da Update yok.
            foreach (var bubble in Object.FindObjectsByType<New_Scripts.Multiplayer.Penalty.PenaltyBubbleView>(FindObjectsSortMode.None))
                Object.DestroyImmediate(bubble.gameObject);
            // EditMode'da GhostView.OnDestroy çalışmaz: efektlerin kökü burada silinir.
            for (var go = GameObject.Find(EffectsRoot); go != null; go = GameObject.Find(EffectsRoot))
                Object.DestroyImmediate(go);
            Object.DestroyImmediate(_source);
        }

        [Test]
        public void CreateFrom_CopiesSpriteAnimatorAndSorting_NoColliderNoPlayerScripts()
        {
            _ghost = GhostView.CreateFrom(_body, _animator);

            var sprite = _ghost.GetComponentInChildren<SpriteRenderer>();
            Assert.IsNotNull(sprite);
            Assert.AreEqual(_body.sortingLayerID, sprite.sortingLayerID);
            Assert.AreEqual(5 - GhostView.SortingOrderOffset, sprite.sortingOrder);
            Assert.AreEqual(1f, sprite.color.a, 1e-3f, "gövde opak");
            Assert.IsNotNull(_ghost.GetComponentInChildren<Animator>());
            Assert.IsEmpty(_ghost.GetComponentsInChildren<LineRenderer>(true), "kol kaynağı yoksa kol da yok");
            Assert.IsEmpty(_ghost.GetComponentsInChildren<Collider2D>(true));
            Assert.IsNull(_ghost.GetComponentInChildren<New_Scripts.Player.PlayerController>(true));
            Assert.AreEqual(GhostView.ObjectName, _ghost.gameObject.name);
        }

        [Test]
        public void CreateFrom_IsRootObject()
        {
            _ghost = GhostView.CreateFrom(_body, _animator);
            Assert.IsNull(_ghost.transform.parent);
        }

        [Test]
        public void Apply_SetsPositionAndFlip()
        {
            _ghost = GhostView.CreateFrom(_body, _animator);
            _ghost.SetVisible(true);

            _ghost.Apply(new GhostPose { Position = new Vector2(3f, 4f), FacingRight = false, LeftAnchor = new Vector2(5f, 9f) });

            Assert.AreEqual(new Vector3(3f, 4f, 0f), _ghost.transform.position);
            var sprite = _ghost.GetComponentInChildren<SpriteRenderer>();
            Assert.IsTrue(sprite.flipX);
        }

        [Test]
        public void Apply_HiddenPose_HidesBodyAndRopesEvenWhenVisible()
        {
            // Rakip öldü: hayalet aynı odada olsa da görünmez; respawn'da yeniden belirir.
            _ghost = GhostView.CreateFrom(_body, _animator);
            _ghost.SetVisible(true);

            _ghost.Apply(new GhostPose { Position = Vector2.zero, LeftAnchor = Vector2.one, IsHidden = true });
            Assert.IsFalse(_ghost.GetComponentInChildren<SpriteRenderer>().enabled);
            foreach (var rope in _ghost.GetComponentsInChildren<LineRenderer>(true)) Assert.IsFalse(rope.enabled);

            _ghost.Apply(new GhostPose { Position = Vector2.zero, IsHidden = false });
            Assert.IsTrue(_ghost.GetComponentInChildren<SpriteRenderer>().enabled);
        }

        private GhostEyeSource FakeEyes(out Transform eyesRoot)
        {
            eyesRoot = new GameObject("Eyes").transform;
            eyesRoot.SetParent(_source.transform, false);
            var source = new GhostEyeSource
            {
                Root = eyesRoot,
                VelocitySensitivity = 0.01f,
                MaxPupilOffset = 0.1f,
                PupilSmoothSpeed = 10f,
                FlipParentTransform = true
            };
            foreach (var (name, x) in new[] { ("LeftEyesContainer", 0f), ("RightContainer", 0.39f) })
            {
                var container = new GameObject(name).transform;
                container.SetParent(eyesRoot, false);
                container.localPosition = new Vector3(x, 0.52f, 0f);
                SpriteRenderer Make(string n, int order)
                {
                    var r = new GameObject(n).AddComponent<SpriteRenderer>();
                    r.transform.SetParent(container, false);
                    r.sortingLayerName = "Player";
                    r.sortingOrder = order;
                    return r;
                }
                source.Eyes.Add(new GhostEyeSource.Eye { Container = container, Background = Make("EyeBg", 4), Pupil = Make("Eye", 5), Blink = Make("EyeFg", 6) });
            }
            return source;
        }

        [Test]
        public void CreateFrom_WithEyes_CopiesEyesAboveGhostBodyBelowRealPlayer()
        {
            _body.sortingOrder = 0;
            _ghost = GhostView.CreateFrom(_body, _animator, FakeEyes(out _));

            var renderers = _ghost.GetComponentsInChildren<SpriteRenderer>(true);
            Assert.AreEqual(7, renderers.Length, "gövde + 2 göz x 3 katman");
            int bodyOrder = -GhostView.SortingOrderOffset;
            foreach (var r in renderers)
            {
                if (r.name == "Body") continue;
                Assert.Greater(r.sortingOrder, bodyOrder, $"{r.name} hayalet gövdesinin önünde olmalı");
                Assert.Less(r.sortingOrder, 0, $"{r.name} gerçek oyuncunun arkasında olmalı");
                Assert.AreEqual(1f, r.color.a, 1e-3f);
            }
        }

        [Test]
        public void Apply_FacingLeft_MirrorsEyes()
        {
            _ghost = GhostView.CreateFrom(_body, _animator, FakeEyes(out _));
            _ghost.SetVisible(true);

            _ghost.Apply(new GhostPose { Position = Vector2.zero, FacingRight = false });
            _ghost.TickEyes(0.016f);

            var eyesRoot = _ghost.transform.Find("Visual/Eyes");
            Assert.IsNotNull(eyesRoot);
            Assert.AreEqual(-1f, eyesRoot.localScale.x);
        }

        [Test]
        public void Pupils_LookAlongMovement()
        {
            _ghost = GhostView.CreateFrom(_body, _animator, FakeEyes(out _));
            _ghost.SetVisible(true);
            var pupil = _ghost.transform.Find("Visual/Eyes/RightContainer/Eye");
            float rest = pupil.localPosition.x;

            _ghost.Apply(new GhostPose { Position = Vector2.zero, FacingRight = true, Speed = 20f });
            for (int i = 0; i < 30; i++) _ghost.TickEyes(0.05f);

            Assert.Greater(pupil.localPosition.x, rest + 0.05f, "koşarken göz bebeği ileri bakmalı");
        }

        [Test]
        public void HiddenPose_HidesEyesToo()
        {
            _ghost = GhostView.CreateFrom(_body, _animator, FakeEyes(out _));
            _ghost.SetVisible(true);

            _ghost.Apply(new GhostPose { Position = Vector2.zero, IsHidden = true });

            foreach (var r in _ghost.GetComponentsInChildren<SpriteRenderer>(true)) Assert.IsFalse(r.enabled, r.name);
        }

        // ---------------- Kollar (HG3): gerçek Player prefabının ArmVisual'ları ----------------

        private const string PlayerPrefabPath = "Assets/Prefab/New/Player/Player.prefab";
        private New_Scripts.Player.PlayerController _player;

        private GhostView GhostFromRealPlayer(GhostRole role = GhostRole.Rival)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            Assert.IsNotNull(prefab, PlayerPrefabPath);
            _player = Object.Instantiate(prefab).GetComponent<New_Scripts.Player.PlayerController>();
            var animation = _player.GetComponentInChildren<New_Scripts.Player.Visual.PlayerAnimationController>(true);
            var ghost = GhostView.CreateFrom(animation.GetComponent<SpriteRenderer>(), animation.GetComponent<Animator>(),
                GhostEyeSourceFactory.From(_player), GhostEyeSourceFactory.ArmsFrom(_player), null, role);
            ghost.SetVisible(true);
            return ghost;
        }

        private static New_Scripts.Player.Visual.ArmVisual GhostArm(GhostView ghost, New_Scripts.Player.ActiveArm side)
        {
            foreach (var arm in ghost.GetComponentsInChildren<New_Scripts.Player.Visual.ArmVisual>(true))
                if (arm.Side == side) return arm;
            Assert.Fail($"hayalette {side} kolu yok");
            return null;
        }

        private static void Tick(GhostView ghost, GhostPose pose, int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                ghost.Apply(pose);
                ghost.TickEffects(1f / 60f);
            }
        }

        [Test]
        public void RealPlayer_GhostHasBothArmVisuals_WithOutlineAndHand_NoOldSquare()
        {
            _ghost = GhostFromRealPlayer();

            var left = GhostArm(_ghost, New_Scripts.Player.ActiveArm.Left);
            var right = GhostArm(_ghost, New_Scripts.Player.ActiveArm.Right);
            Assert.IsNull(left.Owner, "hayalet kolu oyuncuya bağlı değil");
            Assert.AreEqual(2, left.GetComponentsInChildren<LineRenderer>(true).Length, "çizgi + kontur");
            Assert.IsNotNull(right.HandRenderer);
            Assert.IsNull(_ghost.transform.Find("LeftArmPivot"), "eski Square kol kalktı");
            foreach (var r in _ghost.GetComponentsInChildren<Renderer>(true))
                Assert.IsFalse(r.GetComponentInParent<New_Scripts.Player.PlayerController>(), "hayalet oyuncunun altında değil");
        }

        [Test]
        public void RealPlayer_HookedArm_ReachesAnchorWithClosedHand_FreeArmStaysOpen()
        {
            _ghost = GhostFromRealPlayer();
            var anchor = new Vector2(2f, 5f);

            Tick(_ghost, new GhostPose { Position = Vector2.zero, FacingRight = true, IsSwinging = true, LeftAnchor = anchor }, 30);

            var left = GhostArm(_ghost, New_Scripts.Player.ActiveArm.Left);
            var line = left.GetComponent<LineRenderer>();
            Assert.IsTrue(line.enabled);
            Vector3 tip = line.GetPosition(line.positionCount - 1);
            Assert.AreEqual(anchor.x, tip.x, 0.05f);
            Assert.AreEqual(anchor.y, tip.y, 0.05f);
            var settings = UnityEditor.AssetDatabase.LoadAssetAtPath<New_Scripts.Player.Visual.ArmVisualSettingsSO>(
                "Assets/Scripts/New-Scripts/Player/SO/ArmVisualSettings.asset");
            Assert.AreEqual(settings.FlyBigFist, left.HandRenderer.sprite, "tutunan el kapalı");

            var right = GhostArm(_ghost, New_Scripts.Player.ActiveArm.Right);
            Assert.IsTrue(right.HandRenderer.enabled, "boştaki el görünür");
            Assert.IsFalse(right.GetComponent<LineRenderer>().enabled, "boştaki kol çizgisi kapalı");
            Assert.AreNotEqual(settings.FlyBigFist, right.HandRenderer.sprite);
            Assert.Less(Vector2.Distance(right.HandRenderer.transform.position, Vector2.zero), 2f, "boştaki el gövdenin yanında");
        }

        [Test]
        public void RealPlayer_HiddenGhost_HidesArms()
        {
            _ghost = GhostFromRealPlayer();
            Tick(_ghost, new GhostPose { Position = Vector2.zero, RightAnchor = new Vector2(3f, 3f), IsHidden = true }, 2);

            foreach (var r in _ghost.GetComponentsInChildren<Renderer>(true)) Assert.IsFalse(r.enabled, r.name);
        }

        // ---------------- UE4: süzülen eller (docs/ucan-eller-plani.md) ----------------

        [TestCase(GhostRole.Rival)]
        [TestCase(GhostRole.Recording)]
        [TestCase(GhostRole.Screen)]
        public void RealPlayer_FlyingHands_OrderThinArmFistHideAndTeleport(GhostRole role)
        {
            _ghost = GhostFromRealPlayer(role);
            var settings = UnityEditor.AssetDatabase.LoadAssetAtPath<New_Scripts.Player.Visual.ArmVisualSettingsSO>(
                "Assets/Scripts/New-Scripts/Player/SO/ArmVisualSettings.asset");
            var body = _ghost.transform.Find("Visual").GetComponentsInChildren<SpriteRenderer>(true)
                .First(r => r.name == "Body");
            var arm = GhostArm(_ghost, New_Scripts.Player.ActiveArm.Right);
            var line = arm.GetComponent<LineRenderer>();
            var hand = arm.HandRenderer;
            var idle = new GhostPose { Position = Vector2.zero, FacingRight = true, IsGrounded = true };

            Tick(_ghost, idle, 30);
            Assert.IsFalse(line.enabled, "boşta kol yok");
            Assert.AreEqual(body.sortingLayerID, hand.sortingLayerID);
            Assert.Less(hand.sortingOrder, body.sortingOrder, "boştaki el gövdenin arkasında");

            var wall = new GhostPose { Position = Vector2.zero, FacingRight = true, IsWallSliding = true };
            Tick(_ghost, wall, 30);
            Assert.IsTrue(line.enabled, "duvarda ince kol");
            Assert.AreEqual(settings.ThinHandWidth, line.widthCurve.Evaluate(1f), 1e-4f);
            Assert.Greater(hand.sortingOrder, body.sortingOrder, "duvar eli önde");

            var hooked = new GhostPose
            {
                Position = Vector2.zero, FacingRight = true, IsSwinging = true, RightAnchor = new Vector2(2f, 3f)
            };
            Tick(_ghost, hooked, 60);
            Assert.AreEqual(settings.HandWidth, line.widthCurve.Evaluate(1f), 1e-4f);
            Assert.AreEqual(settings.FlyBigFist, hand.sprite);
            Assert.Greater(hand.sortingOrder, body.sortingOrder, "kancadaki yumruk önde");

            _ghost.SetVisible(false);
            _ghost.TickEffects(1f / 60f);
            foreach (var r in arm.GetComponentsInChildren<Renderer>(true)) Assert.IsFalse(r.enabled, r.name);
            _ghost.SetVisible(true);

            var far = idle;
            far.Position = new Vector2(100f, 50f);
            Tick(_ghost, far, 1);
            Assert.IsFalse(line.enabled, "ışınlanınca kol uzamaz");
            Assert.AreNotEqual(settings.FlyBigFist, hand.sprite);
            Assert.Less(Vector2.Distance(hand.transform.position, far.Position), 2f, "el gövdeyle ışınlandı");
        }

        // ---------------- HK2: bütün renderer'lar mürekkep ----------------

        [TestCase(GhostRole.Rival)]
        [TestCase(GhostRole.Recording)]
        public void RealPlayer_EveryRendererIsInk_EyeWhitesPaper_PlayerUntouched(GhostRole role)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            _player = Object.Instantiate(prefab).GetComponent<New_Scripts.Player.PlayerController>();
            var before = new System.Collections.Generic.Dictionary<Renderer, Material>();
            foreach (var r in _player.GetComponentsInChildren<Renderer>(true)) before[r] = r.sharedMaterial;
            var animation = _player.GetComponentInChildren<New_Scripts.Player.Visual.PlayerAnimationController>(true);

            _ghost = GhostView.CreateFrom(animation.GetComponent<SpriteRenderer>(), animation.GetComponent<Animator>(),
                GhostEyeSourceFactory.From(_player), GhostEyeSourceFactory.ArmsFrom(_player),
                GhostEyeSourceFactory.DashFrom(_player), role);
            _ghost.SetVisible(true);
            Tick(_ghost, new GhostPose { Position = Vector2.zero, IsDashing = true, SlingshotExhausted = true }, 5);
            Move(_ghost, new GhostPose { IsDashing = true, DashCount = 1, SlingshotExhausted = true, Speed = 33f }, new Vector2(33f, 0f), 8);

            var settings = GhostVisualSettingsSO.Load();
            var renderers = new System.Collections.Generic.List<Renderer>(_ghost.GetComponentsInChildren<Renderer>(true));

            foreach (var r in renderers)
            {
                Assert.AreEqual(settings.inkShader, r.sharedMaterial.shader, r.name);
                Color expected = r.name == "EyeBg" ? settings.paper : settings.Ink(role);
                Color actual = r.sharedMaterial.GetColor("_InkColor");
                Assert.AreEqual(expected.r, actual.r, 1e-3f, r.name);
                Assert.AreEqual(expected.g, actual.g, 1e-3f, r.name);
                Assert.AreEqual(expected.b, actual.b, 1e-3f, r.name);
                Assert.AreEqual(r.name == "Body", r.sharedMaterial.GetFloat("_CrownTolerance") > 0f, $"{r.name}: taç yalnız gövdede");
            }
            var effects = InEffects<Renderer>();
            Assert.IsTrue(effects.Exists(r => r is MeshRenderer), "iz");
            Assert.IsTrue(effects.Exists(r => r is ParticleSystemRenderer), "toz");
            foreach (var r in effects)
            {
                Assert.AreEqual(settings.effectShader, r.sharedMaterial.shader, r.name);
                Color expected = settings.Ink(role);
                Color actual = r.sharedMaterial.GetColor("_InkColor");
                Assert.AreEqual(expected.r, actual.r, 1e-3f, r.name);
                Assert.AreEqual(expected.g, actual.g, 1e-3f, r.name);
                Assert.AreEqual(expected.b, actual.b, 1e-3f, r.name);
                Assert.AreEqual(settings.effectAlpha, actual.a, 1e-3f, r.name);
                if (r is ParticleSystemRenderer) Assert.IsNotNull(r.sharedMaterial.mainTexture, $"{r.name}: toz dokusu korunur");
            }
            foreach (var pair in before) Assert.AreSame(pair.Value, pair.Key.sharedMaterial, $"oyuncuda {pair.Key.name}");
        }

        // ---------------- HK3: kâğıt kenar ----------------

        [Test]
        public void RealPlayer_SilhouettePartsGetOutlineBit_FxDoesNot()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            _player = Object.Instantiate(prefab).GetComponent<New_Scripts.Player.PlayerController>();
            var animation = _player.GetComponentInChildren<New_Scripts.Player.Visual.PlayerAnimationController>(true);
            var body = animation.GetComponent<SpriteRenderer>();
            _ghost = GhostView.CreateFrom(body, animation.GetComponent<Animator>(), GhostEyeSourceFactory.From(_player),
                GhostEyeSourceFactory.ArmsFrom(_player), GhostEyeSourceFactory.DashFrom(_player));

            uint ghostBit = GhostVisualSettingsSO.Load().outlineRenderingLayer;
            uint playerBit = body.renderingLayerMask & ~1u;
            Assert.AreNotEqual(0u, playerBit, "oyuncu konturda");
            Assert.AreNotEqual(playerBit, ghostBit);

            int outlined = 0;
            foreach (var r in _ghost.GetComponentsInChildren<Renderer>(true))
            {
                Assert.AreNotEqual(0u, r.renderingLayerMask & ghostBit, r.name);
                Assert.AreEqual(0u, r.renderingLayerMask & playerBit, $"{r.name} oyuncu konturuna girmez");
                outlined++;
            }
            Assert.AreEqual(13, outlined, "gövde + 6 göz + 2 x (çizgi, kontur, el)");

            _ghost.SetVisible(true);
            Move(_ghost, new GhostPose { IsDashing = true, DashCount = 1, Speed = 33f }, new Vector2(33f, 0f), 8);
            var effects = InEffects<Renderer>();
            Assert.IsNotEmpty(effects);
            foreach (var r in effects)
                Assert.AreEqual(0u, r.renderingLayerMask & (ghostBit | playerBit), $"{r.name} kâğıt kenara girmez");
            Assert.IsTrue(New_Scripts.Player.Visual.GhostOutlineCasters.Any);
        }

        [Test]
        public void GhostRing_SortsAboveGhost_BelowRealPlayer_PlayerRingUnchanged()
        {
            const string rendererPath = "Assets/Settings/New Universal Render Pipeline Asset_Renderer.asset";
            UnityEditor.SerializedObject ghost = null, player = null;
            foreach (var asset in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(rendererPath))
            {
                if (asset == null) continue;
                if (asset.name == "GhostOutlineFeature") ghost = new UnityEditor.SerializedObject(asset);
                if (asset.name == "PlayerOutlineFeature") player = new UnityEditor.SerializedObject(asset);
            }
            Assert.IsNotNull(ghost, "GhostOutlineFeature");
            Assert.IsNotNull(player, "PlayerOutlineFeature");

            int order = ghost.FindProperty("settings.sortingOrder").intValue;
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            foreach (var r in prefab.GetComponentsInChildren<Renderer>(true))
            {
                if (r.sortingLayerName != "Player" || r is ParticleSystemRenderer || !r.gameObject.activeSelf) continue;
                Assert.Less(order, r.sortingOrder, $"halka oyuncunun {r.name} parçasının altında");
                Assert.Greater(order, r.sortingOrder - GhostView.SortingOrderOffset, $"halka hayaletin {r.name} parçasının üstünde");
            }

            Assert.AreEqual((int)GhostVisualSettingsSO.Load().outlineRenderingLayer,
                ghost.FindProperty("settings.renderingLayer.m_Bits").intValue);
            Assert.IsTrue(ghost.FindProperty("settings.onlyWithGhosts").boolValue);
            Assert.AreEqual(2, ghost.FindProperty("settings.paperWidth").intValue);
            Assert.AreEqual(0, ghost.FindProperty("settings.inkWidth").intValue);

            Assert.AreEqual(1, player.FindProperty("settings.paperWidth").intValue);
            Assert.AreEqual(1, player.FindProperty("settings.inkWidth").intValue);
            Assert.AreEqual(short.MaxValue, player.FindProperty("settings.sortingOrder").intValue);
            Assert.AreEqual(0f, player.FindProperty("settings.shadowColor").colorValue.a);
            Assert.IsFalse(player.FindProperty("settings.onlyWithGhosts").boolValue);
        }

        // ---------------- HG1: hayaletin kendi materyali ----------------

        [Test]
        public void BodyMaterial_IsOwnCopy_DashOfPlayerDoesNotLeak_GhostCrownFollowsGhostCharge()
        {
            var shader = Shader.Find("Sprites/Custom/PaletteSwap");
            Assert.IsNotNull(shader);
            var playerMaterial = new Material(shader);
            playerMaterial.SetFloat("_Blend", 1f); // oyuncunun dash hakkı bitti
            _body.sharedMaterial = playerMaterial;

            _ghost = GhostView.CreateFrom(_body, _animator);
            _ghost.SetVisible(true);

            Assert.AreNotSame(playerMaterial, _ghost.BodyMaterial);
            Assert.AreEqual(0f, _ghost.BodyMaterial.GetFloat("_Blend"));
            _ghost.Apply(new GhostPose { Position = Vector2.zero });
            _ghost.TickEffects(1f);
            Assert.AreEqual(0f, _ghost.BodyMaterial.GetFloat("_Blend"), "rakibin hakkı duruyor");

            _ghost.Apply(new GhostPose { Position = Vector2.zero, DashExhausted = true });
            _ghost.TickEffects(1f);
            Assert.AreEqual(1f, _ghost.BodyMaterial.GetFloat("_Blend"), "rakibin hakkı bitti: tacı gri");
            Assert.AreEqual(1f, playerMaterial.GetFloat("_Blend"));
            Object.DestroyImmediate(playerMaterial);
        }

        // ---------------- HG4: ters yerçekimi ----------------

        [Test]
        public void GravityFlipped_FirstPoseSnaps_LaterChangeFlipsOverTime_EyesHiddenDuringFlip()
        {
            _ghost = GhostView.CreateFrom(_body, _animator, FakeEyes(out _), null, null, GhostRole.Rival, null, 0.15f);
            _ghost.SetVisible(true);
            var eye = _ghost.transform.Find("Visual/Eyes/RightContainer/Eye").GetComponent<SpriteRenderer>();

            _ghost.Apply(new GhostPose { Position = Vector2.zero, GravityFlipped = true });
            Assert.AreEqual(180f, _ghost.VisualAngle, 1e-3f, "ilk pozda takla yok");
            Assert.AreEqual(180f, _ghost.transform.Find("Visual").localEulerAngles.z, 1e-3f);

            _ghost.Apply(new GhostPose { Position = new Vector2(0.1f, 0f), GravityFlipped = false });
            _ghost.TickEffects(0.05f);
            Assert.AreNotEqual(0f, _ghost.VisualAngle);
            Assert.AreNotEqual(180f, _ghost.VisualAngle);
            _ghost.Apply(new GhostPose { Position = new Vector2(0.1f, 0f), GravityFlipped = false });
            Assert.IsFalse(eye.enabled, "takla sırasında gözler gizli");

            _ghost.TickEffects(0.2f);
            Assert.AreEqual(0f, _ghost.VisualAngle, 1e-3f);
            Assert.IsTrue(eye.enabled);
        }

        [Test]
        public void BuildPose_FlippedGravity_UsesWorldFacingForVelocityAndWall()
        {
            var source = new GhostArmSource { Gravity = -30f, SwingGravity = 25f };
            // Ters yerçekiminde gönderenin flipX'i aynalı: FacingRight = false dünyada sağa bakmak demek.
            var pose = new GhostPose
            {
                Position = new Vector2(0f, 2f), FacingRight = false, GravityFlipped = true, Speed = 4f,
                VerticalVelocity = 1f, IsWallSliding = true
            };

            var arm = GhostArmPose.Build(pose, true, new Vector2(-0.3f, 0f), null, source);

            Assert.AreEqual(-1f, arm.GravitySign);
            Assert.AreEqual(new Vector2(4f, 1f), arm.Velocity);
            Assert.AreEqual(1, arm.WallDirection);
            Assert.AreEqual(new Vector2(-0.3f, 2f), arm.Shoulder);
            Assert.AreEqual(Vector2.zero, arm.AimDirection);
        }

        [Test]
        public void BuildPose_HoldFromSwingingAndAnchors()
        {
            var source = new GhostArmSource { Gravity = -30f, SwingGravity = 25f };
            var one = new GhostPose { IsSwinging = true, LeftAnchor = Vector2.one };
            var two = new GhostPose { IsSwinging = true, LeftAnchor = Vector2.one, RightAnchor = Vector2.up };
            var sling = new GhostPose { LeftAnchor = Vector2.one };

            Assert.AreEqual(New_Scripts.Player.Visual.ArmHold.Swing, GhostArmPose.Build(one, true, default, null, source).Hold);
            Assert.AreEqual(30f, GhostArmPose.Build(one, true, default, null, source).TensionGravity);
            Assert.AreEqual(New_Scripts.Player.Visual.ArmHold.Dual, GhostArmPose.Build(two, true, default, null, source).Hold);
            Assert.AreEqual(25f, GhostArmPose.Build(two, true, default, null, source).TensionGravity);
            Assert.AreEqual(New_Scripts.Player.Visual.ArmHold.Taut, GhostArmPose.Build(sling, true, default, null, source).Hold);
            Assert.IsNull(GhostArmPose.Build(sling, false, default, null, source).Anchor);
        }

        // ---------------- HG5: göz kırpma, toz, balonda yatış ----------------

        [Test]
        public void Blink_FrameOrder_ForwardHoldBack()
        {
            int[] expected = { 0, 1, 2, 2, 1, 0, -1 };
            for (int k = 0; k < expected.Length; k++)
                Assert.AreEqual(expected[k], GhostBlink.FrameAt(k * 0.05f + 0.01f, 0.05f, 3, true), $"adım {k}");
            Assert.AreEqual(-1, GhostBlink.FrameAt(4 * 0.05f + 0.01f, 0.05f, 3, false), "ping-pong değilse kapalı karede biter");
            Assert.AreEqual(-1, GhostBlink.FrameAt(0f, 0.05f, 0, true));
        }

        [Test]
        public void Eyes_StartWithBlinkOff_AndNormalPupil_ThenBlink()
        {
            var source = FakeEyes(out _);
            var normal = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
            var closed = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 2, 2), Vector2.one * 0.5f);
            source.NormalPupil = normal;
            source.BlinkFrames = new System.Collections.Generic.List<Sprite> { closed };
            source.MinBlinkDelay = source.MaxBlinkDelay = 1f;
            source.Eyes[0].Blink.sprite = closed; // oyuncu kopyalandığı an kırpıyordu
            source.Eyes[0].Blink.enabled = true;

            _ghost = GhostView.CreateFrom(_body, _animator, source);
            _ghost.SetVisible(true);
            _ghost.Apply(new GhostPose { Position = Vector2.zero, FacingRight = true });
            var blink = _ghost.transform.Find("Visual/Eyes/LeftEyesContainer/EyeFg").GetComponent<SpriteRenderer>();
            var pupil = _ghost.transform.Find("Visual/Eyes/LeftEyesContainer/Eye").GetComponent<SpriteRenderer>();

            Assert.IsFalse(blink.enabled, "kırpma katmanı takılı kalmaz");
            Assert.IsNull(blink.sprite);
            Assert.AreEqual(normal, pupil.sprite, "kalp/anahtar değil normal bebek");

            _ghost.TickEyes(1.01f);
            Assert.IsTrue(blink.enabled, "aralık dolunca kırpar");
            Assert.AreEqual(closed, blink.sprite);
            for (int i = 0; i < 10; i++) _ghost.TickEyes(0.05f);
            Assert.IsFalse(blink.enabled, "kırpma biter");
        }

        // ---------------- Efektler (HZ3): oyuncunun iz ve tozlarının gölgesi ----------------

        private const string EffectsRoot = "[MP Ghost Effects]";
        private const string EffectsPath = "Assets/Scripts/New-Scripts/Player/SO/PlayerEffectSettings.asset";
        private const string StatsPath = "Assets/Scripts/New-Scripts/Player/SO/PlayerStats.asset";
        private const float Frame = 1f / 60f;

        private GhostView GhostWithFx()
        {
            var source = new GhostEffectSource
            {
                Effects = UnityEditor.AssetDatabase.LoadAssetAtPath<New_Scripts.Player.Visual.PlayerEffectSettingsSO>(EffectsPath),
                Stats = UnityEditor.AssetDatabase.LoadAssetAtPath<New_Scripts.Player.PlayerStatsSO>(StatsPath),
                BoxCenterY = 0.9f,
                BoxHalfWidth = 0.4f,
                BoxHeight = 1.8f
            };
            var ghost = GhostView.CreateFrom(_body, _animator, null, null, source);
            ghost.SetVisible(true);
            return ghost;
        }

        /// <summary>Pozu bulunduğu yerden <paramref name="velocity"/> ile yürütür.</summary>
        private static void Move(GhostView ghost, GhostPose pose, Vector2 velocity, int frames)
        {
            Vector2 position = ghost.transform.position;
            for (int i = 0; i < frames; i++)
            {
                position += velocity * Frame;
                pose.Position = position;
                ghost.Apply(pose);
                ghost.TickEffects(Frame);
            }
        }

        private static System.Collections.Generic.List<T> InEffects<T>() where T : Component
        {
            var root = GameObject.Find(EffectsRoot);
            Assert.IsNotNull(root, EffectsRoot);
            return new System.Collections.Generic.List<T>(root.GetComponentsInChildren<T>(true));
        }

        private static bool AnyTrailDrawn() => InEffects<MeshRenderer>().Exists(r => r.enabled);

        [Test]
        public void Dust_PuffsInTheWorld_WhileRunning_NotInAirOrHidden()
        {
            _ghost = GhostWithFx();
            var running = new GhostPose { IsGrounded = true, Speed = 12f };

            Move(_ghost, running, new Vector2(12f, 0f), 5);
            var puffs = InEffects<ParticleSystem>();
            Assert.AreEqual(1, puffs.Count, "yerde koşarken toz");
            Vector3 first = puffs[0].transform.position;

            Move(_ghost, running, new Vector2(12f, 0f), 40);
            puffs = InEffects<ParticleSystem>();
            Assert.GreaterOrEqual(puffs.Count, 2, "aralıkla yeni toz");
            Assert.AreEqual(first, puffs[0].transform.position, "eski toz çıktığı yerde kalır");
            Assert.IsEmpty(_ghost.GetComponentsInChildren<ParticleSystem>(true), "toz hayalete bağlı değil");

            var air = new GhostPose { Speed = 12f };
            Move(_ghost, air, new Vector2(12f, 0f), 1); // ayrılma (yükselmiyor: zıplama tozu yok)
            int before = InEffects<ParticleSystem>().Count;
            Move(_ghost, air, new Vector2(12f, 0f), 60);
            Assert.AreEqual(before, InEffects<ParticleSystem>().Count, "havada koşu tozu yok");

            _ghost.SetVisible(false);
            Move(_ghost, running, new Vector2(12f, 0f), 60);
            Assert.AreEqual(before, InEffects<ParticleSystem>().Count, "görünmezken toz yok");
        }

        [Test]
        public void Dash_DrawsFlatTrailAndOneBurst_NoBodyCopies()
        {
            _ghost = GhostWithFx();
            var dash = new GhostPose { IsDashing = true, DashCount = 1, Speed = 33f };

            Move(_ghost, new GhostPose(), Vector2.zero, 1); // dash'ten önce: başlangıç görülsün
            Move(_ghost, dash, new Vector2(33f, 0f), 9);
            Assert.AreEqual(GhostTrail.Dash, _ghost.ActiveTrail);
            Assert.IsTrue(AnyTrailDrawn(), "dash izi");
            var bursts = InEffects<ParticleSystem>();
            Assert.AreEqual(1, bursts.Count, "tek patlama");
            StringAssert.StartsWith("FX_Studyo_dashp", bursts[0].name);
            Assert.IsEmpty(InEffects<SpriteRenderer>(), "gövde kopyası yok");

            Move(_ghost, new GhostPose(), Vector2.zero, 60);
            Assert.IsFalse(AnyTrailDrawn(), "ömrü dolan iz silinir");

            _ghost.SetVisible(false);
            dash.DashCount = 2;
            Move(_ghost, dash, new Vector2(33f, 0f), 9);
            Assert.IsFalse(AnyTrailDrawn(), "görünmezken iz yok");
        }

        [Test]
        public void Trail_DrawsWhileSwinging_ClearsOnTeleport()
        {
            _ghost = GhostWithFx();
            var swing = new GhostPose { IsSwinging = true, Speed = 15f };

            Move(_ghost, swing, new Vector2(15f, 0f), 10);
            Assert.AreEqual(GhostTrail.Swing, _ghost.ActiveTrail);
            Assert.IsTrue(AnyTrailDrawn());

            Move(_ghost, new GhostPose(), Vector2.zero, 1);
            Assert.AreEqual(GhostTrail.None, _ghost.ActiveTrail, "bırakınca biter");

            Move(_ghost, swing, new Vector2(15f, 0f), 10);
            swing.Position = new Vector2(100f, 0f);
            _ghost.Apply(swing);
            Assert.IsFalse(AnyTrailDrawn(), "ışınlanmada iz hemen silinir");
        }

        [Test]
        public void Bubble_LeansTowardFlight_AndStandsUpWhenItEnds()
        {
            _ghost = GhostView.CreateFrom(_body, _animator);
            _ghost.SetVisible(true);
            var settings = New_Scripts.Multiplayer.Penalty.PenaltyBubbleSettingsSO.Load();

            for (int i = 0; i < 60; i++)
            {
                _ghost.Apply(new GhostPose { Position = new Vector2(i * 0.1f, 0f), InBubble = true });
                _ghost.TickEffects(1f / 60f);
            }
            Assert.AreEqual(-settings.poseAngleDegrees, _ghost.LeanAngle, 0.5f, "sağa uçarken saat yönünde yatar");
            Assert.AreEqual(-settings.poseAngleDegrees, Mathf.DeltaAngle(0f, _ghost.transform.eulerAngles.z), 0.5f);

            _ghost.Apply(new GhostPose { Position = new Vector2(6f, 0f), InBubble = false });
            _ghost.TickEffects(1f / 60f);
            Assert.AreEqual(0f, _ghost.LeanAngle);
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, _ghost.transform.eulerAngles.z), 1e-3f);
        }

        [Test]
        public void Apply_InBubble_ShowsABubbleAroundTheGhost_AndPopsItAfterwards()
        {
            _ghost = GhostView.CreateFrom(_body, _animator);
            _ghost.SetVisible(true);
            Assert.IsFalse(_ghost.HasBubble);

            _ghost.Apply(new GhostPose { Position = new Vector2(2f, 3f), InBubble = true });
            Assert.IsTrue(_ghost.HasBubble);

            _ghost.Apply(new GhostPose { Position = new Vector2(2f, 3f), InBubble = false });
            Assert.IsFalse(_ghost.HasBubble, "balon patlamaya başladıysa artık görünür sayılmaz");
        }

        [Test]
        public void Apply_InBubble_ButGhostNotVisible_ShowsNoBubble()
        {
            // Rakip başka bir odadaysa hayalet gizli; balonu da görünmez.
            _ghost = GhostView.CreateFrom(_body, _animator);
            _ghost.SetVisible(false);

            _ghost.Apply(new GhostPose { Position = Vector2.zero, InBubble = true });

            Assert.IsFalse(_ghost.HasBubble);
        }

        [Test]
        public void SetVisible_False_WhileInBubble_RemovesTheBubble()
        {
            _ghost = GhostView.CreateFrom(_body, _animator);
            _ghost.SetVisible(true);
            _ghost.Apply(new GhostPose { Position = Vector2.zero, InBubble = true });
            Assert.IsTrue(_ghost.HasBubble);

            _ghost.SetVisible(false);

            Assert.IsFalse(_ghost.HasBubble);
        }

        [Test]
        public void SetVisible_False_HidesRenderers()
        {
            _ghost = GhostView.CreateFrom(_body, _animator);
            _ghost.SetVisible(true);
            _ghost.Apply(new GhostPose { Position = Vector2.zero, LeftAnchor = Vector2.one });

            _ghost.SetVisible(false);

            Assert.IsFalse(_ghost.GetComponentInChildren<SpriteRenderer>().enabled);
            foreach (var rope in _ghost.GetComponentsInChildren<LineRenderer>(true)) Assert.IsFalse(rope.enabled);
        }

        // KH8: oyuncuda gövde ayak pivotlu Squash altında; hayalet aynı yerde çizer ve aynı ölçeği uygular.
        [Test]
        public void Squash_BodyStaysWhereThePlayersIs_AndTakesThePoseScale()
        {
            var squash = new GameObject("Squash");
            squash.transform.SetParent(_source.transform, false);
            squash.transform.localPosition = new Vector3(0f, -0.5f, 0f);
            squash.AddComponent<New_Scripts.Player.Visual.PlayerSquash>();
            _body.transform.SetParent(squash.transform, false);
            _body.transform.localPosition = new Vector3(0f, 0.75f, 0f);

            _ghost = GhostView.CreateFrom(_body, _animator);
            _ghost.SetVisible(true);
            _ghost.Apply(new GhostPose { Position = new Vector2(3f, 4f) });
            var body = _ghost.GetComponentInChildren<SpriteRenderer>().transform;
            Assert.AreEqual(4.25f, body.position.y, 1e-4f, "ölçek 1'ken oyuncudaki yükseklik");

            _ghost.Apply(new GhostPose { Position = new Vector2(3f, 4f), BodyScale = new Vector2(1.4f, 0.6f) });
            Assert.AreEqual(1.4f, body.lossyScale.x, 1e-4f);
            Assert.AreEqual(0.6f, body.lossyScale.y, 1e-4f);
            Assert.AreEqual(3.5f + 0.75f * 0.6f, body.position.y, 1e-4f, "pivot ayakta");
        }
    }
}
