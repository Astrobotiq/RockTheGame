using New_Scripts.Animation;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class HazardEffectMathTests
    {
        [Test]
        public void ScaleDelay_GrowsFromTheMiddleRowOfTheSweep()
        {
            // Studyo: q = b - |j - 6| * 0.12, pul satirlari 4..8, q cevirme suresi biriminde.
            Assert.AreEqual(0f, HazardFxMath.ScaleDelay(6, 4, 8, 0.22f), 1e-5f);
            Assert.AreEqual(2f * 0.12f * 0.22f, HazardFxMath.ScaleDelay(4, 4, 8, 0.22f), 1e-5f);
            Assert.AreEqual(0.12f * 0.22f, HazardFxMath.ScaleDelay(7, 4, 8, 0.22f), 1e-5f);
        }

        [Test]
        public void Loosen_OuterFrameNeverMoves_InnerFramesDo()
        {
            Assert.AreEqual(1f, HazardFxMath.LoosenScale(0, 0.1f, 0.2f, 0.75f));
            Assert.AreEqual(1f, HazardFxMath.LoosenScale(2, 0f, 0.2f, 0.75f), 1e-5f);
            Assert.AreNotEqual(1f, HazardFxMath.LoosenScale(2, 0.1f, 0.2f, 0.75f));
        }

        [Test]
        public void Frames_FlyAwayFromTheirSide_AndShrinkToNothing()
        {
            HazardFxMath.FramePose(3, 0, 1.5f, 0.3f, 0.5f, 0.75f, 1f, out Vector2 right, out _, out float mid);
            HazardFxMath.FramePose(0, 1, -1.5f, 0.3f, 0.5f, 0.75f, 1f, out Vector2 left, out _, out _);
            HazardFxMath.FramePose(0, 1, -1.5f, 0.5f, 0.5f, 0.75f, 1f, out _, out _, out float end);
            Assert.Greater(right.x, 0f);
            Assert.Less(left.x, 0f);
            Assert.AreEqual(1f, mid);
            Assert.AreEqual(0f, end, 1e-5f);
        }

        [Test]
        public void Paint_MatchesStudioNumbers()
        {
            // Ölüm noktasında: hızlıca 0,62'ye çıkar, sonunda %40'ı kalır; 1,7 birimden uzakta daha kısa.
            Assert.AreEqual(0f, HazardFxMath.PaintHeight(0f, 0f), 1e-4f);
            Assert.AreEqual(0.62f, HazardFxMath.PaintHeight(0.5f, 0f), 1e-4f);
            Assert.AreEqual(0.62f * 0.4f, HazardFxMath.PaintHeight(1f, 0f), 1e-4f);
            Assert.Less(HazardFxMath.PaintHeight(0.5f, 1.7f), HazardFxMath.PaintHeight(0.5f, 0.5f));
        }

        [Test]
        public void Tear_OpensFromNothing_PinchedAtEnds_ClosesToFortyPercent()
        {
            Assert.AreEqual(0f, HazardFxMath.TearHeight(5, 24, 0f, 1f), 1e-5f);
            Assert.AreEqual(0f, HazardFxMath.TearHeight(0, 24, 0.6f, 1f), 1e-5f);
            Assert.AreEqual(0f, HazardFxMath.TearHeight(24, 24, 0.6f, 1f), 1e-5f);
            float open = HazardFxMath.TearHeight(5, 24, 1f, 1f);
            Assert.Greater(open, 0.29f);
            Assert.AreEqual(open * 0.4f, HazardFxMath.TearHeight(5, 24, 1.5f, 1f), 1e-5f);
        }

        [Test]
        public void TrapSpikes_StayDownThenReachFullAtKillTime()
        {
            Assert.AreEqual(0f, HazardFxMath.TrapSpikeRise(0.45f), 1e-5f);
            Assert.AreEqual(1f, HazardFxMath.TrapSpikeRise(1f), 1e-5f);
        }
    }
}
