# Steam sayfası hazırlığı

*2026-12-06. Amaç: wishlist toplamak. Sayfa açılmadan da sosyal medyada paylaşım yapılabilir (kullanıcı kararı, 2026-12-22; 2026-12-06'daki "sayfa açılmadan paylaşım yok" kuralı kaldırıldı); açılış haftası asıl duyuru dalgasıdır.*

Paylaşım hesabı: **Claustrophobic Astronaut** (geliştirici kimliği). Oyunun kendi adıyla hesap açılmaz (kullanıcı kararı, 2026-12-22).

## Görevler ve ayrıntılar

### ST1 — Steamworks hesabı
- partner.steamgames.com, Steam Direct ücreti (bildiğimiz kadarıyla $100, oyun başına), vergi formu ve banka bilgisi.
- Doğrulama günler sürebilir; bu yüzden ilk iş. Ödeme ve kimlik bilgilerini kullanıcı kendisi girer.
- Yayıncı adı: Claustrophobic Astronaut.

### ST2 — Sosyal medya hesap adları
- Instagram, X, Bluesky, TikTok, YouTube, Reddit (kişisel), Threads: aynı kullanıcı adı (uzun ad karakter sınırına takılabilir, ör. `@claustroastro`; her yerde aynı).
- Oyun adıyla ("Rock The Game") ayrı hesap açılmaz; taklit olursa platforma şikâyet edilir (2026-12-22). ST2 tamam.
- Profil fotoğrafı geçici olabilir.

### ST3–ST7 — Kapak görselleri
- Promptlar: bu konuşmada verilen 6 konsept + dikey sürüm (bkz. aşağıdaki "Promptlar"). Referans olarak Play Mode'dan güncel bir ekran görüntüsü eklenir (karakter + kanca node'u + arka plan aynı karede). `docs/moodboard/` eski, kullanılmaz.
- Yazı/logo yapay zekâya yazdırılmaz; ST5'te ayrı yapılır.
- **Yapay zekâ bildirimi:** üretilen görsel temel olarak kullanılırsa Steamworks içerik anketinde bildirilir (üstünden çizmek yükümlülüğü kaldırmaz). Yalnızca kompozisyon taslağı olarak kullanılıp sıfırdan çizilirse bildirilecek bir şey kalmaz.
- Seçerken görseli küçültüp bak: arama sonuçlarında çok küçük görünür.
- Boyutlar (Steamworks'te güncelini kontrol et): başlık 920×430, küçük 462×174, ana 1232×706, dikey 748×896, kütüphane 600×900, kütüphane arka planı 3840×1240, kütüphane logosu (şeffaf PNG).

### ST8 — Ekran görüntüleri
- En az 5, 1920×1080, Play Mode'dan, CRT dahil. Oyunu satan anlar: çift kanca sallanma, sapan, yerçekimi bölgesi, saat node'u, gitar telli kapı.
- HUD görünebilir; geçici/yarım görseller (beyaz placeholder bloklar) kadraja girmesin.

### ST9 — Açıklama metni
- Kısa açıklama (~300 karakter), uzun açıklama (özellik listesi + birkaç GIF yeri), etiketler (ör. Platformer, Precision Platformer, 2D, Pixel Graphics, Difficult, Online PvP).
- Taslağı Claude yazabilir; ses kullanıcının.

### ST10–ST12 — Fragman
- Kaynak: klip düzeninden biriken arşiv (KC görevleri, `docs/superpowers/plans/2026-12-06-klip-cekme.md`).
- 30–60 sn, ilk 5 saniyede kanca. Ses: müzik ağırlıklı; oyunun geçici sesleri kısılır ya da hiç kullanılmaz. Müzik lisanslı ya da sipariş; GDD §13'teki üçüncü taraf parçalar (ör. "The Skeleton Dance") **kullanılmaz**.
- Dikey kesimi (9:16) sosyal medya için ayrıca çıkar.

### ST13 — Küçük boyut ve okunabilirlik testi
- Kapaklar ve ekran görüntüleri Steam'in küçük gösterimlerinde okunuyor mu (462×174'te logo seçiliyor mu), fragmanın ilk 5 saniyesi sessiz izlenince anlaşılıyor mu.

### ST14 — Sayfayı gir ve incelemeye gönder
- Steamworks'te mağaza sayfası: görseller, metin, fragman, etiketler, sistem gereksinimleri, içerik anketi (yapay zekâ bildirimi dahil). "Coming Soon" olarak incelemeye gönder. İnceleme birkaç iş günü sürer (Valve'ın güncel süresine bak).

### ST15 — Yayın kontrolü ve açılış haftası
- Sayfa yayındayken mağaza ve mobil görünümü kontrol et, wishlist düğmesi çalışıyor mu.
- Açılış haftası paylaşım takvimi ayrı hazırlanır (sosyal medya + Reddit elle).

## Promptlar

Her konsept promptunun sonuna **ortak stil bloğu** eklenir. Her seferinde güncel bir ekran görüntüsü referans olarak verilir.

**Ortak stil bloğu**
```
Style: bold, saturated, playful but slightly unhinged. Palette and world from the attached screenshot: an off-white paper background covered in wobbly hand-drawn geometric doodles (outlined squares, triangles, circles, small checker clusters) in red, pink, turquoise, yellow and purple, Bauhaus/Memphis feel; deep navy-blue voids; chunky peach-orange ground blocks with a hot-pink frosting trim; fuzzy indigo-violet spike clusters; glowing concentric rainbow-ring hook nodes (red, orange, yellow, teal, cream); bright green blocks; red-and-yellow striped candy-shop awning platforms. Subtle CRT TV feel: faint scanlines, slight screen curvature and chromatic fringing at the edges. Strong silhouette that reads at thumbnail size. Leave clear empty space at the top for a title logo. No text, no letters, no logos.
```

**1. Sallanmanın tepe noktası**
```
Key art for an indie action platformer. The hero is a small, cute wrapped-candy character (see attached reference): one twisted end of the wrapper is a crown, the other is a flowing cape. The hero is at the very top of a huge swing arc, grappling ropes shooting from both hands to two glowing rainbow-ringed hook nodes far apart. Motion blur and wind on the cape, a big confident grin. Far below, a deep navy void lined with fuzzy indigo spike clusters. Low camera angle, dramatic perspective, the feeling of flying. 16:9.
```

**2. Sapan fırlatışı**
```
Key art for an indie action platformer. The wrapped-candy hero (see attached reference; one twisted wrapper end is a crown, the other a cape) is stretched back like a slingshot, both grappling ropes anchored to the same glowing rainbow-ringed node, ropes taut and vibrating. The very next instant is implied: speed lines, a shockwave ring, debris and candy-wrapper sparkles. Tight, punchy composition, hero in the lower third, the node glowing at the top. 16:9.
```

**3. Tüplü televizyondan taşan dünya**
```
Key art: an old 1990s CRT television on a living-room carpet, seen at a slight angle. The game world is bursting out of the screen into the real room: peach platforms with pink frosting, striped awning platforms, fuzzy indigo spikes and paper doodle shapes spilling onto the carpet. The wrapped-candy hero (see attached reference; one twisted wrapper end is a crown, the other a cape) is swinging out of the screen on a grappling rope toward the viewer. Inside the screen, glowing rainbow-ringed hook nodes. Warm lamp light in the room, cool glow from the screen. 16:9.
```

**4. 3D oyuncak diorama**
```
Key art rendered as a tactile 3D toy diorama: a glossy vinyl-toy hero shaped like a wrapped candy (see attached reference; the twisted wrapper ends form a crown and a cape), tilt-shift photography, shallow depth of field. A miniature level built from clay and plastic: peach platforms with piped pink frosting like a cake, red-and-yellow striped awning platforms, fuzzy indigo spike clusters made of felt, rainbow-ringed hook nodes made of stacked colored discs, and a backdrop of off-white paper with hand-drawn doodle shapes. The hero mid-air on two grappling strings over a deep navy gap. Studio lighting with a soft rim light. 16:9.
```

**5. Dikenli dikey boşluk**
```
Key art: looking up a tall vertical shaft. The wrapped-candy hero (see attached reference; one twisted wrapper end is a crown, the other a cape) clings to a wall with one hand, the other grappling rope fired upward toward a glowing rainbow-ringed node near the top. The walls are lined with fuzzy indigo-violet spike clusters, a green block slides across the shaft, and a deep navy void yawns at the bottom of the frame. A faint ghostly trail of the hero's previous failed attempts fades behind them, hinting "one more try". Tense but fun mood. 16:9.
```

**6. Gitar telleri ve penalar**
```
Key art: the wrapped-candy hero (see attached reference; one twisted wrapper end is a crown, the other a cape) swings through a level where giant guitar strings stretch across a door like a gate, each string a different color. Guitar picks float in the air like keys, one just snatched by the hero mid-swing, a string snapping with a bright shockwave. Rainbow-ringed hook nodes, peach ground blocks with pink trim, off-white doodle background. Energetic, rock-concert lighting from below. 16:9.
```

**Dikey sürüm** (beğenilen görselin altına)
```
Recompose the same scene as a vertical 2:3 poster (600x900). Keep the hero, palette and style identical; move the empty logo space to the top third.
```
