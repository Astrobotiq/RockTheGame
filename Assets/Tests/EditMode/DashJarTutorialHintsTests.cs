using New_Scripts.Tutorial;
using NUnit.Framework;

namespace RockTheGame.Tests
{
    /// <summary>Oda 6 ipucu tablosu: "Aim at Jar" Aim'de, "Dash" Dash'te, "Slingshot Ready" Refilled'da; diğerlerinde hiçbiri.</summary>
    public class DashJarTutorialHintsTests
    {
        [TestCase(DashJarTutorialStep.Waiting, false, false, false)]
        [TestCase(DashJarTutorialStep.Slowing, false, false, false)]
        [TestCase(DashJarTutorialStep.Aim, true, false, false)]
        [TestCase(DashJarTutorialStep.Dash, false, true, false)]
        [TestCase(DashJarTutorialStep.Dashing, false, false, false)]
        [TestCase(DashJarTutorialStep.Climbing, false, false, false)]
        [TestCase(DashJarTutorialStep.Refilled, false, false, true)]
        [TestCase(DashJarTutorialStep.Done, false, false, false)]
        public void VisibleHints_MatchesStepTable(DashJarTutorialStep step, bool aim, bool dash, bool ready)
        {
            DashJarTutorialHints.VisibleHints(step, out bool a, out bool d, out bool r);

            Assert.AreEqual(aim, a, "nişan ipucu");
            Assert.AreEqual(dash, d, "dash ipucu");
            Assert.AreEqual(ready, r, "slingshot hazır ipucu");
        }

        [TestCase(DashJarTutorialStep.Waiting, DashJarCameraFocus.Player)]
        [TestCase(DashJarTutorialStep.Slowing, DashJarCameraFocus.Jar)]
        [TestCase(DashJarTutorialStep.Aim, DashJarCameraFocus.Jar)]
        [TestCase(DashJarTutorialStep.Dash, DashJarCameraFocus.Jar)]
        [TestCase(DashJarTutorialStep.Dashing, DashJarCameraFocus.Player)]
        [TestCase(DashJarTutorialStep.Climbing, DashJarCameraFocus.Player)]
        [TestCase(DashJarTutorialStep.Refilled, DashJarCameraFocus.Slingshot)]
        [TestCase(DashJarTutorialStep.Done, DashJarCameraFocus.Player)]
        public void CameraFocus_MatchesStepTable(DashJarTutorialStep step, DashJarCameraFocus focus)
        {
            Assert.AreEqual(focus, DashJarTutorialCamera.FocusFor(step));
        }
    }
}
