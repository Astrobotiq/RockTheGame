using New_Scripts.Player;
using New_Scripts.Player.States;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests.EditMode
{
    /// <summary>
    /// AirEntry fabrikalarının parametreleri. Yerçekimi bütün profillerde aynı (H2, CM6): profiller yalnızca tutma,
    /// kilitler, coyote ve taşıma hızında ayrılır.
    /// </summary>
    public class AirEntryTests
    {
        private static void AssertEntry(AirEntry e, float grapple = 0f, float coyote = 0f,
            float horizontal = 0f, Vector2 carried = default, bool variable = false)
        {
            Assert.AreEqual(grapple, e.GrappleLockout, "GrappleLockout");
            Assert.AreEqual(coyote, e.Coyote, "Coyote");
            Assert.AreEqual(horizontal, e.HorizontalLockout, "HorizontalLockout");
            Assert.AreEqual(carried, e.CarriedVelocity, "CarriedVelocity");
            Assert.AreEqual(variable, e.VariableJump, "VariableJump");
        }

        [Test]
        public void PlayerJumps_HoldTheJump()
        {
            var carried = new Vector2(2f, 1f);
            AssertEntry(AirEntry.Jump(), variable: true);
            AssertEntry(AirEntry.WallJump(0.15f, carried), horizontal: 0.15f, carried: carried, variable: true);
            AssertEntry(AirEntry.ClimbJump(carried), carried: carried, variable: true);
            var boosted = AirEntry.ClimbJump(carried, -1, 0.2f);
            Assert.AreEqual(-1, boosted.WallBoostDirection);
            Assert.AreEqual(0.2f, boosted.WallBoostTime, 1e-6f);
            Assert.AreEqual(0f, AirEntry.ClimbJump(carried, 0, 0.2f).WallBoostTime, "yön yoksa pencere yok");
            AssertEntry(AirEntry.Hyper(), variable: true);
        }

        [Test]
        public void WalkOff_CoyoteOnly()
        {
            AssertEntry(AirEntry.WalkOff(0.1f), coyote: 0.1f);
        }

        [Test]
        public void HookExits_LaunchPad_Falls_NoHold()
        {
            AssertEntry(AirEntry.SwingRelease());
            AssertEntry(AirEntry.LaunchPad());
            AssertEntry(AirEntry.SlingshotLaunch(0.25f), grapple: 0.25f);
            AssertEntry(AirEntry.Fall());
            var carried = new Vector2(1f, -1f);
            AssertEntry(AirEntry.WallDrop(carried), carried: carried);
            AssertEntry(AirEntry.WallDrop(carried), carried: carried);
        }

        [Test]
        public void SpiralRelease_CarriesBrakeHold()
        {
            var e = AirEntry.SpiralRelease(new Vector2(1f, 0f), 0.5f, 0.45f);
            Assert.AreEqual(0.45f, e.AirBrakeHoldTime);
            Assert.AreEqual(0.5f, e.CarriedDecayTime);
            Assert.IsFalse(e.VariableJump);
        }

        [Test]
        public void OnlyHyperIsHyper()
        {
            Assert.IsTrue(AirEntry.Hyper().IsHyper);
            Assert.IsFalse(AirEntry.Jump().IsHyper);
            Assert.IsFalse(AirEntry.Fall().IsHyper);
        }

        [Test]
        public void KA2_GrappleExits_AreGrappleFlight_OthersNot()
        {
            Assert.IsTrue(AirEntry.SwingRelease().GrappleFlight);
            Assert.IsTrue(AirEntry.DualRelease().GrappleFlight);
            Assert.IsTrue(AirEntry.SlingshotLaunch(0.25f).GrappleFlight);
            Assert.IsTrue(AirEntry.SpiralRelease(default, 0f, 0.45f).GrappleFlight);
            Assert.IsFalse(AirEntry.Fall().GrappleFlight);
            Assert.IsFalse(AirEntry.Jump().GrappleFlight);
            Assert.IsFalse(AirEntry.LaunchPad().GrappleFlight);
            Assert.IsFalse(AirEntry.WallDrop(default).GrappleFlight);
        }

        [Test]
        public void RoomTransitionUp_IsAutoJump_OthersNot()
        {
            Assert.IsTrue(AirEntry.RoomTransitionUp().AutoJump);
            Assert.IsTrue(AirEntry.RoomTransitionUp().VariableJump);
            Assert.IsFalse(AirEntry.Jump().AutoJump);
            Assert.IsFalse(AirEntry.Fall().AutoJump);
        }
    }
}
