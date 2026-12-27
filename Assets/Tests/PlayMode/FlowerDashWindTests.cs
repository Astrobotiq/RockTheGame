using System.Collections;
using New_Scripts.Flower;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>Dash rüzgârı: çiçeğin içinden dash atınca yapraklar gözle görülür savrulur ve polen dökülür.</summary>
    public class FlowerDashWindTests : PlayerRuleTestBase
    {
        [UnityTest]
        public IEnumerator DashingThroughAnOpenFlower_SwingsThePetalsAndShedsPollen()
        {
            var settings = ScriptableObject.CreateInstance<FlowerReactionSettingsSO>();
            var root = new GameObject("Flower");
            root.SetActive(false);
            root.transform.position = Origin + new Vector2(3.5f, 0f);
            root.transform.localScale = Vector3.one * 4f;   // Node-Flower prefab'ının ölçeği
            var cycle = root.AddComponent<FlowerCycle>();
            var reactor = root.AddComponent<FlowerReactor>();
            SetField(cycle, "timings", new FlowerCycleTimings
            {
                closed = 0.1f, opening = 0.1f, open = 30f, warning = 0.3f, snap = 0.1f, hint = 0.05f, grabAt = 0.05f, coyote = 0.05f
            });
            SetField(cycle, "phaseOffset", 1f);
            SetField(reactor, "settings", settings);
            var pollen = root.AddComponent<FlowerPollen>();
            var pollenSettings = ScriptableObject.CreateInstance<FlowerPollenSettingsSO>();
            var fx = new GameObject("Fx");   // FX_FlowerPollen'in yerine: aynı adlı iki sistem
            foreach (string name in new[] { "Chips", "Pieces" })
            {
                var child = new GameObject(name);
                child.transform.SetParent(fx.transform, false);
                var emission = child.AddComponent<ParticleSystem>().emission;
                emission.enabled = false;
            }
            SetField(pollen, "settings", pollenSettings);
            SetField(pollen, "fxPrefab", fx);
            Track(fx);
            Track(root);
            root.SetActive(true);
            yield return new WaitForSeconds(0.5f);   // yapraklar açılsın: kare değil süre (hızlı karede açılmadan dash atılıyordu)
            yield return ResetPlayerAt(Origin);      // beklerken düşen oyuncu çiçeğin hizasına dönsün

            Input.RightStick = Vector2.right;
            Input.LeftStick = Vector2.right;
            yield return PressDash();

            float max = 0f;
            int particles = 0;
            float end = Time.time + 0.4f;
            while (Time.time < end)
            {
                foreach (float yaw in reactor.Reaction.PetalYaw) max = Mathf.Max(max, Mathf.Abs(yaw));
                particles = Mathf.Max(particles, pollen.AliveParticles);
                yield return null;
            }

            Object.Destroy(settings);
            Object.Destroy(pollenSettings);
            Assert.That(max * Mathf.Rad2Deg, Is.GreaterThan(8f));
            Assert.That(particles, Is.GreaterThan(0), "dash rüzgârında polen dökülmeli");
        }
    }
}
