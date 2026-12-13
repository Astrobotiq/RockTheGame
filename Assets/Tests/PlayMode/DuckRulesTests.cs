using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>docs/bozulmamali-davranislar.md "Çömelme" (KH6; Celeste Player.cs Ducking).</summary>
    public class DuckRulesTests : PlayerRuleTestBase
    {
        private BoxCollider2D Box => (BoxCollider2D)Player.PlayerCollider;

        private IEnumerator DuckOnFloor()
        {
            yield return LandOnFloor();
            yield return WaitFixedSteps(3);
            Input.LeftStick = Vector2.down;
            yield return WaitFixedSteps(3);
        }

        /// <summary>Tavanın alt yüzü ayaktan bu kadar yukarıda: çömelik (0.55) sığar, ayakta (1) sığmaz.</summary>
        private GameObject SpawnLowCeiling() => SpawnCeiling(Player.PlayerCollider.bounds.min.y + 0.75f);

        [UnityTest]
        public IEnumerator DK1_HoldDownOnGround_ShrinksBox_KeepingFeet()
        {
            yield return LandOnFloor();
            yield return WaitFixedSteps(3);
            float feet = Box.bounds.min.y;

            Input.LeftStick = Vector2.down;
            yield return WaitFixedSteps(3);

            Assert.IsTrue(Player.IsDucking);
            Assert.AreEqual(Player.Stats.DuckHeightRatio, Box.size.y, 0.001f);
            Assert.AreEqual(feet, Box.bounds.min.y, 0.03f);
            AssertOnGround();
        }

        [UnityTest]
        public IEnumerator DK2_ReleaseDown_StandsUp()
        {
            yield return DuckOnFloor();

            Input.LeftStick = Vector2.zero;
            yield return WaitFixedSteps(3);

            Assert.IsFalse(Player.IsDucking);
            Assert.AreEqual(1f, Box.size.y, 0.001f);
            Assert.AreEqual(0f, Box.offset.y, 0.001f);
        }

        [UnityTest]
        public IEnumerator DK3_UnderCeiling_StaysDucked_UntilRoomAbove()
        {
            yield return DuckOnFloor();
            var ceiling = SpawnLowCeiling();

            Input.LeftStick = Vector2.zero;
            yield return WaitFixedSteps(5);
            Assert.IsTrue(Player.IsDucking, "tavan altında kalkılmaz");

            Object.Destroy(ceiling);
            yield return WaitFixedSteps(3);
            Assert.IsFalse(Player.IsDucking);
        }

        [UnityTest]
        public IEnumerator DK4_DuckWhileRunning_SlidesToStop()
        {
            yield return LandOnFloor();
            Input.LeftStick = Vector2.right;
            yield return new WaitForSeconds(0.3f);
            Assert.Greater(Player.Velocity.x, 5f);

            Input.LeftStick = new Vector2(0.7f, -0.7f);
            yield return WaitFixedSteps(20);

            Assert.IsTrue(Player.IsDucking);
            Assert.AreEqual(0f, Player.Velocity.x, 0.01f, "çömelikken yürünmez");
        }

        [UnityTest]
        public IEnumerator DK5_JumpHoldingDown_StaysDucked_StandsWhenFalling()
        {
            yield return DuckOnFloor();

            yield return PressJump();
            yield return WaitForAir();
            Assert.IsTrue(Player.IsDucking, "yükselirken çömelik");

            float deadline = Time.unscaledTime + Timeout;
            while (Player.Velocity.y > 0f && Time.unscaledTime < deadline)
                yield return null;
            yield return WaitFixedSteps(2);
            Assert.IsFalse(Player.IsDucking, "düşerken kendiliğinden kalkar");
        }

        [UnityTest]
        public IEnumerator DK6_LeavingGround_StandsUp()
        {
            yield return LandOnFloor();
            yield return WaitFixedSteps(3);
            Input.LeftStick = Vector2.down;
            yield return WaitFixedSteps(3);

            Teleport(Player.PlayerRigidbody.position + Vector2.up * 5f);
            yield return WaitForAir();
            yield return WaitFixedSteps(2);

            Assert.IsFalse(Player.IsDucking);
        }

        [UnityTest]
        public IEnumerator DK7_Ducked_CannotGrabWall()
        {
            yield return DuckOnFloor();
            SpawnWall(Player.PlayerRigidbody.position.x + WallTouchOffset);

            Input.IsRightBumperHeld = true;
            yield return WaitFixedSteps(5);

            AssertOnGround();
            Assert.IsTrue(Player.IsDucking);
        }

        [UnityTest]
        public IEnumerator DK8_CeilingEdge_SlidesOutAndStands()
        {
            yield return DuckOnFloor();
            Vector2 start = Player.PlayerRigidbody.position;
            // Tavanın sol ucu ayakta kutunun sağ kenarından 0.3 içeride: 0.57 birimlik düzeltme payı yeter.
            float left = start.x + 0.2f;
            SpawnBox("Ledge", new Vector2(left + 2f, Player.PlayerCollider.bounds.min.y + 1.25f), new Vector2(4f, 1f), 0f);

            Input.LeftStick = Vector2.zero;
            yield return new WaitForSeconds(0.3f);

            Assert.IsFalse(Player.IsDucking);
            Assert.Less(Player.PlayerRigidbody.position.x, start.x - 0.1f, "yana kayıp kalkmalı");
        }

        [UnityTest]
        public IEnumerator DK9_InvertedGravity_BoxKeepsTheCeilingSide()
        {
            SpawnCeiling(Player.PlayerRigidbody.position.y + 1f);
            Player.SetGravitySign(-1);
            yield return WaitForGround();
            yield return WaitFixedSteps(3);
            float feet = Box.bounds.max.y;

            Input.LeftStick = Vector2.up;
            yield return WaitFixedSteps(3);

            Assert.IsTrue(Player.IsDucking);
            Assert.AreEqual(feet, Box.bounds.max.y, 0.03f);
        }

        [UnityTest]
        public IEnumerator DK10_DashWhileDucked_StandsUp()
        {
            yield return DuckOnFloor();

            Input.LeftStick = Vector2.right;
            yield return PressDash();
            yield return WaitForHitStopEnd();
            yield return WaitFixedSteps(2);

            Assert.IsFalse(Player.IsDucking);
        }

        [UnityTest]
        public IEnumerator DK11_Respawn_StandsUp()
        {
            yield return DuckOnFloor();

            yield return ResetPlayerAt(Origin);

            Assert.IsFalse(Player.IsDucking);
            Assert.AreEqual(1f, Box.size.y, 0.001f);
        }
    }
}
