using New_Scripts.Collectible;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    /// <summary>
    /// Kavanoz zincirinin Verlet ipi (docs/peri-kavanoz-etkilesim-ses-plani.md A2–A3): tavan uçları sabit, ip boyu uzamaz,
    /// sönüm salınımı azaltır, kavanozun sapması sınırlı, kavanoz ayrılınca ip yerçekimi yönüne sarkar, V geri oturur.
    /// </summary>
    public class FairyJarRopeTests
    {
        private const float Dt = 0.02f;
        private const int Segments = 8;
        private const int Iterations = 12;
        private const float Damping = 1.5f;
        private const float MaxOffset = 0.5f;
        private static readonly Vector2 Down = new Vector2(0f, -30f);

        private static FairyJarRope Single() =>
            new FairyJarRope(new[] { new Vector2(0f, 3f) }, Vector2.zero, Segments);

        private static FairyJarRope V() =>
            new FairyJarRope(new[] { new Vector2(-1.5f, 2.6f), new Vector2(1.5f, 2.6f) }, Vector2.zero, Segments);

        private static void Run(FairyJarRope rope, float seconds, Vector2 gravity, float damping = Damping)
        {
            for (float t = 0f; t < seconds; t += Dt) rope.Step(Dt, gravity, damping, Iterations, MaxOffset);
        }

        private static float MaxStretch(FairyJarRope rope)
        {
            var buf = new Vector2[rope.RopePointCapacity];
            float worst = 0f;
            for (int r = 0; r < rope.RopeCount; r++)
            {
                int n = rope.GetRopePoints(r, buf);
                float total = 0f;
                for (int k = 1; k < n; k++) total += Vector2.Distance(buf[k - 1], buf[k]);
                // Dinlenme boyu tavan ucundan kavanoza düz çizgi (bağ boylarının toplamı).
                float rest = Vector2.Distance(buf[0], rope.JarRest);
                if (!rope.JarAttached) rest *= (n - 1) / (float)(n);
                worst = Mathf.Max(worst, total / rest - 1f);
            }
            return worst;
        }

        [Test]
        public void AtRest_StaysAtRest()
        {
            var rope = Single();
            Run(rope, 2f, Down);
            Assert.That(Vector2.Distance(rope.JarPosition, rope.JarRest), Is.LessThan(0.05f));
        }

        [Test]
        public void V_AtRest_RopesStayStraight()
        {
            var rope = V();
            Run(rope, 3f, Down);
            Assert.That(MaxStretch(rope), Is.LessThan(0.02f), "Dinlenmedeki V ipi bükülmemeli (uzamamalı)");
        }

        [Test]
        public void Anchor_NeverMoves()
        {
            var rope = V();
            rope.AddVelocity(FairyJarRope.JarIndex, new Vector2(6f, 4f), Dt);
            rope.AddVelocity(rope.RopeParticle(0, 0), new Vector2(50f, 0f), Dt); // sabit uç: yok sayılır
            Run(rope, 1f, Down);
            Assert.That(rope.GetPosition(rope.RopeParticle(0, 0)), Is.EqualTo(new Vector2(-1.5f, 2.6f)));
            Assert.That(rope.GetPosition(rope.RopeParticle(1, 0)), Is.EqualTo(new Vector2(1.5f, 2.6f)));
        }

        [Test]
        public void Rope_DoesNotStretchMuch_WhenPushed()
        {
            var rope = Single();
            rope.AddVelocity(FairyJarRope.JarIndex, new Vector2(5f, 0f), Dt);
            float worst = 0f;
            for (float t = 0f; t < 2f; t += Dt)
            {
                rope.Step(Dt, Down, Damping, Iterations, MaxOffset);
                worst = Mathf.Max(worst, MaxStretch(rope));
            }
            Assert.That(worst, Is.LessThan(0.03f), "İp %3'ten fazla uzamamalı");
        }

        [Test]
        public void Push_MovesJar_ThenDampingSettlesIt()
        {
            var rope = Single();
            rope.AddVelocity(FairyJarRope.JarIndex, new Vector2(3f, 0f), Dt);
            float early = 0f;
            for (float t = 0f; t < 0.6f; t += Dt)
            {
                rope.Step(Dt, Down, Damping, Iterations, MaxOffset);
                early = Mathf.Max(early, Mathf.Abs(rope.JarPosition.x));
            }
            Assert.That(early, Is.GreaterThan(0.1f), "İtilen kavanoz görünür biçimde sallanmalı");

            Run(rope, 4f, Down);
            float late = 0f;
            for (float t = 0f; t < 0.6f; t += Dt)
            {
                rope.Step(Dt, Down, Damping, Iterations, MaxOffset);
                late = Mathf.Max(late, Mathf.Abs(rope.JarPosition.x));
            }
            Assert.That(late, Is.LessThan(early * 0.25f), "Sönüm salınımı azaltmalı");
        }

        [Test]
        public void JarOffset_IsLimited()
        {
            var rope = Single();
            rope.AddVelocity(FairyJarRope.JarIndex, new Vector2(40f, 0f), Dt);
            float worst = 0f;
            for (float t = 0f; t < 1f; t += Dt)
            {
                rope.Step(Dt, Down, Damping, Iterations, MaxOffset);
                worst = Mathf.Max(worst, Vector2.Distance(rope.JarPosition, rope.JarRest));
            }
            Assert.That(worst, Is.LessThanOrEqualTo(MaxOffset + 0.05f));
        }

        [Test]
        public void V_Pushed_ReturnsToRest()
        {
            var rope = V();
            rope.AddVelocity(FairyJarRope.JarIndex, new Vector2(4f, 0f), Dt);
            float moved = 0f;
            for (float t = 0f; t < 0.5f; t += Dt)
            {
                rope.Step(Dt, Down, Damping, Iterations, MaxOffset);
                moved = Mathf.Max(moved, Vector2.Distance(rope.JarPosition, rope.JarRest));
            }
            Assert.That(moved, Is.GreaterThan(0.05f), "V'de de itilen kavanoz kıpırdamalı");
            Run(rope, 5f, Down);
            Assert.That(Vector2.Distance(rope.JarPosition, rope.JarRest), Is.LessThan(0.05f), "V dinlenmeye dönmeli");
        }

        [TestCase(-1f)]
        [TestCase(1f)]
        public void Released_RopeHangsAlongGravity(float gravitySign)
        {
            var rope = V();
            rope.ReleaseJar();
            Vector2 g = new Vector2(0f, 30f * gravitySign);
            Run(rope, 6f, g, damping: 3f);
            var buf = new Vector2[rope.RopePointCapacity];
            for (int r = 0; r < rope.RopeCount; r++)
            {
                int n = rope.GetRopePoints(r, buf);
                Assert.That(n, Is.EqualTo(Segments), "Ayrılınca kavanoz ipin parçası değil");
                Vector2 anchor = buf[0], end = buf[n - 1];
                Assert.That(Mathf.Abs(end.x - anchor.x), Is.LessThan(0.15f), "Serbest uç tavan ucunun hizasına sarkmalı");
                Assert.That(Mathf.Sign(end.y - anchor.y), Is.EqualTo(gravitySign), "Serbest uç yerçekimi yönünde olmalı");
            }
        }

        [Test]
        public void Released_JarIgnoresPushes()
        {
            var rope = Single();
            rope.ReleaseJar();
            Vector2 before = rope.JarPosition;
            rope.AddVelocity(FairyJarRope.JarIndex, new Vector2(10f, 0f), Dt);
            Run(rope, 0.5f, Down);
            Assert.That(rope.JarPosition, Is.EqualTo(before));
        }

        [Test]
        public void Reset_RestoresRestAndAttachment()
        {
            var rope = V();
            rope.ReleaseJar();
            Run(rope, 1f, Down);
            rope.Reset();
            Assert.IsTrue(rope.JarAttached);
            Assert.That(rope.JarPosition, Is.EqualTo(rope.JarRest));
            Assert.That(rope.GetVelocity(rope.RopeParticle(0, 3), Dt), Is.EqualTo(Vector2.zero));
        }

        // Zemin y = 0: yukarıdan aşağı geçen nokta yüzeyde durur.
        private static bool Floor(Vector2 from, Vector2 to, out Vector2 point, out Vector2 normal)
        {
            point = default;
            normal = Vector2.up;
            if (from.y < 0f || to.y >= 0f) return false;
            float t = from.y / (from.y - to.y);
            point = Vector2.Lerp(from, to, t);
            return true;
        }

        [Test]
        public void LooseRope_RestsOnFloor_DoesNotFallThrough()
        {
            // İp 4 birim, yatay başlar, tavan ucu zeminden 2 birim yukarıda: bırakılınca zemine yığılır.
            var rope = new FairyJarRope(new[] { new Vector2(0f, 2f) }, new Vector2(4f, 2f), Segments);
            rope.ReleaseJar();
            float lowest = float.MaxValue;
            for (float t = 0f; t < 4f; t += Dt)
            {
                rope.Step(Dt, Down, Damping, Iterations, MaxOffset);
                rope.ResolveCollisions(Floor, 0.02f, 0.3f);
                for (int i = 1; i < rope.ParticleCount; i++) lowest = Mathf.Min(lowest, rope.GetPosition(i).y);
            }
            Assert.That(lowest, Is.GreaterThanOrEqualTo(-0.001f), "İp noktası zeminin altına geçmemeli");
        }

        [Test]
        public void WithoutCollisions_RopeWouldPassThrough()
        {
            var rope = new FairyJarRope(new[] { new Vector2(0f, 2f) }, new Vector2(4f, 2f), Segments);
            rope.ReleaseJar();
            Run(rope, 2f, Down);
            Assert.That(rope.GetPosition(rope.RopeParticle(0, Segments - 1)).y, Is.LessThan(-0.5f), "Kurulum: çarpışmasız ip zemini geçer");
        }
    }
}
