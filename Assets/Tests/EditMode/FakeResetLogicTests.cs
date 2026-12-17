using New_Scripts.FakeReset;
using NUnit.Framework;

namespace RockTheGame.Tests
{
    public class FakeResetLogicTests
    {
        [Test]
        public void StartsCountingFromStartCount()
        {
            var logic = new FakeResetLogic(10);

            Assert.AreEqual(10, logic.Remaining);
            Assert.AreEqual(FakeResetPhase.Counting, logic.Phase);
        }

        [Test]
        public void StartCountBelowOneIsClampedToOne()
        {
            Assert.AreEqual(1, new FakeResetLogic(0).StartCount);
            Assert.AreEqual(1, new FakeResetLogic(-5).Remaining);
        }

        [Test]
        public void EachDeathLowersTheCountByOne()
        {
            var logic = new FakeResetLogic(3);

            Assert.IsFalse(logic.OnDeath());
            Assert.AreEqual(2, logic.Remaining);
            Assert.IsFalse(logic.OnDeath());
            Assert.AreEqual(1, logic.Remaining);
            Assert.AreEqual(FakeResetPhase.Counting, logic.Phase);
        }

        [Test]
        public void TheDeathThatReachesZeroTriggersExactlyOnce()
        {
            var logic = new FakeResetLogic(2);
            logic.OnDeath();

            Assert.IsTrue(logic.OnDeath());
            Assert.AreEqual(0, logic.Remaining);
            Assert.AreEqual(FakeResetPhase.Triggered, logic.Phase);
            Assert.IsFalse(logic.OnDeath());
            Assert.AreEqual(0, logic.Remaining);
        }

        [Test]
        public void StartCountOfOneTriggersOnFirstDeath()
        {
            var logic = new FakeResetLogic(1);

            Assert.IsTrue(logic.OnDeath());
        }

        [Test]
        public void RevealOnlyWorksAfterTrigger()
        {
            var logic = new FakeResetLogic(2);

            Assert.IsFalse(logic.Reveal());
            Assert.AreEqual(FakeResetPhase.Counting, logic.Phase);

            logic.OnDeath();
            logic.OnDeath();
            Assert.IsTrue(logic.Reveal());
            Assert.AreEqual(FakeResetPhase.Revealed, logic.Phase);
        }

        [Test]
        public void RevealedFreezesTheCounterAndNeverTriggersAgain()
        {
            var logic = new FakeResetLogic(1);
            logic.OnDeath();
            logic.Reveal();

            Assert.IsFalse(logic.OnDeath());
            Assert.IsFalse(logic.Reveal());
            Assert.AreEqual(0, logic.Remaining);
            Assert.AreEqual(FakeResetPhase.Revealed, logic.Phase);
        }
    
        [Test]
        public void CounterTextShowsRemainingUntilRevealed()
        {
            Assert.AreEqual("7", FakeResetCounterText.Format(7, FakeResetPhase.Counting));
            Assert.AreEqual("0", FakeResetCounterText.Format(0, FakeResetPhase.Triggered));
            Assert.AreEqual(FakeResetCounterText.RevealedText, FakeResetCounterText.Format(0, FakeResetPhase.Revealed));
        }
    }
}
