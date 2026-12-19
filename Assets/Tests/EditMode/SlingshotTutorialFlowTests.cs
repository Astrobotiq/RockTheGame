using New_Scripts.Tutorial;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    /// <summary>Oda 10 sapan tutorial'ının saf akışı (docs/systems/slingshot-tutorial.md): N1'de durma, N2 serbest, kelebekte durma.</summary>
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

        private static SlingshotTutorialInput Flight(float distance = 4f, bool flag = true) => new SlingshotTutorialInput
        {
            IsAirborne = true, InSlingshotFlight = flag, FairyDistance = distance, DashRange = 5f, UnscaledDt = Dt
        };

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

        private void ToFreeze3()
        {
            ToWait2();
            Tick(Sling(node2: true));
            Tick(Flight());
        }

        private void ToAimFairy()
        {
            ToFreeze3();
            Tick(new SlingshotTutorialInput { IsAirborne = true, UnscaledDt = Dt }, TicksFor(_settings.Freeze3Duration));
        }

        private SlingshotTutorialInput Aim() => new SlingshotTutorialInput { IsAirborne = true, AimedAtFairy = true, UnscaledDt = Dt };

        private void ToDashing()
        {
            ToAimFairy();
            Tick(new SlingshotTutorialInput { IsDashing = true, UnscaledDt = Dt });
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

        // ---- Kelebek ----

        [Test]
        public void Sling2_FlightStart_Freeze3_TimeRampsToHold()
        {
            ToFreeze3();
            Assert.AreEqual(SlingshotTutorialStep.Freeze3, _flow.Step);
            Assert.IsTrue(_flow.IsControllingTime);
            Tick(new SlingshotTutorialInput { IsAirborne = true, UnscaledDt = Dt }, TicksFor(_settings.Freeze3Duration) - 3);
            Assert.AreEqual(SlingshotTutorialStep.Freeze3, _flow.Step);
            Assert.Greater(_flow.TargetTimeScale, _settings.HoldScale);
        }

        private void ToSling2()
        {
            ToWait2();
            Tick(Sling(node2: true));
        }

        [Test]
        public void Sling2_FlightOutOfRange_TimeFlowsUntilInRange()
        {
            ToSling2();
            Tick(Flight(10f));
            Tick(Flight(8f));
            Assert.AreEqual(SlingshotTutorialStep.Sling2, _flow.Step);
            Assert.AreEqual(1f, _flow.TargetTimeScale);
            Tick(Flight(5f));
            Assert.AreEqual(SlingshotTutorialStep.Freeze3, _flow.Step);
        }

        [Test]
        public void Sling2_PassedClosestPointOutOfRange_Freezes()
        {
            ToSling2();
            Tick(Flight(9f));
            Tick(Flight(7f));
            Tick(Flight(7.1f));
            Assert.AreEqual(SlingshotTutorialStep.Sling2, _flow.Step, "Küçük oynama geçiş sayılmaz");
            Tick(Flight(7.5f));
            Assert.AreEqual(SlingshotTutorialStep.Freeze3, _flow.Step);
        }

        [Test]
        public void Sling2_FlightFlagDropsBeforeRange_StillFreezes()
        {
            ToSling2();
            Tick(Flight(9f));
            Tick(Flight(4.5f, flag: false));
            Assert.AreEqual(SlingshotTutorialStep.Freeze3, _flow.Step);
        }

        [Test]
        public void Sling2_InRangeBeforeFlight_DoesNotFreeze()
        {
            ToSling2();
            Tick(Flight(4f, flag: false));
            Assert.AreEqual(SlingshotTutorialStep.Sling2, _flow.Step);
        }

        [Test]
        public void Sling2_LandingBeforeRange_BackToWait2_NextFlightStartsFresh()
        {
            ToSling2();
            Tick(Flight(6f));
            Tick(Ground());
            Assert.AreEqual(SlingshotTutorialStep.Wait2, _flow.Step);
            Tick(Sling(node2: true));
            Tick(Flight(10f));
            Assert.AreEqual(SlingshotTutorialStep.Sling2, _flow.Step, "Önceki uçuşun en yakın noktası taşınmaz");
        }

        [Test]
        public void Sling2_DashBeforeFreeze_GoesToDashing()
        {
            ToSling2();
            Tick(Flight(8f));
            Tick(new SlingshotTutorialInput { IsAirborne = true, IsDashing = true, UnscaledDt = Dt });
            Assert.AreEqual(SlingshotTutorialStep.Dashing, _flow.Step);
        }

        [Test]
        public void Freeze3_AfterRamp_AimsAtFairy_TimeHeld()
        {
            ToAimFairy();
            Assert.AreEqual(SlingshotTutorialStep.AimFairy, _flow.Step);
            Assert.AreEqual(_settings.HoldScale, _flow.TargetTimeScale);
        }

        [Test]
        public void Freeze3_AssistedAim_SkipsToDash()
        {
            ToFreeze3();
            Tick(new SlingshotTutorialInput { IsAirborne = true, SkipAim = true, UnscaledDt = Dt }, TicksFor(_settings.Freeze3Duration));
            Assert.AreEqual(SlingshotTutorialStep.DashFairy, _flow.Step);
        }

        [Test]
        public void AimFairy_HeldLongEnough_ThenDashStep()
        {
            ToAimFairy();
            Tick(Aim(), TicksFor(_settings.AimConfirmTime * 0.5f));
            Assert.AreEqual(SlingshotTutorialStep.AimFairy, _flow.Step);
            Tick(Aim(), TicksFor(_settings.AimConfirmTime));
            Assert.AreEqual(SlingshotTutorialStep.DashFairy, _flow.Step);
        }

        [Test]
        public void AimFairy_AimBroken_ResetsTimer()
        {
            ToAimFairy();
            Tick(Aim(), TicksFor(_settings.AimConfirmTime * 0.8f));
            Tick(new SlingshotTutorialInput { IsAirborne = true, UnscaledDt = Dt });
            Tick(Aim(), TicksFor(_settings.AimConfirmTime * 0.5f));
            Assert.AreEqual(SlingshotTutorialStep.AimFairy, _flow.Step);
        }

        [Test]
        public void DashFairy_AimLostBeyondGrace_BackToAim()
        {
            ToAimFairy();
            Tick(Aim(), TicksFor(_settings.AimConfirmTime));
            Assert.AreEqual(SlingshotTutorialStep.DashFairy, _flow.Step);
            Tick(new SlingshotTutorialInput { IsAirborne = true, UnscaledDt = Dt }, TicksFor(_settings.AimLostGrace));
            Assert.AreEqual(SlingshotTutorialStep.AimFairy, _flow.Step);
        }

        [Test]
        public void DashFairy_AssistedAim_NeverFallsBackToAim()
        {
            ToFreeze3();
            var skip = new SlingshotTutorialInput { IsAirborne = true, SkipAim = true, UnscaledDt = Dt };
            Tick(skip, TicksFor(_settings.Freeze3Duration) + 200);
            Assert.AreEqual(SlingshotTutorialStep.DashFairy, _flow.Step);
        }

        [Test]
        public void Dash_ReleasesTimeAtOnce()
        {
            ToDashing();
            Assert.AreEqual(SlingshotTutorialStep.Dashing, _flow.Step);
            Assert.IsFalse(_flow.IsControllingTime);
            Assert.AreEqual(1f, _flow.TargetTimeScale);
        }

        private void ToHold4()
        {
            ToDashing();
            Tick(new SlingshotTutorialInput { IsDashing = true, FairyCollected = true, UnscaledDt = Dt }, 5);
            Assert.AreEqual(SlingshotTutorialStep.Dashing, _flow.Step, "Zaman dash'in ortasında donmaz");
            Tick(new SlingshotTutorialInput { IsAirborne = true, FairyCollected = true, Node3Reachable = true, UnscaledDt = Dt });
        }

        private SlingshotTutorialInput AtN3() => new SlingshotTutorialInput { IsAirborne = true, Node3Reachable = true, UnscaledDt = Dt };

        [Test]
        public void Dashing_FairyCollected_AfterDashEnd_HoldsAtNode3_TimeRampsToHold()
        {
            ToHold4();
            Assert.AreEqual(SlingshotTutorialStep.Hold4, _flow.Step);
            Assert.IsTrue(_flow.IsControllingTime);
            Tick(AtN3(), TicksFor(_settings.Freeze4Duration));
            Assert.AreEqual(_settings.HoldScale, _flow.TargetTimeScale);
        }

        [Test]
        public void Hold4_Slingshot_FinishesWithRamp()
        {
            ToHold4();
            Tick(AtN3(), TicksFor(_settings.Freeze4Duration));
            Tick(new SlingshotTutorialInput { InSlingshot = true, UnscaledDt = Dt });
            Assert.AreEqual(SlingshotTutorialStep.Done, _flow.Step);
            Assert.IsTrue(_flow.IsControllingTime);
            Tick(new SlingshotTutorialInput { UnscaledDt = Dt }, TicksFor(_settings.RampOutDuration));
            Assert.IsFalse(_flow.IsControllingTime);
            Assert.AreEqual(1f, _flow.TargetTimeScale);
        }

        [Test]
        public void Hold4_SingleArmSwing_KeepsHolding()
        {
            ToHold4();
            Tick(new SlingshotTutorialInput { HasAnyAnchor = true, AnchoredToNode = true, UnscaledDt = Dt }, 30);
            Assert.AreEqual(SlingshotTutorialStep.Hold4, _flow.Step);
        }

        [Test]
        public void Hold4_NodeOutOfReachOrLanded_ReleasesTimeAtOnce_NoDeadlock()
        {
            ToHold4();
            Tick(new SlingshotTutorialInput { IsAirborne = true, Node3Reachable = false, UnscaledDt = Dt });
            Assert.AreEqual(SlingshotTutorialStep.Done, _flow.Step);
            Assert.IsFalse(_flow.IsControllingTime);
            Assert.AreEqual(1f, _flow.TargetTimeScale);
        }

        [Test]
        public void Dashing_MissedFairy_TimeStaysFree()
        {
            ToDashing();
            Tick(new SlingshotTutorialInput { IsAirborne = true, UnscaledDt = Dt });
            Assert.AreEqual(SlingshotTutorialStep.Wait2, _flow.Step);
            Assert.AreEqual(1f, _flow.TargetTimeScale);
        }

        // ---- Ölüm, pause, Done ----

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
            ToFreeze3();
            _flow.Reset();
            Assert.AreEqual(SlingshotTutorialStep.Wait2, _flow.Step);
            Assert.AreEqual(1f, _flow.TargetTimeScale);
            Assert.IsFalse(_flow.IsControllingTime);
        }

        [Test]
        public void Reset_AfterDone_StaysDone()
        {
            ToHold4();
            Tick(new SlingshotTutorialInput { InSlingshot = true, UnscaledDt = Dt });
            Tick(new SlingshotTutorialInput { UnscaledDt = Dt }, TicksFor(_settings.RampOutDuration));
            _flow.Reset();
            Assert.AreEqual(SlingshotTutorialStep.Done, _flow.Step);
            Tick(Air1(), 10);
            Assert.AreEqual(SlingshotTutorialStep.Done, _flow.Step);
            Assert.AreEqual(1f, _flow.TargetTimeScale);
        }

        [Test]
        public void Paused_NothingAdvances()
        {
            ToHold1();
            var paused = Air1(-0.1f); paused.Paused = true; paused.InSlingshot = true;
            Tick(paused, 50);
            Assert.AreEqual(SlingshotTutorialStep.Hold1, _flow.Step);
        }

        [Test]
        public void ControllingTime_OnlyDuringSlowAndHoldAndFairySteps()
        {
            ToHold1();
            Assert.IsTrue(_flow.IsControllingTime);
            _flow.Reset();
            ToFreeze3();
            Assert.IsTrue(_flow.IsControllingTime);
            _flow.Reset();
            ToDashing();
            Assert.IsFalse(_flow.IsControllingTime, "Dash'te zaman akar");
            ToHold4();
            Assert.IsTrue(_flow.IsControllingTime);
        }
    }
}
