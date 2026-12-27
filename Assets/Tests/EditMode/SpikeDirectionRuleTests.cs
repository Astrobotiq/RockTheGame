using New_Scripts.Death;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class SpikeDirectionRuleTests
    {
        private const float Dt = 0.02f, Away = 0.05f;
        private static readonly Vector2[] Up = { Vector2.up };

        private static bool Kills(Vector2 velocity, params Vector2[] facings) =>
            SpikeDirectionRule.Kills(velocity * Dt, facings, Dt, Away);

        [Test]
        public void MovingAway_Survives() => Assert.That(Kills(new Vector2(3f, 2f), Up), Is.False);

        [Test]
        public void Approaching_Parallel_AndStill_Kill()
        {
            Assert.That(Kills(Vector2.down * 3f, Up), Is.True);
            Assert.That(Kills(Vector2.right * 8f, Up), Is.True);
            Assert.That(Kills(Vector2.zero, Up), Is.True);
        }

        [Test]
        public void Threshold_AtOrBelowKills_AboveSurvives()
        {
            // Sınır: hız tam eşikse öldürür. Adım süresi 1: bölmede yuvarlama olmasın.
            Assert.That(SpikeDirectionRule.Kills(Vector2.up * Away, Up, 1f, Away), Is.True);
            Assert.That(Kills(Vector2.up * 0.049f, Up), Is.True);
            Assert.That(Kills(Vector2.up * 0.06f, Up), Is.False);
        }

        [Test]
        public void InnerCorner_OneFaceKills_Kills()
        {
            Assert.That(Kills(new Vector2(-3f, 0f), Vector2.up, Vector2.left), Is.True, "yukarı yüzüne paralel");
            Assert.That(Kills(new Vector2(-3f, 3f), Vector2.up, Vector2.left), Is.False, "ikisinden de uzaklaşıyor");
        }

        [Test]
        public void HazardCatchingUp_Kills_RecedingHazard_Spares()
        {
            Vector2 player = Vector2.up * 0.04f;
            Assert.That(SpikeDirectionRule.Kills(player - Vector2.up * 0.1f, Up, Dt, Away), Is.True, "diken arkadan yetişiyor");
            Assert.That(SpikeDirectionRule.Kills(Vector2.zero - Vector2.down * 0.1f, Up, Dt, Away), Is.False, "diken uzaklaşıyor");
            Assert.That(SpikeDirectionRule.Kills(player - player, Up, Dt, Away), Is.True, "birlikte gidiyor");
        }

        [Test]
        public void NoFacing_OrNoTime_Kills()
        {
            Assert.That(Kills(Vector2.up * 5f), Is.True);
            Assert.That(SpikeDirectionRule.Kills(Vector2.zero, Up, 0f, Away), Is.True);
        }
    }
}
