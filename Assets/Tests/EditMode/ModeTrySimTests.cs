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
            Vector2 right = default, bool lt = false, bool rt = false, NodeAimMode aim = NodeAimMode.Classic)
        {
            ModeDemoFrame frame = default;
            for (int i = 0; i < steps; i++) frame = sim.Advance(Step, Step, aim, mode, left, right, lt, rt);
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

        // Sağ node'da asılı başlanır (indeks 1); 0 sol, 2 üst. Stick'ler o iki node'a bakar.
        private const int Left = 0, Right = 1, Top = 2;
        private static readonly Vector2 ToLeft = Vector2.left;
        private static readonly Vector2 ToTop = new Vector2(-0.6f, 0.8f);

        [Test]
        public void Normal_StickPicksNode_TriggerGrabsIt()
        {
            var sim = new ModeTrySim(_stats);
            ModeDemoFrame aimed = Run(sim, 1, SwingStickMode.EachArm, left: ToTop);
            Assert.AreEqual(Top, sim.TargetNode);
            Assert.AreEqual(ModeStickRole.Aim, aimed.LeftRole);
            Run(sim, 1, SwingStickMode.EachArm, left: ToLeft);
            Assert.AreEqual(Left, sim.TargetNode);

            ModeDemoFrame grabbed = Run(sim, 1, SwingStickMode.EachArm, left: ToLeft, lt: true);
            Assert.AreEqual(ActiveArm.Left, grabbed.Holding);
            Assert.AreEqual(Left, sim.HeldNode);
        }

        [Test]
        public void Normal_MissedShot_KeepsHoldingArm()
        {
            var sim = new ModeTrySim(_stats);
            Run(sim, 1, SwingStickMode.EachArm);

            ModeDemoFrame missed = Run(sim, 1, SwingStickMode.EachArm, left: Vector2.down, lt: true);
            Assert.AreEqual(ActiveArm.Right, missed.Holding);
            Assert.AreEqual(Right, sim.HeldNode);
            Assert.Greater(missed.Miss, 0f);
        }

        [Test]
        public void HoldingArmTrigger_DoesNothing_AndReleaseKeepsHolding()
        {
            var sim = new ModeTrySim(_stats);
            Run(sim, 1, SwingStickMode.EachArm, aim: NodeAimMode.Auto);
            Assert.AreEqual(ActiveArm.Right,
                Run(sim, 3, SwingStickMode.EachArm, rt: true, aim: NodeAimMode.Auto).Holding);
            Assert.AreEqual(Right, sim.HeldNode);
            Assert.AreEqual(ActiveArm.Right, Run(sim, 3, SwingStickMode.EachArm, aim: NodeAimMode.Auto).Holding);
        }

        [Test]
        public void TriggerHeldOnEntry_DoesNotGrab()
        {
            var sim = new ModeTrySim(_stats);
            Assert.AreEqual(ActiveArm.Right,
                Run(sim, 3, SwingStickMode.EachArm, lt: true, aim: NodeAimMode.Auto).Holding);
        }

        [Test]
        public void Assisted_NoStick_GrabsMarkedNode_NeverTheHeldOne()
        {
            var sim = new ModeTrySim(_stats);
            bool left = false;
            for (int shot = 0; shot < 6; shot++)
            {
                left = !left;
                Run(sim, 5, SwingStickMode.EachArm, aim: NodeAimMode.Auto);
                int marked = sim.TargetNode;
                int held = sim.HeldNode;
                Assert.GreaterOrEqual(marked, 0);
                Assert.AreNotEqual(held, marked);

                Run(sim, 1, SwingStickMode.EachArm, lt: left, rt: !left, aim: NodeAimMode.Auto);
                Assert.AreEqual(marked, sim.HeldNode);
            }
        }

        [Test]
        public void Assisted_TiltedRightStick_SteersRightArm()
        {
            var sim = new ModeTrySim(_stats);
            Run(sim, 1, SwingStickMode.EachArm, aim: NodeAimMode.Auto);
            Run(sim, 1, SwingStickMode.EachArm, lt: true, aim: NodeAimMode.Auto);
            Assert.AreEqual(ActiveArm.Left, sim.Arm);

            Run(sim, 1, SwingStickMode.EachArm, right: Vector2.down, aim: NodeAimMode.Auto);
            Assert.AreEqual(-1, sim.TargetNode, "Stick yönünde node yoksa işaret de yok");
        }

        [Test]
        public void Normal_LeftStickMode_RightStickAimsFreeLeftArm()
        {
            var sim = new ModeTrySim(_stats);
            ModeDemoFrame frame = Run(sim, 1, SwingStickMode.LeftStick, left: Vector2.right, right: ToTop);

            Assert.AreEqual(Top, sim.TargetNode);
            Assert.AreEqual(ModeStickRole.Aim, frame.RightRole);
            Assert.AreEqual(ModeStickRole.Swing, frame.LeftRole);
        }

        [Test]
        public void Normal_LeftStickSwingsAndAims_StaysSwingColoured()
        {
            var sim = new ModeTrySim(_stats);
            ModeDemoFrame frame = Run(sim, 1, SwingStickMode.LeftStick, left: ToTop);

            Assert.AreEqual(Top, sim.TargetNode);
            Assert.AreEqual(ModeStickRole.Swing, frame.LeftRole);
            Assert.IsTrue(frame.LeftAlsoAims);
            Assert.AreEqual(ModeStickRole.Idle, frame.RightRole);
        }

        [Test]
        public void Grab_DoesNotJump_AndRopeReturnsToItsLength()
        {
            var sim = new ModeTrySim(_stats);
            Run(sim, 10, SwingStickMode.EachArm, aim: NodeAimMode.Auto);
            Vector2 before = sim.Position;

            Run(sim, 1, SwingStickMode.EachArm, lt: true, aim: NodeAimMode.Auto);
            Assert.Less(Vector2.Distance(before, sim.Position), 1.5f);
            Run(sim, 20, SwingStickMode.EachArm, aim: NodeAimMode.Auto);
            Assert.AreEqual(ModeTrySim.RopeLength, RopeOf(sim), 1e-2f);
        }

        private static float RopeOf(ModeTrySim sim) =>
            Vector2.Distance(sim.Position, ModeTrySim.Nodes[sim.HeldNode] / ModeTrySim.SceneUnitsPerWorld);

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
                Assert.AreEqual(ModeTrySim.RopeLength, RopeOf(sim), 1e-2f);
            }
        }
    }
}
