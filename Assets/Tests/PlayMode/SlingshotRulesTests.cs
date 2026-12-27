using System.Collections;
using New_Scripts.Collectible;
using New_Scripts.Player.States;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>docs/bozulmamali-davranislar.md L1-L7 (L6, L7 kanca v3).</summary>
    public class SlingshotRulesTests : PlayerRuleTestBase
    {
        private static readonly Vector2 NodePosition = Origin + new Vector2(0f, 4f);

        private IEnumerator AimSecondHookAtSameNode()
        {
            Input.RightStick = (NodePosition - Player.PlayerRigidbody.position).normalized;
            Input.IsRightTriggerHeld = true;
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator L1_Charge_IsSpentWhenPullStarts_AndNotReturnedOnCancel()
        {
            yield return GrabWithLeft(NodePosition);
            yield return AimSecondHookAtSameNode();
            Assert.IsInstanceOf<SlingshotState>(Player.CurrentState);
            Assert.IsFalse(Player.CanSlingshot);

            Input.IsLeftTriggerHeld = false;
            Input.IsRightTriggerHeld = false;
            yield return WaitForAir();

            Assert.IsFalse(Player.CanSlingshot);
        }

        /// <summary>Kamera sinyali: gerilmede dolu, vazgeçince boş (kamera-yenileme-plani.md KM4).</summary>
        [UnityTest]
        public IEnumerator CameraTarget_SetWhilePulling_ClearedOnCancel()
        {
            yield return GrabWithLeft(NodePosition);
            yield return AimSecondHookAtSameNode();
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(Player.SlingCameraTarget.HasValue);
            Assert.IsTrue(Player.SlingCameraDirection.HasValue);

            Input.IsLeftTriggerHeld = false;
            Input.IsRightTriggerHeld = false;
            yield return WaitForAir();

            Assert.IsFalse(Player.SlingCameraTarget.HasValue);
            Assert.IsFalse(Player.SlingCameraDirection.HasValue);
        }

        /// <summary>Kamera sinyali fırlatışta dolu kalır ve sapandan sonra boşalır.</summary>
        [UnityTest]
        public IEnumerator CameraTarget_HeldDuringLaunch_ClearedAfter()
        {
            yield return GrabWithLeft(NodePosition);
            yield return AimSecondHookAtSameNode();
            while (Player.CurrentState is SlingshotState { IsLaunching: false })
                yield return null;
            Assert.IsTrue(Player.SlingCameraTarget.HasValue);

            yield return WaitForAir();

            Assert.IsFalse(Player.SlingCameraTarget.HasValue);
        }

        [UnityTest]
        public IEnumerator L2_Landing_RefillsSlingshot()
        {
            Player.UseSlingshot();

            yield return LandOnFloor();

            Assert.IsTrue(Player.CanSlingshot);
        }

        [UnityTest]
        public IEnumerator L2_RefillCollectible_RefillsSlingshot()
        {
            Player.UseSlingshot();
            var effectHolder = SpawnNode(Origin + new Vector2(50f, 50f));
            var effect = effectHolder.AddComponent<SlingshotRefillEffect>();

            effect.Apply(Player);
            yield return null;

            Assert.IsTrue(Player.CanSlingshot);
        }

        [UnityTest]
        public IEnumerator L2_LaunchPad_RefillsSlingshot()
        {
            Player.UseSlingshot();

            yield return TouchLaunchPad();

            Assert.IsTrue(Player.CanSlingshot);
        }

        [UnityTest]
        public IEnumerator L2_Respawn_RefillsSlingshot()
        {
            Player.UseSlingshot();

            yield return ResetPlayerAt(Origin);

            Assert.IsTrue(Player.CanSlingshot);
        }

        [UnityTest]
        public IEnumerator L3_GrabbingAHook_DoesNotRefillSlingshot()
        {
            Player.UseSlingshot();

            yield return GrabWithRight(Origin + new Vector2(3f, 4f));
            Assert.IsFalse(Player.CanSlingshot, "tek kanca");

            var left = Origin + new Vector2(-3f, 4f);
            SpawnNode(left);
            Input.LeftStick = (left - Player.PlayerRigidbody.position).normalized;
            Input.IsLeftTriggerHeld = true;
            yield return WaitForState<DualSwingingState>();

            Assert.IsFalse(Player.CanSlingshot, "cift kanca");
        }

        /// <summary>Slingshot'i firlatir, cikistan sonra en yuksek noktanin cikis konumuna gore yuksekligini dondurur.</summary>
        private IEnumerator LaunchAndMeasureRise(bool jumpHeld, System.Action<float> rise)
        {
            yield return ResetPlayerAt(Origin);
            Input.IsJumpHeld = jumpHeld;
            yield return GrabWithLeft(NodePosition);
            yield return AimSecondHookAtSameNode();
            Assert.IsInstanceOf<SlingshotState>(Player.CurrentState);

            float deadline = Time.unscaledTime + Timeout;
            while (Player.CurrentState is SlingshotState && Time.unscaledTime < deadline)
                yield return new WaitForFixedUpdate();
            AssertInAir("slingshot firlatisi bitmedi");

            // Kilit bitince tutulan tetikler yeniden kancaya tutunmasin.
            Input.IsLeftTriggerHeld = Input.IsRightTriggerHeld = false;
            Input.LeftStick = Input.RightStick = Vector2.zero;

            float startY = Player.PlayerRigidbody.position.y;
            float maxY = startY;
            for (int i = 0; i < 100; i++)
            {
                yield return new WaitForFixedUpdate();
                maxY = Mathf.Max(maxY, Player.PlayerRigidbody.position.y);
            }
            rise(maxY - startY);
            Input.IsJumpHeld = false;
            yield return WaitForHitStopEnd();
        }

        [UnityTest]
        public IEnumerator L5_LaunchHeight_DoesNotDependOnJumpButton()
        {
            float released = 0f, held = 0f;

            yield return LaunchAndMeasureRise(false, r => released = r);
            yield return LaunchAndMeasureRise(true, r => held = r);

            Assert.Greater(released, 0.1f, "slingshot yukari firlatmali");
            Assert.AreEqual(released, held, 0.05f, "ziplama tusunu basili tutmak yuksekligi degistirmemeli");
        }

        [UnityTest]
        public IEnumerator L4_WithoutCharge_TwoHooksOnSameNode_BecomesDualSwing()
        {
            Player.UseSlingshot();

            yield return GrabWithLeft(NodePosition);
            yield return AimSecondHookAtSameNode();

            Assert.IsInstanceOf<DualSwingingState>(Player.CurrentState);
        }

        // ---- L5–L7 (kanca v3): sapan = büyük dash ----

        /// <summary>İki kolla node'a tutunur, gerilmede sol stick'i verir; fırlatışın başı ve sonu arasındaki yolu ölçer.</summary>
        private IEnumerator SlingAndMeasure(Vector2 stick, System.Action<Vector2, Vector2, bool> result, bool pressJumpDuringLaunch = false)
        {
            yield return GrabWithLeft(NodePosition);
            Input.LeftStick = stick;
            yield return AimSecondHookAtSameNode();
            Assert.IsInstanceOf<SlingshotState>(Player.CurrentState);

            Vector2 start = Vector2.zero, direction = Vector2.zero;
            bool started = false, stillLaunchingAfterJump = true;
            float deadline = Time.unscaledTime + Timeout;
            while (Player.CurrentState is SlingshotState sling && Time.unscaledTime < deadline)
            {
                if (sling.IsLaunching && !started)
                {
                    yield return WaitForHitStopEnd();
                    start = Player.PlayerRigidbody.position;
                    direction = sling.LaunchDirection;
                    started = true;
                    if (pressJumpDuringLaunch)
                    {
                        yield return PressJump();
                        stillLaunchingAfterJump = Player.CurrentState is SlingshotState;
                    }
                }
                yield return new WaitForFixedUpdate();
            }
            Assert.IsTrue(started, "fırlatış başlamadı");
            result(Player.PlayerRigidbody.position - start, direction, stillLaunchingAfterJump);
        }

        // L6 (2026-12-11): yön oyuncudan node'un merkezine; stick (sol kolun nişanı) yönü değiştirmez. Sapan, girişteki
        // konum ne olursa olsun node'un merkezinden geçen düz bir çizgide gider. L7: aynı yol, yerçekimsiz.
        [UnityTest]
        public IEnumerator L6_LaunchesThroughNodeCenter_StickIgnored_L7_FixedDistance([Values(0, 1, 2)] int entry)
        {
            Vector2 offset = entry == 0 ? Vector2.zero : entry == 1 ? new Vector2(-3f, 0.5f) : new Vector2(2.5f, 1f);
            Teleport(Origin + offset);
            Vector2 moved = Vector2.zero, direction = Vector2.zero, start = Vector2.zero;
            // Stick node'a tam bakmıyor (nişan konisi geniş): sapan yine node'un merkezine gitmeli.
            yield return SlingAndMeasure(new Vector2(1f, 0.25f), (m, d, _) => { moved = m; direction = d; });
            start = Player.PlayerRigidbody.position - moved;

            Vector2 toNode = NodePosition - start;
            float miss = Mathf.Abs(toNode.x * direction.y - toNode.y * direction.x);
            Assert.Less(miss, 0.15f, $"çizgi node'un merkezinden geçmeli: başlangıç {start}, yön {direction}, sapma {miss:F3}");
            Assert.Greater(Vector2.Dot(toNode, direction), 0f, "node'a doğru");
            float distance = New_Scripts.Player.SlingMath.Distance(Player.Stats.SlingDashSpeed, Player.Stats.SlingDashDuration);
            Assert.AreEqual(distance, Vector2.Dot(moved, direction), distance * 0.05f, $"sabit mesafe: yol {moved}");
            Assert.AreEqual(0f, Vector3.Cross(moved, direction).z, 0.3f, "yerçekimsiz düz çizgi");
        }

        [UnityTest]
        public IEnumerator L7_HittingWall_EndsLaunch()
        {
            // Fırlatış node'un merkezinden geçip devam eder (L6); node'un 3 birim ötesinde bir tavan yolu keser.
            float ceiling = NodePosition.y + 3f;
            SpawnCeiling(ceiling);
            yield return GrabWithLeft(NodePosition);
            yield return AimSecondHookAtSameNode();
            yield return WaitWhileState<SlingshotState>();

            AssertInAir();
            Assert.Less(Player.PlayerRigidbody.position.y, ceiling, "tavanın içinden geçmemeli");
            Assert.Less(Player.PlayerRigidbody.position.y, Origin.y + 16f, "fırlatış tavanda bitmeli, tam yolu almamalı");
        }

        [UnityTest]
        public IEnumerator L5_JumpDuringLaunch_DoesNothing()
        {
            Vector2 moved = Vector2.zero, direction = Vector2.zero;
            bool still = false;
            yield return SlingAndMeasure(Vector2.right, (m, d, s) => { moved = m; direction = d; still = s; }, pressJumpDuringLaunch: true);

            Assert.IsTrue(still, "zıplama fırlatışı kesmemeli");
            float distance = New_Scripts.Player.SlingMath.Distance(Player.Stats.SlingDashSpeed, Player.Stats.SlingDashDuration);
            Assert.AreEqual(distance, Vector2.Dot(moved, direction), 0.6f, "zıplama mesafeyi değiştirmemeli");
        }
    }
}
