using New_Scripts.Collectible;
using New_Scripts.Player;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    /// <summary>Peri/kavanoz titreşim hesapları (docs/peri-kavanoz-etkilesim-ses-plani.md C1).</summary>
    public class FairyVibrationTests
    {
        [Test]
        public void ImpactScale_FullNear_ZeroFar_LinearBetween()
        {
            Assert.That(FairyVibrationSettingsSO.ImpactScale(1f, 3f, 10f), Is.EqualTo(1f));
            Assert.That(FairyVibrationSettingsSO.ImpactScale(6.5f, 3f, 10f), Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(FairyVibrationSettingsSO.ImpactScale(10f, 3f, 10f), Is.EqualTo(0f));
            Assert.That(FairyVibrationSettingsSO.ImpactScale(25f, 3f, 10f), Is.EqualTo(0f));
        }

        [Test]
        public void Scaled_MultipliesBothMotors_AndKeepsOriginal()
        {
            var p = new RumbleProfile
            {
                duration = 0.14f,
                leftMotorCurve = new AnimationCurve(new Keyframe(0f, 0.4f, 0f, -0.4f), new Keyframe(1f, 0f)),
                rightMotorCurve = AnimationCurve.Constant(0f, 1f, 0.2f)
            };
            RumbleProfile half = FairyVibrationSettingsSO.Scaled(p, 0.5f);
            Assert.That(half.duration, Is.EqualTo(0.14f));
            Assert.That(half.leftMotorCurve.Evaluate(0f), Is.EqualTo(0.2f).Within(1e-5f));
            Assert.That(half.rightMotorCurve.Evaluate(0.5f), Is.EqualTo(0.1f).Within(1e-5f));
            Assert.That(p.leftMotorCurve.Evaluate(0f), Is.EqualTo(0.4f).Within(1e-5f), "Asıl profil değişmemeli");
        }
    }
}
