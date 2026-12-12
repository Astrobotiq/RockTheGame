using New_Scripts.Collectible;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class StarNoteMathTests
    {
        [TestCase(0, 0)]
        [TestCase(1, 2)]
        [TestCase(2, 4)]
        [TestCase(3, 7)]
        [TestCase(4, 9)]
        [TestCase(5, 12)]
        [TestCase(9, 21)]
        public void Pitch_ClimbsTheMajorPentatonic(int pieceIndex, int semitones) =>
            Assert.AreEqual(Mathf.Pow(2f, semitones / 12f), StarNoteMath.Pitch(pieceIndex), 1e-4f);

        [Test]
        public void Pitch_ClampsOutOfRangeIndices()
        {
            Assert.AreEqual(StarNoteMath.Pitch(0), StarNoteMath.Pitch(-1), 1e-4f);
            Assert.AreEqual(StarNoteMath.Pitch(9), StarNoteMath.Pitch(20), 1e-4f);
        }
    }
}
