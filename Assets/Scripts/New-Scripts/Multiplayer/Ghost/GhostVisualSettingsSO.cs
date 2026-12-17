using UnityEngine;

namespace New_Scripts.Multiplayer.Ghost
{
    /// <summary>Hayaletin kime ait olduğu; mürekkep rengini belirler.</summary>
    public enum GhostRole
    {
        /// <summary>Multiplayer rakibi.</summary>
        Rival,
        /// <summary>Kendine karşı yarışın kayıt hayaleti.</summary>
        Recording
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

        [Tooltip("Dash kopyaları, iz ve toz bu alfayla çarpılır (sönme eğrileri oyuncudan)")]
        [Range(0f, 1f)] public float effectAlpha = 0.55f;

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

        public static GhostVisualSettingsSO Load() => Resources.Load<GhostVisualSettingsSO>(ResourcePath);

        public Color Ink(GhostRole role) => role == GhostRole.Recording ? recordingInk : rivalInk;

        /// <summary>Tek düz renk materyali. Sahibi yok edince materyali de yok eder.</summary>
        public Material CreateMaterial(Color color)
        {
            var material = new Material(inkShader) { name = "GhostInk", hideFlags = HideFlags.DontSave };
            material.SetColor(InkColorId, color);
            return material;
        }

        /// <summary>Gövde materyali: mürekkep, taç sarı (<c>_Blend</c> ile mürekkebe kayar).</summary>
        public Material CreateBodyMaterial(GhostRole role)
        {
            var material = CreateMaterial(Ink(role));
            material.SetColor(CrownColorIds[0], crownColor1);
            material.SetColor(CrownColorIds[1], crownColor2);
            material.SetColor(CrownColorIds[2], crownColor3);
            material.SetFloat(CrownToleranceId, crownTolerance);
            return material;
        }
    }
}
