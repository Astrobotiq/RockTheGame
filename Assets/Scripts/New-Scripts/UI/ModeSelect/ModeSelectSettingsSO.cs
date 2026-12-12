using UnityEngine;
using UnityEngine.Video;

namespace New_Scripts.UI.ModeSelect
{
    /// <summary>
    /// Mod seçim ekranının metinleri, pozları ve süreleri (<c>Resources/UI/ModeSelectSettings</c>). Uzunluklar 1920x1080
    /// canvas birimi; değerler başlangıç tahmini, gamepad ile ayarlanır (docs/systems/ui-motion.md).
    /// </summary>
    [CreateAssetMenu(menuName = "Rock The Game/UI/Mode Select Settings", fileName = "ModeSelectSettings")]
    public sealed class ModeSelectSettingsSO : ScriptableObject
    {
        public const string ResourcePath = "UI/ModeSelectSettings";

        [field: Header("Metin")]
        [field: SerializeField] public string Title { get; private set; } = "how do you\nwant to aim?";
        [field: SerializeField] public string Subtitle { get; private set; } = "you can pick again every time you start";
        [field: SerializeField] public string NormalName { get; private set; } = "normal";
        [field: SerializeField] public string AssistedName { get; private set; } = "assisted";
        [field: SerializeField] public string NormalDescription { get; private set; } = "aim with the stick. full control.";
        [field: SerializeField] public string AssistedDescription { get; private set; } =
            "nearby nodes are picked for you. just pull the trigger.";

        [field: Header("Klipler")]
        [field: Tooltip("Oyundan kayıt (menü: Rock The Game/Mod seçim kliplerini kaydet).")]
        [field: SerializeField] public VideoClip NormalClip { get; private set; }
        [field: SerializeField] public VideoClip AssistedClip { get; private set; }

        [field: Header("Seçili levha")]
        [field: SerializeField] public float SelectedLift { get; private set; } = 20f;
        [field: SerializeField] public float SelectedScale { get; private set; } = 1.06f;
        [field: SerializeField] public float UnselectedScale { get; private set; } = 0.95f;
        [field: SerializeField] public float SelectedTilt { get; private set; } = 1.5f;
        [field: SerializeField, Range(0f, 1f)] public float UnselectedAlpha { get; private set; } = 0.7f;
        [field: SerializeField] public float ShadowOffset { get; private set; } = 12f;
        [field: SerializeField] public float SelectedShadowOffset { get; private set; } = 22f;

        [field: Header("Yay")]
        [field: SerializeField] public float SpringStiffness { get; private set; } = 320f;
        [field: SerializeField] public float SpringDamping { get; private set; } = 20f;
        [field: Tooltip("Seçim değişince gölgenin \"çakılma\" itmesi.")]
        [field: SerializeField] public float ShadowKick { get; private set; } = 9f;

        [field: Header("Süreler (sn)")]
        [field: Tooltip("Girişte gezinme ve onayın kilitli kaldığı süre (≤ 0.6).")]
        [field: SerializeField] public float EntranceLock { get; private set; } = 0.5f;
        [field: SerializeField] public float EntranceStagger { get; private set; } = 0.07f;
        [field: Tooltip("Onaydan sonra damganın ekranda kaldığı süre.")]
        [field: SerializeField] public float StampHold { get; private set; } = 0.35f;
        [field: SerializeField] public float ExitFade { get; private set; } = 0.18f;

        public static ModeSelectSettingsSO Load()
        {
            var settings = Resources.Load<ModeSelectSettingsSO>(ResourcePath);
            return settings != null ? settings : CreateInstance<ModeSelectSettingsSO>();
        }
    }
}
