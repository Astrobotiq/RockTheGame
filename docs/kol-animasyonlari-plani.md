# Kol animasyonları planı (KL1–KL7)

Gövde klipleri (BA) elsiz çizildi; kollar kodla çizilir (`ArmVisual`). Amaç: oynayan gövde karesi bir el pozu
tanımlıyorsa boştaki el oraya gitsin. Yalnız görünüm; hareket, girdi, nişan ve kanca kuralları değişmez.

## Temel (KL1)

**Veri.** `ArmClipPosesSO` (asset: `Assets/Scripts/New-Scripts/Player/SO/ArmClipPoses.asset`), `ArmVisualSettingsSO`'dan
referanslı; hayalet kolu ayarları paylaştığı için aynı pozu ek veri olmadan alır.

- Klip listesi; her klipte kare listesi. Kare anahtarı **sprite'ın kendisi** (isim ayrıştırma yok): çalışırken
  `Sprite → kare` sözlüğü bir kez kurulur. Sprite listede yoksa kol bugünkü gibi davranır.
- Kare: `Front` ve `Back` eli; her biri konum + el biçimi. **Ön kol** = omzu bakılan tarafta olan kol (sağa bakarken
  sağ kol). Sola bakınca iki kolun rolü değişir.
- **Konum birimi: şerit karesinin pikseli**, 64×64 karenin sol **altından**, sprite sağa bakarken (24 px = 1 birim).
  Dünyaya çevirme: `((px − 32) / 24, (py − 32) / 24)`, `flipX` ise x aynalı, sonra **gövde SpriteRenderer'ının
  transform'u** ile `TransformPoint`. Böylece ezme/uzama, duvar kaydırması ve ters yerçekimi (kök 180° döner)
  kendiliğinden doğru olur; ayrıca hesap yazılmaz.
- Yer işaretleri (px, sol alttan): ayak tabanı y ≈ 6; ön omuz ≈ (40, 18), arka omuz ≈ (25, 18); durma karesinde
  kafa ≈ x 21–45, y 17–40; taç ≈ y 40–57; duvar yüzeyi (itme/tırmanma, sprite duvara oturunca) kareye göre ölçülür.
- El biçimleri (`ArmClipHand`): `Free` (kol yönünde, bugünkü avuç içi/dışı kuralı), `WallFlat` (parmak yukarı, avuç
  duvarda), `WallGrip` (duvara tutunan el), `Ground` (yerde yatık), `Fist` (kapalı el).

**Çizim** (`ArmVisual.Draw`, `ArmPose` alanları üstünden; `ReadPose` ve `GhostArms` aynı yardımcıyı çağırır):

- Öncelik: kanca (anchor) > nişan (`AimDirection` ≠ 0) > klip pozu > bugünkü davranış. Duvardaki klip pozu
  (yorulma) duvar elinin yerine geçer ve nişandan etkilenmez (duvar eli de etkilenmiyor). İtme ve çömelmede sol stick
  zaten basılıdır: sol kolun nişanı hareket stick'inden geldiği için **yerdeyken** pozu bozmamalı; sağ stick'in nişanı
  sağ kolu bozar. Assisted ipucu (`HintTarget`) klip pozunu kaydırmaz.
- Giriş: el bulunduğu yerden hedefe `ClipBlendSeconds` (0,08 sn, ayar) içinde gider, sonra **kareye kilitlenir** (gövde
  gibi basamaklı; yay yok, gecikme yok). Çıkış: yay eldeki konumdan, hızsız devam eder (sıçrama yok).
- Kanca atılınca aynı karede uzanma başlar; başlangıç noktası elin o anki yeri.
- Her karede bellek ayrılmaz.

**Önizleme aracı.** `Rock The Game/Kol Pozu Önizleme` ve statik `ArmPosePreview.Render(string strip, string pngPath,
bool faceLeft, bool gravityFlipped)`: açık sahneye dokunmadan (preview scene) klibin bütün karelerini gövde + iki kol +
el olarak yan yana PNG'ye çizer. Mümkünse gözler de. Kol pozu seçerken ve kontrol ederken bu kullanılır.

## KL1 uygulama notları (poz yazarken gerekli)

- Klip adı şerit adıdır (`duvari-itme`, `barda-` ön eki yok); kareler `BardaClipBuilder.LoadFrames` sırasında ve
  şeritteki sayıda olmalı (EditMode testi denetler).
- El biçimi `None` = o el o karede pozsuz, kol bugünkü gibi davranır.
- `Position` **elin ortasıdır** (sprite pivotu; `ucan-eller-plani.md`). El 17 px'lik küçük bir kutudur; avuç duvara
  değsin derken noktayı duvar çizgisinin (x = 46) yaklaşık 7 px gerisine koy.
- Sıralama: kol çizgisi gövdenin arkasında, el gövdenin önünde (`Behind` ise arkasında), gözler elin önünde.
- Yazma yolu: `poses.SetClips(...)` + `EditorUtility.SetDirty` + `AssetDatabase.SaveAssetIfDirty`; diğer klipleri koru.
  Undo'lu yazma (`ApplyModifiedProperties`) EditMode test koşusunda bellekte geri alınır.
- Önizleme: `New_Scripts.Editor.ArmPosePreview.Render("duvari-itme", pngYolu, faceLeft, gravityFlipped)`; kareler
  yedişerli sıralarda, çizgiler zemin ve duvar yüzeyi.

## Pozlar

| Görev | Şerit | Poz |
|---|---|---|
| KL2 | `duvari-itme` (8 kare, döngü) | iki avuç duvarda (`WallFlat`), farklı yükseklikte; duvardaki noktalar bütün karelerde neredeyse sabit, dirsek/kol gövde ileri geri gidince esner (en çok 1–2 px) |
| KL3 | `bekleme-tac` (14) | 1–4: bir el kayan taca uzanır; 5–7: tutar, çöker ve havaya atar (7–8'de el yukarı savrulur); 8–11: iki el tacı karşılar ve oturtur; 12–14: eller normale iner |
| KL4 | `bekleme-esneme` (14) | 1–3 hazırlık; 4–8: iki kol yukarı ve hafif dışa gerilir; 9–11: yana düşer; 12–14 normale. İlk sürümde ağza el yok |
| KL5 | `ucurum-kenari` (8, döngü) | iki kol yana açık; gövde öne kaydıkça ters yöne çark: eller omuz çevresinde döner, iki el arasında faz farkı; döngü dikişsiz |
| KL6 | `duvarda-yorulma` (8, döngü) | eller duvarda (`WallGrip`), 1 px titrer; kare 5–6'da bir el kopar ve geriye savrulur, 7–8'de yeniden tutunur |
| KL7 | `bekleme-bakinma` (14), `donus-kaymasi` (5), `comelme` (8) | bakınmada bir el gözün üstüne siper (bakış yönü değişince kalır), öteki bugünkü gibi yerde; kaymada eller eski yöne (sprite'ın arkasına) savrulur; çömelmede eller iki yanda yere basar (`Ground`), kalkışta bırakır |

Kare numaraları 1'den başlar; sprite adları `_0`'dan (`barda-bekleme-tac_7` = kare 8). Hedefler başlangıç değeridir; his
kararı kullanıcının (KL8).

## Hayalet

Rakip, kayıt ve ekran hayaleti pozu kendi gövde sprite'ından okur; mesaj ve kayıt biçimi değişmez. İtme, bekleme ve
yorulma klipleri hayalette zaten oynamaz (BA9), o yüzden kolları da oynamaz.

## Bitti sayılması için

- EditMode: sprite'sız kare → eski davranış; aynalama (sola bakış, ters yerçekimi, ön/arka kol); giriş karışımı ve
  kilit; kanca ve nişan önceliği; tablodaki kare sayıları şeritlerle aynı ve boş sprite yok; hayalet aynı hedefi alır.
- PlayMode: ilgili `BardaAnimationRulesTests` ve `GhostParityTests`; sonda bütün takım.
- Her poz görevi için önizleme PNG'sine bakılır.
