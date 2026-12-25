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
| Kaçın | %90–140 | < 50 ms |
| Açıkça geçilmez | ≥ %140 | |

- **Bir hareketi zorunlu kılmak:** o hareketle payı zorluğa uygun, bilinen en iyi **alternatifle** ≥ %140 olmalı. İkisi birden olmuyorsa engeli değiştir (alçak tavan, dikenli duvar, node). O da olmuyorsa plana "zorunlu değil, önerilen hareket" yaz.
- **Çift kancayı mesafe zorunlu kılmaz:** salınım + dash çok uzağa gider. Onu zamanlama (tehlike geçerken beklemek) ya da durulacak yer (tek güvenli yer iki node'un arası) ister. Tek kolla ve "bırak, dash, yeniden tutun" ile geçilip geçilmediğini yanlış yollar tablosuna yaz.
- **Zamanlı tehlike:** oyuncunun geçiş anlarının uzunluğu (açık kalan süre − geçiş süresi) aynı milisaniye bantlarıyla değerlendirilir. Çevrim, ölümden sonra aynı fazdan başlar.
- Payı kalkışın gerçek koşulunda ölç: koşu mesafesi yoksa `zipla-durarak`.

## Node ve tehlike yerleşimi (başlangıç değerleri, hesapla)

- Menzil 10, stick konisi ±60°. İpin boyu tutunduğun anda sabitlenir: node'un yerini değil, **tutunma yerini** tasarla.
- Aynı yükseklikte node arası: öğretme ve akış 10–13, standart 13–16, zor 16–19. 8'den yakın node'lar aynı nişan için yarışır, kaçın. Çift kancayla asılmak için 12–14 iyi başlangıçtır.
- Kolay ve orta odada ipin en alt noktası güvenlidir. Diken, hedeflenen yaydan 1,5 birim uzakta durur (zor odada 1).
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
