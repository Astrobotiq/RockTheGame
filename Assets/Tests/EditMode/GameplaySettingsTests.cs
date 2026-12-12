using New_Scripts.Player;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class GameplaySettingsTests
    {
        private bool _hadKey;
        private int _saved;
        private GameplaySettingsSO _settings;

        // Geliştiricinin kayıtlı seçimi testten etkilenmesin.
        [SetUp]
        public void SetUp()
        {
            _hadKey = PlayerPrefs.HasKey(GameplaySettingsSO.NodeAimModeKey);
            _saved = PlayerPrefs.GetInt(GameplaySettingsSO.NodeAimModeKey);
            PlayerPrefs.DeleteKey(GameplaySettingsSO.NodeAimModeKey);
            _settings = ScriptableObject.CreateInstance<GameplaySettingsSO>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_settings);
            if (_hadKey) PlayerPrefs.SetInt(GameplaySettingsSO.NodeAimModeKey, _saved);
            else PlayerPrefs.DeleteKey(GameplaySettingsSO.NodeAimModeKey);
            PlayerPrefs.Save();
        }

        [Test]
        public void Default_IsClassic()
        {
            _settings.Load();
            Assert.AreEqual(NodeAimMode.Classic, _settings.NodeAimMode);
        }

        [Test]
        public void SavedMode_IsLoaded()
        {
            _settings.NodeAimMode = NodeAimMode.Auto;
            var other = ScriptableObject.CreateInstance<GameplaySettingsSO>();
            other.Load();
            Assert.AreEqual(NodeAimMode.Auto, other.NodeAimMode);
            Object.DestroyImmediate(other);
        }

        [Test]
        public void UnknownValue_IsClassic()
        {
            PlayerPrefs.SetInt(GameplaySettingsSO.NodeAimModeKey, 7);
            _settings.Load();
            Assert.AreEqual(NodeAimMode.Classic, _settings.NodeAimMode);
        }

        [Test]
        public void Changed_FiresOnlyOnRealChange()
        {
            int count = 0;
            _settings.Changed += () => count++;
            _settings.NodeAimMode = NodeAimMode.Classic;
            _settings.NodeAimMode = NodeAimMode.Auto;
            _settings.NodeAimMode = NodeAimMode.Auto;
            Assert.AreEqual(1, count);
        }

        [Test]
        public void Asset_Exists()
        {
            Assert.IsNotNull(Resources.Load<GameplaySettingsSO>("Settings/GameplaySettings"));
        }
    }
}
