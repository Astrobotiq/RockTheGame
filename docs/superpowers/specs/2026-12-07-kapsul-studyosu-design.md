# Kapsül Stüdyosu: tasarım

Tarih: 2026-12-07

## Niyet

Kullanıcı Steam kapsüllerini kendisi kurmak istiyor. Bunun için tarayıcıda çalışan bir editör olacak: oyunun node'ları ve Bauhaus/brütalist şekillerden oluşan bir kütüphane, iskeletiyle pozlanabilen ve vektörleri düzenlenebilen bir şeker kahraman, ve Steam boyutlarında bir tuval. Asıl amaç, 2026-12-06 kapsül araştırmasındaki sabit SVG kahramanı (`Rock The Game Kapsül Araştırması` artifact'ı, `dirs/A.svg`) kullanıcının kendi elleriyle düzeltebilmesi: pozu çözsün, kaydetsin, sonra değiştirsin.

## Hedefler

- Kahramanı tam pozlamak: gövde, iki ambalaj ucu, taç, pelerin, **iki kol** ve eldivenler, yüz.
- Kostüm vektörlerini (pelerin, taç, ambalaj uçları) nokta nokta düzenlemek.
- Node ve şekilleri tuvale koymak, taşımak, döndürmek, boyutlandırmak, katman sırasını değiştirmek.
- Steam'e yüklenecek PNG'leri doğrudan çıkarmak (A yolu, Claude'un kararı: kullanıcı A/B sorusunu yanıtlamadı, A önerilendi ve B'yi de kapsıyor).
- Pozu ve sahneyi kaydedip tekrar açmak.

## Hedef dışı

Animasyon, çok kullanıcılı düzenleme, yapay zekâ ile görsel üretimi, 3D.

## Anti-hedefler (çalışsa bile başarısızlık sayılır)

- **Pixel art görünüm.** Kullanıcı açıkça istemiyor. Her şey çizim gibi olacak: düzgün mürekkep kontur, düz renk ve basit cel gölge, parlak vurgu. Oyundaki 32 px sprite'lar yalnızca şekil referansı; hiçbiri büyütülüp kullanılmaz.
- El ile node arasında ip, zincir ya da çizgi. Kanca kolun kendisidir.
- Kolu unutan, kolu sabit bırakan bir rig.

## Kısıtlar

- Tek sayfa, derleme adımı yok: vanilla JS ile SVG. claude.ai artifact olarak yayımlanır.
- Gamepad değil fare/kalem ile kullanılır (araç kullanıcının kendisi için; oyunun gamepad kuralı burada geçerli değil).
- Renkler oyunun paletinden: kâğıt `#F1E6C7`, mürekkep `#140C1C`/`#1d1a24`, kırmızı `#FC1E00`, sarı `#FCAE04`, mavi `#597DCE`, mor `#97338A`, kol turuncusu `#FF6736`, sticker kremi `#fff8e6`, kobalt spiral çizgisi `#2343c8`.

## Yaklaşımlar

1. **2D SVG rig (seçilen).** Kahraman, kemik hiyerarşisi olan vektör parçalardan oluşur. Karakterin düz, sticker konturlu çizim dili doğrudan korunur; dışa aktarım SVG→canvas→PNG ile kayıpsızdır.
2. **three.js 3D model.** Kullanıcı 2D olmazsa diye önerdi. Düz çizim görünümünü bozar, kontur ve cel gölge için ekstra shader işi ister; bacaksız bir karakterde kazancı yok. Elendi.
3. **Hazır 2D animasyon aracı (Spine, DragonBones, Rive).** Rig iyi ama kapsül tuvali, node kütüphanesi ve Steam dışa aktarımı yok; iki araç arasında gidip gelmek gerekir. Elendi.

Claude 1'i seçti; kullanıcı yalnızca "2D yapamıyorsan 3D" dedi, yani 2D'yi tercih ediyor.

## Karakter rig'i

2026-12-07 düzeltmesi: ilk taslaktaki yatay şeker ambalajı yanlıştı. Kullanıcı oyundaki Player sprite'ından okunan dikey karakteri onayladı: üstte taç, ortada pembe kafa (`#ff51de`, sağ yarısı gölgeli), sağa bakan iki büyük göz (beyaz, mor `#97338a` kontur, göz kapakları), ağız yok, altta turuncu elbise (`#ff6736`, GDD'deki "pelerin" ucu), kollar elbisenin başladığı yerden çıkar.

Kemikler (ebeveyn → çocuk):

- **Kafa (kök):** açı, ezilme/uzama (0.4–2.5).
  - **Taç:** kafanın üstünde; açı ve boy tutamacı. Noktaları düzenlenir: sürükle, ekle, sil, sivri/yumuşak.
  - **Elbise:** kafanın altında; boy, genişleme, savrulma (eteği yana çeken tutamaç), açı. Noktaları taçla aynı şekilde düzenlenir. Detaylar: kıvrım sayısı, gölge, etek bandı (renk, kalınlık), desen (çizgili, puantiyeli, zikzak, renkli).
  - **Sol kol**, **sağ kol**: omuz (gövdeyle döner), dirsek ve el tutamacı. Omuzda ince, elde kalın esnek tüp. Varsayılan gövdenin arkasında, eldiven önde; her kol öne alınabilir. Kalınlık ayarı.
    - **Eldiven:** açık, yumruk, avuç, işaret, başparmak, tutuş (kullanıcı ek el pozları istedi). Yönü kola göre otomatik ya da elle.
    - **Node'a yapış:** el bir node'un üstüne bırakılınca kilitlenir ve yumruğa geçer; node taşınınca el de gider.
  - **Yüz:** göz boyu, konumu, göz bebeği, üst/alt kapak, bakış tutamacı; isteğe bağlı ağız ve allık.
- **Sticker kontur:** krem iç + mürekkep dış halka; kafa, gözler, taç, elbise ve kollar.
- **Renk:** kafa, taç, elbise, kollar, göz konturu.

Pozlar: adlandırılıp tarayıcıda kaydedilir. Hazır pozlar: çift sallanma, bırakış, uzanma, duruş, sevinç.

## Kütüphane

- **Oyun node'ları:** gökkuşağı halkalı kanca node'u, normal spiral (B2 "Nokta ve Çizgi", kobalt çizgi), ters spiral (A2 "Vasarely Kanatları"), lacivert boşluk + tüylü çivit diken şeridi. İlk sürümde bu dördü; çiçek, bounce pad, peri kavanozu sonra.
- **Bauhaus/brütalist şekiller:** daire, yarım daire, çeyrek daire, üçgen, kare/dikdörtgen, kalın çubuk, yay, zikzak, nokta deseni (halftone), ızgara. Dolu ya da konturlu, palet renkleri.
- **Doodle:** titrek keçeli kalem karalamaları (daire, üçgen, zikzak, kare).
- **Logo:** PNG/SVG yükleme ve basit yazı katmanı.

## Tuval ve sahne

- Boyut hazırları: Header 920×430, Main 1232×706, Small 462×174, Library 600×900, Vertical 748×896.
- Logo güvenli alanı ve %80 dikey güvenli bölge çizgileri (aç/kapa).
- Canlı küçük önizleme: 184×69 ve 120×45.
- Zemin: düz renk ya da kâğıt doku; isteğe bağlı CRT tarama.
- "Çizim" filtresi: konturlara hafif titreme (SVG turbulence), aç/kapa ve şiddet ayarı.
- Katman paneli: sıra, gizle, kilitle, çoğalt, sil. Geri al / yinele.

## Kaydet ve dışa aktar

- Sahne JSON olarak tarayıcıya otomatik kaydedilir, ayrıca dosya olarak indirilip yüklenebilir.
- PNG dışa aktarım: seçili boyut, 1x ve 2x.

## Builder'a kalanlar

Dosya içi yapı, tutamaç görünüşü, panel yerleşimi (ui-art-direction: Bauhaus + brütalist, sade), varsayılan kontur kalınlıkları, eldiven ve yüz çizimlerinin ayrıntısı (A.svg dilini koruyarak).
