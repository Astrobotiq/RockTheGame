# Örnek odalar

Ölçüt, kullanıcının elle yaptığı odalardır. Tasarıma başlamadan bunları oku, `docs/seviye-analizi.html`'de görüntülerine bak. Kopyalama; **nasıl zorlaştıklarını** al.

Koordinatlar oda verisinden, pencereler simülasyondan (2026-12-25). Hiçbiri bu analiz için oynanmadı. Odaların çoğu Aralık'taki hareket yeniden yazımından önce yapıldı.

## Kullanıcının odaları

| Oda | Soru | Ne büyüyor | Hata olunca |
|---|---|---|---|
| 13 | Node'dan node'a uç, dönen topa değme | Top sayısı 1, 1, 2, 3; yörünge 7 → 8,5; ortadaki moladan sonra yön ters | Node'da asılı kalıp yeniden sallanırsın; ortada checkpoint |
| 31 | Zıpla, çapraz dash, karşı rafa çık (dik fark ~6) | İlk blok boş; sonra gezen küp, sonra dönen top; üst katta top ters döner | Dash her inişte geri gelir |
| 15 | Akan duvara tutun, sıradaki deliğin yüksekliğine tırman | Delik yüksekliği: 18,5 → 26 → 24,5 → 18,5 → 25,5 | Duvar hem araç hem dinlenme; delikler arası 2–4 sn |
| 20 | Node'dan dikensiz duvara geç | Taraf ve node yüksekliği | Hedef 5–6 birimlik duvar; kaçıran yeniden sallanır |
| 16 | Pres dalgasının önünde kal | Aynı pres önce node'la, sonra koşarak, sonra beş çift | Hızlı giden kurtulur; üç peri üç yükseklikte, birini kaçıran ötekini alır |
| 7, 12 | İpi iki diken arasında tut | İp boyunun payı | Diken, sallanma yayının kendisini çizer |
| 18 → 19 | Platformun fırlattığı anda zıpla | 18'de tek başına, 19'da iki kez ve presle | Dash bırakış penceresini büyütür (0 → 172 ms, 138 → 270 ms) |
| 17 | Node'da tam tur at | Büyümez, tek zarif an | Üç yıldız parçası turu çizer; aynı tur kapıyı açar |

### Büyüyen tekrar olmayan odalar

Kullanıcının odalarının yarısından çoğu böyle. Kaynak: 2026-12-25 oda raporları (harita ve simülasyon, oynanmadı); iskelet adları `kaliplar.md`'de.

| Oda | İskelet | Odayı taşıyan şey |
|---|---|---|
| 2 | Tek an | İki platformun fazını tutturup dikenli pencereden geçmek; düşmek öldürmez, merdiveni yeniden çıkarır |
| 3 | Tek an | Asansörden sonra dash'i saklayıp dikenli kuyuda düşerken yatay atmak; öncesi ve sonrası güvenli |
| 4 | Fiil dizisi | Uzun tırmanışlarla dayanıklılık, sonda yüz değiştirilen dikenli baca |
| 4-New | Okuma bulmacası | Önündeki duvar dikenli; geri dönüp arkandaki temiz yüzden tırmanmak |
| 6 | Fiil dizisi | Tam alttan dik sapan, kavanozla hakkı yenileyip bir daha |
| 9 | Aynı yer, ikinci anlam | Aynı node: önce kısa iple iç yayın üstünden, sonra uzun iple iki yayın arasından |
| 10-New | Fiil dizisi | Sapan → kelebeğe dash → yeniden sapan |
| 11 | Okuma bulmacası | Kapı kayınca aşağıyı açıyor, yan odanın ağzını kapatıyor (dosyadan okundu, oyunda bakılmadı) |
| 11-New | Tek an | Doğru yükseklikten yatay sapanla dikenli yarıktan geçmek |
| 12-New | Fiil dizisi | Dash → duvar → kanca → duvar, her biri bir kez |
| 14 | Okuma bulmacası | Geri gitmek için önce ters yöndeki pad'e atılmak |
| 18 | Tek an | Platformun fırlattığı anda zıplamak |
| 20 | Topla ve çık; alışkanlığı tersine çevir | Üç anahtar zikzak yaptırır; node'ların üstü dikenli, düz yukarı sapan öldürür |
| 22 | Alışkanlığı tersine çevir | Pad seni tavan dikenine atar; üstünden atla |
| 32 | Fiil dizisi | Duvara savrul, sütunun altından geç, dikenleri çapraz yarıkta zıpla |
| 3-New, 30 | Kolay yol, sert yan yol | Ana yol ısınma; yıldız yolu ters yönde ve belirgin zor |
| 8, 10 | Nefes | Kısa, tehlikesiz; zor odaların arasında |

Listede olmayanlar: 1 ve 2-New ısınma, 21 oyun alanı, 5 ile 8-New aynı oda.

Ortak yanları: oda başına ~1,4 mekanik, kural ilk parçada anlaşılır, zemin çoğunlukla giriş ve çıkışta, duvarların dörtte üçü tutunulur, kamera odaya göre.

Zayıf yanları da var, bunları alma: 12 ve 13'ün ikinci yarısı büyümeden tekrar eder; 15 ve 19 105 birimden uzun, tek checkpoint'lidir.

## Tutmayan odalar (Claude)

| Oda | Ne oldu |
|---|---|
| 57 | 13'ün benzeri, ama her node'dan sonra 6 birimlik güvenli ada var. Baskı birikmiyor: **kolay** |
| 67, 85 | Öldüren hiçbir şey yok |
| 68, 77, 78 | Fikir bir kez soruluyor, ama o an odayı taşımıyor ve hata bedelsiz |
| 90 | 8–10 tuş, arka arkaya 67–117 ms pencereler, tek kavanoz: **geçilmez gibi** |
| 92 | Zeminsiz 13 tuş; geç bırakış sonraki pencereyi 100–200'den 17–33 ms'ye indiriyor |
| 95 | Gecikmeli hyper zorunlu, neredeyse her yüz diken |

89–95'in hepsini çözücü ve inceleme geçirmişti. 45–88'in çoğunda da çözücü "geçti" demişti. İki hata da ölçülebilir şeylerin yanında oyuncunun bütün denemesine bakılmamasından çıktı.
