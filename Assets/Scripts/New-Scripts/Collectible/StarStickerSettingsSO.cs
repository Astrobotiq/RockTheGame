using UnityEngine;

namespace New_Scripts.Collectible
{
    /// <summary>
    /// Yıldız toplanabilirinin ayarları (docs/yildiz-toplanabilir-plani.md). Değerler başlangıç önerisi: görünüm ve his
    /// gamepad testiyle kullanıcı tarafından ayarlanır. Renkler ve kenar kalınlıkları <c>M_StarSticker</c> malzemesindedir.
    /// </summary>
    [CreateAssetMenu(fileName = "StarStickerSettings", menuName = "RockTheGame/Collectible/Star Sticker Settings")]
    public class StarStickerSettingsSO : ScriptableObject
    {
        [Header("Boyut ve süzülme")]
        [Tooltip("Folyo yıldızın dış yarıçapı (birim). Kâğıt kenarla toplam çap ≈ 1,6.")]
        public float starRadius = 0.667f;
        [Tooltip("Boşta yukarı-aşağı süzülme genliği (birim).")]
        public float bobAmplitude = 0.08f;
        [Tooltip("Süzülme hızı (tur/sn).")]
        public float bobSpeed = 0.5f;

        [Header("Parıltı (ekran hızı = dünya hızı − kamera hızı)")]
        [Range(0f, 1f)] public float shineIdle = 0.1f;
        [Tooltip("Birim/sn başına eklenen yoğunluk.")]
        public float shineGain = 0.3f;
        [Range(0f, 1f)] public float shineMax = 1f;
        [Tooltip("Parlarken yumuşatma zaman sabiti (sn).")]
        public float shineRiseTime = 0.1f;
        [Tooltip("Sakinleşirken yumuşatma zaman sabiti (sn).")]
        public float shineFallTime = 0.4f;
        [Tooltip("Bandın hız bileşenlerine göre kayması (tur / birim).")]
        public Vector2 phasePerVelocity = new Vector2(0.13f, 0.06f);
        public float phasePerSpeed = 0.03f;
        [Tooltip("Dururken bandın kendi kayması (tur/sn).")]
        public float phaseIdleDrift = 0.006f;
        [Tooltip("Bandın temel açısı (radyan).")]
        public float shineAngle = 0.9f;
        [Tooltip("Yatay ekran hızının açıyı en çok ne kadar eğdiği (radyan).")]
        public float shineTilt = 0.35f;

        [Header("Bulmaca")]
        [Tooltip("Yörüngedeki parçanın kendi etrafında dönüş hızı (derece/sn).")]
        public float orbitSpin = 90f;
        [Tooltip("Yuvaya yapışmadan önceki 'şap' ezilmesinin süresi (sn).")]
        public float snapDuration = 0.1f;
        public float snapSquash = 0.22f;
        [Tooltip("Parça silüeti, birleşme uçuşunun bu son oranında solup kaybolur.")]
        [Range(0.01f, 1f)] public float ghostFadePortion = 0.25f;
        [Tooltip("Birleşmeden sonra yıldızın üstünden geçen holo dalgası (sn).")]
        public float mergeSweep = 0.7f;

        [Header("Folyo izi (parça geri uçarken)")]
        [Tooltip("Sprite-Unlit malzemesi. Boşsa iz çizilmez.")]
        public Material trailMaterial;
        [Tooltip("İzin genişlik çarpanı; 0 = kapalı.")]
        public float trailSize = 1f;
        [Tooltip("İzin uzunluk ve sönme süresi çarpanı.")]
        public float trailLife = 1f;

        [Header("Kabaran kâğıt kenar (yıldız açılınca)")]
        [Tooltip("Kabarmanın gücü; 0 = kapalı.")]
        public float swellSize = 1f;
        [Tooltip("Kabarmanın süre çarpanı.")]
        public float swellLife = 1f;

        [Header("Toplama efekti")]
        public float popDuration = 0.15f;
        public float popScale = 1.35f;
        [Tooltip("RockTheGame/FairyFx malzemesi (yıldız şekli). Boşsa parıltı çizilmez.")]
        public Material fxSpark;
        [Tooltip("RockTheGame/FairyFx malzemesi (nokta şekli): HUD'a uçan iz.")]
        public Material fxDot;
        public int sparkCount = 6;
        public int pieceSparkCount = 3;
        public float sparkSpeed = 4f;
        public float sparkLife = 0.4f;
        public float sparkSize = 0.35f;
        [Tooltip("HUD'a uçan izin damla sayısı.")]
        public int hudMotes = 3;
        public float hudMoteTime = 0.5f;
        public float hudMoteStagger = 0.05f;
        public Color[] sparkColors =
        {
            Color.white,
            new Color32(0xBF, 0xEF, 0xFF, 0xFF),
            new Color32(0xFF, 0xC7, 0xF2, 0xFF),
            new Color32(0xFC, 0xAE, 0x04, 0xFF)
        };
    }
}
