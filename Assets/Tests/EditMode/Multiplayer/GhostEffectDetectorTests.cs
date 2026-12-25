using System.Collections.Generic;
using NUnit.Framework;
using New_Scripts.Multiplayer.Ghost;
using New_Scripts.Player;
using UnityEngine;

namespace RockTheGame.Tests.Multiplayer
{
    /// <summary>
    /// Hayaletin efektini yalnız pozdan bulan kurallar (docs/hayalet-efekt-plani.md, HZ2). Pozlar ağdaki gibi 20 ve 30 Hz,
    /// ayrıca kare başına ara değerlenmiş olarak verilir.
    /// </summary>
    public class GhostEffectDetectorTests
    {
        private const float HardLandSpeed = 28f;
        private const float RunInterval = 0.33f;

        private PlayerStatsSO _stats;

        [SetUp]
        public void SetUp()
        {
            _stats = ScriptableObject.CreateInstance<PlayerStatsSO>();
            _stats.MaxRun = 12.857f;
            _stats.JumpSpeed = 15f;
            _stats.MaxFall = 22.857f;
            _stats.SuperJumpH = 37.14f;
            _stats.DashDistance = 5f;
            _stats.DashDuration = 0.15f;
            _stats.SlingDashSpeed = 70f;
            _stats.SlingDashDuration = 0.3f;
            _stats.SlingshotSwapMinSpeed = 20f;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_stats);

        // ---------------- Yardımcılar ----------------

        /// <summary>Bir örnek: hız (işaretli, dünya) ve bayraklar; konum hızdan yürütülür.</summary>
        private struct Sample
        {
            public Vector2 Velocity;
            public bool Grounded, Dashing, Swinging, Wall, Gathering, Launching, Flipped, FacingLeft, Hidden, Bubble;
            public byte DashCount;
        }

        private static Sample Air(float x, float y) => new Sample { Velocity = new Vector2(x, y) };
        private static Sample Ground(float x) => new Sample { Velocity = new Vector2(x, 0f), Grounded = true };
        private static Sample Dash(float x, float y, byte count) =>
            new Sample { Velocity = new Vector2(x, y), Dashing = true, DashCount = count };

        private sealed class Run
        {
            public readonly List<GhostBurst> Bursts = new List<GhostBurst>();
            public readonly HashSet<GhostTrail> Trails = new HashSet<GhostTrail>();
            public GhostTrail Last;

            public int Count(GhostBurstKind kind)
            {
                int n = 0;
                foreach (var b in Bursts) if (b.Kind == kind) n++;
                return n;
            }
        }

        private static GhostPose Pose(Sample s, Vector2 position) => new GhostPose
        {
            Position = position,
            Speed = Mathf.Abs(s.Velocity.x),
            VerticalVelocity = s.Velocity.y,
            IsGrounded = s.Grounded,
            IsDashing = s.Dashing,
            IsSwinging = s.Swinging,
            IsWallSliding = s.Wall,
            DashCount = s.DashCount,
            GravityFlipped = s.Flipped,
            FacingRight = !s.FacingLeft ^ s.Flipped,
            IsHidden = s.Hidden,
            InBubble = s.Bubble
        };

        private Run Feed(int hz, params Sample[] samples)
        {
            var detector = new GhostEffectDetector();
            var run = new Run();
            var position = Vector2.zero;
            float dt = 1f / hz;
            foreach (var s in samples)
            {
                position += s.Velocity * dt;
                detector.Step(Pose(s, position), s.Gathering, s.Launching, _stats, HardLandSpeed, RunInterval, dt);
                run.Bursts.AddRange(detector.Bursts);
                run.Trails.Add(detector.Trail);
                run.Last = detector.Trail;
            }
            return run;
        }

        private static Sample[] Repeat(Sample sample, float seconds, int hz)
        {
            var list = new Sample[Mathf.RoundToInt(seconds * hz)];
            for (int i = 0; i < list.Length; i++) list[i] = sample;
            return list;
        }

        private static Sample[] Join(params Sample[][] parts)
        {
            var list = new List<Sample>();
            foreach (var part in parts) list.AddRange(part);
            return list.ToArray();
        }

        private static void AssertOnly(Run run, params GhostTrail[] allowed)
        {
            var set = new HashSet<GhostTrail>(allowed) { GhostTrail.None };
            foreach (var trail in run.Trails) Assert.IsTrue(set.Contains(trail), $"beklenmeyen iz: {trail}");
        }

        // ---------------- Yer ----------------

        [TestCase(20)]
        [TestCase(30)]
        public void Running_PuffsAtInterval_NoTrail(int hz)
        {
            var run = Feed(hz, Repeat(Ground(12.857f), 1f, hz));

            Assert.That(run.Count(GhostBurstKind.Run), Is.InRange(3, 4));
            Assert.Less(run.Bursts[0].Direction.x, 0f, "toz gidişin tersine açılır");
            Assert.AreEqual(run.Count(GhostBurstKind.Run), run.Bursts.Count);
            AssertOnly(run);
        }

        [TestCase(20)]
        [TestCase(30)]
        public void Jump_ThenLand_OnePuffEach_NoTrail(int hz)
        {
            var run = Feed(hz, Join(Repeat(Ground(0f), 0.2f, hz), Repeat(Air(5f, 15f), 0.2f, hz),
                Repeat(Air(5f, -15f), 0.2f, hz), Repeat(Ground(0f), 0.2f, hz)));

            Assert.AreEqual(1, run.Count(GhostBurstKind.Jump));
            Assert.AreEqual(1, run.Count(GhostBurstKind.SoftLand));
            Assert.AreEqual(0, run.Count(GhostBurstKind.HardLand));
            AssertOnly(run);
        }

        [TestCase(20)]
        [TestCase(30)]
        public void FastFall_Trail_ThenHardLand(int hz)
        {
            var run = Feed(hz, Join(Repeat(Air(0f, -34f), 0.3f, hz), Repeat(Ground(0f), 0.1f, hz)));

            Assert.IsTrue(run.Trails.Contains(GhostTrail.FastFall));
            Assert.AreEqual(GhostTrail.None, run.Last);
            Assert.AreEqual(1, run.Count(GhostBurstKind.HardLand));
            AssertOnly(run, GhostTrail.FastFall);
        }

        [TestCase(20)]
        [TestCase(30)]
        public void NormalFall_AtMaxFall_NoTrail(int hz) => AssertOnly(Feed(hz, Repeat(Air(5f, -22.857f), 0.5f, hz)));

        // ---------------- Dash ----------------

        [TestCase(20)]
        [TestCase(30)]
        public void Dash_OneBurstOpensBackwards_AndTrail(int hz)
        {
            var run = Feed(hz, Join(Repeat(Air(5f, 0f), 0.2f, hz), Repeat(Dash(33.3f, 0f, 1), 0.15f, hz),
                Repeat(Air(22.857f, 0f), 0.1f, hz)));

            Assert.AreEqual(1, run.Count(GhostBurstKind.Dash));
            Assert.Greater(run.Bursts[0].Direction.x, 0.99f, "yön gidiş yönü; prefab tersine döndürür");
            Assert.IsTrue(run.Trails.Contains(GhostTrail.Dash));
            Assert.AreEqual(GhostTrail.None, run.Last);
            AssertOnly(run, GhostTrail.Dash);
        }

        [TestCase(20)]
        [TestCase(30)]
        public void DashUp_Exit_IsNotLaunchPadOrHyper(int hz)
        {
            var run = Feed(hz, Join(Repeat(Air(0f, 0f), 0.1f, hz), Repeat(Dash(0f, 33.3f, 1), 0.15f, hz),
                Repeat(Air(0f, 22.857f * 0.75f), 0.1f, hz), Repeat(Air(0f, 5f), 0.2f, hz)));

            AssertOnly(run, GhostTrail.Dash);
        }

        [TestCase(20)]
        [TestCase(30)]
        public void Wallbounce_AfterUpDash_NoTrailNoWallJump(int hz)
        {
            var run = Feed(hz, Join(Repeat(Dash(0f, 33.3f, 1), 0.1f, hz), Repeat(Air(-24.3f, 22.857f), 0.25f, hz),
                Repeat(Air(-20f, 10f), 0.2f, hz)));

            AssertOnly(run, GhostTrail.Dash);
            Assert.AreEqual(0, run.Count(GhostBurstKind.WallJump));
        }

        [TestCase(20)]
        [TestCase(30)]
        public void Hyper_AfterDash_TrailUntilLanding(int hz)
        {
            var run = Feed(hz, Join(Repeat(Ground(12f), 0.1f, hz), Repeat(Dash(33.3f, 0f, 1), 0.1f, hz),
                Repeat(Air(46.4f, 7.5f), 0.2f, hz), Repeat(Air(30f, -5f), 0.2f, hz)));

            Assert.AreEqual(GhostTrail.Hyper, run.Last);

            var landed = Feed(hz, Join(Repeat(Dash(33.3f, 0f, 1), 0.1f, hz), Repeat(Air(46.4f, 7.5f), 0.2f, hz),
                Repeat(Ground(30f), 0.1f, hz)));
            Assert.AreEqual(GhostTrail.None, landed.Last);
        }

        [TestCase(20)]
        [TestCase(30)]
        public void DashThenPlainJump_IsNotHyper(int hz)
        {
            var run = Feed(hz, Join(Repeat(Dash(33.3f, 0f, 1), 0.15f, hz), Repeat(Air(22.857f, 15f), 0.2f, hz)));

            AssertOnly(run, GhostTrail.Dash);
        }

        // ---------------- Salınım, launch pad, duvar ----------------

        [TestCase(20)]
        [TestCase(30)]
        public void FastSwing_AndRelease_IsNotHyperOrPad(int hz)
        {
            var swing = new Sample { Velocity = new Vector2(34f, 25f), Swinging = true };
            var run = Feed(hz, Join(Repeat(swing, 0.3f, hz), Repeat(Air(34f, 25f), 0.2f, hz), Repeat(Air(30f, 5f), 0.2f, hz)));

            Assert.IsTrue(run.Trails.Contains(GhostTrail.Swing));
            AssertOnly(run, GhostTrail.Swing);
        }

        [TestCase(20)]
        [TestCase(30)]
        public void LaunchPad_TrailWhileRising(int hz)
        {
            var samples = new List<Sample>();
            samples.AddRange(Repeat(Air(0f, -10f), 0.1f, hz));
            for (float vy = 36f; vy > 1f; vy -= 128f / hz) samples.Add(Air(0f, vy));
            var run = Feed(hz, samples.ToArray());

            Assert.AreEqual(GhostTrail.LaunchPad, run.Last, "yükseliş bitene kadar sürer");
            AssertOnly(run, GhostTrail.LaunchPad);

            samples.Add(Air(0f, -5f));
            Assert.AreEqual(GhostTrail.None, Feed(hz, samples.ToArray()).Last);
        }

        [TestCase(20)]
        [TestCase(30)]
        public void GravityFlipWhileFalling_IsNotLaunchPad(int hz)
        {
            var flipped = new Sample { Velocity = new Vector2(0f, -22f), Flipped = true };
            var run = Feed(hz, Join(Repeat(Air(0f, -22f), 0.2f, hz), Repeat(flipped, 0.3f, hz)));

            AssertOnly(run);
        }

        [TestCase(20)]
        [TestCase(30)]
        public void WallJump_FromSlide_OnePuffAtTheWall(int hz)
        {
            var slide = new Sample { Velocity = new Vector2(0f, -3f), Wall = true };
            var run = Feed(hz, Join(Repeat(slide, 0.2f, hz), Repeat(Air(-18.57f, 15f), 0.2f, hz)));

            Assert.AreEqual(1, run.Count(GhostBurstKind.WallJump));
            var burst = run.Bursts[0];
            Assert.AreEqual(1f, burst.Direction.x, "duvar sağda (bakış yönü)");
            Assert.AreEqual(0f, burst.Position.x, 0.01f, "toz duvarda kalır");
            AssertOnly(run);
        }

        [TestCase(20)]
        [TestCase(30)]
        public void LedgeHop_TowardTheWall_IsNotWallJump(int hz)
        {
            var climb = new Sample { Velocity = new Vector2(0f, 6f), Wall = true };
            var run = Feed(hz, Join(Repeat(climb, 0.2f, hz), Repeat(Air(14.3f, 17.1f), 0.2f, hz)));

            Assert.AreEqual(0, run.Count(GhostBurstKind.WallJump));
            AssertOnly(run);
        }

        // ---------------- Sapan ----------------

        [TestCase(20)]
        [TestCase(30)]
        public void Sling_BurstAndTrail_UntilSlow(int hz)
        {
            var flight = new Sample { Velocity = new Vector2(70f, 0f), Launching = true };
            var run = Feed(hz, Join(Repeat(Air(0f, 0f), 0.1f, hz), Repeat(flight, 0.3f, hz), Repeat(Air(45f, 0f), 0.2f, hz)));

            Assert.AreEqual(1, run.Count(GhostBurstKind.SlingshotLaunch));
            Assert.AreEqual(0, run.Count(GhostBurstKind.SlingshotSlam));
            Assert.AreEqual(GhostTrail.Slingshot, run.Last);
            AssertOnly(run, GhostTrail.Slingshot);

            var slowed = Feed(hz, Join(Repeat(flight, 0.3f, hz), Repeat(Air(15f, -5f), 0.1f, hz)));
            Assert.AreEqual(GhostTrail.None, slowed.Last);
        }

        [TestCase(20)]
        [TestCase(30)]
        public void Sling_CutShort_SlamsInTravelDirection(int hz)
        {
            var flight = new Sample { Velocity = new Vector2(70f, -5f), Launching = true };
            var run = Feed(hz, Join(Repeat(flight, 0.1f, hz), Repeat(Air(0f, 0f), 0.2f, hz)));

            Assert.AreEqual(1, run.Count(GhostBurstKind.SlingshotSlam));
            var slam = run.Bursts.Find(b => b.Kind == GhostBurstKind.SlingshotSlam);
            Assert.Greater(slam.Direction.x, 0.9f);
            Assert.AreEqual(GhostTrail.None, run.Last);
        }

        [TestCase(20)]
        [TestCase(30)]
        public void Sling_CaughtByNode_IsNotSlam(int hz)
        {
            var flight = new Sample { Velocity = new Vector2(70f, 0f), Launching = true };
            var swing = new Sample { Velocity = new Vector2(10f, 0f), Swinging = true };
            var run = Feed(hz, Join(Repeat(flight, 0.1f, hz), Repeat(swing, 0.2f, hz)));

            Assert.AreEqual(0, run.Count(GhostBurstKind.SlingshotSlam));
            Assert.AreEqual(GhostTrail.Swing, run.Last);
        }

        // ---------------- Ara değerli kareler ve kesinti ----------------

        /// <summary>Ağdaki örnekler 144 fps'te çizilir: hız ve konum ara değerlenir, bayraklar eski örnekten gelir.</summary>
        private Run FeedInterpolated(int hz, params Sample[] samples)
        {
            var detector = new GhostEffectDetector();
            var run = new Run();
            var positions = new Vector2[samples.Length];
            for (int i = 1; i < samples.Length; i++) positions[i] = positions[i - 1] + samples[i].Velocity / hz;
            const float dt = 1f / 144f;
            for (float time = 0f; time < (samples.Length - 1f) / hz; time += dt)
            {
                int i = Mathf.FloorToInt(time * hz);
                float t = time * hz - i;
                var pose = Pose(samples[i], Vector2.Lerp(positions[i], positions[i + 1], t));
                pose.Speed = Mathf.Lerp(Mathf.Abs(samples[i].Velocity.x), Mathf.Abs(samples[i + 1].Velocity.x), t);
                pose.VerticalVelocity = Mathf.Lerp(samples[i].Velocity.y, samples[i + 1].Velocity.y, t);
                detector.Step(pose, samples[i].Gathering, samples[i].Launching, _stats, HardLandSpeed, RunInterval, dt);
                run.Bursts.AddRange(detector.Bursts);
                run.Trails.Add(detector.Trail);
                run.Last = detector.Trail;
            }
            return run;
        }

        [TestCase(20)]
        [TestCase(30)]
        public void Interpolated_DashRamp_IsNotPadOrFastFall(int hz)
        {
            var up = FeedInterpolated(hz, Join(Repeat(Air(0f, 0f), 0.2f, hz), Repeat(Dash(0f, 33.3f, 1), 0.15f, hz),
                Repeat(Air(0f, 17f), 0.1f, hz)));
            AssertOnly(up, GhostTrail.Dash);
            Assert.AreEqual(1, up.Count(GhostBurstKind.Dash));

            var down = FeedInterpolated(hz, Join(Repeat(Air(0f, -5f), 0.2f, hz), Repeat(Dash(0f, -33.3f, 1), 0.15f, hz),
                Repeat(Air(0f, -22f), 0.2f, hz)));
            AssertOnly(down, GhostTrail.Dash);
        }

        [TestCase(20)]
        [TestCase(30)]
        public void Interpolated_HyperAndPadStillDetected(int hz)
        {
            var hyper = FeedInterpolated(hz, Join(Repeat(Dash(33.3f, 0f, 1), 0.15f, hz), Repeat(Air(46.4f, 7.5f), 0.3f, hz)));
            Assert.AreEqual(GhostTrail.Hyper, hyper.Last);

            var samples = new List<Sample>();
            samples.AddRange(Repeat(Air(0f, -10f), 0.2f, hz));
            for (float vy = 36f; vy > 1f; vy -= 128f / hz) samples.Add(Air(0f, vy));
            Assert.IsTrue(FeedInterpolated(hz, samples.ToArray()).Trails.Contains(GhostTrail.LaunchPad));
        }

        [TestCase(20)]
        [TestCase(30)]
        public void Interpolated_WallJump_OnePuff(int hz)
        {
            var slide = new Sample { Velocity = new Vector2(0f, -3f), Wall = true };
            var run = FeedInterpolated(hz, Join(Repeat(slide, 0.2f, hz), Repeat(Air(-18.57f, 15f), 0.3f, hz)));

            Assert.AreEqual(1, run.Count(GhostBurstKind.WallJump));
        }

        [Test]
        public void HiddenOrBubble_NoTrailNoBurst_AndHistoryForgotten()
        {
            var hidden = new Sample { Velocity = new Vector2(33f, 0f), Dashing = true, DashCount = 1, Hidden = true };
            var bubble = new Sample { Velocity = new Vector2(0f, 30f), Bubble = true };
            var run = Feed(20, Join(Repeat(hidden, 0.2f, 20), Repeat(bubble, 0.3f, 20), Repeat(Ground(0f), 0.1f, 20)));

            Assert.IsEmpty(run.Bursts);
            AssertOnly(run);
        }
    }
}
