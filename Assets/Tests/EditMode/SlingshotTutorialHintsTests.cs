using New_Scripts.Tutorial;
using NUnit.Framework;

namespace RockTheGame.Tests
{
    /// <summary>Oda 10 sapan tutorial'ının ipucu ve kamera tabloları (docs/sapan-tutorial-plani.md).</summary>
    public class SlingshotTutorialHintsTests
    {
        [TestCase(SlingshotTutorialStep.Wait1, false)]
        [TestCase(SlingshotTutorialStep.Slow1, false)]
        [TestCase(SlingshotTutorialStep.Hold1, true)]
        [TestCase(SlingshotTutorialStep.Sling1, false)]
        [TestCase(SlingshotTutorialStep.Wait2, false)]
        [TestCase(SlingshotTutorialStep.Sling2, false)]
        [TestCase(SlingshotTutorialStep.Dashing, false)]
        public void HintIsVisibleOnlyWhileHoldingAtNode1(SlingshotTutorialStep step, bool expected)
        {
            Assert.AreEqual(expected, SlingshotTutorialHints.IsHintVisible(step));
        }

        [TestCase(SlingshotTutorialStep.Slow1, SlingshotCameraFocus.Node1)]
        [TestCase(SlingshotTutorialStep.Hold1, SlingshotCameraFocus.Node1)]
        [TestCase(SlingshotTutorialStep.Wait1, SlingshotCameraFocus.Player)]
        [TestCase(SlingshotTutorialStep.Sling1, SlingshotCameraFocus.Player)]
        [TestCase(SlingshotTutorialStep.Wait2, SlingshotCameraFocus.Player)]
        [TestCase(SlingshotTutorialStep.Sling2, SlingshotCameraFocus.Player)]
        [TestCase(SlingshotTutorialStep.Dashing, SlingshotCameraFocus.Player)]
        public void CameraFocusFollowsTheStep(SlingshotTutorialStep step, SlingshotCameraFocus expected)
        {
            Assert.AreEqual(expected, SlingshotTutorialCamera.FocusFor(step));
        }
    }
}
