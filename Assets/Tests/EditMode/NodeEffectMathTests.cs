using New_Scripts.Player.Nodes;
using New_Scripts.Player.Nodes.Spiral;
using NUnit.Framework;

namespace RockTheGame.Tests
{
    /// <summary>Beklenen sayılar Efekt Stüdyosu'nun kendi kodundan alındı (tools/efekt-studyosu/js/core.js: rings).</summary>
    public class NodeEffectMathTests
    {
        private static float[] Radii(params (float q, int direction)[] waves)
        {
            var radii = new float[NodeRingWaveMath.Rings];
            float previous = 0f;
            for (int ring = 0; ring < radii.Length; ring++)
            {
                float sum = 0f;
                foreach ((float q, int direction) in waves)
                    sum += NodeRingWaveMath.Offset(ring + 1, q, direction, 1f, 1f, 0.3f);
                previous = radii[ring] = NodeRingWaveMath.Boundary(ring, sum, previous);
            }
            return radii;
        }

        [TestCase(0.2f, 1, new[] { 1.0088f, 2.3795f, 3.5397f, 4.2051f, 5.0216f, 6.0006f, 7f, 8f, 9f, 10f })]
        [TestCase(0.5f, 1, new[] { 1f, 1.9985f, 2.9806f, 3.9342f, 4.9862f, 6.2824f, 7.4728f, 8.208f, 9.0127f, 10f })]
        [TestCase(0.2f, -1, new[] { 1f, 1.9999f, 2.9939f, 3.9028f, 4.5724f, 5.4832f, 6.869f, 8.0762f, 9.0253f, 10f })]
        [TestCase(0.5f, -1, new[] { 0.792f, 1.5272f, 2.7176f, 4.0138f, 5.0658f, 6.0194f, 7.0015f, 8f, 9f, 10f })]
        public void RingWave_MatchesStudio(float q, int direction, float[] expected)
        {
            CollectionAssert.AreEqual(expected, Radii((q, direction)), new Tolerance(0.001f));
        }

        [Test]
        public void RingWave_TwoWavesAddUp()
        {
            var expected = new[] { 0.9997f, 1.9882f, 2.8501f, 3.4737f, 4.5429f, 6.2137f, 7.5508f, 8.2464f, 9.0151f, 10f };
            CollectionAssert.AreEqual(expected, Radii((0.5f, 1), (0.3f, -1)), new Tolerance(0.001f));
        }

        [Test]
        public void RingWave_RestsOutsideItsDuration_AndNeverMovesOuterRing()
        {
            Assert.AreEqual(0f, NodeRingWaveMath.Offset(3f, 0f, 1, 1f, 1f, 0.3f));
            Assert.AreEqual(0f, NodeRingWaveMath.Offset(3f, 1f, -1, 1f, 1f, 0.3f));
            Assert.AreEqual(10f, NodeRingWaveMath.Boundary(9, 5f, 9f));
        }

        [Test]
        public void SpiralPulse_RunsOutwardOnGrab_InwardOnRelease()
        {
            Assert.AreEqual(0.625f, SpiralPulseMath.Position(0.5f, 1), 1e-4f);
            Assert.AreEqual(0.475f, SpiralPulseMath.Position(0.5f, -1), 1e-4f);
            Assert.AreEqual(1f + 0.35f * 0.75f, SpiralPulseMath.DotScale(0.15f, 1, 0.75f), 1e-4f);
            Assert.AreEqual(1f, SpiralPulseMath.DotScale(0.15f, -1, 0.75f), 1e-4f);
            Assert.AreEqual(1f + 0.35f * 0.75f, SpiralPulseMath.DotScale(0.875f, -1, 0.75f), 1e-4f);
        }

        private sealed class Tolerance : System.Collections.IComparer
        {
            private readonly float _delta;
            public Tolerance(float delta) => _delta = delta;
            public int Compare(object x, object y) =>
                System.Math.Abs((float)x - (float)y) <= _delta ? 0 : ((float)x).CompareTo((float)y);
        }
    }
}
