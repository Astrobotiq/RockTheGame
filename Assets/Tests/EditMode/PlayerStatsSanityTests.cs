using New_Scripts.Player;
using NUnit.Framework;
using UnityEditor;

namespace RockTheGame.Tests
{
    /// <summary>
    /// PlayerStats.asset için "GDD nöbetçisi": değerler bilinçli olarak değiştirilebilir, ama
    /// bir AI ajanı ya da elle yapılan kazara bir değişiklik tasarım bandının dışına çıkarsa haber verir.
    /// Bir değeri bilerek bu bandın dışına çıkarıyorsan önce docs/GDD.md'yi, sonra bu testi güncelle.
    /// </summary>
    public class PlayerStatsSanityTests
    {
        private const string AssetPath = "Assets/Scripts/New-Scripts/Player/SO/PlayerStats.asset";

        private PlayerStatsSO _stats;

        [SetUp]
        public void SetUp()
        {
            _stats = AssetDatabase.LoadAssetAtPath<PlayerStatsSO>(AssetPath);
            Assert.IsNotNull(_stats, $"{AssetPath} bulunamadi");
        }

        // ---- His bütçesi (CM15): Celeste'in hissini taşıyan dört ölçü. Bant dışı bir değişiklik bilerek yapılmalı. ----

        /// <summary>Tam zıplamayı NormalState sırasıyla (yerçekimi, sonra tutma) yere inene kadar oynatır.</summary>
        private void SimulateFullJump(out float timeToApex, out float airTime, out float height)
        {
            const float dt = 1f / 60f;
            float up = _stats.JumpSpeed, y = 0f, hold = _stats.JumpHoldTime, t = 0f;
            timeToApex = -1f; height = 0f;
            for (int i = 0; i < 600; i++)
            {
                up = JumpMath.GravityStep(up, _stats.MaxFall, _stats.CoreGravity, _stats.HalfGravThreshold, true, dt);
                if (hold > 0f) { up = JumpMath.HoldStep(up, _stats.JumpSpeed); hold -= dt; if (hold < 1e-4f) hold = 0f; }
                y += up * dt; t += dt;
                if (timeToApex < 0f && up <= 0f) timeToApex = t;
                if (y > height) height = y;
                if (y <= 0f) break;
            }
            airTime = t;
        }

        [Test]
        public void FeelBudget_TimeToApex_AndAirTime()
        {
            SimulateFullJump(out float apex, out float air, out float height);
            Assert.That(apex, Is.InRange(0.28f, 0.42f), $"tepeye süre {apex:F3} sn (Celeste ~0.33)");
            Assert.That(air, Is.InRange(0.55f, 0.8f), $"havada kalma {air:F3} sn");
            Assert.That(height, Is.InRange(3f, 4.5f), $"tam zıplama yüksekliği {height:F2} birim");
        }

        [Test]
        public void FeelBudget_StopFromFullRun_IsQuick()
        {
            float stop = _stats.MaxRun / _stats.RunAccel;
            Assert.That(stop, Is.InRange(0.05f, 0.15f), $"tam koşudan durma {stop:F3} sn (Celeste ~0.09)");
        }

        [Test]
        public void FeelBudget_DashDistance()
        {
            Assert.That(_stats.DashDistance, Is.InRange(4f, 6f), "dash mesafesi (Celeste 36 px × ölçek ≈ 5 birim)");
            Assert.That(_stats.DashSpeed, Is.GreaterThan(_stats.MaxRun * 2f), "dash koşudan belirgin hızlı");
        }

        [Test]
        public void ClimbStamina_W1_HangAbout11s_ClimbAbout2_4s_JumpQuarter()
        {
            // CM10: GDD'nin "~6 sn" bandı yerine W1'in maliyet bazlı bütçesi (Celeste). GDD CM20'de güncellenir.
            Assert.That(_stats.ClimbMaxStamina / _stats.ClimbStillCost, Is.InRange(9f, 13f), "sabit tutunma ~11 sn");
            Assert.That(_stats.ClimbMaxStamina / _stats.ClimbUpCost, Is.InRange(2f, 3f), "yukarı tırmanma ~2.4 sn");
            Assert.That(_stats.ClimbJumpCost / _stats.ClimbMaxStamina, Is.EqualTo(0.25f).Within(0.02f), "tırmanma zıplaması 1/4");
        }

        [Test]
        public void WallSlideTime_IsCelesteRamp()
        {
            // CM9: kayma zorla bitmez (W11); süre yalnızca yavaş başlangıcın normal düşüşe açılma rampası (Celeste 1.2 sn).
            // GDD'nin "~2 sn" bandı bu iş için bağlayıcı değil, GDD CM20'de güncellenir.
            Assert.That(_stats.WallSlideTime, Is.InRange(0.8f, 2f));
            Assert.That(_stats.WallSlideStartMax, Is.LessThan(_stats.MaxFall));
        }

        [Test]
        public void StaminaWarning_IsPositive_AndLowerThanMaxStamina()
        {
            Assert.That(_stats.ClimbTiredThreshold, Is.GreaterThan(0f));
            Assert.That(_stats.ClimbTiredThreshold, Is.LessThan(_stats.ClimbMaxStamina));
        }

        [Test]
        public void CoyoteTimeAndJumpBuffer_AreShortPositiveWindows()
        {
            Assert.That(_stats.CoyoteTimeDuration, Is.InRange(0.01f, 0.25f));
            Assert.That(_stats.JumpBufferDuration, Is.InRange(0.01f, 0.25f));
        }

        [Test]
        public void Dash_HasPositiveDistanceAndDuration_AndConsistentSpeed()
        {
            Assert.That(_stats.DashDistance, Is.GreaterThan(0f));
            Assert.That(_stats.DashDuration, Is.GreaterThan(0f));
            Assert.AreEqual(_stats.DashDistance / _stats.DashDuration, _stats.DashSpeed, 0.0001f);
        }

        [Test]
        public void Dash_DurationIsWholeFixedSteps()
        {
            // DashState süreyi fizik adımıyla sayar: süre adımın katı değilse dash bir adım fazla sürer ve
            // DashDistance'tan uzun gider (60 Hz'de 0.14 sn → 9 adım, 5 yerine 5.36 birim).
            float steps = _stats.DashDuration / UnityEngine.Time.fixedDeltaTime;
            Assert.AreEqual(UnityEngine.Mathf.Round(steps), steps, 0.01f,
                $"DashDuration ({_stats.DashDuration}) fizik adımının ({UnityEngine.Time.fixedDeltaTime}) tam katı olmalı");
        }

        [Test]
        public void Sling_DurationIsWholeFixedSteps_AndFasterThanDash()
        {
            // L7: sapan sabit mesafe gider; süre adımın katı değilse bir adım fazla sürer.
            float steps = _stats.SlingDashDuration / UnityEngine.Time.fixedDeltaTime;
            Assert.AreEqual(UnityEngine.Mathf.Round(steps), steps, 0.01f,
                $"SlingDashDuration ({_stats.SlingDashDuration}) fizik adımının tam katı olmalı");
            Assert.Greater(_stats.SlingDashSpeed, _stats.DashSpeed, "sapan dash'ten hızlı (büyük dash)");
            Assert.Greater(_stats.SlingEndSpeed, _stats.SlingshotSwapMinSpeed, "sapan uçuşu takas bloğu malzemesini taşıyabilmeli");
        }

        [Test]
        public void SpiralMotor_GuaranteesLoop()
        {
            Assert.IsTrue(New_Scripts.Player.Nodes.Spiral.SpiralDriveMath.GuaranteesLoop(_stats.SpiralDriveAccel, _stats.SpiralOpposeAccel, _stats.CoreGravity),
                "Spiral ivmeleri |Gravity| değerinden büyük olmalı; yoksa spiral her ip boyunda tam tur attıramaz");
        }
    }
}
