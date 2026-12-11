using System.Collections;
using New_Scripts.Player;
using New_Scripts.Player.States;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>Sallanma vitesi (docs/sallanma-vitesi-plani.md SV1): ritim değişir, yay ve bırakış uçuşu değişmez.</summary>
    public class SwingGearRulesTests : PlayerRuleTestBase
    {
        private const float V0 = 20f;

        /// <summary>Dipten V0·√k ile başlar (aynı yay), tepeye (teğet hızın işaret değiştirmesine) kadar süre ve çıkılan yükseklik.</summary>
        private IEnumerator MeasureQuarter(int gear, float[] result)
        {
            while (SwingGear.Level != gear) SwingGear.Shift(gear - SwingGear.Level);
            Assert.AreEqual(gear, SwingGear.Level);
            float k = SwingGear.Scale;
            Player.Velocity = new Vector2(V0 * Mathf.Sqrt(k), 0f);
            StartSwingFrom(Origin + new Vector2(0f, 3f));
            yield return new WaitForFixedUpdate();

            float startY = Player.PlayerRigidbody.position.y;
            float t0 = Time.fixedTime;
            float maxY = startY;
            float deadline = Time.unscaledTime + 8f;
            while (Player.Velocity.x > 0f && Player.CurrentState is SwingingState && Time.unscaledTime < deadline)
            {
                yield return new WaitForFixedUpdate();
                maxY = Mathf.Max(maxY, Player.PlayerRigidbody.position.y);
            }
            result[0] = Time.fixedTime - t0;
            result[1] = maxY - startY;
        }

        [UnityTest]
        public IEnumerator Gear1_QuarterSwingTakesTwiceAsLong_SameHeight()
        {
            var g4 = new float[2];
            yield return MeasureQuarter(4, g4);
            Input.IsRightTriggerHeld = false;
            yield return WaitForAir();
            yield return ResetPlayerAt(Origin);

            var g1 = new float[2];
            yield return MeasureQuarter(1, g1);

            Assert.AreEqual(2f, g1[0] / g4[0], 0.2f, $"süre oranı: vites1 {g1[0]:F3}s, vites4 {g4[0]:F3}s");
            Assert.AreEqual(g4[1], g1[1], g4[1] * 0.05f, $"yükseklik: vites1 {g1[1]:F2}, vites4 {g4[1]:F2}");
        }

        [UnityTest]
        public IEnumerator Gear1_ReleaseFlight_UsesWorldGravity()
        {
            while (SwingGear.Level > 1) SwingGear.Shift(-1);
            float g = Mathf.Abs(Player.Stats.CoreGravity);
            Player.Velocity = new Vector2(V0 * 0.5f, 0f);
            StartSwingFrom(Origin + new Vector2(0f, 3f));
            yield return new WaitForFixedUpdate();
            float startY = Player.PlayerRigidbody.position.y;

            float deadline = Time.unscaledTime + Timeout;
            while (!(Player.PlayerRigidbody.position.y - startY > 0.5f && Player.Velocity.y > 0f) && Time.unscaledTime < deadline)
                yield return new WaitForFixedUpdate();
            Assert.IsInstanceOf<SwingingState>(Player.CurrentState);

            Input.IsRightTriggerHeld = false;
            yield return WaitForAir();
            float vy = Player.Velocity.y;
            float y0 = Player.PlayerRigidbody.position.y;
            float maxY = y0;
            deadline = Time.unscaledTime + Timeout;
            while (Player.Velocity.y > 0f && Time.unscaledTime < deadline)
            {
                yield return new WaitForFixedUpdate();
                maxY = Mathf.Max(maxY, Player.PlayerRigidbody.position.y);
            }
            float expected = vy * vy / (2f * g);
            Assert.AreEqual(expected, maxY - y0, Mathf.Max(0.1f, expected * 0.1f),
                $"bırakış sonrası tepe: beklenen {expected:F2}, ölçülen {maxY - y0:F2}");
        }
    }
}
