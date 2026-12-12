using New_Scripts.Collectible;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class HoloShineMathTests
    {
        private const float Idle = 0.1f, Gain = 0.3f, Max = 1f;

        [Test]
        public void Target_IsIdleWhenStill() =>
            Assert.AreEqual(Idle, HoloShineMath.Target(0f, Idle, Gain, Max), 1e-4f);

        [Test]
        public void Target_RisesWithSpeed() =>
            Assert.AreEqual(Idle + 2f * Gain, HoloShineMath.Target(2f, Idle, Gain, Max), 1e-4f);

        [Test]
        public void Target_IsCappedAtMax() =>
            Assert.AreEqual(Max, HoloShineMath.Target(100f, Idle, Gain, Max), 1e-4f);

        [Test]
        public void Smooth_ApproachesTargetByTimeConstant() =>
            Assert.AreEqual(1f - Mathf.Exp(-1f), HoloShineMath.Smooth(0f, 1f, 0.2f, 0.2f), 1e-4f);

        [Test]
        public void Smooth_WithoutTimeConstant_SnapsToTarget() =>
            Assert.AreEqual(0.8f, HoloShineMath.Smooth(0f, 0.8f, 0.016f, 0f), 1e-4f);

        [Test]
        public void Phase_DriftsWhenStill() =>
            Assert.AreEqual(0.01f, HoloShineMath.AdvancePhase(0f, Vector2.zero, 1f, new Vector2(0.22f, 0.1f), 0.05f, 0.01f), 1e-4f);

        [Test]
        public void Phase_FollowsDirectionOfMotion()
        {
            // 1 sn'de sağa 2 birim/sn: 2*0.22 + 2*0.05 + 0.01 = 0.55; sola: -0.44 + 0.1 + 0.01 = -0.33 → 0.67.
            var scale = new Vector2(0.22f, 0.1f);
            Assert.AreEqual(0.55f, HoloShineMath.AdvancePhase(0f, new Vector2(2f, 0f), 1f, scale, 0.05f, 0.01f), 1e-4f);
            Assert.AreEqual(0.67f, HoloShineMath.AdvancePhase(0f, new Vector2(-2f, 0f), 1f, scale, 0.05f, 0.01f), 1e-4f);
        }
    }
}
