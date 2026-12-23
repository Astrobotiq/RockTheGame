using New_Scripts.Player.Visual;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class EyeFollowMathTests
    {
        private static readonly Vector3 Default = new Vector3(0.2f, 0.5f, -1f);

        [Test]
        public void FacingRight_AddsBothAxes()
        {
            var position = EyeFollowMath.LocalPosition(Default, new Vector2(0.1f, -0.25f), false);
            Assert.That(Vector3.Distance(position, new Vector3(0.3f, 0.25f, -1f)), Is.LessThan(1e-5f));
        }

        [Test]
        public void FacingLeft_MirrorsDefaultAndOffsetTogether()
        {
            var position = EyeFollowMath.LocalPosition(Default, new Vector2(0.1f, -0.25f), true);
            Assert.That(Vector3.Distance(position, new Vector3(-0.3f, 0.25f, -1f)), Is.LessThan(1e-5f));
        }

        [Test]
        public void NoOffset_KeepsPreviousBehaviour()
        {
            Assert.AreEqual(Default, EyeFollowMath.LocalPosition(Default, Vector2.zero, false));
            Assert.AreEqual(new Vector3(-0.2f, 0.5f, -1f), EyeFollowMath.LocalPosition(Default, Vector2.zero, true));
        }
    }
}
