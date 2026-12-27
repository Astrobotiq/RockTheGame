using System.Collections;
using System.Collections.Generic;
using System.Linq;
using New_Scripts.Gravity;
using New_Scripts.LevelChange;
using New_Scripts.Pause;
using New_Scripts.Multiplayer.Ghost;
using New_Scripts.Player.States;
using New_Scripts.Player.Visual;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>BA2: oyuncunun hareketleri Animator'da doğru durum ve Barda sprite'ını oynatır.</summary>
    public class BardaAnimationRulesTests : PlayerRuleTestBase
    {
        private Animator Animator => Player.GetComponentInChildren<PlayerAnimationController>().GetComponent<Animator>();
        private SpriteRenderer Body => Animator.GetComponent<SpriteRenderer>();
        private AnimatorStateInfo Info => Animator.GetCurrentAnimatorStateInfo(0);

        private string Seen => $"state {Name()}, sprite {Body.sprite.name}, hız {Player.Velocity}";

        private string Name()
        {
            foreach (var n in new[] { "Idle", "Run", "Jump", "Hop", "Chain", "ChainOther", "Rise", "Fall", "Land", "Dash", "DashExit", "DashUp", "DashUpExit", "DashUpForward", "DashUpForwardExit", "DashDown", "DashDownExit", "DashDownForward", "DashDownForwardExit", "Swing", "GravityFlip", "Climb", "WallTired", "WallSlide", "SlingGather", "SlingFlight", "SlingRelease", "Duck", "DuckUp", "Skid", "Ledge", "Push", "IdleLook", "IdleCrown", "IdleYawn" })
                if (Info.IsName(n)) return n;
            return "?";
        }

        private IEnumerator Expect(string state, string strip)
        {
            float deadline = Time.unscaledTime + Timeout;
            while (!Info.IsName(state) && Time.unscaledTime < deadline) yield return null;
            Assert.IsTrue(Info.IsName(state), $"{state} beklendi; {Seen}");
            StringAssert.StartsWith(strip.EndsWith("-") ? $"barda-{strip}" : $"barda-{strip}_", Body.sprite.name, Seen);
        }

        private int Frame => int.Parse(Body.sprite.name.Substring(Body.sprite.name.LastIndexOf('_') + 1));

        [UnityTest]
        public IEnumerator StandRunStand()
        {
            yield return LandOnFloor();
            yield return Expect("Idle", "durma");
            Input.LeftStick = Vector2.right;
            yield return Expect("Run", "kosu-2");
            Assert.IsFalse(Body.flipX);
            Input.LeftStick = Vector2.zero;
            yield return Expect("Idle", "durma");
        }

        [UnityTest]
        public IEnumerator GroundJumpRisesFallsAndLands()
        {
            yield return LandOnFloor();
            yield return Expect("Idle", "durma");
            yield return PressJump();
            yield return Expect("Hop", "yerinde-ziplama");
            Assert.AreEqual(2, Frame, "hazırlık karesi atlanmalı");
            yield return Expect("Land", "inis");
            yield return Expect("Idle", "durma");
        }

        [UnityTest]
        public IEnumerator LandingWithRunInputGoesStraightToRun()
        {
            yield return LandOnFloor();
            Input.LeftStick = Vector2.left;
            yield return Expect("Run", "kosu-2");
            yield return PressJump();
            yield return Expect("Jump", "ziplama");
            Assert.IsTrue(Body.flipX);
            bool landed = false;
            float deadline = Time.unscaledTime + Timeout;
            while (!Info.IsName("Run") && Time.unscaledTime < deadline)
            {
                landed |= Info.IsName("Land");
                yield return null;
            }
            yield return Expect("Run", "kosu-2");
            Assert.IsFalse(landed, "koşarken iniş pozu oynamamalı");
        }

        // ---- Seri zıplama (BA11) ----

        /// <summary>Düşerken zemine çok yakınken basar (tampon zıplaması iner inmez olur) ve zıplamayı bekler.</summary>
        private IEnumerator BufferJump()
        {
            int jumps = 0;
            System.Action<JumpKind> count = _ => jumps++;
            Player.Jumped += count;
            try
            {
                int gravity = Player.GravitySign;
                float deadline = Time.unscaledTime + Timeout;
                float startY = Player.PlayerRigidbody.position.y;
                bool rose = false;
                while (jumps == 0 && Time.unscaledTime < deadline)
                {
                    float height = (Player.PlayerRigidbody.position.y - startY) * gravity;
                    float up = Player.Velocity.y * gravity;
                    rose |= height > 0.5f; // kısa basışta tepe ~0,9
                    if (rose && up < 0f && height < -up * 0.06f) yield return PressJump();
                    else yield return null;
                }
                Assert.AreEqual(1, jumps, "tampon zıplaması olmadı; " + Seen);
                yield return null;
            }
            finally { Player.Jumped -= count; }
        }

        private void AssertJump(string state, string strip)
        {
            Assert.IsTrue(Info.IsName(state), $"{state} beklendi; {Seen}");
            StringAssert.StartsWith($"barda-{strip}_", Body.sprite.name, Seen);
        }

        private Vector3 SquashScale => Body.transform.parent.localScale;

        private IEnumerator JumpThreeTimesOnTheSpot()
        {
            yield return PressJump();
            yield return Expect("Hop", "yerinde-ziplama");
            yield return BufferJump();
            AssertJump("Chain", "seri-ziplama");
            Assert.AreEqual(0, Frame, "seri klibi baştan başlamalı; " + Seen);
            Assert.Greater(SquashScale.x, 0.84f, "seri zıplamada yumuşak esneme (SeriesJump 0,85)");
            Assert.Less(SquashScale.y, 1.16f);
            yield return BufferJump();
            AssertJump("ChainOther", "seri-ziplama-obur-ayak");
        }

        [UnityTest]
        public IEnumerator ChainJumpsAlternateFeetOnTheGround()
        {
            yield return LandOnFloor();
            yield return JumpThreeTimesOnTheSpot();
            yield return BufferJump();
            AssertJump("Chain", "seri-ziplama");
            yield return Expect("Fall", "dusme");
            yield return Expect("Land", "inis");
        }

        [UnityTest]
        public IEnumerator ChainJumpWhileRunning_ShortStayCounts_LongStayResets()
        {
            // Koşarak üç zıplama LandOnFloor'un 60 birimlik zeminine sığmaz.
            SpawnBox("LongFloor", Player.PlayerRigidbody.position + new Vector2(0f, -1.5f), new Vector2(300f, 1f), 0f);
            yield return WaitForGround();
            yield return Expect("Idle", "durma");
            Input.LeftStick = Vector2.right;
            yield return PressJump();
            yield return Expect("Jump", "ziplama");
            Assert.Less(SquashScale.x, 0.8f, "ilk zıplamanın esnemesi değişmedi");
            yield return WaitForAir();
            yield return WaitForGround();
            yield return WaitFixedSteps(2);
            yield return PressJump();
            yield return Expect("Chain", "seri-ziplama");
            yield return WaitForAir();
            yield return WaitForGround();
            yield return new WaitForSeconds(0.3f);
            yield return PressJump();
            yield return Expect("Jump", "ziplama");
            // Sıra baştan.
            yield return BufferJump();
            AssertJump("Chain", "seri-ziplama");
        }

        [UnityTest]
        public IEnumerator ShortTapChainJumpFallsWithoutRisePose()
        {
            Player.Stats.ShortHopEnabled = true;
            yield return LandOnFloor();
            yield return PressJump();
            yield return BufferJump();
            AssertJump("Chain", "seri-ziplama");
            var seen = new List<string>();
            float deadline = Time.unscaledTime + Timeout;
            while (!Info.IsName("Land") && Time.unscaledTime < deadline)
            {
                seen.Add(Name());
                yield return null;
            }
            CollectionAssert.IsSubsetOf(seen.Distinct(), new[] { "Chain", "Fall" }, string.Join(" ", seen));
            CollectionAssert.Contains(seen, "Fall");
        }

        [UnityTest]
        public IEnumerator ChainJumpsAlternateFeetBetweenWalls()
        {
            float x = Player.PlayerRigidbody.position.x;
            SpawnWall(x + WallTouchOffset);
            SpawnWall(x - 4.5f);
            // Işınlanan oyuncu bir adım eski zemininde sayılabilir: coyote bitmeden basılan zıplama duvardan olmaz.
            yield return new WaitForSeconds(Player.Stats.CoyoteTimeDuration + 0.1f);
            yield return Expect("Fall", "dusme");
            yield return PressJump();
            yield return Expect("Jump", "ziplama");
            foreach (var (side, state, strip) in new[] { (-1, "Chain", "seri-ziplama"), (1, "ChainOther", "seri-ziplama-obur-ayak") })
            {
                float deadline = Time.unscaledTime + Timeout;
                while (!(Player.Velocity.x * side > 0f && Player.IsWallWithin(side, 0.3f)) && Time.unscaledTime < deadline)
                    yield return null;
                yield return PressJump();
                yield return null;
                AssertJump(state, strip);
                Assert.AreEqual(side > 0, Body.flipX, "duvardan uzağa bakar; " + Seen);
            }
        }

        [UnityTest]
        public IEnumerator DuckJumpIsNotAChainJump()
        {
            yield return LandOnFloor();
            yield return PressJump();
            yield return WaitForAir();
            yield return WaitForGround();
            Input.LeftStick = Vector2.down;
            yield return PressJump();
            yield return null;
            Assert.IsTrue(Info.IsName("Duck"), Seen);
        }

        [UnityTest]
        public IEnumerator DashAndSwingCutTheChain()
        {
            yield return LandOnFloor();
            yield return PressJump();
            yield return BufferJump();
            AssertJump("Chain", "seri-ziplama");
            Input.LeftStick = Vector2.up;
            yield return PressDash();
            yield return Expect("Dash", "dash");
            Input.LeftStick = Vector2.zero;
            yield return WaitForGround();
            yield return PressJump();
            yield return Expect("Hop", "yerinde-ziplama");

            yield return BufferJump();
            AssertJump("Chain", "seri-ziplama");
            StartSwingFrom(Player.PlayerRigidbody.position + new Vector2(0f, 3f));
            yield return Expect("Swing", "sallanma-");
            Input.IsRightTriggerHeld = false;
            yield return WaitForGround();
            yield return PressJump();
            yield return Expect("Hop", "yerinde-ziplama");
        }

        [UnityTest]
        public IEnumerator ChainJumpsUnderReversedGravity()
        {
            yield return LandOnCeiling();
            yield return JumpThreeTimesOnTheSpot();
            Assert.AreEqual(-1, Player.GravitySign);
        }

        [UnityTest]
        public IEnumerator GhostPlaysTheChainFromPosesAlone()
        {
            var ghost = GhostView.CreateFrom(Body, Animator, jumpSpeed: Player.Stats.JumpSpeed,
                gravity: Player.Stats.CoreGravity);
            Track(ghost.gameObject);
            ghost.SetVisible(true);
            var animator = ghost.GetComponentInChildren<Animator>();
            float jump = Player.Stats.JumpSpeed;
            var pose = new GhostPose { Position = Origin, FacingRight = true, IsGrounded = true, BodyScale = Vector2.one };

            IEnumerator Send(bool grounded, float up, int frames = 1)
            {
                pose.IsGrounded = grounded;
                pose.VerticalVelocity = up;
                for (int i = 0; i < frames; i++)
                {
                    ghost.Apply(pose);
                    yield return null;
                }
            }

            yield return Send(true, 0f, 3);
            foreach (var state in new[] { "Hop", "Chain", "ChainOther" })
            {
                yield return Send(true, jump);
                yield return null;
                Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName(state), state);
                yield return Send(false, jump * 0.5f, 3);
                yield return Send(false, -jump, 3);
                yield return Send(true, 0f);
            }

            yield return new WaitForSeconds(0.3f);
            yield return Send(true, jump);
            yield return null;
            Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Hop"), "bekleyince seri biter");
        }

        [UnityTest]
        public IEnumerator CoyoteJumpPlaysJump()
        {
            var floor = SpawnFloor(Player.PlayerRigidbody.position.y - 1f);
            yield return WaitForGround();
            Object.Destroy(floor);
            yield return WaitForAir();
            yield return PressJump();
            yield return Expect("Hop", "yerinde-ziplama");
            yield return WaitFixedSteps(3);
            Assert.IsTrue(Info.IsName("Hop"), Seen);
        }

        [UnityTest]
        public IEnumerator WalkOffFallsWithoutJumpPose()
        {
            var floor = SpawnFloor(Player.PlayerRigidbody.position.y - 1f);
            yield return WaitForGround();
            Object.Destroy(floor);
            yield return Expect("Fall", "dusme");
        }

        [UnityTest]
        public IEnumerator UpwardSpeedWithoutJumpShowsRisePose()
        {
            EnterAir(new Vector2(0f, 20f), AirEntry.SwingRelease());
            yield return Expect("Rise", "ziplama");
            Assert.AreEqual(4, Frame);
            yield return Expect("Fall", "dusme");
        }

        [UnityTest]
        public IEnumerator WallJumpRestartsTheClip()
        {
            SpawnWall(Player.PlayerRigidbody.position.x + WallTouchOffset);
            yield return WaitFixedSteps(2);
            yield return PressJump();
            yield return Expect("Jump", "ziplama");
            Assert.Less(Info.normalizedTime, 0.3f, Seen);
        }

        [UnityTest]
        public IEnumerator DashHoldsLeanPoseThenExits()
        {
            Input.LeftStick = Vector2.right;
            yield return PressDash();
            var frames = new HashSet<string>();
            float deadline = Time.unscaledTime + Timeout;
            while (Player.CurrentState is DashState && Time.unscaledTime < deadline)
            {
                if (Info.IsName("Dash")) frames.Add(Body.sprite.name);
                yield return null;
            }
            CollectionAssert.IsSubsetOf(frames, new[] { "barda-dash_1", "barda-dash_2" }, string.Join(",", frames));
            CollectionAssert.Contains(frames, "barda-dash_2");
            yield return Expect("DashExit", "dash");
            Assert.AreEqual(3, Frame);
            yield return Expect("Fall", "dusme");
        }

        private static readonly (Vector2 stick, string state, string strip)[] DashPoses =
        {
            (new Vector2(1f, 0f), "Dash", "dash"), (new Vector2(-1f, 0f), "Dash", "dash"),
            (new Vector2(1f, 1f), "DashUpForward", "dash-yukari-capraz"), (new Vector2(-1f, 1f), "DashUpForward", "dash-yukari-capraz"),
            (new Vector2(0f, 1f), "DashUp", "dash-yukari"),
            (new Vector2(1f, -1f), "DashDownForward", "dash-asagi-capraz"), (new Vector2(-1f, -1f), "DashDownForward", "dash-asagi-capraz"),
            (new Vector2(0f, -1f), "DashDown", "dash-asagi"),
        };

        /// <summary>Havada dash; sürerken görülen her kare ve çıkış karesi yönün kendi şeridinden olmalı.</summary>
        private IEnumerator AssertDashPose(Vector2 stick, string state, string strip)
        {
            Input.LeftStick = stick.normalized;
            yield return PressDash();
            yield return Expect(state, strip);
            var frames = new HashSet<string>();
            float deadline = Time.unscaledTime + Timeout;
            while (Player.CurrentState is DashState && Time.unscaledTime < deadline)
            {
                if (!Info.IsName(state + "Exit")) frames.Add(Body.sprite.name);
                yield return null;
            }
            CollectionAssert.IsSubsetOf(frames, new[] { $"barda-{strip}_1", $"barda-{strip}_2" }, $"{stick}: {string.Join(",", frames)}");
            yield return Expect(state + "Exit", strip);
            Assert.AreEqual(3, Frame, stick.ToString());
            if (stick.x != 0f) Assert.AreEqual(stick.x < 0f, Body.flipX ^ Player.GravitySign < 0, $"{stick} aynalama");
        }

        [UnityTest]
        public IEnumerator EveryDashDirectionPlaysItsOwnPose()
        {
            foreach (var (stick, state, strip) in DashPoses)
            {
                yield return ResetPlayerAt(Origin);
                yield return AssertDashPose(stick, state, strip);
            }
        }

        // Ters yerçekiminde ekranda aşağı, gövdenin yukarısı.
        [UnityTest]
        public IEnumerator FlippedGravitySwapsUpAndDownDashPoses()
        {
            yield return LandOnCeiling();
            Input.LeftStick = Vector2.zero;
            yield return AssertDashPose(new Vector2(0f, -1f), "DashUp", "dash-yukari");
            yield return WaitForGround();
            yield return Expect("Idle", "durma");
            yield return AssertDashPose(new Vector2(1f, -1f), "DashUpForward", "dash-yukari-capraz");
        }

        [UnityTest]
        public IEnumerator SwingAdvancesAndChangesDirection()
        {
            var anchor = Player.PlayerRigidbody.position + new Vector2(2.5f, 2.5f);
            StartSwingFrom(anchor);
            yield return Expect("Swing", "sallanma-");
            var frames = new HashSet<string>();
            bool left = false, right = false;
            // Stick boş: yön hızdan; uçta sprite döner, klip takılmadan akar.
            float deadline = Time.time + 2.5f;
            while (Time.time < deadline)
            {
                Assert.IsTrue(Info.IsName("Swing"), Seen);
                if (Body.flipX) left = true; else right = true;
                frames.Add(Body.sprite.name);
                yield return null;
            }
            Assert.IsTrue(left && right, "yön değişmedi");
            Assert.Greater(frames.Count, 3, string.Join(",", frames));

            // Bakış sağda tutulurken sola dönüş: "geri" şeridi.
            bool back = false;
            deadline = Time.time + 2.5f;
            while (!back && Time.time < deadline)
            {
                Input.LeftStick = Player.Velocity.x < -1f ? Vector2.right : Vector2.zero;
                yield return null;
                back = Body.sprite.name.StartsWith("barda-sallanma-geri_");
            }
            Assert.IsTrue(back, "geri şeridi oynamadı; " + Seen);
        }

        [UnityTest]
        public IEnumerator GravityFlipPlaysUprightFramesAndHidesNothingElse()
        {
            yield return LandOnFloor();
            var area = new GameObject("GravityZone");
            Track(area);
            area.transform.position = Player.PlayerRigidbody.position;
            area.AddComponent<BoxCollider2D>().size = new Vector2(30f, 30f);
            SetField(area.AddComponent<GravityZone>(), "direction", GravityDirection.Up);
            Physics2D.SyncTransforms();
            yield return Expect("GravityFlip", "yercekimi-donusu");
            var seen = new HashSet<string>();
            while (Info.IsName("GravityFlip"))
            {
                seen.Add(Body.sprite.name);
                Assert.IsFalse(Body.flipY);
                Assert.AreEqual(Quaternion.identity, Body.transform.localRotation, "sprite ikinci kez dönmemeli");
                yield return null;
            }
            Assert.Greater(seen.Count, 2, string.Join(",", seen));
            yield return Expect("Fall", "dusme");
        }

        // ---- Çömelme ve dönüş kayması (BA5) ----

        /// <summary>Kare sonlarında durum ve sprite karesini toplar (adım 1/60 sn).</summary>
        private IEnumerator Record(float seconds, List<(string state, int frame)> samples)
        {
            Time.captureDeltaTime = 1f / 60f;
            try
            {
                for (int i = 0; i < seconds * 60f; i++)
                {
                    yield return new WaitForEndOfFrame();
                    samples.Add((Name(), Frame));
                    yield return null;
                }
            }
            finally { Time.captureDeltaTime = 0f; }
        }

        private static string Text(List<(string state, int frame)> samples) =>
            string.Join(" ", samples.Select(s => $"{s.state}:{s.frame}"));

        private static int Entries(List<(string state, int frame)> samples, string state) =>
            samples.Where((s, i) => s.state == state && (i == 0 || samples[i - 1].state != state)).Count();

        private IEnumerator DuckOnFloor()
        {
            yield return LandOnFloor();
            yield return Expect("Idle", "durma");
            Input.LeftStick = Vector2.down;
            yield return Expect("Duck", "comelme");
        }

        private IEnumerator RunOnFloor(float direction)
        {
            yield return LandOnFloor();
            yield return Expect("Idle", "durma");
            Input.LeftStick = new Vector2(direction, 0f);
            yield return Expect("Run", "kosu-2");
            yield return WaitFixedSteps(12);
            Assert.AreEqual(Player.Stats.MaxRun, Mathf.Abs(Player.Velocity.x), 0.1f);
        }

        private void FlipGravityZone()
        {
            var area = new GameObject("GravityZone");
            Track(area);
            area.transform.position = Player.PlayerRigidbody.position;
            area.AddComponent<BoxCollider2D>().size = new Vector2(60f, 30f);
            SetField(area.AddComponent<GravityZone>(), "direction", GravityDirection.Up);
            Physics2D.SyncTransforms();
        }

        private IEnumerator LandOnCeiling()
        {
            SpawnCeiling(Player.PlayerRigidbody.position.y + 1f);
            FlipGravityZone();
            float deadline = Time.unscaledTime + Timeout;
            while ((Player.GravitySign > 0 || Body.transform.up.y > -0.999f) && Time.unscaledTime < deadline) yield return null;
            yield return WaitForGround();
            yield return Expect("Idle", "durma");
        }

        [UnityTest]
        public IEnumerator DuckEntersHoldsAndRises()
        {
            yield return LandOnFloor();
            yield return Expect("Idle", "durma");
            Input.LeftStick = Vector2.down;
            var samples = new List<(string state, int frame)>();
            yield return Record(1.2f, samples);
            var duck = samples.SkipWhile(s => s.state != "Duck").ToList();
            Assert.LessOrEqual(samples.Count - duck.Count, 2, "girdi gecikmiş: " + Text(samples));
            Assert.IsTrue(duck.All(s => s.state == "Duck"), Text(samples));
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4 }, duck.Select(s => s.frame).Distinct(), Text(samples));
            Assert.IsTrue(duck.Skip(8).All(s => s.frame >= 3), "beklemede yalnız çömelik kareler: " + Text(samples));
            Assert.AreEqual(1f, Body.transform.parent.localScale.y, 1e-3f, "kalıcı ezme kalmamalı");

            Input.LeftStick = Vector2.zero;
            samples.Clear();
            yield return Record(0.4f, samples);
            CollectionAssert.AreEqual(new[] { 5, 6 }, samples.Where(s => s.state == "DuckUp").Select(s => s.frame).Distinct(), Text(samples));
            Assert.LessOrEqual(samples.Count(s => s.state == "DuckUp"), 10, "kalkış kısa: " + Text(samples));
            Assert.AreEqual("Idle", samples[samples.Count - 1].state, Text(samples));
        }

        [UnityTest]
        public IEnumerator RunCutsTheRise()
        {
            yield return DuckOnFloor();
            Input.LeftStick = Vector2.right;
            var samples = new List<(string state, int frame)>();
            yield return Record(0.3f, samples);
            Assert.LessOrEqual(samples.Count(s => s.state == "DuckUp"), 3, Text(samples));
            Assert.AreEqual("Run", samples[samples.Count - 1].state, Text(samples));
        }

        [UnityTest]
        public IEnumerator DuckJumpStaysCrouched_ThenFalls()
        {
            yield return DuckOnFloor();
            yield return PressJump();
            yield return WaitForAir();
            var samples = new List<(string state, int frame)>();
            yield return Record(0.1f, samples);
            Assert.IsTrue(Player.IsDucking);
            Assert.IsTrue(samples.All(s => s.state == "Duck"), Text(samples));
            yield return Expect("Fall", "dusme");
            Assert.IsFalse(Player.IsDucking);
        }

        [UnityTest]
        public IEnumerator HyperInTheOpenStandsUp_UnderACeilingStaysCrouched()
        {
            bool enabled = Player.Stats.HyperEnabled;
            Player.Stats.HyperEnabled = true;
            try
            {
                yield return DuckOnFloor();
                Input.LeftStick = new Vector2(1f, -1f).normalized;
                yield return PressDash();
                yield return Expect("Dash", "dash");
                yield return PressJump();
                yield return Expect("Jump", "ziplama");
                Assert.IsTrue(Player.CurrentState is NormalState { IsHyperFlight: true }, Seen);

                yield return ResetPlayerAt(Origin);
                Input.LeftStick = Vector2.zero;
                yield return DuckOnFloor();
                SpawnCeiling(Player.PlayerCollider.bounds.min.y + 0.75f);
                Input.LeftStick = Vector2.zero;
                yield return WaitFixedSteps(5);
                Assert.IsTrue(Player.IsDucking, "tavan altında kalkılmaz");
                var samples = new List<(string state, int frame)>();
                yield return Record(0.2f, samples);
                Assert.IsTrue(samples.All(s => s.state == "Duck"), Text(samples));
            }
            finally { Player.Stats.HyperEnabled = enabled; }
        }

        [UnityTest]
        public IEnumerator GravityFlippedDuckAndRise()
        {
            yield return LandOnCeiling();
            Input.LeftStick = Vector2.up;
            yield return Expect("Duck", "comelme");
            Input.LeftStick = Vector2.zero;
            yield return Expect("DuckUp", "comelme");
            yield return Expect("Idle", "durma");
        }

        [UnityTest]
        public IEnumerator TurningAtSpeedSkidsOnce_FacingTheNewWay([Values(1, -1)] int from, [Values] bool flipped)
        {
            if (flipped)
            {
                yield return LandOnCeiling();
                Input.LeftStick = new Vector2(from, 0f);
                yield return Expect("Run", "kosu-2");
                yield return WaitFixedSteps(12);
            }
            else yield return RunOnFloor(from);

            Input.LeftStick = new Vector2(-from, 0f);
            var samples = new List<(string state, int frame)>();
            yield return Record(0.6f, samples);
            Assert.AreEqual(1, Entries(samples, "Skid"), Text(samples));
            Assert.AreEqual(0.18f, samples.Count(s => s.state == "Skid") / 60f, 0.04f, Text(samples));
            CollectionAssert.IsSubsetOf(new[] { 0, 1, 2 }, samples.Where(s => s.state == "Skid").Select(s => s.frame).ToList(), Text(samples));
            Assert.AreEqual("Run", samples[samples.Count - 1].state, Text(samples));
            Assert.IsFalse(samples.Any(s => s.state == "Idle"), Text(samples));
            // Kök ters yerçekiminde 180° döner: flipX dünyadaki yönün tersi.
            Assert.AreEqual((-from < 0) ^ flipped, Body.flipX, Seen);
        }

        [UnityTest]
        public IEnumerator SlowTurnDoesNotSkid()
        {
            yield return LandOnFloor();
            yield return Expect("Idle", "durma");
            Input.LeftStick = Vector2.right;
            // WaitFixedSteps değil: sonundaki kare araya fazladan fizik adımı sokabilir ve hız eşiği aşar.
            for (int i = 0; i < 2; i++) yield return new WaitForFixedUpdate();
            Assert.Less(Player.Velocity.x, Player.Stats.MaxRun * SkidDetector.MinSpeedRatio);
            Input.LeftStick = Vector2.left;
            var samples = new List<(string state, int frame)>();
            yield return Record(0.3f, samples);
            Assert.AreEqual(0, Entries(samples, "Skid"), Text(samples));
        }

        [UnityTest]
        public IEnumerator JumpCutsTheSkid()
        {
            yield return RunOnFloor(1f);
            Input.LeftStick = Vector2.left;
            yield return Expect("Skid", "donus-kaymasi");
            yield return PressJump();
            yield return Expect("Jump", "ziplama");
            var samples = new List<(string state, int frame)>();
            yield return Record(0.1f, samples);
            Assert.AreEqual(0, Entries(samples, "Skid"), Text(samples));
        }

        // Hayalet aynı controller'ı: çömelme ölçek işaretinden, kayma konum farkı ve bakış yönünden.
        [UnityTest]
        public IEnumerator GhostDucksWithoutDoubleSquash_AndSkids()
        {
            var ghost = GhostView.CreateFrom(Body, Animator, jumpSpeed: Player.Stats.JumpSpeed,
                gravity: Player.Stats.CoreGravity, stats: Player.Stats);
            Track(ghost.gameObject);
            ghost.SetVisible(true);
            var animator = ghost.GetComponentInChildren<Animator>();
            var body = animator.GetComponent<SpriteRenderer>();
            var pose = new GhostPose { Position = Origin, FacingRight = true, IsGrounded = true, BodyScale = GhostBodyScale.DuckMarker };
            float deadline = Time.time + 0.4f;
            while (Time.time < deadline)
            {
                ghost.Apply(pose);
                yield return null;
            }
            Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Duck"));
            StringAssert.StartsWith("barda-comelme_", body.sprite.name);
            Assert.AreEqual(Vector3.one, body.transform.parent.localScale);

            pose.BodyScale = Vector2.one;
            pose.Speed = Player.Stats.MaxRun;
            int skids = 0;
            bool was = false;
            var x = Origin.x;
            Time.captureDeltaTime = 1f / 60f;
            try
            {
                // Önce sağa koşar, sonra bakış sola döner ama gövde bir süre daha sağa kayar.
                for (int i = 0; i < 60; i++)
                {
                    bool turned = i >= 20;
                    x += (i < 26 ? 1f : -1f) * pose.Speed / 60f;
                    pose.Position = new Vector2(x, Origin.y);
                    pose.FacingRight = !turned;
                    ghost.Apply(pose);
                    yield return new WaitForEndOfFrame();
                    bool now = animator.GetCurrentAnimatorStateInfo(0).IsName("Skid");
                    if (now && !was) skids++;
                    was = now;
                    yield return null;
                }
            }
            finally { Time.captureDeltaTime = 0f; }
            Assert.AreEqual(1, skids);
            Assert.IsFalse(was, "koşuya dönmeli");
        }

        // ---- Duvar (BA3) ----

        private int WallTired => Animator.GetBool("IsWallTired") ? 1 : 0;

        private float BodyRed
        {
            get
            {
                var block = new MaterialPropertyBlock();
                Body.GetPropertyBlock(block);
                return block.GetFloat("_FlashAmount");
            }
        }

        // Sprite'taki duvar çizgisi (x = 46 px) duvar yüzeyinde.
        private void AssertFeetOn(float wallFaceX, int side)
        {
            var sprite = Body.transform.position.x + side * WallAnimMath.SpriteWallDistance;
            Assert.AreEqual(wallFaceX, sprite, 0.015f, Seen);
        }

        // Kare atlaması okunabilsin diye küçük, sabit adım. Ardışık kareler arası fark -4..3.
        private IEnumerator Steps(float seconds, List<int> steps, System.Action<float> climbed = null)
        {
            Time.captureDeltaTime = 1f / 120f;
            try
            {
                yield return null;
                yield return null;
                int previous = Frame;
                float from = Player.PlayerRigidbody.position.y;
                for (int i = 0; i < seconds * 120f; i++)
                {
                    yield return null;
                    Assert.IsTrue(Info.IsName("Climb"), Seen);
                    steps.Add((Frame - previous + 12) % 8 - 4);
                    previous = Frame;
                }
                climbed?.Invoke(Player.PlayerRigidbody.position.y - from);
            }
            finally { Time.captureDeltaTime = 0f; }
        }

        [UnityTest]
        public IEnumerator ClimbFramesFollowTheWall_ForwardUp_BackDown_HeldWhenStill()
        {
            yield return ClimbRightWall();
            yield return Expect("Climb", "tirmanma");

            Input.LeftStick = Vector2.up;
            yield return WaitFixedSteps(2);
            var steps = new List<int>();
            float climbed = 0f;
            yield return Steps(0.6f, steps, d => climbed = d);
            Assert.IsTrue(steps.All(s => s == 0 || s == 1), string.Join(",", steps));
            Assert.AreEqual(climbed / WallAnimMath.ClimbCycleDistance * 8f, steps.Sum(), 1.5f, "kare sayısı gidilen yolu izlemeli");

            Input.LeftStick = Vector2.down;
            yield return WaitFixedSteps(2);
            steps.Clear();
            yield return Steps(0.4f, steps, d => climbed = d);
            Assert.IsTrue(steps.All(s => s == 0 || s == -1), string.Join(",", steps));
            Assert.Less(climbed, -3f, "aşağı inilmedi");
            Assert.AreEqual(climbed / WallAnimMath.ClimbCycleDistance * 8f, steps.Sum(), 1.5f, "kare sayısı gidilen yolu izlemeli");

            Input.LeftStick = Vector2.zero;
            yield return WaitFixedSteps(2);
            steps.Clear();
            yield return Steps(0.3f, steps);
            CollectionAssert.AreEqual(Enumerable.Repeat(0, steps.Count), steps, string.Join(",", steps));
        }

        [UnityTest]
        public IEnumerator TiredPoseStartsAndEndsWithTheRedFlash()
        {
            yield return ClimbRightWall();
            yield return Expect("Climb", "tirmanma");
            Player.ConsumeWallStamina(Player.CurrentWallStamina - (Player.Stats.ClimbTiredThreshold + 1.5f));

            float deadline = Time.unscaledTime + Timeout;
            while (WallTired == 0 && Time.unscaledTime < deadline)
            {
                Assert.AreEqual(0f, BodyRed, "yorgunluk pozundan önce kırmızı");
                yield return null;
            }
            Assert.AreEqual(1, WallTired, Seen);
            Assert.Greater(BodyRed, 0f, "pozla aynı karede kırmızı");
            yield return Expect("WallTired", "duvarda-yorulma");

            // Yorgunken tırmanmak tırmanma okunur, yanıp sönme sürer.
            Input.LeftStick = Vector2.up;
            yield return Expect("Climb", "tirmanma");
            Assert.IsTrue(Player.UIController.IsStaminaWarning);
            Input.LeftStick = Vector2.zero;
            yield return Expect("WallTired", "duvarda-yorulma");

            Player.ConsumeWallStamina(Player.CurrentWallStamina);
            yield return WaitForAir();
            yield return null;
            Assert.IsFalse(Player.UIController.IsStaminaWarning);
            Assert.AreEqual(0, WallTired);
            Assert.AreEqual(0f, BodyRed);
            yield return Expect("Fall", "dusme");
        }

        [UnityTest]
        public IEnumerator SlideHoldsItsPoseFacingEachWall([Values(1, -1)] int side)
        {
            float face = Player.PlayerRigidbody.position.x + side * WallTouchOffset;
            SpawnWall(side > 0 ? face : face - 2f);
            Input.LeftStick = new Vector2(side, 0f);
            yield return WaitForWallSlide();
            yield return Expect("WallSlide", "duvardan-kayma");
            var frames = new HashSet<string>();
            float deadline = Time.time + 0.5f;
            while (Time.time < deadline)
            {
                Assert.IsTrue(Info.IsName("WallSlide"), "titreme; " + Seen);
                Assert.AreEqual(side < 0, Body.flipX, Seen);
                AssertFeetOn(face, side);
                frames.Add(Body.sprite.name);
                yield return null;
            }
            Assert.Greater(frames.Count, 2, string.Join(",", frames));

            Input.LeftStick = Vector2.zero;
            yield return Expect("Fall", "dusme");
            Assert.AreEqual(0f, Body.transform.parent.localPosition.x, 1e-4f, "kaydırma duvarda kalır");
        }

        [UnityTest]
        public IEnumerator ClimbFacesTheWall_WhileStickAwayKeepsGameplayFacing([Values(1, -1)] int side)
        {
            float face = Player.PlayerRigidbody.position.x + side * WallTouchOffset;
            SpawnWall(side > 0 ? face : face - 2f);
            Input.IsRightBumperHeld = true;
            yield return WaitForState<ClimbState>();
            Input.LeftStick = new Vector2(-side, 0f);
            yield return Expect("Climb", "tirmanma");
            yield return WaitFixedSteps(2);
            Assert.IsInstanceOf<ClimbState>(Player.CurrentState);
            Assert.AreEqual(side < 0, Body.flipX, "gövde duvara bakmalı; " + Seen);
            Assert.AreEqual(new Vector2(-side, 0f), Player.FacingDirection, "dash yönü stick'i izlemeye devam eder");
            AssertFeetOn(face, side);
        }

        [UnityTest]
        public IEnumerator ReleasingIntoASlideNeverShowsTheFallPose()
        {
            yield return ClimbRightWall();
            Input.LeftStick = Vector2.right;
            yield return Expect("Climb", "tirmanma");
            Input.IsRightBumperHeld = false;
            float deadline = Time.time + 0.3f;
            while (Time.time < deadline)
            {
                yield return null;
                Assert.IsTrue(Info.IsName("Climb") || Info.IsName("WallSlide"), "titreme; " + Seen);
                Assert.IsFalse(Body.flipX, Seen);
            }
            Assert.IsTrue(Info.IsName("WallSlide"), Seen);
        }

        [UnityTest]
        public IEnumerator ClimbJumpAndWallJumpPlayJump()
        {
            yield return ClimbRightWall();
            yield return Expect("Climb", "tirmanma");
            yield return PressJump();
            yield return Expect("Jump", "ziplama");
            Assert.Less(Info.normalizedTime, 0.3f, Seen);

            yield return ResetPlayerAt(Origin);
            yield return ClimbRightWall();
            yield return Expect("Climb", "tirmanma");
            Input.LeftStick = Vector2.left;
            yield return PressJump();
            yield return Expect("Jump", "ziplama");
            Assert.IsTrue(Body.flipX, Seen);
        }

        [UnityTest]
        public IEnumerator GravityFlippedClimbKeepsFeetOnTheWall([Values(1, -1)] int side)
        {
            var area = new GameObject("GravityZone");
            Track(area);
            area.transform.position = Player.PlayerRigidbody.position;
            area.AddComponent<BoxCollider2D>().size = new Vector2(30f, 30f);
            SetField(area.AddComponent<GravityZone>(), "direction", GravityDirection.Up);
            float face = Player.PlayerRigidbody.position.x + side * WallTouchOffset;
            SpawnWall(side > 0 ? face : face - 2f);
            Physics2D.SyncTransforms();
            float deadline = Time.unscaledTime + Timeout;
            // Görsel takla gecikmeli: bitmesini bekle.
            while ((Player.GravitySign > 0 || Body.transform.up.y > -0.999f) && Time.unscaledTime < deadline) yield return null;
            Input.IsRightBumperHeld = true;
            yield return WaitForState<ClimbState>();
            yield return Expect("Climb", "tirmanma");
            AssertFeetOn(face, side);
            // Kök 180° döndü: flipX dünyadaki yönün tersi.
            Assert.AreEqual(side > 0, Body.flipX, Seen);
        }

        // Hayalet aynı controller'ı mesajdaki alanlarla sürer.
        [UnityTest]
        public IEnumerator GhostClimbsAndSlides()
        {
            var ghost = GhostView.CreateFrom(Body, Animator, jumpSpeed: Player.Stats.JumpSpeed,
                gravity: Player.Stats.CoreGravity);
            Track(ghost.gameObject);
            ghost.SetVisible(true);
            var animator = ghost.GetComponentInChildren<Animator>();
            var body = animator.GetComponent<SpriteRenderer>();
            var pose = new GhostPose { Position = Origin, FacingRight = true, IsWallClimbing = true, BodyScale = Vector2.one };
            for (int i = 0; i < 3; i++)
            {
                ghost.Apply(pose);
                yield return null;
            }
            Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Climb"));
            string still = body.sprite.name;
            yield return null;
            Assert.AreEqual(still, body.sprite.name);
            Assert.AreEqual(Origin.x + WallAnimMath.WallFaceDistance,
                body.transform.position.x + WallAnimMath.SpriteWallDistance, 0.015f);

            pose.VerticalVelocity = Player.Stats.ClimbUpSpeed;
            var frames = new HashSet<string>();
            for (int i = 0; i < 20; i++)
            {
                ghost.Apply(pose);
                yield return new WaitForSeconds(0.02f);
                frames.Add(body.sprite.name);
            }
            Assert.Greater(frames.Count, 2, string.Join(",", frames));

            pose.IsWallClimbing = false;
            pose.IsWallSliding = true;
            pose.VerticalVelocity = -3f;
            for (int i = 0; i < 3; i++)
            {
                ghost.Apply(pose);
                yield return null;
            }
            Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("WallSlide"));
        }

        // ---- Sapan (BA4) ----

        private float Lean => Mathf.DeltaAngle(0f, Body.transform.parent.localEulerAngles.z);

        private float MaxLean => Player.GetComponentInChildren<PlayerSquash>().Settings.SlingLeanMaxDegrees;

        /// <summary>Oyuncudan <paramref name="direction"/> yönündeki node'da sapanı kurar (yön tam olsun diye anchor'lar elle).</summary>
        private void StartSling(Vector2 direction)
        {
            var node = Player.PlayerRigidbody.position + direction.normalized * 4f;
            Input.IsLeftTriggerHeld = Input.IsRightTriggerHeld = true;
            Player.LeftAnchor = node;
            Player.RightAnchor = node;
            Player.TransitionToState(new SlingshotState(Player));
        }

        /// <summary>Kare sonlarında durum, sprite karesi ve eğimi toplar; sapan bitip eğim sıfırlanınca durur.</summary>
        private IEnumerator RecordSling(List<(string state, int frame, float lean)> samples, float extraSeconds = 0.25f)
        {
            Time.captureDeltaTime = 1f / 60f;
            try
            {
                float left = extraSeconds;
                for (int i = 0; i < 180 && left > 0f; i++)
                {
                    yield return new WaitForEndOfFrame();
                    samples.Add((Name(), Frame, Lean));
                    if (Player.CurrentState is not SlingshotState) left -= 1f / 60f;
                    yield return null;
                }
            }
            finally { Time.captureDeltaTime = 0f; }
        }

        private static string Order(List<(string state, int frame, float lean)> samples) =>
            string.Join(">", samples.Select(s => s.state).Where((s, i) => i == 0 || samples[i - 1].state != s));

        private static string Dump(List<(string state, int frame, float lean)> samples) =>
            string.Join(" ", samples.Select(s => $"{s.state}:{s.frame}:{s.lean:F0}"));

        [UnityTest]
        public IEnumerator SlingPlaysGatherFlightReleaseAndLeans(
            [Values(0, 1, 2, 3, 4)] int shot)
        {
            // yatay, çapraz yukarı, dik yukarı (bakış sağ), sola yatay, sola çapraz yukarı
            Vector2 direction = new[] { Vector2.right, new Vector2(1f, 1f), Vector2.up, Vector2.left, new Vector2(-1f, 1f) }[shot];
            float expected = new[] { 0f, 1f, 1f, 0f, -1f }[shot] * MaxLean;
            yield return null;
            StartSling(direction);
            var samples = new List<(string state, int frame, float lean)>();
            yield return RecordSling(samples);

            StringAssert.Contains("SlingGather>SlingFlight>SlingRelease>", Order(samples), Dump(samples));
            var gather = samples.Where(s => s.state == "SlingGather").ToList();
            var flight = samples.Where(s => s.state == "SlingFlight").ToList();
            var release = samples.Where(s => s.state == "SlingRelease").ToList();
            Assert.AreEqual(2, gather.Max(s => s.frame), "son gerilme pozu görünmeli: " + Dump(samples));
            CollectionAssert.AreEqual(new[] { 3, 4, 5, 6 }, flight.Select(s => s.frame).Distinct(), Dump(samples));
            CollectionAssert.AreEqual(new[] { 7, 8 }, release.Select(s => s.frame).Distinct(), Dump(samples));
            Assert.IsTrue(gather.All(s => Mathf.Abs(s.lean) < 0.01f), "gerilmede dik: " + Dump(samples));
            Assert.IsTrue(flight.All(s => Mathf.Abs(s.lean - expected) < 0.1f), $"uçuşta {expected}: " + Dump(samples));
            Assert.AreEqual(0f, samples[samples.Count - 1].lean, 0.01f, Dump(samples));
            if (direction.x != 0f) Assert.AreEqual(direction.x < 0f, Body.flipX, Seen);
        }

        private IEnumerable<ArmVisual> Arms => Player.GetComponentsInChildren<ArmVisual>(true);

        // Omuz = çizginin ilk noktası.
        private Vector2 ShoulderOffset(ArmVisual arm) =>
            (Vector2)arm.GetComponent<LineRenderer>().GetPosition(0) - (Vector2)Player.transform.position;

        private float BodyWidth => Player.GetComponentInChildren<PlayerAnimationController>().BodyWidth;

        // Esnemesiz omuz (rest) gövdenin o anki genişliğiyle.
        private Vector2 Widened(Vector2 rest) => new Vector2(rest.x * BodyWidth, rest.y);

        private Vector2 GameplayShoulder(ArmVisual arm) =>
            (Vector2)(arm.Side == New_Scripts.Player.ActiveArm.Left ? Player.LeftArm : Player.RightArm).transform.position
            - (Vector2)Player.transform.position;

        // BA9: kalkışta gövde incelir (Jump squash), çizilen omuz onunla gelir; ölçek 1'de yer birebir aynıdır.
        [UnityTest]
        public IEnumerator ArmShouldersFollowTheBodyWidthAtTakeoff()
        {
            yield return LandOnFloor();
            yield return new WaitForSeconds(0.5f);
            yield return new WaitForEndOfFrame();
            foreach (var arm in Arms)
                Assert.Less(Vector2.Distance(GameplayShoulder(arm), ShoulderOffset(arm)), 1e-3f, arm.name);
            yield return PressJump();
            float narrowest = 1f;
            for (int i = 0; i < 12; i++)
            {
                yield return new WaitForEndOfFrame();
                narrowest = Mathf.Min(narrowest, BodyWidth);
                foreach (var arm in Arms)
                    Assert.Less(Vector2.Distance(Widened(GameplayShoulder(arm)), ShoulderOffset(arm)), 1e-3f,
                        $"{arm.name}, genişlik {BodyWidth:0.00}");
                yield return null;
            }
            Assert.Less(narrowest, 0.8f, "zıplama esnemesi görülmeli");
        }

        [UnityTest]
        public IEnumerator ArmShouldersFollowTheSlingLean_AndReturnExactly()
        {
            yield return null;
            // Çizgi LateUpdate'te çizilir: kare sonu dışında gövde fizikle kaymış olur.
            yield return new WaitForEndOfFrame();
            var rest = Arms.ToDictionary(a => a, a => new Vector2(ShoulderOffset(a).x / BodyWidth, ShoulderOffset(a).y));
            StartSling(Vector2.up);
            yield return WaitFixedSteps(10);
            yield return new WaitForEndOfFrame();
            var lean = Player.GetComponentInChildren<PlayerAnimationController>().ShoulderLean;
            foreach (var arm in Arms)
            {
                Vector2 expected = lean.Apply(Widened(rest[arm]));
                Assert.Greater(Vector2.Distance(expected, rest[arm]), 0.1f, "eğimde omuz kaymalı");
                Assert.Less(Vector2.Distance(expected, ShoulderOffset(arm)), 0.02f, arm.name);
            }
            // Oynanış omuz noktası (ArmController) yerinde.
            Assert.Less(Vector2.Distance(Player.LeftArm.transform.position - Player.transform.position, rest[Arms.First(a => a.Side == New_Scripts.Player.ActiveArm.Left)]), 0.02f);

            yield return ResetPlayerAt(Origin);
            yield return new WaitForEndOfFrame();
            foreach (var arm in Arms) Assert.Less(Vector2.Distance(Widened(rest[arm]), ShoulderOffset(arm)), 0.02f, arm.name);
        }

        // Property block'u olmayan konturlu sprite, maskede başka sprite'ın dokusuyla çizilir (OutlineMaskFix).
        [Test]
        public void EveryOutlinedPlayerSpriteIsUnbatched()
        {
            var outlined = Player.GetComponentsInChildren<SpriteRenderer>(true)
                .Where(r => (r.renderingLayerMask & ~1u) != 0).ToList();
            Assert.GreaterOrEqual(outlined.Count, 9);
            foreach (var renderer in outlined) Assert.IsTrue(renderer.HasPropertyBlock(), renderer.name);
        }

        [UnityTest]
        public IEnumerator SlingKeepsItsFacingAgainstTheStick()
        {
            yield return null;
            Input.LeftStick = Vector2.left;
            StartSling(new Vector2(1f, 1f));
            yield return WaitFixedSteps(10);
            yield return null;
            Assert.IsInstanceOf<SlingshotState>(Player.CurrentState);
            Assert.IsFalse(Body.flipX, Seen);
            Assert.AreEqual(Vector2.left, Player.FacingDirection, "oynanışın yönü stick'i izler");
            Assert.AreEqual(MaxLean, Lean, 0.1f);
        }

        [UnityTest]
        public IEnumerator CancelledSlingShowsNoRelease()
        {
            yield return null;
            StartSling(new Vector2(1f, 1f));
            yield return Expect("SlingGather", "sapan");
            Input.IsLeftTriggerHeld = Input.IsRightTriggerHeld = false;
            var samples = new List<(string state, int frame, float lean)>();
            yield return RecordSling(samples);
            StringAssert.DoesNotContain("SlingFlight", Order(samples), Dump(samples));
            StringAssert.DoesNotContain("SlingRelease", Order(samples), Dump(samples));
            yield return Expect("Fall", "dusme");
            Assert.AreEqual(0f, Lean, 0.01f);
        }

        [UnityTest]
        public IEnumerator SlingIntoACeilingShowsNoRelease()
        {
            SpawnCeiling(Player.PlayerRigidbody.position.y + 6f);
            yield return null;
            StartSling(Vector2.up);
            var samples = new List<(string state, int frame, float lean)>();
            yield return RecordSling(samples);
            StringAssert.Contains("SlingFlight", Order(samples), Dump(samples));
            StringAssert.DoesNotContain("SlingRelease", Order(samples), Dump(samples));
            Assert.AreEqual(0f, Lean, 0.01f, Dump(samples));
        }

        [UnityTest]
        public IEnumerator DashAndRespawnAfterSlingClearTheLeanAtOnce()
        {
            yield return null;
            StartSling(new Vector2(1f, 1f));
            yield return WaitWhileState<SlingshotState>();
            yield return PressDash();
            yield return WaitForState<DashState>();
            yield return null;
            Assert.AreEqual(0f, Lean, 0.01f, Seen);
            yield return Expect("Dash", "dash");

            yield return ResetPlayerAt(Origin);
            StartSling(new Vector2(1f, 1f));
            yield return WaitFixedSteps(10);
            yield return null;
            Assert.AreEqual(MaxLean, Lean, 0.1f, Seen);
            yield return ResetPlayerAt(Origin);
            yield return null;
            Assert.AreEqual(0f, Lean, 0.01f, Seen);
        }

        [UnityTest]
        public IEnumerator GravityFlippedSlingLeansTowardTheFlight([Values(1, -1)] int side)
        {
            var area = new GameObject("GravityZone");
            Track(area);
            area.transform.position = Player.PlayerRigidbody.position;
            area.AddComponent<BoxCollider2D>().size = new Vector2(80f, 80f);
            SetField(area.AddComponent<GravityZone>(), "direction", GravityDirection.Up);
            Physics2D.SyncTransforms();
            float deadline = Time.unscaledTime + Timeout;
            while ((Player.GravitySign > 0 || Body.transform.up.y > -0.999f) && Time.unscaledTime < deadline) yield return null;

            StartSling(new Vector2(side, 1f));
            yield return WaitFixedSteps(10);
            yield return null;
            Assert.IsInstanceOf<SlingshotState>(Player.CurrentState);
            yield return Expect("SlingFlight", "sapan");
            // Dünyada burun uçuş yönüne: gövdenin sağ ekseni aynalanmış haliyle yukarı bakar.
            Vector2 nose = (Vector2)Body.transform.TransformDirection(Body.flipX ? Vector3.left : Vector3.right);
            Assert.AreEqual(side, Mathf.Sign(nose.x), $"yön {nose}; {Seen}");
            Assert.AreEqual(Mathf.Sin(MaxLean * Mathf.Deg2Rad), nose.y, 0.01f, $"eğim {nose}; {Seen}");
        }

        [UnityTest]
        public IEnumerator GhostPlaysSlingFromPosesAlone()
        {
            var ghost = GhostView.CreateFrom(Body, Animator, jumpSpeed: Player.Stats.JumpSpeed,
                gravity: Player.Stats.CoreGravity, stats: Player.Stats);
            Track(ghost.gameObject);
            ghost.SetVisible(true);
            var animator = ghost.GetComponentInChildren<Animator>();
            var squash = animator.transform.parent;
            var seen = new List<string>();
            var leans = new List<float>();
            var node = Origin + new Vector2(3f, 3f);
            var pose = new GhostPose
            {
                Position = Origin, FacingRight = false, BodyScale = Vector2.one, SlingshotExhausted = true,
                LeftAnchor = node, RightAnchor = node
            };

            IEnumerator Play(int frames)
            {
                for (int i = 0; i < frames; i++)
                {
                    ghost.Apply(pose);
                    yield return null;
                    var info = animator.GetCurrentAnimatorStateInfo(0);
                    foreach (var n in new[] { "SlingGather", "SlingFlight", "SlingRelease", "Fall" })
                        if (info.IsName(n) && (seen.Count == 0 || seen[seen.Count - 1] != n)) seen.Add(n);
                    leans.Add(Mathf.DeltaAngle(0f, squash.localEulerAngles.z));
                }
            }

            Time.captureDeltaTime = 1f / 60f;
            try
            {
                yield return Play(6);
                pose.LeftAnchor = pose.RightAnchor = null;
                pose.Speed = pose.VerticalVelocity = Player.Stats.SlingDashSpeed * Mathf.Sqrt(0.5f);
                yield return Play(20);
                Assert.AreEqual(-MaxLean, leans[leans.Count - 1], 0.1f, "sola yukarı");
                pose.Speed = Player.Stats.SlingEndSpeed;
                pose.VerticalVelocity = -1f;
                yield return Play(20);
            }
            finally { Time.captureDeltaTime = 0f; }

            StringAssert.EndsWith("SlingGather>SlingFlight>SlingRelease>Fall", string.Join(">", seen));
            Assert.AreEqual(0f, leans[leans.Count - 1], 0.01f);
        }

        // ---- BA6: uçurum kenarı ve duvarı itme ----

        private const float FloorGap = 0.02f;

        /// <summary>Kenarı oyuncunun merkezinden <paramref name="side"/> yönünde <paramref name="edge"/> kadar ileride olan zemin.</summary>
        private GameObject SpawnLedge(int side, float edge = 0f, int layer = GroundLayer, int down = 1)
        {
            var center = Player.PlayerRigidbody.position;
            var floor = SpawnBox("Ledge", center + new Vector2(side * (edge - 5f), -down * (1f + FloorGap)),
                new Vector2(10f, 1f), 0f);
            floor.layer = layer;
            Physics2D.SyncTransforms();
            return floor;
        }

        /// <summary>Kenarın ötesinde, ana zeminden <paramref name="drop"/> kadar alçak zemin.</summary>
        private void SpawnLower(int side, float drop) => SpawnBox("Lower",
            Player.PlayerRigidbody.position + new Vector2(side * 5f, -(1f + FloorGap) - drop), new Vector2(10f, 1f), 0f);

        /// <summary>Yüzü oyuncu merkezinden 0,52 birim ötedeki duvar (hareketin bıraktığı cilt payı kadar).</summary>
        private GameObject SpawnSideWall(int side, float distance = 0.52f, int layer = GroundLayer)
        {
            var wall = SpawnBox("Wall", Player.PlayerRigidbody.position + new Vector2(side * (distance + 0.5f), 2f),
                new Vector2(1f, 8f), 0f);
            wall.layer = layer;
            Physics2D.SyncTransforms();
            return wall;
        }

        private IEnumerator Stays(string state, int frames = 12)
        {
            for (int i = 0; i < frames; i++)
            {
                yield return null;
                Assert.IsTrue(Info.IsName(state), $"{state} kalmalıydı ({i}. kare); {Seen}");
            }
        }

        private IEnumerator StandFacing(int side)
        {
            Body.flipX = (side < 0) ^ (Player.GravitySign < 0);
            yield return WaitForGround();
        }

        [UnityTest]
        public IEnumerator LedgeAheadPlaysTheBalanceLoop([Values(1, -1)] int side)
        {
            SpawnLedge(side);
            yield return StandFacing(side);
            yield return Expect("Ledge", "ucurum-kenari");
            yield return Stays("Ledge", 60);
        }

        [UnityTest]
        public IEnumerator LedgeBehindDoesNothingUntilTurned([Values(1, -1)] int side)
        {
            SpawnLedge(side);
            yield return StandFacing(-side);
            yield return Expect("Idle", "durma");
            yield return Stays("Idle");

            Body.flipX = side < 0;
            yield return null;
            yield return Expect("Ledge", "ucurum-kenari");
        }

        [UnityTest]
        public IEnumerator SmallStepAndOneTilePitDoNotTeeter([Values(0.3f, 1f)] float drop)
        {
            SpawnLedge(1);
            SpawnLower(1, drop);
            yield return StandFacing(1);
            yield return Expect("Idle", "durma");
            yield return Stays("Idle");
        }

        [UnityTest]
        public IEnumerator TwoTileDropTeeters()
        {
            SpawnLedge(1);
            SpawnLower(1, 2f);
            yield return StandFacing(1);
            yield return Expect("Ledge", "ucurum-kenari");
        }

        [UnityTest]
        public IEnumerator TheMiddleOfAPlatformDoesNotTeeter([Values(1, -1)] int side)
        {
            yield return LandOnFloor();
            yield return StandFacing(side);
            yield return Expect("Idle", "durma");
            yield return Stays("Idle");
        }

        [UnityTest]
        public IEnumerator OneWayLedgeTeetersAndSpikesAreNotGround()
        {
            SpawnLedge(1, 0f, 10); // OneWay
            var spike = SpawnBox("Spike", Player.PlayerRigidbody.position + new Vector2(1f, -1f), new Vector2(2f, 1f), 0f);
            spike.layer = 8; // Death
            spike.GetComponent<BoxCollider2D>().isTrigger = true;
            yield return StandFacing(1);
            yield return Expect("Ledge", "ucurum-kenari");
        }

        [UnityTest]
        public IEnumerator WalkingInputLeavesTheLedgeAndJumpCutsIt()
        {
            SpawnLedge(1);
            yield return StandFacing(1);
            yield return Expect("Ledge", "ucurum-kenari");
            yield return PressJump();
            yield return Expect("Hop", "yerinde-ziplama");

            yield return ResetPlayerAt(Origin);
            yield return StandFacing(1);
            yield return Expect("Ledge", "ucurum-kenari");
            Input.LeftStick = Vector2.left;
            yield return Expect("Run", "kosu-2");
        }

        [UnityTest]
        public IEnumerator DuckingAtTheLedgeShowsTheDuck()
        {
            SpawnLedge(1);
            yield return StandFacing(1);
            yield return Expect("Ledge", "ucurum-kenari");
            Input.LeftStick = Vector2.down;
            yield return Expect("Duck", "comelme");
        }

        [UnityTest]
        public IEnumerator LedgeOnAMovingPlatformStaysSteady([Values(1, -1)] int drift)
        {
            var floor = SpawnLedge(1);
            var platform = floor.AddComponent<DriftingPlatform>();
            platform.Velocity = new Vector2(drift * 3f, 0f);
            yield return StandFacing(1);
            yield return WaitFixedSteps(5);
            yield return Expect("Ledge", "ucurum-kenari");
            float start = Player.PlayerRigidbody.position.x;
            yield return Stays("Ledge", 60);
            Assert.Greater((Player.PlayerRigidbody.position.x - start) * drift, 0.5f, "platform taşımadı");
        }

        [UnityTest]
        public IEnumerator PushingAWallTouchesItWithTheBody([Values(1, -1)] int side)
        {
            yield return LandOnFloor();
            var wall = SpawnSideWall(side, 1.5f);
            Input.LeftStick = new Vector2(side, 0f);
            yield return Expect("Push", "duvari-itme");
            yield return WaitFixedSteps(10);
            yield return null;
            float face = wall.transform.position.x - side * 0.5f;
            // Şeritte duvar pikseli x = 46: merkezden 14 piksel.
            float edge = Body.transform.position.x + side * WallAnimMath.SpriteWallDistance;
            float inside = (edge - face) * side;
            TestContext.WriteLine($"yön {side}: duvar yüzeyi {face:F4}, sprite kenarı {edge:F4}, içeri {inside:F4}, " +
                                  $"gövde-duvar boşluğu {(face - Player.PlayerRigidbody.position.x) * side:F4}");
            Assert.AreEqual(0f, inside, 0.025f, "sprite duvar yüzeyinde değil");
            Assert.AreEqual(side < 0, Body.flipX, Seen);
            yield return Stays("Push", 40);
            // Efor bakışı şeritten: gözler kısık ve ileride (BA7'nin göz verisi yolu).
            yield return new WaitForEndOfFrame();
            AssertEyesFollowThePose();
            Assert.IsTrue(Eyes.Eyes[0].blinkRenderer.enabled, Seen);

            Input.LeftStick = Vector2.zero;
            yield return null;
            yield return null;
            Assert.IsFalse(Info.IsName("Push"), "stick bırakılınca anında biter; " + Seen);
            yield return Expect("Idle", "durma");
            yield return new WaitForEndOfFrame();
            AssertEyesNormal();
            Assert.AreEqual(-0.03f, Body.transform.position.x - Player.PlayerRigidbody.position.x, 0.05f, "kaydırma kalktı");
        }

        [UnityTest]
        public IEnumerator JumpDashAndDuckCutThePush()
        {
            yield return LandOnFloor();
            SpawnSideWall(1);
            Input.LeftStick = Vector2.right;
            yield return Expect("Push", "duvari-itme");
            yield return PressJump();
            yield return Expect("Jump", "ziplama");

            yield return Expect("Push", "duvari-itme");
            Input.LeftStick = Vector2.down;
            yield return Expect("Duck", "comelme");

            Input.LeftStick = Vector2.right;
            yield return Expect("Push", "duvari-itme");
            Input.LeftStick = Vector2.up;
            yield return PressDash();
            yield return Expect("Dash", "dash");
        }

        [UnityTest]
        public IEnumerator GrabbingTheWallWinsOverPushing()
        {
            yield return LandOnFloor();
            SpawnSideWall(1);
            Input.LeftStick = Vector2.right;
            yield return Expect("Push", "duvari-itme");
            Input.IsRightBumperHeld = true;
            yield return Expect("Climb", "tirmanma");
        }

        [UnityTest]
        public IEnumerator OneWaySidesAreNotPushed()
        {
            yield return LandOnFloor();
            SpawnSideWall(1, 0.52f, 10);
            Input.LeftStick = Vector2.right;
            for (int i = 0; i < 20; i++)
            {
                yield return null;
                Assert.IsFalse(Info.IsName("Push"), Seen);
            }
        }

        [UnityTest]
        public IEnumerator FlippedGravityTeetersAndPushes([Values(1, -1)] int side)
        {
            FlipGravityZone();
            float deadline = Time.unscaledTime + Timeout;
            while ((Player.GravitySign > 0 || Body.transform.up.y > -0.999f) && Time.unscaledTime < deadline) yield return null;
            Player.OnStartRespawn();
            Teleport(Origin);
            Player.OnEndRespawn();
            Assert.Less(Player.GravitySign, 0);

            var floor = SpawnLedge(side, 0f, GroundLayer, -1);
            yield return StandFacing(side);
            yield return Expect("Ledge", "ucurum-kenari");
            Assert.AreEqual(side, Mathf.Sign(Player.FacingDirection.x), Seen);
            Object.Destroy(floor);

            SpawnLedge(side, 4f, GroundLayer, -1);
            var wall = SpawnBox("Wall", Player.PlayerRigidbody.position + new Vector2(side * 1.02f, -2f), new Vector2(1f, 8f), 0f);
            Input.LeftStick = new Vector2(side, 0f);
            yield return Expect("Push", "duvari-itme");
            yield return WaitFixedSteps(10);
            yield return null;
            float face = wall.transform.position.x - side * 0.5f;
            Vector3 nose = Body.transform.TransformDirection(Body.flipX ? Vector3.left : Vector3.right);
            Assert.AreEqual(side, Mathf.Sign(nose.x), "gövde duvara bakmıyor; " + Seen);
            float edge = Body.transform.position.x + side * WallAnimMath.SpriteWallDistance;
            TestContext.WriteLine($"ters, yön {side}: içeri {(edge - face) * side:F4}");
            Assert.AreEqual(0f, (edge - face) * side, 0.025f, "sprite duvar yüzeyinde değil");
        }

        [UnityTest]
        public IEnumerator GhostTeetersAtTheSameLedge()
        {
            SpawnLedge(1);
            var ghost = GhostView.CreateFrom(Body, Animator, jumpSpeed: Player.Stats.JumpSpeed,
                gravity: Player.Stats.CoreGravity, stats: Player.Stats);
            Track(ghost.gameObject);
            ghost.SetVisible(true);
            var animator = ghost.GetComponentInChildren<Animator>();
            var pose = new GhostPose { Position = Origin, FacingRight = true, IsGrounded = true, BodyScale = Vector2.one };

            IEnumerator Play(string state)
            {
                for (int i = 0; i < 8; i++)
                {
                    ghost.Apply(pose);
                    yield return null;
                }
                Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName(state), $"hayalet {state}, poz {pose.Position}");
            }

            yield return Play("Ledge");
            pose.FacingRight = false;
            yield return Play("Idle");
            pose.FacingRight = true;
            pose.Position += new Vector2(-2f, 0f);
            yield return Play("Idle");
            pose.Position = Origin + new Vector2(0f, 20f); // zemin yok (uyuyan oda gibi)
            yield return Play("Idle");
        }

        // ---- Bekleme hareketleri (BA7) ----

        private const float ShortWait = 0.15f;

        private PlayerAnimationController Controller => Player.GetComponentInChildren<PlayerAnimationController>();
        private PlayerEyesController Eyes => Player.GetComponentInChildren<PlayerEyesController>();
        private Vector3 EyePose => Animator.transform.Find("EyePose").localPosition;
        private (float first, float min, float max, System.Func<float> random)? _fidgetSettings;

        [TearDown]
        public void RestoreFidgets()
        {
            if (_fidgetSettings is not { } saved) return;
            var timer = Controller.IdleFidgets;
            (timer.FirstDelay, timer.MinGap, timer.MaxGap, Controller.FidgetRandom) = saved;
            _fidgetSettings = null;
        }

        private void ShortenFidgets()
        {
            var timer = Controller.IdleFidgets;
            _fidgetSettings ??= (timer.FirstDelay, timer.MinGap, timer.MaxGap, Controller.FidgetRandom);
            timer.FirstDelay = timer.MinGap = timer.MaxGap = ShortWait;
        }

        private IEnumerator IdleOnFloor()
        {
            ShortenFidgets();
            yield return LandOnFloor();
            yield return Expect("Idle", "durma");
        }

        /// <summary>İstenen hareket başlayana kadar bekler (0.99: taç ve esneme sırayla, 0: bakınma ve taç).</summary>
        private IEnumerator Fidget(IdleFidget wanted)
        {
            Controller.FidgetRandom = () => wanted == IdleFidget.LookAround ? 0f : 0.99f;
            float deadline = Time.unscaledTime + 4f * Timeout;
            while (Controller.CurrentFidget != wanted && Time.unscaledTime < deadline) yield return null;
            Assert.AreEqual(wanted, Controller.CurrentFidget, Seen);
            yield return new WaitForEndOfFrame();
        }

        private static string StripOf(IdleFidget fidget) =>
            fidget == IdleFidget.LookAround ? "bakinma" : fidget == IdleFidget.Crown ? "tac" : "esneme";

        private void AssertEyesNormal()
        {
            foreach (var eye in Eyes.Eyes)
            {
                Assert.IsFalse(eye.blinkRenderer.enabled, "kapak açık olmalı; " + Seen);
                var offset = eye.pupilRenderer.transform.localPosition - eye.defaultPupilLocalPosition;
                Assert.Less(offset.magnitude, 1e-4f, "bakış normal olmalı; " + Seen);
            }
        }

        // Gözler klibin o karedeki bakışını ve kapağını gösterir.
        private void AssertEyesFollowThePose()
        {
            Vector3 pose = EyePose;
            int lid = EyeFollowMath.LidFrame(pose.z, Eyes.BlinkFrames.Count);
            Vector2 look = EyeFollowMath.PupilPose(pose, Eyes.MaxPupilOffset);
            foreach (var eye in Eyes.Eyes)
            {
                Assert.AreEqual(lid > 0, eye.blinkRenderer.enabled, $"kare {Frame} kapak {pose.z}");
                if (lid > 0) Assert.AreEqual(Eyes.BlinkFrames[lid], eye.blinkRenderer.sprite, $"kare {Frame}");
                Vector2 offset = eye.pupilRenderer.transform.localPosition - eye.defaultPupilLocalPosition;
                Assert.Less(Vector2.Distance(look, offset), 1e-4f, $"kare {Frame} bakış {pose}");
            }
        }

        [UnityTest]
        public IEnumerator FidgetStartsAfterTheWait_PlaysOnce_ReturnsToIdle()
        {
            yield return IdleOnFloor();
            Controller.FidgetRandom = () => 0f;
            var played = new List<IdleFidget>();
            for (int n = 0; n < 2; n++)
            {
                float deadline = Time.unscaledTime + Timeout;
                while (Controller.CurrentFidget == IdleFidget.None && Time.unscaledTime < deadline) yield return null;
                var fidget = Controller.CurrentFidget;
                played.Add(fidget);
                var frames = new HashSet<int>();
                float progress = 0f;
                deadline = Time.unscaledTime + 2f * Timeout;
                while (Controller.CurrentFidget == fidget && Time.unscaledTime < deadline)
                {
                    yield return new WaitForEndOfFrame();
                    if (Controller.CurrentFidget != fidget) break;
                    StringAssert.StartsWith($"barda-bekleme-{StripOf(fidget)}_", Body.sprite.name, Seen);
                    Assert.GreaterOrEqual(Controller.FidgetProgress, progress);
                    progress = Controller.FidgetProgress;
                    frames.Add(Frame);
                    AssertEyesFollowThePose();
                    yield return null;
                }
                Assert.Greater(frames.Count, 10, "klip oynamalı: " + string.Join(",", frames));
                Assert.Greater(progress, 0.9f);
                yield return Expect("Idle", "durma");
                AssertEyesNormal();
            }
            // Bir önceki testin son hareketi de sayılır: hangisiyle başladığı sabit değil.
            CollectionAssert.AreEquivalent(new[] { IdleFidget.LookAround, IdleFidget.Crown }, played);
        }

        public enum FidgetInput
        {
            LeftStick, LightLeftStick, RightStick, JumpPressed, JumpHeld, Dash,
            LeftTrigger, RightTrigger, LeftBumper, RightBumper
        }

        private void Press(FidgetInput input)
        {
            switch (input)
            {
                case FidgetInput.LeftStick: Input.LeftStick = Vector2.right; break;
                case FidgetInput.LightLeftStick: Input.LeftStick = new Vector2(0f, 0.2f); break;
                case FidgetInput.RightStick: Input.RightStick = new Vector2(-0.2f, 0f); break;
                case FidgetInput.JumpPressed: Input.IsJumpPressed = true; break;
                case FidgetInput.JumpHeld: Input.IsJumpHeld = true; break;
                case FidgetInput.Dash: Input.IsDashPressed = true; break;
                case FidgetInput.LeftTrigger: Input.IsLeftTriggerHeld = true; break;
                case FidgetInput.RightTrigger: Input.IsRightTriggerHeld = true; break;
                case FidgetInput.LeftBumper: Input.IsLeftBumperHeld = true; break;
                case FidgetInput.RightBumper: Input.IsRightBumperHeld = true; break;
            }
        }

        private void AssertCut()
        {
            Assert.AreEqual(IdleFidget.None, Controller.CurrentFidget, Seen);
            Assert.IsFalse(Name().StartsWith("Idle") && Name() != "Idle", Seen);
            StringAssert.DoesNotStartWith("barda-bekleme", Body.sprite.name, Seen);
            foreach (var eye in Eyes.Eyes) Assert.IsFalse(eye.blinkRenderer.enabled, "kapak açık olmalı; " + Seen);
        }

        // Esnemenin gözleri kapalı karesinde basılır: kesilen hareketin kapağı takılı kalmamalı.
        [UnityTest]
        public IEnumerator AnyInputCutsInTheSameFrame([Values] FidgetInput input)
        {
            yield return IdleOnFloor();
            yield return Fidget(IdleFidget.Yawn);
            float deadline = Time.unscaledTime + Timeout;
            while (EyePose.z < 0.95f && Time.unscaledTime < deadline) yield return new WaitForEndOfFrame();
            Assert.IsTrue(Eyes.Eyes[0].blinkRenderer.enabled, Seen);

            yield return null;
            Press(input);
            yield return null; // girdiyi işleyen kare
            yield return new WaitForEndOfFrame();
            AssertCut();
        }

        [UnityTest]
        public IEnumerator StickDriftDoesNotCut()
        {
            yield return IdleOnFloor();
            yield return Fidget(IdleFidget.LookAround);
            Input.RightStick = new Vector2(0.1f, 0.05f);
            yield return null;
            yield return new WaitForEndOfFrame();
            Assert.AreEqual(IdleFidget.LookAround, Controller.CurrentFidget, Seen);
        }

        public enum FidgetCut { Pause, Respawn, RoomTransition }

        [UnityTest]
        public IEnumerator PauseRespawnAndTransitionCutAndRestartTheWait([Values] FidgetCut cut)
        {
            yield return IdleOnFloor();
            yield return Fidget(IdleFidget.LookAround);
            try
            {
                yield return null;
                if (cut == FidgetCut.Pause) PauseManager.Instance.Pause();
                else if (cut == FidgetCut.Respawn) Player.OnStartRespawn();
                else Player.FreezeForTransition();
                if (cut == FidgetCut.Pause) Assert.IsTrue(PauseManager.IsPaused);
                yield return null;
                yield return new WaitForEndOfFrame();
                AssertCut();
                AssertEyesNormal();
                Controller.IdleFidgets.FirstDelay = 0.6f;
                float until = Time.unscaledTime + 0.8f;
                while (Time.unscaledTime < until)
                {
                    Assert.AreEqual(IdleFidget.None, Controller.CurrentFidget, "kesiliyken oynamaz; " + Seen);
                    yield return null;
                }
            }
            finally
            {
                if (PauseManager.IsPaused) PauseManager.Instance.Resume();
                if (cut == FidgetCut.Respawn) Player.OnEndRespawn();
            }
            if (cut == FidgetCut.RoomTransition) Player.UnfreezeFromTransition(TransitionDirection.Down);
            float resumed = Time.time;
            yield return WaitForGround();
            float deadline = Time.unscaledTime + Timeout;
            while (Controller.CurrentFidget == IdleFidget.None && Time.unscaledTime < deadline) yield return null;
            Assert.GreaterOrEqual(Time.time - resumed, 0.5f, "süre baştan sayılmalı");
        }

        private IEnumerator NeverFidgets()
        {
            float until = Time.time + 4f * ShortWait;
            while (Time.time < until)
            {
                Assert.AreEqual(IdleFidget.None, Controller.CurrentFidget, Seen);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator NoFidgetWhileCrouchedUnderACeiling()
        {
            ShortenFidgets();
            yield return DuckOnFloor();
            SpawnCeiling(Player.PlayerCollider.bounds.min.y + 0.75f);
            Input.LeftStick = Vector2.zero;
            yield return WaitFixedSteps(3);
            Assert.IsTrue(Player.IsDucking);
            yield return NeverFidgets();
        }

        [UnityTest]
        public IEnumerator NoFidgetAtALedge()
        {
            ShortenFidgets();
            SpawnLedge(1);
            yield return StandFacing(1);
            yield return Expect("Ledge", "ucurum-kenari");
            yield return NeverFidgets();
        }

        [UnityTest]
        public IEnumerator FidgetsWhileAPlatformCarries()
        {
            ShortenFidgets();
            SpawnFloor(Player.PlayerRigidbody.position.y - 1f).AddComponent<DriftingPlatform>().Velocity = new Vector2(2f, 0f);
            yield return WaitForGround();
            float start = Player.PlayerRigidbody.position.x;
            yield return Fidget(IdleFidget.LookAround);
            yield return WaitFixedSteps(20);
            Assert.AreEqual(IdleFidget.LookAround, Controller.CurrentFidget, Seen);
            Assert.Greater(Player.PlayerRigidbody.position.x - start, 0.5f, "platform taşımadı");
        }

        [DefaultExecutionOrder(-100)]
        private sealed class DriftingPlatform : MonoBehaviour, New_Scripts.Platform.IMovingSurface
        {
            public Vector2 Velocity;
            private Rigidbody2D _body;
            public Vector2 DeltaPosition { get; private set; }
            public Vector2 SurfaceVelocity => Velocity;
            public float Boost;
            public float JumpBoostMultiplier => Boost;

            private void Awake()
            {
                _body = gameObject.AddComponent<Rigidbody2D>();
                _body.bodyType = RigidbodyType2D.Kinematic;
            }

            private void FixedUpdate()
            {
                DeltaPosition = Velocity * Time.fixedDeltaTime;
                _body.MovePosition(_body.position + DeltaPosition);
            }
        }

        // Ağ mesajında zıplama alanı yok: hayalet onu pozdan bulur.
        [UnityTest]
        public IEnumerator GhostPlaysJumpFromPosesAlone()
        {
            var ghost = GhostView.CreateFrom(Body, Animator, jumpSpeed: Player.Stats.JumpSpeed,
                gravity: Player.Stats.CoreGravity);
            Track(ghost.gameObject);
            ghost.SetVisible(true);
            var animator = ghost.GetComponentInChildren<Animator>();
            var pose = new GhostPose { Position = Origin, FacingRight = true, IsGrounded = true, BodyScale = Vector2.one };
            for (int i = 0; i < 5; i++)
            {
                ghost.Apply(pose);
                yield return null;
            }
            Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"));
            pose.IsGrounded = false;
            pose.VerticalVelocity = Player.Stats.JumpSpeed;
            for (int i = 0; i < 3; i++)
            {
                pose.Position += new Vector2(0f, 0.2f);
                ghost.Apply(pose);
                yield return null;
            }
            Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Hop"));
        }

        // ---- Yerinde zıplama (BA8) ----

        /// <summary>Zıplamadan inişe kadar her kare sonunda durum, sprite karesi ve yerçekimine karşı hız.</summary>
        private IEnumerator RecordJump(bool hold, List<(string state, int frame, float up)> samples)
        {
            Time.captureDeltaTime = 1f / 60f;
            try
            {
                // Test tabanı kısa zıplamayı kapatır; oyundaki asset'te açık (TearDown geri yükler).
                Player.Stats.ShortHopEnabled = true;
                Input.IsJumpHeld = hold;
                Input.IsJumpPressed = true;
                for (int i = 0; i < 90; i++)
                {
                    yield return new WaitForEndOfFrame();
                    samples.Add((Name(), Frame, Player.Velocity.y * Player.GravitySign));
                    yield return null;
                    Input.IsJumpPressed = false;
                    if (i > 5 && Player.IsInNormalGround) Input.IsJumpHeld = false;
                }
            }
            finally
            {
                Time.captureDeltaTime = 0f;
                Input.IsJumpHeld = false;
            }
        }

        private static string Text(List<(string state, int frame, float up)> samples) =>
            string.Join(" ", samples.Select(s => $"{s.state}:{s.frame}@{s.up:0.#}"));

        private void AssertHopFollowsTheJump(List<(string state, int frame, float up)> samples)
        {
            var hop = samples.Where(s => s.state == "Hop").ToList();
            // İlk örnek tuş henüz işlenmeden alınır.
            Assert.AreEqual("Hop", samples[1].state, "girdi gecikmiş: " + Text(samples));
            Assert.IsTrue(hop.All(s => s.frame >= 2 && s.frame <= 7), "hazırlık ya da iniş karesi havada: " + Text(samples));
            for (int i = 1; i < hop.Count; i++)
                Assert.GreaterOrEqual(hop[i].frame, hop[i - 1].frame, "kare geri gitti: " + Text(samples));
            Assert.IsTrue(hop.Where(s => s.frame <= 4).All(s => s.up > 0f), "yükselme karesi düşerken: " + Text(samples));
            Assert.IsTrue(hop.Where(s => s.frame >= 6).All(s => s.up < 0f), "düşme karesi yükselirken: " + Text(samples));
            Assert.IsTrue(hop.Any(s => s.frame <= 3) && hop.Any(s => s.frame >= 6), Text(samples));
            Assert.IsFalse(samples.Any(s => s.state == "Jump" || s.state == "Fall" || s.state == "Rise"), Text(samples));
            Assert.AreEqual(1, Entries(samples.Select(s => (s.state, s.frame)).ToList(), "Land"), Text(samples));
            Assert.AreEqual("Idle", samples[samples.Count - 1].state, Text(samples));
        }

        [UnityTest]
        public IEnumerator HopFramesFollowTheShortAndLongJump([Values] bool hold)
        {
            yield return LandOnFloor();
            yield return Expect("Idle", "durma");
            var samples = new List<(string state, int frame, float up)>();
            yield return RecordJump(hold, samples);
            AssertHopFollowsTheJump(samples);
        }

        [UnityTest]
        public IEnumerator HopWorksUpsideDown([Values] bool hold)
        {
            yield return LandOnCeiling();
            var samples = new List<(string state, int frame, float up)>();
            yield return RecordJump(hold, samples);
            AssertHopFollowsTheJump(samples);
        }

        [UnityTest]
        public IEnumerator JumpPushingIntoAWallIsNormal()
        {
            yield return LandOnFloor();
            SpawnSideWall(1);
            Input.LeftStick = Vector2.right;
            yield return Expect("Push", "duvari-itme");
            yield return PressJump();
            yield return null;
            Assert.IsTrue(Info.IsName("Jump"), Seen);
        }

        private IEnumerator StartHop()
        {
            yield return LandOnFloor();
            yield return Expect("Idle", "durma");
            Input.IsJumpHeld = true;
            yield return PressJump();
            yield return Expect("Hop", "yerinde-ziplama");
        }

        [UnityTest]
        public IEnumerator SteeringInTheAirLeavesTheHopForGood([Values(1, -1)] int side)
        {
            yield return StartHop();
            Input.LeftStick = new Vector2(side, 0f);
            yield return Expect("Rise", "ziplama");
            Assert.AreEqual(side < 0, Body.flipX, Seen);
            Input.LeftStick = Vector2.zero;
            var samples = new List<(string state, int frame)>();
            yield return Record(0.25f, samples);
            Assert.IsFalse(samples.Any(s => s.state == "Hop" || s.state == "Jump"), Text(samples));
            yield return Expect("Fall", "dusme");
        }

        [UnityTest]
        public IEnumerator DashCutsTheHopAtOnce()
        {
            yield return StartHop();
            Input.LeftStick = Vector2.up;
            yield return PressDash();
            yield return Expect("Dash", "dash");
            var samples = new List<(string state, int frame)>();
            yield return Record(0.6f, samples);
            Assert.IsFalse(samples.Any(s => s.state == "Hop"), Text(samples));
        }

        [UnityTest]
        public IEnumerator GrappleCutsTheHop()
        {
            yield return StartHop();
            StartSwingFrom(Player.PlayerRigidbody.position + new Vector2(0f, 3f));
            yield return Expect("Swing", "sallanma-");
        }

        [UnityTest]
        public IEnumerator LaunchPadCutsTheHop()
        {
            yield return StartHop();
            EnterAir(new Vector2(0f, 30f), AirEntry.LaunchPad());
            yield return null;
            yield return null;
            Assert.IsTrue(Info.IsName("Rise"), Seen);
        }

        [UnityTest]
        public IEnumerator CeilingBonkDuringAHopShowsTheFallFrames()
        {
            yield return LandOnFloor();
            yield return Expect("Idle", "durma");
            SpawnCeiling(Player.PlayerCollider.bounds.max.y + 0.8f);
            var samples = new List<(string state, int frame, float up)>();
            yield return RecordJump(true, samples);
            Assert.IsTrue(samples.All(s => s.state != "Hop" || s.up > 0f || s.frame >= 5), Text(samples));
            Assert.AreEqual("Idle", samples[samples.Count - 1].state, Text(samples));
        }

        [UnityTest]
        public IEnumerator GravityTurningMidHopEndsIt()
        {
            yield return StartHop();
            FlipGravityZone();
            yield return Expect("GravityFlip", "yercekimi-donusu");
            var samples = new List<(string state, int frame)>();
            yield return Record(0.6f, samples);
            Assert.IsFalse(samples.Any(s => s.state == "Hop"), Text(samples));
        }

        // Zemine göre duran oyuncu platformun zıplama hızını alsa da yerinde zıplamıştır.
        [UnityTest]
        public IEnumerator HopOnAMovingPlatform([Values(0f, 1f)] float boost, [Values(1, -1)] int drift)
        {
            var platform = SpawnFloor(Player.PlayerRigidbody.position.y - 1f).AddComponent<DriftingPlatform>();
            platform.Velocity = new Vector2(4f * drift, 0f);
            platform.Boost = boost;
            yield return WaitForGround();
            yield return Expect("Idle", "durma");
            yield return PressJump();
            yield return Expect("Hop", "yerinde-ziplama");
            // Platformun hızı eklendiyse havada sürtünmeyle sönmeye başlamıştır, yine de 0 değildir.
            Assert.AreEqual(boost > 0f, Mathf.Abs(Player.Velocity.x) > JumpClipMath.StillSpeed, Seen);
            yield return WaitFixedSteps(8);
            Assert.IsTrue(Info.IsName("Hop"), Seen);
        }

        [UnityTest]
        public IEnumerator GhostRunningJumpStaysNormal()
        {
            var ghost = GhostView.CreateFrom(Body, Animator, jumpSpeed: Player.Stats.JumpSpeed,
                gravity: Player.Stats.CoreGravity);
            Track(ghost.gameObject);
            ghost.SetVisible(true);
            var animator = ghost.GetComponentInChildren<Animator>();
            var pose = new GhostPose { Position = Origin, FacingRight = true, IsGrounded = true, BodyScale = Vector2.one, Speed = 10f };
            for (int i = 0; i < 5; i++)
            {
                pose.Position += new Vector2(0.2f, 0f);
                ghost.Apply(pose);
                yield return null;
            }
            pose.IsGrounded = false;
            pose.VerticalVelocity = Player.Stats.JumpSpeed;
            for (int i = 0; i < 3; i++)
            {
                pose.Position += new Vector2(0.2f, 0.2f);
                ghost.Apply(pose);
                yield return null;
            }
            Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Jump"));
        }
    }
}
