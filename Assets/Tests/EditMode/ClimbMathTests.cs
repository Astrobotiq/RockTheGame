using New_Scripts.Player;
using NUnit.Framework;

namespace RockTheGame.Tests.EditMode
{
    /// <summary>Tutunma kuralları (bozulmamali-davranislar.md W1, W10).</summary>
    public class ClimbMathTests
    {
        private const float Max = 110f, Up = 100f / 2.2f, Still = 10f;

        [Test]
        public void W1_Cost_DependsOnWhatYouDo()
        {
            Assert.AreEqual(Up, ClimbMath.CostPerSecond(1, Up, Still), 1e-4f);
            Assert.AreEqual(Still, ClimbMath.CostPerSecond(0, Up, Still), 1e-4f);
            Assert.AreEqual(0f, ClimbMath.CostPerSecond(-1, Up, Still), "aşağı inmek bedava");
        }

        [Test]
        public void W1_Budget_HangAbout11s_ClimbAbout2_4s()
        {
            Assert.AreEqual(11f, Max / ClimbMath.CostPerSecond(0, Up, Still), 0.01f);
            Assert.AreEqual(2.42f, Max / ClimbMath.CostPerSecond(1, Up, Still), 0.01f);
        }

        [Test]
        public void Velocity_UpDownStill()
        {
            Assert.AreEqual(6.4f, ClimbMath.Velocity(1, 6.4f, 11.4f));
            Assert.AreEqual(-11.4f, ClimbMath.Velocity(-1, 6.4f, 11.4f));
            Assert.AreEqual(0f, ClimbMath.Velocity(0, 6.4f, 11.4f));
        }

        [Test]
        public void W5_AwayFromWall_IsWallJump_OtherwiseClimbJump()
        {
            Assert.IsTrue(ClimbMath.IsWallJump(-1, 1), "sağ duvar, stick sola");
            Assert.IsTrue(ClimbMath.IsWallJump(1, -1));
            Assert.IsFalse(ClimbMath.IsWallJump(0, 1), "boş: tırmanma zıplaması");
            Assert.IsFalse(ClimbMath.IsWallJump(1, 1), "duvara doğru: tırmanma zıplaması");
        }

        [Test]
        public void W14_BoostWindow_OnlyAfterNeutralClimbJump_AndOnlyAwayFromWall()
        {
            Assert.AreEqual(-1, ClimbMath.WallBoostDirection(0, 1), "boş stick: pencere sağ duvardan uzağa");
            Assert.AreEqual(0, ClimbMath.WallBoostDirection(1, 1), "duvara doğru: pencere yok");
            Assert.IsTrue(ClimbMath.TriggersWallBoost(0.1f, -1, -1));
            Assert.IsFalse(ClimbMath.TriggersWallBoost(0.1f, -1, 1), "duvara doğru basmak çevirmez");
            Assert.IsFalse(ClimbMath.TriggersWallBoost(0.1f, -1, 0));
            Assert.IsFalse(ClimbMath.TriggersWallBoost(0f, -1, -1), "pencere kapandı");
            Assert.IsFalse(ClimbMath.TriggersWallBoost(0.1f, 0, -1), "pencere yok");
        }

        [Test]
        public void W13_ForceTime_OnlyWhenStickHorizontal()
        {
            Assert.AreEqual(0.16f, ClimbMath.WallJumpForceTime(-1, 0.16f));
            Assert.AreEqual(0f, ClimbMath.WallJumpForceTime(0, 0.16f), "neutral jump: kilit yok");
        }

        [Test]
        public void W15_Hop_OnlyAtLedge_WhenClimbingUp()
        {
            Assert.IsTrue(ClimbMath.ShouldHop(true, 1));
            Assert.IsFalse(ClimbMath.ShouldHop(true, 0), "stick boş");
            Assert.IsFalse(ClimbMath.ShouldHop(true, -1), "aşağı");
            Assert.IsFalse(ClimbMath.ShouldHop(false, 1), "kenar yok ya da tepesi tehlikeli");
        }

        [Test]
        public void W15_HopWait_WaitsBesideWall_ReleasesWhenClear_CancelsWhenFalling()
        {
            Assert.AreEqual(0, ClimbMath.HopWaitStep(5f, true), "gövde duvarın yanında: bekle");
            Assert.AreEqual(1, ClimbMath.HopWaitStep(5f, false), "önü açık: yatay hız");
            Assert.AreEqual(-1, ClimbMath.HopWaitStep(-0.1f, true), "düşüyor: iptal");
            Assert.AreEqual(1, ClimbMath.HopWaitStep(0f, false), "tepe noktasında açıldıysa yine verilir");
        }

        [Test]
        public void W10_EitherBumper_GrabsFacingWallFirst_ThenTheOther()
        {
            Assert.AreEqual(1, ClimbMath.GrabDirection(true, 1, d => true), "iki yanda duvar: baktığı yön");
            Assert.AreEqual(-1, ClimbMath.GrabDirection(true, -1, d => true));
            Assert.AreEqual(-1, ClimbMath.GrabDirection(true, 1, d => d == -1), "baktığı yönde duvar yok: diğeri");
            Assert.AreEqual(0, ClimbMath.GrabDirection(true, 1, d => false), "duvar yok");
            Assert.AreEqual(0, ClimbMath.GrabDirection(false, 1, d => true), "tuş basılı değil");
        }
    }
}
