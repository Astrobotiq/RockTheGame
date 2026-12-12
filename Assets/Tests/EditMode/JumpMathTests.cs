using New_Scripts.Player;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests.EditMode
{
    /// <summary>Zıplama ve yerçekiminin saf kuralı (bozulmamali-davranislar.md H1, H2, K5, K6).</summary>
    public class JumpMathTests
    {
        private const float Dt = 1f / 60f;
        private PlayerStatsSO _s;

        [SetUp]
        public void SetUp() => _s = ScriptableObject.CreateInstance<PlayerStatsSO>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_s);

        /// <summary>NormalState'in sırasıyla bir zıplama: yerçekimi, sonra tutma; konum adım sonunda ilerler.</summary>
        private (float apex, float timeToApex) SimulateJump(bool shortHop, bool held)
        {
            float up = _s.JumpSpeed, hold = _s.JumpSpeed, holdTimer = _s.JumpHoldTime, y = 0f, apex = 0f, apexTime = 0f;
            for (int i = 1; i <= 120; i++)
            {
                bool holds = JumpMath.HoldsJump(shortHop, held);
                up = JumpMath.GravityStep(up, _s.MaxFall, _s.CoreGravity, _s.HalfGravThreshold, holds, Dt);
                if (holdTimer > 0f)
                {
                    if (holds) up = JumpMath.HoldStep(up, hold);
                    else holdTimer = 0f;
                }
                holdTimer -= Dt;
                if (holdTimer < 1e-4f) holdTimer = 0f;
                y += up * Dt;
                if (y > apex) { apex = y; apexTime = i * Dt; }
            }
            return (apex, apexTime);
        }

        [Test]
        // 60 Hz'de hız konumdan önce güncellenir (Celeste de böyle): sürekli formülün 4.0'ından ~0.18 alçak.
        public void H1_FullJump_IsAboutFourUnits_ApexInAboutPoint35s()
        {
            var (apex, time) = SimulateJump(false, true);
            Assert.AreEqual(3.82f, apex, 0.05f);
            Assert.AreEqual(0.333f, time, 0.02f);
        }

        [Test]
        public void H1_TapAndHold_GiveTheSameJump()
        {
            Assert.AreEqual(SimulateJump(false, true).apex, SimulateJump(false, false).apex, 1e-5f);
        }

        [Test]
        public void H1_ShortHop_ReleasedIsLower_HeldIsTheSame()
        {
            float full = SimulateJump(false, true).apex;
            Assert.AreEqual(full, SimulateJump(true, true).apex, 1e-5f);
            Assert.Less(SimulateJump(true, false).apex, full * 0.5f);
        }

        [Test]
        public void H2_HalfGravityOnlyNearApex()
        {
            float g = _s.CoreGravity, t = _s.HalfGravThreshold;
            Assert.AreEqual(10f - g * Dt, JumpMath.GravityStep(10f, _s.MaxFall, g, t, true, Dt), 1e-4f);
            Assert.AreEqual(2f - g * 0.5f * Dt, JumpMath.GravityStep(2f, _s.MaxFall, g, t, true, Dt), 1e-4f);
            Assert.AreEqual(2f - g * Dt, JumpMath.GravityStep(2f, _s.MaxFall, g, t, false, Dt), 1e-4f,
                "kısa zıplamada tuş bırakılınca tepe yarım yerçekimi yok");
        }

        [Test]
        public void H2_FallSpeedSettlesAtMaxFall()
        {
            float up = 0f;
            for (int i = 0; i < 120; i++) up = JumpMath.GravityStep(up, _s.MaxFall, _s.CoreGravity, _s.HalfGravThreshold, true, Dt);
            Assert.AreEqual(-_s.MaxFall, up, 1e-4f);
        }

        [Test]
        public void K6_FastFall_OnlyAfterNormalMaxFall_ThenReturns()
        {
            float mf = _s.MaxFall;
            Assert.AreEqual(mf, JumpMath.MaxFallStep(mf, true, -mf * 0.5f, mf, _s.FastMaxFall, _s.FastMaxAccel, Dt), 1e-4f,
                "normal sınıra varmadan hızlı düşüş başlamaz");

            float current = mf, up = -mf;
            for (int i = 0; i < 120; i++)
            {
                current = JumpMath.MaxFallStep(current, true, up, mf, _s.FastMaxFall, _s.FastMaxAccel, Dt);
                up = JumpMath.GravityStep(up, current, _s.CoreGravity, _s.HalfGravThreshold, true, Dt);
            }
            Assert.AreEqual(-_s.FastMaxFall, up, 1e-3f);

            for (int i = 0; i < 120; i++)
            {
                current = JumpMath.MaxFallStep(current, false, up, mf, _s.FastMaxFall, _s.FastMaxAccel, Dt);
                up = JumpMath.GravityStep(up, current, _s.CoreGravity, _s.HalfGravThreshold, true, Dt);
            }
            Assert.AreEqual(-mf, up, 1e-3f, "stick bırakınca normal sınıra döner");
        }

        [TestCase(3f, 1, 8.714286f)]
        [TestCase(3f, -1, -2.714286f)]
        [TestCase(3f, 0, 3f)]
        public void K5_JumpAddsHBoostInStickDirection(float vx, int moveX, float expected) =>
            Assert.AreEqual(expected, JumpMath.HBoost(vx, moveX, _s.JumpHBoost), 1e-3f);
    }
}
