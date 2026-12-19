using System.Collections.Generic;
using System.Linq;
using New_Scripts.GhostScreens;
using New_Scripts.Player;
using NUnit.Framework;

namespace RockTheGame.Tests
{
    public class GhostPromptRulesTests
    {
        private static List<GhostCue> Slingshot() => new List<GhostCue>
        {
            new GhostCue { Time = 0.3f, Step = GhostInputStep.Jump },
            new GhostCue { Time = 0.6f, Step = GhostInputStep.GrabRight, AimDegrees = 45f },
            new GhostCue { Time = 0.7f, Step = GhostInputStep.GrabLeft, AimDegrees = 120f }
        };

        private static UIAnimations[] Icons(List<GhostPrompt> row) => row.Select(p => p.Icon).ToArray();

        [Test]
        public void Classic_Slingshot_HasStickBeforeEachTrigger()
        {
            var row = GhostPromptRules.Build(Slingshot(), NodeAimMode.Classic);

            CollectionAssert.AreEqual(new[]
            {
                UIAnimations.A_Button, UIAnimations.RS_All, UIAnimations.RT_Button, UIAnimations.LS_All, UIAnimations.LT_Button
            }, Icons(row));
            CollectionAssert.AreEqual(new[] { 0.3f, 0.6f, 0.6f, 0.7f, 0.7f }, row.Select(p => p.LitTime).ToArray(),
                "stick ve tetiği aynı anda yanar");
            CollectionAssert.AreEqual(new float?[] { null, 45f, null, 120f, null }, row.Select(p => p.AimDegrees).ToArray());
            CollectionAssert.AreEqual(new[] { true, false, true, false, false }, row.Select(p => p.ArrowAfter).ToArray(),
                "\">\" adımların arasında, sonda yok");
        }

        [Test]
        public void Auto_Slingshot_HasNoStick()
        {
            var row = GhostPromptRules.Build(Slingshot(), NodeAimMode.Auto);

            CollectionAssert.AreEqual(new[] { UIAnimations.A_Button, UIAnimations.RT_Button, UIAnimations.LT_Button }, Icons(row));
            Assert.IsTrue(row.All(p => p.AimDegrees == null));
            CollectionAssert.AreEqual(new[] { true, true, false }, row.Select(p => p.ArrowAfter).ToArray());
        }

        [Test]
        public void Dash_IsTheDashButton([Values] NodeAimMode aim)
        {
            var row = GhostPromptRules.Build(new[] { new GhostCue { Time = 1f, Step = GhostInputStep.Dash } }, aim);

            CollectionAssert.AreEqual(new[] { UIAnimations.X_Button }, Icons(row));
        }

        [Test]
        public void NoCues_EmptyRow()
        {
            CollectionAssert.IsEmpty(GhostPromptRules.Build(new List<GhostCue>(), NodeAimMode.Classic));
            CollectionAssert.IsEmpty(GhostPromptRules.Build(null, NodeAimMode.Classic));
        }
    }
}
