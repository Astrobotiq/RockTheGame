using New_Scripts.Player;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests.EditMode
{
    /// <summary>Sallanma vitesi çekirdeği (docs/sallanma-vitesi-plani.md SV1).</summary>
    public class SwingGearTests
    {
        [SetUp]
        public void SetUp() => SwingGear.Configure(new[] { 0.25f, 0.5f, 0.75f, 1f }, 4);

        [TearDown]
        public void TearDown() => SwingGear.Reset();

        [Test]
        public void Default_IsGear4_ScaleOne()
        {
            Assert.AreEqual(4, SwingGear.Level);
            Assert.AreEqual(1f, SwingGear.Scale);
        }

        [TestCase(1, 0.25f)]
        [TestCase(2, 0.5f)]
        [TestCase(3, 0.75f)]
        [TestCase(4, 1f)]
        public void Scales_MatchTable(int level, float k) => Assert.AreEqual(k, SwingGear.ScaleOf(level), 1e-6f);

        [Test]
        public void Shift_StopsAtBounds_AndRaisesChangedOnlyOnChange()
        {
            int raised = 0;
            System.Action<int> h = _ => raised++;
            SwingGear.Changed += h;
            try
            {
                Assert.IsFalse(SwingGear.Shift(+1));
                Assert.AreEqual(4, SwingGear.Level);
                Assert.AreEqual(0, raised);

                for (int i = 0; i < 5; i++) SwingGear.Shift(-1);
                Assert.AreEqual(1, SwingGear.Level);
                Assert.AreEqual(3, raised);
                Assert.IsFalse(SwingGear.Shift(-1));
                Assert.IsTrue(SwingGear.Shift(+1));
                Assert.AreEqual(2, SwingGear.Level);
            }
            finally { SwingGear.Changed -= h; }
        }

        [Test]
        public void Reset_ReturnsToDefault()
        {
            SwingGear.Shift(-1); SwingGear.Shift(-1);
            SwingGear.Reset();
            Assert.AreEqual(4, SwingGear.Level);
        }

        [Test]
        public void Configure_UsesGivenDefault()
        {
            SwingGear.Configure(new[] { 0.25f, 0.5f, 0.75f, 1f }, 2);
            Assert.AreEqual(2, SwingGear.Level);
        }

        [Test]
        public void MaxSpeed_ScalesBySqrtK()
        {
            Assert.AreEqual(17f, SwingMath.GearMaxSpeed(34f, 0.25f), 1e-4f);
            Assert.AreEqual(34f, SwingMath.GearMaxSpeed(34f, 1f), 1e-4f);
        }

        [Test]
        public void GravityAndPump_ScaleByK()
        {
            Assert.AreEqual(32.14f, SwingMath.GearGravity(128.57f, 0.25f), 1e-2f);
            Assert.AreEqual(2.5f, SwingMath.GearPump(10f, 0.25f), 1e-4f);
        }

        [Test]
        public void Period_Gear1_IsTwiceGear4() =>
            Assert.AreEqual(2.48f, SwingMath.GearPeriod(1.24f, 0.25f), 1e-3f);

        [Test]
        public void RiseHeight_SameWhenSpeedScaledBySqrtK()
        {
            float k = 0.25f;
            float a = SwingMath.RiseHeight(20f, 128.57f);
            float b = SwingMath.RiseHeight(20f * Mathf.Sqrt(k), SwingMath.GearGravity(128.57f, k));
            Assert.AreEqual(a, b, 1e-3f);
        }
    }
}
