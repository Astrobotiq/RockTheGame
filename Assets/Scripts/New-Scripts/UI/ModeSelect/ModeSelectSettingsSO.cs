using New_Scripts.Player;
using UnityEngine;
using UnityEngine.Video;

namespace New_Scripts.UI.ModeSelect
{
    /// <summary>
    /// Mod seçim ekranının metinleri, yerleri, görselleri ve süreleri (<c>Resources/UI/ModeSelectSettings</c>).
    /// Uzunluklar 1920x1080 canvas birimi, merkez (0, 0), y yukarı; değerler başlangıç tahmini, gamepad ile ayarlanır
    /// (docs/mod-ekrani-kumanda-plani.md, docs/systems/ui-motion.md).
    /// </summary>
    [CreateAssetMenu(menuName = "Rock The Game/UI/Mode Select Settings", fileName = "ModeSelectSettings")]
    public sealed class ModeSelectSettingsSO : ScriptableObject
    {
        public const string ResourcePath = "UI/ModeSelectSettings";

        [field: Header("Metin")]
        [field: SerializeField] public string Title { get; private set; } = "how do you\nwant to play?";
        [field: SerializeField] public string AimLabel { get; private set; } = "aim";
        [field: SerializeField] public string SwingLabel { get; private set; } = "swing";
        [field: SerializeField] public string NormalName { get; private set; } = "normal";
        [field: SerializeField] public string AssistedName { get; private set; } = "assisted";
        [field: SerializeField] public string EachArmName { get; private set; } = "each arm";
        [field: SerializeField] public string LeftStickName { get; private set; } = "left stick";
        [field: SerializeField] public string NormalDescription { get; private set; } = "aim with the stick. full control.";
        [field: SerializeField] public string AssistedDescription { get; private set; } =
            "nearby nodes are picked for you. just pull the trigger.";
        [field: SerializeField] public string EachArmDescription { get; private set; } = "each stick swings its own arm.";
        [field: SerializeField] public string LeftStickDescription { get; private set; } =
            "the left stick always swings, whichever arm holds on.";
        [field: SerializeField] public string Hint { get; private set; } = "A play · X try · B back";

        [field: Header("Denemede boştaki kol")]
        [field: Tooltip("Assisted hedefi simetrik node'larda yarım salınımda bir taraf değiştirir; kol sıçramasın diye yayla döner.")]
        [field: SerializeField] public float FreeArmStiffness { get; private set; } = 220f;
        [field: SerializeField] public float FreeArmDamping { get; private set; } = 26f;

        [field: Header("Yeni oyuncuya öneri")]
        [field: SerializeField] public string NewPlayerTag { get; private set; } = "new here?";
        [field: Tooltip("Levhanın merkezine göre etiketin yeri.")]
        [field: SerializeField] public Vector2 TagOffset { get; private set; } = new Vector2(78f, 54f);
        [field: SerializeField] public float TagTilt { get; private set; } = -6f;

        [field: Header("Deneme (X try)")]
        [field: Tooltip("Sarkacın pompası, yerçekimi ve hız sınırı oyunun değerleridir.")]
        [field: SerializeField] public PlayerStatsSO Stats { get; private set; }
        [field: SerializeField] public string TryNormalDescription { get; private set; } =
            "aim and pull the other trigger to grab. swing with the blue stick.";
        [field: SerializeField] public string TryAssistedDescription { get; private set; } =
            "the other trigger grabs the marked node. swing with the blue stick.";
        [field: SerializeField] public string TryHint { get; private set; } = "A play · B options";
        [field: Tooltip("Denemede disk ve kumandanın büyüme oranı.")]
        [field: SerializeField] public float TryGrow { get; private set; } = 0.06f;
        [field: Tooltip("Denemede soruların sola çekilme uzaklığı.")]
        [field: SerializeField] public float TryRetreat { get; private set; } = 40f;

        [field: Header("Yerler")]
        [field: Tooltip("Başlığın ilk satırının sol ucu (taban çizgisi).")]
        [field: SerializeField] public Vector2 TitlePosition { get; private set; } = new Vector2(-864f, 330f);
        [field: SerializeField] public float AimRowY { get; private set; } = 62f;
        [field: SerializeField] public float SwingRowY { get; private set; } = -222f;
        [field: SerializeField] public float FirstOptionX { get; private set; } = -718f;
        [field: SerializeField] public float OptionSpacing { get; private set; } = 292f;
        [field: SerializeField] public float CursorX { get; private set; } = -904f;
        [field: SerializeField] public float BeamX { get; private set; } = -208f;
        [field: SerializeField] public Vector2 StagePosition { get; private set; } = new Vector2(390f, 52f);
        [field: SerializeField] public Vector2 PadPosition { get; private set; } = new Vector2(390f, -302f);
        [field: SerializeField] public float PadScale { get; private set; } = 0.94f;
        [field: SerializeField] public Vector2 DescriptionPosition { get; private set; } = new Vector2(-864f, -436f);
        [field: Tooltip("Tuş ipucunun sağ ucu.")]
        [field: SerializeField] public Vector2 HintPosition { get; private set; } = new Vector2(935f, 462f);

        [field: Header("Seçim")]
        [field: SerializeField] public float SelectedScale { get; private set; } = 1f;
        [field: SerializeField] public float UnselectedScale { get; private set; } = 0.94f;
        [field: Tooltip("Odaktaki sorunun sağa kayması.")]
        [field: SerializeField] public float FocusShift { get; private set; } = 12f;
        [field: SerializeField] public float ShadowOffset { get; private set; } = 5f;
        [field: SerializeField] public float SelectedShadowOffset { get; private set; } = 9f;
        [field: SerializeField] public float FocusShadowOffset { get; private set; } = 16f;
        [field: Tooltip("Cevap değişince gölgenin \"çakılma\" hızı.")]
        [field: SerializeField] public float ShadowKick { get; private set; } = 330f;

        [field: Header("Yay")]
        [field: SerializeField] public float SpringStiffness { get; private set; } = 320f;
        [field: SerializeField] public float SpringDamping { get; private set; } = 20f;
        [field: SerializeField] public float EntranceStiffness { get; private set; } = 220f;
        [field: SerializeField] public float EntranceDamping { get; private set; } = 22f;

        [field: Header("Süreler (sn)")]
        [field: Tooltip("Girişte gezinme ve onayın kilitli kaldığı süre (≤ 0.6).")]
        [field: SerializeField] public float EntranceLock { get; private set; } = 0.5f;
        [field: Tooltip("Onaydan sonra seçilen levhaların yerinde kaldığı süre.")]
        [field: SerializeField] public float ConfirmHold { get; private set; } = 0.3f;
        [field: Tooltip("Parçaların ekrandan çıkış süresi.")]
        [field: SerializeField] public float ExitTime { get; private set; } = 0.28f;

        [field: Header("Kumanda")]
        [field: SerializeField] public Sprite PadBody { get; private set; }
        [field: SerializeField] public Sprite PadBodyBorder { get; private set; }
        [field: SerializeField] public Sprite PadTrigger { get; private set; }
        [field: SerializeField] public Sprite PadTriggerBorder { get; private set; }
        [field: Tooltip("Sallayan stick'in rengi.")]
        [field: SerializeField] public Color SwingColor { get; private set; } = new Color32(0x23, 0x43, 0xC8, 255);
        [field: SerializeField] public string SwingTag { get; private set; } = "swing";
        [field: SerializeField] public string AimTag { get; private set; } = "aim";
        [field: SerializeField] public string FreeTag { get; private set; } = "free";

        [field: Header("Sahne")]
        [field: Tooltip("Karakterin boşta kareleri (Sprites/Candy/Idle).")]
        [field: SerializeField] public Sprite[] BodyFrames { get; private set; }
        [field: SerializeField] public Sprite EyeBack { get; private set; }
        [field: SerializeField] public Sprite Eye { get; private set; }
        [field: SerializeField] public Sprite GloveOpen { get; private set; }
        [field: SerializeField] public Sprite GloveClosed { get; private set; }
        [field: SerializeField] public Color ArmColor { get; private set; } = new Color32(0xFF, 0x5A, 0x1F, 255);
        [field: Tooltip("Node halkaları, dıştan içe.")]
        [field: SerializeField] public Color[] NodeColors { get; private set; } =
        {
            new Color32(0xE4, 0x8A, 0x8A, 255), new Color32(0x2A, 0xA0, 0xA0, 255),
            new Color32(0xF3, 0xEC, 0xD0, 255), new Color32(0x8A, 0x8C, 0x1D, 255),
            new Color32(0xFC, 0xAE, 0x04, 255), new Color32(0xFC, 0x4A, 0x1A, 255),
            new Color32(0xFF, 0xE4, 0x5C, 255)
        };

        // Eski "iki levha" ekranının klipleri: ME5'te, yeni ekran onaylanınca silinecek.
        [field: Header("Klipler (kullanılmıyor)")]
        [field: SerializeField] public VideoClip NormalClip { get; private set; }
        [field: SerializeField] public VideoClip AssistedClip { get; private set; }

        public static ModeSelectSettingsSO Load()
        {
            var settings = Resources.Load<ModeSelectSettingsSO>(ResourcePath);
            return settings != null ? settings : CreateInstance<ModeSelectSettingsSO>();
        }
    }
}
