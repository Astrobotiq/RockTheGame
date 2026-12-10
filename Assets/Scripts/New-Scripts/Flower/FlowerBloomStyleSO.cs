using System;
using UnityEngine;

namespace New_Scripts.Flower
{
    /// <summary>İplik tacının bir halkası: şerit boyutları, yerleşimi ve kapalı/açık duruşu.</summary>
    [Serializable]
    public class FlowerCoronaRing
    {
        [Tooltip("Halkanın dönüklüğü, şerit adımının oranı (iç halka 0.5: dış halkayla dişlenir).")]
        [Range(0f, 1f)] public float phase;
        [Tooltip("Açıkken şerit boyu (petal boyu biriminde).")]
        [Min(0.02f)] public float length = 0.55f;
        [Tooltip("Şerit eni. Komşu şeritlerle birleşmesin: taban çevresi / şerit sayısından küçük olmalı.")]
        [Min(0.02f)] public float width = 0.14f;
        [Tooltip("Açıkken tabanın eksenden uzaklığı.")]
        [Min(0f)] public float baseRadius = 0.3f;
        [Tooltip("Açıkken yaprakların üstündeki yükseklik (kase biçimli yapraklar şeritleri örtmesin).")]
        [Min(0f)] public float baseHeight = 0.3f;
        [Range(-30f, 90f)] public float openPitchDeg = 20f;
        [Range(0f, 110f)] public float closedPitchDeg = 70f;
        [Tooltip("Boy boyunca eğrilik, açıkken / kapalıyken (radyan / boy birimi).")]
        public float openCurl = 0.4f;
        public float closedCurl = 1.4f;
        [Header("Boya: boyuna üç bant (iç / boşluk / uç)")]
        public Color innerColor = new Color(0.898f, 0.914f, 1f, 1f);
        public Color gapColor = new Color(0.898f, 0.914f, 1f, 1f);
        public Color tipColor = new Color(0.188f, 0.216f, 0.471f, 1f);
        [Tooltip("İç bandın bittiği yer (şerit boyunun oranı). 1 = tüm şerit iç renk.")]
        [Range(0.05f, 1f)] public float band1 = 0.62f;
        [Tooltip("Boşluk bandının bittiği yer; band1'e eşitse boşluk bandı yok.")]
        [Range(0.05f, 1f)] public float band2 = 0.62f;
        [Tooltip("Uyarıda iç renk uyarı rengine kayar (mockup'ta iç halka).")]
            public bool warnTint;
    }

    /// <summary>
    /// Çiçeğin görünüm ve animasyon değerleri (şekil, yaylar, uyarı, iplik tacı, materyaller). Alan adları eski
    /// <see cref="FlowerBloom"/> alanlarıyla aynıdır (JsonUtility ile taşındı); <see cref="FlowerBloomStyleSO"/> içinde durur.
    /// </summary>
    [Serializable]
    public class FlowerBloomStyle
    {
        [Header("Açılma")]
        [Tooltip("Dış katman önce açılır; iç katmanın gecikmesi (açılma değerinin oranı).")]
        [Range(0f, 0.6f)] public float layerDelay = 0.25f;
        [Tooltip("Aynı katmanda altın oran sırasıyla yapraklar arası yayılma (açılma değerinin oranı).")]
        [Range(0f, 0.5f)] public float indexStagger = 0.15f;

        [Header("Yaprak gecikmesi (zaman)")]
        [Tooltip("Açılışta yapraklar altın oran sırasıyla 0..bu kadar saniye gecikmeyle açılır (açılma yayı yaprakları aynı anda açıyordu).")]
        [Range(0f, 0.3f)] public float petalOpenDelay = 0.12f;
        [Tooltip("Kapanışta yapraklar 0..bu kadar saniye gecikmeyle kapanır. Snap sert kalsın diye küçük tutulur.")]
        [Range(0f, 0.1f)] public float petalCloseDelay = 0.03f;

        [Header("Yaprak ucu (follow-through)")]
        [Tooltip("Yaprak ucunun eğriliği (_BaseCurl) ve yuvarlanması (_Roll) yaprağın kendisinden sonra, daha yavaş ve daha az sönümlü bir yayla gelir: gövde durduktan sonra uç biraz daha eğilip yerine oturur. 150/9 -> ζ≈0,37, ~%28 aşım, ~0,9 sn yerleşme.")]
        public float tipStiffness = 150f;
        public float tipDamping = 9f;
        [Tooltip("Uç yayı yapraktan ayrıştıkça (aşım, geri kalma) yaprağın eğimine eklenen titreşim (derece, fark başına). 0 = kapalı.")]
        [Range(0f, 40f)] public float pitchFlutterDeg = 14f;

        [Header("Snap darbesi")]
        [Tooltip("Kapanış anında bütün modelin ölçeği bu kadar ezilir (thud), sonra yayla geri seker. 0 = kapalı.")]
        [Range(0f, 0.3f)] public float thudDip = 0.1f;
        public float thudStiffness = 400f;
        public float thudDamping = 14f;
        [Tooltip("Nefes çek: uyarının son bu kadar saniyesinde çiçek snap'ten önce hafifçe açılıp gerilir (ters yönlü anticipation). Kapanışla aynı yöne gitmediği için snap daha sert okunur; ama 'daha açık = daha güvenli' okunabilir, A/B için windUpOpen = 0 kapatır.")]
        [Min(0f)] public float windUpTime = 0.12f;
        [Tooltip("Nefes çekmede açılma hedefine eklenen miktar ve modelin ek ölçeği. 0 = nefes çekme kapalı.")]
        [Range(0f, 0.4f)] public float windUpOpen = 0.15f;
        [Range(0f, 0.15f)] public float windUpScale = 0.04f;

        [Header("Yaylar")]
        [Tooltip("Açılış yayı. ζ = damping / (2·√stiffness): 180/14,8 -> ζ≈0,55, ~%12 aşım, ~0,5 sn yerleşme.")]
        public float openStiffness = 180f;
        public float openDamping = 14.8f;
        [Tooltip("Kapanış hamlesi (snap): sert ve az aşımlı. 900/48 -> ζ≈0,8, ~0,15 sn.")]
        public float closeStiffness = 900f;
        public float closeDamping = 48f;
        [Tooltip("Açılış başında yayın hedefi kısa süre bu (negatif) değere çekilir: çiçek bir an büzülür (anticipation). Gerçek dip ~yarısı kadardır (-0,2 -> ~-0,09, ölçekte ~%5).")]
        [Range(-0.3f, 0f)] public float anticipationDip = -0.2f;
        [Tooltip("Anticipation süresi (saniye). Sonra yay 1'e fırlar.")]
        [Range(0f, 0.2f)] public float anticipationTime = 0.12f;
        [Tooltip("Ortadaki nokta 'pop' yayı: 260/12 -> ζ≈0,37, belirgin aşım.")]
        public float popStiffness = 260f;
        public float popDamping = 12f;
        [Tooltip("Ortadaki nokta, açılma bu değeri geçince pop yapar.")]
        [Range(0f, 1f)] public float centerRevealAt = 0.45f;
        [Tooltip("Kapalıyken görünen tomurcuk çekirdeğinin boyu (açık merkeze oranla).")]
        [Range(0.3f, 1f)] public float budScale = 0.8f;

        [Header("Top-down hareket")]
        [Tooltip("Kapalıdan açığa çiçeğin kendi ekseninde dönüşü (derece). Açılırken çözülür, overshoot'ta ters yöne taşar.")]
        public float openTwist = 22f;
        [Tooltip("Merkez kulenin ölçeği (çekirdek yarıçapının oranı). Kule diski mockup'ta petal boyunun ~%14'ü; organ uçları diskin dışında durur.")]
        [Range(0.3f, 1.2f)] public float towerScale = 0.5f;
        [Tooltip("İplik tacı varken merkez kulenin yüksekliği: iplik şeritlerinin üstünde durur (organ uçları şeritleri örter). Taç yoksa 0.02.")]
        [Min(0f)] public float towerHeight = 0.5f;
        [Tooltip("Overshoot'ta (open > 1) her +1 için yaprakların ekstra yatma açısı (derece).")]
        public float overshootPitch = 24f;
        [Tooltip("Overshoot'ta her +1 için çiçeğin ekstra büyümesi.")]
        public float overshootScale = 0.5f;
        [Tooltip("Kapanış uyarısında yaprak uçları bu açıklığa kadar geri kıvrılır.")]
        [Range(0.4f, 1f)] public float warnCurlTarget = 0.6f;
        [Tooltip("Uyarıda titreme genliği (dünya birimi, ~px/100) ve frekans aralığı (Hz).")]
        public float trembleAmplitude = 0.025f;
        public Vector2 trembleHz = new Vector2(8f, 20f);
        [Tooltip("Uyarıda yapraklar sırayla katlanır (kalan süre yaprak sayısı olarak okunur, renksiz). Katlanan yaprağın ilerlemesi bu oranda düşer.")]
        [Range(0f, 0.8f)] public float warnFoldDepth = 0.35f;
        [Tooltip("Komşu yaprakların katlanma pencerelerinin üst üste binmesi (0 ardışık, 1 iki yaprak aralığı).")]
        [Range(0f, 1f)] public float warnFoldOverlap = 0.5f;
        [Tooltip("Uyarı başlarken çiçek bir an ürperir: açılma yayına ters yönde verilen hız (b/sn) ve ürpermenin süresi (sn).")]
        [Min(0f)] public float warnStartKick = 1.5f;
        [Min(0f)] public float warnBurstTime = 0.2f;
        [Tooltip("Ürpermede titreme genliği, uyarı titremesinin bu katı kadar eklenir (başta en çok, süre sonunda 0).")]
        [Min(0f)] public float warnBurstTremble = 1.5f;
        [Tooltip("Kapalıyken 'şimdi açılacak' ipucu: tomurcuk çekirdeği nabız atar (yaprak açılmaz). Nabzın en büyük şişmesi (çekirdek ölçeğinin oranı).")]
        [Range(0f, 1f)] public float hintPulse = 0.35f;
        [Tooltip("İpucu nabzı: başlangıç ve bitiş sıklığı (Hz). Açılışa yaklaştıkça sıklaşır ve büyür.")]
        public Vector2 hintHz = new Vector2(2f, 6f);

        [Header("Halo")]
        public float haloDuration = 0.35f;
        public float haloRadius = 1.7f;

        [Header("Şekil")]
        [Min(3)] public int petalCount = 5;
        [Range(1, 4)] public int layerCount = 1;
        [Min(0.05f)] public float coreRadius = 0.22f;
        [Min(0.05f)] public float petalLength = 0.95f;
        [Tooltip("Yaprak eni. Kâğıt çiçekte 5 geniş yaprak komşusuyla hafifçe örtüşür.")]
        [Min(0.05f)] public float petalWidth = 0.48f;
        [Tooltip("Elle kesim: her yaprağın boy, en ve uç yatıklığı kendi Seed'inden gelir (FlowerCutMath). Kapatınca yapraklar eşit olur.")]
        public bool handCut = true;
        [Tooltip("Her iç katmanın boy çarpanı.")]
        [Range(0.3f, 1f)] public float layerLengthScale = 0.65f;
        [Tooltip("Her iç katmanın en çarpanı.")]
        [Range(0.3f, 1.2f)] public float layerWidthScale = 0.92f;

        [Header("Kapalı hal (yumruk / rulo)")]
        [Tooltip("Yaprağın yataydan dikilme açısı (derece). 90 = dik.")]
        [Range(0f, 110f)] public float closedPitch = 50f;
        [Tooltip("Kapalıyken yaprağın tabandan dik kalan kısmı (0-1); ruloya bundan sonra başlar.")]
        [Range(0f, 0.9f)] public float closedStraight = 0.5f;
        [Tooltip("Kapalıyken yaprak tabanlarının eksenden uzaklığı (çekirdek yarıçapının oranı).")]
        [Range(0f, 1f)] public float closedBaseRadius = 0.5f;
        [Tooltip("Sarılı kısımdaki tur sayısı. Rulo çözülürken yarıçap sabit kalır, tur azalır.")]
        [Range(0.2f, 3f)] public float closedTurns = 1f;
        [Tooltip("Yaprağın eni boyunca sarılma açısı (radyan); kağıdı boyuna rulo yapmak.")]
        [Range(0f, 6f)] public float closedRoll = 2.4f;

        [Header("Açık hal")]
        [Tooltip("Yaprağın yataydan kalkma açısı (derece). 0 = düz yatık.")]
        [Range(-30f, 90f)] public float openPitch = 12f;
        [Tooltip("Her iç katman için eklenen dik açı (derece).")]
        public float innerPitchBonus = 8f;
        [Tooltip("Açıkken yaprağa verilen hafif kase kıvrımı (radyan, tüm boy boyunca).")]
        [Range(-1f, 2f)] public float openCurl = 0.55f;
        [Range(0f, 3f)] public float openRoll = 0.5f;

        [Header("Görünüm")]
        [Tooltip("Çiçeğin kameraya doğru eğilmesi (derece). 90 = tam ekrana bakar (top-down), 0 = yandan.")]
        [Range(0f, 90f)] public float viewTilt = 90f;
        [Tooltip("Çiçeğin tamamı kameradan bu kadar uzağa itilir (petal boyu birimiyle). Yapraklar derinlik yazdığı için " +
                 "kameraya doğru çıkan yaprak z = 0'daki oyuncu ve diğer sprite'ların önüne geçerdi; en öne çıkan yaprak bile " +
                 "arkada kalmalı. Kapalı hal en yükseği (~1 × petal boyu) verir.")]
        [Range(0f, 3f)] public float depthBehind = 1.25f;
        [Tooltip("Rulonun çözülürken geçiş yumuşaklığı (shader _Soft ile aynı değer).")]
        [Range(0.05f, 0.6f)] public float reachSoftness = 0.25f;
        public Mesh petalMesh;
        public Material petalMaterial;
        [Tooltip("Yaprağın kesim gölgesi (Flower/PetalShadow): aynı mesh'e ikinci materyal olarak çizilir. Boşsa gölge yok. " +
                 "Atandıktan sonra Rebuild gerekir.")]
        public Material petalShadowMaterial;
        public Material centerMaterial;
        public Material haloMaterial;
        public string sortingLayerName = "Default";
        public int baseSortingOrder;

        [Header("İplik tacı (pasiflora)")]
        [Tooltip("İplik tacı materyali (Flower/Corona). Boşsa taç yok. Atandıktan sonra Rebuild gerekir.")]
        public Material coronaMaterial;
        [Tooltip("İplik tacı gölgesi (Flower/CoronaShadow): aynı mesh'e ikinci materyal. Boşsa gölge yok.")]
        public Material coronaShadowMaterial;
        [Tooltip("Halka başına şerit sayısı. Değişince Rebuild gerekir.")]
        [Range(3, 16)] public int coronaStrips = 10;
        [Tooltip("Açılma değeri bu eşiği geçince taç açılmaya başlar (yapraklar önce açılır).")]
        [Range(0f, 0.9f)] public float coronaOpenStart = FlowerCoronaMath.DefaultOpenStart;
        [Tooltip("Uyarıda iç halkanın kayacağı renk.")]
        public Color coronaWarnColor = new Color(1f, 0.788f, 0.302f, 1f);
        [Tooltip("Dış halka: soluk taban bandı + koyu uç bandı (K4 mockup'ı, R = 4.5 birim = 1 nesne birimi).")]
        public FlowerCoronaRing coronaOuter = new FlowerCoronaRing
        {
            phase = 0f, length = 0.564f, width = 0.138f, baseRadius = 0.156f, baseHeight = 0.3f,
            openPitchDeg = 10f, closedPitchDeg = 70f, openCurl = 0.15f, closedCurl = 1.4f,
            innerColor = new Color(0.898f, 0.914f, 1f, 1f), gapColor = new Color(0.898f, 0.914f, 1f, 1f),
            tipColor = new Color(0.188f, 0.216f, 0.471f, 1f), band1 = 0.62f, band2 = 0.62f, warnTint = false
        };
        [Tooltip("İç halka: kısa, kobalt, dış halkayla dişli.")]
        public FlowerCoronaRing coronaInner = new FlowerCoronaRing
        {
            phase = 0.5f, length = 0.244f, width = 0.111f, baseRadius = 0.156f, baseHeight = 0.4f,
            openPitchDeg = 10f, closedPitchDeg = 75f, openCurl = 0.15f, closedCurl = 1.6f,
            innerColor = new Color(0.082f, 0.212f, 0.910f, 1f), gapColor = new Color(0.082f, 0.212f, 0.910f, 1f),
            tipColor = new Color(0.082f, 0.212f, 0.910f, 1f), band1 = 1f, band2 = 1f, warnTint = true
        };
    }

    /// <summary>
    /// Çiçek görünümü: aynı SO'yu kullanan bütün çiçekler aynı görünür. Level designer çiçekte yalnızca hangi görünümü
    /// kullanacağını seçer; şekil/animasyon ayarı sanatçının işidir. Şekil (yaprak/katman sayısı, materyaller, taç şeridi)
    /// değişince çiçeklerde Rebuild gerekir.
    /// </summary>
    [CreateAssetMenu(fileName = "FlowerStyle", menuName = "RockTheGame/Flower/Görünüm (Bloom Style)")]
    public class FlowerBloomStyleSO : ScriptableObject
    {
        public FlowerBloomStyle style = new FlowerBloomStyle();
    }
}
