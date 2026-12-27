using New_Scripts.Player;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests.EditMode
{
    /// <summary>Sapanın saf kuralı (bozulmamali-davranislar.md L6, L7; kanca v3).</summary>
    public class SlingMathTests
    {
        [Test]
        public void L6_DirectionIsTowardNodeCenter_Unsnapped()
        {
            Vector2 toNode = new Vector2(3f, 1f);
            Vector2 dir = SlingMath.Direction(toNode);
            Assert.AreEqual(toNode.normalized.x, dir.x, 1e-5f);
            Assert.AreEqual(toNode.normalized.y, dir.y, 1e-5f);
            Assert.AreEqual(Vector2.up, SlingMath.Direction(Vector2.zero), "node tam üstteyse yukarı");
        }

        [Test]
        public void L7_EndVelocity_UpIsScaled_SideAndDownAreNot()
        {
            Assert.AreEqual(new Vector2(35f, 0f), SlingMath.EndVelocity(Vector2.right, 35f, 0.75f, 1));
            Assert.AreEqual(new Vector2(0f, 35f * 0.75f), SlingMath.EndVelocity(Vector2.up, 35f, 0.75f, 1));
            Assert.AreEqual(new Vector2(0f, -35f), SlingMath.EndVelocity(Vector2.down, 35f, 0.75f, 1));
            // Ters yerçekiminde "yukarı" ekranda aşağı.
            Assert.AreEqual(new Vector2(0f, -35f * 0.75f), SlingMath.EndVelocity(Vector2.down, 35f, 0.75f, -1));
        }

        [Test]
        public void L7_Distance_IsSpeedTimesDuration()
        {
            Assert.AreEqual(16.5f, SlingMath.Distance(55f, 0.3f), 1e-4f);
        }

        [Test]
        public void L7_Blocked_WhenProgressDropsBelowHalf()
        {
            Assert.IsFalse(SlingMath.IsBlocked(Vector2.right, 55f, new Vector2(55f, 0f)));
            Assert.IsTrue(SlingMath.IsBlocked(Vector2.right, 55f, new Vector2(10f, 0f)));
            Assert.IsTrue(SlingMath.IsBlocked(Vector2.right, 55f, Vector2.zero));
        }

        [Test]
        public void LandingPoint_NoObstacle_FullDistance()
        {
            Vector2 p = SlingMath.LandingPoint(new Vector2(1f, 2f), Vector2.right, 70f, 0.3f, float.PositiveInfinity);
            Assert.That(p.x, Is.EqualTo(22f).Within(1e-4f));
            Assert.That(p.y, Is.EqualTo(2f).Within(1e-4f));
        }

        [Test]
        public void LandingPoint_Obstacle_StopsAtHit()
        {
            Vector2 p = SlingMath.LandingPoint(Vector2.zero, Vector2.up, 70f, 0.3f, 5f);
            Assert.That(p.y, Is.EqualTo(5f).Within(1e-4f));
        }
    }
}
