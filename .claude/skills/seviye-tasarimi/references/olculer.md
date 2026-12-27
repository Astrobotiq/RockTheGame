# Ölçüler

Sayıları ezberden yazma. Hareket ayarları değişiyor; betik `PlayerStats.asset`'i okur.

```bash
python .claude/skills/seviye-tasarimi/scripts/olcu.py tablo
python .claude/skills/seviye-tasarimi/scripts/olcu.py bosluk --hareket super --genislik 18
python .claude/skills/seviye-tasarimi/scripts/olcu.py sallanma --ip 7 --dx 12 --dy -7
python .claude/skills/seviye-tasarimi/scripts/olcu.py sapan --aci 45 --tutus 6
python .claude/skills/seviye-tasarimi/scripts/olcu.py zincir --ip 8 --dx 13
python .claude/skills/seviye-tasarimi/scripts/olcu.py cift --ara 13 --derinlik 6.1 --x -1.3 --vx 26 --vy 22
python .claude/skills/seviye-tasarimi/scripts/mekanik_odalari.py [ad]
```

- `bosluk`: genişlik kenardan kenara; yükseklik inişin kalkışa göre farkı. Aynı boşluğu başka hangi hareketlerin geçtiğini de yazar: zorunlu sanılan hareket çoğu zaman zorunlu değildir.
- `sallanma`: `dx`, `dy` hedefin node'a göre yeri (oyuncunun merkezi). Stick ileri basılı sayılır. Sonuç, işe yarayan bırakış anlarının süresidir.
- `sapan`: node'un öbür yanında varılan yerler. Yön oyuncudan node'a doğrudur, stick çevirmez.
- `zincir`: salınırken sıradaki node'un menzile girdiği anlar. Çift kancaya giriş için hazır `cift` komutunu da yazar.
- `cift`: iki kolla asılıyken savrulma alanı, durulma süresi ve bir kolu bırakınca kalan ip. Çift kancaya girişi **`zincir`'in verdiği hızla** ölç; hızsız ölçüm odayı olduğundan güvenli gösterir. Node'lar aynı yükseklikte sayılır.
- `mekanik_odalari.py`: mekaniğin hangi odalarda olduğunu listeler. Önkoşul alanını bununla doldur.

Betik çarpışma, coyote, köşe düzeltme, tetherin sarması ve hareketli yüzeyi hesaba katmaz. `ReachPaths.asset` hareket yeniden yazımından (2026-12-10) önce ölçüldüyse kullanma; tarihine bak.

## Pay

Bantlar bu projenin **ev kuralıdır**, sektör standardı değildir. "Zıplamanın %80'i" gibi sık söylenen oranlara kaynak bulunamadı. Dayanak iki örnek: Shovel Knight: Specter of Torment'te en uzun zıplama 5 kare, istenen 3–4 kare, 5–6 kareden kaçınılır; Celeste 1. bölümde bakılan beş boşluk en fazla menzilin %75–80'ini ister.

| Zorluk | Boşluk (en uzağın yüzdesi) | Sallanma bırakış penceresi |
|---|---|---|
| Kolay | ≤ %60 | ≥ 150 ms |
| Orta | ≤ %80 | ≥ 90 ms |
| Zor | ≤ %90 | ≥ 50 ms |
| Kaçın (sallanmada: uyarı) | %90–140 | < 50 ms |
| Açıkça geçilmez | ≥ %140 | |

Bant tek bir hareketin payıdır, odanın zorluğu değildir. "Zor" oda, her tuşu ZOR bandında olan oda değildir. Kullanıcının 28 odasında ölçülen 68 geçişin ortancası 217 ms: node'suz 350, node'lu 150. Dar yerleri 33–67 ms'ye iniyor ama seyrek.

### Zincir

İki toparlanma noktası arasındaki pencereleri çarp. Başlangıç tablosu, tuş zamanı 40 ms sapmayla dağılıyor **varsayımıyla** hesaplandı; yolu bilen oyuncu içindir, nişan ve okuma hatasını saymaz:

| Pencere | 50 ms | 80 ms | 100 ms | 150 ms | 200 ms | 250 ms |
|---|---|---|---|---|---|---|
| Tek başına | %47 | %68 | %79 | %94 | %99 | %100 |
| Üç tane art arda | %10 | %32 | %49 | %83 | %96 | %99 |
| Beş tane art arda | %2 | %15 | %31 | %73 | %94 | %99 |

- Başlangıç hedefi (denenmedi, ilk oynanışta düzeltilir): iki toparlanma noktası arası Orta'da ≥ %70, Zor'da ≥ %40.
- Dar tuş (≤ 150 ms): kullanıcının 47 zincirinde ortanca 0, en çok 4. Yeni odada ikiden çoğu uyarıdır.
- **En kötü varış:** her pencereyi, önceki hareketin en erken ve en geç başarılı anından sonra ölç. Yalnız iyi varıştaki sayıyı yazma. En kötüsü 50 ms'nin altındaysa uyarıdır.
- **Uyarı** odayı düşürmez, gerekçe ister. Plana üç şey yaz: neden dar kalıyor, kaçıran nereden yeniden dener (kaç saniye uzakta), ilk oynanışta takılırsa hangi sayı ne kadar gevşetilecek. Üçünü yazamıyorsan araya tutunacak yer koy. Aynı zincirde birden çok 50 ms altı pencere için gerekçe arama, vuruşu değiştir.
- Dash'li ve dash'siz pencereyi ayrı yaz. Kullanıcının odalarında dash pencereyi genelde ikiye katlıyor (78 → 178, 138 → 270 ms).

- **Bir hareketi zorunlu kılmak** (yalnız odanın sorusu o hareketse gerekir; her alternatifi kapatmaya çalışma): o hareketle payı zorluğa uygun, bilinen en iyi **alternatifle** ≥ %140 olmalı. İkisi birden olmuyorsa engeli değiştir (alçak tavan, dikenli duvar, node). O da olmuyorsa plana "zorunlu değil, önerilen hareket" yaz.
- **Çift kancayı mesafe zorunlu kılmaz:** salınım + dash çok uzağa gider. Onu zamanlama (tehlike geçerken beklemek) ya da durulacak yer (tek güvenli yer iki node'un arası) ister. Tek kolla ve "bırak, dash, yeniden tutun" ile geçilip geçilmediğini yanlış yollar tablosuna yaz.
- **Zamanlı tehlike:** oyuncunun geçiş anlarının uzunluğu (açık kalan süre − geçiş süresi) aynı milisaniye bantlarıyla değerlendirilir. Çevrim, ölümden sonra aynı fazdan başlar.
- Payı kalkışın gerçek koşulunda ölç: koşu mesafesi yoksa `zipla-durarak`.

## Node ve tehlike yerleşimi (başlangıç değerleri, hesapla)

- Menzil 10, stick konisi ±60°. İpin boyu tutunduğun anda sabitlenir: node'un yerini değil, **tutunma yerini** tasarla.
- Aynı yükseklikte node arası: öğretme ve akış 10–13, standart 13–18. **18–25**: bırak, uç, tutun; kullanıcının odalarında en sık aralık. Dash'siz pencere çoğu zaman 0–100 ms, dash'le 140–400 ms (hesaplandı), bu yüzden yolda dash elde kalmalı. 8'den yakın node'lar aynı nişan için yarışır, kaçın. Çift kancayla asılmak için 12–14 iyi başlangıçtır.
- Kolay ve orta odada ipin en alt noktası güvenlidir. Diken, hedeflenen yaydan 1,5 birim uzakta durur (zor odada 1).
- Tutunulur duvar bırak. Ölümcül yüzey payı zemin / duvar / tavan: kullanıcı %46 / 24 / 8, geçilmeze yakın 89–95 %77 / 79 / 74. Üçünü birden kapatma.
- Kamera boyu: kullanıcının odalarında 6,4 (baca) ile 22 (geniş pres odası) arası. Görünen alan boy × 3,55 genişlik, boy × 2 yükseklik. Boy, odaya sığan en büyüğün (`min(yükseklik/2, genişlik/3,556)`) altında kalmalı; eşit olsa bile kamera oda ortasına kilitlenir. Kullanıcının odalarında ortası bunun %93’ü. 24 birim yüksek odaya boy 12 verme.
- Kamera kuralları (kullanıcı onayladı, 2026-12-27):
  - **Kamera odanın dışını göstermez.** Kesin kural; kamera bölgeleri (`CameraOverrideZone`) için de geçerli. Görüş yetmiyorsa kamerayı oda sınırını aşacak kadar uzaklaştırma, yerleşimi değiştir.
  - Oyuncu karar verirken gideceği yer (sıradaki node ya da iniş) ekranda olur. Scene view'daki "Karar noktası" paneliyle bak.
  - Öldüren şey, kaçmaya yetecek kadar erken görünür: başlangıç değeri çarpmadan 0,4 sn önce. Birkaç odada bilerek zor bırakılabilir; planda yaz.
  - Yan yana odalarda kamera yakınlığı birden çok değişmez: başlangıç değeri en çok 1,5 kat.
- Diken, **yanlış** bırakışın gittiği yere konur: erken bırakışın altına, geç bırakışın üstüne. Tutunma noktasına ve görmeden girilen ilk çeyrek salınıma konmaz.
- Tam tur isteniyorsa node'un üstünde ip boyu + 1,5 birim boşluk bırakılır.
- Sapanın inişi geniş olur: uzun duvar, büyük zemin ya da menzil içinde bir node. Kanca fırlatıştan sonra kısa süre kapalıdır; yakalayacak node bu sürenin sonundaki konuma göre konur.
- Süre sınırı, geliştiricinin temiz koşusunun 1,5 katıyla başlar; yıldız yolu 1,2 katına sığar.

## Haklar ve tuzaklar

Kesin davranış `docs/systems/` belgelerindedir; plan bunlara dayanıyorsa ilgili belgeyi aç.

- Dash hakkı 1: yer, kancaya tutunma ve launch pad yeniler. Wallbounce yenilemez.
- Sapan hakkı 1: yer, peri ve launch pad yeniler. Kanca yenilemez.
- Çift kancada yerçekimi çok daha zayıftır, oyuncu ortada durulur. Dik yüzeye çarpınca iki kanca da kopar: asılma alanının yanında duvar bırakma.
- Çift kancada asılıyken stick oyuncuyu yalnız ~0,5 birim kaydırır (hesaplandı). Asılıyken engelden kaçma isteme; karar hangi elin ne zaman açılacağıdır.
- Yerdeyken yalnız sağ tetik kanca atar; çift kanca havada kurulur.
- Her kanca tutunması dash'i yeniler: "bırak, dash, tutun" zinciri node'lu odaların en sık kestirmesidir.
- Sallanırken dash yok. Tek yönlü platformdan aşağı inilmez.
- Takas bloğu tehlikeyi durdurmaz; malzemede dash yarı hızdadır.
- Yerçekimi bölgesinin üst kenarı tavanda biter; oyuncuyu iki yandan çizgiye iten sınır kurma. `Node-GravityFlip` odayı kaplayan tek bölge ister.
- Ölünce yerçekimi node'unun bölgesi ilk yönüne döner: tavana checkpoint koyma.
- Oda bir prefab'dır (`Assets/Prefab/New/Room/RoomNew-N Variant`). Mekanikler paletteki prefab'lardan seçilir.
