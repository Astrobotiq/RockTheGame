using UnityEngine;

namespace New_Scripts.Multiplayer.Ghost
{
    /// <summary>GhostWire.shader'ın <c>_Mode</c> değerleri.</summary>
    internal enum GhostWireMode
    {
        /// <summary>Siluet çizgisi, taç ve iç teller.</summary>
        Body,
        /// <summary>Kol çizgisi: kenarlar ve enine teller.</summary>
        Arm,
        /// <summary>El: yalnız siluet çizgisi.</summary>
        Hand,
        /// <summary>Düz renk (göz beyazı ve bebeği).</summary>
        Solid
    }

    /// <summary>Hayaletin kime ait olduğu; rengini ve görünüşünü belirler.</summary>
    public enum GhostRole
    {
        /// <summary>Multiplayer rakibi.</summary>
        Rival,
        /// <summary>Kendine karşı yarışın kayıt hayaleti.</summary>
        Recording,
        /// <summary>Öğretici odadaki hayalet ekranında oynayan tel kafes hayalet (docs/systems/ghost-screen.md).</summary>
        Screen
    }

    /// <summary>
    /// "Kâğıt kesik" hayaletin renkleri (docs/hayalet-kagit-kesik-plani.md). Kenar genişliği ve gölge burada değil,
    /// renderer asset'indeki PlayerOutlineFeature ayarında.
    /// </summary>
    [CreateAssetMenu(menuName = "Rock The Game/Multiplayer/Ghost Visual Settings", fileName = "GhostVisualSettings")]
    public sealed class GhostVisualSettingsSO : ScriptableObject
    {
        public const string ResourcePath = "Multiplayer/GhostVisualSettings";

        private static readonly int InkColorId = Shader.PropertyToID("_InkColor");
        private static readonly int ModeId = Shader.PropertyToID("_Mode");
        private static readonly int WireColorId = Shader.PropertyToID("_WireColor");
        private static readonly int FillColorId = Shader.PropertyToID("_FillColor");
        private static readonly int InnerAlphaId = Shader.PropertyToID("_InnerAlpha");
        private static readonly int CrownWireId = Shader.PropertyToID("_CrownWire");
        private static readonly int CrownSpentId = Shader.PropertyToID("_CrownSpent");
        private static readonly int CrownToleranceId = Shader.PropertyToID("_CrownTolerance");
        private static readonly int[] CrownColorIds =
        {
            Shader.PropertyToID("_CrownColor1"), Shader.PropertyToID("_CrownColor2"), Shader.PropertyToID("_CrownColor3")
        };

        [Tooltip("Sprites/Custom/GhostInk. Shader.Find build'de bulamayabilir; referans burada tutulur.")]
        public Shader inkShader;

        public Color recordingInk = new Color32(0x3a, 0x37, 0x46, 0xff);
        public Color rivalInk = new Color32(0x18, 0xa3, 0xc8, 0xff);
        [Tooltip("Göz beyazı")]
        public Color paper = new Color32(0xff, 0xf8, 0xe6, 0xff);

        [Tooltip("İz ve tozun görünürlüğü")]
        [Range(0f, 1f)] public float effectAlpha = 0.55f;
        [Tooltip("İz genişliği ve toz boyu, oyuncununkine oranı")]
        [Range(0.1f, 1.5f)] public float effectSize = 0.75f;
        [Tooltip("İz ve toz ömrü, oyuncununkine oranı")]
        [Range(0.1f, 1.5f)] public float effectLife = 0.65f;
        [Tooltip("Sprites/Custom/GhostEffect: tek renk iz ve toz")]
        public Shader effectShader;

        [Tooltip("Gövde sprite'ında taç sayılan renkler (PlayerColorController'daki hedeflerle aynı)")]
        public Color crownColor1 = new Color(1f, 1f, 0.345f);
        public Color crownColor2 = new Color(0.843f, 0.737f, 0.090f);
        public Color crownColor3 = new Color(0.722f, 0.624f, 0.063f);
        [Range(0f, 1f)] public float crownTolerance = 0.225f;

        [Header("Kayıt hayaleti işareti (kronometre diski, KR7)")]
        [Tooltip("İşaretin kâğıt kenarı ve ibreleri (onaylı kâğıt rengi)")]
        public Color markerPaper = new Color32(0xf1, 0xe6, 0xc7, 0xff);
        [Tooltip("İşaretin sağ-alt gölgesi")]
        public Color markerShadow = new Color32(0x14, 0x0c, 0x1c, 0x4d);
        [Tooltip("1 doku pikseli = 1 CRT pikseli; ortho >= 12 kamerada ~15 piksel/birim")]
        public float markerPixelsPerUnit = 15f;
        [Tooltip("İşaretin hayalet sprite sınırından boşluğu (CRT pikseli)")]
        public int markerGapPixels = 2;
        [Tooltip("Bob her bu kadar saniyede 1 piksel yukarı/aşağı adımlar")]
        public float markerBobSeconds = 0.6f;
        [Tooltip("Görününce pop girişinin süresi")]
        public float markerPopSeconds = 0.22f;

        [Tooltip("Kâğıt kenarın rendering layer biti (GhostOutline = 4); renderer asset'indeki hayalet feature'ıyla aynı")]
        public uint outlineRenderingLayer = 4;

        [Header("Hayalet ekranı: tel kafes (HE3)")]
        [Tooltip("Sprites/Custom/GhostWire")]
        public Shader wireShader;
        public Color wire = new Color32(0x62, 0xff, 0x9a, 0xff);
        [Tooltip("Telin içindeki dolgu ve göz bebeği (ekran zemini)")]
        public Color wireFill = new Color32(0x04, 0x10, 0x0c, 0xff);
        public Color wireCrown = new Color32(0xff, 0xc8, 0x3d, 0xff);
        public Color wireCrownSpent = new Color32(0x6f, 0x8f, 0x80, 0xff);
        [Tooltip("Gövdenin iç telleri ve kolun enine telleri; siluet çizgisi hep tam parlak")]
        [Range(0f, 1f)] public float wireInnerAlpha = 0.55f;
        [Tooltip("Ekran nesnelerinin rendering layer biti (GhostScreen = 8)")]
        public uint screenRenderingLayer = 8;

        public static GhostVisualSettingsSO Load() => Resources.Load<GhostVisualSettingsSO>(ResourcePath);

        public Color Ink(GhostRole role) =>
            role == GhostRole.Screen ? wireFill : role == GhostRole.Recording ? recordingInk : rivalInk;

        /// <summary>Hayaletin parçalarının girdiği rendering layer biti: kâğıt kenar ya da hayalet ekranı.</summary>
        public uint RenderingLayer(GhostRole role) => role == GhostRole.Screen ? screenRenderingLayer : outlineRenderingLayer;

        /// <summary>Tel kafes materyali (GhostWire.shader). Sahibi yok edince materyali de yok eder.</summary>
        internal Material CreateWireMaterial(GhostWireMode mode, Color color)
        {
            var material = new Material(wireShader) { name = "GhostWire", hideFlags = HideFlags.DontSave };
            material.SetFloat(ModeId, (float)mode);
            material.SetColor(WireColorId, color);
            material.SetColor(FillColorId, wireFill);
            material.SetFloat(InnerAlphaId, wireInnerAlpha);
            return material;
        }

        /// <summary>Tel gövde: taç pikselleri taç renginde, <c>_Blend</c> ile hakkı bitmiş renge kayar.</summary>
        internal Material CreateWireBodyMaterial()
        {
            var material = CreateWireMaterial(GhostWireMode.Body, wire);
            SetCrownMask(material);
            material.SetColor(CrownWireId, wireCrown);
            material.SetColor(CrownSpentId, wireCrownSpent);
            return material;
        }

        /// <summary>Tek düz renk materyali. Sahibi yok edince materyali de yok eder.</summary>
        public Material CreateMaterial(Color color)
        {
            var material = new Material(inkShader) { name = "GhostInk", hideFlags = HideFlags.DontSave };
            material.SetColor(InkColorId, color);
            return material;
        }

        /// <summary>Tek renk iz ya da toz materyali; dokusuz iz için <paramref name="texture"/> boş. Sahibi yok edince materyali de yok eder.</summary>
        public Material CreateEffectMaterial(GhostRole role, Texture texture = null)
        {
            var material = new Material(effectShader) { name = "GhostEffect", hideFlags = HideFlags.DontSave };
            Color ink = Ink(role);
            ink.a = effectAlpha;
            material.SetColor(InkColorId, ink);
            if (texture != null) material.mainTexture = texture;
            return material;
        }

        /// <summary>Gövde materyali: mürekkep, taç sarı (<c>_Blend</c> ile mürekkebe kayar).</summary>
        public Material CreateBodyMaterial(GhostRole role)
        {
            var material = CreateMaterial(Ink(role));
            SetCrownMask(material);
            return material;
        }

        private void SetCrownMask(Material material)
        {
            material.SetColor(CrownColorIds[0], crownColor1);
            material.SetColor(CrownColorIds[1], crownColor2);
            material.SetColor(CrownColorIds[2], crownColor3);
            material.SetFloat(CrownToleranceId, crownTolerance);
        }
    }
}
