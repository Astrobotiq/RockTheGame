using System.Collections;
using New_Scripts.Collectible;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>
    /// Peri ve cam kavanoz kuralları (docs/superpowers/specs/2026-11-29-fairy-jar-design.md). Peri ve kavanoz testin içinde kodla
    /// kurulur (prefab ile aynı bileşenler). Süreler testi kısa tutmak için ayar örneğinde kısaltılır.
    /// </summary>
    public class FairyJarRulesTests : PlayerRuleTestBase
    {
        private const float TestRespawnDelay = 0.6f;
        private const float TestFlightDuration = 0.2f;

        private FairySettingsSO MakeSettings()
        {
            var s = ScriptableObject.CreateInstance<FairySettingsSO>();
            s.RespawnDelay = TestRespawnDelay;
            s.FlightDuration = TestFlightDuration;
            return s;
        }

        /// <summary>Prefab'daki peri: trigger daire + Collectible (kendi süresi ve ölüm sıfırlaması kapalı) + SlingshotRefillEffect + Fairy.</summary>
        private Fairy SpawnFairy(Vector2 position, bool startsInJar, FairySettingsSO settings, Transform parent = null)
        {
            var go = new GameObject("Fairy_Test");
            go.SetActive(false);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = position;
            if (parent == null) Track(go);

            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.3f;
            col.isTrigger = true;
            var collectible = go.AddComponent<Collectible>();
            SetField(collectible, "resetOnDeath", false);
            SetField(collectible, "respawnsAfterDelay", false);
            go.AddComponent<SlingshotRefillEffect>();
            var fairy = go.AddComponent<Fairy>();
            SetField(fairy, "settings", settings);
            SetField(fairy, "startsInJar", startsInJar);
            SetField(fairy, "mode", FairyMode.Orbit);

            go.SetActive(true);
            Physics2D.SyncTransforms();
            return fairy;
        }

        private Transform SpawnTarget(Vector2 position)
        {
            var go = new GameObject("FairyTarget_Test");
            go.transform.position = position;
            Track(go);
            return go.transform;
        }

        // ---- Review Focus 5 ----

        [UnityTest]
        public IEnumerator SpentFairyIgnoresTouchUntilRespawn()
        {
            var settings = MakeSettings();
            Transform target = SpawnTarget(Origin + new Vector2(3f, 0f));
            Fairy fairy = SpawnFairy(Origin + new Vector2(0f, 3f), startsInJar: true, settings);
            yield return null;

            Player.UseSlingshot();
            Assert.IsFalse(Player.CanSlingshot, "Kurulum: hak harcanmalıydı");

            fairy.Release(target, spent: true);
            float released = Time.time;
            Assert.AreEqual(FairyState.Flying, fairy.State);

            // Uçuş ve kullanılmış süre boyunca oyuncu periye değer: hak gelmemeli.
            while (Time.time - released < TestRespawnDelay - 0.15f)
            {
                Teleport(fairy.transform.position);
                yield return new WaitForFixedUpdate();
                Assert.IsFalse(Player.CanSlingshot, $"Kullanılmış peri hak verdi; durum {fairy.State}, t={Time.time - released:F2}");
            }

            // Uzaklaş, süre dolsun, sonra yeniden değ.
            Teleport(Origin + new Vector2(-15f, 0f));
            while (Time.time - released < TestRespawnDelay + 0.1f) yield return null;
            Assert.AreEqual(FairyState.Live, fairy.State, "Süre dolunca peri canlanmalı");

            for (int i = 0; i < 10 && !Player.CanSlingshot; i++)
            {
                Teleport(fairy.transform.position);
                yield return new WaitForFixedUpdate();
            }
            Assert.IsTrue(Player.CanSlingshot, "Canlanan peri hakkı yenilemeli");
        }
    }
}
