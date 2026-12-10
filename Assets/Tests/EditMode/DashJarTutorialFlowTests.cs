using New_Scripts.Tutorial;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    /// <summary>Oda 6 kavanoz tutorial'ının saf akışı (docs/superpowers/specs/2026-11-29-fairy-jar-design.md, "Oda 6: kavanoz tutorial'ı").</summary>
    public class DashJarTutorialFlowTests
    {
        private const float Dt = 0.01f;

        private DashJarTutorialSettingsSO _settings;
        private DashJarTutorialFlow _flow;

        [SetUp]
        public void SetUp()
        {
            _settings = ScriptableObject.CreateInstance<DashJarTutorialSettingsSO>();
            _flow = new DashJarTutorialFlow(_settings);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_settings);

        // ---- Girdi kurucuları ----

        /// <summary>Son node'dan sonra tepeye yükselen, hakkı bitmiş, dash'i duran oyuncu; kavanoz menzilde.</summary>
        private static DashJarTutorialInput Ready(float velocityAlongGravity = 2f) => new DashJarTutorialInput
        {
            IsAirborne = true,
            HasDashCharge = true,
            JarIntact = true,
            JarInDashReach = true,
            NodeReachable = true,
            NodeDistance = 8f,
            JarRise = 4f,
            VelocityAlongGravity = velocityAlongGravity,
            UnscaledDt = Dt
        };

        private static DashJarTutorialInput Apex() => Ready(-0.1f);

        private static DashJarTutorialInput Aimed()
        {
            var i = Apex();
            i.AimedAtJar = true;
            return i;
        }

        private static DashJarTutorialInput Dashing()
        {
            var i = Apex();
            i.IsAirborne = false; // DashState NormalState değildir.
            i.HasDashCharge = false;
            i.IsDashing = true;
            return i;
        }

        /// <summary>Dash bitti, kavanoz dash ile kırıldı, hak yenilendi.</summary>
        private static DashJarTutorialInput AfterBreak()
        {
            var i = Apex();
            i.HasDashCharge = false;
            i.JarIntact = false;
            i.JarInDashReach = false;
            i.JarBrokenByDash = true;
            i.CanSlingshot = true;
            return i;
        }

        private void Run(DashJarTutorialInput input, float seconds)
        {
            int steps = Mathf.RoundToInt(seconds / input.UnscaledDt);
            for (int i = 0; i < steps; i++) _flow.Tick(input);
        }

        private void ToAim()
        {
            _flow.Tick(Ready());
            Run(Ready(), _settings.RampInDuration + 0.02f);
            _flow.Tick(Apex());
            Assert.AreEqual(DashJarTutorialStep.Aim, _flow.Step, "Kurulum: Aim'e varılmalıydı");
        }

        private void ToDash()
        {
            ToAim();
            Run(Aimed(), _settings.AimConfirmTime + 0.02f);
            Assert.AreEqual(DashJarTutorialStep.Dash, _flow.Step, "Kurulum: Dash'e varılmalıydı");
        }

        private void ToDashing()
        {
            ToDash();
            _flow.Tick(Dashing());
            Assert.AreEqual(DashJarTutorialStep.Dashing, _flow.Step, "Kurulum: Dashing'e varılmalıydı");
        }

        private void ToRefilled()
        {
            ToDashing();
            _flow.Tick(AfterBreak());
            Assert.AreEqual(DashJarTutorialStep.Refilled, _flow.Step, "Kurulum: Refilled'a varılmalıydı");
        }

        // ---- Testler ----

        [Test]
        public void WaitsWhileSlingshotAvailable()
        {
            var i = Ready();
            i.CanSlingshot = true;
            Run(i, 0.5f);
            Assert.AreEqual(DashJarTutorialStep.Waiting, _flow.Step);
            Assert.AreEqual(1f, _flow.TargetTimeScale);
            Assert.IsFalse(_flow.IsControllingTime);
        }

        [Test]
        public void WaitsWithoutDashCharge()
        {
            var i = Ready();
            i.HasDashCharge = false;
            Run(i, 0.5f);
            Assert.AreEqual(DashJarTutorialStep.Waiting, _flow.Step);
        }

        [Test]
        public void StartsWhenSpentAirborneAndJarInReach()
        {
            _flow.Tick(Ready());
            Assert.AreEqual(DashJarTutorialStep.Slowing, _flow.Step);
            Run(Ready(), 0.15f);
            Assert.That(_flow.TargetTimeScale, Is.EqualTo(0.1f).Within(1e-4f));
        }

        [Test]
        public void HoldsAtApex()
        {
            ToAim();
            Assert.AreEqual(0f, _flow.TargetTimeScale);
            Assert.IsTrue(_flow.IsControllingTime);
        }

        [Test]
        public void AimConfirmMovesToDash()
        {
            ToAim();
            Run(Aimed(), 0.1f);
            Assert.AreEqual(DashJarTutorialStep.Aim, _flow.Step, "Onay süresi dolmadan geçmemeli");
            Run(Aimed(), 0.12f);
            Assert.AreEqual(DashJarTutorialStep.Dash, _flow.Step);
            Assert.AreEqual(0f, _flow.TargetTimeScale, "Dash ipucunda zaman hâlâ durur");
        }

        [Test]
        public void AimLostReturnsToAim()
        {
            ToDash();
            Run(Apex(), 0.2f);
            Assert.AreEqual(DashJarTutorialStep.Dash, _flow.Step, "Grace dolmadan dönmemeli");
            Run(Apex(), 0.12f);
            Assert.AreEqual(DashJarTutorialStep.Aim, _flow.Step);
        }

        [Test]
        public void DashReleasesTimeInstantly()
        {
            ToDash();
            _flow.Tick(Dashing());
            Assert.AreEqual(DashJarTutorialStep.Dashing, _flow.Step);
            Assert.AreEqual(1f, _flow.TargetTimeScale, "Dash kesilmesin: rampa yok");
            Assert.IsFalse(_flow.IsControllingTime);
        }

        [Test]
        public void MissReturnsToWaiting()
        {
            ToDashing();
            var miss = Apex();
            miss.HasDashCharge = false;
            _flow.Tick(miss);
            Assert.AreEqual(DashJarTutorialStep.Waiting, _flow.Step);
            Assert.AreEqual(1f, _flow.TargetTimeScale);
        }

        [Test]
        public void BreakFreezesForRefill()
        {
            ToRefilled();
            Run(AfterBreak(), 0.04f);
            Assert.That(_flow.TargetTimeScale, Is.EqualTo(0.5f).Within(0.02f), "Yarı yolda");
            Run(AfterBreak(), 0.05f);
            Assert.AreEqual(0f, _flow.TargetTimeScale);
            Assert.IsTrue(_flow.IsControllingTime);
        }

        [Test]
        public void SlingshotFinishes()
        {
            ToRefilled();
            Run(AfterBreak(), 0.1f);
            var sling = AfterBreak();
            sling.IsAirborne = false;
            sling.InSlingshot = true;
            _flow.Tick(sling);
            Assert.AreEqual(DashJarTutorialStep.Done, _flow.Step);
            Assert.IsTrue(_flow.IsControllingTime, "Çıkış rampası sürüyor");
            Run(sling, 0.31f);
            Assert.AreEqual(1f, _flow.TargetTimeScale);
            Assert.IsFalse(_flow.IsControllingTime);
        }

        [Test]
        public void FirstArmOnNodeKeepsHolding()
        {
            ToRefilled();
            Run(AfterBreak(), 0.1f);
            var firstArm = AfterBreak();
            firstArm.IsAirborne = false;
            firstArm.HasAnyAnchor = true;
            firstArm.AnchoredToSlingshotNode = true;
            Run(firstArm, 0.5f);
            Assert.AreEqual(DashJarTutorialStep.Refilled, _flow.Step);
            Assert.AreEqual(0f, _flow.TargetTimeScale);
        }

        [Test]
        public void AnchorElsewhereFinishes()
        {
            ToRefilled();
            var other = AfterBreak();
            other.IsAirborne = false;
            other.HasAnyAnchor = true;
            other.AnchoredElsewhere = true;
            _flow.Tick(other);
            Assert.AreEqual(DashJarTutorialStep.Done, _flow.Step);
        }

        [Test]
        public void RefilledWithoutNodeInReachReleases()
        {
            ToRefilled();
            Run(AfterBreak(), 0.1f);
            var lost = AfterBreak();
            lost.NodeReachable = false;
            _flow.Tick(lost);
            Assert.AreEqual(DashJarTutorialStep.Done, _flow.Step);
            Assert.IsFalse(_flow.IsControllingTime);
            Assert.AreEqual(1f, _flow.TargetTimeScale);
        }

        [Test]
        public void LandingAbortsAndReleasesTime()
        {
            var landed = Apex();
            landed.IsAirborne = false;

            // Slowing
            _flow.Tick(Ready());
            Run(Ready(), 0.05f);
            _flow.Tick(landed);
            Assert.AreEqual(DashJarTutorialStep.Waiting, _flow.Step, "Slowing");
            Assert.AreEqual(1f, _flow.TargetTimeScale, "Slowing");

            // Aim
            ToAim();
            _flow.Tick(landed);
            Assert.AreEqual(DashJarTutorialStep.Waiting, _flow.Step, "Aim");
            Assert.AreEqual(1f, _flow.TargetTimeScale, "Aim");

            // Dash
            ToDash();
            _flow.Tick(landed);
            Assert.AreEqual(DashJarTutorialStep.Waiting, _flow.Step, "Dash");
            Assert.AreEqual(1f, _flow.TargetTimeScale, "Dash");

            // Refilled: yere inmek (node'a tutunmadan) akışı bitirir.
            ToRefilled();
            var landedAfter = AfterBreak();
            landedAfter.IsAirborne = false;
            _flow.Tick(landedAfter);
            Assert.AreEqual(DashJarTutorialStep.Done, _flow.Step, "Refilled");
            Assert.AreEqual(1f, _flow.TargetTimeScale, "Refilled");
            Assert.IsFalse(_flow.IsControllingTime, "Refilled");
        }

        [Test]
        public void JarOutOfReachAbortsAim()
        {
            ToAim();
            var far = Apex();
            far.JarInDashReach = false;
            _flow.Tick(far);
            Assert.AreEqual(DashJarTutorialStep.Waiting, _flow.Step);
            Assert.AreEqual(1f, _flow.TargetTimeScale);
        }

        [Test]
        public void DoesNotStartFallingOrAboveJar()
        {
            _flow.Tick(Apex());
            Assert.AreEqual(DashJarTutorialStep.Waiting, _flow.Step, "Düşerken");
            var above = Ready();
            above.JarRise = -1f;
            _flow.Tick(above);
            Assert.AreEqual(DashJarTutorialStep.Waiting, _flow.Step, "Kavanoz aşağıda");
        }

        [Test]
        public void FastRiseFreezesBelowJar()
        {
            _flow.Tick(Ready(30f));
            var near = Ready(25f);
            near.JarRise = _settings.AimStandoff - 0.1f;
            _flow.Tick(near);
            Assert.AreEqual(DashJarTutorialStep.Aim, _flow.Step, "Rampa bitmeden de durmalı: kavanozu geçmesin");
            Assert.AreEqual(0f, _flow.TargetTimeScale);
        }

        [Test]
        public void ClimbsUntilNodeComfortable()
        {
            ToDashing();
            var far = AfterBreak();
            far.VelocityAlongGravity = 4f;
            far.NodeReachable = false;
            far.NodeDistance = 11f;
            Run(far, 0.2f);
            Assert.AreEqual(DashJarTutorialStep.Climbing, _flow.Step);
            Assert.AreEqual(1f, _flow.TargetTimeScale, "Yükselirken zaman akar");
            Assert.IsFalse(_flow.IsControllingTime);

            var edge = far;
            edge.NodeReachable = true;
            edge.NodeDistance = 9.8f;
            _flow.Tick(edge);
            Assert.AreEqual(DashJarTutorialStep.Climbing, _flow.Step, "Menzil sınırında henüz durmaz");

            edge.NodeDistance = 9.4f;
            _flow.Tick(edge);
            Assert.AreEqual(DashJarTutorialStep.Refilled, _flow.Step);
        }

        [Test]
        public void ClimbFreezesAtApexWhenOnlyBarelyInReach()
        {
            ToDashing();
            var rising = AfterBreak();
            rising.VelocityAlongGravity = 4f;
            rising.NodeDistance = 9.8f;
            _flow.Tick(rising);
            var apex = rising;
            apex.VelocityAlongGravity = 0f;
            _flow.Tick(apex);
            Assert.AreEqual(DashJarTutorialStep.Refilled, _flow.Step);
        }

        [Test]
        public void ClimbThatNeverReachesCanReplay()
        {
            ToDashing();
            var miss = AfterBreak();
            miss.NodeReachable = false;
            miss.NodeDistance = 12f;
            _flow.Tick(miss);
            Assert.AreEqual(DashJarTutorialStep.Waiting, _flow.Step);
            Assert.AreEqual(1f, _flow.TargetTimeScale);
        }

        [Test]
        public void PausedDoesNotAdvance()
        {
            ToAim();
            var paused = Aimed();
            paused.Paused = true;
            Run(paused, 1f);
            Assert.AreEqual(DashJarTutorialStep.Aim, _flow.Step);
        }

        [Test]
        public void ResetAfterDoneStaysDone()
        {
            ToRefilled();
            var sling = AfterBreak();
            sling.InSlingshot = true;
            _flow.Tick(sling);
            _flow.Reset();
            Assert.AreEqual(DashJarTutorialStep.Done, _flow.Step);
            Assert.AreEqual(1f, _flow.TargetTimeScale);
            Assert.IsFalse(_flow.IsControllingTime);
            Run(Ready(), 0.5f);
            Assert.AreEqual(DashJarTutorialStep.Done, _flow.Step, "Oturumda bir daha çalışmaz");
        }

        [Test]
        public void ResetMidFlowReturnsToWaiting()
        {
            ToDash();
            _flow.Reset();
            Assert.AreEqual(DashJarTutorialStep.Waiting, _flow.Step);
            Assert.AreEqual(1f, _flow.TargetTimeScale);
        }
    }
}
