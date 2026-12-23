# 2026-12-21-barda-1-tanisin: This is Barda

Durum: çekim
Format: Seri "Barda" 1/4 (karakter tanıtımı, her bölüm bir yetenek)
Yapay zekâ: yok (seslendirme kullanıcının kendi sesi)
Medya: $USERPROFILE/Videos/RockTheGame-Videolar/2026-12-21-barda-1-tanisin/

## Seri
| # | Yetenek | İlk kare | Son (sonraki bölüme köprü) |
|---|---|---|---|
| 1 | Koşma, zıplama | Barda zıplamanın tepesinde | Eldiven duvara değer |
| 2 | Tırmanma | Duvarda asılı, eldivenler duvara kıvrılmış | Bir dash anı |
| 3 | Dash | Dash'in ortası | Kol bir node'a uzanır |
| 4 | Sallanma | Çift kancayla geniş sallanma | Açık (sapan, yerçekimi...) |

Her bölüm tek başına anlaşılmalı: açılışta `BARDA` adı ve bölümün yeteneği yazılı. Kullanıcı haftada en az 2 video çıkarabileceğini söyledi (2026-12-21).

## Fikir
- **İlk saniye:** Barda soldan koşarak girer; `THIS IS BARDA.` ilk kareden ekranda.
- **Kanca yazısı:** `THIS IS BARDA.` (tek satır, 96 px)
- **Süre:** ~16 sn. Barda sonraki odaya geçer, karşısında duvar (2. bölüme köprü). Son kart yok.
- **Ses:** oyun sesi + kullanıcının seslendirmesi; her cümle altyazı olarak da yazılır (ses kapalı izlenebilsin).

## Akış ve seslendirme metni
Seslendirme İngilizce. Süreler tahmini; ses gelince kurgu kayar. `THIS IS BARDA.` ilk kareden ekranda (giriş yavaş olduğu için kanca yazıyla taşınır).

| Saniye | Görüntü | Barda söyler (altyazı) |
|---|---|---|
| 0–2,7 | Soldan girer, el sallar | "Hi! I'm Barda." |
| 3–5 | Üç zıplama | "I run. I jump. Over spikes, mostly." |
| 5–8 | Yol | "My dev loves Celeste... so yeah, I move like this." |
| 8–11 | Kolay engeller | "Shout out to Madeline!" |
| 11–14 | Sonda el sallar, sağdan çıkar | "Follow me. Tomorrow I'll show you what else I can do!" |

Ses (2026-12-21): Barda birinci tekil şahısla konuşur. Kullanıcı kendi sesiyle okur; konuşmadan konuşmaya yapay zekâ ses dönüştürücü kadın sesine çevirir, vurgu ve zamanlama kullanıcınındır. Araç seçilmedi (öneri: ElevenLabs Voice Changer). Gerçekçi yapay zekâ sesi TikTok ve YouTube'da beyan edilir.
"Tomorrow" sözü: 2. bölüm ertesi gün yayında olmalı; seri bölümleri paylaşımdan önce hazır tutulur.

## Seviye planı (v2, 2026-12-21, kuruldu; seviye5 kaydı ~14 sn)
Kullanıcı isteği: Barda soldan girer, ortada el sallar; ilerisi zıplamayı gerektirir; 3 zıplamadan sonra seviyenin geri kalanını yavaşça bitirip sonraki seviyeye geçer. v1 (havadan iniş, kadraj içinde rastgele zıplama) bırakıldı.

Birim = 1 karo. Zemin üstü y=3. Kamera ortho 7 (kadraj ~7,9 × 14 karo), Barda'yı yatayda takip eder, y sabit.
| Bölüm | x (karo) | İçerik |
|---|---|---|
| Giriş | 0–14 | Düz zemin. Barda x −4'ten (kadraj dışı) koşarak girer, x 7'de durur, el sallar |
| Zıplama 1 | 14–17 | 3 karo boşluk, dibinde diken. Zemin x 17–20 |
| Zıplama 2 | 20–26 | +2 karo basamak |
| Zıplama 3 | 26–29, 29–36 | 3 karo dikenli boşluk, karşıda +3 çıkıntı (basamaktan +1) |
| Yol | 36–111 | x 36–42 +1 basamak, sonra düz zemin; üç kolay engel: 1 karo tümsek (54–55), 2 karo dikenli boşluk (70–71), 1 karo tümsek (86–88). Barda koşarak geçer (yavaş yürüme yok) |
| Çıkış | 111 | Oda sınırı; kamera x 107 civarında durur. Barda orada el sallar, zemin x 130'a kadar sürer, Barda kadrajın sağından çıkar |

- Zıplama ölçüleri hareket değerlerinden tahmin (MaxRun 12,9, JumpSpeed 15): +3 karo ve 3 karo boşluk rahat geçilir olmalı; ilk denemede ölçülür.
- Tek oda; oda geçişi yok (kullanıcı 2026-12-21: Barda kameranın sağından çıksın, çıkmadan el sallasın). Sahne NewScene'in kopyası (`BardaSeviye.unity`), yöneticiler ve Cinemachine kamerası oyundaki gibi.
- Oda sınırının yüksekliği kadrajdan biraz büyük olmalı (14,8 / ortho 7); tam eşitse Confiner2D kamerayı odanın ortasına kilitler.
- Oyunda yavaş yürüme yok (hareket dijital, `RunMath.MoveX` eşiği); "yavaşça" bölümü koşarak geçiyor.
- Zemin karoları komutla döşendikten sonra CompositeCollider2D yeniden üretilir (aksi halde Barda düşer).

## Çekim odası
Sahne: `Assets/Video/BardaTanisin/BardaSeviye.unity`. Gamepad ile oynanabilen kopyası: `Assets/Video/BardaTanisin/BardaSeviye-Oyna.unity` (senaryo yok, oyunun `InputHandler`'ı NewScene'deki oyuncudan kopyalandı; 2026-12-21, kullanıcı isteği). Video sahnesinde yapılan seviye değişikliği bu kopyaya kendiliğinden geçmez. Senaryo `BardaIntroDirector` (`IInputReader`), kayıt `VideoClipRecorder` (Unity Recorder, 1080×1920, 60 fps). Sahneyi açmadan ve Play Mode'a girmeden önce kullanıcıya sorulur.

## Kullanıcıdan istenenler
- [ ] **Seslendirme:** 5 cümle, yukarıdaki tablodaki sırayla. Her cümle ayrı dosya ya da cümleler arasında 1 sn sessizlik.
  - Biçim: WAV, 48 kHz, mono.
  - Yer: `.../2026-12-21-barda-1-tanisin/ham/ses.wav` (ya da `ses-1.wav` ... `ses-5.wav`).
  - Sessiz bir odada, mikrofona yaklaşık bir karış uzaklıktan. Temizliği (gürültü, seviye) kurguda yapılır.
- Müzik ve görsel istenmiyor.

## Kurgu
- Kullanılan saniyeler:
- 9:16 yöntemi: doğrudan dikey kayıt
- Kurgu komutları:
```bash
```

## Doğrulama
- dogrula.sh çıktısı:
- Kullanıcı onayı:

## Metinler
- YouTube Shorts:
- TikTok:
- Reels:
- X (+ yanıt):
- Bluesky:
- Threads:
- Reddit (subreddit, başlık, kural):
- Kapak karesi (sn):

## Paylaşım
Steam sayfası henüz yok (KYC onayı bekleniyor, 2026-12-22). Sayfa açılmadan da paylaşılabilir; metinde link yerine "wishlist yakında".

| Platform | Tarih | Link |
|---|---|---|

## Sonuç (2–3 gün sonra)
| Platform | İzlenme | Beğeni/yorum | Wishlist |
|---|---|---|---|
