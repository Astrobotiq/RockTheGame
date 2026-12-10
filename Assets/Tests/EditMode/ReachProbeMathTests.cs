using New_Scripts.LevelDesign;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class ReachProbeMathTests
    {
        [Test]
        public void PointsAreOffsetFromTheProbe()
        {
            Assert.AreEqual(new Vector2(13f, 24f), ReachProbeMath.ToWorld(new Vector2(3f, 4f), new Vector2(10f, 20f), false));
        }

        [Test]
        public void FacingLeftMirrorsOnlyX()
        {
            Assert.AreEqual(new Vector2(7f, 24f), ReachProbeMath.ToWorld(new Vector2(3f, 4f), new Vector2(10f, 20f), true));
        }

        [Test]
        public void BoxesAreSpacedByTheIntervalAndIncludeTheLastPoint()
        {
            // 0.02 sn adım, 0.1 sn aralık = her 5 noktada bir; 12 nokta: 5, 10 ve son 11.
            CollectionAssert.AreEqual(new[] { 5, 10, 11 }, ReachProbeMath.BoxIndices(12, 0.02f, 0.1f));
        }

        [Test]
        public void TheLastPointIsNotDuplicatedWhenItFallsOnTheInterval()
        {
            CollectionAssert.AreEqual(new[] { 5, 10 }, ReachProbeMath.BoxIndices(11, 0.02f, 0.1f));
        }

        [Test]
        public void DegenerateInputsGiveNoBoxes()
        {
            Assert.IsEmpty(ReachProbeMath.BoxIndices(1, 0.02f, 0.1f));
            Assert.IsEmpty(ReachProbeMath.BoxIndices(10, 0f, 0.1f));
            Assert.IsEmpty(ReachProbeMath.BoxIndices(10, 0.02f, 0f));
        }

        [Test]
        public void TheLabelShowsHeightAndUnsignedDistance()
        {
            Assert.AreEqual("Duvar\n↑2.7  ↔8.6", ReachProbeMath.Label("Duvar", new Vector2(-5f, 2.69f), true, -8.55f));
            Assert.AreEqual("Düşme\n↑0.0", ReachProbeMath.Label("Düşme", Vector2.zero, false, 0f));
        }
    }
}
