---
name: oyun-videosu
description: Rock The Game için kısa dikey tanıtım videosu (TikTok, YouTube Shorts, Reels, X, Bluesky, Threads, Reddit) baştan sona üretir. Sırayla fikir yazar, çekim listesi verir, gerekiyorsa seslendirme, müzik ya da görsel ister, ffmpeg ile kurgulayıp doğrular, platform metinlerini yazar ve kullanıcı onay verirse paylaşır. "video fikri", "tiktok/shorts/reels videosu", "tanıtım klibi", "devlog videosu", "videoyu kurgula/montajla", "videoyu paylaş" gibi isteklerde ve yarım kalan bir videoya devam ederken kullan.
---

# Oyun videosu: fikirden paylaşıma

Bir video, aşağıdaki altı adımdan sırayla geçer. Adımlar atlanmaz. Her adımın sonunda video dosyasındaki `Durum` satırı güncellenir. Böylece sonraki oturum kaldığı yerden devam eder.

Araştırmanın tamamı: `docs/pazarlama/reports/Oyun için kısa video pazarlaması.md`. Bu skill onun uygulanabilir özeti.

## Dosyalar ve klasörler

| Ne | Nerede | Git'e girer mi |
|---|---|---|
| Video listesi (hangi video hangi adımda) | `docs/pazarlama/videolar/README.md` | Evet |
| Bir videonun planı, çekim listesi, metinleri | `docs/pazarlama/videolar/<slug>.md` | Evet |
| Ham kayıt, ara dosyalar, çıktı | `$USERPROFILE/Videos/RockTheGame-Videolar/<slug>/{ham,ara,cikti}` | **Hayır**, repoya video koyma |

`<slug>` = `YYYY-AA-GG-kisa-ad` (ör. `2026-12-21-cift-kanca-dongu`). Plan şablonu: `references/plan-sablonu.md`.

## 0. Durum

1. `docs/pazarlama/videolar/README.md`'yi oku. Yarım kalan bir video varsa kullanıcıya söyle ve o videonun planındaki `Durum`'dan devam et. Yeni video istenmişse 1. adıma geç.
2. `ffmpeg -version` çalışmıyorsa dur. Kurulum için şu komutu öner: `winget install Gyan.FFmpeg`. Yeni terminalde PATH'e girer. Bash'te bulunamazsa `references/kurgu.md` → "ffmpeg'i bulmak" bölümüne bak.

## 1. Fikir

Oku: `docs/GDD.md` §1, §5.2, §6.2 (mekanikler), `git log --oneline -30` (yeni eklenen mekanik ve görseller), `references/formatlar.md`, video listesi (aynı fikri tekrarlama).

Kullanıcıya **3 fikir** sun. Her fikirde şunlar olsun:
- **Format:** `references/formatlar.md`'deki adıyla.
- **İlk saniye:** ekranda ne görünüyor? Logo, menü ve yavaş açılış olmaz.
- **Kanca yazısı:** ekranın üstünde 3–7 kelime. Dili İngilizce olmalı, çünkü kitle uluslararası. Kullanıcı başka bir dil isterse onu kullan.
- **Süre:** 10–30 sn. Videonun sonu başına bağlanıp döngü oluşturabiliyorsa bunu belirt.
- **Gereken çekimler:** oda, mekanik, kaç deneme.
- **Senden istenecekler:** seslendirme, müzik, eski görüntü vb. Hiçbiri gerekmiyorsa "yok" yaz.

Kullanıcı seçer, isterse değiştirir. Seçimden sonra plan dosyasını oluştur, video listesine satır ekle. `Durum: çekim`.

Fikri kendin seçme. Videonun nasıl hissettirdiğine kullanıcı karar verir.

## 2. Çekim

Oyunu Claude oynayamaz. Kaydı kullanıcı gamepad ile alır. Claude çekim listesini yazar ve dosyaları toplar.

1. Plan dosyasına **çekim listesi** yaz. Her çekim için: oda (prefab adı, ör. `RoomNew-10`), ne yapılacak, yaklaşık süre, hangi tuş.
   - **Select+Y:** son 30 saniyeyi kaydeder (replay buffer). Varsayılan budur: oynarken iyi bir an olunca basılır.
   - **Select+B:** kaydı başlatır ve bitirir. Planlı, uzun çekimler içindir.
2. Kullanıcıya hazırlığı hatırlat:
   - OBS açık olmalı, WebSocket açık olmalı ve replay buffer başlatılmış olmalı.
   - Şifre Unity'de `Rock The Game/Klip/Klip tetiği` penceresine girilir.
   - Kurulumun ayrıntısı `docs/klip-cekme-deneme.md` içinde.
   - OBS şifresini Claude okumaz, girmez ve kimlik doğrulamayı kapatmaz.
3. Play Mode'a girmeden önce kullanıcıya sor. Editör kullanıcının canlı oturumudur.
4. Başlangıç saatini not et. Kullanıcı "bitti" deyince OBS kayıt klasöründe o saatten sonra oluşmuş dosyaları bul. Klasör `%APPDATA%/obs-studio/basic/profiles/*/basic.ini` içindeki `RecFilePath` satırında yazar, şu an `C:\Users\e-r-e\Videos`. Dosyaları videonun `ham/` klasörüne **kopyala**; kullanıcının asıl kayıtlarını taşıma ve silme.
5. Her ham dosyaya `ffprobe` uygula ve boyut, süre ve fps'i plana yaz. Tuval yan yanaysa (genişlik/yükseklik oranı 16:9'dan geniş) `references/kurgu.md` → "Yan yana kayıt" bölümüne bak.
6. Hangi anın kullanılacağını bulmak için temas sayfası çıkar ve oku (`references/kurgu.md` → "Temas sayfası"). Emin değilsen kullanıcıya hangi saniyelerin iyi olduğunu sor.

Durağan görsel gerekirse `unity command capture_game_view` kullan (CLAUDE.md'deki yol kuralları geçerli).

**İkinci yol: Unity Recorder ile senaryolu çekim.** Çekim basit, yazılabilir bir hareketse kayıt gamepad olmadan alınabilir. Örnekler: yürüme, el sallama, bir mekaniğin tek gösterimi.
- `com.unity.recorder` 5.1.8 kurulu.
- Örnek: 18 Aralık'taki el sallama klibi, 1080×1920, 60 fps. Kodu `Assets/ClaudeTmp/WaveClipDirector.cs`, sahnesi `Assets/ClaudeTmp/WaveClip.unity`.
  - Oyuncunun yerine geçen bir `IInputReader` yazılır.
  - `RecorderController` + `GameViewInputSettings` ile 1080×1920 kaydedilir.
- Play Mode'a girmeden önce sor.
- Zor oynanış (sallanma zinciri, kıl payı geçiş) için bu yol uygun değil; onu kullanıcı oynar.

`Durum: istekler` (bir şey isteniyorsa) ya da `Durum: kurgu`.

## 3. Kullanıcıdan istekler

İhtiyacı **tek mesajda, açık bir liste** halinde iste ve cevap gelene kadar bekle. Kullanılabilecek istekler:

- **Seslendirme:** cümle cümle metin yaz. Her cümle videonun hangi saniyesine denk geliyor ve kaç saniye sürmeli, bunları da yaz. Dosya biçimi WAV, 48 kHz, mono. Dosyanın yeri `.../<slug>/ham/ses.wav`. Kullanıcıyı sessiz bir odada, mikrofona yaklaşık bir karış mesafeden kaydetmeye yönlendir; temizliği Claude yapar.
  - Yapay zekâ sesi kullanılacaksa (ElevenLabs vb.) bunu kullanıcı seçer. Gerçekçi bir yapay zekâ sesi YouTube'da ve TikTok'ta beyan edilmelidir; plana bunu not et.
- **Müzik:** önce oyunun kendi müziğini kullan. Lisanslı bir parça gerekiyorsa adını ve lisansını kullanıcı verir. GDD §13'teki üçüncü taraf parçalar **kullanılmaz**. TikTok'taki trend sesleri dosyaya gömülmez.
- **Görsel:** eski bir ekran görüntüsü ya da önce/sonra için eski kayıt gerekebilir. Logo veya kapak gerekiyorsa da burada iste. Dosyanın nereye konacağını söyle.

Hiçbir şey gerekmiyorsa bu adımı tek satırla geç.

## 4. Kurgu

Tarifler `references/kurgu.md` içinde. Kurallar `references/platformlar.md` içinde. Sırası şöyle:

1. Kes: plandaki saniyelerle.
2. 9:16'ya getir: 1080×1920. Dikey kayıt yoksa oyuncuyu kadraja alan kırpma yap ya da bulanık arka plan kullan.
3. Ses: oyun sesi, müzik ve seslendirmeyi karıştır. Seslendirme girince müziği kıs. Sonra loudnorm ile -14 LUFS'a getir.
4. Yazılar: kanca yazısı ilk saniyeden itibaren ekranda olsun. Seslendirme varsa altyazı ekle. Yazılar güvenli kutunun içinde kalsın: x 120–960, y 270–1250.
5. Son: "Wishlist on Steam" yazısı yalnızca Steam sayfası yayındaysa eklenir. Yayında değilse son karta oyunun adını koy ya da hiçbir şey koyma. Döngü kuruluyorsa son kart konmaz.
6. Çıktı: `cikti/<slug>.mp4`. Biçim: H.264 (NVENC), AAC, 30 ya da 60 fps, `+faststart`.

Ara dosyalar `ara/` klasörüne gider. Komutları plan dosyasındaki "Kurgu komutları" bölümüne yaz ki aynı videonun yeni sürümü tekrar üretilebilsin.

## 5. Doğrulama

1. `bash .claude/skills/oyun-videosu/scripts/dogrula.sh <cikti.mp4>` komutunu çalıştır. Betik çözünürlüğü, süreyi, kodeği, ses seviyesini, siyah ve donuk kareleri denetler ve temas sayfası çıkarır.
2. Temas sayfasını `Read` ile **gözle kontrol et**. Bakılacaklar:
   - Kanca ilk karede mi?
   - Yazı güvenli kutuda mı?
   - Oyuncu kadrajda mı?
   - Bitmemiş görseller (beyaz placeholder) görünüyor mu?
3. Videoyu `SendUserFile` ile kullanıcıya gönder ve izlemesini iste. His ve tempo kararı kullanıcının. Düzeltme isterse 4. adıma dön ve plana `v2`, `v3` diye sürüm yaz.

Betik bir hata verirse ya da kullanıcı izleyip onay vermediyse video "hazır" sayılmaz.

`Durum: metin`.

## 6. Metinler ve paylaşım

1. Plan dosyasına her platform için ayrı metin yaz. Kurallar `references/platformlar.md` içinde. Kısaca:
   - **YouTube Shorts:** başlık + açıklama.
   - **TikTok / Reels:** kısa açıklama + 3–5 etiket.
   - **X:** tek cümle; Steam linki ilk yanıta gider.
   - **Bluesky / Threads:** kısa, samimi.
   - **Reddit:** başlık + hangi subreddit + subreddit kuralı. Reddit'e her zaman kullanıcı elle atar.
2. Kapak karesi için en iyi anın saniyesini plana yaz.
3. **Paylaşım kapısı:**
   - Steam sayfasının açılması beklenmez. Sayfa yayında değilse metinde Steam linki yerine "wishlist yakında" gibi bir ifade kullan.
   - Bir paylaşım aracı bağlıysa, ne paylaşılacağını tek tek göster: hangi platform, hangi dosya, hangi metin, ne zaman. Her paylaşım için açık "evet" bekle. Paylaşım geri alınamaz, herkese açıktır.
   - Elle atılan kanallar (X, Bluesky, Threads, Reddit; Buffer bağlı değilse hepsi) için dosya yolunu ve kopyalanmaya hazır metni plana yaz. Hangi kanalın nereden gittiği `references/platformlar.md` → "Paylaşım araçları" bölümünde. Hesap açmak, şifre ve API anahtarı işleri kullanıcınındır.
4. Paylaşıldıysa linkleri plana yaz. Durumu `paylaşıldı` yap. 2–3 gün sonra izlenme ve wishlist sayısını kullanıcıdan iste ve plandaki "Sonuç" bölümüne yaz; sonraki fikirler buna göre seçilir.

## Yapma

- Videoyu, kaydı ya da ara dosyayı repoya koyma.
- Kullanıcının OBS klasöründeki kayıtları silme ya da taşıma.
- Onay almadan Play Mode'a girme, sahne ya da prefab kaydetme.
- Onay almadan hiçbir yere paylaşım yapma. Hesap açma, şifre girme, API anahtarı yazma.
- Oyunda olmayan bir şeyi gösterme (sahte oynanış, yapay zekâ ile üretilmiş oynanış).
- Bir videoda birden fazla ana fikir anlatma.
