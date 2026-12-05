using New_Scripts.Clockwork;
using NUnit.Framework;

namespace RockTheGame.Tests
{
    public class ClockPendulumMathTests
    {
        [Test]
        public void OnePeriodHasTwoTicksRightThenLeft()
        {
            Assert.AreEqual(2, ClockPendulumMath.CountTicks(0f, 2f, 2f, 0f, out _));

            Assert.AreEqual(1, ClockPendulumMath.CountTicks(0f, 1f, 2f, 0f, out int first));
            Assert.AreEqual(1, first, "ilk uç sağ");
            Assert.AreEqual(1, ClockPendulumMath.CountTicks(1f, 2f, 2f, 0f, out int second));
            Assert.AreEqual(-1, second, "ikinci uç sol");
        }

        [Test]
        public void BetweenTwoEndsThereIsNoTick()
        {
            Assert.AreEqual(0, ClockPendulumMath.CountTicks(0.6f, 1.4f, 2f, 0f, out int direction));
            Assert.AreEqual(0, direction);
        }

        [Test]
        public void ATickOnTheFrameBorderIsCountedOnce()
        {
            Assert.AreEqual(1, ClockPendulumMath.CountTicks(0f, 0.5f, 2f, 0f, out _));
            Assert.AreEqual(0, ClockPendulumMath.CountTicks(0.5f, 1f, 2f, 0f, out _));
        }

        [Test]
        public void PhaseShiftsTheTickMoment()
        {
            // Faz 0'da ilk iki tik 0.5 ve 1.5'te; faz 0.25 ikisini de yarım saniye öne alır.
            Assert.AreEqual(0, ClockPendulumMath.CountTicks(0.1f, 0.9f, 2f, 0.25f, out _));
            Assert.AreEqual(1, ClockPendulumMath.CountTicks(0.9f, 1.1f, 2f, 0.25f, out int direction));
            Assert.AreEqual(-1, direction);
        }

        [Test]
        public void ALongFrameCountsEveryEndItSkipped()
        {
            Assert.AreEqual(6, ClockPendulumMath.CountTicks(0.1f, 6.1f, 2f, 0f, out int last));
            Assert.AreEqual(-1, last);
        }
    }
}
