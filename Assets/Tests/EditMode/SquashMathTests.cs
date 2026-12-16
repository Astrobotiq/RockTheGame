using New_Scripts.Player.States;
using New_Scripts.Player.Visual;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests.EditMode
{
    /// <summary>docs/karakter-hissi-plani.md §1: gövde esnemesi (KH1).</summary>
    public class SquashMathTests
    {
        private const float Dt = 0.02f;

        private static PlayerSquashSettingsSO Settings() => ScriptableObject.CreateInstance<PlayerSquashSettingsSO>();

        [Test]
        public void Step_ReturnsToOne_InAbout023Seconds()
        {
            Vector2 scale = new Vector2(0.6f, 1.4f);
            for (int i = 0; i < 11; i++) scale = SquashMath.Step(scale, 1.75f, Dt); // 0.22 sn
            Assert.Less(scale.x, 1f);
            Assert.Greater(scale.y, 1f);
            scale = SquashMath.Step(scale, 1.75f, Dt); // 0.24 sn
            Assert.AreEqual(1f, scale.x, 1e-5f);
            Assert.AreEqual(1f, scale.y, 1e-5f);
        }

        [Test]
        public void Step_AxesAreIndependent()
        {
            Vector2 scale = SquashMath.Step(new Vector2(1f, 1.5f), 1.75f, 0.1f);
            Assert.AreEqual(1f, scale.x, 1e-5f);
            Assert.AreEqual(1.325f, scale.y, 1e-5f);
        }

        [TestCase(0f, 1f, 1f)]
        [TestCase(10f, 1.3f, 0.7f)]
        [TestCase(20f, 1.6f, 0.4f)]
        [TestCase(40f, 1.6f, 0.4f)]
        public void LandingScale_FollowsFallSpeed(float fallSpeed, float x, float y)
        {
            Vector2 scale = SquashMath.LandingScale(fallSpeed, 20f, new Vector2(1.6f, 0.4f));
            Assert.AreEqual(x, scale.x, 1e-5f);
            Assert.AreEqual(y, scale.y, 1e-5f);
        }

        // Celeste: yarı yol (MaxFall ile FastMaxFall ortası) altında esneme yok, FastMaxFall'da tam.
        [TestCase(10f, 0f)]
        [TestCase(25f, 0f)]
        [TestCase(27.5f, 0.5f)]
        [TestCase(30f, 1f)]
        [TestCase(50f, 1f)]
        public void FastFallAmount_StartsHalfwayToFastMaxFall(float fallSpeed, float expected)
        {
            Assert.AreEqual(expected, SquashMath.FastFallAmount(fallSpeed, 20f, 30f), 1e-5f);
        }

        [TestCase(AirEntryKind.Jump, 0.6f, 1.4f)]
        [TestCase(AirEntryKind.WallJump, 0.6f, 1.4f)]
        [TestCase(AirEntryKind.ClimbJump, 0.6f, 1.4f)]
        [TestCase(AirEntryKind.Hyper, 0.6f, 1.4f)]
        [TestCase(AirEntryKind.Wallbounce, 0.6f, 1.4f)]
        public void EntryScale_Jumps(AirEntryKind kind, float x, float y)
        {
            Assert.IsTrue(Settings().TryGetEntryScale(kind, new Vector2(5f, 15f), 1, out Vector2 scale));
            Assert.AreEqual(new Vector2(x, y), scale);
        }

        [TestCase(AirEntryKind.ClimbHop)]
        [TestCase(AirEntryKind.WalkOff)]
        [TestCase(AirEntryKind.Fall)]
        [TestCase(AirEntryKind.WallDrop)]
        [TestCase(AirEntryKind.RoomTransitionUp)]
        public void EntryScale_NoSquash(AirEntryKind kind)
        {
            Assert.IsFalse(Settings().TryGetEntryScale(kind, new Vector2(30f, 30f), 1, out _));
        }

        [TestCase(AirEntryKind.SwingRelease)]
        [TestCase(AirEntryKind.SpiralRelease)]
        [TestCase(AirEntryKind.SlingshotLaunch)]
        public void EntryScale_Release_FollowsDominantAxis(AirEntryKind kind)
        {
            var s = Settings();
            Assert.IsTrue(s.TryGetEntryScale(kind, new Vector2(5f, 20f), 1, out Vector2 up));
            Assert.AreEqual(new Vector2(0.6f, 1.4f), up);
            Assert.IsTrue(s.TryGetEntryScale(kind, new Vector2(-20f, 5f), 1, out Vector2 side));
            Assert.AreEqual(new Vector2(1.4f, 0.6f), side);
            Assert.IsFalse(s.TryGetEntryScale(kind, new Vector2(2f, -20f), 1, out _), "aşağı bırakışta esneme yok");
            Assert.IsFalse(s.TryGetEntryScale(kind, new Vector2(5f, 5f), 1, out _), "yavaş bırakışta esneme yok");
        }

        [Test]
        public void EntryScale_Release_UsesGravityUp()
        {
            Assert.IsTrue(Settings().TryGetEntryScale(AirEntryKind.SwingRelease, new Vector2(0f, -20f), -1, out Vector2 scale));
            Assert.AreEqual(new Vector2(0.6f, 1.4f), scale);
        }

        [Test]
        public void EntryScale_LaunchPad_VerticalAndSide()
        {
            var s = Settings();
            Assert.IsTrue(s.TryGetEntryScale(AirEntryKind.LaunchPad, new Vector2(0f, 30f), 1, out Vector2 up));
            Assert.AreEqual(new Vector2(0.5f, 1.5f), up);
            Assert.IsTrue(s.TryGetEntryScale(AirEntryKind.LaunchPad, new Vector2(30f, 3f), 1, out Vector2 side));
            Assert.AreEqual(new Vector2(1.5f, 0.5f), side);
        }

        [Test]
        public void AirEntry_FactoriesNameTheirKind()
        {
            Assert.AreEqual(AirEntryKind.Jump, AirEntry.Jump().Kind);
            Assert.AreEqual(AirEntryKind.WalkOff, AirEntry.WalkOff(0.1f).Kind);
            Assert.AreEqual(AirEntryKind.WallJump, AirEntry.WallJump(0.1f, Vector2.zero).Kind);
            Assert.AreEqual(AirEntryKind.ClimbJump, AirEntry.ClimbJump(Vector2.zero).Kind);
            Assert.AreEqual(AirEntryKind.ClimbHop, AirEntry.ClimbHop(1, 1f, 0.1f, Vector2.zero).Kind);
            Assert.AreEqual(AirEntryKind.Hyper, AirEntry.Hyper().Kind);
            Assert.AreEqual(AirEntryKind.Wallbounce, AirEntry.Wallbounce(0.2f).Kind);
            Assert.AreEqual(AirEntryKind.SwingRelease, AirEntry.SwingRelease().Kind);
            Assert.AreEqual(AirEntryKind.SpiralRelease, AirEntry.SpiralRelease(Vector2.zero, 0f, 0.1f).Kind);
            Assert.AreEqual(AirEntryKind.SlingshotLaunch, AirEntry.SlingshotLaunch(0.1f).Kind);
            Assert.AreEqual(AirEntryKind.LaunchPad, AirEntry.LaunchPad().Kind);
            Assert.AreEqual(AirEntryKind.Fall, AirEntry.Fall().Kind);
            Assert.AreEqual(AirEntryKind.WallDrop, AirEntry.WallDrop(Vector2.zero).Kind);
            Assert.AreEqual(AirEntryKind.RoomTransitionUp, AirEntry.RoomTransitionUp().Kind);
        }
    }
}
