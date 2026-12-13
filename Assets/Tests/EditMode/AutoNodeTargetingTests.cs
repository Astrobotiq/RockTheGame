using New_Scripts.Player;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class AutoNodeTargetingTests
    {
        private const float Bias = 0.25f;
        private const float Ratio = 0.8f;

        private static int Pick(Vector2 velocity, int current, Vector2? exclude, params Vector2[] nodes) =>
            AutoNodeTargeting.Pick(Vector2.zero, velocity, nodes, nodes.Length, current, exclude, 0.5f, Bias, Ratio);

        [Test]
        public void NearestNode_IsPicked()
        {
            Assert.AreEqual(1, Pick(Vector2.zero, -1, null, new Vector2(6f, 0f), new Vector2(0f, 3f)));
        }

        [Test]
        public void EqualDistance_PrefersNodeAhead()
        {
            Assert.AreEqual(1, Pick(new Vector2(8f, 0f), -1, null, new Vector2(-5f, 0f), new Vector2(5f, 0f)));
        }

        [Test]
        public void NodeBehind_GetsNoPenalty()
        {
            Assert.AreEqual(5f, AutoNodeTargeting.Score(Vector2.zero, Vector2.right, new Vector2(-5f, 0f), Bias), 1e-5f);
            Assert.AreEqual(3.75f, AutoNodeTargeting.Score(Vector2.zero, Vector2.right, new Vector2(5f, 0f), Bias), 1e-5f);
        }

        [Test]
        public void Hysteresis_KeepsCurrent_WhenNewIsOnlySlightlyBetter()
        {
            // 4.5 < 5 ama eşik 5 x 0.8 = 4
            Assert.AreEqual(0, Pick(Vector2.zero, 0, null, new Vector2(5f, 0f), new Vector2(0f, 4.5f)));
        }

        [Test]
        public void Hysteresis_Switches_WhenNewIsClearlyBetter()
        {
            Assert.AreEqual(1, Pick(Vector2.zero, 0, null, new Vector2(5f, 0f), new Vector2(0f, 3.9f)));
        }

        [Test]
        public void ExcludedNode_IsSkipped_EvenIfCurrent()
        {
            Vector2 held = new Vector2(0f, 2f);
            Assert.AreEqual(1, Pick(Vector2.zero, 0, held, held, new Vector2(7f, 0f)));
        }

        [Test]
        public void OnlyExcludedNode_GivesNothing()
        {
            Vector2 held = new Vector2(0f, 2f);
            Assert.AreEqual(-1, Pick(Vector2.zero, -1, held, held));
        }

        [Test]
        public void NoCandidate_GivesNothing()
        {
            Assert.AreEqual(-1, Pick(Vector2.zero, -1, null));
        }
    }
}
