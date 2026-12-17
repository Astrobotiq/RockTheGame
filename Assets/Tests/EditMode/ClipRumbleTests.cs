using New_Scripts.Dev.Clip;
using NUnit.Framework;

namespace RockTheGame.Tests
{
    public class ClipRumbleTests
    {
        [Test] public void SinglePulse_FullStrengthAtStart_ZeroAfter()
        {
            var p = ClipRumble.Pulses(0.6f, (0f, 0.12f));
            Assert.AreEqual(0.12f, p.duration, 1e-5f);
            Assert.AreEqual(0.6f, p.leftMotorCurve.Evaluate(0f), 1e-4f);
            Assert.AreEqual(0.6f, p.leftMotorCurve.Evaluate(0.5f), 1e-4f);
        }

        [Test] public void TwoPulses_GapIsSilent()
        {
            var p = ClipRumble.Pulses(0.5f, (0f, 0.06f), (0.14f, 0.06f));
            Assert.AreEqual(0.2f, p.duration, 1e-5f);
            Assert.AreEqual(0.5f, p.leftMotorCurve.Evaluate(0.15f), 1e-3f); // ilk vuruşun ortası (0.03/0.2)
            Assert.AreEqual(0f, p.leftMotorCurve.Evaluate(0.5f), 1e-3f);    // boşluk (0.1 sn)
            Assert.AreEqual(0.5f, p.leftMotorCurve.Evaluate(0.85f), 1e-3f); // ikinci vuruş
        }

        [Test] public void ThreePulses_ErrorProfile()
        {
            var p = ClipRumble.Pulses(0.8f, (0f, 0.05f), (0.1f, 0.05f), (0.2f, 0.05f));
            Assert.AreEqual(0.25f, p.duration, 1e-5f);
            Assert.AreEqual(0f, p.leftMotorCurve.Evaluate(0.3f), 1e-3f);  // 0.075 sn: ilk iki vuruşun arası
            Assert.AreEqual(0.8f, p.leftMotorCurve.Evaluate(0.5f), 1e-3f); // 0.125 sn: ikinci vuruş
        }
    }
}
