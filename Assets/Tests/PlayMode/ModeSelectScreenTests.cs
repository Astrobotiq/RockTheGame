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
        private ModeSelectScreen _screen;
        private int _confirmed;
        private int _backed;

        [SetUp]
        public void SetUp()
        {
            _saved = GameplaySettingsSO.Instance.NodeAimMode;
            GameplaySettingsSO.Instance.NodeAimMode = NodeAimMode.Classic;
            _confirmed = _backed = 0;
            _screen = ModeSelectScreen.Open(() => _confirmed++, () => _backed++);
        }

        [TearDown]
        public void TearDown()
        {
            if (_screen != null) Object.Destroy(_screen.gameObject);
            GameplaySettingsSO.Instance.NodeAimMode = _saved;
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
