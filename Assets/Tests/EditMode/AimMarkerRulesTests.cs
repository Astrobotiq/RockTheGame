using New_Scripts.Player.Visual;
using NUnit.Framework;

namespace RockTheGame.Tests
{
    public class AimMarkerRulesTests
    {
        private static void Check(AimMarkerRules.Sides sides, bool left, bool right, bool sling = false)
        {
            Assert.AreEqual(left, sides.Left, "sol");
            Assert.AreEqual(right, sides.Right, "sağ");
            Assert.AreEqual(sling, sides.Sling, "sapan");
        }

        [Test]
        public void BothArmsFree_InAir_BothLit() =>
            Check(AimMarkerRules.Evaluate(false, false, false, false, false, true), true, true);

        [Test]
        public void OnGround_LeftIsDim() =>
            Check(AimMarkerRules.Evaluate(false, false, true, false, false, true), false, true);

        [Test]
        public void RightStickOverride_RightIsDim() =>
            Check(AimMarkerRules.Evaluate(false, false, false, true, false, true), true, false);

        [Test]
        public void OneArmAttached_OnlyFreeSide() =>
            Check(AimMarkerRules.Evaluate(true, false, false, false, false, true), false, true);

        [Test]
        public void SlingCandidate_BothGlow() =>
            Check(AimMarkerRules.Evaluate(true, false, false, false, true, true), true, true, true);

        [Test]
        public void HeldNode_WithoutSlingCharge_OnlyFreeSide() =>
            Check(AimMarkerRules.Evaluate(false, true, false, false, true, false), true, false);

        [Test]
        public void SlingCandidate_WithRightStickOnFreeRightArm_IsNotOffered() =>
            Check(AimMarkerRules.Evaluate(true, false, false, true, true, true), false, false);
    }
}
