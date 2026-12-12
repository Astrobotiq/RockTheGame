using New_Scripts.Player;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests.EditMode
{
    /// <summary>Dash yönü 8 yöne yuvarlanır (bozulmamali-davranislar.md D5).</summary>
    public class DashDirectionTests
    {
        private const float Snap = 30f;
        private static readonly float D = Mathf.Sqrt(0.5f);

        private static Vector2 AtAngle(float degrees, float magnitude = 1f) =>
            new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad)) * magnitude;

        private static void AssertDir(Vector2 expected, Vector2 actual, string what = "") =>
            Assert.That(Vector2.Distance(expected, actual), Is.LessThan(1e-4f), $"{what} beklenen {expected}, gelen {actual}");

        [TestCase(0f, 1f, 0f)]
        [TestCase(29f, 1f, 0f)]
        [TestCase(-29f, 1f, 0f)]
        [TestCase(90f, 0f, 1f)]
        [TestCase(61f, 0f, 1f)]
        [TestCase(180f, -1f, 0f)]
        [TestCase(-151f, -1f, 0f)]
        [TestCase(-90f, 0f, -1f)]
        public void NearAxis_SnapsToAxis(float angle, float x, float y) =>
            AssertDir(new Vector2(x, y), DashDirection.Snap8(AtAngle(angle), Snap, Vector2.right), $"{angle}°");

        [TestCase(45f, 1f, 1f)]
        [TestCase(31f, 1f, 1f)]
        [TestCase(59f, 1f, 1f)]
        [TestCase(135f, -1f, 1f)]
        [TestCase(-45f, 1f, -1f)]
        [TestCase(-135f, -1f, -1f)]
        public void BetweenAxes_SnapsToDiagonal(float angle, float x, float y) =>
            AssertDir(new Vector2(x * D, y * D), DashDirection.Snap8(AtAngle(angle), Snap, Vector2.right), $"{angle}°");

        [Test]
        public void SlightlyTiltedStick_DoesNotGiveDiagonal()
        {
            AssertDir(Vector2.right, DashDirection.Snap8(new Vector2(1f, 0.3f), Snap, Vector2.left));
            AssertDir(Vector2.down, DashDirection.Snap8(new Vector2(0.4f, -1f), Snap, Vector2.left));
        }

        [Test]
        public void MagnitudeDoesNotMatter_HalfTiltIsTheSame()
        {
            AssertDir(DashDirection.Snap8(AtAngle(40f), Snap, Vector2.right), DashDirection.Snap8(AtAngle(40f, 0.3f), Snap, Vector2.right));
        }

        [Test]
        public void EmptyStick_UsesFacing()
        {
            AssertDir(Vector2.left, DashDirection.Snap8(new Vector2(0.05f, 0.05f), Snap, Vector2.left));
            AssertDir(Vector2.right, DashDirection.Snap8(Vector2.zero, Snap, new Vector2(2f, 0f)));
        }

        [Test]
        public void EqualSectorsAt22_5()
        {
            AssertDir(new Vector2(D, D), DashDirection.Snap8(AtAngle(23f), 22.5f, Vector2.right));
            AssertDir(Vector2.right, DashDirection.Snap8(AtAngle(22f), 22.5f, Vector2.right));
        }

        [Test]
        public void ResultIsAlwaysUnitLength()
        {
            for (float a = -180f; a <= 180f; a += 7.5f)
                Assert.AreEqual(1f, DashDirection.Snap8(AtAngle(a, 0.6f), Snap, Vector2.right).magnitude, 1e-4f, $"{a}°");
        }
    }
}
