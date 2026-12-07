using NUnit.Framework;
using New_Scripts.Death;
using New_Scripts.Multiplayer.Trap;
using UnityEngine;

namespace RockTheGame.Tests.Multiplayer
{
    /// <summary>Gelen çizginin diken yoluna dönüşmesi: yerleşim, kısa dash'te de öldürme alanı, ayar atamaları.</summary>
    public class DashTrapSpawnTests
    {
        [Test]
        public void Place_CentersTheLineAndRotatesItAlongTheDash()
        {
            DashTrapMath.Place(new Vector2(2f, 1f), new Vector2(2f, 6f), 1f, out var center, out float angle, out float length);

            Assert.AreEqual(new Vector2(2f, 3.5f), center);
            Assert.AreEqual(90f, angle, 1e-3f);
            Assert.AreEqual(5f, length, 1e-4f);
        }

        [Test]
        public void Settings_HaveTheSpikePathPrefab()
        {
            var settings = DashTrapSettingsSO.Load();

            Assert.IsNotNull(settings, "Resources/Multiplayer/DashTrapSettings yok");
            Assert.IsNotNull(settings.prefab);
            Assert.IsNotNull(settings.prefab.settings, "prefab'ın SpikePathSettingsSO'su yoksa tuzak öldürmez");
            Assert.IsNotNull(settings.prefab.GetComponent<DeathZone>());
        }

        [TestCase(0.5f)]
        [TestCase(5f)]
        public void Spawn_AnyAcceptedLength_HasAKillCollider(float dashLength)
        {
            var trap = DashTrap.Spawn(DashTrapSettingsSO.Load(), 1, Vector2.zero, new Vector2(dashLength, 0f), null,
                Color.red, grow: false);
            try
            {
                var edge = trap.GetComponent<EdgeCollider2D>();
                Assert.IsNotNull(edge);
                Assert.IsTrue(edge.enabled);
                Assert.IsTrue(edge.isTrigger);
                Assert.Greater(edge.points[edge.pointCount - 1].x - edge.points[0].x, 0f);
                Assert.AreEqual(dashLength * 0.5f, trap.transform.position.x, 1e-4f);
            }
            finally { Object.DestroyImmediate(trap.gameObject); }
        }

        [Test]
        public void Spawn_Growing_DoesNotKillYet()
        {
            var trap = DashTrap.Spawn(DashTrapSettingsSO.Load(), 1, Vector2.zero, new Vector2(5f, 0f), null,
                Color.red, grow: true);
            try
            {
                Assert.IsTrue(trap.IsGrowing);
                foreach (var edge in trap.GetComponents<EdgeCollider2D>()) Assert.IsFalse(edge.enabled);
            }
            finally { Object.DestroyImmediate(trap.gameObject); }
        }
    }
}
