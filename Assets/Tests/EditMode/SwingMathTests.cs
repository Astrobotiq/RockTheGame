using New_Scripts.Player;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests.EditMode
{
    /// <summary>Tek kanca sarkacının saf kuralı (bozulmamali-davranislar.md S5–S8, kanca v3).</summary>
    public class SwingMathTests
    {
        private const float G = 128.57f, Dt = 1f / 60f;
        private static readonly Vector2 Gravity = new Vector2(0f, -G);
        private static readonly Vector2 Anchor = Vector2.zero;

        /// <summary>Dipten <paramref name="speed"/> ile başlar; tam tur ya da dönüş noktasına kadar adımlar.</summary>
        private static void FromBottom(float rope, float speed, out Vector2 pos, out float s)
        {
            pos = Anchor + Vector2.down * rope;
            s = speed; // dipte +t = +x yönü
        }

        [TestCase(1.5f, 1.3f)]
        [TestCase(3f, 1.3f)]
        [TestCase(8f, 1.1f)]
        [TestCase(1.5f, 2f)]
        public void S6_FullLoop_LosesLessThanOnePercent(float rope, float loopFactor)
        {
            float start = loopFactor * Mathf.Sqrt(5f * G * rope);
            FromBottom(rope, start, out Vector2 pos, out float s);

            float turned = 0f;
            Vector2 prev = pos - Anchor;
            for (int i = 0; i < 2000 && turned < 2f * Mathf.PI; i++)
            {
                SwingMath.Step(Anchor, ref pos, ref s, rope, Gravity, Dt);
                Vector2 cur = pos - Anchor;
                turned += Vector2.SignedAngle(prev, cur) * Mathf.Deg2Rad;
                prev = cur;
            }

            Assert.GreaterOrEqual(turned, 2f * Mathf.PI, "tam tur atmalı");
            // Tam tura yakın bir noktada enerji: v²/2 + g·h, h dipten yükseklik.
            float h = pos.y - (Anchor.y - rope);
            float energy = 0.5f * s * s + G * h;
            float startEnergy = 0.5f * start * start;
            Assert.That(energy / startEnergy, Is.InRange(0.99f, 1.01f), $"enerji oranı {energy / startEnergy:F4}");
        }

        [TestCase(5f, 20f)]
        [TestCase(8f, 30f)]
        [TestCase(3f, 10f)]
        public void S5_RisesToVSquaredOver2g(float rope, float speed)
        {
            FromBottom(rope, speed, out Vector2 pos, out float s);
            float peak = pos.y;
            for (int i = 0; i < 2000 && s > 0f; i++)
            {
                SwingMath.Step(Anchor, ref pos, ref s, rope, Gravity, Dt);
                peak = Mathf.Max(peak, pos.y);
            }

            float rise = peak - (Anchor.y - rope);
            float expected = SwingMath.RiseHeight(speed, G);
            Assert.Less(expected, rope, "test kurulumu: dönüş noktası çapanın altında olmalı");
            Assert.That(rise, Is.EqualTo(expected).Within(expected * 0.05f), $"çıkış {rise:F3}, beklenen {expected:F3}");
        }

        [Test]
        public void Step_KeepsRopeLength()
        {
            const float rope = 4f;
            FromBottom(rope, 35f, out Vector2 pos, out float s);
            for (int i = 0; i < 300; i++)
            {
                SwingMath.Step(Anchor, ref pos, ref s, rope, Gravity, Dt);
                Assert.AreEqual(rope, (pos - Anchor).magnitude, 1e-3f);
            }
        }

        [Test]
        public void Step_InvertedGravity_MirrorsTheSwing()
        {
            const float rope = 4f, speed = 15f;
            FromBottom(rope, speed, out Vector2 down, out float sDown);
            Vector2 up = Anchor + Vector2.up * rope;
            float sUp = -speed; // aynalı: üstte +x yönü −t
            for (int i = 0; i < 40; i++)
            {
                SwingMath.Step(Anchor, ref down, ref sDown, rope, Gravity, Dt);
                SwingMath.Step(Anchor, ref up, ref sUp, rope, -Gravity, Dt);
                Assert.AreEqual(down.x, up.x, 1e-3f);
                Assert.AreEqual(down.y, -up.y, 1e-3f);
            }
        }

        [Test]
        public void S7_EntryKeepsTangentialComponent_DropsRadial()
        {
            Vector2 pos = Anchor + Vector2.down * 3f;              // dipte, teğet +x
            Assert.AreEqual(12f, SwingMath.EntryTangentSpeed(new Vector2(12f, -20f), Anchor, pos), 1e-4f);
            Vector2 side = Anchor + Vector2.right * 3f;            // sağda, teğet +y
            Assert.AreEqual(7f, SwingMath.EntryTangentSpeed(new Vector2(-30f, 7f), Anchor, side), 1e-4f);
        }

        [Test]
        public void S8_PumpStopsAtMax_GravitySpeedIsNotCut()
        {
            Assert.AreEqual(10.5f, SwingMath.Pump(10f, 0.5f, 34f), 1e-4f);
            Assert.AreEqual(34f, SwingMath.Pump(33.8f, 0.5f, 34f), 1e-4f, "pompa sınıra kadar götürür");
            Assert.AreEqual(-34f, SwingMath.Pump(-33.8f, -0.5f, 34f), 1e-4f);
            Assert.AreEqual(40f, SwingMath.Pump(40f, 0.5f, 34f), 1e-4f, "yerçekimiyle kazanılan hız kesilmez");
            Assert.AreEqual(39.5f, SwingMath.Pump(40f, -0.5f, 34f), 1e-4f, "ters pompa yavaşlatır");
        }
    }
}
