# Seviye arka planları (shader) — kısa tasarım

*2026-11-26. Durum: onay bekliyor.*

## Amaç
Seviyelerin düz mavi arka planı yerine iki süs deseni. Oynanışta işlevleri yok: öne çıkmayacak, kafa karıştırmayacak.

**Olmayacaklar:** referanstaki yazılar ve çizgi roman paneli, kendi kendine hareket, elle yerleştirme, oyun bilgisi taşıyan herhangi bir şey.

## Mevcut durum
Arka plan `Main Camera`'nın düz rengi (`SolidColor`, açık mavi). Dünyada arka plan objesi yok. `Background` sorting layer'ında şu an dekor duruyor.

## İki stil
- **Şekiller:** kırık beyaz zemin; titrek, el çizimi kenarlı kare, dikdörtgen, üçgen ve daireler (çoğu yalnız kontur, azı dolu), küçük kare serpintileri ve dama kümeleri. Dolu ve kontur şekillerin kesiştiği yerde ara renk. Palet referanstan: kırmızı, pembe, turkuaz, sarı, mor, siyah.
- **Tarama:** mavi zemin üstüne iki yönlü, hafif düzensiz yeşil çapraz çizgiler.

## Yaklaşımlar
- **A — otomatik dağılım (seçildi):** tek shader şekilleri ızgara + tohumla serpiştirir. Yerleştirme işi yok; büyük kurgulu kompozisyon çıkmaz.
- **B — elle dizme:** shader tek şekil çizer, odalara elle konur. Kompozisyon serbest ama 22 oda için çok emek.

## Nasıl
- Kameraya bağlı, ekranı kaplayan tek bir quad; `Background` sorting layer'ında en geride (dekorun arkasında). Zoom değiştikçe boyu kameraya uyar.
- Desen dünya koordinatından hesaplanır: odalar kendiliğinden farklı görünür, zoom'da desen dünyayla birlikte ölçeklenir.
- Kamera hareket edince desen çok hafif kayar (parallax).
- Stil başına bir shader ve bir materyal. Sahnede hangisinin kullanılacağı materyal seçilerek belirlenir.
- Ayarlar materyalde: zemin rengi, güç (mürekkebin zemine karışma oranı), ölçek, yoğunluk, tohum, parallax.
- Kenarlar `fwidth` ile yumuşatılır (pixel art değil).

Başlangıç değerleri (göz kararıyla değiştirilecek): güç şekillerde 0.35, taramada 0.25; parallax 0.1 (0 = dünyaya sabit, 1 = ekrana yapışık).

## Kapsam dışı (ilk sürüm)
Oda başına farklı stil veya ton ve odalar arası geçiş. Önce iki stil sahnede beğenilmeli.

## Riskler
- İnce tarama çizgileri CRT filtresiyle kamera hareketinde kaynaşabilir; çizgi aralığı oyunda denenerek seçilir.
- Beyaz zemin, odalardaki beyaz blok ve daireleri görünmez yapabilir; zemin rengi bu yüzden ayarlanabilir.

## Doğrulama
Derleme temiz; iki stilin Game view ekran görüntüsü; hareket halindeki görünüm ve "dikkat dağıtıyor mu" kararı geliştiricide (gamepad ile).

## Uygulayıcıya kalan
Shader içi dağılım ve gürültü ayrıntıları, quad'ı süren küçük bileşenin yapısı.
