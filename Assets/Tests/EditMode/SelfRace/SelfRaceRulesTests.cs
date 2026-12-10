using New_Scripts.SelfRace;
using NUnit.Framework;

namespace RockTheGame.Tests.SelfRace
{
    public class SelfRaceRulesTests
    {
        [Test]
        public void PlayerAtFinishBeforeGhost_Wins() =>
            Assert.AreEqual(SelfRaceRules.Outcome.PlayerWon, SelfRaceRules.Evaluate(4f, 5f, true));

        [Test]
        public void GhostDurationReached_GhostWins() =>
            Assert.AreEqual(SelfRaceRules.Outcome.GhostWon, SelfRaceRules.Evaluate(5f, 5f, false));

        [Test]
        public void SameFrame_PlayerWins() =>
            Assert.AreEqual(SelfRaceRules.Outcome.PlayerWon, SelfRaceRules.Evaluate(5.01f, 5f, true));

        [Test]
        public void BeforeEitherFinishes_Running() =>
            Assert.AreEqual(SelfRaceRules.Outcome.Running, SelfRaceRules.Evaluate(1f, 5f, false));
    }
}
