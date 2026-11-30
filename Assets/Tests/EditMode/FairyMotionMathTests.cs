using New_Scripts.Collectible;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class FairyMotionMathTests
    {
        private static void AssertV(Vector2 expected, Vector2 actual)
        {
            Assert.That(actual.x, Is.EqualTo(expected.x).Within(1e-3f), $"x; beklenen {expected}, gelen {actual}");
            Assert.That(actual.y, Is.EqualTo(expected.y).Within(1e-3f), $"y; beklenen {expected}, gelen {actual}");
        }

        [Test]
        public void OrbitPositionStartsAtRadiusOnRight() =>
            AssertV(new Vector2(11.2f, 5f), FairyMotionMath.OrbitPosition(new Vector2(10, 5), 1.2f, 120f, 0f));

        [Test]
        public void OrbitPositionQuarterTurn() => // 90° = 0.75 sn @120°/sn
            AssertV(new Vector2(10f, 6.2f), FairyMotionMath.OrbitPosition(new Vector2(10, 5), 1.2f, 120f, 0.75f));

        [Test]
        public void FlyArcEndpoints()
        {
            AssertV(Vector2.zero, FairyMotionMath.FlyArc(Vector2.zero, new Vector2(4, 0), 1.5f, 0f));
            AssertV(new Vector2(4, 0), FairyMotionMath.FlyArc(Vector2.zero, new Vector2(4, 0), 1.5f, 1f));
        }

        [Test]
        public void FlyArcBulgesPerpendicular() =>
            Assert.Greater(Mathf.Abs(FairyMotionMath.FlyArc(Vector2.zero, new Vector2(4, 0), 1.5f, 0.5f).y), 0.5f);

        [Test]
        public void RespawnWaitNeverBeforeArrival()
        {
            Assert.AreEqual(3f, FairyMotionMath.RespawnWait(3f, 0.6f));
            Assert.AreEqual(4f, FairyMotionMath.RespawnWait(3f, 4f));
        }

        [Test]
        public void HoverStaysWithinAmplitude()
        {
            for (float t = 0; t < 3; t += 0.05f)
                Assert.LessOrEqual(Vector2.Distance(Vector2.zero, FairyMotionMath.HoverPosition(Vector2.zero, 0.15f, 1.5f, t)), 0.15f + 1e-4f);
        }
    }
}
