using New_Scripts.Player;
using UnityEngine;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>
    /// Geliştiricinin mod seçimi kayıtları: testten sonra anahtarın değeri de, hiç olmayışı da geri gelir (olmayan
    /// anahtarı yaratmak onu mod ekranında "daha önce seçti" yapardı).
    /// </summary>
    internal sealed class SavedModePrefs
    {
        private static readonly string[] Keys =
        {
            GameplaySettingsSO.NodeAimModeKey, GameplaySettingsSO.SwingStickModeKey,
            GameplaySettingsSO.ModeConfirmedKey
        };

        private readonly int?[] _values = new int?[Keys.Length];

        public static SavedModePrefs Capture()
        {
            var saved = new SavedModePrefs();
            for (int i = 0; i < Keys.Length; i++)
                if (PlayerPrefs.HasKey(Keys[i])) saved._values[i] = PlayerPrefs.GetInt(Keys[i]);
            return saved;
        }

        public void Restore()
        {
            for (int i = 0; i < Keys.Length; i++)
            {
                if (_values[i].HasValue) PlayerPrefs.SetInt(Keys[i], _values[i].Value);
                else PlayerPrefs.DeleteKey(Keys[i]);
            }

            PlayerPrefs.Save();
            GameplaySettingsSO.Instance.Load();
        }

        public static void Clear()
        {
            foreach (string key in Keys) PlayerPrefs.DeleteKey(key);
        }
    }
}
