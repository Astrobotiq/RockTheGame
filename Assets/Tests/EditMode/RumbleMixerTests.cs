using New_Scripts.Player;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    /// <summary>Üst üste binen titreşimler motor başına en büyüğü alarak birleşir; zayıf olan güçlüyü kesmez.</summary>
    public class RumbleMixerTests
    {
        private static RumbleProfile Flat(float duration, float left, float right) => new RumbleProfile
        {
            duration = duration,
            leftMotorCurve = AnimationCurve.Constant(0f, 1f, left),
            rightMotorCurve = AnimationCurve.Constant(0f, 1f, right)
        };

        [Test]
        public void WeakProfile_DoesNotCutStrongOne()
        {
            var m = new RumbleMixer();
            m.Add(Flat(0.15f, 1f, 1f));   // dash
            m.Add(Flat(0.05f, 0f, 0.15f)); // hafif tık
            m.Sample(0f, 0f, 0f, out float l, out float r);
            Assert.That(l, Is.EqualTo(1f));
            Assert.That(r, Is.EqualTo(1f));
        }

        [Test]
        public void EachMotor_TakesItsOwnMax()
        {
            var m = new RumbleMixer();
            m.Add(Flat(0.2f, 0.7f, 0.1f));
            m.Add(Flat(0.2f, 0.2f, 0.9f));
            m.Sample(0f, 0f, 0f, out float l, out float r);
            Assert.That(l, Is.EqualTo(0.7f).Within(1e-5f));
            Assert.That(r, Is.EqualTo(0.9f).Within(1e-5f));
        }

        [Test]
        public void FinishedProfiles_AreRemoved_LongerOneContinues()
        {
            var m = new RumbleMixer();
            m.Add(Flat(0.1f, 1f, 1f));
            m.Add(Flat(0.3f, 0.4f, 0.4f));
            m.Sample(0.12f, 0f, 0f, out _, out _);
            Assert.That(m.ActiveCount, Is.EqualTo(1));
            m.Sample(0.05f, 0f, 0f, out float l, out _);
            Assert.That(l, Is.EqualTo(0.4f).Within(1e-5f));
            m.Sample(0.5f, 0f, 0f, out _, out _);
            Assert.That(m.ActiveCount, Is.EqualTo(0));
        }

        [Test]
        public void ContinuousFloor_IsCombinedToo()
        {
            var m = new RumbleMixer();
            m.Add(Flat(0.1f, 0.1f, 0.1f));
            m.Sample(0f, 0.3f, 0f, out float l, out float r);
            Assert.That(l, Is.EqualTo(0.3f).Within(1e-5f));
            Assert.That(r, Is.EqualTo(0.1f).Within(1e-5f));
        }

        [Test]
        public void ZeroDuration_IsIgnored()
        {
            var m = new RumbleMixer();
            m.Add(Flat(0f, 1f, 1f));
            Assert.That(m.ActiveCount, Is.EqualTo(0));
        }
    }
}
