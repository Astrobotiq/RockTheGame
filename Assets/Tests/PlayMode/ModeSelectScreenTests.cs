using System.Collections;
using New_Scripts.Player;
using New_Scripts.UI.ModeSelect;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>Mod seçim ekranı (docs/otomatik-nisan-plani.md §4b): kilit, onay, geri dönüş.</summary>
    public class ModeSelectScreenTests
    {
        private NodeAimMode _saved;
        private SwingStickMode _savedSwing;
        private ModeSelectScreen _screen;
        private int _confirmed;
        private int _backed;

        [SetUp]
        public void SetUp()
        {
            _saved = GameplaySettingsSO.Instance.NodeAimMode;
            GameplaySettingsSO.Instance.NodeAimMode = NodeAimMode.Classic;
            _savedSwing = GameplaySettingsSO.Instance.SwingStickMode;
            GameplaySettingsSO.Instance.SwingStickMode = SwingStickMode.EachArm;
            _confirmed = _backed = 0;
            _screen = ModeSelectScreen.Open(() => _confirmed++, () => _backed++);
        }

        [TearDown]
        public void TearDown()
        {
            if (_screen != null) Object.Destroy(_screen.gameObject);
            GameplaySettingsSO.Instance.NodeAimMode = _saved;
            GameplaySettingsSO.Instance.SwingStickMode = _savedSwing;
        }

        [UnityTest]
        public IEnumerator Entrance_IgnoresInput()
        {
            _screen.Select(NodeAimMode.Auto);
            _screen.Confirm();
            yield return null;

            Assert.AreEqual(NodeAimMode.Classic, _screen.Selected);
            Assert.AreEqual(0, _confirmed);
        }

        [UnityTest]
        public IEnumerator Confirm_SavesSelection_AndContinuesOnce()
        {
            yield return new WaitForSecondsRealtime(0.7f);
            _screen.Select(NodeAimMode.Auto);
            _screen.Confirm();
            _screen.Confirm();
            yield return new WaitForSecondsRealtime(1f);

            Assert.AreEqual(NodeAimMode.Auto, GameplaySettingsSO.Instance.NodeAimMode);
            Assert.AreEqual(1, _confirmed);
            Assert.AreEqual(0, _backed);
        }

        [UnityTest]
        public IEnumerator Back_DoesNotSave_AndCloses()
        {
            yield return new WaitForSecondsRealtime(0.7f);
            _screen.Select(NodeAimMode.Auto);
            _screen.Back();
            yield return null;

            Assert.AreEqual(NodeAimMode.Classic, GameplaySettingsSO.Instance.NodeAimMode);
            Assert.AreEqual(1, _backed);
            Assert.IsTrue(_screen == null, "Ekran kapanmalı");
        }

        [UnityTest]
        public IEnumerator SwingStickRow_Confirm_SavesBothSelections()
        {
            yield return new WaitForSecondsRealtime(0.7f);
            Assert.IsFalse(_screen.IsRowFocused, "Odak levhalarda başlar");
            _screen.Select(NodeAimMode.Auto);
            _screen.FocusRow(true);
            _screen.SelectSwingStick(SwingStickMode.LeftStick);
            _screen.Confirm();
            yield return new WaitForSecondsRealtime(1f);

            Assert.AreEqual(NodeAimMode.Auto, GameplaySettingsSO.Instance.NodeAimMode);
            Assert.AreEqual(SwingStickMode.LeftStick, GameplaySettingsSO.Instance.SwingStickMode);
        }

        [UnityTest]
        public IEnumerator SwingStickRow_Back_DoesNotSave()
        {
            yield return new WaitForSecondsRealtime(0.7f);
            _screen.FocusRow(true);
            _screen.SelectSwingStick(SwingStickMode.LeftStick);
            _screen.Back();
            yield return null;

            Assert.AreEqual(SwingStickMode.EachArm, GameplaySettingsSO.Instance.SwingStickMode);
        }

        [UnityTest]
        public IEnumerator FocusAndAnswer_ReachTheStage()
        {
            yield return new WaitForSecondsRealtime(0.7f);
            _screen.FocusRow(true);
            _screen.SelectSwingStick(SwingStickMode.LeftStick);
            yield return null;

            Assert.AreEqual(NodeAimMode.Classic, _screen.Stage.Aim);
            Assert.AreEqual(SwingStickMode.LeftStick, _screen.Stage.Swing);
            // İlk geçişte sahne sağ kola atlar; left stick'te onu sol stick sallar.
            Assert.AreEqual(ActiveArm.Right, _screen.Stage.Frame.Holding);
            Assert.AreEqual(ModeStickRole.Swing, _screen.Stage.Frame.LeftRole);
        }

        [UnityTest]
        public IEnumerator Try_StickDoesNotChangeAnswers_BackReturnsToOptions()
        {
            yield return new WaitForSecondsRealtime(0.7f);
            _screen.Try();
            _screen.Navigate(Vector2.right);
            _screen.Navigate(Vector2.down);
            yield return null;

            Assert.IsTrue(_screen.IsTrying);
            Assert.AreEqual(NodeAimMode.Classic, _screen.Selected);
            Assert.IsFalse(_screen.IsRowFocused);
            Assert.AreEqual(ActiveArm.Right, _screen.Stage.Frame.Holding);

            _screen.Back();
            yield return null;

            Assert.IsFalse(_screen.IsTrying);
            Assert.IsTrue(_screen != null, "Ekran açık kalmalı");
            Assert.AreEqual(0, _backed);
        }

        [UnityTest]
        public IEnumerator Try_Confirm_SavesBothSelections()
        {
            yield return new WaitForSecondsRealtime(0.7f);
            _screen.Select(NodeAimMode.Auto);
            _screen.SelectSwingStick(SwingStickMode.LeftStick);
            _screen.Try();
            _screen.Confirm();
            yield return new WaitForSecondsRealtime(1f);

            Assert.AreEqual(NodeAimMode.Auto, GameplaySettingsSO.Instance.NodeAimMode);
            Assert.AreEqual(SwingStickMode.LeftStick, GameplaySettingsSO.Instance.SwingStickMode);
            Assert.AreEqual(1, _confirmed);
        }

        [UnityTest]
        public IEnumerator Cursor_StartsOnSavedMode()
        {
            Object.Destroy(_screen.gameObject);
            GameplaySettingsSO.Instance.NodeAimMode = NodeAimMode.Auto;
            _screen = ModeSelectScreen.Open(null, null);
            yield return null;

            Assert.AreEqual(NodeAimMode.Auto, _screen.Selected);
        }
    }
}
