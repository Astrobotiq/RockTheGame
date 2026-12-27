using New_Scripts.Player;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class GameplaySettingsTests
    {
        private bool _hadKey;
        private int _saved;
        private bool _hadSwingKey;
        private int _savedSwing;
        private bool _hadConfirmedKey;
        private int _savedConfirmed;
        private bool _hadShakeKey;
        private float _savedShake;
        private bool _hadCalmKey;
        private int _savedCalm;
        private GameplaySettingsSO _settings;

        // Geliştiricinin kayıtlı seçimi testten etkilenmesin.
        [SetUp]
        public void SetUp()
        {
            _hadKey = PlayerPrefs.HasKey(GameplaySettingsSO.NodeAimModeKey);
            _saved = PlayerPrefs.GetInt(GameplaySettingsSO.NodeAimModeKey);
            PlayerPrefs.DeleteKey(GameplaySettingsSO.NodeAimModeKey);
            _hadSwingKey = PlayerPrefs.HasKey(GameplaySettingsSO.SwingStickModeKey);
            _savedSwing = PlayerPrefs.GetInt(GameplaySettingsSO.SwingStickModeKey);
            PlayerPrefs.DeleteKey(GameplaySettingsSO.SwingStickModeKey);
            _hadConfirmedKey = PlayerPrefs.HasKey(GameplaySettingsSO.ModeConfirmedKey);
            _savedConfirmed = PlayerPrefs.GetInt(GameplaySettingsSO.ModeConfirmedKey);
            PlayerPrefs.DeleteKey(GameplaySettingsSO.ModeConfirmedKey);
            _hadShakeKey = PlayerPrefs.HasKey(GameplaySettingsSO.CameraShakeKey);
            _savedShake = PlayerPrefs.GetFloat(GameplaySettingsSO.CameraShakeKey);
            PlayerPrefs.DeleteKey(GameplaySettingsSO.CameraShakeKey);
            _hadCalmKey = PlayerPrefs.HasKey(GameplaySettingsSO.CalmCameraKey);
            _savedCalm = PlayerPrefs.GetInt(GameplaySettingsSO.CalmCameraKey);
            PlayerPrefs.DeleteKey(GameplaySettingsSO.CalmCameraKey);
            _settings = ScriptableObject.CreateInstance<GameplaySettingsSO>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_settings);
            if (_hadKey) PlayerPrefs.SetInt(GameplaySettingsSO.NodeAimModeKey, _saved);
            else PlayerPrefs.DeleteKey(GameplaySettingsSO.NodeAimModeKey);
            if (_hadSwingKey) PlayerPrefs.SetInt(GameplaySettingsSO.SwingStickModeKey, _savedSwing);
            else PlayerPrefs.DeleteKey(GameplaySettingsSO.SwingStickModeKey);
            if (_hadConfirmedKey) PlayerPrefs.SetInt(GameplaySettingsSO.ModeConfirmedKey, _savedConfirmed);
            else PlayerPrefs.DeleteKey(GameplaySettingsSO.ModeConfirmedKey);
            if (_hadShakeKey) PlayerPrefs.SetFloat(GameplaySettingsSO.CameraShakeKey, _savedShake);
            else PlayerPrefs.DeleteKey(GameplaySettingsSO.CameraShakeKey);
            if (_hadCalmKey) PlayerPrefs.SetInt(GameplaySettingsSO.CalmCameraKey, _savedCalm);
            else PlayerPrefs.DeleteKey(GameplaySettingsSO.CalmCameraKey);
            PlayerPrefs.Save();
        }

        [Test]
        public void Camera_Defaults_HalfShakeCalmOff()
        {
            _settings.Load();
            Assert.AreEqual(0.5f, _settings.CameraShake);
            Assert.IsFalse(_settings.CalmCamera);
        }

        [Test]
        public void Camera_SavedValues_AreLoaded()
        {
            _settings.CameraShake = 0f;
            _settings.CalmCamera = true;
            var other = ScriptableObject.CreateInstance<GameplaySettingsSO>();
            other.Load();
            Assert.AreEqual(0f, other.CameraShake);
            Assert.IsTrue(other.CalmCamera);
            Object.DestroyImmediate(other);
        }

        [TestCase(-1f, 0f)]
        [TestCase(3f, 1f)]
        [TestCase(float.NaN, 0.5f)]
        [TestCase(0.25f, 0.25f)]
        public void Camera_Shake_IsClamped(float input, float expected)
        {
            _settings.CameraShake = input;
            Assert.AreEqual(expected, _settings.CameraShake);
            Assert.AreEqual(expected, GameplaySettingsSO.ParseCameraShake(input));
        }

        [Test]
        public void Camera_Change_RaisesChangedOnce()
        {
            int calls = 0;
            _settings.Changed += () => calls++;
            _settings.CameraShake = 1f;
            _settings.CameraShake = 1f;
            _settings.CalmCamera = true;
            _settings.CalmCamera = true;
            Assert.AreEqual(2, calls);
        }

        [Test]
        public void Camera_Settings_DoNotCountAsChosenMode()
        {
            _settings.CameraShake = 1f;
            _settings.CalmCamera = true;
            Assert.IsFalse(_settings.HasChosenMode);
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
        public void SwingStick_DefaultIsEachArm()
        {
            _settings.Load();
            Assert.AreEqual(SwingStickMode.EachArm, _settings.SwingStickMode);
        }

        [Test]
        public void SwingStick_SavedMode_IsLoaded()
        {
            _settings.SwingStickMode = SwingStickMode.LeftStick;
            var other = ScriptableObject.CreateInstance<GameplaySettingsSO>();
            other.Load();
            Assert.AreEqual(SwingStickMode.LeftStick, other.SwingStickMode);
            Assert.AreEqual(NodeAimMode.Classic, other.NodeAimMode, "Nişan modundan bağımsız");
            Object.DestroyImmediate(other);
        }

        [Test]
        public void SwingStick_UnknownValue_IsEachArm()
        {
            PlayerPrefs.SetInt(GameplaySettingsSO.SwingStickModeKey, 7);
            _settings.Load();
            Assert.AreEqual(SwingStickMode.EachArm, _settings.SwingStickMode);
        }

        [Test]
        public void SwingStick_Changed_FiresOnlyOnRealChange()
        {
            int count = 0;
            _settings.Changed += () => count++;
            _settings.SwingStickMode = SwingStickMode.EachArm;
            _settings.SwingStickMode = SwingStickMode.LeftStick;
            _settings.SwingStickMode = SwingStickMode.LeftStick;
            Assert.AreEqual(1, count);
        }

        [Test]
        public void HasChosenMode_FalseUntilMarked()
        {
            Assert.IsFalse(_settings.HasChosenMode);
            _settings.MarkModeChosen();
            Assert.IsTrue(_settings.HasChosenMode);
        }

        [Test]
        public void HasChosenMode_AnyOldSettingKeyCounts(
            [Values(GameplaySettingsSO.NodeAimModeKey, GameplaySettingsSO.SwingStickModeKey)] string key)
        {
            PlayerPrefs.SetInt(key, 0);
            Assert.IsTrue(_settings.HasChosenMode);
        }

        [Test]
        public void Asset_Exists()
        {
            Assert.IsNotNull(Resources.Load<GameplaySettingsSO>("Settings/GameplaySettings"));
        }
    }
}
