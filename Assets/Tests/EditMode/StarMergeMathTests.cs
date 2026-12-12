using New_Scripts.Collectible;
using NUnit.Framework;

namespace RockTheGame.Tests
{
    public class StarMergeMathTests
    {
        [TestCase(0f, 1f)]
        [TestCase(0.75f, 1f)]
        [TestCase(0.875f, 0.5f)]
        [TestCase(1f, 0f)]
        [TestCase(1.2f, 0f)]
        public void GhostFade_HoldsThenDropsOverTheLastQuarter(float progress, float expected)
        {
            Assert.AreEqual(expected, StarMergeMath.GhostFade(progress, 0.25f), 0.001f);
        }
    }
}
