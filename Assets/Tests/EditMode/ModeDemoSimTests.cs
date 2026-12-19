using New_Scripts.Player;
using New_Scripts.UI.ModeSelect;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class ModeDemoSimTests
    {
        // Sol kol salınımının başı, sağ kol salınımının başı.
        private const float LeftSwing = 0f;
        private const float RightSwing = ModeDemoSim.SwingTime + ModeDemoSim.FlightTime;
        private const float Mid = ModeDemoSim.SwingTime * 0.25f;

        private static ModeDemoFrame At(float t, NodeAimMode aim = NodeAimMode.Classic,
            SwingStickMode swing = SwingStickMode.EachArm) => ModeDemoSim.Evaluate(t, aim, swing);

        [Test]
        public void RightArmSwing_EachArm_MovesRightStickOnly()
        {
            ModeDemoFrame f = At(RightSwing + Mid);
            Assert.AreEqual(ActiveArm.Right, f.Holding);
            Assert.AreEqual(ModeStickRole.Swing, f.RightRole);
            Assert.AreNotEqual(0f, f.RightStick.x);
            Assert.AreEqual(ModeStickRole.Idle, f.LeftRole);
            Assert.AreEqual(Vector2.zero, f.LeftStick);
        }

        [Test]
        public void RightArmSwing_LeftStickMode_MovesLeftStickOnly()
        {
            ModeDemoFrame f = At(RightSwing + Mid, swing: SwingStickMode.LeftStick);
            Assert.AreEqual(ModeStickRole.Swing, f.LeftRole);
            Assert.AreNotEqual(0f, f.LeftStick.x);
            Assert.AreEqual(ModeStickRole.Idle, f.RightRole);
            Assert.AreEqual(Vector2.zero, f.RightStick);
        }

        [Test]
        public void Flight_Normal_CasterStickPointsAtTarget()
        {
            ModeDemoFrame f = At(ModeDemoSim.SwingTime + ModeDemoSim.FlightTime * 0.5f);
            Assert.AreEqual(ActiveArm.None, f.Holding);
            Assert.AreEqual(ActiveArm.Right, f.Caster);
            Assert.AreEqual(ModeStickRole.Aim, f.RightRole);
            Assert.Less(Vector2.Angle(f.RightStick, f.Node - f.Position), 0.1f);
        }

        [Test]
        public void Flight_Assisted_NoStickAims()
        {
            ModeDemoFrame f = At(ModeDemoSim.SwingTime + ModeDemoSim.FlightTime * 0.5f, NodeAimMode.Auto);
            Assert.AreNotEqual(ModeStickRole.Aim, f.LeftRole);
            Assert.AreNotEqual(ModeStickRole.Aim, f.RightRole);
        }

        [Test]
        public void HeldTrigger_IsTheHoldingArm([Values(LeftSwing, ModeDemoSim.SwingTime + 0.3f, RightSwing)] float t)
        {
            ModeDemoFrame f = At(t + 0.1f);
            Assert.AreEqual(f.Holding == ActiveArm.Left, f.LeftTrigger);
            Assert.AreEqual(f.Holding == ActiveArm.Right, f.RightTrigger);
        }

        [TestCase(NodeAimMode.Classic, SwingStickMode.EachArm,
            ModeStickTags.Swing | ModeStickTags.Aim, ModeStickTags.Swing | ModeStickTags.Aim)]
        [TestCase(NodeAimMode.Classic, SwingStickMode.LeftStick, ModeStickTags.Swing | ModeStickTags.Aim,
            ModeStickTags.Aim)]
        [TestCase(NodeAimMode.Auto, SwingStickMode.EachArm, ModeStickTags.Swing, ModeStickTags.Swing)]
        [TestCase(NodeAimMode.Auto, SwingStickMode.LeftStick, ModeStickTags.Swing, ModeStickTags.None)]
        public void Tags_MatchPlanTable(NodeAimMode aim, SwingStickMode swing, ModeStickTags left, ModeStickTags right)
        {
            Assert.AreEqual(left, ModeDemoSim.Tags(aim, swing, ActiveArm.Left));
            Assert.AreEqual(right, ModeDemoSim.Tags(aim, swing, ActiveArm.Right));
        }

        [Test]
        public void Loop_ClosesAndNeverJumps()
        {
            Assert.Less(Vector2.Distance(At(0f).Position, At(ModeDemoSim.Period - 1e-4f).Position), 1f);
            const float dt = 1f / 240f;
            Vector2 previous = At(0f).Position;
            for (float t = dt; t <= ModeDemoSim.Period + dt; t += dt)
            {
                Vector2 current = At(t).Position;
                Assert.Less(Vector2.Distance(previous, current), 6f, $"t={t}");
                previous = current;
            }
        }
    }
}
