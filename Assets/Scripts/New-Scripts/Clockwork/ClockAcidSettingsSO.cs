using New_Scripts.Audio;
using UnityEngine;
using UnityEngine.Audio;

namespace New_Scripts.Clockwork
{
    /// <summary>
    /// İnen saatin asite batışının ayarları (docs/saat-asit-batis-plani.md, Paket 1 + 2). Bütün saatler aynı asset'i
    /// kullanır. Değerler mockup'tan (docs/ui-research/saat-asit/batis-mockup.html) başlangıçtır; his kullanıcının kararı.
    /// </summary>
    [CreateAssetMenu(fileName = "ClockAcidSettings", menuName = "Clockwork/Clock Acid Settings")]
    public class ClockAcidSettingsSO : ScriptableObject
    {
        [Header("Giriş sıçraması (S2): güç iniş hızından")]
        [Tooltip("Bu hızda (birim/sn) ve altında taban güç.")]
        [Min(0f)] public float splashMinSpeed = 0.5f;
        [Tooltip("Bu hızda ve üstünde tam güç.")]
        [Min(0.01f)] public float splashMaxSpeed = 5f;
        [Range(0f, 1f)] public float splashFloor = 0.2f;

        [Header("Girişte sekme (T1)")]
        [Tooltip("Yüzeyde gecikme: inişin bu kadar saniyesi kadar geride kalır (tepe).")]
        [Min(0f)] public float bounceLag = 0.06f;
        [Tooltip("Gecikmenin tepe yaptığı an (sn).")]
        [Min(0.01f)] public float bounceLagTime = 0.15f;
        [Tooltip("Sekme genliği (piksel): taban güçte x, tam güçte y.")]
        public Vector2 bounceBobPx = new Vector2(1f, 3f);
        [Min(0f)] public float bounceBobFrequency = 22f;
        [Min(0f)] public float bounceBobDecay = 6f;
        public float pixelsPerUnit = 16f;

        [Header("Su çizgisi (S1)")]
        [Tooltip("Saatin silüetinin iki yanına eklenen pay (piksel).")]
        [Min(0f)] public float sinkPadPx = 3f;
        [Tooltip("Saatin genişliğinde yüzeyin çöktüğü derinlik (piksel).")]
        [Min(0f)] public float sinkDipPx = 2f;
        [Tooltip("Kenarlardaki menisküs dudağının yüksekliği (piksel).")]
        [Min(0f)] public float sinkLipPx = 1f;
        [Tooltip("Saatin çevresindeki köpük kalınlığı (piksel, normal köpüğe eklenir).")]
        [Min(0f)] public float sinkFoamPx = 2f;
        [Tooltip("Saatin çevresinde yoğun kaynamanın yarıçapı (piksel).")]
        [Min(0f)] public float sinkBoilRadiusPx = 24f;
        [Min(0.01f)] public float sinkFadeIn = 0.3f;
        [Tooltip("Saat tamamen batınca çizginin sönme süresi (sn).")]
        [Min(0.01f)] public float sinkFadeOut = 0.8f;

        [Header("Fokurdama (P1)")]
        public ParticleSystem fizzPrefab;
        [Tooltip("Bir aday kabarcık yuvasının aralığı (sn).")]
        [Min(0.005f)] public float fizzInterval = 0.04f;
        [Min(0)] public int fizzPerSlot = 3;
        [Tooltip("Batma oranı 0'dayken bir adayın çıkma olasılığı; oran 1'de hep çıkar.")]
        [Range(0f, 1f)] public float fizzMinChance = 0.25f;
        public Vector2 fizzLifetime = new Vector2(0.3f, 0.45f);
        [Tooltip("Yukarı hız (birim/sn).")]
        public Vector2 fizzSpeed = new Vector2(0.2f, 0.45f);
        public Color bubbleColor = new Color32(0x59, 0xE0, 0x47, 0xFF);
        public Color foamColor = new Color32(0xC7, 0xFF, 0x70, 0xFF);
        [Range(0f, 1f)] public float fizzFoamShare = 0.4f;

        [Header("Son glup (P3)")]
        [Min(0)] public int glupCount = 7;
        public Vector2 glupSpeed = new Vector2(0.8f, 1.5f);
        public Vector2 glupLifetime = new Vector2(0.35f, 0.6f);
        [Tooltip("Yüzeydeki kubbenin yüksekliği (piksel) ve süresi (sn).")]
        [Min(0f)] public float domePx = 4f;
        [Min(0.01f)] public float domeTime = 0.7f;

        [Header("Buhar (P2)")]
        public ParticleSystem steamPrefab;
        [Min(0.05f)] public float steamInterval = 0.7f;
        public Vector2 steamLifetime = new Vector2(1.5f, 2f);
        [Tooltip("Yukarı hız (birim/sn).")]
        public Vector2 steamSpeed = new Vector2(1.2f, 1.6f);
        [Tooltip("Başlangıç boyu (piksel).")]
        [Min(1f)] public float steamSizePx = 6f;

        [Header("Batarken yalpa (T2)")]
        [Range(0f, 10f)] public float swayDegrees = 2f;
        [Tooltip("Açısal hız (radyan/sn).")]
        [Min(0f)] public float swaySpeed = 1.6f;

        [Header("Aşınma (C1, Yenme)")]
        [Tooltip("Saatin Visual sprite'larına oyunda takılan materyal (ClockAcidCorrode shader). Boşsa aşınma yok.")]
        public Material corrodeMaterial;
        [Tooltip("Yüzeyin üstündeki aşınma bandının yüksekliği (piksel).")]
        [Min(1f)] public float corrodeBandPx = 16f;
        [Tooltip("Girişten sonra bandın tam güce varma süresi (sn).")]
        [Min(0.01f)] public float corrodeGrowTime = 0.6f;
        [Tooltip("Gürültü hücresi (piksel). 2 = iki piksellik kırıntılar.")]
        [Min(1f)] public float corrodeCellPx = 2f;
        public Color corrodeEdgeColor = new Color32(0xC7, 0xFF, 0x70, 0xFF);
        public Color corrodeTintColor = new Color32(0x1F, 0xBA, 0x29, 0xFF);

        [Header("Ses")]
        public AudioCuePlayEventChannelSO sfxChannel;
        [Tooltip("Asite giriş (plop + kısa cızırtı).")]
        public AudioCueSO plopCue;
        [Tooltip("Tamamen batınca.")]
        public AudioCueSO glupCue;
        [Tooltip("Batmış saat çalarken boğuk çalmanın üstüne binen kabarcıklar.")]
        public AudioCueSO bubbleCue;
        [Tooltip("Node yüzeyin altındayken tik ve çalma bu frekanstan (Hz) alçak geçirilir.")]
        [Range(100f, 5000f)] public float muffleCutoff = 600f;
        [Tooltip("Batmış saatin tik/çalma ses çarpanı (boğulunca biraz kısılır).")]
        [Range(0f, 2f)] public float muffleVolume = 0.8f;
        [Tooltip("Çalarken node yüzeyin altına inince (ya da çıkınca) boğuklaşmanın süresi (sn).")]
        [Min(0.01f)] public float muffleTransition = 0.25f;
        [Tooltip("Batarken çalan kesintisiz cızırtı döngüsü (A2).")]
        public AudioClip sizzleLoop;
        [Range(0f, 1f)] public float sizzleVolume = 0.35f;
        [Min(0.01f)] public float sizzleFadeOut = 0.5f;
        [Tooltip("Boğuk tik ve cızırtının çıktığı mixer grubu (SFX).")]
        public AudioMixerGroup mixerGroup;
        [Tooltip("Oyuncu bu uzaklıktan ötede giriş, glup ve cızırtıyı duymaz; saatin menzili içinde tam ses.")]
        [Min(0.1f)] public float silentDistance = 30f;

        private void OnValidate()
        {
            splashMaxSpeed = Mathf.Max(splashMinSpeed + 0.01f, splashMaxSpeed);
            pixelsPerUnit = Mathf.Max(1f, pixelsPerUnit);
        }
    }
}
