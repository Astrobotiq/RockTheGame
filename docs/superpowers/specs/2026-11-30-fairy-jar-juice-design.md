# Peri ve kavanoz: büyütme ve juice

2026-11-30.

## Amaç

Kullanıcı mevcut görünümü (J2 + Z2 + P5) v2 mockup'larından daha çok beğendi; sorun ekranda küçük kalması. Juice listesinin tamamını istedi.

## Hedefler / hedef olmayanlar

- Kavanoz ve peri ekranda daha büyük; mockup'taki juice listesi oyunda.
- Görünümün dili değişmez. J1–J5 kuralları değişmez; juice yalnızca görsel.
- Yok: tam ekran flaş, dokunmada hit-stop, yumuşak hale, uzun koni, yoğun boşta particle.

## Yaklaşımlar

1. **Eski görünüm + 1.4× + juice** (seçilen, kullanıcı).
2. v2 yönleri A / B / C (reddedildi: kullanıcı mevcut görünümü daha çok beğendi).

Boy: kavanozun kök ölçeği 1.4 (tek değer). Collider de büyür ki dash görünen cama değsin. Bu **uygulayanın kararı**; istenmezse yalnızca görsel büyütülebilir. Serbest perinin toplama yarıçapı değişmez.

## Yapı

- `FairyJarJuice`, `FairyJuice`: kavanoz ve perinin olaylarını dinler.
- `FairyFx`: küçük efekt havuzu. Cam parçaları mevcut particle sistemiyle, kodla `Emit`.
- Değerler `FairySettingsSO` "Juice" başlıklarında; hepsi başlangıç önerisi, his kararı kullanıcının.

Davranış ayrıntısı: [`../../systems/collectibles.md`](../../systems/collectibles.md).
