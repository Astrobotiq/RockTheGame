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
        public void Dash_Classic_HasLeftStickWithAimBeforeTheButton()
        {
            var row = GhostPromptRules.Build(
                new[] { new GhostCue { Time = 1f, Step = GhostInputStep.Dash, AimDegrees = 30f } }, NodeAimMode.Classic);

            CollectionAssert.AreEqual(new[] { UIAnimations.LS_All, UIAnimations.X_Button }, Icons(row));
            Assert.AreEqual(30f, row[0].AimDegrees);
        }

        [Test]
        public void Dash_Auto_IsOnlyTheButton()
        {
            var row = GhostPromptRules.Build(
                new[] { new GhostCue { Time = 1f, Step = GhostInputStep.Dash, AimDegrees = 30f } }, NodeAimMode.Auto);

            CollectionAssert.AreEqual(new[] { UIAnimations.X_Button }, Icons(row));
        }

        private static List<GhostCue> SlingDashSling()
        {
            var cues = Slingshot();
            cues.Add(new GhostCue { Time = 1.5f, Step = GhostInputStep.Dash });
            cues.Add(new GhostCue { Time = 2f, Step = GhostInputStep.GrabRight });
            return cues;
        }

        [Test]
        public void TwoRows_SecondStartsAtTheDash_WithoutTrailingArrow([Values] NodeAimMode aim)
        {
            var all = GhostPromptRules.Build(SlingDashSling(), aim);

            var rows = GhostPromptRules.SplitRows(all, 2);

            Assert.AreEqual(2, rows.Count);
            Assert.AreEqual(all.Count, rows[0].Count + rows[1].Count);
            Assert.AreEqual(1.5f, rows[1][0].LitTime);
            Assert.AreEqual(aim == NodeAimMode.Classic ? UIAnimations.LS_All : UIAnimations.X_Button, rows[1][0].Icon);
            Assert.IsFalse(rows[0][rows[0].Count - 1].ArrowAfter);
            Assert.IsFalse(rows[1][rows[1].Count - 1].ArrowAfter);
        }

        [Test]
        public void OneRow_IsNotSplit()
        {
            var all = GhostPromptRules.Build(SlingDashSling(), NodeAimMode.Classic);

            var rows = GhostPromptRules.SplitRows(all, 1);

            Assert.AreEqual(1, rows.Count);
            CollectionAssert.AreEqual(Icons(all), Icons(rows[0]));
        }

        private static List<GhostCue> ClimbThenWallJump() => new List<GhostCue>
        {
            new GhostCue { Time = 0.3f, Step = GhostInputStep.Climb, AimDegrees = 90f, EndTime = 1f },
            new GhostCue { Time = 1f, Step = GhostInputStep.WallJump, AimDegrees = 0f }
        };

        [Test]
        public void Climb_IsBumpersThenStickUp_WallJumpIsStickThenA_InBothModes([Values] NodeAimMode aim)
        {
            var row = GhostPromptRules.Build(ClimbThenWallJump(), aim);

            CollectionAssert.AreEqual(new[]
            {
                UIAnimations.LB_Button, UIAnimations.RB_Button, UIAnimations.LS_All, UIAnimations.LS_All, UIAnimations.A_Button
            }, Icons(row));
            CollectionAssert.AreEqual(new float?[] { null, null, 90f, 0f, null }, row.Select(p => p.AimDegrees).ToArray());
            CollectionAssert.AreEqual(new[] { true, false, false, false, false }, row.Select(p => p.SlashAfter).ToArray());
            CollectionAssert.AreEqual(new[] { false, true, false, false, false }, row.Select(p => p.GapAfter).ToArray());
            CollectionAssert.AreEqual(new[] { false, false, true, false, false }, row.Select(p => p.ArrowAfter).ToArray());
            CollectionAssert.AreEqual(new[] { true, true, false, false, false }, row.Select(p => p.Hold).ToArray(),
                "basılı tutulan yalnız bumper; stick'in çizgisi yok");
            CollectionAssert.AreEqual(new[] { 1f, 1f, 1f, 0f, 0f }, row.Select(p => p.EndTime).ToArray());
        }

        [Test]
        public void Climb_WithOneBumper_HasNoSlash([Values(GhostClimbButton.Left, GhostClimbButton.Right)] GhostClimbButton button)
        {
            var row = GhostPromptRules.Build(ClimbThenWallJump(), NodeAimMode.Classic, button);

            Assert.AreEqual(button == GhostClimbButton.Left ? UIAnimations.LB_Button : UIAnimations.RB_Button, row[0].Icon);
            Assert.AreEqual(UIAnimations.LS_All, row[1].Icon);
            Assert.AreEqual(4, row.Count);
            Assert.IsFalse(row.Any(p => p.SlashAfter));
            Assert.IsTrue(row[0].GapAfter);
        }

        [Test]
        public void Grab_TriggerIsHeld_AndStickEndsWithIt()
        {
            var row = GhostPromptRules.Build(
                new[] { new GhostCue { Time = 0.5f, Step = GhostInputStep.GrabRight, EndTime = 0.9f } }, NodeAimMode.Classic);

            CollectionAssert.AreEqual(new[] { false, true }, row.Select(p => p.Hold).ToArray());
            CollectionAssert.AreEqual(new[] { 0.9f, 0.9f }, row.Select(p => p.EndTime).ToArray());
        }

        [Test]
        public void NoCues_EmptyRow()
        {
            CollectionAssert.IsEmpty(GhostPromptRules.Build(new List<GhostCue>(), NodeAimMode.Classic));
            CollectionAssert.IsEmpty(GhostPromptRules.Build(null, NodeAimMode.Classic));
        }
    }
}
