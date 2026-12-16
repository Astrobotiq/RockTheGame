using System;
using UnityEngine;

namespace New_Scripts.Player
{
    /// <summary>Kanca hedefinin nasıl seçildiği (docs/otomatik-nisan-plani.md).</summary>
    public enum NodeAimMode
    {
        /// <summary>Ekranda "normal": stick yönündeki node.</summary>
        Classic,
        /// <summary>Ekranda "assisted": yakındaki node kendiliğinden seçilir.</summary>
        Auto
    }

    /// <summary>
    /// Oyuncunun seçtiği oynanış ayarları. Tek asset (<c>Resources/Settings/GameplaySettings</c>); çalışma anı değeri
    /// PlayerPrefs'ten okunur, asset'e yazılmaz.
    /// </summary>
    [CreateAssetMenu(fileName = "GameplaySettings", menuName = "Player/Gameplay Settings")]
    public class GameplaySettingsSO : ScriptableObject
    {
        public const string NodeAimModeKey = "Gameplay_NodeAimMode";
        private const string ResourcePath = "Settings/GameplaySettings";

        private static GameplaySettingsSO _instance;

        [NonSerialized] private NodeAimMode _nodeAimMode;

        public event Action Changed;

        /// <summary>Paylaşılan asset; ilk erişimde kayıtlı değerler yüklenir (hangi sahneden başlanırsa başlansın).</summary>
        public static GameplaySettingsSO Instance
        {
            get
            {
                if (_instance != null) return _instance;
                _instance = Resources.Load<GameplaySettingsSO>(ResourcePath);
                if (_instance == null)
                {
                    Debug.LogError($"GameplaySettingsSO bulunamadı: Resources/{ResourcePath}");
                    _instance = CreateInstance<GameplaySettingsSO>();
                }
                _instance.Load();
                return _instance;
            }
        }

        // Domain reload kapalıyken statik önbellek ve asset'teki çalışma anı değeri bir sonraki Play'e taşınmasın.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            _instance = null;
            foreach (var settings in Resources.FindObjectsOfTypeAll<GameplaySettingsSO>())
            {
                settings._nodeAimMode = default;
                settings.Changed = null;
            }
        }

        /// <summary>Değiştirmek kaydeder ve <see cref="Changed"/> tetikler.</summary>
        public NodeAimMode NodeAimMode
        {
            get => _nodeAimMode;
            set
            {
                if (_nodeAimMode == value) return;
                _nodeAimMode = value;
                PlayerPrefs.SetInt(NodeAimModeKey, (int)value);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        public void Load()
        {
            NodeAimMode loaded = Parse(PlayerPrefs.GetInt(NodeAimModeKey, (int)NodeAimMode.Classic));
            if (loaded == _nodeAimMode) return;
            _nodeAimMode = loaded;
            Changed?.Invoke();
        }

        /// <summary>Kayıtlı sayıdan mod; tanınmayan değer Classic.</summary>
        public static NodeAimMode Parse(int stored) =>
            stored == (int)NodeAimMode.Auto ? NodeAimMode.Auto : NodeAimMode.Classic;
    }
}
