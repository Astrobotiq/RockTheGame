using New_Scripts.Clockwork;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class ClockAcidMathTests
    {
        [TestCase(5f, 0f, 20f, 10f, 2.5f)]   // 5 birim yukarıda, 20 birimi 10 sn'de iner → 2.5 sn
        [TestCase(-1f, 0f, 20f, 10f, 0f)]    // zaten asitte
        [TestCase(25f, 0f, 20f, 10f, -1f)]   // asite hiç varmaz
        public void ContactTimeIsWhenTheBottomReachesTheSurface(float startBottom, float surface, float drop, float duration, float expected)
        {
            Assert.AreEqual(expected, ClockAcidMath.ContactTime(startBottom, surface, drop, duration), 1e-4f);
        }

        [TestCase(20f, -3.1f, 0.5f, 10f, 10f)]    // menzil üstü: menzile kırpılır
        [TestCase(-3f, -3.1f, 0.5f, 10f, 0f)]     // asidin içi/yanı: negatif 0 olur
        [TestCase(0.7f, -3.1f, 0.5f, 10f, 3.3f)]  // normal aralık (oda 27, GrandfatherA'ya yakın)
        public void SafeGrabRadiusIsTheDropToTheDeathTopMinusTheBodyClampedToRange(float nodeY, float deathTop, float half, float range, float expected)
        {
            Assert.AreEqual(expected, ClockAcidMath.SafeGrabRadius(nodeY, deathTop, half, range), 1e-4f);
        }

        [TestCase(1f, 0f)]
        [TestCase(-1f, 0.25f)]
        [TestCase(-4f, 1f)]
        [TestCase(-9f, 1f)]
        public void SubmergedFractionGrowsAsTheClockSinks(float bottom, float expected)
        {
            Assert.AreEqual(expected, ClockAcidMath.SubmergedFraction(bottom, bottom + 4f, -0f), 1e-4f);
        }

        [Test]
        public void BounceIsZeroBeforeContactAndSettlesBackToZero()
        {
            Assert.AreEqual(0f, ClockAcidMath.SinkBounce(0f, 4f, 0.06f, 0.15f, 0.1f, 22f, 6f));
            Assert.AreEqual(0f, ClockAcidMath.SinkBounce(-1f, 4f, 0.06f, 0.15f, 0.1f, 22f, 6f));
            Assert.AreEqual(0f, ClockAcidMath.SinkBounce(3f, 4f, 0.06f, 0.15f, 0.1f, 22f, 6f), 1e-3f);
        }

        [Test]
        public void BounceDelayPeaksAtLagTimeAndScalesWithSpeed()
        {
            float fast = ClockAcidMath.SinkBounce(0.15f, 4f, 0.06f, 0.15f, 0f, 22f, 6f);
            float slow = ClockAcidMath.SinkBounce(0.15f, 1f, 0.06f, 0.15f, 0f, 22f, 6f);
            Assert.AreEqual(0.24f, fast, 1e-4f);
            Assert.AreEqual(fast / 4f, slow, 1e-4f);
            Assert.Less(ClockAcidMath.SinkBounce(0.3f, 4f, 0.06f, 0.15f, 0f, 22f, 6f), fast);
        }

        [TestCase(0f, 0f)]
        [TestCase(0.35f, 4f)]
        [TestCase(0.7f, 0f)]
        [TestCase(1f, 0f)]
        public void DomeRisesAndFalls(float age, float expected)
        {
            Assert.AreEqual(expected, ClockAcidMath.DomeHeight(age, 0.7f, 4f), 1e-3f);
        }

        [Test]
        public void RowExtentFollowsTheShapeOutline()
        {
            // Tabanı 4, tepesi 0 genişliğinde üçgen: (−2,0) (2,0) (0,4)
            var vertices = new[] { new Vector2(-2f, 0f), new Vector2(2f, 0f), new Vector2(0f, 4f) };
            var triangles = new ushort[] { 0, 1, 2 };

            Assert.IsTrue(ClockAcidMath.RowExtent(vertices, triangles, 2f, out float min, out float max));
            Assert.AreEqual(-1f, min, 1e-4f);
            Assert.AreEqual(1f, max, 1e-4f);
            Assert.IsFalse(ClockAcidMath.RowExtent(vertices, triangles, 5f, out _, out _));
        }
    }
}
