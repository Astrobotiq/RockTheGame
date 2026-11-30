using New_Scripts.Collectible;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests.EditMode
{
    public class FairyJuiceMathTests
    {
        [Test]
        public void PopScaleStartsAtZeroOvershootsAndEndsAtOne()
        {
            Assert.AreEqual(0f, FairyJuiceMath.PopScale(0f), 1e-4f);
            Assert.AreEqual(1.2f, FairyJuiceMath.PopScale(0.65f), 1e-4f);
            Assert.AreEqual(1f, FairyJuiceMath.PopScale(1f), 1e-4f);
            Assert.AreEqual(1f, FairyJuiceMath.PopScale(5f), 1e-4f);
        }

        [Test]
        public void ConeDirectionStaysInsideHalfAngle()
        {
            Vector2 axis = new Vector2(1f, 1f);
            for (int i = 0; i <= 10; i++)
            {
                Vector2 d = FairyJuiceMath.ConeDirection(axis, 30f, i / 10f);
                Assert.AreEqual(1f, d.magnitude, 1e-4f);
                Assert.LessOrEqual(Vector2.Angle(axis, d), 30.01f);
            }
        }

        [Test]
        public void SpringSettlesOnTarget()
        {
            Vector2 value = Vector2.zero, velocity = Vector2.zero, target = new Vector2(0.1f, -0.05f);
            for (int i = 0; i < 120; i++) FairyJuiceMath.Spring(ref value, ref velocity, target, 90f, 11f, 1f / 60f);
            Assert.Less(Vector2.Distance(value, target), 1e-3f);
        }
    }
}
