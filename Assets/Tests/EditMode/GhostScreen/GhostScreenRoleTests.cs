using System.Collections.Generic;
using NUnit.Framework;
using New_Scripts.Multiplayer.Ghost;
using New_Scripts.Player;
using New_Scripts.Player.Visual;
using UnityEditor;
using UnityEngine;

namespace RockTheGame.Tests.GhostScreens
{
    /// <summary>
    /// Ekran rolündeki hayalet tel kafestir, yalnız ekranın rendering layer'ında ve panonun önünde durur
    /// (docs/hayalet-ekran-plani.md, HE3). Diğer iki rol değişmez.
    /// </summary>
    public class GhostScreenRoleTests
    {
        private const string PlayerPrefabPath = "Assets/Prefab/New/Player/Player.prefab";
        private const uint OutlineBit = 4;
        private const uint ScreenBit = 8;

        private PlayerController _player;
        private SpriteRenderer _body;
        private GhostView _ghost;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            _player = Object.Instantiate(prefab).GetComponent<PlayerController>();
            _body = _player.GetComponentInChildren<PlayerAnimationController>(true).GetComponent<SpriteRenderer>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_ghost != null) Object.DestroyImmediate(_ghost.gameObject);
            for (var go = GameObject.Find("[MP Ghost Afterimages]"); go != null; go = GameObject.Find("[MP Ghost Afterimages]"))
                Object.DestroyImmediate(go);
            Object.DestroyImmediate(_player.gameObject);
        }

        private Renderer[] Create(GhostRole role)
        {
            _ghost = GhostView.CreateFrom(_body, _body.GetComponent<Animator>(), GhostEyeSourceFactory.From(_player),
                GhostEyeSourceFactory.ArmsFrom(_player), GhostEyeSourceFactory.DashFrom(_player), role, withMarker: true);
            _ghost.SetVisible(true);
            _ghost.Apply(new GhostPose { Position = Vector2.zero, FacingRight = true, IsDashing = true });
            _ghost.TickEffects(1f / 60f);
            return _ghost.GetComponentsInChildren<Renderer>(true);
        }

        [Test]
        public void Screen_OnlyBodyEyesAndArms_OnScreenLayer_AbovePanel_NotOutlined()
        {
            bool castersBefore = GhostOutlineCasters.Any;

            var renderers = Create(GhostRole.Screen);

            Assert.AreEqual(13, renderers.Length, "gövde + 6 göz + 2 x (çizgi, kontur, el): iz, toz ve işaret yok");
            Assert.IsNull(GameObject.Find("[MP Ghost Afterimages]"), "dash kopyası kurulmaz");
            Assert.IsNull(_ghost.Marker);
            Assert.AreEqual(castersBefore, GhostOutlineCasters.Any, "kâğıt kenar geçişine kaydolmaz");
            foreach (var r in renderers)
            {
                Assert.AreNotEqual(0u, r.renderingLayerMask & ScreenBit, r.name);
                Assert.AreEqual(0u, r.renderingLayerMask & OutlineBit, r.name);
                Assert.AreEqual("Background", r.sortingLayerName, r.name);
                Assert.GreaterOrEqual(r.sortingOrder, 200, r.name);
                Assert.Less(r.sortingOrder, 900, $"{r.name} tuşların altında");
            }
        }

        [Test]
        public void Screen_EveryRendererUsesWireShader_EyesInverted()
        {
            var settings = GhostVisualSettingsSO.Load();
            Assert.IsNotNull(settings.wireShader, "asset'te wireShader boş");

            foreach (var r in Create(GhostRole.Screen))
            {
                Assert.AreEqual(settings.wireShader, r.sharedMaterial.shader, r.name);
                if (r.name == "EyeBg") Assert.AreEqual(settings.wire, r.sharedMaterial.GetColor("_WireColor"), r.name);
                if (r.name == "Eye") Assert.AreEqual(settings.wireFill, r.sharedMaterial.GetColor("_WireColor"), r.name);
                if (r is LineRenderer line) Assert.AreEqual(LineTextureMode.Tile, line.textureMode, "enine teller dünya boyunda");
            }
            CollectionAssert.Contains(new List<Material>(_ghost.Materials), _ghost.BodyMaterial);
        }

        [TestCase(GhostRole.Rival)]
        [TestCase(GhostRole.Recording)]
        public void OtherRoles_KeepInkMaterialLayerAndOrder(GhostRole role)
        {
            var settings = GhostVisualSettingsSO.Load();

            var renderers = Create(role);

            var sourceOrders = new Dictionary<string, int>();
            foreach (var r in _player.GetComponentsInChildren<Renderer>(true)) sourceOrders[r.name] = r.sortingOrder;
            foreach (var r in renderers)
            {
                if (r.name == "Trail" || r is ParticleSystemRenderer || r.name.StartsWith("Marker")) continue;
                Assert.AreEqual(settings.inkShader, r.sharedMaterial.shader, r.name);
                Assert.AreEqual("Player", r.sortingLayerName, r.name);
                Assert.AreEqual(OutlineBit, r.renderingLayerMask & (OutlineBit | ScreenBit), r.name);
                string source = r.name == "Body" ? _body.name : r.name;
                // Uçan eller: boştaki el gövde arkasında, kaynak sıranın 2 altında (docs/ucan-eller-plani.md).
                int behind = r.name == "Hand" ? 2 : 0;
                Assert.AreEqual(sourceOrders[source] - GhostView.SortingOrderOffset - behind, r.sortingOrder, r.name);
                if (r is LineRenderer line) Assert.AreEqual(LineTextureMode.Stretch, line.textureMode, r.name);
            }
        }
    }
}
