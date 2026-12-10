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

        [TestCase(0f, 0f)]
        [TestCase(2f, 5f)]
        [TestCase(4f, 10f)]
        [TestCase(9f, 10f)]
        [TestCase(-1f, 0f)]
        public void ADroppingClockMovesAtConstantSpeedAndStopsAtTheBottom(float time, float offset)
        {
            Assert.AreEqual(offset, ClockPulseMath.DropOffset(time, 4f, 10f), 0.001f);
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
        public void ABumpRisesFromRestToOneAndReturns()
        {
            float highest = 0f, highestAt = 0f;
            for (int i = 0; i <= 100; i++)
            {
                float value = ClockPulseMath.Bump(i / 100f);
                Assert.GreaterOrEqual(value, -0.001f);
                if (value > highest) { highest = value; highestAt = i / 100f; }
            }

            Assert.AreEqual(0f, ClockPulseMath.Bump(0f), 0.001f);
            Assert.AreEqual(0f, ClockPulseMath.Bump(1f), 0.001f);
            Assert.AreEqual(1f, highest, 0.02f);
            Assert.Less(highestAt, 0.5f, "hızlı çıkar, yavaş iner");
        }

        [TestCase(0.84f, false)]
        [TestCase(0.85f, true)]
        [TestCase(0.9f, true)]
        [TestCase(0.92f, false)]
        public void TheEdgeFlashesBrieflyWhenTheWaveReachesTheRange(float age, bool flashing)
        {
            Assert.AreEqual(flashing, ClockPulseMath.IsEdgeFlash(age, 0.85f, 0.06f));
        }

        [TestCase(0f, 1f)]
        [TestCase(0.1f, 1.6f)]
        [TestCase(1.2f, 1f)]
        [TestCase(5f, 1f)]
        [TestCase(-1f, 1f)]
        public void AGrabSwellsTheSwingThenSettlesBack(float age, float factor)
        {
            Assert.AreEqual(factor, ClockPulseMath.SwingBoost(age, 0.1f, 1.2f, 1.6f), 0.001f);
        }

        [Test]
        public void TheSwellShrinksSteadilyWhileSettling()
        {
            float early = ClockPulseMath.SwingBoost(0.3f, 0.1f, 1.2f, 1.6f);
            float late = ClockPulseMath.SwingBoost(0.9f, 0.1f, 1.2f, 1.6f);

            Assert.Less(early, 1.6f);
            Assert.Less(late, early);
            Assert.Greater(late, 1f);
        }

        [TestCase(1, 2, false)]
        [TestCase(2, 2, true)]
        [TestCase(3, 2, false)]
        [TestCase(4, 2, true)]
        [TestCase(1, 1, true)]    // her tik
        [TestCase(2, 0, false)]   // 0 = dipte hiç dalga yok (eski davranış)
        [TestCase(0, 2, false)]
        public void BottomTicksEmitEveryNth(int bottomTick, int every, bool expected)
        {
            Assert.AreEqual(expected, ClockPulseMath.BottomTickEmits(bottomTick, every));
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
