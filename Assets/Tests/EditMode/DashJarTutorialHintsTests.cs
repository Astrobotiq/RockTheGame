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
        [TestCase(DashJarTutorialStep.Refilled, false, false, true)]
        [TestCase(DashJarTutorialStep.Done, false, false, false)]
        public void VisibleHints_MatchesStepTable(DashJarTutorialStep step, bool aim, bool dash, bool ready)
        {
            DashJarTutorialHints.VisibleHints(step, out bool a, out bool d, out bool r);

            Assert.AreEqual(aim, a, "nişan ipucu");
            Assert.AreEqual(dash, d, "dash ipucu");
            Assert.AreEqual(ready, r, "slingshot hazır ipucu");
        }
    }
}
