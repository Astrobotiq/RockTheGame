# Poz Stüdyosu: kısa tasarım

**Amaç.** Barda'nın elbisesinin altındaki bacaklara poz verip, elbisenin şeklini ve gölgesini onlardan üreten bir araç. Ana çıktı pürüzsüz, büyük boy referans resmi; pixel art'a otomatik çevirme bir seçenek.

**Kararlar (kullanıcı, 23 Aralık 2026).** Kollar yok (oyunda ayrı canlanıyor). Ayaklar eteğin altından görünür. Sonucun pixel art olması şart değil: pixel art'ı kullanıcı başka programda kendisi yapabilir.

**Yapı**
- `tools/poz-studyosu/`, `poz-studyosu.cmd` ile açılır; sunucu ve internet gerekmez.
- `js/core.js`: iskelet, ara kare, kumaş, piksel çizimi (saf hesap, testli). `js/presets.js`: hazır hareketler. `js/app.js`: arayüz. `js/sprites.js`: mevcut sprite'lardan alınmış kafa, taç, göz ve karşılaştırma şeritleri.
- Bacaklar iki kemikli IK. Kumaş: belden sarkan 7 şerit × 5 eklem; aşağı indikçe gevşer, geriden gelir ve kıvrılır, gövde yükselince uzayıp daralır, inince açılır; bacak dış şeritleri iter. (İlk sürümde yalnızca iki etek köşesi oynuyordu; kullanıcının koşusuna göre sert kaldığı için değişti.) Gölge 3 ton (pixel art'ta dama geçişli); ışık soldan.
- Hareketler: iki koşu, yürüyüş, durma, zıplama, yerinde zıplama, seri zıplama (iki bacak düzeni), düşme, iniş, dash, çömelme, tırmanma (duvar sağda), sallanma öne ve geri (uçları aynı poz, uç uca eklenir), dönüş kayması (yüz yeni yönde, kayma eski yöne), duvarda yorulma, duvardan kayma, bekleme (bakınma, taç düzeltme, esneme), duvarı itme, sapan, uçurum kenarı, yerçekimi dönüşü.
- Oyuna koyarken: yerçekimi taklasını `PlayerGravityVisual` kodla döndürüyor, bu yüzden "Dönüşü çiz" kapalı alınmalı. Çömelmede `PlayerSquashSettingsSO.DuckPose` (1.15 × 0.6) gövdeyi zaten eziyor; çizim kullanılırsa kapatılmalı. Tırmanmanın Animator'da klibi yok, yalnızca `IsWallClimbing` parametresi var.
- Ana kareler elle, aralar otomatik.
- `js/draw.js`: pürüzsüz ve pixel art çizim; ekrandaki görünüm neyse PNG de odur.
- Çıktı: tek kare ya da yan yana bütün kareler, şeffaf PNG (pürüzsüz 512-2048, pixel art 64'ten); Röntgen açıksa bacaklar da çıkar. Ayrıca proje dosyası.

**Yaklaşımlar.** (1) Kural tabanlı, hafif şeritli kumaş + düşük çözünürlükte çizim: seçildi, her karede kontrol edilebilir. (2) Tam kumaş simülasyonu: 13 piksellik etekte fark edilmez, denetlemesi zor. (3) 3B model + pixel filtresi: mevcut stile oturtması daha pahalı.

**Kapsam dışı.** Oyundaki sprite dosyalarını, `.anim` dosyalarını ya da prefab'ı değiştirmek. Hareketin hissine kullanıcı karar verir.
