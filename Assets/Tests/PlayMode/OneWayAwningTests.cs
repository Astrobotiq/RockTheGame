using System.Collections;
using New_Scripts.Platform;
using New_Scripts.Player.States;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>Tek yönlü platform tentesi (docs/superpowers/plans/2026-11-30-one-way-awning.md): temas tepkisi ve ters yerçekimi aynalaması.</summary>
    public class OneWayAwningTests : PlayerRuleTestBase
    {
        private const int OneWayLayer = 10;
        private const float VisualY = -1.625f;
        private const float VisualScaleY = 4.25f;

        [TearDown]
        public void RestoreGravity() => Player.SetGravitySign(1);

        private OneWayAwning SpawnAwning(Vector2 center)
        {
            var platform = SpawnBox("OneWay", center, new Vector2(6f, 0.2f), 0f);
            platform.layer = OneWayLayer;

            var visual = new GameObject("Visual") { layer = OneWayLayer };
            visual.transform.SetParent(platform.transform, false);
            visual.transform.localPosition = new Vector3(0f, VisualY, 0f);
            visual.transform.localScale = new Vector3(1f, VisualScaleY, 1f);
            visual.AddComponent<SpriteRenderer>();
            var awning = visual.AddComponent<OneWayAwning>();
            Physics2D.SyncTransforms();
            return awning;
        }

        /// <summary>Oyuncu kutusunun alt kenarı verilen yüksekliği geçene kadar fizik adımı bekler.</summary>
        private IEnumerator WaitUntilPlayerAbove(float y)
        {
            float deadline = Time.unscaledTime + Timeout;
            while (Player.PlayerCollider.bounds.min.y <= y && Time.unscaledTime < deadline)
                yield return new WaitForFixedUpdate();
            Assert.That(Player.PlayerCollider.bounds.min.y, Is.GreaterThan(y), "Oyuncu platformun üstüne çıkamadı");
        }

        [UnityTest]
        public IEnumerator PassFromBelow_RegistersStrongHit()
        {
            var awning = SpawnAwning(Origin + new Vector2(0f, 2f));

            EnterAir(new Vector2(0f, 30f), AirEntry.Fall());
            yield return WaitUntilPlayerAbove(Origin.y + 2.1f);

            Assert.AreEqual(1, awning.HitCount);
            Assert.AreEqual(1f, awning.HitStrength);
        }

        [UnityTest]
        public IEnumerator Landing_HitsOnce_StandingDoesNotRepeat()
        {
            yield return ResetPlayerAt(Origin + new Vector2(0f, 2f));
            var awning = SpawnAwning(Origin);

            EnterAir(Vector2.zero, AirEntry.Fall());
            yield return WaitForGround();
            yield return WaitFixedSteps(60);

            Assert.AreEqual(1, awning.HitCount);
            Assert.AreEqual(0.6f, awning.HitStrength);
        }

        [UnityTest]
        public IEnumerator DashSpeedPass_IsNotMissed()
        {
            var awning = SpawnAwning(Origin + new Vector2(0f, 2f));

            EnterAir(new Vector2(0f, 40f), AirEntry.Fall());
            yield return WaitUntilPlayerAbove(Origin.y + 2.1f);

            Assert.GreaterOrEqual(awning.HitCount, 1);
        }

        [UnityTest]
        public IEnumerator GravityFlip_MirrorsVisual_AndRestores()
        {
            var awning = SpawnAwning(Origin + new Vector2(20f, 0f));
            var visual = awning.transform;

            Player.SetGravitySign(-1);
            yield return null;
            yield return null;
            Assert.AreEqual(-VisualY, visual.localPosition.y, 0.001f);
            Assert.AreEqual(-VisualScaleY, visual.localScale.y, 0.001f);

            Player.SetGravitySign(1);
            yield return null;
            yield return null;
            Assert.AreEqual(VisualY, visual.localPosition.y, 0.001f);
            Assert.AreEqual(VisualScaleY, visual.localScale.y, 0.001f);
        }

        [UnityTest]
        public IEnumerator Disable_ClearsHit()
        {
            var awning = SpawnAwning(Origin + new Vector2(0f, 2f));

            EnterAir(new Vector2(0f, 30f), AirEntry.Fall());
            yield return WaitUntilPlayerAbove(Origin.y + 2.1f);
            Assert.That(awning.HitAge, Is.LessThan(1f), "Vuruş kaydedilmemiş");

            awning.gameObject.SetActive(false);
            awning.gameObject.SetActive(true);

            Assert.AreEqual(float.PositiveInfinity, awning.HitAge);
        }
    }
}
