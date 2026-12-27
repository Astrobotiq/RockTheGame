using New_Scripts.Editor;
using New_Scripts.Multiplayer.Ghost;
using New_Scripts.Player;
using New_Scripts.Player.States;
using New_Scripts.Player.Visual;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class BardaAnimationLogicTests
    {
        private const float G = 128f, J = 15f;

        [Test]
        public void OnlyPlayerJumpsRaiseTheSignal()
        {
            Assert.AreEqual(JumpKind.Ground, JumpSignal.FromEntry(AirEntryKind.Jump));
            Assert.AreEqual(JumpKind.Wall, JumpSignal.FromEntry(AirEntryKind.WallJump));
            Assert.AreEqual(JumpKind.Climb, JumpSignal.FromEntry(AirEntryKind.ClimbJump));
            Assert.AreEqual(JumpKind.Hyper, JumpSignal.FromEntry(AirEntryKind.Hyper));
            Assert.AreEqual(JumpKind.Wallbounce, JumpSignal.FromEntry(AirEntryKind.Wallbounce));
            foreach (var kind in new[] { AirEntryKind.Fall, AirEntryKind.WalkOff, AirEntryKind.ClimbHop, AirEntryKind.LaunchPad,
                         AirEntryKind.SwingRelease, AirEntryKind.SlingshotLaunch, AirEntryKind.WallDrop, AirEntryKind.RoomTransitionUp })
                Assert.IsNull(JumpSignal.FromEntry(kind), kind.ToString());
        }

        [TestCase(JumpKind.Ground, false, 0, 0f, JumpClip.Hop)]
        [TestCase(JumpKind.Coyote, false, 0, -0.49f, JumpClip.Hop)]
        [TestCase(JumpKind.Ground, false, 0, 0.5f, JumpClip.Normal, TestName = "BarelyRunningJumpIsNormal")]
        [TestCase(JumpKind.Ground, false, 0, -8f, JumpClip.Normal, TestName = "SlidingToAStopJumpIsNormal")]
        [TestCase(JumpKind.Ground, false, 1, 0f, JumpClip.Normal, TestName = "JumpPushingAWallIsNormal")]
        [TestCase(JumpKind.Ground, true, 0, 0f, JumpClip.Normal, TestName = "DuckJumpIsNormal")]
        [TestCase(JumpKind.Wall, false, 0, 0f, JumpClip.Normal)]
        [TestCase(JumpKind.Climb, false, 0, 0f, JumpClip.Normal)]
        [TestCase(JumpKind.Hyper, false, 0, 0f, JumpClip.Normal)]
        [TestCase(JumpKind.Wallbounce, false, 0, 0f, JumpClip.Normal)]
        public void OnlyAStandingGroundJumpHops(JumpKind kind, bool ducking, int stick, float velocityX, JumpClip expected) =>
            Assert.AreEqual(expected, JumpClipMath.Pick(kind, ducking, stick, velocityX));

        [Test]
        public void HopEndsOnlyWhenTheStickMakesRealHorizontalSpeed()
        {
            Assert.IsTrue(JumpClipMath.KeepsHop(0, 0f));
            Assert.IsTrue(JumpClipMath.KeepsHop(0, 6f), "stick boşken sürüklenme");
            Assert.IsTrue(JumpClipMath.KeepsHop(1, 0f), "duvara basıyor");
            Assert.IsFalse(JumpClipMath.KeepsHop(1, 1.8f));
            Assert.IsFalse(JumpClipMath.KeepsHop(-1, -1.8f));
        }

        [Test]
        public void HopFrameFollowsVerticalSpeed()
        {
            int Frame(float up) => Mathf.RoundToInt(JumpClipMath.HopPhase(up, J) * JumpClipMath.HopFrames);
            Assert.AreEqual(0, Frame(J), "fırlama");
            Assert.AreEqual(1, Frame(J * 0.6f));
            Assert.AreEqual(2, Frame(J * 0.3f));
            Assert.AreEqual(3, Frame(0f), "tepe");
            Assert.AreEqual(4, Frame(-J * 0.3f));
            Assert.AreEqual(5, Frame(-J), "düşme");
            Assert.AreEqual(5, Frame(-J * 3f));
            int last = 0;
            for (float up = J; up > -J; up -= 0.25f)
            {
                Assert.That(Frame(up) - last, Is.InRange(0, 1), $"kare atlanıyor, hız {up}");
                last = Frame(up);
            }
        }

        // Sarkaç: açı (dikeyden, sağa +) ve açısal hız.
        private static float Phase(float degrees, float omega, int facing, int gravitySign = 1, float previous = 0.25f)
        {
            const float length = 3f;
            float a = degrees * Mathf.Deg2Rad;
            var from = new Vector2(Mathf.Sin(a), -Mathf.Cos(a) * gravitySign) * length;
            var velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * gravitySign) * (omega * length);
            return SwingAnimMath.Phase(from, velocity, G, gravitySign, facing, previous);
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void SwingPhaseRunsForwardThenBack(int gravitySign)
        {
            Assert.AreEqual(0.25f, Phase(0f, 3f, 1, gravitySign), 1e-3f, "altta öne");
            Assert.AreEqual(0.5f, Phase(40f, 0f, 1, gravitySign), 1e-3f, "ön uç");
            Assert.AreEqual(0.75f, Phase(0f, -3f, 1, gravitySign), 1e-3f, "altta geri");
            Assert.AreEqual(0f, Phase(-40f, 0f, 1, gravitySign), 1e-3f, "arka uç");
        }

        [Test]
        public void SwingPhaseMirrorsWithFacing()
        {
            Assert.AreEqual(Phase(20f, 2f, 1), Phase(-20f, -2f, -1), 1e-3f);
        }

        [Test]
        public void SwingPhaseIsContinuousOverASwingAndAFullLoop()
        {
            // Sarkaç: genlik 70°.
            float previous = Step(t => (70f * Mathf.Sin(t), 70f * Mathf.Deg2Rad * Mathf.Cos(t) * 6f));
            // Tam tur: açı sürekli döner, hız tepede de aynı yönde.
            previous = Step(t => (Mathf.Repeat(t * Mathf.Rad2Deg + 180f, 360f) - 180f, 8f));

            float Step(System.Func<float, (float angle, float omega)> motion)
            {
                float last = 0f;
                for (int i = 0; i <= 720; i++)
                {
                    var (angle, omega) = motion(i * Mathf.Deg2Rad);
                    float phase = Phase(angle, omega, 1, previous: last);
                    if (i > 0)
                        Assert.Less(Mathf.Abs(Mathf.DeltaAngle(last * 360f, phase * 360f)), 8f, $"adım {i}: {last} -> {phase}");
                    last = phase;
                }
                return last;
            }
        }

        [Test]
        public void SwingPhaseHoldsWhenHanging() => Assert.AreEqual(0.6f, Phase(1f, 0f, 1, previous: 0.6f));

        private static int Jumps(params (float x, float speed, float up, bool blocked)[] samples)
        {
            var detector = new JumpPoseDetector();
            int count = 0;
            foreach (var s in samples)
                if (detector.Step(new Vector2(s.x, 0f), s.speed, s.up, s.blocked, J)) count++;
            return count;
        }

        [Test]
        public void GhostDetectsGroundAndBufferedJumps() => Assert.AreEqual(2, Jumps(
            (0f, 0f, 0f, false), (0f, 0f, J, false), (0f, 0f, J, false), (0f, 0f, 2f, false),
            (0f, 0f, -12f, false), (0f, 0f, J, false)));

        [Test]
        public void GhostDetectsWallToWallWhileRising() => Assert.AreEqual(2, Jumps(
            (0f, 0f, 0f, false), (0.3f, 10f, J, false), (0.6f, 10f, J, false), (0.3f, 11f, J, false), (0f, 11f, J, false)));

        [Test]
        public void GhostIgnoresDashSwingAndLaunchPad()
        {
            Assert.AreEqual(0, Jumps((0f, 0f, 0f, false), (0f, 0f, J, true), (0f, 0f, J, false)), "dash/sallanma");
            Assert.AreEqual(0, Jumps((0f, 0f, 0f, false), (0f, 0f, J * 2f, false)), "launch pad");
        }

        [Test]
        public void ClimbPhaseFollowsTheDistanceClimbedBothWays()
        {
            float half = WallAnimMath.ClimbCycleDistance * 0.5f;
            Assert.AreEqual(0.5f, WallAnimMath.AdvanceClimbPhase(0f, half, 1f), 1e-4f, "yukarı ileri");
            Assert.AreEqual(0.75f, WallAnimMath.AdvanceClimbPhase(0.25f, -half, 1f), 1e-4f, "aşağı geri");
            Assert.AreEqual(0.3f, WallAnimMath.AdvanceClimbPhase(0.3f, 0f, 1f), 1e-4f, "durunca kalır");
            Assert.IsFalse(WallAnimMath.IsClimbMoving(0f));
            Assert.IsTrue(WallAnimMath.IsClimbMoving(-1f));
        }

        // 60 fps'te okunur kalsın: tırmanma hızı ya da döngü boyu değişirse burada görünür.
        [Test]
        public void ClimbCycleStaysReadableAtStatsSpeeds()
        {
            var stats = AssetDatabase.LoadAssetAtPath<PlayerStatsSO>("Assets/Scripts/New-Scripts/Player/SO/PlayerStats.asset");
            foreach (float speed in new[] { stats.ClimbUpSpeed, stats.ClimbDownSpeed })
                Assert.LessOrEqual(speed / WallAnimMath.ClimbCycleDistance * 8f, 32f, $"{speed} b/sn: kare/sn");
        }

        [Test]
        public void TiredConditionIsTheFlashCondition()
        {
            var state = new StaminaFlashState();
            Assert.IsFalse(state.IsWarning(10f, 20f), "tırmanmıyor");
            state.SetActive(true);
            foreach (var (remaining, expected) in new[] { (20.1f, false), (20f, true), (0.1f, true), (0f, false) })
            {
                Assert.AreEqual(expected, state.IsWarning(remaining, 20f), remaining.ToString());
                state.Stop();
                state.SetActive(true);
                Assert.AreEqual(expected, state.Step(0.001f, remaining, 20f, 7f, 12f), "yanıp sönme " + remaining);
            }
        }

        // Ayaklar duvara değsin diye kullanılan uzaklık gerçek boşlukla aynı kalsın.
        [Test]
        public void WallFaceDistanceMatchesTheStatsGap()
        {
            var stats = AssetDatabase.LoadAssetAtPath<PlayerStatsSO>("Assets/Scripts/New-Scripts/Player/SO/PlayerStats.asset");
            Assert.AreEqual(0.5f + stats.WallSnapSafetyOffset, WallAnimMath.WallFaceDistance, 1e-4f);
        }

        // Sağ/sol aynalı, yukarı/aşağı işaretli, sınırda kırpılır; tam dikte yön bakıştan gelir.
        [TestCase(1f, 0f, false, 0f)]
        [TestCase(-1f, 0f, true, 0f)]
        [TestCase(1f, 1f, false, 35f)]
        [TestCase(-1f, 1f, true, -35f)]
        [TestCase(1f, -1f, false, -35f)]
        [TestCase(-1f, -1f, true, 35f)]
        [TestCase(1f, 0.2f, false, 11.31f)]
        [TestCase(-1f, 0.2f, true, -11.31f)]
        [TestCase(0f, 1f, false, 35f)]
        [TestCase(0f, 1f, true, -35f)]
        [TestCase(0f, -1f, false, -35f)]
        public void SlingLeanPointsTheNoseAlongTheFlight(float x, float y, bool facesLeft, float expected)
        {
            // Yerçekimi girdisi yok: dünya açısı ters yerçekiminde de aynı (üstteki 180° açıyı değiştirmez).
            float angle = SlingAnimMath.Angle(SlingAnimMath.Elevation(x, y, 35f), facesLeft);
            Assert.AreEqual(expected, angle, 0.01f);
            Vector2 nose = facesLeft ? Vector2.left : Vector2.right;
            Vector2 turned = Quaternion.Euler(0f, 0f, angle) * nose;
            Assert.AreEqual(Mathf.Sign(y), y == 0f ? Mathf.Sign(y) : Mathf.Sign(turned.y), "burun uçuşla aynı dikey yönde");
        }

        [Test]
        public void SlingLeanReturnsInTheConfiguredTime()
        {
            float lean = -35f;
            for (int i = 0; i < 5; i++) lean = SlingAnimMath.Return(lean, 35f, 0.1f, 0.02f);
            Assert.AreEqual(0f, lean, 1e-3f);
            Assert.AreEqual(17.5f, SlingAnimMath.Return(35f, 35f, 0.1f, 0.05f), 1e-3f);
            Assert.AreEqual(0f, SlingAnimMath.Return(35f, 35f, 0f, 0.001f));
        }

        [Test]
        public void SlingLeanTurnsAroundTheBodyCenter()
        {
            var pivot = new Vector2(0f, 0.5f);
            var moved = SlingAnimMath.RotateAround(new Vector2(0f, -0.5f), pivot, 90f);
            Assert.AreEqual(1f, moved.x, 1e-4f);
            Assert.AreEqual(0.5f, moved.y, 1e-4f);
        }

        [Test]
        public void SlingShoulderStaysPutWithoutLeanAndTurnsWithTheBody()
        {
            var pivot = new Vector2(-0.03f, 0.47f);
            var offset = new Vector2(0.3f, 0f);
            Assert.AreEqual(offset, default(SlingAnimMath.ShoulderLean).Apply(offset));
            Assert.AreEqual(offset, new SlingAnimMath.ShoulderLean(pivot, 0f, 35f, 0.5f).Apply(offset));
            // Çekme yokken dönüş serttir: merkeze uzaklık korunur.
            var turned = new SlingAnimMath.ShoulderLean(pivot, 35f, 35f, 0f).Apply(offset);
            Assert.AreEqual(Vector2.Distance(offset, pivot), Vector2.Distance(turned, pivot), 1e-4f);
            // En büyük eğimde yatay yer yarıya iner, sonra döner; sağ ve sol eğim aynalı.
            var pulled = new SlingAnimMath.ShoulderLean(pivot, 35f, 35f, 0.5f).Apply(offset);
            Assert.AreEqual(SlingAnimMath.RotateAround(new Vector2(0.15f, 0f), pivot, 35f).x, pulled.x, 1e-4f);
            var mirrored = new SlingAnimMath.ShoulderLean(new Vector2(0.03f, 0.47f), -35f, 35f, 0.5f).Apply(-Vector2.right * 0.3f);
            Assert.AreEqual(-pulled.x, mirrored.x, 1e-4f);
            Assert.AreEqual(pulled.y, mirrored.y, 1e-4f);
        }

        // Kareler süreden bağımsız (ilerlemeyle); gerilmenin son pozu sürenin yarısını alır.
        [Test]
        public void SlingFramesSpreadOverEachPhase()
        {
            int Gather(float p) => (int)(SlingAnimMath.GatherTime(p) * SlingAnimMath.GatherFrames);
            int Flight(float p) => (int)(SlingAnimMath.FlightTime(p) * SlingAnimMath.FlightFrames);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 2, 2 }, new[] { Gather(0f), Gather(0.3f), Gather(0.5f), Gather(0.8f), Gather(1f) });
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 3 }, new[] { Flight(0f), Flight(0.3f), Flight(0.6f), Flight(0.8f), Flight(1f) });
            foreach (var (name, frames) in new[] { ("sapan-gerilme", SlingAnimMath.GatherFrames), ("sapan-ucus", SlingAnimMath.FlightFrames) })
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(BardaClipBuilder.ClipPath(name));
                Assert.AreEqual(frames, Mathf.RoundToInt(clip.length * clip.frameRate), name);
            }
        }

        private static PlayerStatsSO Stats() =>
            AssetDatabase.LoadAssetAtPath<PlayerStatsSO>("Assets/Scripts/New-Scripts/Player/SO/PlayerStats.asset");

        // Hayalet: mesajda sapan alanı yok. Gerilme → uçuş → süresi dolunca tek adımlık serbest kalma.
        [TestCase(1f, true)]
        [TestCase(0.4f, false)]
        public void GhostDetectsSlingFromPoses(float flownRatio, bool released)
        {
            var stats = Stats();
            var detector = new SlingPoseDetector();
            const float dt = 1f / 60f;
            Vector2 node = Vector2.one;
            detector.Step(node, node, Vector2.one, false, true, stats, dt);
            Assert.IsTrue(detector.Gathering);
            for (float t = 0f; t < stats.SlingDashDuration * flownRatio; t += dt)
            {
                detector.Step(null, null, new Vector2(stats.SlingDashSpeed, 0f), false, true, stats, dt);
                Assert.IsTrue(detector.Launching);
                Assert.IsFalse(detector.Released);
            }
            detector.Step(null, null, new Vector2(stats.SlingEndSpeed, 0f), false, true, stats, dt);
            Assert.IsFalse(detector.Launching);
            Assert.AreEqual(released, detector.Released);
            detector.Step(null, null, new Vector2(stats.SlingEndSpeed, 0f), false, true, stats, dt);
            Assert.IsFalse(detector.Released, "yalnız bir adım");
        }

        [Test]
        public void GhostIgnoresRopesAndDashesAsSling()
        {
            var stats = Stats();
            var detector = new SlingPoseDetector();
            Vector2 node = Vector2.one;
            detector.Step(node, node, Vector2.zero, true, true, stats, 0.02f);
            Assert.IsFalse(detector.Gathering, "salınım");
            detector.Step(node, node, Vector2.zero, false, false, stats, 0.02f);
            Assert.IsFalse(detector.Gathering, "hak harcanmamış");
            detector.Step(node, node + new Vector2(3f, 0f), Vector2.zero, false, true, stats, 0.02f);
            Assert.IsFalse(detector.Gathering, "iki ayrı node");
            detector.Step(null, null, new Vector2(stats.DashSpeed, 0f), false, true, stats, 0.02f);
            Assert.IsFalse(detector.Launching, "dash hızı");
            detector.Step(null, null, new Vector2(stats.SlingDashSpeed, 0f), true, true, stats, 0.02f);
            Assert.IsFalse(detector.Launching, "dash/balon");
        }

        // ---- Çömelme ve dönüş kayması (BA5) ----

        [Test]
        public void DuckEntersOnceThenBreathesBetweenTheTwoHoldFrames()
        {
            int Frame(float elapsed) => (int)(DuckAnimMath.Time(elapsed) * DuckAnimMath.Frames);
            Assert.AreEqual(0, Frame(0f));
            Assert.AreEqual(1, Frame(DuckAnimMath.EnterFrameSeconds + 0.001f));
            float hold = 2f * DuckAnimMath.EnterFrameSeconds + 0.001f;
            Assert.AreEqual(2, Frame(hold));
            Assert.AreEqual(3, Frame(hold + DuckAnimMath.BreathFrameSeconds));
            Assert.AreEqual(2, Frame(hold + 2f * DuckAnimMath.BreathFrameSeconds));
        }

        private const float Run = 12f, Dt = 1f / 60f;

        [Test]
        public void SkidStartsOnlyWhenTurningAgainstRealSpeedOnTheGround()
        {
            Assert.IsTrue(new SkidDetector().Step(true, -1, Run, Run, Dt), "sola dönüş");
            Assert.IsTrue(new SkidDetector().Step(true, 1, -Run, Run, Dt), "sağa dönüş");
            Assert.IsFalse(new SkidDetector().Step(false, -1, Run, Run, Dt), "havada / çömelik");
            Assert.IsFalse(new SkidDetector().Step(true, 0, Run, Run, Dt), "stick boş");
            Assert.IsFalse(new SkidDetector().Step(true, 1, Run, Run, Dt), "aynı yön");
            Assert.IsFalse(new SkidDetector().Step(true, -1, Run * (SkidDetector.MinSpeedRatio - 0.05f), Run, Dt), "yavaş");
            Assert.IsFalse(new SkidDetector().Step(true, -1, 0f, Run, Dt), "duruyor");
        }

        [Test]
        public void SkidRunsOncePerTurn_EndsAtFullSpeedTheOtherWay()
        {
            var skid = new SkidDetector();
            int started = 0, frames = 0;
            float velocity = Run;
            for (int i = 0; i < 60; i++)
            {
                bool before = skid.Active;
                skid.Step(true, -1, velocity, Run, Dt);
                if (!before && skid.Active) started++;
                if (skid.Active) frames++;
                velocity = Mathf.MoveTowards(velocity, -Run, 142.857f * Dt);
            }
            Assert.AreEqual(1, started);
            Assert.AreEqual(0.18f, frames * Dt, 0.02f, "RunAccel ile iki yönde tam hız arası");
        }

        [Test]
        public void SkidEndsWithTheClip_AndIsCutByStickOrMovement()
        {
            var skid = new SkidDetector();
            int frames = 0;
            while (skid.Step(true, -1, Run, Run, Dt)) frames++; // duvar/buz: hız hiç dönmüyor
            Assert.AreEqual(SkidDetector.Seconds, frames * Dt, 0.02f);

            skid = default;
            skid.Step(true, -1, Run, Run, Dt);
            Assert.IsFalse(skid.Step(true, 1, Run, Run, Dt), "stick geri döndü");
            skid = default;
            skid.Step(true, -1, Run, Run, Dt);
            Assert.IsFalse(skid.Step(false, -1, Run, Run, Dt), "zıplama, dash, düşme");
        }

        [Test]
        public void SkidDoesNotFlickerOnFastLeftRight()
        {
            var skid = new SkidDetector();
            int started = 0;
            for (int i = 0; i < 14; i++) // 0,23 sn boyunca stick her karede yön değiştirir
            {
                bool before = skid.Active;
                skid.Step(true, i % 2 == 0 ? -1 : 1, Run, Run, Dt);
                if (!before && skid.Active) started++;
            }
            Assert.AreEqual(1, started);
        }

        [Test]
        public void GhostReadsDuckFromTheScaleMarker()
        {
            bool Take(Vector2 sent, out Vector2 scale)
            {
                scale = new Vector2(GhostBodyScale.Unpack(GhostBodyScale.Pack(sent.x)),
                    GhostBodyScale.Unpack(GhostBodyScale.Pack(sent.y)));
                return GhostBodyScale.TakeDuck(ref scale);
            }

            Assert.IsTrue(Take(GhostBodyScale.DuckMarker, out var shown));
            Assert.AreEqual(Vector2.one, shown, "poz çizili: ikinci ezme yok");
            Assert.IsTrue(Take(Vector2.Lerp(Vector2.one, GhostBodyScale.DuckMarker, 0.7f), out shown));
            Assert.AreEqual(Vector2.one, shown);
            Assert.IsFalse(Take(Vector2.Lerp(Vector2.one, GhostBodyScale.DuckMarker, 0.3f), out shown));
            Assert.AreEqual(Vector2.one, shown);
            // Zıplama, iniş, hızlı düşüş ve bırakış esnemeleri çömelme sayılmaz, aynen kalır.
            foreach (var other in new[] { new Vector2(0.6f, 1.4f), new Vector2(1.6f, 0.4f), new Vector2(1.3f, 0.7f),
                         new Vector2(0.5f, 1.5f), new Vector2(1.4f, 0.6f), Vector2.one })
            {
                Assert.IsFalse(Take(other, out shown), other.ToString());
                Assert.AreEqual(other.x, shown.x, 0.006f, other.ToString());
                Assert.AreEqual(other.y, shown.y, 0.006f, other.ToString());
            }
        }

        [Test]
        public void LedgeNeedsAStillCharacterOnTheGround()
        {
            Assert.IsTrue(LedgeAnimMath.IsStill(true, false, 0, 0f));
            Assert.IsFalse(LedgeAnimMath.IsStill(false, false, 0, 0f), "havada");
            Assert.IsFalse(LedgeAnimMath.IsStill(true, true, 0, 0f), "çömelik");
            Assert.IsFalse(LedgeAnimMath.IsStill(true, false, 1, 0f), "stick basılı");
            Assert.IsFalse(LedgeAnimMath.IsStill(true, false, 0, -1f), "kayıyor");
        }

        [Test]
        public void LedgeNeedsAVoidAheadAndGroundBehind()
        {
            Assert.IsTrue(LedgeAnimMath.IsLedge(false, true));
            Assert.IsFalse(LedgeAnimMath.IsLedge(true, true), "platformun ortası ya da sırtı uçuruma dönük");
            Assert.IsFalse(LedgeAnimMath.IsLedge(false, false), "iki yan da boş (dar direk, uyuyan oda)");
        }

        [Test]
        public void PushNeedsTheStickTowardATouchedWall()
        {
            Assert.AreEqual(1, LedgeAnimMath.PushDirection(true, 1, false, true, 0f));
            Assert.AreEqual(-1, LedgeAnimMath.PushDirection(true, -1, true, false, 0f));
            Assert.AreEqual(1, LedgeAnimMath.PushDirection(true, 1, false, true, 9f), "çarptığı kare");
            Assert.AreEqual(0, LedgeAnimMath.PushDirection(true, 0, true, true, 0f), "stick boşta");
            Assert.AreEqual(0, LedgeAnimMath.PushDirection(true, -1, false, true, 0f), "duvardan öteye basıyor");
            Assert.AreEqual(0, LedgeAnimMath.PushDirection(false, 1, false, true, 0f), "havada ya da çömelik");
            Assert.AreEqual(0, LedgeAnimMath.PushDirection(true, 1, false, true, -5f), "duvardan uzaklaşırken");
        }


        private static void Stay(ref JumpChain chain, float seconds, bool grounded, bool holding = false)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds / Dt); i++) chain.Step(grounded, holding, Dt);
        }

        // Zıpla, havada kal, yerde "contact" kadar dur.
        private static int Hop(ref JumpChain chain, float contact, JumpKind kind = JumpKind.Ground)
        {
            int foot = chain.Jump(kind, false);
            Stay(ref chain, 0.4f, false);
            Stay(ref chain, contact, true);
            return foot;
        }

        [Test]
        public void ChainFirstJumpIsNormalThenFeetAlternate()
        {
            var chain = new JumpChain();
            Assert.AreEqual(0, Hop(ref chain, 0f), "ilk zıplama");
            Assert.AreEqual(1, Hop(ref chain, 0f), "tamponlu");
            Assert.AreEqual(2, Hop(ref chain, 0.1f), "kısa temas");
            Assert.AreEqual(1, Hop(ref chain, 0f, JumpKind.Ground), "sıra döner");
            Assert.AreEqual(2, Hop(ref chain, 0f, JumpKind.Coyote), "coyote de yerden");
        }

        [Test]
        public void ChainEndsAfterALongerStayAndRestartsTheFeet()
        {
            var chain = new JumpChain();
            Hop(ref chain, 0f);
            Assert.AreEqual(1, Hop(ref chain, 0.15f));
            Assert.AreEqual(0, Hop(ref chain, 0f), "geç zıplama");
            Assert.AreEqual(1, Hop(ref chain, 0f), "sıra baştan");
        }

        [Test]
        public void ChainNeedsAPreviousJump_FallingAndJumpingIsNormal()
        {
            var chain = new JumpChain();
            Stay(ref chain, 1f, false);
            Assert.AreEqual(0, chain.Jump(JumpKind.Ground, false));
        }

        [Test]
        public void ChainWallToWall()
        {
            var chain = new JumpChain();
            Assert.AreEqual(0, Hop(ref chain, 0f, JumpKind.Wall), "ilk duvar zıplaması");
            Assert.AreEqual(1, Hop(ref chain, 0f, JumpKind.Wall));
            Assert.AreEqual(2, Hop(ref chain, 0f, JumpKind.Wall));
            Stay(ref chain, 0.08f, false, holding: true);
            Assert.AreEqual(1, Hop(ref chain, 0f, JumpKind.Wall), "kısa tutunma seriyi bozmaz");
            Stay(ref chain, 0.3f, false, holding: true);
            Assert.AreEqual(0, Hop(ref chain, 0f, JumpKind.Wall), "duvarda beklemek bozar");
        }

        [Test]
        public void ChainWallJumpNeedsAWallJumpBeforeItWithoutGround()
        {
            var chain = new JumpChain();
            Hop(ref chain, 0f);
            Assert.AreEqual(0, Hop(ref chain, 0f, JumpKind.Wall), "yerden sonra ilk duvar zıplaması");
            Assert.AreEqual(1, Hop(ref chain, 0.05f, JumpKind.Wall));
            Assert.AreEqual(0, Hop(ref chain, 0f, JumpKind.Wall), "araya yer girdi");
        }

        [TestCase(JumpKind.Climb)]
        [TestCase(JumpKind.Hyper)]
        [TestCase(JumpKind.Wallbounce)]
        public void ChainIsBrokenByOtherJumps(JumpKind kind)
        {
            var chain = new JumpChain();
            Hop(ref chain, 0f);
            Assert.AreEqual(0, Hop(ref chain, 0f, kind));
            Assert.AreEqual(0, Hop(ref chain, 0f));
        }

        [Test]
        public void ChainIsBrokenByDuckingAndBreak()
        {
            var chain = new JumpChain();
            Hop(ref chain, 0f);
            Assert.AreEqual(0, chain.Jump(JumpKind.Ground, true), "çömelik");
            Assert.AreEqual(0, Hop(ref chain, 0f));
            chain.Break();
            Assert.AreEqual(0, Hop(ref chain, 0f), "dash, kanca, launch pad");
        }

        [TestCase(true, 0f, JumpKind.Ground)]
        [TestCase(false, 18f, JumpKind.Wall)]
        [TestCase(false, 0f, JumpKind.Climb)]
        public void GhostReadsTheJumpKindFromThePose(bool fromGround, float speed, JumpKind expected) =>
            Assert.AreEqual(expected, JumpClipMath.PoseKind(fromGround, speed, 15f));

        [TestCase(1f, 0f, false, 0)]
        [TestCase(-1f, 0f, false, 0)]
        [TestCase(1f, 1f, false, 1)]
        [TestCase(-1f, 1f, false, 1)]
        [TestCase(0f, 1f, false, 2)]
        [TestCase(1f, -1f, false, -1)]
        [TestCase(0f, -1f, false, -2)]
        [TestCase(1f, -1f, true, 0, TestName = "GroundedDownDashSlidesForward")]
        [TestCase(0f, -1f, true, 0, TestName = "GroundedStraightDownDashIsForward")]
        [TestCase(1f, 1f, true, 1, TestName = "DashLeavingTheGroundPointsUp")]
        [TestCase(0f, 0f, false, 2, TestName = "BlockedDashKeepsItsPose")]
        public void DashPoseFollowsTheResolvedVelocity(float x, float up, bool grounded, int expected) =>
            Assert.AreEqual(expected, DashAnimMath.Pose(x * 24f, up * 24f, grounded, 2));

        [Test]
        public void ControllerHasNoRestartingBoolTransitionAndNoBlending()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(BardaControllerBuilder.ControllerPath);
            var machine = controller.layers[0].stateMachine;
            foreach (var t in machine.anyStateTransitions)
            {
                bool trigger = t.destinationState.name is "Jump" or "Hop" or "Chain" or "ChainOther" or "SlingRelease"
                    or "Dash" or "DashUp" or "DashUpForward" or "DashDown" or "DashDownForward";
                Assert.AreEqual(trigger, t.canTransitionToSelf, t.destinationState.name);
                Assert.AreEqual(0f, t.duration, t.destinationState.name);
            }
            foreach (var child in machine.states)
            {
                Assert.IsInstanceOf<AnimationClip>(child.state.motion, child.state.name);
                Assert.IsTrue(child.state.writeDefaultValues, child.state.name);
                foreach (var t in child.state.transitions) Assert.AreEqual(0f, t.duration, child.state.name);
            }
        }
    }
}
