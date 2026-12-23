using System.Collections.Generic;
using System.Linq;
using New_Scripts.Player.Visual;
using NUnit.Framework;

namespace RockTheGame.Tests
{
    /// <summary>BA7: bekleme hareketinin ne zaman ve hangisinin oynadığı (rastgelelik dışarıdan).</summary>
    public class IdleFidgetTimerTests
    {
        private static IdleFidgetTimer Timer()
        {
            var timer = new IdleFidgetTimer { FirstDelay = 6f, MinGap = 5f, MaxGap = 9f };
            timer.SetDuration(IdleFidget.LookAround, 1.75f);
            timer.SetDuration(IdleFidget.Crown, 1.4f);
            timer.SetDuration(IdleFidget.Yawn, 2f);
            return timer;
        }

        private static void Run(IdleFidgetTimer timer, float seconds, float random = 0f)
        {
            for (int i = 0; i < (int)(seconds * 4f); i++) timer.Step(false, 0.25f, () => random);
        }

        [Test]
        public void FirstComesAfterTheFirstDelay()
        {
            var timer = Timer();
            Run(timer, 5.75f);
            Assert.AreEqual(IdleFidget.None, timer.Current);
            Run(timer, 0.25f);
            Assert.AreEqual(IdleFidget.LookAround, timer.Current);
            Assert.AreEqual(0f, timer.Elapsed, "başladığı adımda klibin başında");
        }

        [Test]
        public void EndsAfterItsDuration_NextComesAfterARandomGap([Values(0f, 0.5f)] float random)
        {
            var timer = Timer();
            Run(timer, 6f, random);
            var first = timer.Current;
            float length = first == IdleFidget.LookAround ? 1.75f : 1.5f; // taç 1.4: 0.25 adımla 1.5'te biter
            Run(timer, length - 0.25f, random);
            Assert.AreEqual(first, timer.Current);
            Run(timer, 0.25f, random);
            Assert.AreEqual(IdleFidget.None, timer.Current);
            float gap = 5f + 4f * random;
            Run(timer, gap - 0.25f, random);
            Assert.AreEqual(IdleFidget.None, timer.Current);
            Run(timer, 0.25f, random);
            Assert.AreNotEqual(IdleFidget.None, timer.Current);
        }

        private static List<IdleFidget> Sequence(IdleFidgetTimer timer, System.Func<float> random, int count, bool resetBetween)
        {
            var played = new List<IdleFidget>();
            var last = IdleFidget.None;
            while (played.Count < count)
            {
                var now = timer.Step(false, 0.25f, random);
                if (now != IdleFidget.None && last == IdleFidget.None)
                {
                    played.Add(now);
                    if (resetBetween) now = timer.Step(true, 0.25f, random);
                }
                last = now;
            }
            return played;
        }

        [Test]
        public void NeverTheSameTwice_EvenAcrossResets([Values] bool resetBetween)
        {
            var random = new System.Random(1);
            var played = Sequence(Timer(), () => (float)random.NextDouble(), 200, resetBetween);
            for (int i = 1; i < played.Count; i++) Assert.AreNotEqual(played[i - 1], played[i], $"{i}");
        }

        [Test]
        public void YawnIsNeverFirstAndIsRarer()
        {
            var random = new System.Random(2);
            var firsts = Sequence(Timer(), () => (float)random.NextDouble(), 100, true);
            CollectionAssert.DoesNotContain(firsts, IdleFidget.Yawn);

            var all = Sequence(Timer(), () => (float)random.NextDouble(), 600, false);
            int yawns = all.Count(f => f == IdleFidget.Yawn);
            Assert.Greater(yawns, 0);
            Assert.Less(yawns, all.Count(f => f == IdleFidget.LookAround));
            Assert.Less(yawns, all.Count(f => f == IdleFidget.Crown));
        }

        [Test]
        public void BlockedStopsAtOnceAndStartsTheFirstDelayAgain()
        {
            var timer = Timer();
            Run(timer, 6f);
            Assert.AreNotEqual(IdleFidget.None, timer.Current);
            Assert.AreEqual(IdleFidget.None, timer.Step(true, 0.25f, () => 0f));
            Assert.AreEqual(0f, timer.Elapsed);
            Run(timer, 5.75f);
            Assert.AreEqual(IdleFidget.None, timer.Current);
            Run(timer, 0.25f);
            Assert.AreNotEqual(IdleFidget.None, timer.Current);
        }

        [Test]
        public void StoppedTimeDoesNotAdvance()
        {
            var timer = Timer();
            for (int i = 0; i < 1000; i++) timer.Step(false, 0f, () => 0f);
            Assert.AreEqual(IdleFidget.None, timer.Current);
        }
    }
}
