using New_Scripts.Clockwork;
using NUnit.Framework;

namespace RockTheGame.Tests
{
    public class SunClockTests
    {
        [Test]
        public void SunSetsExactlyOnce()
        {
            var clock = new SunClock();

            Assert.IsFalse(clock.Tick(true, true, 6f, 10f));
            Assert.IsTrue(clock.Tick(true, true, 6f, 10f));
            Assert.IsFalse(clock.Tick(true, true, 6f, 10f));
            Assert.AreEqual(1f, clock.Progress(10f), 0.001f);
        }

        [Test]
        public void SunWaitsWhileThePlayerHasNoControl()
        {
            var clock = new SunClock();
            clock.Tick(true, true, 4f, 10f);

            Assert.IsFalse(clock.Tick(true, false, 20f, 10f));
            Assert.AreEqual(0.4f, clock.Progress(10f), 0.001f);
        }

        [Test]
        public void LeavingTheRoomBringsBackSunrise()
        {
            var clock = new SunClock();
            clock.Tick(true, true, 9f, 10f);

            Assert.IsFalse(clock.Tick(false, true, 20f, 10f));
            Assert.AreEqual(0f, clock.Elapsed);
        }

        [Test]
        public void ResetAfterSunsetStartsANewDay()
        {
            var clock = new SunClock();
            clock.Tick(true, true, 10f, 10f);
            clock.Reset();

            Assert.IsTrue(clock.Tick(true, true, 10f, 10f));
        }
    }
}
