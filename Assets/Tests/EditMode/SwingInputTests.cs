using New_Scripts.Player;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class SwingInputTests
    {
        private static readonly Vector2 Left = new Vector2(-0.6f, 0.2f);
        private static readonly Vector2 Right = new Vector2(1f, -0.3f);

        [Test]
        public void EachArm_PumpsWithOwnStick()
        {
            Assert.AreEqual(Left, SwingInput.PumpStick(SwingStickMode.EachArm, ActiveArm.Left, Left, Right));
            Assert.AreEqual(Right, SwingInput.PumpStick(SwingStickMode.EachArm, ActiveArm.Right, Left, Right));
        }

        [Test]
        public void LeftStick_PumpsWithLeftOnBothArms()
        {
            Assert.AreEqual(Left, SwingInput.PumpStick(SwingStickMode.LeftStick, ActiveArm.Left, Left, Right));
            Assert.AreEqual(Left, SwingInput.PumpStick(SwingStickMode.LeftStick, ActiveArm.Right, Left, Right));
        }

        [Test]
        public void Dual_EachArmAverages_LeftStickTakesFullLeft()
        {
            Assert.AreEqual(0.2f, SwingInput.DualX(SwingStickMode.EachArm, Left, Right), 1e-5f);
            Assert.AreEqual(-0.6f, SwingInput.DualX(SwingStickMode.LeftStick, Left, Right), 1e-5f);
        }

        [Test]
        public void FreeArm_LeftStickMode_TiltedRightStickAims_OtherwiseOwn()
        {
            Assert.AreEqual(Right, SwingInput.FreeArmAim(SwingStickMode.LeftStick, Left, Right));
            Assert.AreEqual(Left, SwingInput.FreeArmAim(SwingStickMode.LeftStick, Left, Vector2.zero));
            Assert.AreEqual(Left, SwingInput.FreeArmAim(SwingStickMode.LeftStick, Left,
                Vector2.right * (DashDirection.DeadZone * 0.5f)));
        }

        [Test]
        public void FreeArm_EachArm_AimsWithOwnStick()
        {
            Assert.AreEqual(Left, SwingInput.FreeArmAim(SwingStickMode.EachArm, Left, Right));
        }
    }
}
