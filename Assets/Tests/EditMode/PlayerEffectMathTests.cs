using New_Scripts.Player.Visual;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    /// <summary>Oyuncu efektlerinin yönü: toz yüzeye oturur, yönlü toz aynalanır, sapan çarpması doğru yüzeyi seçer.</summary>
    public class PlayerEffectMathTests
    {
        private static void AssertDirection(Vector2 expected, Vector3 actual) =>
            Assert.Less(Vector2.Distance(expected, actual), 1e-4f, $"beklenen {expected}, gelen {actual}");

        [TestCase(0f, 1f)]
        [TestCase(0f, -1f)]
        [TestCase(1f, 0f)]
        [TestCase(-1f, 0f)]
        public void OnSurface_DrawingPointsAwayFromSurface(float x, float y)
        {
            AssertDirection(new Vector2(x, y), PlayerEffectMath.OnSurface(new Vector2(x, y)) * Vector3.up);
        }

        [TestCase(1f, 1f)]
        [TestCase(1f, -1f)]
        [TestCase(-1f, 1f)]
        [TestCase(-1f, -1f)]
        public void OnSurface_FacesTheAskedSide_OnFloorAndCeiling(float up, float facing)
        {
            Quaternion rotation = PlayerEffectMath.OnSurface(new Vector2(0f, up), facing);

            AssertDirection(new Vector2(facing, 0f), rotation * Vector3.right);
            AssertDirection(new Vector2(0f, up), rotation * Vector3.up);
        }

        [Test]
        public void Along_DrawingPointsToDirection()
        {
            var direction = new Vector2(-1f, 1f).normalized;
            AssertDirection(direction, PlayerEffectMath.Along(direction) * Vector3.right);
        }

        [Test]
        public void HitSurface_PicksTouchedSurfaceClosestToDirection()
        {
            var direction = new Vector2(0.8f, -0.6f);
            Assert.AreEqual(Vector2.right, PlayerEffectMath.HitSurface(direction, false, true, true, false));
            Assert.AreEqual(Vector2.down, PlayerEffectMath.HitSurface(direction, true, false, true, false));
            Assert.AreEqual(Vector2.right, PlayerEffectMath.HitSurface(direction, true, false, false, false));
        }
    }
}
