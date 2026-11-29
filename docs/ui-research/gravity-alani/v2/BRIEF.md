# Yerçekimi alanı görsel yönü v2: ajan brifi

## Ne tasarlanıyor

Rock The Game (Unity 2D, kancalı platformer) "yerçekimi alanı": odanın içinde dikdörtgen bir bölge; oyuncu içine girince yerçekimi **yukarı** döner ve tavanda yürür, çıkınca aşağı döner. Bazı odalarda bölge tüm odayı kaplar ve bir node etrafında tur atılınca yön çevrilir (aşağı ↔ yukarı). Ayrıntı: `docs/systems/gravity.md`.

Görselin işi:
1. Bölgenin **sınırını** göstermek (bazı bölgelerin bir kenarı açık; oyuncu sınırda girip çıkar).
2. **Yönü** anında okutmak (aşağı mı yukarı mı). Bilgiyi şekil/hareket taşımalı, yalnızca renk değil.
3. **Çevrilme anını** haber vermek (node ile yön değişince).
4. Oyuncuyu, node'ları, tehlikeleri gölgede bırakmamak.

Bugünkü yer tutucu: yerçekimi yönünde kayan oklar, mavi aşağı, kırmızı yukarı. Beğenilmiyor.

## Kullanıcının istediği görsel dil: Marathon (Bungie, 2026), "Graphic Realism"

- Sadeleştirilmiş evrensel tasarım dili, **güçlü grafik tasarım ve cesur renk vurguları**, sınırlı malzeme çeşitliliği; öte yanda somut, fiziksel, ürün gibi gerçek bir dünya hissi.
- Ürün tasarımı gerçekçiliği + cesur grafik tasarım + "Marathon tuhaflığı".
- Neon/canlı palet, glitch esintili UI.
- İşlevsel mimari, gösterişsiz.
- "Graphic retro futurism": cyberpunk DNA'sı, techwear, bilimkurgu imgeleri.
- Referanslar: Mirror's Edge, Aeon Flux, Ghost in the Shell, Otomo, Koji Morimoto, The Designers Republic, Chris Cunningham, Metal Gear Solid 2, WipEout, Death Stranding, Formula 1 / MotoGP livery estetiği. "Ghost in the Shell üzerinden geçmiş 2000'ler başı Nike reklamı."
- Özet: Swiss / Designers Republic grafik tasarım + endüstriyel ürün gerçekçiliği + neon vurgular + 90'lar-2000'ler Japon bilimkurgusu.

**İlkeleri al, Marathon'un logolarını, ikonlarını, yazılarını, bilinen görsellerini kopyalama.** (Bungie'nin kendisi bir intihal skandalı yaşadı; biz bu hataya düşmeyelim.)

## İlk deneme neden beğenilmedi (v1: `docs/ui-research/gravity-alani/yonler.html`)

Kullanıcı yalnızca "beğenmedim" dedi. Bizim teşhisimiz: **fazla çekingen ve düz**. İnce kesik çizgiler, küçük etiketler, yarı saydam oklar; Marathon'un asıl gücü olan cesur renk alanları, dev tipografi, katmanlı grafik yoğunluk, keskin neon kontrast ve "tuhaflık" yoktu. Bildik "uyarı şeridi / ok / halftone" çözümlerdi. v1'i aç, bak, **ondan belirgin biçimde farklı ve daha cesur** ol.

## Oyunun mevcut görünüşü (çakışmalara dikkat)

- Gökyüzü düz mavi `#71BAEA` (koyu oda seçeneği de dene). Zemin/duvar turuncu `#E9A06B`, iç kenarda pembe şerit `#F04FB0`. Koyu borular `#3b3a55`. Mürekkep `#140C1C`, kâğıt `#F1E6C7`.
- Oyuncu pembe `#FF51DE` (gözlü yuvarlak dikdörtgen). Asit parlak yeşil (yeşil = tehlike). Fırlatma pedi kırmızı. Node'lar gökkuşağı halkalı. Ananas turuncu.
- Bakmak için: `docs/moodboard/level_05.png`, `level_12.png`.
- Oyun CRT filtresiyle ~480×360'ta render ediliyor; 1 px çizgiler ve küçük yazı orada kaybolur. Yazı süs olabilir, bilgi taşımamalı.
- Halftone platformlar "pürüzsüz baskı" dilinde, pixel art değil. Bu iş için de pixel art varsayma.
- **Yarı saydam sarı, mavi gökyüzü üstünde yeşile döner (asit rengi). Sinyal renkleri opak kullan.**
- Kullanıcının UI zevki: Bauhaus + brutalist, dikdörtgen olmayan şekiller. Her şey hareketli olmalı, statik görsel kabul değil.
- Sonunda Unity'de **shader** ile yapılacak (bölge boyutunda quad + parametreler: yön, son çevrilme zamanı, renkler). Shader'la yapılamayacak şey (çok sayıda ayrı obje, metin üretimi) kaçın ya da texture/atlas olarak düşün; uygulanabilirliği tek cümleyle not et.

## Teslim

Tek dosya, bağımsız HTML (internetsiz çalışmalı, harici font/CDN yok; Windows fontları `Bahnschrift`, `Bahnschrift SemiCondensed`, `Consolas`, `Segoe UI` var). Dosya adı sana verilen yolda.

Sayfada:
- **Senin açından 3 farklı varyant** (V1, V2, V3), her biri ayrı canvas panelde, 960×540 sahne.
- Ortak sahne: odanın solu normal, sağında yerçekimi alanı (sol kenarı açık), ortada asılı küçük turuncu blok, arkada bir boru, alanın içinde ileri geri yürüyen oyuncu. Yön çevrilince oyuncu karşı yüzeye "düşer" ve 0.15 sn'de takla atarak döner.
- Kontroller: "Yönü çevir" (Space ve gamepad A butonu, `navigator.getGamepads`), otomatik çevirme (~3 sn), CRT çizgi katmanı, "CRT çözünürlüğü" (480 genişlikte çizip büyütme), koyu oda, dondur.
- Her panelin altında Türkçe kısa açıklama: ne, çevrilince ne olur, artı, eksi, shader uygulanabilirliği.
- Sayfa dili Türkçe, sade ve kısa cümleler. Sayfanın kendi tasarımı da bu dilde olabilir ama asıl iş canvas'lar.

Bitirince: dosyayı bir tarayıcıda açıp hatasız çalıştığını kendin doğrulayamıyorsan bunu söyle. Raporunda 3 varyantı birer cümleyle özetle ve en güçlü bulduğunu söyle.

Başka dosyaya dokunma. Commit yapma.
