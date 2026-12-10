using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using New_Scripts.Player;
using New_Scripts.Player.States;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>docs/bozulmamali-davranislar.md HY1-HY8 (hyper / wavedash denemesi).</summary>
    public class HyperRulesTests : PlayerRuleTestBase
    {
        private bool _hyperEnabled;
        private float _hitStopDuration;

        [UnitySetUp]
        public IEnumerator SaveStats()
        {
            _hyperEnabled = Player.Stats.HyperEnabled;
            _hitStopDuration = Player.Stats.HitStopDuration;
            yield break;
        }

        [UnityTearDown]
        public IEnumerator RestoreStats()
        {
            Player.Stats.HyperEnabled = _hyperEnabled;
            Player.Stats.HitStopDuration = _hitStopDuration;
            Player.SetGravitySign(1);
            yield break;
        }

        // 1 sn: WaitForFixedUpdate ile sonraki adım arasındaki bir kare buffer'ı bitirmesin.
        private void FillJumpBuffer(float seconds = 1f)
        {
            var field = typeof(PlayerController).GetField("<JumpBufferTimer>k__BackingField",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "PlayerController.JumpBufferTimer alani bulunamadi");
            field.SetValue(Player, seconds);
        }

        private void DashNow(Vector2 stick)
        {
            Input.LeftStick = stick;
            Input.IsDashPressed = true;
            ApplyInputNow();
            Input.IsDashPressed = false;
            Assert.IsInstanceOf<DashState>(Player.CurrentState, "Dash baslamadi");
        }

        private IEnumerator StandOnFloor()
        {
            yield return LandOnFloor();
            yield return SettleOnFloor();
        }

        private static Vector2 DiagonalDownRight => new Vector2(1f, -1f).normalized;

        private bool IsHyper => Player.CurrentState is NormalState { IsHyperFlight: true };

        private float _lastElapsed;
        private float _deadline;

        private float ExpectedHyperUp()
        {
            var s = Player.Stats;
            return s.JumpSpeed * s.HyperJumpYMultiplier;
        }

        // Sensörler yalnızca fizik adımında yenilenir: ışınlanmadan sonra bayat "yerde" bilgisine güvenilmez.
        private IEnumerator SettleOnFloor()
        {
            yield return WaitFixedSteps(20);
            yield return WaitForGround();
            yield return WaitForHitStopEnd();
        }

        private IEnumerator ResetOnFloor()
        {
            yield return ResetPlayerAt(Origin);
            yield return SettleOnFloor();
        }

        // Dash adımları test gövdesinde sayılır: yardımcı coroutine'den dönüş fazladan fizik adımı harcayabilir.
        private void StartDeadline() => _deadline = Time.unscaledTime + Timeout;

        private bool DashRunning()
        {
            if (!(Player.CurrentState is DashState dash)) return false;
            _lastElapsed = dash.Elapsed;
            Assert.Less(Time.unscaledTime, _deadline, "Dash bitmedi");
            return true;
        }

        private void AssertHyperVelocity(float ySign)
        {
            Assert.IsTrue(IsHyper, $"hyper olmali; durum {Player.CurrentState.GetType().Name}, hiz {Player.Velocity}");
            Assert.AreEqual(Player.Stats.HyperSpeedX, Player.Velocity.x, 1e-3f);
            Assert.AreEqual(ySign * ExpectedHyperUp(), Player.Velocity.y, 1e-3f);
        }

        private void AssertNoHyper()
        {
            Assert.IsFalse(IsHyper, "hyper olmamali");
            Assert.GreaterOrEqual(_lastElapsed + 1e-4f, Player.Stats.DashDuration, "dash tam surmeli");
        }

        [UnityTest]
        public IEnumerator HY1_GroundDiagonalDashJump_GivesHyperVelocity_AtAnyAngle()
        {
            yield return StandOnFloor();

            // D5 (CM8a): çapraz dilim yataydan 30°–60° (DashAxisSnapAngle 30); dışındaki açılar eksene yapışır.
            foreach (float angle in new[] { 35f, 45f, 55f })
            {
                yield return ResetOnFloor();
                float rad = angle * Mathf.Deg2Rad;
                DashNow(new Vector2(Mathf.Cos(rad), -Mathf.Sin(rad)));
                FillJumpBuffer();
                StartDeadline();
                while (DashRunning()) yield return new WaitForFixedUpdate();

                AssertHyperVelocity(1f);
            }
        }

        [UnityTest]
        public IEnumerator HY2_JumpPressedDuringHitStop_MakesHyper()
        {
            Player.Stats.HitStopDuration = 0.5f;
            yield return StandOnFloor();

            DashNow(DiagonalDownRight);
            Assert.IsTrue(Player.IsPaused, "hit-stop baslamadi");
            yield return PressJump();

            StartDeadline();
            while (DashRunning()) yield return new WaitForFixedUpdate();

            Assert.IsTrue(IsHyper);
        }

        [UnityTest]
        public IEnumerator HY3_EarlyJump_NoRefill_LateJump_Refills()
        {
            yield return StandOnFloor();

            DashNow(DiagonalDownRight);
            FillJumpBuffer();
            StartDeadline();
            while (DashRunning()) yield return new WaitForFixedUpdate();
            Assert.IsTrue(IsHyper);
            Assert.IsFalse(Player.HasDashCharge, "erken hyper yenilememeli");

            for (int i = 0; i < 3; i++) yield return new WaitForFixedUpdate();
            AssertInAir();
            Assert.IsFalse(Player.HasDashCharge, "hyper'dan sonraki adimda yeniden inildi");

            yield return ResetOnFloor();
            DashNow(DiagonalDownRight);
            StartDeadline();
            while (DashRunning() && _lastElapsed + 1e-4f < Player.Stats.HyperRefillDelay)
                yield return new WaitForFixedUpdate();
            Assert.IsInstanceOf<DashState>(Player.CurrentState);
            FillJumpBuffer();
            yield return new WaitForFixedUpdate();

            Assert.IsTrue(IsHyper);
            Assert.IsTrue(Player.HasDashCharge, "gec hyper yenilemeli");
        }

        [UnityTest]
        public IEnumerator HY3b_JumpOnLastDashStep_StillHyperWithRefill()
        {
            yield return StandOnFloor();

            DashNow(DiagonalDownRight);
            StartDeadline();
            while (DashRunning() && _lastElapsed + 1e-4f < Player.Stats.DashDuration)
                yield return new WaitForFixedUpdate();
            Assert.IsInstanceOf<DashState>(Player.CurrentState, "bitis bir sonraki adimda olmali");
            FillJumpBuffer();
            yield return new WaitForFixedUpdate();

            Assert.IsTrue(IsHyper);
            Assert.IsTrue(Player.HasDashCharge);
        }

        [UnityTest]
        public IEnumerator HY4_Wavedash_AirDashTouchingGround_IsHyper_AndLateRefillsAll()
        {
            yield return WaitFixedSteps(2);
            // Zemin dash düşüşünün %75'inde: ayar değişse de dash bitmeden ve geç yenileme penceresinde değilir.
            SpawnFloor(Origin.y - 0.5f - 0.75f * Player.Stats.DashDistance * DiagonalDownRight.x);
            Player.UseSlingshot();
            Player.ConsumeWallStamina(1f);
            AssertInAir();

            DashNow(DiagonalDownRight);
            StartDeadline();
            while (DashRunning() && !Player.IsGrounded) yield return new WaitForFixedUpdate();
            Assert.IsInstanceOf<DashState>(Player.CurrentState, "dash bitmeden yere degmedi");
            Assert.GreaterOrEqual(((DashState)Player.CurrentState).Elapsed + 1e-4f, Player.Stats.HyperRefillDelay,
                "kurulum: gec degmeli");
            FillJumpBuffer();
            yield return new WaitForFixedUpdate();

            Assert.IsTrue(IsHyper);
            Assert.AreEqual(Player.Stats.HyperSpeedX, Player.Velocity.x, 1e-3f);
            Assert.IsTrue(Player.HasDashCharge);
            Assert.IsTrue(Player.CanSlingshot);
            Assert.AreEqual(Player.Stats.ClimbMaxStamina, Player.CurrentWallStamina);
        }

        [UnityTest]
        public IEnumerator HY5a_InAir_NoHyper()
        {
            yield return WaitFixedSteps(2);
            AssertInAir();

            DashNow(DiagonalDownRight);
            FillJumpBuffer();
            StartDeadline();
            while (DashRunning()) yield return new WaitForFixedUpdate();

            AssertNoHyper();
        }

        // HY9 (v2): yerde yatay dash + zıplama super'dır (eski HY5b "yatay dash'te hyper yok" yerine).
        [UnityTest]
        public IEnumerator HY9_GroundHorizontalDashJump_IsSuper()
        {
            yield return StandOnFloor();

            DashNow(Vector2.right);
            FillJumpBuffer();
            StartDeadline();
            while (DashRunning()) yield return new WaitForFixedUpdate();

            Assert.Less(_lastElapsed + 1e-4f, Player.Stats.DashDuration, "zıplama dash'i kesmeli");
            Assert.AreEqual(Player.Stats.SuperJumpH, Player.Velocity.x, 1e-3f, "yatay super hızı");
            Assert.AreEqual(Player.Stats.JumpSpeed, Player.Velocity.y, 1e-3f, "dikey normal zıplama");
            Assert.Greater(Player.Stats.SuperJumpH, Player.Stats.DashSpeed, "super dash'ten hızlı");
        }

        // HY10: duvarın yanında yukarı dash + zıplama wallbounce'tur: dışarı ve normal zıplamadan yüksek.
        [UnityTest]
        public IEnumerator HY10_UpDashNextToWall_Jump_IsWallbounce()
        {
            yield return StandOnFloor();
            SpawnWall(Player.PlayerRigidbody.position.x + 0.5f + Player.Stats.WallJumpCheckDistance * 0.5f);
            yield return WaitFixedSteps(2);

            DashNow(Vector2.up);
            FillJumpBuffer();
            StartDeadline();
            while (DashRunning()) yield return new WaitForFixedUpdate();

            Assert.AreEqual(-Player.Stats.SuperWallJumpH, Player.Velocity.x, 1e-3f, "duvardan dışarı");
            Assert.AreEqual(Player.Stats.SuperWallJumpSpeed, Player.Velocity.y, 1e-3f);
            Assert.Greater(Player.Stats.SuperWallJumpSpeed, Player.Stats.JumpSpeed, "normal zıplamadan yüksek");
        }

        [UnityTest]
        public IEnumerator HY5c_StraightDownDash_NoHyper()
        {
            yield return StandOnFloor();

            DashNow(Vector2.down);
            FillJumpBuffer();
            StartDeadline();
            while (DashRunning()) yield return new WaitForFixedUpdate();

            AssertNoHyper();
        }

        [UnityTest]
        public IEnumerator HY6_FlippedGravity_Mirrored()
        {
            SpawnCeiling(Origin.y + 0.53f);
            Player.SetGravitySign(-1);
            yield return SettleOnFloor();

            DashNow(new Vector2(1f, 1f).normalized);
            FillJumpBuffer();
            StartDeadline();
            while (DashRunning()) yield return new WaitForFixedUpdate();

            AssertHyperVelocity(-1f);
        }

        [UnityTest]
        public IEnumerator HY7_AfterHyperLanding_SpeedIsKept_ThenDecaysOnGround()
        {
            yield return StandOnFloor();

            DashNow(DiagonalDownRight);
            FillJumpBuffer();
            StartDeadline();
            while (DashRunning()) yield return new WaitForFixedUpdate();
            Assert.IsTrue(IsHyper);

            Input.LeftStick = new Vector2(0.5f, 0f);
            float previousX = Player.Velocity.x;
            StartDeadline();
            while (!Player.IsInNormalGround)
            {
                Assert.Less(Time.unscaledTime, _deadline, "Yere inilmedi");
                previousX = Player.Velocity.x;
                yield return new WaitForFixedUpdate();
            }

            // HY7 v2 / K4: inişte hız kesilmez; yerde, stick aynı yönde (yarım eğik = tam, K1) RunReduce ile söner.
            float runSpeed = Player.Stats.MaxRun;
            Assert.Greater(previousX, runSpeed + 1f, "kurulum: inis oncesi hiz kosudan buyuk olmali");
            float landedX = Player.Velocity.x;
            Assert.AreEqual(previousX, landedX, 0.01f, "iniste yatay hiz kesilmemeli");
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(landedX - Player.Stats.RunReduce * Time.fixedDeltaTime, Player.Velocity.x, 0.01f,
                "yerde sinir ustundeki hiz RunReduce ile sonmeli");
        }

        [UnityTest]
        public IEnumerator HY7b_HyperDistance_DoesNotDependOnFrameRate()
        {
            int oldRate = Application.targetFrameRate;
            int oldVSync = QualitySettings.vSyncCount;
            QualitySettings.vSyncCount = 0;
            var distances = new List<float>();

            try
            {
                yield return StandOnFloor();

                foreach (int rate in new[] { 30, 60, 144 })
                {
                    Application.targetFrameRate = rate;
                    yield return ResetOnFloor();

                    DashNow(DiagonalDownRight);
                    FillJumpBuffer();
                    StartDeadline();
                    while (DashRunning()) yield return new WaitForFixedUpdate();
                    Assert.IsTrue(IsHyper);
                    float startX = Player.PlayerRigidbody.position.x;

                    Input.LeftStick = Vector2.right;
                    StartDeadline();
                    while (!Player.IsInNormalGround)
                    {
                        Assert.Less(Time.unscaledTime, _deadline, "Yere inilmedi");
                        yield return new WaitForFixedUpdate();
                    }

                    distances.Add(Player.PlayerRigidbody.position.x - startX);
                    Input.LeftStick = Vector2.zero;
                }
            }
            finally
            {
                Application.targetFrameRate = oldRate;
                QualitySettings.vSyncCount = oldVSync;
            }

            Assert.AreEqual(distances[0], distances[1], 1e-3f, "30 ve 60 fps farkli mesafe");
            Assert.AreEqual(distances[0], distances[2], 1e-3f, "30 ve 144 fps farkli mesafe");
        }

        [UnityTest]
        public IEnumerator HY8_HyperDisabled_NoHyper()
        {
            Player.Stats.HyperEnabled = false;
            yield return StandOnFloor();

            DashNow(DiagonalDownRight);
            FillJumpBuffer();
            StartDeadline();
            while (DashRunning()) yield return new WaitForFixedUpdate();

            AssertNoHyper();
        }

        [UnityTest]
        public IEnumerator HY2b_HitStopBuffersJump_EvenWhenHyperDisabled()
        {
            Player.Stats.HitStopDuration = 0.5f;
            Player.Stats.HyperEnabled = false;
            yield return StandOnFloor();

            DashNow(DiagonalDownRight);
            Assert.IsTrue(Player.IsPaused, "hit-stop baslamadi");

            yield return PressJump();

            Assert.IsTrue(Player.IsPaused);
            Assert.AreEqual(Player.Stats.JumpBufferDuration, Player.JumpBufferTimer, 1e-6f, "hit-stop'ta yazilmali");

            yield return null;
            yield return null;

            Assert.IsTrue(Player.IsPaused);
            Assert.AreEqual(Player.Stats.JumpBufferDuration, Player.JumpBufferTimer, 1e-6f, "donma boyunca azalmamali");
        }

        [UnityTest]
        public IEnumerator HY2c_RespawnFreeze_DoesNotBufferJump_AndClearsBuffer()
        {
            FillJumpBuffer();
            Player.OnStartRespawn();
            Assert.AreEqual(0f, Player.JumpBufferTimer, "respawn buffer'i temizlemeli");

            yield return PressJump();

            Assert.AreEqual(0f, Player.JumpBufferTimer, "respawn dondurmasinda yazilmamali");
            Player.OnEndRespawn();
        }
    }
}
