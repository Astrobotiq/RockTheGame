using New_Scripts.Collectible;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class StarSliceLayoutTests
    {
        // Vadiler 54 + 72k, sırtlar (uçlar) 18 + 72k derece.
        private static bool IsValley(float deg) => Mathf.Abs(Mathf.DeltaAngle(0f, (deg - 54f) * 5f)) < 0.1f;

        private static int HalfArms(StarSlice s) => Mathf.RoundToInt((s.ToAngle - s.FromAngle) / 36f);

        [Test]
        public void Slices_CoverTheWholeStar_ClockwiseFromUpperLeft([NUnit.Framework.Range(1, 10)] int n)
        {
            StarSlice[] slices = StarSliceLayout.Build(n);

            Assert.AreEqual(n, slices.Length);
            Assert.AreEqual(126f, slices[0].ToAngle, 0.01f, "ilk kesik yukarı-sol vadide");
            float total = 0f;
            for (int i = 0; i < n; i++)
            {
                Assert.Greater(slices[i].ToAngle, slices[i].FromAngle);
                total += slices[i].ToAngle - slices[i].FromAngle;
                if (i > 0) Assert.AreEqual(slices[i - 1].FromAngle, slices[i].ToAngle, 0.01f, "boşluk ya da çakışma");
            }

            Assert.AreEqual(360f, total, 0.01f);
        }

        [Test]
        public void UpToFivePieces_CutOnlyThroughValleys([NUnit.Framework.Range(1, 5)] int n)
        {
            foreach (StarSlice s in StarSliceLayout.Build(n))
            {
                Assert.IsTrue(IsValley(s.FromAngle), $"from {s.FromAngle}");
                Assert.IsTrue(IsValley(s.ToAngle), $"to {s.ToAngle}");
            }
        }

        [TestCase(2, new[] { 6, 4 })]
        [TestCase(3, new[] { 4, 4, 2 })]
        [TestCase(4, new[] { 4, 2, 2, 2 })]
        [TestCase(5, new[] { 2, 2, 2, 2, 2 })]
        [TestCase(7, new[] { 1, 1, 1, 1, 2, 2, 2 })]
        [TestCase(10, new[] { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 })]
        public void PieceSizes_InHalfArms(int n, int[] expected)
        {
            StarSlice[] slices = StarSliceLayout.Build(n);

            var actual = new int[slices.Length];
            for (int i = 0; i < slices.Length; i++) actual[i] = HalfArms(slices[i]);
            CollectionAssert.AreEqual(expected, actual);
        }

        [Test]
        public void Centroid_LiesInsideItsOwnWedge([NUnit.Framework.Range(2, 10)] int n)
        {
            foreach (StarSlice s in StarSliceLayout.Build(n))
            {
                float angle = Mathf.Atan2(s.Centroid.y, s.Centroid.x) * Mathf.Rad2Deg;
                float fromStart = Mathf.Repeat(angle - s.FromAngle, 360f);
                Assert.Less(fromStart, s.ToAngle - s.FromAngle);
                Assert.Greater(s.Centroid.magnitude, 0.1f);
                Assert.Less(s.Centroid.magnitude, 1f);
            }
        }

        [Test]
        public void SinglePiece_IsTheWholeStarCentredOnItself()
        {
            Assert.Less(StarSliceLayout.Build(1)[0].Centroid.magnitude, 1e-4f);
        }

        [Test]
        public void OutOfRangeCounts_AreClamped()
        {
            Assert.AreEqual(0, StarSliceLayout.Build(0).Length);
            Assert.AreEqual(10, StarSliceLayout.Build(14).Length);
        }
    }
}
