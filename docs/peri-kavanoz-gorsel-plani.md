# Peri ve cam kavanoz: son görsel planı

> **2026-12-12: J2 + P5 görünümünün yerini [`peri-kavanoz-mercek-plani.md`](peri-kavanoz-mercek-plani.md) (C2) aldı. Zincir (Z2) geçerli.**

*2026-11-30. Seçim kullanıcının: Z2 + J2 + P5. Referans mockup [`ui-research/fairy-jar/fairy-jar-yonler.html`](ui-research/fairy-jar/fairy-jar-yonler.html); sayfa bu seçimle açılır. Değerlendirilen diğer seçenekler (J1, J3, J4, Z1, Z3, Z4, P1–P4) aynı sayfada.*

Yalnızca görünüm değişir. `Fairy`, `FairyJar`, `FairyJarChain` davranışı, kurallar J1–J5 ve testleri değişmez. Davranışa dokunmak gerekirse dur ve sor.

## Genel kurallar

- **Piksel art değil.** Yumuşak, kenarı antialiased baskı görünümü (bkz. halftone platformlar). CRT filtresi zaten pikselleştirir.
- **Desen ve efekt önce shader.** Nokta deseni ve ışık dokuyla değil, shader ile (`Assets/Shader/` kalıbı, ör. `SpiralNode.shader`, `HazardCore.shader`).
- **Okunabilirlik gerçek arka planda ölçülür.** `Main Camera/LevelBackground` (şu an `M_BackgroundShapes`, kırık beyaz) ve `M_BackgroundHatch` (mavi). Geçici çekim kamerası bu quad'ı klonlamazsa düz mavi görünür (`docs/systems/background.md`).
- **Palet** (`docs/ui-research/palette.md`): mürekkep `#140C1C`, kırmızı `#FC1E00`, sarı `#FCAE04`, mavi `#597DCE`, teal `#289AA4`, kâğıt `#F1E6C7`.
- Mevcut bağlantılar: `FairyJar.intactVisual` / `brokenVisual` / `chainVisual` (kırılma ve düşüşte açılıp kapanır), `Fairy` kullanılmış hâlde `VisualObject` altındaki **tüm `SpriteRenderer`'ların** alfasını `SpentAlpha`'ya çeker.

## FJV1 · J2 Ben-Day kavanoz (#art)

- **Gövde:** boyunlu kavanoz silüeti, mevcut `BoxCollider2D`'ye oturur. İçi soluk kâğıt rengi (≈ %35 opak), üstünde teal nokta ızgarası. Noktalar ortada küçük (yarıçap ≈ adımın %6'sı), kenara doğru karesel büyür (adımın ≈ %48'i), satırlar yarım adım kaydırmalı. Adım, kavanoz genişliğinin ≈ 1/10'u.
- **Kontur:** aynı silüet iki kez, kaymış: kırmızı (%85) sağ-aşağı, teal sol-yukarı. Kayma, kontur kalınlığının ≈ yarısı. Mürekkep kontur yok.
- **Parlama:** sol üstte eğik, beyaz ince elips.
- **Kapak:** düz sarı dikdörtgen, ince mürekkep kontur.
- **Kırık hâl (`brokenVisual`):** gövdenin teal-şeffaf renginde, mürekkep konturlu 10–12 çokgen parça; savrulur, yerçekimiyle düşer, birkaç saniyede kaybolur. Kapak da düşer.
- Silüet tek sprite ya da mesh, desen ve kayık kontur shader'da olmalı.

## FJV2 · Z2 boncuk zincir (#art)

- **Görünüm:** ince mürekkep ip, üstünde eşit aralıklı boncuklar; renk sırası kırmızı → sarı → mavi, her boncukta ince mürekkep kontur. Boncuk çapı ≈ kavanoz genişliğinin %19'u, aralık ≈ çapın 1.3 katı.
- **Yol:** `FairyJarChain`'in çizdiği çizginin noktaları (tek zincir ya da **V**: iki tavan ucu, ortada kavanoz). Boncuklar her parça boyunca döşenir, eğik ve V hâlinde de doğru durur; boncuk yuvarlak kalır, döndürülmez. Uç noktalarını `FairyJarChain` belirler, bu task onu değiştirmez (ip `LineRenderer` olarak kalabilir).
- **Sallanma:** mockup'taki hafif salınım yalnızca görsel; kavanoz sabittir (spec kararı). Gerekli değilse ekleme.
- **Kopma:** yerçekimi çevrilince `chainVisual` bugün anında kapanıyor. Kopma anında birkaç boncuk saçılırsa yeter; zincir fiziği yok (spec hedef dışı).

## FJV3 · P5 peri ve çizgi roman ışığı (#art)

- **Peri (P1):** küçük beyaz-krem çekirdek (sarı-mürekkep kontur), iki yanda şeffaf açık mavi, hızlı çırpan kanatlar, çevresinde dönen 2–3 küçük dört köşeli yıldız. **Yumuşak radyal hale yok.**
- **Işık:** perinin çevresinde **yalnızca dörtgenlerden** oluşan 3 sert kenarlı, düzensiz çokgen. Boyları kavanoz genişliğinin ≈ 0.75 / 0.55 / 0.35 katı; kısa kalır, uzun koni yok. Yarı saydam sıcak krem-sarı (`≈ #FFCD82`), **screen** karışımı. Çakışan yerler basamaklı parlar, degrade yok. Kırık beyaz zeminde screen görünmediği için üstüne ince (%16) sıcak sarı normal katman eklenir. Her dörtgenin kenarında hafif kaydırılmış ince pembe (`≈ #FF5082`, %40) çizgi.
- **Hareket:** dörtgenler kendi hızlarında yavaşça döner (≈ 0.15 / −0.25 / 0.4 rad/s), boyları hafifçe titrer (±%3–5).
- **Sıralama (kullanıcı kuralı):** ışık kavanozun camının ve konturunun **üstünden** geçer, **peri ışığın üstünde** çizilir. Işık perinin üstünü asla kapatmaz.
- **Kullanılmış peri:** ışık da periyle birlikte sönükleşir. Işık bir `SpriteRenderer` ise `Fairy`'nin alfa döngüsü bunu zaten yapar. Değilse aynı alfayı uygula.
- Işık da periyle birlikte uçar ve hedef node etrafında döner.

## FJV4 · Peri/kavanoz görseli gamepad ve okunabilirlik testi (#test)

Kullanıcı yapar. Oda 6 (V zincir) ve `RoomNew-GravityTest` (tek zincir):
- Kavanoz, zincir ve peri kırık beyaz **Şekiller** ve mavi **Tarama** zemininde okunuyor mu? Işık özellikle Şekiller zemininde görünüyor mu?
- Peri ışığın arkasında kalıyor mu (kalmamalı)?
- Kırılma ve parçalar, kopma, kullanılmış perinin sönük ışığı, CRT altında görünüm.
- Notlar `feel-notlari.md`'ye.
