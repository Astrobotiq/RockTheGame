using New_Scripts.Player;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests.EditMode
{
    /// <summary>Duvar kayması kuralı (bozulmamali-davranislar.md W11).</summary>
    public class WallSlideMathTests
    {
        private const float StartMax = 2.857f, MaxFall = 22.857f, SlideTime = 1.2f, Dt = 1f / 60f;

        [Test]
        public void Slides_OnlyWhenPushingTowardWall_NotRising_NotFastFalling_TimeLeft()
        {
            Assert.IsTrue(WallSlideMath.ShouldSlide(-3f, 1, false, true, 1f));
            Assert.IsTrue(WallSlideMath.ShouldSlide(0f, -1, false, true, 1f), "duran oyuncu da kayar");
            Assert.IsFalse(WallSlideMath.ShouldSlide(-3f, 0, false, true, 1f), "stick boş");
            Assert.IsFalse(WallSlideMath.ShouldSlide(-3f, 1, false, false, 1f), "o yönde duvar yok");
            Assert.IsFalse(WallSlideMath.ShouldSlide(2f, 1, false, true, 1f), "yükselirken kayma yok");
            Assert.IsFalse(WallSlideMath.ShouldSlide(-3f, 1, true, true, 1f), "stick aşağı: hızlı düşüş");
            Assert.IsFalse(WallSlideMath.ShouldSlide(-3f, 1, false, true, 0f), "süre bitti");
        }

        [Test]
        public void MaxFall_StartsSlow_OpensToNormalFall()
        {
            Assert.AreEqual(StartMax, WallSlideMath.MaxFall(SlideTime, SlideTime, StartMax, MaxFall), 1e-4f);
            Assert.AreEqual((StartMax + MaxFall) * 0.5f, WallSlideMath.MaxFall(SlideTime * 0.5f, SlideTime, StartMax, MaxFall), 1e-4f);
            Assert.AreEqual(MaxFall, WallSlideMath.MaxFall(0f, SlideTime, StartMax, MaxFall), 1e-4f);
        }

        [Test]
        public void W11_NeverForcedOff_SpeedRisesSmoothlyToMaxFall()
        {
            // NormalState sırası: sınır hesaplanır, yerçekimi uygulanır, süre azalır.
            float up = 0f, timer = SlideTime, previousLimit = 0f;
            for (int i = 0; i < 120; i++)
            {
                float limit = WallSlideMath.MaxFall(timer, SlideTime, StartMax, MaxFall);
                Assert.GreaterOrEqual(limit, previousLimit - 1e-4f, "sınır hiç daralmaz");
                previousLimit = limit;
                up = JumpMath.GravityStep(up, limit, 128.571f, 5.714f, true, Dt);
                Assert.GreaterOrEqual(up, -limit - 1e-3f, $"adım {i}: kayma sınırını aşmamalı");
                timer = Mathf.Max(0f, timer - Dt);
            }
            Assert.AreEqual(-MaxFall, up, 0.5f, "süre bitince normal düşüş");
        }
    }
}
