# Çizim tahtası: tabletten seviye çizimi

**Amaç:** Kullanıcı Android tabletinde kalemle (1) Claude'un odalarını işaretleyip düzeltir, (2) kendi odasını çizer. Claude çizimi yazıyla tarif edilmeden, oda koordinatıyla okur.

**Yaklaşımlar**
- **Yerel site (seçilen):** PC'de node sunucusu, tablet aynı Wi-Fi'dan girer. Oda verisi zaten repoda, çizim doğrudan repoya düşer. Bedeli: PC açık olmalı.
- Android uygulaması: kurulum ve güncelleme yükü, kazancı yok.
- Hazır çizim uygulaması + dosya gönderme: ölçek ve koordinat kaybolur.

**Davranış**
- `cizim.cmd` siteyi açar, PC'de QR gösterir. Tablet QR ile girer. Anahtar olmadan veri okunmaz, yazılmaz.
- **Düzelt:** harita üstüne yeşil (sevdim), kırmızı (beğenmedim), mor (ekle), mavi (oyuncu yolu), siyah (not).
- **Yeni oda:** 1 birimlik kareler. Zemin ve asit kare boyayan fırçadır (kesin veri); diken, platform, ped, hareket ve yol serbest çizgidir; node, yıldız, giriş, çıkış dokununca konur.
- Kalem görülünce parmak yalnız kaydırır ve yakınlaştırır. Kalemin arkası ya da yan düğmesi siler.
- Yarım çizim tablette saklanır.
- Gönder: `docs/cizimler/<zaman>-<ad>/` altına `cizim.json` (oda koordinatı) ve `resim.png`.
- Claude anladığını aynı klasöre `oda.json` olarak yazar (`docs/oda-verisi/README.md` biçimi); site onu "Claude'un anladığı" diye üstüne çizilebilir gösterir. Unity'de kurulum onaydan sonradır.

**Yok:** otomatik şekil tanıma, tabletten canlı Unity düzenleme, internetten erişim.
