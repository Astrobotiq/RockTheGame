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

    /// <summary>Sallanırken hangi stick'in okunduğu (docs/sallanma-stick-secenegi-plani.md).</summary>
    public enum SwingStickMode
    {
        /// <summary>Ekranda "each arm": her kolun salınımı kendi stick'inde.</summary>
        EachArm,
        /// <summary>Ekranda "left stick": salınım hep sol stick'te.</summary>
        LeftStick
    }

    /// <summary>
    /// Oyuncunun seçtiği oynanış ayarları. Tek asset (<c>Resources/Settings/GameplaySettings</c>); çalışma anı değeri
    /// PlayerPrefs'ten okunur, asset'e yazılmaz.
    /// </summary>
    [CreateAssetMenu(fileName = "GameplaySettings", menuName = "Player/Gameplay Settings")]
    public class GameplaySettingsSO : ScriptableObject
    {
        public const string NodeAimModeKey = "Gameplay_NodeAimMode";
        public const string SwingStickModeKey = "Gameplay_SwingStickMode";
        /// <summary>Mod ekranı en az bir kez onaylandı (docs/mod-ekrani-kumanda-plani.md, ME9).</summary>
        public const string ModeConfirmedKey = "Gameplay_ModeConfirmed";
        public const string CameraShakeKey = "Gameplay_CameraShake";
        public const string CalmCameraKey = "Gameplay_CalmCamera";
        public const float DefaultCameraShake = 0.5f;
        private const string ResourcePath = "Settings/GameplaySettings";

        private static GameplaySettingsSO _instance;

        [NonSerialized] private NodeAimMode _nodeAimMode;

        [NonSerialized] private SwingStickMode _swingStickMode;

        [NonSerialized] private float _cameraShake = DefaultCameraShake;

        [NonSerialized] private bool _calmCamera;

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
                settings._swingStickMode = default;
                settings._cameraShake = DefaultCameraShake;
                settings._calmCamera = false;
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

        /// <summary>Değiştirmek kaydeder ve <see cref="Changed"/> tetikler.</summary>
        public SwingStickMode SwingStickMode
        {
            get => _swingStickMode;
            set
            {
                if (_swingStickMode == value) return;
                _swingStickMode = value;
                PlayerPrefs.SetInt(SwingStickModeKey, (int)value);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        /// <summary>Kamera sarsıntısı çarpanı, 0..1 (0 = kapalı). Değiştirmek kaydeder ve <see cref="Changed"/> tetikler.</summary>
        public float CameraShake
        {
            get => _cameraShake;
            set
            {
                value = ParseCameraShake(value);
                if (Mathf.Approximately(_cameraShake, value)) return;
                _cameraShake = value;
                PlayerPrefs.SetFloat(CameraShakeKey, value);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        /// <summary>Sakin kamera (öne bakışsız, pencereli takip). Değiştirmek kaydeder ve <see cref="Changed"/> tetikler.</summary>
        public bool CalmCamera
        {
            get => _calmCamera;
            set
            {
                if (_calmCamera == value) return;
                _calmCamera = value;
                PlayerPrefs.SetInt(CalmCameraKey, value ? 1 : 0);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        /// <summary>
        /// Oyuncu mod ekranından bir kez seçim yaptı mı. Ayar anahtarlarına bakmak yetmez: değeri değiştirmeden
        /// onaylamak onları yazmaz. Eskiden kayıtlı bir ayarı olan da seçmiş sayılır.
        /// </summary>
        public bool HasChosenMode => PlayerPrefs.HasKey(ModeConfirmedKey) || PlayerPrefs.HasKey(NodeAimModeKey) ||
                                     PlayerPrefs.HasKey(SwingStickModeKey);

        public void MarkModeChosen()
        {
            PlayerPrefs.SetInt(ModeConfirmedKey, 1);
            PlayerPrefs.Save();
        }

        public void Load()
        {
            NodeAimMode aim = Parse(PlayerPrefs.GetInt(NodeAimModeKey, (int)NodeAimMode.Classic));
            SwingStickMode swing = ParseSwingStick(PlayerPrefs.GetInt(SwingStickModeKey, (int)SwingStickMode.EachArm));
            float shake = ParseCameraShake(PlayerPrefs.GetFloat(CameraShakeKey, DefaultCameraShake));
            bool calm = PlayerPrefs.GetInt(CalmCameraKey, 0) == 1;
            if (aim == _nodeAimMode && swing == _swingStickMode && Mathf.Approximately(shake, _cameraShake)
                && calm == _calmCamera) return;
            _nodeAimMode = aim;
            _swingStickMode = swing;
            _cameraShake = shake;
            _calmCamera = calm;
            Changed?.Invoke();
        }

        /// <summary>0..1'e kırpılır; NaN varsayılana düşer.</summary>
        public static float ParseCameraShake(float stored) =>
            float.IsNaN(stored) ? DefaultCameraShake : Mathf.Clamp01(stored);

        /// <summary>Kayıtlı sayıdan mod; tanınmayan değer Classic.</summary>
        public static NodeAimMode Parse(int stored) =>
            stored == (int)NodeAimMode.Auto ? NodeAimMode.Auto : NodeAimMode.Classic;

        /// <summary>Kayıtlı sayıdan sallanma stick'i; tanınmayan değer EachArm.</summary>
        public static SwingStickMode ParseSwingStick(int stored) =>
            stored == (int)SwingStickMode.LeftStick ? SwingStickMode.LeftStick : SwingStickMode.EachArm;
    }
}
