using New_Scripts.Door;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class DoorStringMathTests
    {
        [Test]
        public void Kind_FollowsKeysThenStartState()
        {
            Assert.AreEqual(DoorStringKind.Keyed, DoorStringMath.KindFor(2, true));
            Assert.AreEqual(DoorStringKind.Fixed, DoorStringMath.KindFor(0, true));
            Assert.AreEqual(DoorStringKind.Rotation, DoorStringMath.KindFor(0, false));
        }

        [Test]
        public void Count_PerKind()
        {
            Assert.AreEqual(2, DoorStringMath.CountFor(DoorStringKind.Keyed, 2));
            Assert.AreEqual(3, DoorStringMath.CountFor(DoorStringKind.Keyed, 5));
            Assert.AreEqual(3, DoorStringMath.CountFor(DoorStringKind.Fixed, 0));
            Assert.AreEqual(1, DoorStringMath.CountFor(DoorStringKind.Rotation, 0));
        }

        [TestCase(0, 1, 0f)]
        [TestCase(0, 2, -0.2f)]
        [TestCase(1, 2, 0.2f)]
        [TestCase(0, 3, -0.3f)]
        [TestCase(1, 3, 0f)]
        [TestCase(2, 3, 0.3f)]
        public void OffsetX_Layout(int index, int count, float expected) =>
            Assert.AreEqual(expected, DoorStringMath.OffsetX(index, count), 1e-4f);

        [Test]
        public void Twang_StartsAtZeroAndDies()
        {
            Assert.AreEqual(0f, DoorStringMath.Twang(0f, 0.14f, 7f, 4f), 1e-4f);
            Assert.AreEqual(0f, DoorStringMath.Twang(-1f, 0.14f, 7f, 4f));
            // Çeyrek periyotta (1/28 sn) genliğe yakın bir sapma var.
            Assert.Greater(DoorStringMath.Twang(1f / 28f, 0.14f, 7f, 4f), 0.1f);
            Assert.Less(Mathf.Abs(DoorStringMath.Twang(3f, 0.14f, 7f, 4f)), 0.001f);
        }

        [Test]
        public void CutHalf_ShrinksTowardsAnchor()
        {
            var points = new Vector3[8];
            var anchor = new Vector2(0f, 2.5f);

            DoorStringMath.CutHalf(points, anchor, -1f, 2.5f, 0f);
            Assert.AreEqual(2.5f, points[0].y, 1e-3f);
            Assert.AreEqual(0f, points[7].y, 1e-3f);
            Assert.AreEqual(0f, points[7].x, 1e-3f);

            DoorStringMath.CutHalf(points, anchor, -1f, 2.5f, 1f);
            Assert.AreEqual(2.5f - 0.55f, points[7].y, 1e-3f);
            Assert.AreEqual(0.28f, points[7].x, 1e-3f);
        }
    }
}
