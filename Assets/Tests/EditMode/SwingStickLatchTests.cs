using New_Scripts.Player;
using NUnit.Framework;

namespace RockTheGame.Tests
{
    /// <summary>Sallanirken stick yonu: basildigi anki yercekimine kilitlenir, birakilinca yeniden okunur.</summary>
    public class SwingStickLatchTests
    {
        private const float Release = 0.2f;
        private SwingStickLatch _latch;

        [SetUp]
        public void SetUp() => _latch = new SwingStickLatch();

        [Test]
        public void FreshPush_UsesCurrentGravity() => Assert.AreEqual(-1, _latch.Read(1f, -1, Release));

        [Test]
        public void HeldPush_KeepsSignAcrossFlip()
        {
            _latch.Read(1f, 1, Release);
            Assert.AreEqual(1, _latch.Read(0.8f, -1, Release));
        }

        [Test]
        public void ReleaseThenPush_ReadsNewGravity()
        {
            _latch.Read(1f, 1, Release);
            _latch.Read(0.1f, -1, Release);
            Assert.AreEqual(-1, _latch.Read(1f, -1, Release));
        }

        [Test]
        public void FlickToOtherSide_ReadsNewGravity()
        {
            _latch.Read(1f, 1, Release);
            Assert.AreEqual(-1, _latch.Read(-1f, -1, Release));
        }
    }
}
