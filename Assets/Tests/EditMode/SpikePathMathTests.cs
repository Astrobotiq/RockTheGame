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
    }
}
