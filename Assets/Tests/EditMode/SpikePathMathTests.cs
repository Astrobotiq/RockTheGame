using System.Collections.Generic;
using New_Scripts.Death;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Utils;

namespace RockTheGame.Tests
{
    public class SpikePathMathTests
    {
        [Test]
        public void Oval_PolarAngle_HitsAxes()
        {
            Assert.That(SpikePathMath.OvalPointAtPolarAngle(3f, 2f, 0f), Is.EqualTo(new Vector2(3f, 0f)).Using(Vector2EqualityComparer.Instance));
            Assert.That(SpikePathMath.OvalPointAtPolarAngle(3f, 2f, 90f).y, Is.EqualTo(2f).Within(1e-4f));

            // Kutupsal açı, parametrik değil
            var p = SpikePathMath.OvalPointAtPolarAngle(3f, 2f, 45f);
            Assert.That(Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg, Is.EqualTo(45f).Within(1e-3f));
        }

        [Test]
        public void RoundedBox_PolarAngle_OnEdgesAndCorner()
        {
            var hs = new Vector2(4f, 2f);
            Assert.That(SpikePathMath.RoundedBoxPointAtPolarAngle(hs, 1f, 0f).x, Is.EqualTo(4f).Within(1e-4f));
            Assert.That(SpikePathMath.RoundedBoxPointAtPolarAngle(hs, 1f, 90f).y, Is.EqualTo(2f).Within(1e-4f));

            // Köşe merkezi (3,1); 24.7259° ışını köşe yayının ortasından geçer (45° üst kenarı keser)
            var c = SpikePathMath.RoundedBoxPointAtPolarAngle(hs, 1f, 24.7259f) - new Vector2(3f, 1f);
            Assert.That(c.magnitude, Is.EqualTo(1f).Within(1e-3f));
        }

        [Test]
        public void Circle_FullSweep_LengthIsTwoPiR()
        {
            var s = SpikePathMath.SampleAngles(SpikePathShape.Arc, new Vector2(3f, 3f), 0f, 0f, 360f);
            Assert.That(s[s.Count - 1].S, Is.EqualTo(2f * Mathf.PI * 3f).Within(0.02f));
        }

        [Test]
        public void Samples_RespectStepLimits_AndNormalsPointOutward()
        {
            var s = SpikePathMath.SampleAngles(SpikePathShape.RoundedBox, new Vector2(4f, 2f), 1f, -30f, 200f);

            for (int i = 1; i < s.Count; i++)
                Assert.That(Vector2.Distance(s[i].Position, s[i - 1].Position), Is.LessThanOrEqualTo(SpikePathMath.MaxSegmentLength + 1e-4f));

            foreach (var p in s)
            {
                Assert.That(Vector2.Dot(p.Normal, p.Position), Is.GreaterThan(0f));
                Assert.That(Mathf.Abs(Vector2.Dot(p.Normal, p.Tangent)), Is.LessThan(1e-3f));
            }
        }

        [Test]
        public void ClampCornerRadius_Bounds()
        {
            Assert.That(SpikePathMath.ClampCornerRadius(new Vector2(4f, 2f), 0.1f, 0.5f), Is.EqualTo(0.5f));
            Assert.That(SpikePathMath.ClampCornerRadius(new Vector2(4f, 2f), 9f, 0.5f), Is.EqualTo(2f));
        }

        [Test]
        public void ClosedLoop_LastSampleRepeatsFirstWithFullLength()
        {
            var p = SpikePathMath.BuildSubPaths(SpikePathShape.Arc, new Vector2(3f, 3f), 0f, 0f, new List<Vector2>());
            Assert.That(p.Count, Is.EqualTo(1));
            Assert.That(p[0].Closed, Is.True);

            var a = p[0].Samples[0];
            var b = p[0].Samples[p[0].Samples.Count - 1];
            Assert.That(Vector2.Distance(a.Position, b.Position), Is.LessThan(1e-4f));
            Assert.That(b.S, Is.EqualTo(p[0].Length).Within(1e-5f));
        }

        [Test]
        public void ClosedLoop_SeamNormalIsNotSkewed()
        {
            var p = SpikePathMath.BuildSubPaths(SpikePathShape.Arc, new Vector2(3f, 3f), 0f, 0f, new List<Vector2>())[0];

            foreach (var seam in new[] { p.Samples[0], p.Samples[p.Samples.Count - 1] })
            {
                Assert.That(seam.Tangent, Is.EqualTo(Vector2.up).Using(new Vector2EqualityComparer(1e-3f)));
                Assert.That(seam.Normal, Is.EqualTo(Vector2.right).Using(new Vector2EqualityComparer(1e-3f)));
            }
        }

        [Test]
        public void RangeWrappingZero_IsSingle120DegreePath()
        {
            var p = SpikePathMath.BuildSubPaths(SpikePathShape.Arc, new Vector2(2f, 2f), 0f, 0f, new List<Vector2> { new Vector2(300f, 60f) });
            Assert.That(p.Count, Is.EqualTo(1));
            Assert.That(p[0].Length, Is.EqualTo(2f * Mathf.PI * 2f / 3f).Within(0.02f));
        }

        [Test]
        public void TwoRanges_TwoOpenPaths_EndsAtRangeAngles()
        {
            var p = SpikePathMath.BuildSubPaths(SpikePathShape.Arc, new Vector2(2f, 2f), 0f, 0f, new List<Vector2> { new Vector2(0f, 90f), new Vector2(180f, 270f) });
            Assert.That(p.Count, Is.EqualTo(2));
            Assert.That(p[1].Closed, Is.False);
            Assert.That(p[1].Samples[0].Position, Is.EqualTo(new Vector2(-2f, 0f)).Using(new Vector2EqualityComparer(1e-4f)));
        }

        [Test]
        public void Line_RangesInUnitsFromLeft()
        {
            var p = SpikePathMath.BuildSubPaths(SpikePathShape.Line, Vector2.zero, 0f, 10f, new List<Vector2> { new Vector2(1f, 4f) });
            Assert.That(p[0].Samples[0].Position.x, Is.EqualTo(-4f).Within(1e-5f));
            Assert.That(p[0].Length, Is.EqualTo(3f).Within(1e-5f));
            Assert.That(p[0].Samples[0].Normal, Is.EqualTo(Vector2.up));
        }

        [Test]
        public void Line_ReversedAndOverflowingRangesAreClamped()
        {
            Assert.That(SpikePathMath.TryClampLineRange(new Vector2(12f, 4f), 10f, out var r), Is.True);
            Assert.That(r, Is.EqualTo(new Vector2(4f, 10f)));
            Assert.That(SpikePathMath.TryClampLineRange(new Vector2(-3f, 2f), 10f, out r), Is.True);
            Assert.That(r, Is.EqualTo(new Vector2(0f, 2f)));
            Assert.That(SpikePathMath.TryClampLineRange(new Vector2(11f, 15f), 10f, out _), Is.False);

            // Hepsi geçersizse hiç yol yok: boş sonuç "tam çizgi"ye dönmemeli.
            var p = SpikePathMath.BuildSubPaths(SpikePathShape.Line, Vector2.zero, 0f, 10f, new List<Vector2> { new Vector2(11f, 15f), new Vector2(3f, 3f) });
            Assert.That(p, Is.Empty);
        }

        [Test]
        public void KillBand_Values()
        {
            // core .24, H .6, kf .35
            Assert.That(SpikePathMath.KillBand(SpikeDirection.Both, .24f, .6f, .35f), Is.EqualTo(new Vector2(0f, .33f)).Using(new Vector2EqualityComparer(1e-5f)));
            Assert.That(SpikePathMath.KillBand(SpikeDirection.Outward, .24f, .6f, .35f), Is.EqualTo(new Vector2(.105f, .225f)).Using(new Vector2EqualityComparer(1e-5f)));
            Assert.That(SpikePathMath.KillBand(SpikeDirection.Inward, .24f, .6f, .35f), Is.EqualTo(new Vector2(-.105f, .225f)).Using(new Vector2EqualityComparer(1e-5f)));
        }

        [Test]
        public void KillBand_StaysInsideDrawnSolidPart()
        {
            // Cömert bant: dışa uzanım ≤ gövde + H*kf (dikenlerin dibi)
            foreach (SpikeDirection d in System.Enum.GetValues(typeof(SpikeDirection)))
            {
                var b = SpikePathMath.KillBand(d, .24f, .6f, .2f);
                Assert.That(Mathf.Abs(b.x) + b.y, Is.LessThanOrEqualTo(.12f + .6f * .2f + 1e-5f));
            }
        }

        [Test]
        public void InnerSpikeHeight_ClampsOnSmallRadii()
        {
            // core .24, H .6, innerLimit = 0.9 * yarıçap
            Assert.That(SpikePathMath.InnerSpikeHeight(.6f, .24f, .9f * 3f), Is.EqualTo(.6f));
            Assert.That(SpikePathMath.InnerSpikeHeight(.6f, .24f, .9f * 1f), Is.EqualTo((.9f - .12f - .1f) / 1.4f).Within(1e-5f));
            Assert.That(SpikePathMath.InnerSpikeHeight(.6f, .24f, .9f * .2f), Is.EqualTo(0f));
            Assert.That(SpikePathMath.InnerSpikeHeight(.6f, .24f, float.PositiveInfinity), Is.EqualTo(.6f));
        }

        [Test]
        public void KillBand_Asymmetric_EqualHeightsMatchSymmetric()
        {
            foreach (SpikeDirection d in System.Enum.GetValues(typeof(SpikeDirection)))
                Assert.That(SpikePathMath.KillBand(d, .24f, .6f, .6f, .35f),
                    Is.EqualTo(SpikePathMath.KillBand(d, .24f, .6f, .35f)).Using(new Vector2EqualityComparer(1e-5f)));
        }

        [Test]
        public void KillBand_Asymmetric_StaysInsideShortenedSide()
        {
            const float core = .24f, hOut = .6f, hIn = .2f, kf = .35f;
            float outer = core * .5f + hOut * kf;
            float inner = core * .5f + hIn * kf;

            var both = SpikePathMath.KillBand(SpikeDirection.Both, core, hOut, hIn, kf);
            Assert.That(both.x + both.y, Is.EqualTo(outer).Within(1e-5f));
            Assert.That(both.y - both.x, Is.EqualTo(inner).Within(1e-5f));

            var inward = SpikePathMath.KillBand(SpikeDirection.Inward, core, hOut, hIn, kf);
            Assert.That(inward.y - inward.x, Is.EqualTo(inner).Within(1e-5f));

            Assert.That(SpikePathMath.KillBand(SpikeDirection.Outward, core, hOut, hIn, kf),
                Is.EqualTo(SpikePathMath.KillBand(SpikeDirection.Outward, core, hOut, kf)));
        }

        [Test]
        public void OffsetAndTrim_ShortensBothEnds()
        {
            var p = SpikePathMath.BuildSubPaths(SpikePathShape.Line, Vector2.zero, 0f, 10f, new List<Vector2>())[0];
            var pts = SpikePathMath.OffsetAndTrim(p, .5f, 1f);
            Assert.That(pts[0], Is.EqualTo(new Vector2(-4f, .5f)).Using(new Vector2EqualityComparer(1e-4f)));
            Assert.That(pts[pts.Count - 1].x, Is.EqualTo(4f).Within(1e-4f));
        }

        [Test]
        public void TrimLongerThanPath_ReturnsEmpty()
        {
            var p = SpikePathMath.BuildSubPaths(SpikePathShape.Line, Vector2.zero, 0f, 1f, new List<Vector2>())[0];
            Assert.That(SpikePathMath.OffsetAndTrim(p, 0f, .6f), Is.Empty);
        }

        [Test]
        public void SolveIncreasing_FindsRootInEitherDirection()
        {
            // Kök başlangıcın üstünde ve altında; hi döndüğü için sonuç kökün hemen üstünde, hedef asla aşılmaz.
            Assert.That(SpikePathMath.SolveIncreasing(x => x * x, 9f, 1f), Is.EqualTo(3f).Within(1e-3f));
            Assert.That(SpikePathMath.SolveIncreasing(x => x - 0.25f, 0f, 4f), Is.EqualTo(0.25f).Within(1e-3f));
            Assert.That(SpikePathMath.SolveIncreasing(x => x * x, 9f, 1f), Is.GreaterThanOrEqualTo(3f));
        }

        [Test]
        public void FitCenterline_KeepsGapToKillEdge()
        {
            // hedef 0.5, boşluk 1
            Assert.That(SpikePathMath.FitCenterline(.5f, 1f, SpikeDirection.Both, .24f, .6f, .35f), Is.EqualTo(1.83f).Within(1e-4f));
            Assert.That(SpikePathMath.FitCenterline(.5f, 1f, SpikeDirection.Outward, .24f, .6f, .35f), Is.EqualTo(1.62f).Within(1e-4f));
            Assert.That(SpikePathMath.FitCenterline(.5f, 1f, SpikeDirection.Inward, .24f, .6f, .35f), Is.EqualTo(1.83f).Within(1e-4f));
        }
    }
}
