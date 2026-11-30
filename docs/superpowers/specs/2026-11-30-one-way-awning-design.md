# Tek yönlü platform görseli: "Şekerci tentesi" — kısa tasarım

*2026-11-30. Durum: onaylandı (Büyük boy: dilim 0.9, sarkma 0.55). Taslaklar: [`../../ui-research/one-way/`](../../ui-research/one-way/) (`yonler.html` dört yön, `tente-olcek.html` gerçek oyun ölçeği).*

## Amaç
Tek yönlü platformlar düz beyaz kare: yer tutucu gibi duruyor, alttan geçilebildiğini söylemiyor ve "Şekiller" arka planında görünmüyor (kontrast 1.04–1.11). Yeni görsel oyunun şeker dünyasına uymalı, diğer objelere benzememeli ve **okunur** olmalı.

**Olmayacaklar:** collider, katman ya da oynanış değişikliği; pembe krema, node halkası ya da Riso levhanın kopyası; krem/beyaz dolgu.

## Yaklaşımlar

Görsel yön:

| Yön | Takas | Karar |
|---|---|---|
| A bayram flaması | temaya en bağlı; küçük bayraklar arka plandaki karelere benziyor | elendi |
| **B şekerci tentesi** | kesintisiz silüet, en okunur; pembe kremayı biraz andırabilir | **seçildi (kullanıcı)** |
| C jöle şerit | geçirgenliği iyi anlatıyor; arka plana karışıyor | elendi |
| D şeker ambalajı | en özgün; node halkalarıyla dikkat için yarışıyor | elendi |

Nasıl yapılır:

| Yol | Takas | Karar |
|---|---|---|
| **Tek prosedürel SDF shader** | her genişliğe uyar, sanat dosyası yok, mevcut shader'larla aynı yöntem | **öneri** |
| Döşenen sprite | elle çizim hissi; her genişlikte yarım dilim sorunu, sanat işi gerekir | |
| C# ile dilim başına sprite | hareket kolay; platform başına çok nesne | |

## Görünüm
Ölçüler dünya birimi. Oyun kamerası en az 12: 1 birim ≈ 15 CRT pikseli (dikey).

- **Basılan yüzey (0.2, collider ile birebir):** mürekkep `#140C1C`, altın çizgi `#FFD23F`, mor `#4B1F8F`; her biri bir CRT satırı.
- **Etek:** mor / turuncu (`#F28C00`) dönüşümlü yuvarlak dilimler, mürekkep konturlu. Yalnız collider'ın **altına** sarkar.
- **Boy (öneri "Büyük"):** dilim 0.9 genişlik, 0.55 sarkma. Seçenek "Orta": 0.65 / 0.35. 0.4 / 0.2 okunmuyor.
- Dilim sayısı genişliğe göre tam sayıya yuvarlanır; yarım dilim kalmaz (bugünkü genişlikler 1.5–14).

## Hareket
- Boşta çok hafif salınım (≤ 1 CRT pikseli).
- Oyuncu alttan geçince ya da üstüne inince yakındaki dilimler kalkıp sönümlenerek oturur.
- His kullanıcının kararı: genlik, hız ve sönüm materyalde ayarlanır; başlangıç değerleri bildirilir, gamepad testi istenir.
- İlk sürümde ses ve titreşim yok.

## Ters yerçekimi
Basılan yüzey her zaman oyuncunun indiği kenarda olmalı. Yerçekimi dönünce görsel dikey aynalanır (yüzey altta, etek yukarı). Dayanak: `PlayerController.GravitySign` / `GravityChanged`.

## Nasıl
- Değişiklik `Prefab/New/Platforms/OneWayPlatform/OneWayPlatform.prefab` üzerinden: sahnedeki 16 platform bu prefab'ın örneği, hepsi `Platform` sorting layer'ında.
- Shader boyutu nesnenin ölçeğinden okur (`RisoSlab.shader`'daki gibi).
- Geçiş tepkisini küçük bir görsel bileşen sürer (`LiquidLightPad` örneği: `MaterialPropertyBlock`).
- Doküman: `docs/systems/platforms.md` "Tek yönlü platform".

## Kapsam dışı
Hareketli tek yönlü platform (`OneWay-MovingPlatform Variant`): Riso görünümünde kalır; taramada sahnede örneği bulunmadı.

## Riskler
- Etek, collider'ın altında "katı" sanılabilir.
- **Oda 16** (platform x 448): altında 0.6 birim içinde `Death (1)` / `Death (2)` nesneleri var; "Büyük" boy bunları kısmen örtebilir. Uygulamada gözle kontrol edilmeli.
- Taslaklar tarayıcı çizimi; CRT ve hareket altında yalnız oyunda doğrulanır.

## Doğrulama
Derleme temiz; oda 9, 15, 16'dan oyun ölçeğinde ekran görüntüsü; Play Mode'da alttan geçiş ve üstüne iniş; `GravityRulesTests` değişmeden geçer; his ve okunurluk kullanıcının gamepad testi.

## Uygulayıcıya kalan
Eteğin nasıl çizildiği (ayrı çocuk `Visual` ya da vertex genişletme; ekran kenarında kırpılma olmamalı), geçiş algılamasının yolu.
