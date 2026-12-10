using System.Collections;
using New_Scripts.Player.States;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>docs/bozulmamali-davranislar.md W1-W15. Dayanıklılık bütçesini (W1) PlayerStatsSanityTests ve ClimbMathTests korur.</summary>
    public class WallRulesTests : PlayerRuleTestBase
    {
        [UnityTest]
        public IEnumerator W1_Climbing_ConsumesStamina_AndRunningOutDropsThePlayer()
        {
            yield return ClimbRightWall();
            float before = Player.CurrentWallStamina;
            yield return new WaitForSeconds(0.2f);
            Assert.Less(Player.CurrentWallStamina, before);

            Player.ConsumeWallStamina(Player.CurrentWallStamina);
            yield return WaitForAir();

            Assert.IsFalse(Player.CanWallClimb);
        }

        [UnityTest]
        public IEnumerator W2_Landing_RefillsStamina()
        {
            Player.ConsumeWallStamina(Player.Stats.ClimbMaxStamina);
            Assert.IsFalse(Player.CanWallClimb);

            yield return LandOnFloor();

            Assert.AreEqual(Player.Stats.ClimbMaxStamina, Player.CurrentWallStamina, 0.0001f);
            Assert.IsTrue(Player.CanWallClimb);
        }

        [UnityTest]
        public IEnumerator W2_LaunchPad_RefillsStamina()
        {
            Player.ConsumeWallStamina(Player.Stats.ClimbMaxStamina);

            yield return TouchLaunchPad();

            Assert.AreEqual(Player.Stats.ClimbMaxStamina, Player.CurrentWallStamina, 0.0001f);
            Assert.IsTrue(Player.CanWallClimb);
        }

        [UnityTest]
        public IEnumerator W2_Respawn_RefillsStamina()
        {
            Player.ConsumeWallStamina(Player.Stats.ClimbMaxStamina);

            yield return ResetPlayerAt(Origin);

            Assert.AreEqual(Player.Stats.ClimbMaxStamina, Player.CurrentWallStamina, 0.0001f);
            Assert.IsTrue(Player.CanWallClimb);
        }

        [UnityTest]
        public IEnumerator W2_WallJump_DoesNotRefillStamina()
        {
            Player.ConsumeWallStamina(1f);
            float before = Player.CurrentWallStamina;
            yield return SlideOnRightWall();

            yield return PressJump();

            AssertInAir();
            Assert.AreEqual(before, Player.CurrentWallStamina, 0.0001f);
        }

        [UnityTest]
        public IEnumerator W3_Climbing_CannotUseHook()
        {
            yield return ClimbRightWall();
            var node = Origin + new Vector2(-3f, 3f);
            SpawnNode(node);
            Input.RightStick = (node - Player.PlayerRigidbody.position).normalized;
            Input.IsRightTriggerHeld = true;

            yield return WaitFixedSteps(5);

            Assert.IsInstanceOf<ClimbState>(Player.CurrentState);
            Assert.IsNull(Player.RightAnchor);
        }

        [UnityTest]
        public IEnumerator W3_Sliding_CanUseHook()
        {
            yield return SlideOnRightWall();
            var node = Player.PlayerRigidbody.position + new Vector2(-3f, 3f);
            SpawnNode(node);
            Input.RightStick = (node - Player.PlayerRigidbody.position).normalized;
            Input.IsRightTriggerHeld = true;

            yield return WaitForState<SwingingState>();

            Assert.IsNotNull(Player.RightAnchor);
        }

        [UnityTest]
        public IEnumerator W4_WallJumpChain_NeedsNoSlideTime()
        {
            // W4 v2: kayma süresi bitmiş olsa da duvar zıplaması çalışır (yenilenecek bir hak yok), zıplama süreyi yenilemez.
            yield return SlideOnRightWall();
            Player.ConsumeWallSlideTime(10f);
            Assert.AreEqual(0f, Player.CurrentWallSlideTime, 1e-4f);

            yield return PressJump();

            AssertInAir();
            Assert.Less(Player.Velocity.x, 0f, "duvardan disari atmali");
            Assert.AreEqual(0f, Player.CurrentWallSlideTime, 1e-4f, "duvar ziplamasi kayma suresini yenilemez");
        }

        [UnityTest]
        public IEnumerator W5_JumpWhileClimbing_GoesStraightUp()
        {
            yield return ClimbRightWall();

            yield return PressJump();

            AssertInAir();
            Assert.AreEqual(0f, Player.Velocity.x, 0.0001f);
            Assert.Greater(Player.Velocity.y, 0f);
        }

        [UnityTest]
        public IEnumerator W5_JumpWhileSliding_GoesAwayFromTheWall()
        {
            yield return SlideOnRightWall();

            yield return PressJump();

            AssertInAir();
            Assert.Less(Player.Velocity.x, 0f);
            Assert.Greater(Player.Velocity.y, 0f);
        }

        /// <summary>Sol yuzeyi oyuncunun sag kenarindan gap kadar uzakta bir duvar (temas yok).</summary>
        private void SpawnWallAtGap(float gap)
        {
            SpawnWall(Player.PlayerRigidbody.position.x + 0.5f + gap);
        }

        [UnityTest]
        public IEnumerator W7_JumpNearWallWhileRising_IsWallJump()
        {
            SpawnWallAtGap(Player.Stats.WallJumpCheckDistance * 0.5f);
            EnterAir(new Vector2(0f, 5f), AirEntry.Fall());

            yield return PressJump();

            AssertInAir();
            Assert.AreEqual(-Player.Stats.WallJumpHSpeed, Player.Velocity.x, 0.01f, "duvardan disari atmali");
            Assert.AreEqual(Player.Stats.JumpSpeed, Player.Velocity.y, 0.01f);
        }

        [UnityTest]
        public IEnumerator W7_JumpFartherFromWall_IsNotWallJump()
        {
            SpawnWallAtGap(Player.Stats.WallJumpCheckDistance + 0.25f);
            EnterAir(Vector2.zero, AirEntry.Fall());

            yield return PressJump();
            yield return new WaitForSeconds(Player.Stats.JumpBufferDuration * 2f);

            AssertInAir();
            Assert.AreEqual(0f, Player.Velocity.x, 0.01f);
            Assert.LessOrEqual(Player.Velocity.y, 0f, "duvar ziplamasi ya da normal ziplama olmamali");
        }

        [UnityTest]
        public IEnumerator W8_JumpPressedBeforeReachingWall_BecomesWallJump()
        {
            // MaxRun (~12.9) ile 0.6 birim ~3 fizik adimi: basis karesinde menzil disinda, buffer (0.1 sn) bitmeden menzilde.
            SpawnWallAtGap(Player.Stats.WallJumpCheckDistance + 0.6f);
            Input.LeftStick = Vector2.right;
            EnterAir(new Vector2(Player.Stats.MaxRun, 0f), AirEntry.Fall());

            yield return PressJump();
            Assert.Greater(Player.Velocity.x, 0f, "basildigi anda duvar menzilde olmamali");

            float deadline = Time.unscaledTime + Player.Stats.JumpBufferDuration + 0.1f;
            while (Player.Velocity.x >= 0f && Time.unscaledTime < deadline)
                yield return null;

            Assert.Less(Player.Velocity.x, 0f, "buffer'daki ziplama duvara varinca duvar ziplamasi olmali");
            Assert.Greater(Player.Velocity.y, 0f);
        }

        [UnityTest]
        public IEnumerator W9_JumpRightAfterLettingGoOfWall_IsWallJump()
        {
            yield return SlideOnRightWall();
            Input.LeftStick = Vector2.left;
            yield return WaitForAir();
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(Player.IsWallWithin(1, Player.Stats.WallJumpCheckDistance), "duvar hala menzilde olmali");

            // Zıplama tek karede basılı: frame fazından bas, bir Update görsün (oyundaki WasPressedThisFrame gibi).
            yield return null;
            yield return PressJump();
            yield return new WaitForFixedUpdate();

            Assert.Less(Player.Velocity.x, -Player.Stats.WallJumpHSpeed * 0.5f, $"duvardan disari atmali, hiz {Player.Velocity}");
        }

        private IEnumerator ClimbToLedge()
        {
            // Bel isini duvara carpmali, bas isini bosa gitmeli: duvarin ustu ikisinin arasinda.
            float top = Player.PlayerRigidbody.position.y + 0.15f;
            SpawnWall(Origin.x + WallTouchOffset, top);
            Input.IsRightBumperHeld = true;
            yield return WaitForState<ClimbState>();
        }

        [UnityTest]
        public IEnumerator W15_ClimbHop_StickUpAtLedge_LandsOnTop()
        {
            float wallLeft = Origin.x + WallTouchOffset;
            float top = Player.PlayerRigidbody.position.y + 0.15f;
            yield return ClimbToLedge();

            Input.LeftStick = Vector2.up;
            yield return WaitForAir();
            Assert.IsInstanceOf<NormalState>(Player.CurrentState, "climb hop havaya atmali, kilitli durum yok");
            yield return WaitForGround();

            Vector2 position = Player.PlayerRigidbody.position;
            // Merkez duvar yüzünü geçtiyse oyuncu üstte durur (Celeste'teki gibi hop kenarın hemen içine bırakır).
            Assert.That(position.x, Is.GreaterThan(wallLeft), $"duvarin ustune cikmali, konum {position - Origin}");
            Assert.That(position.y, Is.EqualTo(top + 0.5f).Within(0.1f));
        }

        [UnityTest]
        public IEnumerator W15_NoHop_WithoutStickUp()
        {
            yield return ClimbToLedge();

            yield return new WaitForSeconds(0.3f);

            Assert.IsInstanceOf<ClimbState>(Player.CurrentState);
        }

        // ---- v2 (CM15) ----

        /// <summary>Oyuncunun sol kenarından WallTouchOffset - 0.5 uzakta, sola uzanan duvar (SpawnWall'un aynası).</summary>
        private void SpawnLeftWall()
        {
            float y = Player.PlayerRigidbody.position.y;
            SpawnBox("Wall", new Vector2(Player.PlayerRigidbody.position.x - WallTouchOffset - 1f, y), new Vector2(2f, 60f), 0f);
        }

        [UnityTest]
        public IEnumerator W10_LeftBumper_GrabsRightWall()
        {
            SpawnWall(Player.PlayerRigidbody.position.x + WallTouchOffset);
            Input.IsLeftBumperHeld = true;
            yield return WaitForState<ClimbState>();
        }

        [UnityTest]
        public IEnumerator W10_RightBumper_GrabsLeftWall()
        {
            SpawnLeftWall();
            Input.IsRightBumperHeld = true;
            yield return WaitForState<ClimbState>();
        }

        [UnityTest]
        public IEnumerator W11_Slide_StartsSlow_OpensToNormalFall_NeverForcesOff()
        {
            var s = Player.Stats;
            yield return SlideOnRightWall();
            yield return WaitFixedSteps(3);
            // Sınır süre azaldıkça açılır: o anki sınırı aşmamalı ve başlangıçta normal düşüşten çok yavaş olmalı.
            float limit = New_Scripts.Player.WallSlideMath.MaxFall(Player.CurrentWallSlideTime, s.WallSlideTime, s.WallSlideStartMax, s.MaxFall);
            Assert.GreaterOrEqual(Player.Velocity.y, -limit - 0.01f, $"kayma sınırı {limit}, hız {Player.Velocity}");
            Assert.Less(limit, s.MaxFall * 0.5f, "kayma yavaş başlar");

            yield return new WaitForSeconds(s.WallSlideTime + 0.25f);

            AssertInAir("kayma ayrı durum değil, düşürme yok");
            Assert.IsTrue(Player.CanGrabWall(1), "oyuncu hâlâ duvarın yanında olmalı");
            Assert.AreEqual(-s.MaxFall, Player.Velocity.y, 0.5f, "süre bitince normal düşüş");
        }

        [UnityTest]
        public IEnumerator W11_Grabbing_RefillsSlideTime()
        {
            yield return SlideOnRightWall();
            Player.ConsumeWallSlideTime(10f);

            Input.IsRightBumperHeld = true;
            yield return WaitForState<ClimbState>();

            Assert.AreEqual(Player.Stats.WallSlideTime, Player.CurrentWallSlideTime, 1e-4f);
        }

        [UnityTest]
        public IEnumerator W12_StaminaOut_Drops_NoGrabLock_SlidesWhenPushing()
        {
            yield return ClimbRightWall();
            Input.LeftStick = Vector2.right;
            Player.ConsumeWallStamina(Player.CurrentWallStamina);

            yield return WaitForAir();
            yield return WaitFixedSteps(5);
            Assert.IsFalse(Player.CanWallClimb);
            Assert.IsFalse(Player.CurrentState is ClimbState, "dayanıklılık yokken tutunulmaz");
            Assert.IsTrue(Player.IsWallSliding, "stick duvara doğruysa kayar");

            // Kilit yok: dayanıklılık gelir gelmez (bumper hâlâ basılı) yeniden tutunur.
            Player.RefillWallStamina();
            yield return WaitFixedSteps(3);
            Assert.IsInstanceOf<ClimbState>(Player.CurrentState, "tutunma kilidi olmamalı");
        }

        /// <summary>Kayarken stick'i bırakıp (ya da uzağa çekip) havadan duvar zıplaması yapar (W9 yolu).</summary>
        private IEnumerator WallJumpFromSlide(Vector2 stickAtJump)
        {
            yield return SlideOnRightWall();
            Input.LeftStick = stickAtJump;
            yield return WaitForAir();
            yield return new WaitForFixedUpdate();
            yield return null;
            yield return PressJump();
            yield return new WaitForFixedUpdate();
            Assert.Less(Player.Velocity.x, 0f, $"duvardan dışarı atmalı, hız {Player.Velocity}");
        }

        private IEnumerator StickTowardWallDelta(System.Action<float> result)
        {
            float before = Player.Velocity.x;
            Input.LeftStick = Vector2.right;
            yield return WaitFixedSteps(2);
            result(Player.Velocity.x - before);
        }

        [UnityTest]
        public IEnumerator W13_NeutralWallJump_NoForce_StickTurnsBackAtOnce()
        {
            yield return WallJumpFromSlide(Vector2.zero);
            float delta = 0f;
            yield return StickTowardWallDelta(d => delta = d);

            Assert.Greater(delta, Player.Stats.RunAccel * Player.Stats.AirMult * Time.fixedDeltaTime,
                $"stick boşken zorlama yok, duvara dönüş hemen başlar (değişim {delta})");
        }

        [UnityTest]
        public IEnumerator W13_WallJumpWithStickAway_ForcesOutBriefly()
        {
            yield return WallJumpFromSlide(Vector2.left);
            float delta = 0f;
            yield return StickTowardWallDelta(d => delta = d);

            Assert.AreEqual(0f, delta, 0.01f, $"zorlama süresinde stick yok sayılır (değişim {delta})");
        }

        [UnityTest]
        public IEnumerator W14_NeutralClimbJump_ThenAway_BecomesWallJump_AndRefunds()
        {
            yield return ClimbRightWall();
            float before = Player.CurrentWallStamina;

            yield return PressJump();
            yield return WaitForAir();
            float afterJump = Player.CurrentWallStamina;
            Assert.Less(afterJump, before - Player.Stats.ClimbJumpCost * 0.9f, "tırmanma zıplaması dayanıklılık harcar (W1)");
            Assert.AreEqual(0f, Player.Velocity.x, 0.01f, "önce dümdüz yukarı");

            Input.LeftStick = Vector2.left;
            yield return WaitFixedSteps(2);

            Assert.Less(Player.Velocity.x, -Player.Stats.MaxRun, $"duvar zıplamasına dönmeli, hız {Player.Velocity}");
            Assert.AreEqual(afterJump + Player.Stats.ClimbJumpCost, Player.CurrentWallStamina, 0.01f, "harcanan geri verilir");
        }

        [UnityTest]
        public IEnumerator W14_TooLate_NoConversion_NoRefund()
        {
            yield return ClimbRightWall();
            yield return PressJump();
            yield return WaitForAir();
            Input.IsRightBumperHeld = false; // düşerken yeniden tutunmasın
            float afterJump = Player.CurrentWallStamina;

            yield return new WaitForSeconds(Player.Stats.ClimbJumpBoostTime + 0.1f);
            Input.LeftStick = Vector2.left;
            yield return WaitFixedSteps(2);

            Assert.Greater(Player.Velocity.x, -Player.Stats.MaxRun, "süre geçti: duvar zıplaması değil");
            Assert.AreEqual(afterJump, Player.CurrentWallStamina, 0.01f, "iade yok");
        }
    }
}
