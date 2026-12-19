using New_Scripts.Player;
using New_Scripts.UI.ModeSelect;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class ModeTrySimTests
    {
        private const float Step = 0.02f;
        private PlayerStatsSO _stats;

        [SetUp]
        public void SetUp() => _stats = ScriptableObject.CreateInstance<PlayerStatsSO>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_stats);

        private static ModeDemoFrame Run(ModeTrySim sim, int steps, SwingStickMode mode, Vector2 left = default,
            Vector2 right = default, bool lt = false, bool rt = false)
        {
            ModeDemoFrame frame = default;
            for (int i = 0; i < steps; i++) frame = sim.Advance(Step, Step, mode, left, right, lt, rt);
            return frame;
        }

        [TestCase(SwingStickMode.EachArm, false, true)]
        [TestCase(SwingStickMode.EachArm, true, false)]
        [TestCase(SwingStickMode.LeftStick, true, true)]
        [TestCase(SwingStickMode.LeftStick, false, false)]
        public void RightArm_PumpsOnlyWithItsStick(SwingStickMode mode, bool useLeft, bool pumps)
        {
            _stats.CoreGravity = 0f;
            var sim = new ModeTrySim(_stats);
            Run(sim, 10, mode, useLeft ? Vector2.right : Vector2.zero, useLeft ? Vector2.zero : Vector2.right);

            if (pumps) Assert.Greater(sim.TangentSpeed, 0f);
            else Assert.AreEqual(0f, sim.TangentSpeed);
        }

        [Test]
        public void ArmSwap_KeepsMotion_AndReleaseKeepsHolding()
        {
            var sim = new ModeTrySim(_stats);
            var twin = new ModeTrySim(_stats);
            Run(sim, 20, SwingStickMode.EachArm);
            Run(twin, 20, SwingStickMode.EachArm);

            ModeDemoFrame swapped = Run(sim, 1, SwingStickMode.EachArm, lt: true);
            Run(twin, 1, SwingStickMode.EachArm);
            Assert.AreEqual(ActiveArm.Left, swapped.Holding);
            Assert.AreEqual(twin.Position, sim.Position);
            Assert.AreEqual(twin.TangentSpeed, sim.TangentSpeed);

            Assert.AreEqual(ActiveArm.Left, Run(sim, 5, SwingStickMode.EachArm).Holding, "Bırakınca düşülmez");
            Assert.AreEqual(ActiveArm.Right, Run(sim, 1, SwingStickMode.EachArm, rt: true).Holding);
        }

        [Test]
        public void TriggerHeldOnEntry_DoesNotSwap()
        {
            var sim = new ModeTrySim(_stats);
            Assert.AreEqual(ActiveArm.Right, Run(sim, 3, SwingStickMode.EachArm, lt: true).Holding);
        }

        [Test]
        public void Pump_StopsAtMaxSwingSpeed()
        {
            _stats.CoreGravity = 0f;
            var sim = new ModeTrySim(_stats);
            Run(sim, 500, SwingStickMode.EachArm, right: Vector2.right);

            Assert.AreEqual(_stats.MaxSwingSpeed, sim.TangentSpeed, 1e-3f);
        }

        [Test]
        public void Rope_StaysAtItsLength()
        {
            var sim = new ModeTrySim(_stats);
            for (int i = 0; i < 300; i++)
            {
                Run(sim, 1, SwingStickMode.EachArm, right: i % 60 < 30 ? Vector2.right : Vector2.left);
                Assert.AreEqual(ModeTrySim.RopeLength, sim.Position.magnitude, 1e-2f);
            }
        }
    }
}
