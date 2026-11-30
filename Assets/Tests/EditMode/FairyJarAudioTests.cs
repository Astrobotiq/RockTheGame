using New_Scripts.Collectible;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    /// <summary>Kavanoz dokunma sesinin ses çarpanı (docs/peri-kavanoz-etkilesim-ses-plani.md B2).</summary>
    public class FairyJarAudioTests
    {
        private static readonly Vector2 Volume = new Vector2(0.6f, 0.9f);

        [Test]
        public void BelowMinSpeed_IsSilent()
        {
            Assert.That(FairyJarAudio.TouchVolume(1.4f, 1.5f, 10f, Volume), Is.EqualTo(0f));
        }

        [Test]
        public void AtMinSpeed_IsQuietest()
        {
            Assert.That(FairyJarAudio.TouchVolume(1.5f, 1.5f, 10f, Volume), Is.EqualTo(0.6f).Within(1e-5f));
        }

        [Test]
        public void AtAndAboveFullSpeed_IsLoudest()
        {
            Assert.That(FairyJarAudio.TouchVolume(10f, 1.5f, 10f, Volume), Is.EqualTo(0.9f).Within(1e-5f));
            Assert.That(FairyJarAudio.TouchVolume(30f, 1.5f, 10f, Volume), Is.EqualTo(0.9f).Within(1e-5f));
        }

        [Test]
        public void Between_IsMonotonic()
        {
            float a = FairyJarAudio.TouchVolume(3f, 1.5f, 10f, Volume);
            float b = FairyJarAudio.TouchVolume(6f, 1.5f, 10f, Volume);
            Assert.That(a, Is.LessThan(b));
        }

        [Test]
        public void Bead_SlowTurn_IsSilent_FastTurn_IsLoud()
        {
            Assert.That(FairyJarAudio.BeadVolume(0.2f, 0.35f, 3f), Is.EqualTo(0f));
            Assert.That(FairyJarAudio.BeadVolume(0.35f, 0.35f, 3f), Is.EqualTo(0.35f).Within(1e-5f));
            Assert.That(FairyJarAudio.BeadVolume(5f, 0.35f, 3f), Is.EqualTo(1f).Within(1e-5f));
        }

        [Test]
        public void Bead_ColorsCycle_AndLooseRopeIsHigher()
        {
            int[] semis = { -3, 0, 4 };
            Assert.That(FairyJarAudio.BeadSemitone(0, semis, false, 3), Is.EqualTo(-3));
            Assert.That(FairyJarAudio.BeadSemitone(1, semis, false, 3), Is.EqualTo(0));
            Assert.That(FairyJarAudio.BeadSemitone(2, semis, false, 3), Is.EqualTo(4));
            Assert.That(FairyJarAudio.BeadSemitone(3, semis, false, 3), Is.EqualTo(-3));
            Assert.That(FairyJarAudio.BeadSemitone(1, semis, true, 3), Is.EqualTo(3));
        }

        [Test]
        public void TurnTracker_ReportsPeakOnDirectionChange()
        {
            var t = new SwingTurnTracker();
            Assert.IsFalse(t.Step(0.5f, out _));
            Assert.IsFalse(t.Step(2f, out _));
            Assert.IsFalse(t.Step(1f, out _));
            Assert.IsTrue(t.Step(-0.3f, out float peak));
            Assert.That(peak, Is.EqualTo(2f));
            Assert.IsFalse(t.Step(-1.5f, out _));
            Assert.IsTrue(t.Step(0.1f, out peak));
            Assert.That(peak, Is.EqualTo(1.5f));
        }

        [Test]
        public void TurnTracker_ZeroVelocityIsNotATurn()
        {
            var t = new SwingTurnTracker();
            t.Step(1f, out _);
            Assert.IsFalse(t.Step(0f, out _));
            Assert.IsFalse(t.Step(0.5f, out _), "Duraklayıp aynı yöne devam etmek dönüş değil");
        }
    }
}
