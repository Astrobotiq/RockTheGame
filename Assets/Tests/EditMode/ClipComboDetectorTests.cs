using New_Scripts.Dev.Clip;
using NUnit.Framework;

namespace RockTheGame.Tests
{
    public class ClipComboDetectorTests
    {
        [Test] public void SelectHeld_NorthPressed_ReturnsSaveReplay() =>
            Assert.AreEqual(ClipCommand.SaveReplay, ClipComboDetector.Update(true, true, false));

        [Test] public void SelectHeld_EastPressed_ReturnsToggleRecord() =>
            Assert.AreEqual(ClipCommand.ToggleRecord, ClipComboDetector.Update(true, false, true));

        [Test] public void SelectNotHeld_NorthPressed_ReturnsNone() =>
            Assert.AreEqual(ClipCommand.None, ClipComboDetector.Update(false, true, false));

        [Test] public void NorthPressedThenSelect_ReturnsNone()
        {
            // Y'ye önce basıldı (Select yok), sonraki karede Select geldi: "bu karede basıldı" artık yok.
            Assert.AreEqual(ClipCommand.None, ClipComboDetector.Update(false, true, false));
            Assert.AreEqual(ClipCommand.None, ClipComboDetector.Update(true, false, false));
        }

        [Test] public void HoldingCombo_SecondFrame_ReturnsNone()
        {
            Assert.AreEqual(ClipCommand.SaveReplay, ClipComboDetector.Update(true, true, false));
            Assert.AreEqual(ClipCommand.None, ClipComboDetector.Update(true, false, false));
        }
    }
}
