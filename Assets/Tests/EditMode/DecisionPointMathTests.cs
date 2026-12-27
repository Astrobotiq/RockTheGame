using New_Scripts.Editor;
using New_Scripts.Player;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class DecisionPointMathTests
    {
        private CameraFeelSO _feel;

        [SetUp]
        public void SetUp() => _feel = ScriptableObject.CreateInstance<CameraFeelSO>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_feel);

        private (Vector2 center, float ortho) Frame(Vector2 player, Vector2? node = null, Rect? room = null,
            CameraOverrideSettings settings = null) =>
            DecisionPointMath.Frame(_feel, player, node, 8f, 12f, room, settings, null);

        [Test]
        public void StandingPlayer_IsCentered()
        {
            (Vector2 center, float ortho) = Frame(new Vector2(3f, 4f));
            Assert.That(Vector2.Distance(center, new Vector2(3f, 4f)), Is.LessThan(0.01f));
            Assert.That(ortho, Is.EqualTo(12f));
        }

        [Test]
        public void Room_ClampsPerAxis()
        {
            // Görüş 42,7 × 24: x kenara kenetlenir, 20 birim yüksek odada y ortalanır.
            (Vector2 center, float _) = Frame(new Vector2(2f, 4f), room: new Rect(0f, 0f, 100f, 20f));
            Assert.That(center.x, Is.EqualTo(12f * DecisionPointMath.Aspect).Within(0.01f));
            Assert.That(center.y, Is.EqualTo(10f).Within(0.01f));
        }

        [Test]
        public void Node_UsesRigNodeFrame()
        {
            var node = new Vector2(0f, 10f);
            Vector2 player = DecisionPointMath.HangingPosition(node, 8f);
            (Vector2 center, float _) = Frame(player, node);

            // lerp(node.y − ip × 0,55, oyuncu.y, 0,25)
            Assert.That(center.y, Is.EqualTo(Mathf.Lerp(10f - 8f * 0.55f, 2f, 0.25f)).Within(0.01f));
        }

        [Test]
        public void FrameArea_UsesZoneFrame()
        {
            var settings = new CameraOverrideSettings
            {
                focusType = CameraFocusType.FrameArea, frame = new Rect(10f, 20f, 32f, 18f), framePadding = 1f
            };
            (Vector2 center, float ortho) = Frame(Vector2.zero, room: new Rect(-5f, -5f, 10f, 10f), settings: settings);

            Assert.That(center, Is.EqualTo(new Vector2(26f, 29f)));
            Assert.That(ortho, Is.EqualTo(10f).Within(1e-4f));
        }

        [Test]
        public void StaticFocusAndZoom_AreApplied()
        {
            var settings = new CameraOverrideSettings
            {
                focusType = CameraFocusType.StaticPosition, staticFocusPosition = new Vector2(30f, 5f),
                overrideZoom = true, cameraSize = 9f
            };
            (Vector2 center, float ortho) = Frame(Vector2.zero, settings: settings);

            Assert.That(Vector2.Distance(center, new Vector2(30f, 5f)), Is.LessThan(0.01f));
            Assert.That(ortho, Is.EqualTo(9f));
        }

        [Test]
        public void ViewRect_Is16By9AroundCenter()
        {
            Rect view = DecisionPointMath.ViewRect(new Vector2(1f, 2f), 9f, DecisionPointMath.Aspect);
            Assert.That(view.width, Is.EqualTo(32f).Within(1e-4f));
            Assert.That(view.height, Is.EqualTo(18f).Within(1e-4f));
            Assert.That(view.center, Is.EqualTo(new Vector2(1f, 2f)));
        }
    }
}
