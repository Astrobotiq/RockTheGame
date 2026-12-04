# Hyper dash / wavedash: deneme tasarımı

*1 Aralık 2026. Branch: `feature/hyper-dash`. Durum: onaylandı (1 Aralık 2026). Deneme amaçlı; `main`'e alınıp alınmayacağı gamepad testinden sonra karar verilecek.*

## Niyet

Celeste'teki gibi: yere doğru çapraz dash atıp hemen zıplayınca alçak, uzun ve hızlı bir zıplama. Amaç, bunun RTG'nin kancalı hareketiyle nasıl hissettirdiğini denemek.

- **Hyper:** yerde başlayan çapraz aşağı dash + zıplama.
- **Wavedash:** havada başlayan çapraz aşağı dash yere değince + zıplama. Ayrı kod yok, aynı koşul ikisini de karşılar.

**Hedef değil:** super (yatay dash + zıplama), duvardan dash iptali, ters hyper, kenardan taşınca geç hyper, hareketli platform ek hızı, eğilme ya da hitbox değişimi, yeni görsel/ses.

**Başarısız sayılır:** girdi doğruyken hyper rastgele tutmuyorsa, mesafe kare hızına göre değişiyorsa, `HyperEnabled` kapalıyken oyunun hissi değişiyorsa (aşağıdaki hit-stop düzeltmesi hariç).

## Yaklaşımlar

| | İçerik | Bedeli |
|---|---|---|
| **A (seçildi)** | Yalnızca çapraz aşağı dash + yerde zıplama | Yatay dash + zıplama tepkisiz kalır |
| B | A + super | Super tam yükseklikte uzun zıplama; odaları daha çok etkiler |
| C | Celeste'in tam seti (duvar iptalleri dahil) | W7/W8 duvar kuralları değişir |

A, istenen hareketin kendisi ve tek başına denenebilen en küçük parça.

## Davranış

**Koşul** (dash sırasında, her fizik adımında, dash'in bitiş kontrolünden önce):

1. `HyperEnabled` açık,
2. dash yönü yerçekimine göre çapraz aşağı: aşağı bileşen ≥ `HyperMinAxis` ve yatay bileşen ≥ `HyperMinAxis` (yön normalize; 0.3 ile yataydan yaklaşık 17°–72° aşağı),
3. oyuncu yerde (`IsGrounded`),
4. zıplama buffer'ı dolu.

**Sonuç:** buffer tüketilir, havaya `AirEntry.Hyper()` profiliyle geçilir.

- Yatay hız: dash'in yatay yönü × `HyperSpeedX` (stick açısından bağımsız).
- Dikey hız: `JumpVelocity × HyperJumpYMultiplier × GravitySign`.
- Zıplama sesi, tozu ve titreşimi normal zıplamayla aynı.

**Yenilenme:** dash zamanlayıcısı ≥ `HyperRefillDelay` ise hyper "yere iniş" sayılır: dash, slingshot, duvar stamina'sı, kayma süresi ve renkler yenilenir. Daha erken zıplanırsa hiçbiri yenilenmez. Bu yenilemeler `OnLand` ile ortak tek bir metoda alınır, iki yol ayrışmasın.

**Hava kuralı:** `AirEntry.Hyper()` yerden zıplamayla aynı (H1: tuşa bağlı yükseklik, tepede asılı kalma, hızlı düşüş), ek olarak `IsHyper` işareti taşır. Hız mevcut hava freniyle söner (stick ileri: `AirOverspeedReduce` 20, boş: `AirDrag` 24, ters: `AirAcceleration` 60).

**İniş:** hyper uçuşu yerde bitiyorsa yatay hız o adımda `stick × MoveSpeed`'e çekilir. Böylece iniş anında zıplayınca hızın kalıp kalmayacağı kare hızına bağlı olmaz. Diğer havaya girişlerin inişi değişmez.

**Hit-stop girdisi:** hit-stop sırasında basılan zıplama buffer'a yazılır ve donma boyunca azalmaz. Pause menüsü ve respawn dondurmasında yazılmaz. Bu düzeltme `HyperEnabled`'dan bağımsız: slingshot hit-stop'unda basılan zıplama da artık kaybolmaz.

## Başlangıç değerleri (`PlayerStatsSO`, "Hyper" başlığı)

*Güncelleme (1 Aralık 2026, geliştirici isteği): dash 5 / 0.14'e kısaldı, `HyperSpeedX` 36, `HyperRefillDelay` 0.08. Aşağıdaki tablo, zamanlama ve menzil sayıları ilk değerleri anlatır; güncelleri [`../../feel-notlari.md`](../../feel-notlari.md) ve [`../../systems/movement-core.md`](../../systems/movement-core.md).*

| Alan | Değer | Not |
|---|---|---|
| `HyperEnabled` | açık | açık/kapalı karşılaştırması için |
| `HyperSpeedX` | 30 | koşu 10, dash 43.75. 36 Celeste oranına yakın |
| `HyperJumpYMultiplier` | 0.5 | dikey hız 8, yaklaşık 1.2 birim yükseklik |
| `HyperRefillDelay` | 0.1 sn | Celeste değeri |
| `HyperMinAxis` | 0.3 | |

### Zamanlama penceresi (test ederken bak)

- Zıplama, dash'e basıldıktan sonra yaklaşık **0.21 sn** içinde gelmeli (hit-stop 0.05 + dash 0.16). Dash bittikten sonra basılırsa normal zıplama olur.
- Havada yeniden dash hakkı veren geç zıplama penceresi yalnızca son **0.06 sn** (0.10–0.16, 3 fizik adımı). Dar gelirse ilk ayar `HyperRefillDelay`'i düşürmek; hyper penceresinin kendisi dar gelirse dash sonrası tolerans ayrı bir karar olarak eklenir.

## Diğer mekaniklerle etkileşim (denemede olduğu gibi bırakılanlar)

| Mekanik | Ne olur |
|---|---|
| Kanca, spiral | Hyper hızı sallanmaya taşınır; `MaxSwingSpeed` yalnızca stick'in eklediği hızı sınırlar. Spiral bırakışı kendi itmesini ekler. |
| Kavanoz, takas bloğu, çiçek rüzgârı, kafa havuzu, iz efekti, hayalet | Yalnızca `DashState`'te çalışır; hyper başlayınca durur. Hyper uçuşunda kavanoz kırılmaz (J3). |
| Takas bloğu zemini | Çapraz aşağı dash zemini oyabilir ve yavaşlatır; orada hyper güvenilmez olabilir. Doğrulanmadı. |
| Hareketli platform | Dash sırasında taşır; hızı hyper'a eklenmez. |
| Oda geçişi | Yan geçişte hız korunur, yerçekimi kuralı `Fall` olur. Girişteki tuzaklara hızlı varılabilir. |
| Tek yönlü / kırılan / tetiklenen platform | Normal çalışır. |
| Launch pad, slingshot | Hızı kendileri yazar; çakışma yok. |
| Ters yerçekimi | Koşul ve dikey hız `GravitySign` ile aynalanır (stick çapraz yukarı). |
| Ölüm, multiplayer hayaleti, kamera, tutorial'lar | Ek iş beklenmiyor. |

**Seviye riski** (elle hesap, ölçülmedi): koşu zıplaması ~10 birim, zıplama + hava dash'i ~19, hyper ~16, hyper + hava dash'i ~22. Bakılacak yerler: 10–18 birimlik boşluklar, ~2.2 birim yüksekliğinde koridorlar, oyuncunun dash'siz kalmasına güvenen odalar, yerden ulaşılan spiral/swing node'ları.

## Dosyalar

- `Player/PlayerStatsSO.cs` ve `Player/SO/PlayerStats.asset`: yeni alanlar.
- `Player/States/DashState.cs`: koşul ve geçiş.
- `Player/States/AirEntry.cs`: `Hyper()` ve `IsHyper`.
- `Player/States/NormalState.cs`: hyper inişi, ortak yenileme.
- `Player/PlayerController.cs`: hit-stop buffer'ı, ortak yenileme metodu.
- `docs/systems/movement-core.md`: yeni bölüm, profil tablosu satırı, güncel olmayan `DashDuration` (0.16) ve `HitStopDuration` (0.05) değerleri.
- `docs/bozulmamali-davranislar.md`: D2'ye hyper ve yeni HY kuralları ("geliştirici onayı bekliyor" notuyla).

`docs/GDD.md`'ye deneme kalıcı olana kadar dokunulmaz.

## Testler (bu belgeyi onaylamak bu listeyi de onaylar)

`Assets/Tests/PlayMode/HyperRulesTests.cs`:

- HY1: yerde çapraz aşağı dash + zıplama `HyperSpeedX` yatay hız ve yarım zıplama hızı verir; farklı stick açılarında aynı.
- HY2: hit-stop sırasında basılan zıplama da hyper yapar.
- HY3: `HyperRefillDelay`'den önce zıplamak dash hakkını yenilemez, sonra yeniler.
- HY4: havadan gelen dash yere değince zıplamak hyper yapar (wavedash) ve gecikme dolduysa slingshot ile stamina da yenilenir.
- HY5: yerde değilken, yatay dash'te ve düz aşağı dash'te hyper olmaz.
- HY6: ters yerçekiminde aynalanır.
- HY7: hyper inişinden sonra yatay hız koşu hızıdır.
- HY8: `HyperEnabled` kapalıyken hyper olmaz.

Ayrıca `AirEntryTests`'e `Hyper()` profili. Bitince tam PlayMode paketi koşulur.

## Yapana kalanlar

Metot ve alan isimlerinin ayrıntısı, testlerin zemin kurulumu.
