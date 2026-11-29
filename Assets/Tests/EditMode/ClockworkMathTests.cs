using New_Scripts.Clockwork;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class ClockworkMathTests
    {
        [TestCase(1f, 1f, 0f, 0f)]
        [TestCase(0.5f, 1f, 0f, 0f)]
        [TestCase(0f, 0f, 1f, 0f)]
        [TestCase(-0.4f, 0f, 0f, 1f)]
        public void SkyFollowsTheSunHeight(float height, float day, float dusk, float night)
        {
            Color sky = ClockworkMath.SkyColor(height, Color.red, Color.green, Color.blue);

            Assert.AreEqual(day, sky.r, 0.001f);
            Assert.AreEqual(dusk, sky.g, 0.001f);
            Assert.AreEqual(night, sky.b, 0.001f);
        }

        [Test]
        public void MeshedGearsTouchOnTheirPitchCircles()
        {
            Vector2 offset = ClockworkMath.MeshedOffsetPx(24, 12, 90f);

            Assert.AreEqual(0f, offset.x, 0.001f);
            Assert.AreEqual(ClockworkMath.ModulePx * 18f, offset.y, 0.001f);
        }

        [TestCase(24, 12, 180f, 0f)]
        [TestCase(24, 10, 0f, 1.234f)]
        [TestCase(10, 20, 28f, -7.5f)]
        public void ToothOfOneGearAlwaysMeetsGapOfTheOther(int driverTeeth, int teeth, float degrees, float driverAngle)
        {
            float direction = degrees * Mathf.Deg2Rad;
            float angle = ClockworkMath.MeshedAngle(driverAngle, driverTeeth, teeth, direction);

            // Temas noktasının her çarkta kaçıncı dişe denk geldiği (kesirli kısım).
            float onDriver = (direction - driverAngle) * driverTeeth / (2f * Mathf.PI);
            float onDriven = (direction + Mathf.PI - angle) * teeth / (2f * Mathf.PI);

            Assert.AreEqual(0.5f, Mathf.Repeat(onDriver + onDriven, 1f), 0.001f);
        }

        [Test]
        public void MeshedGearTurnsOppositeAtToothRatio()
        {
            float before = ClockworkMath.MeshedAngle(0f, 24, 12, 0f);
            float after = ClockworkMath.MeshedAngle(0.1f, 24, 12, 0f);

            Assert.AreEqual(-0.2f, after - before, 0.0001f);
        }

        [Test]
        public void TickStepRestsOnStepsAndAdvancesOnePerStep()
        {
            const float step = 0.25f;

            Assert.AreEqual(2 * step, ClockworkMath.TickStep(2.1f * step, step), 0.0001f);
            Assert.AreEqual(2 * step, ClockworkMath.TickStep(2.6f * step, step), 0.0001f);
            Assert.AreEqual(3 * step, ClockworkMath.TickStep(3.1f * step, step), 0.0001f);
        }
    }
}
