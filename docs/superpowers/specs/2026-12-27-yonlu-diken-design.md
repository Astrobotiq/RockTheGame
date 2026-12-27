# Yönlü diken (spike path ve karo diken) — Tasarım

*2026-12-27 · Durum: tasarım onaylandı (kullanıcı, 2026-12-27); aynı gün karo dikenler de kapsama alındı (kullanıcı) · Kod yazılmadı · Mockup: `docs/ui-research/yonlu-diken/index.html`*

## 1. Niyet

Celeste'teki gibi: oyuncu dikenden **uzaklaşıyorsa** diken öldürmez. Bugün `DeathZone`, oyuncu öldürme alanına girdiği anda öldürüyor; hareket yönüne bakmıyor.

**Neden:** Oyuncu dikenden kaçarken kutusunun köşesi dikenin ucuna sürtünce gelen haksız ölümleri azaltmak (varsayım; kullanıcı itiraz etmedi). Ek kazanç: havada asılı tek yönlü diken, arkasından geçilen ama geri dönülemeyen bir kapı olur.

**Beklenen etki.** Mockup'taki sadeleştirilmiş simülasyon, her durumda 660 deneme (başlangıç yeri ve tuş zamanı değiştirilerek). Bunlar oyundaki ölüm oranı değildir; kanca, dash, sapan ve tırmanma simülasyonda yok. Ölçüler spike path'indir; karo diken simüle edilmedi.

| Durum | Bugün ölüm | Yeni kuralda ölüm |
|---|---|---|
| Temiz duvardan kayarken, alttaki dikene gelmeden açılmak | 293 | 140 |
| Duvar dikeninin altından yükselirken dışarı açılmak | 437 | 324 |
| Yanı dikenli bloktan yavaşça inmek | 558 | 333 |
| Havada asılı tek yönlü dikene arkasından girmek | 660 | 156 |
| Yerden zıplayıp zemin dikeninin kenarına sürtmek (ince diken) | 306 | 306 |

Son satır bilerek duruyor: zemin dikeninde kayda değer kazanç beklenmiyor.

## 2. Kapsam

**Hedefler**
- `SpikePath`: tek yönlü (dışa ya da içe) ve Duvar şeklindeki yollar.
- Karo dikenler: `Spike` Tilemap'indeki dört diken karosu. İki tür aynı kuralla davranır.
- Tek ayarla tamamen kapanabilmesi; kapalıyken davranışın bugünküyle aynı olması.
- **Kural yalnız ölüm eksiltir:** bugün öldürmeyen hiçbir temas öldürmeye başlamaz.

**Hedef olmayanlar**
- `Spike` Tilemap'ine boyanmış **zemin karoları** (`GymGround`): yönleri yok, her temasta öldürmeye devam eder.
- Karo dikenleri spike path'e çevirmek.
- Asit, `MovingDeath`, dönen toplar, `DeathArea`: her temasta öldürmeye devam eder.
- Öldürme bandının boyu, dikenin görünüşü, oda düzeni.
- Oda çözücüsü (`coz.js`). Her diken temasını ölüm saymaya devam eder. Oyundan daha sıkı kaldığı için "geçti" sonucu geçerlidir; yalnız yeni açılan kestirmeleri göremez.

**Başarısızlık sayılır**
- Dikenin yüzüne doğru giden ya da dikenin içinde duran oyuncunun yaşaması.
- Oyuncunun dikenin içinde kalıp ölmeden beklemesi.
- Bir odanın sorusunu silen kestirmenin fark edilmeden kalması.

## 3. Kural

Oyuncu öldürme bandının içindeyken, her fizik adımında:

1. **Göreli adım** = oyuncunun bu adımdaki yer değiştirmesi − dikenin temas noktasındaki yer değiştirmesi.
2. **Uzaklaşma hızı** = göreli adımın dikenin baktığı yöndeki payı / adım süresi.
3. Uzaklaşma hızı `SpikeAwaySpeed`'den büyükse oyuncu yaşar, değilse ölür. Paralel gitmek ve durmak öldürür.

| Durum | Sonuç |
|---|---|
| Uzaklaşırken girdi, bandın içinde yön değiştirdi | O adımda ölür |
| Hareketli diken arkadan yetişti | Ölür; hız dikene göredir |
| Hareketli diken oyuncudan uzaklaşıyor, oyuncu duruyor | Yaşar |
| Diken, oyuncuyu taşıyan platforma bağlı; ikisi birlikte gidiyor | Ölür; göreli hız 0 |
| İki yana bakan yol | Hep öldürür; girişte bugünkü gibi |
| İki yüzün birleştiği iç köşe | Dokunulan yüzlerden **biri** öldürüyorsa ölür |
| Dış köşe, yay | Tek yön: dokunulan bölümde oyuncunun ortasına en yakın noktanın yönü |
| Karo diken | Dokunulan **bütün** diken karolarından uzaklaşıyorsa yaşar; biri bile öldürüyorsa ölür |
| Diken karosu ile yönsüz zemin karosuna birlikte dokunmak | Ölür |
| Yerçekimi ters | Aynı; kural dikenin yönüne bakar, yerçekimine değil |

### Hareketin bilinmediği anlar

Hit-stop, respawn ve oda geçişinde yer değiştirme güvenilir değildir.

- **Banda yeni giriş:** bugünkü gibi öldürür.
- **Zaten bandın içinde olmak:** karar ertelenir, hareket başlayınca ilk adımda verilir. Yoksa hit-stop'taki sıfır hız, uzaklaşan oyuncuyu öldürürdü.

Akan platformların başa sarması gibi, dikenin bir adımda 2 birimden fazla yer değiştirmesi de "hareket bilinmiyor" sayılır.

## 4. Değerlendirilen yollar

| Yol | Artı | Eksi | Karar |
|---|---|---|---|
| **A. Yön dikenin yolundan, hız gerçek yer değiştirmeden** | Kıvrımda, köşede, sallanırken ve hareketli dikende doğru | Bandın hangi bölümüne dokunulduğunu bulmak gerekir | **Seçildi** |
| B. Dikenin merkezinden oyuncuya bakan yön | Çok kısa | Uzun ve kıvrımlı yolda yanlış yön | Elendi |
| C. Celeste'in aynısı: yalnız oyuncunun kayıtlı hızı | Bilinen kural | `Velocity` sallanırken node'a göredir; hareketli diken arkadan yetişince öldürmez | Elendi |
| D. Öldürme bandını küçültmek | Kod yok | Yüzüne doğru gideni de affeder; uzaklaşanı ayırmaz | Elendi |

## 5. Yapı

**`SpikeDirectionRule` (yeni, saf mantık).** Göreli adım, dokunulan yüzlerin yönleri, adım süresi ve eşikten ölür/yaşar kararı. Unity nesnesi bilmez, EditMode'da test edilir.

**`SpikePath`.** İki yeni iş:
- Oyuncunun kutusunu yerel uzaya çevirip dokunulan bölümleri bulmak. Kaynak, bandı da üreten `SubPath.Samples` ve `SpikeKillBand.Section`; ikinci bir geometri tanımı yazılmaz. Yol iç köşelerden parçalara ayrılır ve her parça tek yön verir. İçe bakan yolda yön, `PathSample.Normal`'in tersidir.
- Adım başındaki pozunu saklamak. Temas noktasının yer değiştirmesi eski ve yeni poz farkından çıkar; böylece dönen ebeveyn de doğru hesaplanır.

**Karo dikenler (yeni bileşen, `Spike` objesinde).** Dört karonun hangi yöne baktığını tutan bir liste ve dokunulan karoları bulan hesap. Listede olmayan her karo hep öldürür.
- Karolar döndürülmemiş; yön karonun türündedir. Uçların yönü collider şekliyle ve arkalarındaki zeminle doğrulandı (2026-12-27).

| Karo | Baktığı yön | Adet |
|---|---|---|
| `Idle` | yukarı | 430 |
| `down-Idle` | aşağı | 76 |
| `left-Idle` | sola | 262 |
| `right-Idle` | sağa | 242 |

- `CompositeCollider2D` bütün karoları birleştirdiği için hangi karoya dokunulduğunu söylemez. Oyuncunun kutusuyla kesişen hücrelerin karo şekilleri ayrıca sınanır.
- Bileşen `RoomNew.prefab`'daki `Spike` objesine eklenir, oda varyantları miras alır. Miras almayan oda olup olmadığı YD7'de denetlenir.
- Dış köşede spike path'ten biraz daha sıkıdır: orada tek yön değil, dokunulan bütün karolar oy verir. Bugünkünden sıkı olamaz.

**`DeathZone`.** Yön desteği isteğe bağlıdır. Aynı objede yön verebilen bir tehlike yoksa bugünkü yol birebir çalışır.
- `OnTriggerEnter2D`: önce kurala sorar.
- `OnTriggerStay2D` (yeni): yalnız yönlü tehlikede çalışır.
- Öldürme sırası (`NoteKiller` → `Killing` → `Kill` → `Killed` → `SpikePaint`) tek yerde kalır; iki giriş de onu çağırır.

**`PlayerController`.** Son adımın gerçek yer değiştirmesini ve geçerli olup olmadığını verir.
- Başlangıç noktası `FixedUpdate`'in en başında, durum mantığından **önce** okunur; çünkü `SwingingState` ve `ClimbState` gövde konumunu kendileri değiştirir.
- `FixedUpdate` erken dönerse ya da durum `PlayerTransitionState` ise adım geçersizdir.
- `Velocity` kullanılmaz.

**Ayarlar**

| Ayar | Yer | Başlangıç | Anlamı |
|---|---|---|---|
| `DirectionalSpikes` | `PlayerStatsSO` | açık | Kapalıyken her temas öldürür |
| `SpikeAwaySpeed` | `PlayerStatsSO` | 0,05 birim/sn | Yaşamak için gereken en az uzaklaşma hızı; mockup'taki değer |
| `alwaysKills` | `SpikePath`, yol başına | kapalı | Kestirme açan tek bir yolu eski kurala döndürür |

İlk ikisi `SpikePathSettingsSO`'da değil, çünkü o ayarın üç ayrı asset'i var (normal, dar, sınırda); kuralı kapatmak tek yerden olmalı.

`Player.prefab`'da gövdenin uyku modu "Never Sleep" olduğundan `OnTriggerStay2D` oyuncu dururken de gelir. Bu ayar değişirse duran oyuncu ölmeyebilir; PlayMode testi bunu korur.

## 6. Odalara etkisi

Oda prefab'larındaki 354 yol (test odası dahil):

| Tür | Adet | Etki |
|---|---|---|
| Duvar şekli | 311 | Arkası karo; yalnız uçlardaki sürtmeler affedilir |
| İki yana bakan | 25 | Değişmez |
| Tek yönlü, Duvar şekli olmayan | 18 | Arkasından geçiş açılabilir |

Son gruptan 16'sı oyun ve taslak odalarında; hepsi tek tek kontrol edilecek. Arkaları bloğa dayanıyorsa sorun yoktur.

| Oda | Yol |
|---|---|
| 90 (Dolu Cep), 98 (Damga) | 4'er çizgi |
| 11-New | 2 çizgi |
| 2 | 1 kutu |
| 9, 24, 69, 70, 95 | 1'er çizgi |

Oda 25, 24'ün varyantıdır; onunla birlikte bakılır. Kestirme bulunursa seçenek sırası: `alwaysKills`, sonra oda düzeni. Hangisinin kestirme sayılacağı kullanıcının kararıdır.

**Karo dikenler.** 14 odada 1010 diken karosu: 3, 5-New, 6, 7-New, 11, 12, 12-New, 14, 15, 16, 17, 19, 20, 22. Bunların 62'sinin arkasında zemin yok; arkasından geçiş açılabilir, tek tek kontrol edilecek:

| Oda | Arkası boş karo |
|---|---|
| 14 | 18 |
| 12 | 11 |
| 7-New | 9 |
| 5-New, 11, 20 | 8'er |

Ayrıca 6 odanın `Spike` katmanında 799 **zemin karosu** var: 5, 8-New, 12, 13, 18, 28. Bugün öldürüyorlar ve öyle kalacaklar. **Bilerek konmuş, değiştirilmeyecek** (kullanıcı, 2026-12-27). Oda 13 dışında hepsi asidin altında; oda 13'te taban açıkta ve üstünde asit yok, bu da bilerek.

**Kestirme kontrolünün sonucu (YD4, 2026-12-27; geometriden, oynanarak denenmedi).** Tek kestirme oda 69'da: node'dan düz yukarı fırlayan oyuncu üstteki dikenin (`Spike6`) arkasından geçip yaşar. **Bilerek bırakıldı** (kullanıcı, 2026-12-27); `alwaysKills` açılmadı. Oda 70 ve 14'te de arkadan geçilebiliyor ama bir şey atlanmıyor (14, sağdan sola oynandığı varsayımıyla).

**Denge riski.** Kural oyunu yalnız kolaylaştırır. Zorluğu dikenin ucunu sıyırmaya dayanan bir yer varsa gamepad testinde görülmeli.

**Okunurluk riski.** Tek yönlü asılı dikenin arkasından geçilebildiği bugünkü görünüşten anlaşılmayabilir. Bu tasarım görünüşü değiştirmez. Tek yönlü kapı bir oda fikri olarak kullanılacaksa görünüşü ayrı kararlaştırılır.

**Multiplayer.** Dash tuzağı iki yana bakan çizgidir, değişmez. Her oyuncunun ölümü kendi makinesinde hesaplandığı için mesaj değişikliği yok.

## 7. Testler

**EditMode, saf kural:** uzaklaşan yaşar; yaklaşan, paralel giden ve duran ölür; eşik sınırı; iç köşede bir yüz öldürürse ölüm; yetişen dikende ölüm.

**EditMode, geometri:** düz çizgi, yay, içe bakan yol, dış köşe yelpazesi, iç köşe, dönük obje. Dokunma sonucu, üretilen `PolygonCollider2D` ile aynı olmalı.

**PlayMode**
1. Duvar dikeninin ucuna uzaklaşırken giren yaşar.
2. Uzaklaşırken girip içeride geri dönen ölür.
3. Dikenin içinde duran ölür.
4. Asılı tek yönlü dikenin arkasından geçen yaşar, üstüne düşen ölür.
5. Sallanırken yön gerçek yer değiştirmeden okunur.
6. Hareketli diken arkadan yetişince öldürür.
7. Hit-stop bandın içindeyken başlayınca karar ertelenir.
8. İki yana bakan yol, asit ve hareketli top bugünkü gibi öldürür.
9. `DirectionalSpikes` kapalıyken 1. durum ölümle biter.
10. Karo dikende 1–4. durumlar aynı sonucu verir.
11. `Spike` Tilemap'indeki zemin karosu her yönden öldürür.

**Kullanıcı:** gamepad testi. Bakılacaklar: haksız ölüm azaldı mı, "ölmem gerekirdi" anı var mı, tek yönlü diken anlaşılıyor mu.

## 8. Uygulama sırası

Görevler `TASKS.md` Active listesinde.

| # | İş | Tür |
|---|---|---|
| YD1 | `SpikeDirectionRule` ve EditMode testleri | #code |
| YD2 | `SpikePath`: dokunulan yüzler, adım pozu, geometri testleri | #code |
| YD3 | `PlayerController` adım bilgisi, `DeathZone` bağlantısı, ayarlar, PlayMode testleri | #code |
| YD7 | Karo dikenlere aynı kural, testleri (YD4'ten önce) | #code |
| YD4 | 16 tek yönlü yolun ve arkası boş 62 karonun kestirme kontrolü | #level |
| YD5 | Yönlü diken gamepad testi | #test |
| YD6 | `hazards.md` ve `death-respawn.md` güncellemesi | #code |

YD5'ten sonra tek karar: tek yönlü diken oda fikri olarak kullanılsın mı.

## 9. Uygulayana bırakılanlar

Tip ve metot adları, yön arayüzünün biçimi, dokunma testinin iç yöntemi, adım pozunun yalnız hareketli dikende mi saklanacağı.
