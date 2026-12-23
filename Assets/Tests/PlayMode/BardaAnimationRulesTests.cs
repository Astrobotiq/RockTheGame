using System.Collections;
using System.Collections.Generic;
using System.Linq;
using New_Scripts.Gravity;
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
            foreach (var n in new[] { "Idle", "Run", "Jump", "Rise", "Fall", "Land", "Dash", "DashExit", "Swing", "GravityFlip", "Climb", "WallTired", "WallSlide", "SlingGather", "SlingFlight", "SlingRelease" })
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
            yield return Expect("Jump", "ziplama");
            Assert.AreEqual(0, Frame, "zıplama ilk kareden başlamalı");
            yield return Expect("Fall", "dusme");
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

        [UnityTest]
        public IEnumerator BufferedJumpRestartsTheClip()
        {
            yield return LandOnFloor();
            yield return PressJump();
            yield return Expect("Jump", "ziplama");
            int jumps = 0;
            System.Action<JumpKind> count = _ => jumps++;
            Player.Jumped += count;
            try
            {
                // Düşerken zemine çok yakınken bas: tampon zıplaması iner inmez olur.
                float deadline = Time.unscaledTime + Timeout;
                float startY = Player.PlayerRigidbody.position.y;
                bool rose = false;
                while (jumps == 0 && Time.unscaledTime < deadline)
                {
                    rose |= Player.PlayerRigidbody.position.y > startY + 1f;
                    float height = Player.PlayerRigidbody.position.y - startY;
                    if (rose && Player.Velocity.y < 0f && height < -Player.Velocity.y * 0.06f) yield return PressJump();
                    else yield return null;
                }
                Assert.AreEqual(1, jumps, "tampon zıplaması olmadı");
                yield return null;
                Assert.IsTrue(Info.IsName("Jump"), Seen);
                Assert.Less(Info.normalizedTime, 0.3f, "klip baştan başlamalı");
                Assert.LessOrEqual(Frame, 1, Seen);
            }
            finally { Player.Jumped -= count; }
        }

        [UnityTest]
        public IEnumerator CoyoteJumpPlaysJump()
        {
            var floor = SpawnFloor(Player.PlayerRigidbody.position.y - 1f);
            yield return WaitForGround();
            Object.Destroy(floor);
            yield return WaitForAir();
            yield return PressJump();
            yield return Expect("Jump", "ziplama");
            yield return WaitFixedSteps(3);
            Assert.IsTrue(Info.IsName("Jump"), Seen);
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

        [UnityTest]
        public IEnumerator ArmShouldersFollowTheSlingLean_AndReturnExactly()
        {
            yield return null;
            var rest = Arms.ToDictionary(a => a, ShoulderOffset);
            StartSling(Vector2.up);
            yield return WaitFixedSteps(10);
            yield return new WaitForEndOfFrame();
            var lean = Player.GetComponentInChildren<PlayerAnimationController>().ShoulderLean;
            foreach (var arm in Arms)
            {
                Vector2 expected = lean.Apply(rest[arm]);
                Assert.Greater(Vector2.Distance(expected, rest[arm]), 0.1f, "eğimde omuz kaymalı");
                Assert.Less(Vector2.Distance(expected, ShoulderOffset(arm)), 0.02f, arm.name);
            }
            // Oynanış omuz noktası (ArmController) yerinde.
            Assert.Less(Vector2.Distance(Player.LeftArm.transform.position - Player.transform.position, rest[Arms.First(a => a.Side == New_Scripts.Player.ActiveArm.Left)]), 0.02f);

            yield return ResetPlayerAt(Origin);
            yield return new WaitForEndOfFrame();
            foreach (var arm in Arms) Assert.Less(Vector2.Distance(rest[arm], ShoulderOffset(arm)), 0.02f, arm.name);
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
            Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Jump"));
        }
    }
}
