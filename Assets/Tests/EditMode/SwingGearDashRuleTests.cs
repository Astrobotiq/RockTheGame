using New_Scripts.LevelDesign;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests.EditMode
{
    /// <summary>Vites kolunun saf kararı (docs/sallanma-vitesi-plani.md SV2): dash yönü + konum → +1/−1/0.</summary>
    public class SwingGearDashRuleTests
    {
        private static readonly Vector2 Handle = new Vector2(10f, 5f);
        private const float HandleHalf = 0.3f, PlayerHalf = 0.5f;

        private static int Decide(Vector2 dir, Vector2 player, int g = 1) =>
            SwingGearDashRule.Decide(dir, player, PlayerHalf, Handle, HandleHalf, g);

        [Test] public void FromAbove_DashDown_LowersGear() => Assert.AreEqual(-1, Decide(Vector2.down, new Vector2(10f, 6.5f)));
        [Test] public void FromAbove_DashDiagonalDown_LowersGear() => Assert.AreEqual(-1, Decide(new Vector2(1f, -1f), new Vector2(9f, 6.5f)));
        [Test] public void FromBelow_DashUp_RaisesGear() => Assert.AreEqual(+1, Decide(Vector2.up, new Vector2(10f, 3.5f)));
        [Test] public void FromBelow_DashDiagonalUp_RaisesGear() => Assert.AreEqual(+1, Decide(new Vector2(-1f, 1f), new Vector2(10.5f, 3.5f)));

        [Test] public void HorizontalDash_Changes_Nothing()
        {
            Assert.AreEqual(0, Decide(Vector2.right, new Vector2(8.5f, 5f)));
            Assert.AreEqual(0, Decide(Vector2.right, new Vector2(10f, 6.5f)));
            Assert.AreEqual(0, Decide(Vector2.left, new Vector2(10f, 3.5f)));
        }

        [Test] public void DashAwayFromHandle_Changes_Nothing()
        {
            Assert.AreEqual(0, Decide(Vector2.up, new Vector2(10f, 6.5f)));
            Assert.AreEqual(0, Decide(Vector2.down, new Vector2(10f, 3.5f)));
        }

        [Test] public void BesideHandle_VerticalDash_Changes_Nothing()
        {
            Assert.AreEqual(0, Decide(Vector2.down, new Vector2(8.6f, 5f)));
            Assert.AreEqual(0, Decide(Vector2.up, new Vector2(8.6f, 5f)));
        }

        [Test] public void InvertedGravity_FlipsAboveAndBelow()
        {
            // Ters yerçekiminde "üst" dünyada aşağıdır: oyuncu dünyada altta, dash dünyada yukarı (= yerçekimine göre aşağı).
            Assert.AreEqual(-1, Decide(Vector2.up, new Vector2(10f, 3.5f), -1));
            Assert.AreEqual(+1, Decide(Vector2.down, new Vector2(10f, 6.5f), -1));
        }

        [Test] public void ZeroDirection_Changes_Nothing() => Assert.AreEqual(0, Decide(Vector2.zero, new Vector2(10f, 6.5f)));
    }
}
