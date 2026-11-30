# Kapı: Teller ve Pena — tasarım

*2026-11-30. Durum: onaylandı. Mockup'lar: `docs/ui-research/kapi/kapi-yonler.html` (A yönü), `a-gercek-olcek.html` (gerçek ölçek).*

## Amaç
Kapı bugün düz beyaz bir dikdörtgen: kilidi, kaç anahtar istediği, ne yaptığı okunmuyor ve yeni açık zeminde kayboluyor. Anahtar da portakal. Yeni kapı gergin tellerden, anahtar gitar penası olur: oyunun adıyla bağlı, ne eksik olduğu bir bakışta okunur.

**Hedefler**
- Kapının durumu ve eksik pena sayısı durağan karede, renge tek başına bağlı kalmadan okunur (tel sayısı ve kopukluk).
- Açık ve koyu iki arka plan stilinde de kapı ayrışır.
- 3, 4, 5, 7,5 boylarında ve yana kayan kapıda aynı görsel esnemeden çalışır.

**Kapsam dışı:** yeni ses kaydı (mevcut kapı ve anahtar sesleri kullanılır), kamera sarsıntısı, hit-stop, parçacık, HUD ikonlarının değişmesi, oda ve seviye düzeni.

**Olmayacaklar:** node gibi okunan halkalar; yeşil (ölüm rengi); collider'dan taşan gövde; tellerin "kırılabilir engel" gibi davranması (oyuncu tellere bir şey yapamaz).

## Davranış

**Kural:** renkli telin bir penası vardır, kağıt rengi telin yoktur.

| Odalar | Teller | Ne olur |
|---|---|---|
| 8, 20 | pena sayısı kadar renkli tel (3) | her pena kendi telini koparır; son tel kopunca kapı açılır |
| 11 | 2 renkli tel (aç penası, kapat penası) | her pena kendi telini koparır; kapı her seferinde hareket eder (sağa, sonra geri). Tel yeniden gerilmez |
| 9, 10, 21 | 3 kağıt rengi tel, hiç kopmaz | arkandan iner, teller titrer |
| 17 | 1 kalın kağıt rengi tel | düğümde tur tamamlanınca tel kopar, kapı açılır |

**Pena toplanınca**
1. Anahtar sesi çalar (bugünkü gibi), pena dünyadan kalkar ve bir kopyası kapıya uçar.
2. Süre mesafeden bağımsız ve sabittir (başlangıç 0,4 sn). Kapı çoğu odada ekran dışında olduğundan pena ekrandan çıkabilir.
3. Varınca kendi renginde tel kopar, uçları köprülere doğru kıvrılır; kalan teller titrer; kısa titreşim.
4. Son penaysa kapı **bu anda** açılır/kapanır (collider ve hareket birlikte). Bugün toplama anında oluyor.

**Arkandan kapanma:** kapı iner, çarpınca teller titrer, titreşim. Bugünkü kapanma sesi aynı kalır.

**Ezilip esneme kalkar.** Konum hareketi (süre ve ease) aynı kalır; ölçek tween'leri silinir. Çarpma hissini teller verir. Ölçek tween'i bugün collider'ı da genişletiyor.

**Geri dönüşler**
- Kaydedilmemiş pena ölümle geri gelirse teli de geri gelir. Checkpoint'e kaydedilmiş penanın teli kopuk kalır.
- Pena uçarken ölünürse: kaydedilmemişse bekleyen kapı eylemi iptal edilir. Uçuş sırasında checkpoint alınıp pena kaydedildiyse eylem hemen uygulanır (yoksa kapı bir daha açılamaz).
- Uçuş bitmeden oda uykuya geçerse eylem hemen uygulanır.
- Ceza sıfırlaması bekleyen eylemi iptal eder, telleri geri getirir; ses ve titreşim yok.
- Oda uyanınca teller anahtarların ve kapının durumundan kurulur, animasyonsuz.
- Hit-stop ve pause sırasında uçuş ve titreşim durur (ölçekli zaman).

## Görünüm
1 birim = oyunda yaklaşık 15 CRT pikseli (kamera boyu 12).

| Parça | Ne | Başlangıç değeri |
|---|---|---|
| Gövde | döşenen sprite, koyu mürekkep `#140C1C`, ince kağıt kenar | 1 birim geniş, boy collider'dan |
| Köprüler | üstte ve altta kağıt rengi `#F1E6C7` sprite | collider genişliğini geçmez |
| Teller | LineRenderer | kalınlık 0,2 birim; üçlüde x = 0,2 / 0,5 / 0,8 |
| Tur kapısı teli | tek tel, ortada | kalınlık 0,35 birim |
| Renkler | pena sırasıyla `#FC1E00`, `#FCAE04`, `#597DCE`; penasız tel kağıt rengi | |
| Pena | beyaz dolgulu, mürekkep konturlu sprite, rengi teliyle aynı | görünen boy bugünkü portakal kadar |
| Titreme | sönümlü sinüs | genlik 0,14 birim, ~7 Hz, sönüm 4/sn |
| Kopma | uçlar köprülere çekilip kıvrılır | 0,33 sn |

Pena rengi tek yerden atanır: kapıya bağlı anahtar yöneticileri (önce aç, sonra kapat), listedeki sırayla. Böylece dünyadaki pena ile kapıdaki tel hep eşleşir. Toplanmamış pena hafifçe sallanır. Uçan pena oyuncunun üstünde görünür (`VFX` sorting layer); kapı bugünkü gibi `Default`'ta, karoların arkasında kalır.

## Yaklaşımlar
- **Tek shader:** her şey kapının renderer'ında çizilir. Boydan bağımsız ve tek obje; tel hareketini şekillendirmek zahmetli. Önerilen buydu.
- **Sprite gövde + çizgi teller (seçildi):** tel hareketi kolay şekillenir; kapı başına birkaç obje, ince çizgide titreme riski.
- **Elle çizilmiş kare animasyonu:** dört boy için ayrı çizim; elendi.

## Yapı (yapımcıya yön)
- `Square` collider'ı ve hareketi taşımaya devam eder (testler ve prefab override'ları ona bağlı); yalnızca SpriteRenderer'ı kapatılır. Mevcut objeler ve fileID'ler silinmez.
- Yeni görsel, ölçeği 1 olan `Door` kökünün altında ayrı bir çocuktur; `Square`'in konumunu izler, boyunu ondan okur. `Pivot`/`Square` ölçekleri oda başına farklı olduğu için altlarına konmaz.
- Yeni bileşen (tel görseli) anahtarların `IsCollected` durumunu ve `RoomDoor.IsOpen`'ı okur; durum olaylara değil bunlara dayanır.
- `RoomKeyManager`: bağlı kapıyı okuyan bir property ve eylemden önce gecikme (uçuş süresi) eklenir. `RoomDoor`'un açma/kapama mantığı değişmez.
- Ayarlar tek bir `DoorVisualSettingsSO`'da (süre, titreme, kopma, titreşim profilleri); titreşim `HapticManager` ile.
- `Collectable-Keyshard` prefab'ının görseli pena sprite'ı olur; tetik alanının dünya boyu (yaklaşık 1 × 1,06) değişmez. Sprite'lar basit düz şekillerdir, yapımcı üretir.
- Oda 8 ve 9'un kapıları aynı geçitte, aynı konumdadır (20 ve 21 de bitişik). İkisi de kapalıysa titreşmesinler diye penasız kapı üstte çizilir.

**Bana kalan kararlar (itiraz edebilirsin):** uçuş süresinin sabit olması; renk sırası; köprülerin collider içinde kalması; penasız kapının türünün veriden çıkarılması (yöneticisi yoksa: açık başlıyorsa 3 tel, kapalıysa tek kalın tel).

## Bilinen noktalar
- Kapı ekran dışındayken kopma görülmez; geri bildirim ses, titreşim ve HUD sayacıdır. Pena ile kapı arası 20-45 birim olan odalar var.
- Oda 11'de kapat penası önce alınırsa teli kopar ama kapı kıpırdamaz (kapı zaten kapalı; bugünkü davranış).
- Kapı açıkken de gövde karolarla örtülmediği yerde görünür (bugünkü gibi).
- Oda 17'nin kapısı ölümde sıfırlanmıyor (bugünkü davranış, bu iş değiştirmez).

## Doğrulama
- Derleme temiz.
- EditMode: tel dağılımı ve renk ataması, "hangi tel kopuk" mantığı.
- PlayMode: `PenaltyFlowTests` anahtar toplayıp kapıyı aynı karede bekliyor; uçuş süresi kadar bekleyecek şekilde güncellenmeli (**test değişikliği geliştirici onayı ister**). Yeni senaryo: uçuş sırasında ölüm ve checkpoint.
- Her kapı türünün Play Mode'da, kamera boyu 12 ve takılı arka planla ekran görüntüsü.
- Geliştirici gamepad ile: 0,4 sn gecikme akışı bozuyor mu, titreşim gücü, tellerin okunurluğu ve kamera hareketinde titreme.
- Doküman: `docs/systems/collectibles.md` ve GDD §6.2'deki "anahtar parçaları" ifadesi güncellenir.
