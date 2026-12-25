---
name: seviye-tasarimi
description: Rock The Game odası ya da oda dizisi tasarlanırken, planlanırken, zorlaştırılıp kolaylaştırılırken veya var olan bir oda değerlendirilirken kullan. "oda planı", "level design", "seviye fikri", "bu oda neden sıkıcı/zor/haksız", "bu mekaniği nasıl öğretelim", "zorluk sırası", "node'ları nereye koyayım", "yıldızı nereye koyayım" gibi isteklerde geçerli.
---

# Seviye tasarımı

Bir oda, oyuncunun bedeniyle yaşadığı küçük bir olaydır: "duvara tırman, dikenler seni duvardan koparsın, son anda node'u yakala." Önce olay yazılır, sonra yerleşim. Mekanik listesi olay değildir.

Bu skill plan üretir. Odayı kurmak, `TASKS.md`'ye yazmak ve hissin iyi olup olmadığına karar vermek kullanıcının işidir ya da onun onayını ister.

## Ne zaman hangi dosya

| Dosya | Ne zaman oku |
|---|---|
| `references/plan-sablonu.md` | Her oda planında. Plan bu şablonun doldurulmuş halidir. |
| `references/olculer.md` | Koordinat, boşluk, node aralığı ya da zorluk yazmadan önce |
| `references/kaliplar.md` | Fikir ararken, bir mekaniği öğretirken, odaları sıralarken |
| `docs/seviye-tasarimi-arastirmasi/` | Bir kuralın kaynağı sorulunca (dört rapor, İngilizce) |

## Kim yapar

Oda planı tek elden ve toplu üretilmez. Kullanıcının kararı (2026-12-25; toplu üretilen 30 oda beğenilmedi ve silindi):

1. **Her oda ayrı bir agent'a** verilir: `references/tasarimci-gorevi.md`. Tek oda, uzun düşünme.
2. **Ana oturum** odayı kendisi yargılar, ayrı eleştirmen agent açılmaz (kullanıcı kararı): `references/elestirmen-gorevi.md`. Fikir iyi mi, oda gerçek bir mekanik sınav mı?
3. **BAŞTAN** çıkarsa tasarımcı fikri baştan ele alır, **DÜZELT** çıkarsa zayıf vuruşu yeniden tasarlar; sonra yeniden yargılanır. GEÇTİ almayan oda kullanıcıya hazır diye gösterilmez.
4. Prefab, kullanıcı planı gördükten ve onayladıktan sonra kurulur.

**Şu anki ihtiyaç:** öğreten oda değil; mekanikleri bilen oyuncuyu sınayan, öldüren odalar.

## Adımlar

1. **Bağlamı oku.** `docs/GDD.md`, kullanılacak mekaniğin `docs/systems/` belgesi, `TASKS.md`'deki seviye fikirleri. Önceki odalara bak: oyuncu bu mekaniği daha önce nerede öğrendi? (`scripts/mekanik_odalari.py`)
2. **Olayı yaz.** Tek cümle, fiillerle. Oyuncu ne hissediyor: gergin ve yavaş mı, tek nefeste akış mı?
3. **Biçimi seç.** Yerleşimden önce odanın biçimini, amacını ve yönünü yaz (`references/kaliplar.md` → "Oda biçimleri"). Önceki planlara bak (`docs/oda-planlari*.html`): art arda iki oda aynı biçimi kullanmaz.
4. **Asıl anı seç.** Odanın sınadığı tek şey. Zorluk buraya konur, geri kalan bilerek kolay tutulur.
5. **Vuruşlara böl.** Bir vuruş, iki güvenli yer arasındaki 1–3 harekettir. Her vuruş için ne istendiğini ve güvenli yeri yaz.
6. **Koordinat ver ve ölç.** Zorunlu her geçişi `python .claude/skills/seviye-tasarimi/scripts/olcu.py` ile ölç (`--help`). Payı plana yüzde ya da milisaniye olarak yaz. Pay odanın zorluğuna uymuyorsa yerleşimi değiştir. Betiğin ölçmediği geçişi elle hesaplayıp "hesaplandı" yaz; hesaplanamıyorsa "ölçülmedi" yaz.
7. **Yanlış yolları ara.** Oyuncu ilk bakışta nereye gitmeye çalışır? Her yanlış yol ya gerçekten çalışır ya da ilk bakışta imkânsız görünür. Odanın mekaniğini hiç kullanmadan geçmeyi de dene.
8. **Ekranı kontrol et.** Oyun kamerası yaklaşık 43 × 24 birim gösterir. Oyuncu karar verirken ineceği yeri ya da sıradaki node'u görüyor mu?
9. **Şablonu doldur, haritayı çiz.** Tasarım anlatımı için ölçekli SVG harita kullan.
10. **Gözden geçir.** Aşağıdaki listeyi çalıştır, takılanı düzelt, sonra sun.

Kullanıcı yalnız fikir istediyse 1–4 yeter: üç kısa olay sun, seçmesini bekle.

## Kurallar

**Biçim.** Oda, mekaniği değiştirince geriye kalan şeyle ayırt edilir: oyuncu nereye gidiyor, neyi değiştiriyor, neye karar veriyor. "Soldan gir, kolay halini geç, asitli halini geç, sağdan çık" bir biçimdir ve bir dizide en çok dört odada bir kullanılır. Öteki odalarda mekanikler birbirinin sonucunu değiştirir: birinin yaptığı şey öbürünün yolunu açar, kapatır ya da bozar. Yan yana duran iki mekanik birleşme sayılmaz.

**Zorluk.** Bir odayı zorlaştırırken bir ya da iki eksen oynat: pay, bırakış penceresi, güvenli yer sayısı, zincir uzunluğu, iki mekaniğin birleşmesi, zaman baskısı, hak kısıtı. Bilgi saklamak zorluk ekseni değildir. Zincir çarpar: her biri %90 başarılan beş hareket, arka arkaya yaklaşık %59 eder.

**Güven tempoyu belirler.** Bol güvenli yer, zor hareket: yavaş ve gergin. Güvenli yer yok, kolay hareket, kısa yol: akış. Oyuncu tamamen güvendeyse sor: oda neden burada bitmiyor?

**Öğretme sırası.** Yalnız yeni bir mekaniği öğreten oda için geçerlidir; bilinen mekaniklerle kurulan oda bu basamakları kendi içinde yinelemez. Bir mekanik dört odada büyür: ölümsüz yerde tek başına → tek tehlikeyle → başka bir kullanımıyla → bilinen bir mekanikle birlikte. Yeni bir şeyi öğreten oda, başka yeni bir şey istemez. İstenen odalar arasında basamak eksik kalıyorsa (ör. yalnız kolay ve zor istendi) planı yap, eksik odayı bir cümleyle söyle. İlk sallanma ölüm çukurunun üstünde olmaz; altta su, alçak zemin ya da tırmanılabilir duvar olur.

**Yanlış yapınca.** Ölüm hemen gelir, nedeni ekranda görünür, oyuncu denemeye birkaç saniyede döner. Ölünce döngüler aynı noktadan başlar; oyuncu bekletilmez.

**Yıldız.** Oyuncunun kendi seçtiği zorluktur ve seyrektir: çoğu odada yıldız yoktur, planda "Yıldız: yok" yazar. Konan yıldız genelde şu iki türden biridir:

1. **Rotada, ulaşması zor.** Asıl yolun üstünde durur ama aynı hareketi belirgin biçimde daha dar payla ister.
2. **Kendi meydan okuması.** Odanın içinde ayrı bir köşe. Odanın iki mekaniğine üçüncü bir mekanik eklenir ve yıldıza asıl yoldan farklı bir şekilde ulaşılır. Üçüncü mekanik daha önce öğretilmiş olur ve öbür ikisinin sonucunu değiştirir. Ör. node + sapan odasında: bacadan çık, havada kelebeğe dash at, dolan hakla ikinci node'dan yıldızın yarığına fırla.

Kolay yıldız (ör. "zıpla, yukarı dash at, al") arada bir olur, alışkanlık olmaz. Yıldız yanlışlıkla ana yol sanılmaz ve ana yol bittikten sonra eklenir. Payı da asıl yol gibi ölçülür; yıldızı alan oyuncunun dönüş yolu yazılır.

**Dizi.** Zorluk testere gibi gider: yüksel, düş, daha yükseğe çık. Zor odadan sonra nefes odası gelir. Yeni mekanik zorluğu düşürerek başlar.

## Sunmadan önce

- [ ] Mekaniklerin adı silinince bu oda önceki planlardan hâlâ ayırt ediliyor (biçim, amaç, yön)
- [ ] Birden çok mekanik varsa, birinin sonucu öbürünü değiştiriyor
- [ ] Olay cümlesi, mekanik adları çıkarılınca da bir şey anlatıyor
- [ ] Her zorunlu geçişin payı `olcu.py` çıktısıyla yazılı ve zorluğa uyuyor
- [ ] Betiğin ölçmediği her geçiş "hesaplandı" ya da "ölçülmedi" diye işaretli
- [ ] Odanın mekaniği atlanabiliyorsa bu açıkça yazılı
- [ ] Hiçbir boşluk "belki geçilir" bandında (%90–140) yanlış yol açmıyor
- [ ] Asıl an dışındaki her şey kolay
- [ ] Her kullanılan mekaniğin daha önce öğretildiği oda yazılı, ya da bu oda onu öğretiyor
- [ ] İniş yerleri ve sıradaki node karar anında ekranda
- [ ] Yerde beklemeden baştan başlanabiliyor
- [ ] Yıldız her odaya konmamış; olanların çoğu rotada zor ya da üçüncü mekanikli ayrı bir meydan okuma
- [ ] Yıldızın payı, dönüş yolu ve ölünce ne olduğu yazılı
- [ ] Gamepad'de cevaplanacak 2–4 soru yazılı

Raporda ölçülen, hesaplanan ve tahmin edilen ayrı söylenir. Simülasyon oynanmış sayılmaz.

## Var olan odayı değerlendirirken

Aynı listeyi oda haritası üstünde çalıştır. Oynanış belirtisi varsa önce onu yorumla:

| Belirti | Olası neden | İlk denenecek |
|---|---|---|
| Ölümler tek noktada | Pay dar ya da tehlike haksız | O geçişi ölç, tehlikeyi yarım birim çek |
| Uzun süre, az ölüm | Yol okunmuyor | Yanlış yolu kapat, hedefi göster |
| Ölüm yok, ilerleme yok | Kural anlaşılmadı | Öğreten odayı ya da yan dalı ekle |
| Aynı ölüm, gelişme yok | Kural öğretilmemiş | Bir önceki odada tek başına sor |
| Zor ama sıkıcı | Asıl an yok ya da oda yalnız uzun | Kısalt, olayı yeniden yaz |

Play'de ölüm ve rota izleri kendiliğinden kaydedilir (`docs/systems/level-tools.md` → OA9). Oynayan birini izlerken yardım etme, sonra sor.
