using System.Collections;
using System.Collections.Generic;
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
            foreach (var n in new[] { "Idle", "Run", "Jump", "Rise", "Fall", "Land", "Dash", "DashExit", "Swing", "GravityFlip" })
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
