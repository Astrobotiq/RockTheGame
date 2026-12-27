# Mekanik dosyaları

`docs/GDD.md` oyunun ne olduğunu anlatır; bu klasör **nasıl çalıştığını** anlatır. Mekanik başına bir dosya: tasarım niyeti, ilgili script'ler, tunable'lar (`PlayerStatsSO` alanları), bilinen kenar durumlar.

Yeni bir özellik üzerinde çalışmaya başlamadan önce ilgili dosyayı oku; dosya yoksa oluştur.

## Dosyalar

| Dosya | Kapsam | GDD |
|---|---|---|
| [`room-transition.md`](room-transition.md) | Otomatik komşuluk, oda izleyici, çıkış işareti, ek alan, denetim | §5 |
| [`level-tools.md`](level-tools.md) | Oda kurma araçları (editör): buradan oyna, "nokta hangi odada" | — |
| [`movement-core.md`](movement-core.md) | Celeste tarzı koşma, zıplama, tek yerçekimi kuralı, havaya giriş profilleri, coyote/buffer, 8 yön dash, hyper/super/wallbounce, hit-stop | §5.1, §5.2 |
| [`grapple.md`](grapple.md) | Hedef seçimi, yerden kanca (gevşek ip), tek kanca, çift kanca, slingshot (yönlü büyük dash), dönen node, spiral node | §5.2 |
| [`wall-movement.md`](wall-movement.md) | Tırmanma ve dayanıklılık, kayma, duvar/tırmanma zıplaması ve iade, climb hop | §5.2 |
| [`gravity.md`](gravity.md) | Yerçekimi alanları: yön işareti, bölge ve takipçi, yerçekimi node'u, takla görseli, test odası | §6.2 |
| [`death-respawn.md`](death-respawn.md) | Ölüm anı, respawn dizisi, neyin sıfırlandığı, checkpoint'ler | §5.3 |
| [`fake-reset.md`](fake-reset.md) | Sahte sıfırlama: ölüm sayacı odası, sahte "1. seviye", şaka odası; durum SO'su, respawn noktası kanalı | §5.3, §7 |
| [`platforms.md`](platforms.md) | Sürücü + strateji, taşıma, tetiklenen/kırılan/tek yönlü platform, launch pad, wrapping | §6.2 |
| [`hazards.md`](hazards.md) | Diken, asit, hareketli/hızlanan/dönen/akan ölümcül nesneler | §6.2 |
| [`collectibles.md`](collectibles.md) | Yıldız, anahtar-kapı, slingshot yenileyici, tek nefeste yıldız, envanter | §5.3, §6.2 |
| [`swing-tutorial.md`](swing-tutorial.md) | Oda 5 ilk node: zıpla, zaman yavaşlar ve tepede durur, kolu çevir, ateşle, tutun; akış, zaman yazımı, ipuçları, ölçümler | §5.2, UI |
| [`dash-jar-tutorial.md`](dash-jar-tutorial.md) | Oda 6 kavanoz: tepede zaman durur, kavanoza dash at, hak yenilenince slingshot at; akış, güvenceler, ipuçları | §6.2, UI |
| [`slingshot-tutorial.md`](slingshot-tutorial.md) | Oda 10 sapan: N1 ve N2'de iki kez, hak bitince kelebeğe dash, kelebekten sonra yukarıdan inen N3'te tekrar; akış, kelebek ve N3 girişi, ipuçları, ölçümler | §5.2, UI |
| [`ghost-screen.md`](ghost-screen.md) | Öğretici odadaki hayalet ekranı: CRT dışı pano, tel kafes gösterim, tuş sırası, kayıt aracı, oda 10 ekranı | UI |
| [`pause.md`](pause.md) | Start ile duraklat/devam, `timeScale`, ses/titreşim, çok oyunculuda kapalı | §11 |
| [`ui-motion.md`](ui-motion.md) | UI hareket kuralları ve kontrol listesi: yay, poz, kayan imleç, giriş; UI donuk bırakılmaz | UI |
| [`room-title-card.md`](room-title-card.md) | Odaya girişte çıkan başlık kartı: levha, kiriş, ekstrüde numara, şerit; tetik, zamanlama, tunable'lar | UI |
| [`npc-dialogue.md`](npc-dialogue.md) | NPC diyalog levhası: köşede küçük beton levha, harf harf yazım, oyuncuyu kapatınca köşe değiştirme/soluklaşma; tetik ve satır seçimi | §7, UI |
| [`camera.md`](camera.md) | Takip (`CameraRig`), oda override'ı, konumla algılanan bölgeler, `FrameArea` çerçevesi, blend ve confiner, editör araçları | — |
| [`touch-animation.md`](touch-animation.md) | Dekorda temasta tek seferlik animasyon (`TouchAnimationTrigger`): tabela, zincir vb. için tekrar kullanılan bileşen | — |
| [`background.md`](background.md) | Seviye arka planı: tarama ve şekil shader'ları, kameraya bağlı quad, ayarlar | — |
| [`player-outline.md`](player-outline.md) | Oyuncu konturu: birleşik siluet maskesi, kâğıt + mürekkep halkası, `PlayerOutline` rendering layer kuralı | UI |
| [`klip-cekme.md`](klip-cekme.md) | Editör klip aracı: Select+Y/B ile OBS replay/kayıt, titreşim geri bildirimi, 9:16 dikey kamera, OBS kurulumu | — |
| [`playtest-kaydi.md`](playtest-kaydi.md) | Uzaktaki tester'ın oturum kaydı: playtest build'i, dosyalar, oda raporu, ölümleri hayaletle izleme | — |
| [`clockwork.md`](clockwork.md) | Çarklı güneş makinesi (Da Vinci çizimi) ve oda süre sınırı (güneş saati): prefab, çark bağlama, ayarlar | §6.2, §8 |
| [`flower.md`](flower.md) | Çiçek node'u: zamanlı kanca noktası, ritim ve görünüm SO'ları, Çiçek Zamanlayıcı penceresi | §5.2 |
| [`multiplayer.md`](multiplayer.md) | Hayalet rakip, yarış ve birlikte modları, bayrak cezası, taşıyıcılar, yarış kaydı (MP 1 kodda: assembly, taşıyıcı arayüzü, mesajlar) | §9 |

Her dosyada aynı bölümler var: tasarım niyeti, nasıl çalıştığı, tunable'lar (asset'teki gerçek değerler), kod yolları ve **bilinen kenar durumlar / GDD ile farklar**. Son bölüm, kodun GDD'den ayrıldığı yerleri listeler; hangisinin doğru olduğu geliştiricinin kararıdır.

Dosyalar 2026-10-05'te koda karşı doğrulandı. Kod değiştiğinde ilgili dosyayı güncelle ve "Son kod doğrulaması" tarihini yenile.

Henüz dosyası olmayan sistemler (gerektiğinde oluştur): ses, titreşim (`HapticManager`).

**Test odaları** `Assets/Scenes/TestRooms.unity` sahnesinde (2026-11-30'da `NewScene`'den ayrıldı; build listesinde değil). Birinde oynamak için `Tools > Seviye Başlatıcı` penceresinde odanın yanındaki ▶ (sahneyi açar, o odadan Play; `startingRoom` değişmez, seçim `SessionState` ile `LevelBootstrapper`a gider).
