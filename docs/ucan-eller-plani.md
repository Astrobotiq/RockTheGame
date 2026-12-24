# Uçan eller planı (UE1–UE5)

Barda'nın boştaki kolları kalkar; eller gövdenin iki yanında süzülür. Kanca atınca bugünkü kalın kol ve büyük yumruk
aynen gelir. **Yalnız görünüm:** hareket, girdi, nişan, kanca ve sapan kuralları değişmez.

Neden: büyük ve sarkık kollar yeni gövde animasyonlarını örtüyor. Maketteki ölçüm (kolun, karakterin görünen alanındaki
payı): bugün durmada %56, koşuda %48; yeni hâlde %25 ve %21.

Maketler: `ui-research/kollar/el-cozunurlugu.html` (güncel), `ui-research/kollar/ucan-eller.html` (bütün hareketler).

## Kararlar

| Konu | Karar | Kimin |
|---|---|---|
| Tasarım | C "Uçan eller", kullanıcının kendi el seti | kullanıcı, 2026-12-24 |
| CRT | 720×540 (`Global Volume Profile.asset`), deneme; oyunda henüz görülmedi | kullanıcı, 2026-12-24 |
| El boyu ve çözünürlük | 17 px (0,71 birim), 2 kat piksel (48 PPU) | bu planla onaya sunuldu |
| İnce kol | nişanda, duvarda ve animasyon pozunda görünür; boşta yok | bu planla onaya sunuldu |
| Kancada büyük kol ve yumruk kalır | menzil ve gerilim okunsun | öneri |
| Yıldız alınca başparmak | bu planda yok, ayrı iş | açık |

## Sprite'lar

Hazır dosyalar: `docs/ui-research/kollar/el-sprite/` (üreten betik yanında, `el-uret.py`; kaynak
`tools/capsule-studio-v2/kaynak/eller-chatgpt.webp`). Parmaklar sağa, başparmak yukarı bakar.

`Assets/Sprites/Arm/` altına yalnız kullanılanlar kopyalanır: `El_Acik_Dis`, `El_Acik_Ic`, `El_Yumruk_Dis`, `El_Duz_Dis`,
`El_Duz_Ic`, `El_Isaret_Dis`, `El_Tutus_Dis`, `El_Yumruk_Buyuk`.

İçe aktarma: PPU **48**, point filtre, sıkıştırma yok, mipmap yok, Single. Pivot küçük ellerde **orta (0.5, 0.5)**,
`El_Yumruk_Buyuk`'ta **bilek (0.115, 0.5)**: bugünkü yumruk node'a böyle oturuyor. Eski `Glove_*` dosyaları silinmez
(mod seçim ekranı kullanıyor).

## El nerede durur

Ölçüler gövde merkezinden, birim; yan = kolun tarafı (−1/+1). Dikey değerler yerçekimi uzayında, ters yerçekiminde
aynalanır. Hepsi `ArmVisualSettingsSO` alanıdır ve başlangıç değeridir.

| Durum | Yer | El | Parmak yönü | Sıra | İnce kol |
|---|---|---|---|---|---|
| Durma | x = yan × 0,88; y = −0,08 + sin(4t + yan) × 0,07 | Düz dış | aşağı | gövde arkası | yok |
| Koşu | x = yan × (0,96 + 0,10 sin φ); y = 0,04 + 0,08 sin(2φ + yan) | Yumruk dış | koşu yönü | gövde arkası | yok |
| Yükselme | x = yan × 0,88; y = −0,29 | Düz dış | aşağı | gövde arkası | yok |
| Düşme | x = yan × 0,92; y = 0,38 | Açık iç | yukarı | gövde arkası | yok |
| Nişan | merkez + (0; 0,29) + yön × 1,0 | İşaret dış | nişan yönü | gövde önü | var |
| Tırmanma | x = duvar × 0,56; y −0,21 ile 1,21 arasında, bugünkü sıralı tutunma | tutarken Tutuş dış, uzanırken Açık dış | yukarı | gövde önü | var |
| Duvarda kayma | x = duvar × 0,56; y = bugünkü `WallSlideHandY` | Düz dış | yukarı | gövde önü | var |
| Animasyon pozu | `ArmClipPoses` | aşağıda | aşağıda | önü (istisna: `Behind`) | var |
| Kanca, sapan | bugünkü gibi | Büyük yumruk | bugünkü gibi | bugünkü gibi | bugünkü kalın kol |

- **φ (koşu fazı)** gidilen yatay yoldan gelir: 8,6 birimde bir tur (8 kare, 12 fps, 12,857 hız). Böylece hayalet için
  mesaja alan eklenmez. Koşu sayılır: yerde ve |yatay hız| > 0,5 (`BardaControllerBuilder.RunSpeed` ile aynı eşik).
- **Başparmak gövdeye bakar** (bugünkü `flipY` kuralı). Makette durmada sağ elin başparmağı dışa bakıyordu; oyunda düzelir.
  Koşuda başparmak yukarıdadır.
- **Yay:** `HandStiffness` 220 → 260, `HandDamping` 12 → 20.
- **Gövdeyi izleme:** yaydan önce el, gövdenin o karedeki yer değişiminin %86'sı kadar taşınır (`FollowShare` 0,86;
  duvarda ve nişanda 1). Yoksa eller koşuda çok geride kalır. Işınlanma eşiği (`ShouldSnap`) taşımadan **önce** bakılır;
  `_snapped` karesinde taşıma yapılmaz.
- **Assisted ipucu** (`AutoAimHintAmount`) aynen kalır, el hedefe çekilir, kol çizilmez.
- **Gövde arkası:** elin sırası prefab'daki değerin 2 altı (1 → −1). Hayalette kendi kaydırmasıyla aynı fark.

## Kolun görünmesi

Tek değer `_grip` (0–1): kancada 0,08 sn'de 1'e, bırakınca 0,16 sn'de 0'a gider.

- Omuz ve el genişliği, taban ile bugünkü 0,20 / 0,34 arasında `_grip` ile karışır. Taban: ince kol varsa 0,11 / 0,13,
  yoksa 0. Yumru (`UpdateWidth`) bu sonucun üstüne eklenir; taban 0 iken eklenmez.
- Genişlik 0,04'ün altındaysa çizgi ve kontur kapatılır. `SetShown(false)` her zaman kazanır. `SetPositions` çizgi
  kapalıyken de çağrılır: PlayMode testleri omzu `GetPosition(0)`'dan okuyor.
- Büyük yumruk `_grip` > 0,3 iken gösterilir; ölçeği 0,65'ten (küçük elin boyu) 1'e gider. `Punch` bunun üstüne çarpılır.
- `UpdateWidth` bugün yumru yokken eğriyi yeniden yazmıyor; `_grip` değişirken yazmalı. Anahtarlar yerinde güncellenir,
  her karede bellek ayrılmaz.
- Süpürme izi, halftone yük ve gerilim yalnız kancada çalıştığı için değişmez.

## Animasyon pozları

`ArmClipHandPose.Position` anlam değiştirir: **bilek → elin ortası**. Mevcut kareler bir kez dönüştürülür (asset'e
yazılır, çalışırken formül yok):

`yeni = omuz + 0,74 × (eski + 11 px × yön − omuz)`

Omuz: ön (40, 18), arka (25, 18). Yön: `WallFlat` ve `WallGrip` için yukarı, diğerlerinde omuzdan eski noktaya.
Dönüşüm iki kez çalışmamalı; betik asset'in git'teki hâlinden okur. `None` kareler değişmez.

`duvari-itme` formülle değil elle yazılır: ön el (39, 13), arka el (39, 43) ve arka elde yeni alan **`Behind` = true**
(gövdenin arkasında). Üçüncü ve yedinci karedeki 1 px esneme kalır.

El biçimleri: `Free` ve `Ground` → el gövde merkezinden 0,5 birimden yüksekteyse Açık iç, değilse Düz dış, parmak omuzdan
ele doğru (`Ground` yatay kalır); `WallFlat` → Düz iç; `WallGrip` → Tutuş dış; `Fist` → Yumruk dış.

## Görevler

Her görev derlenir, ilgili testleri geçer ve kendi commit'idir.

1. **UE1 #code: el sprite'ları ve ayar alanları.** Sprite'ları kopyala ve içe aktar; ayarlara yeni sprite ve sayı alanlarını
   ekle. Oyunda görünüm değişmez.
2. **UE2 #code: süzülen eller ve kol görünürlüğü.** Hedefler saf fonksiyon olarak `ArmShapeMath`'e (EditMode testiyle),
   sonra `ArmVisual.Draw`. `ShoulderLean`, `BodyWidth` ve kanca yolu aynı kalır. Kullanılmayan kalan `GroundDragTarget`,
   `IdleHandTarget`, testleri ve ayarları (`IdleSpread`, `GroundHandHeight`, `GroundTrail`, `IdleDrop`, `DroopTrail`)
   silinir. `IdleReach` kalır (`ShouldSnap`, `BowForLength`, ipucu).
3. **UE3 #code: animasyon pozları.** `Behind` alanı, dönüşüm, `duvari-itme`. Sekiz klip `ArmPosePreview` ile PNG'ye çizilip
   sağa, sola ve ters yerçekiminde bakılır.
4. **UE4 #code: hayalet ve belgeler.** Rakip, kayıt ve ekran hayaletinde el sırası, ince kol, gizlenme. `grapple.md`,
   `movement-core.md` güncellenir; `feel-notlari.md`'ye eski ve yeni değerler yazılır.
5. **UE5 #test: gözle ve gamepad testi.** Aşağıdaki liste.

UE2 ile UE3 arasında animasyon pozlarındaki eller yanlış yerde durur; ikisi arka arkaya yapılmalı.

## Değişmesi beklenen testler

Bunlar eski görünümü denetliyor; beklenen değer değişir, kural silinmez:

- `GhostViewTests.RealPlayer_HookedArm_…`: "boştaki kol da görünür" → boştaki **el** görünür, kol çizgisi kapalı.
- `ArmClipPoseTests.HandShapes_UseExistingSprites` (yeni sprite'lar), `WallClip_ReplacesWallHandTarget`, sprite'sız karede
  "eski davranış" testi.
- `ArmShapeMathTests`: silinen iki fonksiyonun testleri.

Aynen geçmeli: kanca önceliği ve uzanma, giriş karışımı, `ToWorld` aynalama, omuz testleri
(`BardaAnimationRulesTests`), `MovingNodeRulesTests`, hayalet kontur sayısı (13). UE4 sonunda bütün PlayMode takımı.

## Yeni testler

Durma, koşu, yükselme, düşme hedefleri ve ters yerçekimi aynası; sol/sağ simetri; boşta çizgi kapalı, nişanda ince, kancada
bugünkü genişlik; bırakınca 0,16 sn sonra kapalı; `SetShown(false)` hepsini kapatır; ışınlanmada el sürüklenmez.

## Riskler

- **Sapan hakkı rengi:** hak bitince kol çizgileri ve pelerin petrol mavisine dönüyor. Boşta kol olmayınca bu bilgiyi yalnız
  pelerin taşır. UE5'te bakılır; yetmezse ayrı görev.
- **Yön okuma:** eller gövdeden ayrı; kalabalık zeminde ayırt edilmeleri kontura bağlı, kontur da 720×540'ta inceldi.
- **Mod seçim ekranı** (`ModeDemoStage`) kendi kolunu çizer, eski eldivende kalır. Kapsam dışı.

## UE5'te bakılacaklar

- Eller koşuda ve dash'te gövdeyle birlikte mi, geride mi kalıyor; durmadaki salınım rahatsız ediyor mu.
- 720×540 CRT'de pozlar seçiliyor mu, konturlar yeterli mi.
- Kanca atınca küçük elden büyük yumruğa geçiş ve bırakınca kaybolan kol sert mi.
- İnce kol nişanda işe yarıyor mu, yoksa kapatılsın mı.
- Sapan hakkının bittiği yalnız pelerinden anlaşılıyor mu.
- Sola bakış, ters yerçekimi, duvar, sekiz animasyon pozu, hayalet.
