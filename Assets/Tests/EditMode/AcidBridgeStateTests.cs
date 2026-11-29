using New_Scripts.Death;
using NUnit.Framework;

namespace RockTheGame.Tests
{
    public class AcidBridgeStateTests
    {
        private static AcidBridgeState.Params P => new AcidBridgeState.Params
        {
            start = 0.7f,
            restLength = 0.5f,
            neckWidth = 0.5f,
            breakWidth = 0.25f,
            growTime = 0.1f,
            maxStep = 1.5f
        };

        private const float Dt = 0.02f;

        [Test]
        public void NeckWidth_ThinsAsTheBridgeStretches()
        {
            float previous = float.MaxValue;
            for (float length = 0.5f; length <= 3f; length += 0.25f)
            {
                float w = AcidImpactMath.BridgeNeckWidth(length, 0.5f, 0.5f);
                Assert.That(w, Is.LessThan(previous), $"length={length}");
                previous = w;
            }
        }

        [Test]
        public void NeckWidth_IsFullAtOrBelowRestLength_AndHalvesAtFourTimesIt()
        {
            Assert.That(AcidImpactMath.BridgeNeckWidth(0.1f, 0.5f, 0.5f), Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(AcidImpactMath.BridgeNeckWidth(2f, 0.5f, 0.5f), Is.EqualTo(0.25f).Within(1e-5f));
        }

        [Test]
        public void StaysClosedBelowStartStrength()
        {
            var state = new AcidBridgeState();
            Assert.That(state.Tick(0.69f, 1.1f, Dt, P), Is.EqualTo(AcidBridgeState.Event.None));
            Assert.That(state.IsOpen, Is.False);
        }

        [Test]
        public void Opens_AndNeckGrowsFromZero()
        {
            var state = new AcidBridgeState();
            state.Tick(0.8f, 0.5f, Dt, P);
            Assert.That(state.IsOpen, Is.True);
            float first = state.Neck;
            Assert.That(first, Is.LessThan(0.5f));
            for (int i = 0; i < 10; i++) state.Tick(0.8f, 0.5f, Dt, P);
            Assert.That(state.Neck, Is.EqualTo(0.5f).Within(1e-4f));
        }

        [Test]
        public void ZeroDeltaTime_FreezesNeckGrowth()
        {
            var state = new AcidBridgeState();
            state.Tick(0.8f, 0.5f, Dt, P);
            float neck = state.Neck;
            for (int i = 0; i < 10; i++) state.Tick(0.8f, 0.5f, 0f, P);
            Assert.That(state.Neck, Is.EqualTo(neck).Within(1e-5f));
        }

        [Test]
        public void BreaksOnceWhenStretchedPastBreakWidth_EvenBelowStartStrength()
        {
            var state = new AcidBridgeState();
            state.Tick(0.8f, 1f, Dt, P);
            int breaks = 0;
            for (float length = 1f; length <= 3f; length += 0.1f)
                if (state.Tick(0.1f, length, Dt, P) == AcidBridgeState.Event.Broke) breaks++;
            Assert.That(breaks, Is.EqualTo(1));
            Assert.That(state.IsOpen, Is.False);
        }

        [Test]
        public void DoesNotReopenUntilStrengthDropsBelowStart()
        {
            var state = new AcidBridgeState();
            state.Tick(0.8f, 1f, Dt, P);
            state.Tick(0.8f, 2.2f, Dt, P);   // kopar
            state.Tick(0.8f, 1f, Dt, P);
            Assert.That(state.IsOpen, Is.False);
            state.Tick(0.2f, 2f, Dt, P);
            state.Tick(0.8f, 1f, Dt, P);
            Assert.That(state.IsOpen, Is.True);
        }

        [Test]
        public void TeleportSizedJump_ClosesSilently()
        {
            var state = new AcidBridgeState();
            state.Tick(0.8f, 0.5f, Dt, P);
            Assert.That(state.Tick(0f, 6f, Dt, P), Is.EqualTo(AcidBridgeState.Event.None));
            Assert.That(state.IsOpen, Is.False);
        }

        [Test]
        public void Reset_ClosesWithoutBreaking()
        {
            var state = new AcidBridgeState();
            state.Tick(0.8f, 1f, Dt, P);
            state.Reset();
            Assert.That(state.IsOpen, Is.False);
            Assert.That(state.Neck, Is.EqualTo(0f));
            Assert.That(state.Tick(0.1f, 2.2f, Dt, P), Is.EqualTo(AcidBridgeState.Event.None));
        }
    }
}
