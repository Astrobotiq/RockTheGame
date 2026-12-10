using New_Scripts.Player.States;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests.EditMode
{
    /// <summary>Hyper'ın saf yön ve hız hesabı (docs/superpowers/specs/2026-12-01-hyper-dash-design.md).</summary>
    public class HyperDashMathTests
    {
        [TestCase(0.7071f, -0.7071f, 1, true)]    // 45° sağ-aşağı
        [TestCase(-0.7071f, -0.7071f, 1, true)]   // 45° sol-aşağı
        [TestCase(0.9397f, -0.3420f, 1, true)]    // 20°
        [TestCase(0.9659f, -0.2588f, 1, false)]   // 15°: aşağı bileşen < 0.3
        [TestCase(0.3420f, -0.9397f, 1, true)]    // 70°
        [TestCase(0.2588f, -0.9659f, 1, false)]   // 75°: yatay bileşen < 0.3
        [TestCase(1f, 0f, 1, false)]              // yatay
        [TestCase(0f, -1f, 1, false)]             // düz aşağı
        [TestCase(0.7071f, 0.7071f, 1, false)]    // çapraz yukarı
        [TestCase(0.7071f, 0.7071f, -1, true)]    // ters yerçekiminde çapraz yukarı = "aşağı"
        [TestCase(0.7071f, -0.7071f, -1, false)]
        public void IsHyperDirection_DiagonalTowardGravityOnly(float x, float y, int g, bool expected) =>
            Assert.AreEqual(expected, DashState.IsHyperDirection(new Vector2(x, y), g, 0.3f));

        [Test]
        public void HyperVelocity_IgnoresStickAngle_UsesSignOnly()
        {
            Assert.AreEqual(new Vector2(30f, 8f), DashState.HyperVelocity(0.34f, 30f, 16f, 0.5f, 1));
            Assert.AreEqual(new Vector2(30f, 8f), DashState.HyperVelocity(0.94f, 30f, 16f, 0.5f, 1));
            Assert.AreEqual(new Vector2(-30f, 8f), DashState.HyperVelocity(-0.7f, 30f, 16f, 0.5f, 1));
        }

        [TestCase(1f, 0f, true)]
        [TestCase(-1f, 0f, true)]
        [TestCase(0.7071f, -0.7071f, false)]
        [TestCase(0f, 1f, false)]
        public void HY9_IsSuperDirection_HorizontalOnly(float x, float y, bool expected) =>
            Assert.AreEqual(expected, DashState.IsSuperDirection(new Vector2(x, y)));

        [TestCase(0f, 1f, 1, true)]
        [TestCase(0f, -1f, -1, true)]     // ters yerçekiminde ekranda aşağı = yukarı
        [TestCase(0f, -1f, 1, false)]
        [TestCase(0.7071f, 0.7071f, 1, false)]
        public void HY10_IsWallbounceDirection_StraightUpAgainstGravity(float x, float y, int g, bool expected) =>
            Assert.AreEqual(expected, DashState.IsWallbounceDirection(new Vector2(x, y), g));

        [Test]
        public void HY10_WallbounceVelocity_AwayFromWall_AgainstGravity()
        {
            Assert.AreEqual(new Vector2(-24f, 22f), DashState.WallbounceVelocity(1, 24f, 22f, 1));
            Assert.AreEqual(new Vector2(24f, -22f), DashState.WallbounceVelocity(-1, 24f, 22f, -1));
        }

        [Test]
        public void HyperVelocity_FlippedGravity_MirrorsY() =>
            Assert.AreEqual(new Vector2(30f, -8f), DashState.HyperVelocity(0.7f, 30f, 16f, 0.5f, -1));
    }
}
