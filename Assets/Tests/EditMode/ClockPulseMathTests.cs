using New_Scripts.Clockwork;
using NUnit.Framework;

namespace RockTheGame.Tests
{
    public class ClockPulseMathTests
    {
        [TestCase(0f, 0f, 0f, true)]
        [TestCase(0.4f, 0.5f, 0f, true)]
        [TestCase(0.8f, 1f, 0f, true)]
        [TestCase(0.9f, 1f, 0.5f, true)]
        [TestCase(1.01f, 1f, 1f, false)]
        public void AWaveSpreadsThenHoldsAtTheRangeAndFades(float age, float progress, float fade, bool alive)
        {
            bool isAlive = ClockPulseMath.Evaluate(age, 0.8f, 0.2f, out float p, out float f);

            Assert.AreEqual(alive, isAlive);
            Assert.AreEqual(progress, p, 0.001f);
            Assert.AreEqual(fade, f, 0.001f);
        }

        [TestCase(0f, 1f)]
        [TestCase(10f, 1f)]
        [TestCase(20f, 0.5f)]
        [TestCase(30f, 0f)]
        [TestCase(80f, 0f)]
        public void TickVolumeIsFullInsideTheRangeAndFadesOutWithDistance(float distance, float volume)
        {
            Assert.AreEqual(volume, ClockPulseMath.TickVolume(distance, 10f, 30f), 0.001f);
        }

        [Test]
        public void ANewWaveTakesAFreeSlotFirst()
        {
            Assert.AreEqual(1, ClockPulseMath.PickSlot(new[] { 0.3f, -1f, -1f }));
        }

        [Test]
        public void WhenEverySlotIsBusyTheOldestWaveIsReplaced()
        {
            Assert.AreEqual(2, ClockPulseMath.PickSlot(new[] { 0.3f, 0.1f, 0.9f }));
        }
    }
}
