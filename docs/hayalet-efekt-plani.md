# Hayalet toz ve izleri: tek renk "Önerilen" (HZ1–HZ5)

Karar tarihi: 2026-12-24. Mockup: Efekt Stüdyosu → **Hayalet** düğmesi → "Önerilen" (`efekt-studyosu.cmd`).
Durum: **HZ1–HZ3 kodda (2026-12-25), Play Mode'da bakılmadı; HZ4 testleri geçti, HZ5 bekliyor.** Kapsam: multiplayer rakibi ve kayıt hayaleti (ikisi de `GhostView`).
Oyuncunun efektleri: [`efekt-studyosu-design`](superpowers/specs/2026-12-24-efekt-studyosu-design.md).

## Niyet

Hayalet bugün oyuncunun eski üç tozunu, eski `TrailRenderer` izini ve dash kopyalarını çiziyor. Yenisi oyuncunun yeni
efektlerinin **gölgesi** olacak: şekil aynı (hareket şeklinden tanınsın), renk tek, daha silik (göz oyuncuda kalsın).

## Görünüş

| | Değer | Nerede |
|---|---|---|
| Renk | Hayaletin mürekkebi: rakip `#18a3c8`, kayıt `#3a3746` | `GhostVisualSettings` (var) |
| Görünürlük | 0,55 | `effectAlpha` (var) |
| Boy | 0,75 (iz genişliği ve toz boyu) | `effectSize` (yeni) |
| Süre | 0,65 | `effectLife` (yeni) |
| Mürekkep çizgi | Çizilmez, yerinde boşluk kalır | |
| Gövde kopyaları | Yok | |
| Çizim sırası | Oyuncunun bütün efektlerinin ve hayaletin gövdesinin arkasında | `SortingOrderOffset` |

Şekil, süre ve genişlik oyuncunun `PlayerEffectSettings`'inden okunur ve bu oranlarla çarpılır. Oyuncunun izi
ayarlanınca hayaletinki de değişir; ikinci bir ayar takımı yok.

## Hangi efekt, hayalet nereden bilecek?

Ağ mesajı ve kayıt biçimi **değişmez**. Mesajda yalnız dash, salınım ve duvar durumları var; gerisi hareketten çıkarılır.

| Efekt | Nasıl anlaşılır | Güven |
|---|---|---|
| Koşu tozu | Yerde ve hızlı, `RunInterval` arayla | Kesin |
| Zıplama, iniş | Bugünkü `GhostDust` kuralı; son düşüş hızı `HardLandSpeed` üstündeyse sert iniş | Kesin / iyi |
| Dash patlaması ve izi | `IsDashing`, `DashCount`; yön ilk konum farkından | Kesin |
| Sallanma izi | `IsSwinging` | Kesin |
| Sapan patlaması ve kurdelesi | `SlingPoseDetector.Launching`; iz uçuşta hız `SlingshotSwapMinSpeed` altına inene kadar sürer | İyi |
| Hızlı düşüş izi | Düşüş hızı `MaxFall` × 1,02 üstünde, duvarda değil | Kesin |
| Launch pad izi | Yükseliş hızı `JumpSpeed` × 1,2 üstünde (dash, salınım ve sapan değilken) | Orta |
| Hyper izi | Dash'in hemen ardından havada, yatay hız dash hızı ile `SuperJumpH` arasındaki eşiğin üstünde; `MaxRun`'a inince ya da yerde biter | Orta |
| Duvar zıplaması | Duvardan kayarken ya da tırmanırken ayrılıp yükselme. Duvara tutunmadan yapılan görünmez | Orta |
| Sapanla çarpma | Uçuş süresi dolmadan hız düşmesi; yüzey gidişin baskın yönünden | Orta |

Çizilmeyenler:
- **Ani dönüş, kancayı bırakma, doğma:** yarışta bilgi vermiyor (mockup'taki karar).
- **Wallbounce:** hareketten güvenilir ayrılmıyor. Mockup'ta görünüyordu; ilk sürümde yok.
- **Spiral çıkışındaki fren süresi:** bilgisi gelmiyor, iz bırakınca biter.
- **Öğretici ekrandaki tel kafes hayalet:** bugün de efektsiz, öyle kalır.

## Teknik kararlar

1. **Tek ve düz saydamlık.** Saydam şeritler üst üste gelince koyulaşır (kurdele, fırça, izin üstüne binen eski iz).
   Yeni küçük bir shader stencil ile her pikseli bir kez boyar. Teller **üstten alta** çizilir; mürekkep kenar alfa 0 ile
   çizilip yalnız yerini kapatır, aradaki boşluk böyle oluşur. Renderer'da depth/stencil açık.
   *Risk:* projede stencil kullanan başka shader'lar var (halkalar, sıvı ışık pad'i). Değerlerin çakışmadığı HZ1'de ilk iş
   olarak denenir. Çakışırsa yedek: kesişimler biraz koyu kalır.
2. **Tozlarda çizgi boşluğu.** `GhostInk` dokunun yalnız alfasını kullanıyor; bulutların iç kıvrımı düz lekeye karışırdı.
   İz ve toz için ortak, ayrı shader (`GhostEffect`): mürekkep rengindeki piksel saydam olur. `GhostInk` değişmedi.
3. **`PaperTrail` yeniden kullanılır.** Yeni iz sınıfı yazılmaz; düz renk çizim seçeneği eklenir. Kâğıt izde tek şerit,
   kurdele ve fırçada bugünkü şekil. Oyuncunun çizimi değişmez.
4. **Toz havuzu ortaklaşır.** `PlayerVFXManager.Play` içindeki havuz küçük bir sınıfa taşınır, oyuncu ve hayalet kullanır.
   Hayaletin tozları da artık dünyada sabit durur (bugün hayaletle birlikte kayıyor).
5. **Hareketten iz seçme saf koddur** (`GhostEffectDetector`): Unity nesnesi istemez, EditMode'da sınanır.
6. **Kesinti:** ışınlanma, ölüm, oda gizleme ve ceza balonunda iz hemen silinir, haritanın öbür ucuna uzamaz.

## Adımlar

- **HZ1: Düz renk çizim.** Stencil denemesi, iz shader'ı, `GhostInk` çizgi boşluğu, `PaperTrail` düz seçeneği, iki ayar alanı.
  *Bitti:* site ile Unity yan yana (dash, sapan, hyper, bir toz); fark yalnız kenarlarda; oyuncunun izleri aynı.
  *Sonuç (2026-12-25):* stencil çalışıyor, yedeğe gerek kalmadı: `Assets/Shader/GhostEffect.shader` stencil'in 128 bitini
  kullanır, projedeki öbür shader'ların stencil'i varsayılanda yazmaz. `PaperTrailStyle.Flat(boy, süre)`,
  `GhostVisualSettingsSO.effectSize / effectLife / effectShader / CreateEffectMaterial`. Siteyle fark: izler %0,3–7,0
  (en çok hyper fırçasının ince kılları), sekiz toz %1,6–8,5; fark kenarlarda. Önizleme sahnesinde, post process açık kamerayla ölçüldü;
  Play Mode'da bakılmadı.
  *HZ3 için:* pikseli ilk çizen kazanır, bu yüzden tozların sıra numarası izinkinden **küçük** olmalı (önce çizilsin, izin önünde görünsün).
  Sitedeki kare anı adımın başıdır (`i / 12`).
- **HZ2: Hareketten efekt bulma.** `GhostEffectDetector` ve EditMode testleri: 20 Hz ve 30 Hz örneklerle her hareket kendi
  efektini verir; normal zıplama, dash çıkışı ve hızlı salınım yanlışlıkla hyper ya da pad sayılmaz.
- **HZ3: Hayalete bağlama.** `GhostDust` ve `GhostDashFx` yerine yeni efektler; ortak toz havuzu. Eski davranışı sınayan
  `GhostViewTests` testleri (soluk dash kopyaları, `TrailRenderer`, koşu tozu) yenisine göre değişir; **değişiklik onayına sunulur.**
  *Sonuç (2026-12-25):* bağlandı; test değişiklikleri kullanıcı onayıyla yapıldı. Kurallar `systems/multiplayer.md`'de.
- **HZ4: Doğrulama ve belgeler.** Hayalet EditMode testleri; `GhostParityTests`, `PlayerEffectTests` ve dash/sapan testleri
  (Play Mode, izinle). `systems/multiplayer.md`, `systems/movement-core.md` güncellenir.
  *Sonuç (2026-12-25):* EditMode 2100/2100. Play Mode: `PlayerEffectTests` 16/16, `DashRulesTests` 17/17,
  `SlingshotRulesTests` 13/13, `GhostScreenPlayTests` 3/3, `GhostParityTests` 13/14. Düşen: `sling-ground`, kayıt
  hayaletinde sapan gerilme pozu (`SlingGather`) hiç görünmedi. Gövde animasyonu HZ'de değişmedi.
  *Araştırma (2026-12-25):* rastlantısal (aynı senaryo sonra geçti). Test kaydı gerçek zamanlı oynatıyor; gerilme
  penceresi ~0,07 sn olduğundan tek bir ~0,1 sn'lik Editor takılması pozu atlatıyor. 100 ms takılma eklenince aynı
  düşüş tekrarlandı. İlk takılmanın kaynağı bilinmiyor; yeni efektler ölçülen koşuda kare başına en çok 4,6 ms.
  *Düzeltme:* testte kayıt oynatımı sabit kare süresiyle (1/60 sn) yürüyor; `GhostParityTests` 14/14.
- **HZ5: Gözle ve gamepad testi** (kullanıcı). Kayıt yarışında ve iki pencere MP'de: hareket izinden tanınıyor mu, hayalet
  önündeyken ve üst üste gelince kimin izi olduğu karışıyor mu, cyan iz mavi zeminde seçiliyor mu?

Sıra: HZ1 ve HZ2 birbirinden bağımsız, HZ3 ikisini de bekler.

## Dokunulmayacaklar

Sahneler, `Player.prefab`, ağ mesajı, kayıt dosyası, oyuncunun kendi efektleri, hayaletin gövdesi ve kâğıt kenarı.

`PlayerVFXManager`'daki eski üç toz, eski iz ve dash kopyaları HZ3'ten sonra kullanılmaz hâle gelir. Silmek
`Player.prefab`'ı değiştirir; bu planda yok, ayrıca sorulur.

## Başarısızlık sayılır (çalışsa bile)

- Hayaletin izi oyuncununkinin önüne geçer ya da onunla karışır.
- İzde kesişme lekeleri görünür ya da iz titrer.
- Yanlış efekt çıkar (normal koşuda hyper izi gibi). Emin olunamayan durumda **hiçbir şey çizmemek** doğrudur.
