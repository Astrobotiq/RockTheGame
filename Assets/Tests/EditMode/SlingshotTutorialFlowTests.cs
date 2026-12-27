using New_Scripts.Tutorial;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    /// <summary>Oda 10 sapan tutorial'ının saf akışı (docs/systems/slingshot-tutorial.md): N1'de durma, sütundan sonrası serbest.</summary>
    public class SlingshotTutorialFlowTests
    {
        private const float Dt = 0.01f;

        private SlingshotTutorialSettingsSO _settings;
        private SlingshotTutorialFlow _flow;

        [SetUp]
        public void SetUp()
        {
            _settings = ScriptableObject.CreateInstance<SlingshotTutorialSettingsSO>();
            _flow = new SlingshotTutorialFlow(_settings);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_settings);

        private static SlingshotTutorialInput Air1(float v = 2f) => new SlingshotTutorialInput
        {
            IsAirborne = true, CanSlingshot = true, Node1Reachable = true, VelocityAlongGravity = v, UnscaledDt = Dt
        };

        private static SlingshotTutorialInput Sling(bool node2 = false) => new SlingshotTutorialInput
        {
            InSlingshot = true, Node2Reachable = node2, CanSlingshot = true, UnscaledDt = Dt
        };

        private static SlingshotTutorialInput Ground() => new SlingshotTutorialInput { IsOnGround = true, CanSlingshot = true, UnscaledDt = Dt };

        private static SlingshotTutorialInput Flight() => new SlingshotTutorialInput { IsAirborne = true, UnscaledDt = Dt };

        private static SlingshotTutorialInput Dash() => new SlingshotTutorialInput { IsDashing = true, UnscaledDt = Dt };

        private void Tick(SlingshotTutorialInput input, int times = 1)
        {
            for (int i = 0; i < times; i++) _flow.Tick(input);
        }

        private int TicksFor(float seconds) => Mathf.CeilToInt(seconds / Dt) + 2;

        private void ToHold1()
        {
            Tick(Air1());
            Tick(Air1(-0.1f), TicksFor(_settings.RampInDuration));
        }

        private void ToWait2()
        {
            ToHold1();
            Tick(Sling());
            Tick(Ground());
        }

        private void ToSling2()
        {
            ToWait2();
            Tick(Sling(node2: true));
        }

        private void AssertFree(SlingshotTutorialStep step)
        {
            Assert.AreEqual(step, _flow.Step);
            Assert.IsFalse(_flow.IsControllingTime);
            Assert.AreEqual(1f, _flow.TargetTimeScale);
        }

        // ---- N1 ----

        [Test]
        public void StartsWaiting_WithTimeFree()
        {
            Assert.AreEqual(SlingshotTutorialStep.Wait1, _flow.Step);
            Assert.IsFalse(_flow.IsControllingTime);
            Assert.AreEqual(1f, _flow.TargetTimeScale);
        }

        [Test]
        public void Wait1_OnGround_DoesNotStart()
        {
            Tick(Ground(), 20);
            Assert.AreEqual(SlingshotTutorialStep.Wait1, _flow.Step);
        }

        [Test]
        public void Wait1_AirborneNode1InReach_StartsSlowing()
        {
            Tick(Air1());
            Assert.AreEqual(SlingshotTutorialStep.Slow1, _flow.Step);
            Assert.IsTrue(_flow.IsControllingTime);
        }

        [Test]
        public void Wait1_NoChargeOrAnchored_DoesNotStart()
        {
            var noCharge = Air1(); noCharge.CanSlingshot = false;
            Tick(noCharge, 10);
            var anchored = Air1(); anchored.HasAnyAnchor = true;
            Tick(anchored, 10);
            Assert.AreEqual(SlingshotTutorialStep.Wait1, _flow.Step);
        }

        [Test]
        public void Slow1_StillRising_KeepsSlowing_TimeFallsTowardSlowScale()
        {
            Tick(Air1());
            Tick(Air1(), TicksFor(_settings.RampInDuration * 2f));
            Assert.AreEqual(SlingshotTutorialStep.Slow1, _flow.Step, "Tepeye varmadan durmaz");
            Assert.AreEqual(_settings.SlowScale, _flow.TargetTimeScale, 1e-4f);
        }

        [Test]
        public void Slow1_AtApexAfterRamp_Holds_WithTimeAtHoldScale()
        {
            ToHold1();
            Assert.AreEqual(SlingshotTutorialStep.Hold1, _flow.Step);
            Assert.AreEqual(_settings.HoldScale, _flow.TargetTimeScale);
        }

        [Test]
        public void Slow1_Landing_ReturnsToWait_TimeFreeAtOnce()
        {
            Tick(Air1());
            Tick(Ground());
            Assert.AreEqual(SlingshotTutorialStep.Wait1, _flow.Step);
            Assert.IsFalse(_flow.IsControllingTime);
            Assert.AreEqual(1f, _flow.TargetTimeScale);
        }

        [Test]
        public void Hold1_NodeOutOfReach_ReleasesTime()
        {
            ToHold1();
            var i = Air1(-0.1f); i.Node1Reachable = false;
            Tick(i);
            Assert.AreEqual(SlingshotTutorialStep.Wait1, _flow.Step);
            Assert.AreEqual(1f, _flow.TargetTimeScale);
        }

        [Test]
        public void Hold1_SingleArmSwing_KeepsHolding()
        {
            ToHold1();
            Tick(new SlingshotTutorialInput { HasAnyAnchor = true, AnchoredToNode = true, CanSlingshot = true, UnscaledDt = Dt }, 30);
            Assert.AreEqual(SlingshotTutorialStep.Hold1, _flow.Step);
            Assert.AreEqual(_settings.HoldScale, _flow.TargetTimeScale);
        }

        [Test]
        public void Hold1_Slingshot_ReleasesTimeAtOnce()
        {
            ToHold1();
            Tick(Sling());
            Assert.AreEqual(SlingshotTutorialStep.Sling1, _flow.Step);
            Assert.IsFalse(_flow.IsControllingTime);
            Assert.AreEqual(1f, _flow.TargetTimeScale);
        }

        [Test]
        public void Sling1_WaitsInFlight_ThenLandingMovesToWait2()
        {
            ToHold1();
            Tick(Sling());
            Tick(Flight(), 5);
            Assert.AreEqual(SlingshotTutorialStep.Sling1, _flow.Step);
            Tick(Ground());
            Assert.AreEqual(SlingshotTutorialStep.Wait2, _flow.Step);
        }

        // ---- N2: ipucusuz ----

        [Test]
        public void Wait2_SlingshotAtNode2_NoHold_TimeStaysFree()
        {
            ToWait2();
            Tick(Air1(-0.1f), 50); // N1 artık menzilde sayılsa da Wait2 durmaz
            Assert.AreEqual(SlingshotTutorialStep.Wait2, _flow.Step);
            Tick(Sling(node2: true));
            Assert.AreEqual(SlingshotTutorialStep.Sling2, _flow.Step);
            Assert.AreEqual(1f, _flow.TargetTimeScale);
            Assert.IsFalse(_flow.IsControllingTime);
        }

        [Test]
        public void Wait1_SlingshotAtNode2_SkippingNode1_GoesToSling2()
        {
            Tick(Sling(node2: true));
            Assert.AreEqual(SlingshotTutorialStep.Sling2, _flow.Step);
        }

        [Test]
        public void Sling2_Landing_BackToWait2()
        {
            ToWait2();
            Tick(Sling(node2: true));
            Tick(Ground());
            Assert.AreEqual(SlingshotTutorialStep.Wait2, _flow.Step);
        }

        // ---- Kelebek ve N3: durma yok ----

        [Test]
        public void SecondPart_FlightDashAndNode3_NeverHoldsTime()
        {
            ToSling2();
            for (int i = 0; i < 60; i++) { Tick(Flight()); AssertFree(SlingshotTutorialStep.Sling2); }
            for (int i = 0; i < 15; i++) { Tick(Dash()); AssertFree(SlingshotTutorialStep.Dashing); }
            for (int i = 0; i < 60; i++) { Tick(Flight()); AssertFree(SlingshotTutorialStep.Wait2); }
            Tick(Sling()); // N3 sapanı
            AssertFree(SlingshotTutorialStep.Wait2);
        }

        [Test]
        public void SecondPart_CanBeRepeated()
        {
            ToSling2();
            Tick(Dash());
            Tick(Ground());
            Tick(Sling(node2: true));
            AssertFree(SlingshotTutorialStep.Sling2);
        }

        // ---- Ölüm, pause ----

        [Test]
        public void Reset_BeforeColumn_StartsFromWait1()
        {
            ToHold1();
            _flow.Reset();
            Assert.AreEqual(SlingshotTutorialStep.Wait1, _flow.Step);
            Assert.AreEqual(1f, _flow.TargetTimeScale);
            Assert.IsFalse(_flow.IsControllingTime);
        }

        [Test]
        public void Reset_AfterReachingColumn_StartsFromWait2()
        {
            ToSling2();
            _flow.Reset();
            Assert.AreEqual(SlingshotTutorialStep.Wait2, _flow.Step);
            Assert.AreEqual(1f, _flow.TargetTimeScale);
            Assert.IsFalse(_flow.IsControllingTime);
        }

        [Test]
        public void Paused_NothingAdvances()
        {
            ToHold1();
            var paused = Air1(-0.1f); paused.Paused = true; paused.InSlingshot = true;
            Tick(paused, 50);
            Assert.AreEqual(SlingshotTutorialStep.Hold1, _flow.Step);
        }
    }
}
