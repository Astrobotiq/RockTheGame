using New_Scripts.Collectible;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class FairyJarFallMathTests
    {
        [Test]
        public void StepAccelerates() =>
            Assert.That(FairyJarFallMath.Step(0f, 40f, 30f, 0.02f), Is.EqualTo(0.8f).Within(1e-5f));

        [Test]
        public void StepClampsAtMax() =>
            Assert.That(FairyJarFallMath.Step(29.9f, 40f, 30f, 0.02f), Is.EqualTo(30f).Within(1e-5f));

        [Test]
        public void DirectionFollowsSign()
        {
            Assert.AreEqual(Vector2.down, FairyJarFallMath.Direction(1));
            Assert.AreEqual(Vector2.up, FairyJarFallMath.Direction(-1));
        }

        [Test]
        public void ExceededDistanceAtLimit()
        {
            Assert.IsTrue(FairyJarFallMath.ExceededDistance(20f, 20f));
            Assert.IsFalse(FairyJarFallMath.ExceededDistance(19.9f, 20f));
        }
    }
}
