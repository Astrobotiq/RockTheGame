using New_Scripts.Player;
using System.Collections;
using System.Collections.Generic;
using New_Scripts.Player.States;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>docs/bozulmamali-davranislar.md D1–D7.</summary>
    public class DashRulesTests : PlayerRuleTestBase
    {
        [UnityTest]
        public IEnumerator D1_Dash_SpendsTheOnlyCharge_SecondPressDoesNothing()
        {
            yield return PressDash();
            Assert.IsInstanceOf<DashState>(Player.CurrentState);
            Assert.IsFalse(Player.HasDashCharge);

            yield return WaitForAir();
            yield return PressDash();

            AssertInAir();
        }

        [UnityTest]
        public IEnumerator D2_Landing_RefillsDash()
        {
            Player.UseDash();

            yield return LandOnFloor();
            // D2 v2: dash'ten sonraki DashRefillCooldown içinde değmek yenilemez; yerde durulursa bekleme bitince yenilenir.
            yield return WaitFixedSteps(Mathf.CeilToInt(Player.Stats.DashRefillCooldown / Time.fixedDeltaTime) + 1);

            Assert.IsTrue(Player.HasDashCharge);
        }

        [UnityTest]
        public IEnumerator D2_GrabbingWithOneHook_RefillsDash()
        {
            Player.UseDash();

            yield return GrabWithRight(Origin + new Vector2(0f, 4f));

            Assert.IsTrue(Player.HasDashCharge);
        }

        [UnityTest]
        public IEnumerator D2_GrabbingSecondHook_RefillsDash()
        {
            yield return GrabWithRight(Origin + new Vector2(3f, 4f));
            Player.UseDash();

            var left = Origin + new Vector2(-3f, 4f);
            SpawnNode(left);
            Input.LeftStick = (left - Player.PlayerRigidbody.position).normalized;
            Input.IsLeftTriggerHeld = true;
            yield return WaitForState<DualSwingingState>();

            Assert.IsTrue(Player.HasDashCharge, "çift kancaya tutunmak dash hakkını yeniler");
        }

        [UnityTest]
        public IEnumerator D2_LaunchPad_RefillsDash()
        {
            Player.UseDash();

            yield return TouchLaunchPad();

            Assert.IsTrue(Player.HasDashCharge);
        }

        [UnityTest]
        public IEnumerator D2_Respawn_RefillsDash()
        {
            Player.UseDash();

            yield return ResetPlayerAt(Origin);

            Assert.IsTrue(Player.HasDashCharge);
        }

        [UnityTest]
        public IEnumerator D4_DashDistance_DoesNotDependOnFrameRate()
        {
            int oldRate = Application.targetFrameRate;
            int oldVSync = QualitySettings.vSyncCount;
            QualitySettings.vSyncCount = 0;
            var distances = new List<float>();

            try
            {
                foreach (int rate in new[] { 30, 60, 144 })
                {
                    Application.targetFrameRate = rate;
                    yield return ResetPlayerAt(Origin);
                    yield return null;

                    Input.LeftStick = Vector2.right;
                    yield return PressDash();
                    Assert.IsInstanceOf<DashState>(Player.CurrentState);
                    float startX = Player.PlayerRigidbody.position.x;

                    // Fizik adimi adimi bekle: kare sinirinda Airborne'da fazladan adim sayilmasin.
                    float deadline = Time.unscaledTime + Timeout;
                    while (Player.CurrentState is DashState && Time.unscaledTime < deadline)
                        yield return new WaitForFixedUpdate();

                    distances.Add(Player.PlayerRigidbody.position.x - startX);
                    Input.LeftStick = Vector2.zero;
                    yield return WaitForHitStopEnd();
                }
            }
            finally
            {
                Application.targetFrameRate = oldRate;
                QualitySettings.vSyncCount = oldVSync;
            }

            float step = Player.Stats.DashSpeed * Time.fixedDeltaTime;
            Assert.AreEqual(Player.Stats.DashDistance, distances[0], step, "mesafe DashDistance'a bir adim icinde olmali");
            Assert.AreEqual(distances[0], distances[1], 1e-3f, "30 ve 60 fps farkli mesafe");
            Assert.AreEqual(distances[0], distances[2], 1e-3f, "30 ve 144 fps farkli mesafe");
        }

        [UnityTest]
        public IEnumerator D2_WallJump_DoesNotRefillDash()
        {
            yield return SlideOnRightWall();
            Player.UseDash();

            yield return PressJump();

            AssertInAir();
            Assert.IsFalse(Player.HasDashCharge);
        }

        // ---- v2 (CM15) ----

        [UnityTest]
        public IEnumerator D3_Respawn_StartsWithDashCharge()
        {
            Player.UseDash();
            Assert.IsFalse(Player.HasDashCharge);

            yield return ResetPlayerAt(Origin);

            Assert.IsTrue(Player.HasDashCharge, "respawn (ve oyun başı) dash hakkı dolu");
        }

        /// <summary>Dash'i aynı karede başlatır (Update beklemeden), hit-stop bitince ilk dash adımına kadar bekler.</summary>
        private IEnumerator DashAndWaitFirstStep(Vector2 stick, Vector2? stickDuringHitStop = null)
        {
            Input.LeftStick = stick;
            Input.IsDashPressed = true;
            ApplyInputNow();
            Input.IsDashPressed = false;
            Assert.IsInstanceOf<DashState>(Player.CurrentState, "Dash baslamadi");
            if (stickDuringHitStop.HasValue) Input.LeftStick = stickDuringHitStop.Value;

            yield return WaitForHitStopEnd();
            yield return WaitFixedSteps(1);
            Assert.IsInstanceOf<DashState>(Player.CurrentState, "dash hala surmeli");
        }

        [UnityTest]
        public IEnumerator D5_SlightlyTiltedStick_DashesExactlyOnTheAxis()
        {
            yield return DashAndWaitFirstStep(new Vector2(1f, 0.25f)); // ~14°: yapışma açısı içinde

            Assert.AreEqual(0f, Player.Velocity.y, 1e-3f, $"çapraz olmamalı, hız {Player.Velocity}");
            Assert.AreEqual(Player.Stats.DashSpeed, Player.Velocity.x, 0.01f);
        }

        [UnityTest]
        public IEnumerator D5_NeutralStick_DashesFacingDirection()
        {
            float facing = Player.FacingDirection.x;
            yield return DashAndWaitFirstStep(Vector2.zero);

            Assert.AreEqual(0f, Player.Velocity.y, 1e-3f);
            Assert.AreEqual(facing * Player.Stats.DashSpeed, Player.Velocity.x, 0.01f, "bakılan yön");
        }

        [UnityTest]
        public IEnumerator D6_StickTurnedDuringHitStop_DashGoesThere()
        {
            Assert.Greater(Player.Stats.HitStopDuration, 0f, "bu test hit-stop ister");
            yield return DashAndWaitFirstStep(Vector2.right, stickDuringHitStop: Vector2.up);

            Assert.AreEqual(0f, Player.Velocity.x, 1e-3f, $"basış anındaki yön değil, hız {Player.Velocity}");
            Assert.AreEqual(Player.Stats.DashSpeed, Player.Velocity.y, 0.01f);
        }

        [UnityTest]
        public IEnumerator D7_DashPressedWithoutCharge_FiresWhenChargeArrivesWithinBuffer()
        {
            yield return WaitForAir();
            Player.UseDash();

            yield return PressDash();
            AssertInAir("hak yokken dash atılmamalı");

            Player.ResetDash();
            yield return null;
            yield return null;

            Assert.IsInstanceOf<DashState>(Player.CurrentState, "buffer'daki dash hak gelince atılmalı");
        }

        [UnityTest]
        public IEnumerator D7_BufferExpires_LateChargeDoesNotDash()
        {
            yield return WaitForAir();
            Player.UseDash();

            yield return PressDash();
            yield return new WaitForSeconds(Player.Stats.DashBufferTime + 0.1f);
            Player.ResetDash();
            yield return null;
            yield return null;

            AssertInAir("buffer bitmişti");
        }

        // KH3: bir dash = bir ekran sarsıntısı, yön donma sırasında çevrilen stick'ten.
        [UnityTest]
        public IEnumerator KH3_Dash_ShakesOnce_InDirectionReadAfterFreeze()
        {
            var shakes = new System.Collections.Generic.List<Vector3>();
            System.Action<Vector3> listen = shakes.Add;
            PlayerController.OnHighImpact += listen;
            try
            {
                Input.LeftStick = Vector2.right;
                Input.IsDashPressed = true;
                ApplyInputNow();
                Input.IsDashPressed = false;
                Input.LeftStick = Vector2.up; // donma sırasında yön çevrildi
                yield return WaitForHitStopEnd();
                yield return WaitWhileState<New_Scripts.Player.States.DashState>();

                Assert.AreEqual(1, shakes.Count, "bir dash bir sarsıntı");
                Assert.AreEqual(0f, shakes[0].x, 0.001f);
                Assert.Greater(shakes[0].y, 0f);
            }
            finally
            {
                PlayerController.OnHighImpact -= listen;
            }
        }

        private float BodyFlashAmount()
        {
            var block = new MaterialPropertyBlock();
            Player.SpriteRenderer.GetPropertyBlock(block);
            return block.GetFloat("_FlashAmount");
        }

        // KH4: dash hakkı geri gelince gövde kısaca parlar (yere inişte stamina dolumu parlamayı söndürmez).
        [UnityTest]
        public IEnumerator KH4_DashRefillOnLanding_FlashesBody()
        {
            yield return PressDash();
            yield return WaitForHitStopEnd();
            yield return WaitWhileState<New_Scripts.Player.States.DashState>();
            Assert.IsFalse(Player.HasDashCharge);
            Assert.AreEqual(0f, BodyFlashAmount(), "hak yokken parlama yok");

            SpawnFloor(Player.PlayerRigidbody.position.y - 1f);
            float deadline = Time.unscaledTime + Timeout;
            while (!Player.HasDashCharge && Time.unscaledTime < deadline)
                yield return null;

            Assert.IsTrue(Player.HasDashCharge);
            Assert.Greater(BodyFlashAmount(), 0f, "hak dönünce parlamalı");

            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(0f, BodyFlashAmount(), "parlama kısa sürer");
        }

        // KH4: hak zaten varken yenileme parlatmaz.
        [UnityTest]
        public IEnumerator KH4_RefillWithChargeLeft_DoesNotFlash()
        {
            yield return LandOnFloor();
            yield return new WaitForSeconds(0.3f);
            Player.RefillOnLand();
            Assert.AreEqual(0f, BodyFlashAmount());
        }
    }
}
