using System;
using New_Scripts.Tutorial;
using NUnit.Framework;

namespace RockTheGame.Tests
{
    /// <summary>Oda 10 sapan tutorial'ının ipucu ve kamera tabloları (docs/sapan-tutorial-plani.md).</summary>
    public class SlingshotTutorialHintsTests
    {
        private static int Visible(SlingshotTutorialStep step, out string which)
        {
            SlingshotTutorialHints.VisibleHints(step, out bool s, out bool a, out bool o, out bool aim, out bool d, out bool n3);
            which = (s ? "S" : "") + (a ? "A" : "") + (o ? "O" : "") + (aim ? "L" : "") + (d ? "D" : "") + (n3 ? "3" : "");
            return which.Length;
        }

        [TestCase(SlingshotTutorialStep.Hold1, "S")]
        [TestCase(SlingshotTutorialStep.Hold2, "A")]
        [TestCase(SlingshotTutorialStep.Freeze3, "O")]
        [TestCase(SlingshotTutorialStep.AimFairy, "L")]
        [TestCase(SlingshotTutorialStep.DashFairy, "D")]
        [TestCase(SlingshotTutorialStep.Hold4, "3")]
        public void OnlyTheStepsOwnHintIsVisible(SlingshotTutorialStep step, string expected)
        {
            Visible(step, out string which);
            Assert.AreEqual(expected, which);
        }

        [TestCase(SlingshotTutorialStep.Wait1)]
        [TestCase(SlingshotTutorialStep.Slow1)]
        [TestCase(SlingshotTutorialStep.Sling1)]
        [TestCase(SlingshotTutorialStep.Wait2)]
        [TestCase(SlingshotTutorialStep.Slow2)]
        [TestCase(SlingshotTutorialStep.Sling2)]
        [TestCase(SlingshotTutorialStep.Dashing)]
        [TestCase(SlingshotTutorialStep.Freeze4)]
        [TestCase(SlingshotTutorialStep.Done)]
        public void OtherStepsShowNoHint(SlingshotTutorialStep step)
        {
            Assert.AreEqual(0, Visible(step, out _));
        }

        [Test]
        public void EveryStepHasAtMostOneHint()
        {
            foreach (SlingshotTutorialStep step in Enum.GetValues(typeof(SlingshotTutorialStep)))
                Assert.LessOrEqual(Visible(step, out string which), 1, $"{step}: {which}");
        }

        [TestCase(SlingshotTutorialStep.Slow1, SlingshotCameraFocus.Node1)]
        [TestCase(SlingshotTutorialStep.Hold1, SlingshotCameraFocus.Node1)]
        [TestCase(SlingshotTutorialStep.Slow2, SlingshotCameraFocus.Node2)]
        [TestCase(SlingshotTutorialStep.Hold2, SlingshotCameraFocus.Node2)]
        [TestCase(SlingshotTutorialStep.Freeze3, SlingshotCameraFocus.Fairy)]
        [TestCase(SlingshotTutorialStep.AimFairy, SlingshotCameraFocus.Fairy)]
        [TestCase(SlingshotTutorialStep.DashFairy, SlingshotCameraFocus.Fairy)]
        [TestCase(SlingshotTutorialStep.Freeze4, SlingshotCameraFocus.Node3)]
        [TestCase(SlingshotTutorialStep.Hold4, SlingshotCameraFocus.Node3)]
        [TestCase(SlingshotTutorialStep.Wait1, SlingshotCameraFocus.Player)]
        [TestCase(SlingshotTutorialStep.Sling1, SlingshotCameraFocus.Player)]
        [TestCase(SlingshotTutorialStep.Wait2, SlingshotCameraFocus.Player)]
        [TestCase(SlingshotTutorialStep.Sling2, SlingshotCameraFocus.Player)]
        [TestCase(SlingshotTutorialStep.Dashing, SlingshotCameraFocus.Player)]
        [TestCase(SlingshotTutorialStep.Done, SlingshotCameraFocus.Player)]
        public void CameraFocusFollowsTheStep(SlingshotTutorialStep step, SlingshotCameraFocus expected)
        {
            Assert.AreEqual(expected, SlingshotTutorialCamera.FocusFor(step));
        }
    }
}
