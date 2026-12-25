using New_Scripts.Background;
using New_Scripts.Death;
using New_Scripts.Gravity;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class RoomEffectMathTests
    {
        [Test]
        public void Stamp_WritesOnlyNewlyEnteredColumns_InBothDirections()
        {
            var data = new Color[8];
            Assert.IsFalse(BackdropKick.Stamp(data, 0.1f, 0.4f, 3f, 5f)); // ayni sutun
            Assert.IsTrue(BackdropKick.Stamp(data, 0.1f, 1.2f, 3f, 5f));  // 1 ve 2
            Assert.AreEqual(0f, data[0].r);
            Assert.AreEqual(5f, data[1].r);
            Assert.AreEqual(3f, data[2].g);
            Assert.IsTrue(BackdropKick.Stamp(data, 0.1f, -0.6f, 1f, 7f)); // -1 ve -2 sarar
            Assert.AreEqual(7f, data[7].r);
            Assert.AreEqual(7f, data[6].r);
        }

        [Test]
        public void CrownPose_FallsSquashesThenRests()
        {
            CrownStamp.Pose(0f, out Vector2 start, out float high, out float faint);
            Assert.AreEqual(1.15f * 1.9f, start.x, 1e-4f);
            Assert.AreEqual(1.22f, high, 1e-4f);
            Assert.AreEqual(0.3f, faint, 1e-4f);
            CrownStamp.Pose(0.22f, out Vector2 squashed, out _, out _);
            Assert.Greater(squashed.x, squashed.y);
            CrownStamp.Pose(CrownStamp.SettleTime, out Vector2 rest, out float low, out float solid);
            Assert.AreEqual(1.15f, rest.x, 1e-4f);
            Assert.AreEqual(1.15f, rest.y, 1e-4f);
            Assert.AreEqual(0.12f, low, 1e-4f);
            Assert.AreEqual(1f, solid, 1e-4f);
        }

        [Test]
        public void NearMarkedEdge_IgnoresUnmarkedEdges()
        {
            var size = new Vector2(24f, 18f);
            var sides = new Vector4(1f, 1f, 0f, 0f);
            Assert.IsTrue(GravityZoneVisual.NearMarkedEdge(new Vector2(-0.6f, 9f), size, sides, 2f));
            Assert.IsTrue(GravityZoneVisual.NearMarkedEdge(new Vector2(23.2f, 9f), size, sides, 2f));
            Assert.IsFalse(GravityZoneVisual.NearMarkedEdge(new Vector2(12f, 0.2f), size, sides, 2f));
        }
    }
}
