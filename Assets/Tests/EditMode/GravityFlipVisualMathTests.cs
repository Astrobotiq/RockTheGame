using New_Scripts.Player.Visual;
using NUnit.Framework;

namespace RockTheGame.Tests
{
    /// <summary>Yercekimi taklasinin aci mantigi (docs/yercekimi-alani-plani.md GF7). Aci [0, 360), +yon = saat yonunun tersi.</summary>
    public class GravityFlipVisualMathTests
    {
        private const float Duration = 0.15f;

        private static float Run(float angle, float target, int direction, float seconds)
        {
            const float dt = 0.005f;
            for (float t = 0f; t < seconds - 1e-4f; t += dt)
                angle = GravityFlipVisualMath.Step(angle, target, direction, dt, Duration);
            return angle;
        }

        [Test]
        public void HalfTurn_TakesDuration()
        {
            Assert.That(Run(0f, 180f, 1, Duration * 0.5f), Is.EqualTo(90f).Within(0.5f));
            Assert.That(Run(0f, 180f, 1, Duration + 0.01f), Is.EqualTo(180f).Within(0.01f));
        }

        [Test]
        public void ClockwiseGoesThroughTheOtherSide()
        {
            Assert.That(Run(0f, 180f, -1, Duration * 0.5f), Is.EqualTo(270f).Within(0.5f));
            Assert.That(Run(0f, 180f, -1, Duration + 0.01f), Is.EqualTo(180f).Within(0.01f));
        }

        [Test]
        public void ReversedHalfway_GoesBackFromWhereItIs()
        {
            float angle = Run(0f, 180f, -1, Duration * 0.5f);
            int direction = GravityFlipVisualMath.ChooseDirection(atRest: false, moveSign: 1, previousDirection: -1);

            Assert.AreEqual(1, direction);
            angle = Run(angle, 0f, direction, Duration * 0.2f);
            Assert.That(angle, Is.EqualTo(306f).Within(0.5f));
            Assert.That(Run(angle, 0f, direction, Duration), Is.EqualTo(0f).Within(0.01f));
        }

        [Test]
        public void AtTarget_StaysPut()
        {
            Assert.AreEqual(180f, GravityFlipVisualMath.Step(180f, 180f, 1, 0.02f, Duration));
            Assert.AreEqual(0f, GravityFlipVisualMath.Step(0f, 0f, -1, 0.02f, Duration));
        }

        [Test]
        public void ZeroDuration_Snaps() =>
            Assert.AreEqual(180f, GravityFlipVisualMath.Step(0f, 180f, 1, 0.02f, 0f));

        [Test]
        public void FromRest_TumblesTowardsMovement()
        {
            // Saga giderken ileri takla saat yonunde (-1), sola giderken tersine.
            Assert.AreEqual(-1, GravityFlipVisualMath.ChooseDirection(true, 1, 1));
            Assert.AreEqual(1, GravityFlipVisualMath.ChooseDirection(true, -1, 1));
        }

        [Test]
        public void Flip_WaitsForSettleTime()
        {
            Assert.IsFalse(GravityFlipVisualMath.ShouldStartFlip(-1, 1, 0.03f, 0.06f));
            Assert.IsTrue(GravityFlipVisualMath.ShouldStartFlip(-1, 1, 0.06f, 0.06f));
        }

        [Test]
        public void Flip_NothingHappensWhenDirectionReturnsInTime()
        {
            // Yon 0.03 sn sonra eski haline dondu: gercek yon gosterilenle ayni, sure ne olursa olsun takla yok.
            Assert.IsFalse(GravityFlipVisualMath.ShouldStartFlip(1, 1, 5f, 0.06f));
        }

        [Test]
        public void Flip_ZeroSettleTime_StartsImmediately() =>
            Assert.IsTrue(GravityFlipVisualMath.ShouldStartFlip(-1, 1, 0f, 0f));
    }
}
