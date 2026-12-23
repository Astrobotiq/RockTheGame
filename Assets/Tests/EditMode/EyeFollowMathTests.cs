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

        // BA7: stüdyonun bakışı sprite pikseli / 24; göz bebeği kendi sınırından çıkmaz.
        [Test]
        public void PupilPoseStaysInsideTheLimit()
        {
            Assert.AreEqual(new Vector2(1f / 24f, 0f), EyeFollowMath.PupilPose(new Vector3(1f / 24f, 0f, 1f), 0.1f));
            var clamped = EyeFollowMath.PupilPose(new Vector3(-3.25f / 24f, 3f / 24f, 0f), 0.1f);
            Assert.AreEqual(0.1f, clamped.magnitude, 1e-5f);
            Assert.Less(clamped.x, 0f);
            Assert.Greater(clamped.y, 0f);
        }

        // Kırpma şeridi: boş, ince, yarım, kapalı, yarım, ince, boş. 0 açık, 3 kapalı.
        [TestCase(0f, 0)]
        [TestCase(0.1f, 0)]
        [TestCase(0.35f, 1)]
        [TestCase(0.6f, 2)]
        [TestCase(0.8f, 2)]
        [TestCase(0.9f, 3)]
        [TestCase(1f, 3)]
        public void LidPicksTheNearestBlinkFrame(float lid, int frame) =>
            Assert.AreEqual(frame, EyeFollowMath.LidFrame(lid, 7));

        [Test]
        public void NoOffset_KeepsPreviousBehaviour()
        {
            Assert.AreEqual(Default, EyeFollowMath.LocalPosition(Default, Vector2.zero, false));
            Assert.AreEqual(new Vector3(-0.2f, 0.5f, -1f), EyeFollowMath.LocalPosition(Default, Vector2.zero, true));
        }
    }
}
