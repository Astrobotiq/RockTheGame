# Platform kuralları ve paylaşım

Kaynak: araştırma raporu §3 ve §5. Kontrol tarihi 2026-12-21. Fiyatlar ve sınırlar değişir; paylaşımdan önce resmi sayfadan doğrula.

## Tek ana dosya

Her platforma aynı ana dosya gider:
- **Görüntü:** 1080×1920 (9:16), H.264, yuv420p, 30 ya da 60 fps, `+faststart`.
- **Ses:** AAC 48 kHz stereo, 192 kbps, -14 LUFS, tepe en fazla -1 dBTP.
- **Süre:** 10–30 sn (en fazla 60 sn).
- **Boyut:** 250 MB altı.

**TikTok'tan indirilen dosya başka platforma atılmaz.** Instagram, başka uygulamanın filigranını taşıyan Reels'leri önermiyor. Her yere temiz ana dosya gider.

| Platform | Süre sınırı | Not |
|---|---|---|
| YouTube Shorts | 3 dk | 3 dakikaya kadar her dikey/kare video Shorts sayılır. Kapak videodan kare seçilerek belirlenir. |
| TikTok | 10 dk (API) | API'den gönderilen video doğrudan yayına çıkmayabilir: gelen kutusuna düşer ve 24 saat içinde elle yayınlanması gerekir. |
| Instagram Reels | 3 dk (öneri için) | Profil ızgarası kapağı ortadan 3:4 (1080×1440) kırpar. Kanca ortada kalmalı. |
| X | 2:20 (ücretsiz hesap) | Link yanıta konur. |
| Bluesky | 10 dk, 300 MB | |
| Threads | 5 dk | |
| Reddit | – | Kullanıcı elle atar. Her subreddit'in kendi kuralı var. |

## Güvenli kutu

Platform arayüzü ekranın kenarlarını kapatır: üstten yaklaşık %14, alttan %35, yanlardan %6. 1080×1920 tuvalde yazılar şu kutunun içinde kalmalı:

```
x: 120 – 960     y: 270 – 1250
```

- **Kanca yazısı:** kutunun üst kısmında, y ≈ 300–450.
- **Altyazı:** y ≈ 1050–1200 bandında.

## Yazı

- **Yazı tipi:** Varsayılan `Assets/UI/Fonts/Jost-800-Heavy.ttf`. Kalın, okunaklı ve Bauhaus çizgisine uyuyor. Yazı tipi henüz sabitlenmedi; kullanıcı başkasını seçebilir.
- **Kanca yazısı:** 3–7 kelime, yaklaşık 80–96 px, beyaz, 6–8 px koyu kontur. Kanca ilk kareden itibaren ekranda.
- **Altyazı:** Satır başına en fazla 2–4 kelime, yaklaşık 64–72 px. Söylenen kelime vurgulanır (karaoke tarzı).
- Yazı boyutu ve kesme sıklığı veriye değil, el yordamına dayanıyor. İlk videolarda kullanıcıya sor.

## Müzik ve ses

- **Öncelik oyunun kendi müziği.** En güvenli seçenek bu.
- **TikTok:** Markalı ya da ticari hesaplarda yalnızca Commercial Music Library serbest. Trend şarkıyı dosyaya gömmek telif riski.
- Lisanslı müzik ancak kullanıcı adını ve lisansını verirse kullanılır. Seçenekler: Epidemic Sound, Uppbeat, YouTube Audio Library, Pixabay.
- **GDD §13'teki üçüncü taraf parçalar kullanılmaz.**

## Yapay zekâ beyanı

- **YouTube:** Gerçekçi yapay zekâ içeriği beyan edilir. Altyazı, prodüksiyon yardımı ve kendi sesinin klonu bundan muaf.
- **TikTok:** Gerçekçi yapay zekâ ses ve görüntüsü etiketlenir.
- Plan dosyasına bunu yaz: `Yapay zekâ: yok / ses / görsel`.

## Platform metinleri

- **YouTube Shorts:** başlıkta kanca cümlesi ve `#shorts`, ilk 60 karakter kritik. Açıklamada 1–2 cümle; sayfa yayındaysa Steam linki.
- **TikTok:** Bir cümlelik açıklama ve 3–5 etiket (`#indiedev #gamedev #platformer #indiegame` + mekanik).
- **Reels:** TikTok'a benzer. Paylaşılmaya teşvik eden bir soru eklenebilir.
- **X:** Tek cümle ve video. Steam linki ilk yanıta gider, ana gönderiye link konmaz.
- **Bluesky / Threads:** Kısa ve samimi bir geliştirici sesiyle yaz; buradaki kitle çoğunlukla diğer geliştiriciler.
- **Reddit:**
  - **Başlık:** satış dili kullanma, merak uyandır ya da soru sor.
  - **Subreddit:** r/IndieDev, r/indiegames, r/platformers, r/gamedev (yalnızca geliştirme konuşması). Ayrıca kendi kendini tanıtma kuralını kontrol et: kural, gün ve flair.
  - Aynı içeriği aynı gün birden fazla subreddit'e atma.

Metinleri İngilizce yaz. Kullanıcı Türkçe bir kitle de isterse ayrıca Türkçe sürüm ekle.

## Paylaşım araçları

**Karar (2026-12-22, TASKS.md ST16):** Buffer ücretsiz plan (3 kanal, kanal başına aynı anda 10 planlı gönderi, API dahil).

| Platform | Nasıl |
|---|---|
| TikTok, Instagram, YouTube | Buffer üzerinden (MCP `https://mcp.buffer.com/mcp`). MCP araçları oturumda görünmüyorsa bu üçü de elle atılır. |
| X, Bluesky, Threads, Reddit | Kullanıcı elle atar. Plan dosyasına her biri için kopyalanmaya hazır metin, dosya yolu ve önerilen saat yazılır. |

Elle kanallar can sıkarsa seçenekler: Buffer Essentials (kanal başına $5/ay yıllık), ya da onay gerektirmeyen Bluesky ve Threads için kendi küçük paylaşım betiğimiz. TikTok ve YouTube'u kendi betiğimizle yapmak denetim istediği için seçenek değil.

Seçim öncesi karşılaştırma:

| Araç | Reddit | Fiyat (2026-12) | Claude bağlantısı |
|---|---|---|---|
| **Postiz** (bulut) | Var | $29/ay 5 kanal, $39/ay 10 kanal, ücretsiz plan yok | Her planda MCP, CLI ve API var. Skill: `npx skills add gitroomhq/postiz-agent`. |
| **Buffer** | Yok | Kanal başına $5/ay (yıllık ödemede), ücretsiz planda 3 kanal | Her planda MCP (`https://mcp.buffer.com/mcp`). TikTok ve Shorts'a video gönderimi doğrulanmadı. |
| Metricool | Yok | Ücretsiz planda X yok. API, Advanced planında ($53+) | |
| Ayrshare | Var | $149+/ay | Solo geliştirici için pahalı. |

Tuzaklar:
- **TikTok:** Denetimden geçmemiş uygulamalar yalnızca gizli paylaşım yapabiliyor. Bu durumda video gelen kutusuna düşer.
- **YouTube:** Proje başına günde yaklaşık 6 yükleme.
- **Reddit:** Kasım 2025'ten beri yeni API uygulamaları elle onaylanıyor ve onay reddedilebiliyor. Bu yüzden Reddit'e elle atılır.

Kurallar:
- Her paylaşımdan önce kullanıcıya platformu, dosyayı, metni ve zamanı göster, açık "evet" iste.
- Bir "evet" yalnızca o paylaşım içindir.
- Planlı paylaşım da paylaşım sayılır, onu da sor.
