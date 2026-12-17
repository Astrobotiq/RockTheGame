using New_Scripts.Tutorial;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    /// <summary>Oda 10 sapan tutorial'ının saf akışı (docs/sapan-tutorial-plani.md, "Oyuncu ne yaşar" tablosu).</summary>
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

        // ---- Girdi kurucuları ----

        private static SlingshotTutorialInput Air1(float v = 2f) => new SlingshotTutorialInput
        {
            IsAirborne = true, CanSlingshot = true, Node1Reachable = true, VelocityAlongGravity = v, UnscaledDt = Dt
        };

        private static SlingshotTutorialInput Air2(float v = 2f) => new SlingshotTutorialInput
        {
            IsAirborne = true, CanSlingshot = true, Node2Reachable = true, VelocityAlongGravity = v, UnscaledDt = Dt
        };

        private static SlingshotTutorialInput Ground() => new SlingshotTutorialInput { IsOnGround = true, CanSlingshot = true, UnscaledDt = Dt };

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

        private void ToHold2()
        {
            Tick(Air2());
            Tick(Air2(-0.1f), TicksFor(_settings.RampInDuration));
        }

        private void ToFreeze3()
        {
            ToHold2();
            var sling = Air2(); sling.InSlingshot = true; sling.IsAirborne = false;
            Tick(sling);
            var flight = Air2(); flight.InSlingshotFlight = true; flight.CanSlingshot = false;
            Tick(flight);
        }

        private void ToAimFairy()
        {
            ToFreeze3();
            var arrived = new SlingshotTutorialInput { IsAirborne = true, FairyArrived = true, UnscaledDt = Dt };
            Tick(arrived, TicksFor(_settings.Freeze3Duration));
        }

        private void ToDashing()
        {
            ToAimFairy();
            var dash = new SlingshotTutorialInput { IsDashing = true, UnscaledDt = Dt };
            Tick(dash);
        }

        private void ToFreeze4()
        {
            ToDashing();
            Tick(new SlingshotTutorialInput { IsAirborne = true, FairyCollected = true, UnscaledDt = Dt });
        }

        private void ToHold4()
        {
            ToFreeze4();
            Tick(new SlingshotTutorialInput { IsAirborne = true, FairyCollected = true, Node3Settled = true, Node3Reachable = true, UnscaledDt = Dt },
                TicksFor(_settings.Freeze4Duration));
        }

        // ---- Birinci tur ----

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
        public void Wait1_NoSlingshotCharge_DoesNotStart()
        {
            var i = Air1(); i.CanSlingshot = false;
            Tick(i, 10);
            Assert.AreEqual(SlingshotTutorialStep.Wait1, _flow.Step);
        }

        [Test]
        public void Wait1_AlreadyAnchored_DoesNotStart()
        {
            var i = Air1(); i.HasAnyAnchor = true;
            Tick(i, 10);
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
            Assert.IsFalse(_flow.IsControllingTime);
            Assert.AreEqual(1f, _flow.TargetTimeScale);
        }

        [Test]
        public void Hold1_SingleArmSwing_KeepsHolding()
        {
            ToHold1();
            // İlk kol node'a: SwingingState (IsAirborne false), anchor var.
            var i = new SlingshotTutorialInput { HasAnyAnchor = true, AnchoredToNode = true, CanSlingshot = true, UnscaledDt = Dt };
            Tick(i, 30);
            Assert.AreEqual(SlingshotTutorialStep.Hold1, _flow.Step);
            Assert.AreEqual(_settings.HoldScale, _flow.TargetTimeScale);
        }

        [Test]
        public void Hold1_Slingshot_ReleasesTimeAtOnce()
        {
            ToHold1();
            var i = Air1(-0.1f); i.InSlingshot = true; i.IsAirborne = false;
            Tick(i);
            Assert.AreEqual(SlingshotTutorialStep.Sling1, _flow.Step);
            Assert.IsFalse(_flow.IsControllingTime);
            Assert.AreEqual(1f, _flow.TargetTimeScale);
        }

        [Test]
        public void Sling1_LandingOnColumn_MovesToWait2()
        {
            ToHold1();
            var i = Air1(); i.InSlingshot = true; i.IsAirborne = false;
            Tick(i);
            Tick(new SlingshotTutorialInput { IsAirborne = true, InSlingshotFlight = true, UnscaledDt = Dt }, 5);
            Assert.AreEqual(SlingshotTutorialStep.Sling1, _flow.Step, "Uçuşta bekler");
            Tick(Ground());
            Assert.AreEqual(SlingshotTutorialStep.Wait2, _flow.Step);
        }

        // ---- İkinci tur ----

        [Test]
        public void Wait2_Node2InReach_StartsSlowing2()
        {
            Tick(Air1());
            Tick(Ground());
            Tick(Air1());
            Tick(Ground());
            _flow.Reset();
            Tick(Air2());
            Assert.AreEqual(SlingshotTutorialStep.Slow2, _flow.Step);
        }

        [Test]
        public void Wait1_Node2InReach_SkippingFirstNodeStartsSecondRound()
        {
            Tick(Air2());
            Assert.AreEqual(SlingshotTutorialStep.Slow2, _flow.Step);
        }

        [Test]
        public void Hold2_Slingshot_GoesToSling2_ThenFlightStartsFreeze3()
        {
            ToHold2();
            Assert.AreEqual(SlingshotTutorialStep.Hold2, _flow.Step);
            var sling = Air2(); sling.InSlingshot = true; sling.IsAirborne = false;
            Tick(sling);
            Assert.AreEqual(SlingshotTutorialStep.Sling2, _flow.Step);
            Assert.AreEqual(1f, _flow.TargetTimeScale);
            Tick(sling, 20);
            Assert.AreEqual(SlingshotTutorialStep.Sling2, _flow.Step, "Sapan dash'i sürerken bekler");
            var flight = Air2(); flight.InSlingshotFlight = true; flight.CanSlingshot = false;
            Tick(flight);
            Assert.AreEqual(SlingshotTutorialStep.Freeze3, _flow.Step);
        }

        // ---- Üçüncü tur: kelebek ----

        [Test]
        public void Freeze3_TimeRampsToHold_AndWaitsForFairy()
        {
            ToFreeze3();
            var noFairy = new SlingshotTutorialInput { IsAirborne = true, UnscaledDt = Dt };
            Tick(noFairy, TicksFor(_settings.Freeze3Duration) + 100);
            Assert.AreEqual(SlingshotTutorialStep.Freeze3, _flow.Step, "Kelebek gelmeden ilerlemez");
            Assert.AreEqual(_settings.HoldScale, _flow.TargetTimeScale);
        }

        [Test]
        public void Freeze3_FairyArrived_ButFreezeNotDone_StillFreeze3()
        {
            ToFreeze3();
            Tick(new SlingshotTutorialInput { IsAirborne = true, FairyArrived = true, UnscaledDt = Dt });
            Assert.AreEqual(SlingshotTutorialStep.Freeze3, _flow.Step);
        }

        [Test]
        public void Freeze3_FairyArrived_AfterFreeze_AimsAtFairy()
        {
            ToAimFairy();
            Assert.AreEqual(SlingshotTutorialStep.AimFairy, _flow.Step);
            Assert.AreEqual(_settings.HoldScale, _flow.TargetTimeScale);
        }

        [Test]
        public void Freeze3_AssistedAim_SkipsToDash()
        {
            ToFreeze3();
            Tick(new SlingshotTutorialInput { IsAirborne = true, FairyArrived = true, SkipAim = true, UnscaledDt = Dt }, TicksFor(_settings.Freeze3Duration));
            Assert.AreEqual(SlingshotTutorialStep.DashFairy, _flow.Step);
        }

        [Test]
        public void AimFairy_HeldLongEnough_ThenDashStep()
        {
            ToAimFairy();
            var aim = new SlingshotTutorialInput { IsAirborne = true, FairyArrived = true, AimedAtFairy = true, UnscaledDt = Dt };
            Tick(aim, TicksFor(_settings.AimConfirmTime * 0.5f));
            Assert.AreEqual(SlingshotTutorialStep.AimFairy, _flow.Step);
            Tick(aim, TicksFor(_settings.AimConfirmTime));
            Assert.AreEqual(SlingshotTutorialStep.DashFairy, _flow.Step);
        }

        [Test]
        public void AimFairy_AimBroken_ResetsTimer()
        {
            ToAimFairy();
            var aim = new SlingshotTutorialInput { IsAirborne = true, FairyArrived = true, AimedAtFairy = true, UnscaledDt = Dt };
            Tick(aim, TicksFor(_settings.AimConfirmTime * 0.8f));
            var off = aim; off.AimedAtFairy = false;
            Tick(off);
            Tick(aim, TicksFor(_settings.AimConfirmTime * 0.5f));
            Assert.AreEqual(SlingshotTutorialStep.AimFairy, _flow.Step);
        }

        [Test]
        public void DashFairy_AimLostBeyondGrace_BackToAim()
        {
            ToAimFairy();
            var aim = new SlingshotTutorialInput { IsAirborne = true, FairyArrived = true, AimedAtFairy = true, UnscaledDt = Dt };
            Tick(aim, TicksFor(_settings.AimConfirmTime));
            Assert.AreEqual(SlingshotTutorialStep.DashFairy, _flow.Step);
            var off = aim; off.AimedAtFairy = false;
            Tick(off, TicksFor(_settings.AimLostGrace));
            Assert.AreEqual(SlingshotTutorialStep.AimFairy, _flow.Step);
        }

        [Test]
        public void DashFairy_AssistedAim_NeverFallsBackToAim()
        {
            ToFreeze3();
            var skip = new SlingshotTutorialInput { IsAirborne = true, FairyArrived = true, SkipAim = true, UnscaledDt = Dt };
            Tick(skip, TicksFor(_settings.Freeze3Duration));
            Tick(skip, 200);
            Assert.AreEqual(SlingshotTutorialStep.DashFairy, _flow.Step);
        }

        [Test]
        public void Dash_FromAimOrDashStep_ReleasesTimeAtOnce()
        {
            ToDashing();
            Assert.AreEqual(SlingshotTutorialStep.Dashing, _flow.Step);
            Assert.IsFalse(_flow.IsControllingTime);
            Assert.AreEqual(1f, _flow.TargetTimeScale);
        }

        [Test]
        public void Dashing_FairyCollectedMidDash_WaitsForDashEnd()
        {
            ToDashing();
            Tick(new SlingshotTutorialInput { IsDashing = true, FairyCollected = true, UnscaledDt = Dt }, 5);
            Assert.AreEqual(SlingshotTutorialStep.Dashing, _flow.Step, "Zaman dash'in ortasında donmaz");
            Assert.AreEqual(1f, _flow.TargetTimeScale);
            Tick(new SlingshotTutorialInput { IsAirborne = true, FairyCollected = true, UnscaledDt = Dt });
            Assert.AreEqual(SlingshotTutorialStep.Freeze4, _flow.Step);
        }

        [Test]
        public void Dashing_MissedFairy_TimeStaysFree_NoFreeze4()
        {
            ToDashing();
            Tick(new SlingshotTutorialInput { IsAirborne = true, UnscaledDt = Dt });
            Assert.AreEqual(SlingshotTutorialStep.Wait2, _flow.Step);
            Assert.AreEqual(1f, _flow.TargetTimeScale);
            Assert.IsFalse(_flow.IsControllingTime);
        }

        // ---- N3 ----

        [Test]
        public void Freeze4_TimeDropsToHold_WaitsForNodeToSettle()
        {
            ToFreeze4();
            var waiting = new SlingshotTutorialInput { IsAirborne = true, FairyCollected = true, UnscaledDt = Dt };
            Tick(waiting, TicksFor(_settings.Freeze4Duration) + 100);
            Assert.AreEqual(SlingshotTutorialStep.Freeze4, _flow.Step, "N3 oturmadan ilerlemez");
            Assert.AreEqual(_settings.HoldScale, _flow.TargetTimeScale);
        }

        [Test]
        public void Freeze4_NodeSettled_Holds4()
        {
            ToHold4();
            Assert.AreEqual(SlingshotTutorialStep.Hold4, _flow.Step);
            Assert.AreEqual(_settings.HoldScale, _flow.TargetTimeScale);
        }

        [Test]
        public void Hold4_Slingshot_FinishesWithRamp()
        {
            ToHold4();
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
        public void Hold4_NodeOutOfReach_ReleasesTimeAtOnce_NoDeadlock()
        {
            ToHold4();
            Tick(new SlingshotTutorialInput { IsAirborne = true, Node3Reachable = false, UnscaledDt = Dt });
            Assert.AreEqual(SlingshotTutorialStep.Done, _flow.Step);
            Assert.IsFalse(_flow.IsControllingTime);
            Assert.AreEqual(1f, _flow.TargetTimeScale);
        }

        [Test]
        public void Hold4_Landed_ReleasesTimeAtOnce()
        {
            ToHold4();
            Tick(new SlingshotTutorialInput { IsOnGround = true, Node3Reachable = true, UnscaledDt = Dt });
            Assert.AreEqual(SlingshotTutorialStep.Done, _flow.Step);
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
            ToHold1();
            var sling = Air1(); sling.InSlingshot = true; sling.IsAirborne = false;
            Tick(sling);
            Tick(Ground());
            Assert.AreEqual(SlingshotTutorialStep.Wait2, _flow.Step);
            ToFreeze3FromWait2();
            _flow.Reset();
            Assert.AreEqual(SlingshotTutorialStep.Wait2, _flow.Step);
            Assert.AreEqual(1f, _flow.TargetTimeScale);
            Assert.IsFalse(_flow.IsControllingTime);
        }

        private void ToFreeze3FromWait2()
        {
            ToHold2();
            var sling = Air2(); sling.InSlingshot = true; sling.IsAirborne = false;
            Tick(sling);
            var flight = Air2(); flight.InSlingshotFlight = true; flight.CanSlingshot = false;
            Tick(flight);
            Assert.AreEqual(SlingshotTutorialStep.Freeze3, _flow.Step);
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
        public void ControllingTime_OnlyDuringFreezeAndHoldSteps()
        {
            ToHold1();
            Assert.IsTrue(_flow.IsControllingTime);
            _flow.Reset();
            Assert.IsFalse(_flow.IsControllingTime);
            ToFreeze3();
            Assert.IsTrue(_flow.IsControllingTime);
            _flow.Reset();
            ToDashing();
            Assert.IsFalse(_flow.IsControllingTime, "Dash'te zaman akar");
        }
    }
}
