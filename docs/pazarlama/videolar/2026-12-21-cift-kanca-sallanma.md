# 2026-12-21-cift-kanca-sallanma: Two hands, two hooks

Durum: çekim
Format: F1 "Bu oyun ne?" (en iyi an)
Yapay zekâ: yok
Medya: $USERPROFILE/Videos/RockTheGame-Videolar/2026-12-21-cift-kanca-sallanma/
Çekim başlangıcı: 2026-12-21 16:59 (OBS klasöründe bundan sonraki dosyalar bu videonun)

## Fikir
Oyunun asıl mekaniği sallanma. Sapan bu videoda yok (kullanıcı kararı, 2026-12-21).

- **İlk saniye:** Karakter havada, bir eliyle node'a tutunup sallanırken öbür eliyle bir sonraki node'u yakalıyor. Hareket ilk karede başlamış olmalı.
- **Kanca yazısı:** `TWO HANDS.` / `TWO HOOKS.` (iki satır, 96 px)
- **Süre / döngü:** 12–15 sn. Son kare bir node'u yakalarken bitiyor, böylece video başa bağlanıyor. Son kart yok (Steam sayfası yayında değil).
- **Akış (kurguda kesinleşir):**
  - 0,0–1,0: El değiştirerek sallanma. Kanca yazısı ekranda.
  - 1,0–8,0: Node'dan node'a durmadan sallanma zinciri; tek kol ve çift kol.
  - 8,0–12,0: Sallanmadan bırakıp uzun bir uçuş, kıl payı bir yakalama.
  - 12,0–13,0: Yeni bir node'a tutunma. Kesme burada, video başa döner.
- **9:16 yöntemi:** Dikey kamera henüz denenmedi (KC7). Yatay kayıttan kare kırpma, kırpma yeri parça başına ayrı (`kurgu.md` yöntem 4).

## Çekim odası (plan, onay bekliyor)
Kullanıcı isteği (2026-12-21): bu video için ayrı bir test odası; karakteri senaryo oynatır, kaydı Claude alır.

- **Yer:** ayrı sahne `Assets/Video/SallanmaKlip/SallanmaKlip.unity`. NewScene'e ve oda prefab'larına dokunulmaz, oyunda hiçbir şey değişmez.
- **Parçalar:**
  1. Başlangıç platformu (solda, `Bauhaus_Kare_Ink`), karakter üstünde.
  2. 7 normal node (`Node-Normal`), aralar ~7 birim (menzil 10), yükseklikler dalgalı (±1,5).
  3. N5 ile N6 arası ~13 birim: bırakıp uçuş, kıl payı yakalama.
  4. Altta boydan boya asit şeridi (`Acid`): tehlike hissi için, karakter değmez.
  5. Bitişte bir iniş platformu (kesme ondan önce olur, döngü için).
  6. Arka plan `LevelBackground` + CRT `Global Volume` (el sallama klibindeki gibi). HUD yok.
- **Kamera:** dikey 9:16, ortho ~11 (görüş ~12 × 22 birim), oyuncuyu yumuşak izler, gidiş yönüne hafif öne bakar. Yatay kayıt ve kırpma yok.
- **Senaryo (`IInputReader`, `WaveClipDirector` gibi):** stick sıradaki node'a döner, tetik basılı tutulur; tutunan kolun stick'i pompalar; ileri tepeye yakın öbür kol sıradaki node'u yakalar (kısa çift kanca), sonra eski kolun tetiği bırakılır. El değiştirmeler sol/sağ sırayla.
- **Kayıt:** Unity Recorder, 1080×1920, 60 fps, oyun sesiyle. Sahneyi açmadan ve Play Mode'a girmeden önce kullanıcıya sorulur.

## Çekim listesi
| # | Ne | Süre | Nasıl |
|---|---|---|---|
| 1 | Başlangıçtan son node'a tam geçiş | ~12–15 sn | Senaryo + Unity Recorder |
| 2 | Aynı geçişin pompa/bırakma ayarı değişmiş 1–2 sürümü | her biri ~12–15 sn | Aynı |

## Kullanıcıdan istenenler
- [ ] Oda planına onay ya da düzeltme
- [ ] Sahneyi açma ve Play Mode'a girme izni (kayıt anında)
- Seslendirme, müzik ve görsel istenmiyor. Ses oyunun kendi sesi.

## Kurgu
- Kullanılan saniyeler:
- 9:16 yöntemi: kare kırpma + bulanık arka plan, parça başına OX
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
