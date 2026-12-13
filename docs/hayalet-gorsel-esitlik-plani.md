# Hayalet görsel eşitliği (HG1–HG6)

İnceleme tarihi: 2026-12-07. İki hayalet de aynı `GhostView`'dan kurulur: multiplayer rakibi (`MultiplayerSession`) ve
kayıt hayaleti (`SelfRace/SelfRaceRoom`). Aşağıdaki her eksik, aksi yazılmadıkça ikisinde de geçerli.

Kaynak: kod okuma + açık sahnedeki Player hiyerarşisi (Edit Mode). Play Mode'da gözle doğrulanmadı.

**Not (2026-12-12):** görünüş "Kâğıt kesik" ile değişti ([`hayalet-kagit-kesik-plani.md`](hayalet-kagit-kesik-plani.md)): tint, yarı saydamlık ve sapan hakkının el rengi kalktı; kollar, gözler, takla, taç, kırpma, toz ve balon davranışı aynı.

**Durum (2026-12-07):** HG1–HG5 kodda; EditMode 1177/1177. PlayMode suite ve gözle kontrol bekliyor (HG6).
Uygulamada plandan sapmalar: kayıt sürüm 2 **sürüm 1'i de okur** (yeni bitler eski kanca baytının boş bitlerinde,
eskide 0), oda 24'ü yeniden koşmak gerekmiyor. Hayalet tozu ve kırpma gönderilmiyor, alıcıda pozdan çıkarılıyor.

## Bulgular

| # | Oyuncuda | Hayalette | Neden | Task |
|---|---|---|---|---|
| 1 | Taç rengi dash hakkını gösterir | **Rakibin/kaydın tacı senin dash durumunla griye döner** (koddan çıkarım) | `PlayerColorController.Awake` `bodyRenderer.material` ile kopya materyal yaratır; hayalet ve artçıl görüntüler `sharedMaterial` ile aynı kopyayı alır | HG1 |
| 2 | İki yaylı kol (`ArmVisual`): kontur çizgisi + eldiven (açık, avuç, kapalı, duvar tutuşu) | Eldiven yok. Yalnız tutunurken eski düz `Square` çubuk | `GhostEyeSourceFactory.ArmsFrom` `ArmController` altındaki ilk `SpriteRenderer`'ı alıyor; o `Square` artık kapalı, görünen kollar `LeftRope`/`RightRope` altında | HG2, HG3 |
| 3 | Boştayken kollar sarkar, yerde sürünür, duvarda tutunup tırmanır | Hiç kol yok | `GhostArms` yalnız anchor varken çiziyor | HG2, HG3 |
| 4 | Ters yerçekiminde görsel kök 180° takla atar | Düz durur, **baktığı yön ters**, yükselme/düşme animasyonu ters, takla animasyonu yok | `GravitySign` ne snapshot'ta ne kayıtta; `VerticalVelocity` ham dünya hızı (`PlayerAnimationController` `* GravitySign` yazar) | HG4 |
| 5 | Dash hakkı bitince taç gri, sapan hakkı bitince eller renk değiştirir | Rakibin kendi durumu görünmez | Gönderilmiyor/kaydedilmiyor | HG4 |
| 6 | Göz kırpar | Kırpmaz; kopyalandığı an oyuncu kırpıyorsa ya da gözünde kalp/anahtar varsa öyle kalabilir | `GhostEyes` sprite'ları kuruluşta bir kez kopyalar | HG5 |
| 7 | Zıplama, iniş, koşma tozu | Yok | `GhostDashSource` yalnız afterimage + iz | HG5 |
| 8 | Ceza balonunda ~70° yatar | Dik durur (BB4'te "ayrı iş" diye not edilmiş) | `GhostView` poz döndürmüyor | HG5 |

Tamam olanlar: gövde animasyonu, yön (normal yerçekimi), göz bakışı ve EyePosition kayması, dash kopyaları, hareket izi,
ceza balonu, görünürlük/ışınlanma.

Bilerek dışarıda: K2 oyuncu konturu (OK3 kararı), ses ve titreşim, stamina yanıp sönmesi (oyuncunun kendi bilgisi).

## Yaklaşım (kollar)

- **Seçilen:** `ArmVisual`'ın hesabı (yay, sürünme, duvar, eldiven seçimi) girdisini `PlayerController` yerine küçük bir
  poz yapısından alır; oyuncu ve hayalet aynı kodu kullanır. KV1–KV8 kol değişiklikleri hayalete kendiliğinden geçer.
- Elenen: `GhostArms` içine hesabı kopyalamak. Daha hızlı ama KV işinden sonra iki kol yine ayrışır.

Bu yüzden HG2–HG3, KV1'den (2026-12-15) önce planlandı.

## Task notları

**HG1.** Hayalet gövdesi ve afterimage'ları oyuncunun çalışma anı materyalini paylaşmasın (kendi kopyası, `_Blend` = 0).
`GhostView` ve `GhostDashFx`. Test: oyuncuda `_Blend` = 1 iken hayaletin materyali 0 kalır.

**HG2.** Yalnız ayırma: oyuncunun kol davranışı değişmez. Hesap `anchor, nişan yönü, hız, yerde mi, duvar yönü,
tırmanıyor mu, GravitySign, omuz ve gövde konumu` girdilerini alır. PlayMode suite.

**HG3.** `GhostView` iki kolu aynı hesapla çizer (çizgi + kontur + el, hayalet tint'i ve sıralama kaydırması).
`GhostArms` ve hayaletin ayrı düz ipi kalkar. Rakibin nişan yönü gelmediği için boştaki kol yalnız hıza göre sarkar.
Duvar yönü `IsWallClimbing/IsWallSliding` + bakış yönünden türetilmeyi dener; yetmezse HG4'te alan eklenir.
Mevcut GhostArms testleri elle kurulmuş bir `Square` kaynağı kullandığı için bu bozulmayı yakalamadı: yeni test
gerçek Player prefabındaki `ArmVisual` kaynağıyla kurmalı.

**HG4.** `GravitySign`, dash hakkı ve sapan hakkı: `SnapshotMessage`/codec/interpolator ve
`RecordedFrame`/`GhostRecordingCodec` (sürüm 2; **eski kayıt okunmaz, oda 24 yeniden koşulur**). Protokol sürümü
DT2'nin v7'sinden sonra gelir. `GhostView` görsel kökü döndürür, yönü ve dikey hızı buna göre yazar.

**HG5.** Göz kırpma (ya da en azından kuruluşta blink kapalı + normal bebek), üç toz efekti, balonda yatış.

**HG6.** İki pencere MP ve oda 24 → 25: kollar her durumda (boşta, koşu, tek/çift kanca, sapan, duvar), ters yerçekimi,
dash sonrası taç renkleri, hayalet gerçek oyuncudan hâlâ ayırt ediliyor mu. Play Mode öncesi kullanıcıya sor.
