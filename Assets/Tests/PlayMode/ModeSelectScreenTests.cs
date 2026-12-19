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
        private SavedModePrefs _saved;
        private ModeSelectScreen _screen;
        private int _confirmed;
        private int _backed;

        [SetUp]
        public void SetUp()
        {
            _saved = SavedModePrefs.Capture();
            GameplaySettingsSO.Instance.NodeAimMode = NodeAimMode.Classic;
            GameplaySettingsSO.Instance.SwingStickMode = SwingStickMode.EachArm;
            // Daha önce seçmiş oyuncu: ekran kayıtlı değerlerle açılır.
            GameplaySettingsSO.Instance.MarkModeChosen();
            _confirmed = _backed = 0;
            _screen = ModeSelectScreen.Open(() => _confirmed++, () => _backed++);
        }

        [TearDown]
        public void TearDown()
        {
            if (_screen != null) Object.Destroy(_screen.gameObject);
            _saved.Restore();
        }

        private void Reopen()
        {
            Object.DestroyImmediate(_screen.gameObject);
            _screen = ModeSelectScreen.Open(() => _confirmed++, () => _backed++);
        }

        private void ReopenAsNewPlayer()
        {
            SavedModePrefs.Clear();
            Reopen();
        }

        [UnityTest]
        public IEnumerator NewPlayer_OpensWithSuggestions_AimFocused()
        {
            ReopenAsNewPlayer();
            yield return null;

            Assert.AreEqual(NodeAimMode.Auto, _screen.Selected);
            Assert.AreEqual(SwingStickMode.LeftStick, _screen.SelectedSwingStick);
            Assert.IsFalse(_screen.IsRowFocused);
            Assert.AreEqual(NodeAimMode.Classic, GameplaySettingsSO.Instance.NodeAimMode, "Öneri ayarı değiştirmez");
        }

        [UnityTest]
        public IEnumerator NewPlayer_ChoosingDefaults_IsRemembered()
        {
            ReopenAsNewPlayer();
            yield return new WaitForSecondsRealtime(0.7f);
            _screen.Select(NodeAimMode.Classic);
            _screen.FocusRow(true);
            _screen.SelectSwingStick(SwingStickMode.EachArm);
            _screen.Confirm();
            yield return new WaitForSecondsRealtime(1f);
            Reopen();

            Assert.AreEqual(NodeAimMode.Classic, _screen.Selected);
            Assert.AreEqual(SwingStickMode.EachArm, _screen.SelectedSwingStick);
        }

        [UnityTest]
        public IEnumerator NewPlayer_Back_IsStillNew()
        {
            ReopenAsNewPlayer();
            yield return new WaitForSecondsRealtime(0.7f);
            _screen.Back();
            yield return null;

            Assert.IsFalse(GameplaySettingsSO.Instance.HasChosenMode);
        }

        [UnityTest]
        public IEnumerator OldSingleKey_OpensSavedValues()
        {
            SavedModePrefs.Clear();
            PlayerPrefs.SetInt(GameplaySettingsSO.SwingStickModeKey, (int)SwingStickMode.EachArm);
            Reopen();
            yield return null;

            Assert.AreEqual(NodeAimMode.Classic, _screen.Selected);
            Assert.AreEqual(SwingStickMode.EachArm, _screen.SelectedSwingStick);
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
