# Sapan tutorial'ı (oda 10)

*Plan: [`../sapan-tutorial-plani.md`](../sapan-tutorial-plani.md) (ilk tasarım ve ölçümler; akış 2026-12-17'de sadeleştirildi). Son kod doğrulaması: 2026-12-26 (ikinci kısımdaki durmalar kaldırıldı; `SlingshotTutorialFlowTests` 19/19, `SlingshotTutorialHintsTests` 14/14, PlayMode `SlingshotTutorialTests` 5/5; gamepad yok). Önceki: 2026-12-17 (`SlingshotTutorialFlowTests`, `SlingshotTutorialHintsTests` EditMode 57/57; PlayMode `SlingshotTutorialTests` 4/4, oda 10'un gerçek geometrisiyle). Gamepad denemesi yapılmadı. 2026-12-19 (HE7): yazılar kapatıldı, odaya hayalet ekranı kondu; PlayMode 378/378. 2026-12-19: `Freeze3` kelebeğin dash menziline girince; `SlingshotTutorialFlowTests` 38/38, PlayMode 382/382 (erken atış testiyle). Gamepad denemesi yine yapılmadı.*

## Tasarım niyeti

Slingshot'ı ve "dash ile yenile"yi bu oda öğretir. **Zaman yalnız N1'de**, ilk sapan için durur (LT + RT ikonları). Sütundan
sonrası serbesttir: N2'ye sapan, kelebeğe dash, N3'e sapan oyuncu durdurulmadan oynanır.

**2026-12-26: ikinci kısımda durma yok (kullanıcı kararı).** Eskiden kelebeğin menzilinde ve kelebekten sonra N3'te zaman
duruyordu. Oyuncu ne yapacağını ikinci hayalet ekranından anlıyor; `Freeze3`, `AimFairy`, `DashFairy`, `Hold4`, `Done` adımları,
bunların kamera odağı, ipucu nesneleri ve ayarları silindi. Aşağıdaki 2026-12-19 notları o eski akışı anlatır.

İlk sürümde kelebek ve N3 oyuncunun uçuşuna göre hesaplanıp gizli başlıyor, uçarak geliyor, üstten iniyordu; oyuncunun atış noktası biraz değişince ya içine düşüyor ya ıskalıyordu. Kelebek ve N3 artık **elle yerleştirilmiş, baştan sahnede**; tutorial yalnızca zamanı ve ipuçlarını yönetir.

**2026-12-19: yazı yok, ekran var.** Beş ipucu grubunun yazıları (`Tutorial-Text (1)`: `TextMeshPro` ve `MeshRenderer`
kapalı, kod nesneyi açsa da görünmez) ve yürüme ipucu (`DynamicContent/Tutorial-Animation-TextEffect`, "USE [L] TO WALK",
ikonuyla birlikte nesne kapalı) kullanıcı isteğiyle devre dışı. İpuçlarının **tuş ikonları açık**; zaman durmaları, kamera,
dash yardımı ve kelebek aynen çalışır. Sapanın nasıl yapıldığını N1'in arkasındaki hayalet ekranı gösterir
([`ghost-screen.md`](ghost-screen.md)). Aşağıda tırnak içinde geçen yazılar artık ekranda görünmez.

**2026-12-19 (HE11):** `Hint-DashAim`, `Hint-DashPress` ve `Hint-SlingshotAgain` **tuş ikonları da kapalı**
(`SpriteRenderer` kapalı): o kısmı ikinci hayalet ekranı gösterir. Açık kalan yalnız `Hint-Slingshot`'ın LT/RT ikonları.
Zaman durmaları, kamera ve dash yardımı aynen çalışır (Play Mode'da sanal gamepad ile uçtan uca oynandı).

**Ölçüm (2026-12-19):** sütundan N2 sapanı yükselirken atılırsa uçuş kelebeğe 7–10 birim uzakta başlıyor; uçuş başında
durulunca oyuncu 7 birimden uzakta kalıyor ve dash ıskalıyordu. Uçuşun kendisi denenen bütün atışlarda (zıplama x 736–738,5,
erken ve tepeden) kelebeğe 4,4 birimden fazla yaklaşıyor. Bu yüzden `Freeze3` artık uçuşun başında değil, oyuncu dash
menziline (`DashDistance`, 5) girince başlıyor; kelebek ve node'lar yerinde kaldı.

## Akış

Mantık saf: `Tutorial/SlingshotTutorialFlow.cs` (`DashJarTutorialFlow` sözleşmesi: `IsControllingTime` false'a döndüğü karede `TargetTimeScale` tam 1).

| Adım | Ne olur | Biter |
|---|---|---|
| `Wait1` | İpucu yok. | Havada, anchor yok, `CanSlingshot`, N1 `TryCastGrapple` ile erişilebilir → `Slow1`. N2'ye sapan atılırsa doğrudan `Sling2`. |
| `Slow1` | `timeScale` 1 → `SlowScale` (0.1), 0.15 sn. | Tepe ve rampa bitti → `Hold1`. Sapan → `Sling1`. Yere iniş, anchor, hak ya da menzil kaybı → `Wait1`. |
| `Hold1` | Zaman 0, "SLINGSHOT" + LT + RT. Tek kolla tutunma zamanı durdurmaya devam eder. | `SlingshotState` → `Sling1`. Güvenceler `Slow1` ile aynı. |
| `Sling1` | Zaman 1. | Yere iniş (sütun) → `Wait2`. |
| `Wait2` | İpucu yok, zaman akar. | `SlingshotState` ve N2 erişilebilir → `Sling2`. |
| `Sling2` | Zaman 1. Dash yardımı açık. | Dash → `Dashing`; yere iniş → `Wait2`. |
| `Dashing` | Zaman 1. | Dash bitti → `Wait2` (kelebek alınsa da alınmasa da; ikinci kısım tekrar tekrar denenebilir, yardım her denemede var). |

**Ölüm:** zaman hemen 1; sütuna ulaşıldıysa `Wait2`'den, değilse `Wait1`'den. **Pause:** hiçbir şey ilerlemez. **Çok oyunculu** (`PauseManager.IsPauseBlocked`): tutorial çalışmaz; kelebek ve N3 zaten görünür. **Kapanma** (oda uykusu, Retry/Quit): `OnDisable` zamanı geri verir ve dash yardımını kaldırır.

## Dash yardımı

`PlayerController.DashAssistPoint` (`Vector2?`): doluysa `DashState` yönü 8 yöne yuvarlamak yerine bu noktaya doğru alır (başlangıçta ve hit-stop sonrası yön okumada). `SlingshotTutorial` bunu `Sling2`'de, sol stick kelebeğin yönünden en çok `AimToleranceDeg` (45°) saparken kelebeğin konumuna kurar; başka yöne dash normal çalışır. Assisted modda stick'e bakılmaz. `Dashing` boyunca olduğu gibi kalır, sonra ve ölünce kalkar. Tolerans 20°'den 45°'ye çıktı: artık durup nişan alacak zaman yok. His kararıdır, gamepad ile denenmedi.

## Kamera ve ipuçları

`SlingshotTutorialCamera.FocusFor` (EditMode testli): `Slow1`/`Hold1` oyuncu + N1 ortası; diğerleri oyuncu kamerası. `DashJarTutorialCamera` kalıbı (`FrameArea`, öncelik 100, zoom değişmez, `IgnoreTimeScale`).

`SlingshotTutorialHints.IsHintVisible` (EditMode testli): tek grup `Hint-Slingshot` (LT + RT ikonları), yalnız `Hold1`'de. `TutorialHintGroup` (stiffness 340, damping 22, unscaled).

## Kod ve sahne

- `Tutorial/SlingshotTutorialSettingsSO.cs` + `Tutorial/SO/SlingshotTutorialSettings.asset`: `SlowScale`, `HoldScale`, `RampInDuration`, `AimToleranceDeg`.
- `Tutorial/SlingshotTutorial.cs`: girdileri toplar, zamanı `TutorialTimeScale` ile yazar, dash yardımını kurar, `StepChanged`.
- Sahne (`RoomNew-10-New Variant.prefab`): `DynamicContent/SlingshotTutorial` (`SlingshotTutorial` + Hints + Camera). N1 `Circle (1)` (700.87, 55.25), N2 `Circle` (749.18, 56.75), N3 `Circle (2)` (776, 70), kelebek `Fairy` (768.5, 64.2, hedefsiz, süzülür). Sahnede eski `RoomNew-10` de var: arama `RoomNew-10-New` kökünü seçmeli.
- `Fairy.Hide()` / `ArriveFrom()` ve `FairyFx` `unscaled` seçeneği ilk sürümden kaldı; şu an kullanılmıyor.

## Ölçümler (2026-12-17)

Ayrıntı plan belgesinde. Özet: N1'den sapan sütuna (x ≈ 732.8) stick'ten bağımsız iniyor; kenardan 1.5 birimden fazla önce zıplayan N1'i yakalayamaz. N2 sapanı donma noktasını ≈ (764, 63–64) yapıyor; kelebek buradan 4–5 birim. Kelebekten sonra (≈ 770, 65) N3 (776, 70) menzilde (≈ 7) ve oradan atılan sapan çıkış bloğunun üstüne (x ≈ 801, y 72.5) bir koşuda indi; tek ölçüm, doğrulanmadı.

## Açık kararlar

1. Gamepad testi yapılmadı (`SR7`): N1'deki durma, ikinci kısmın durmadan yapılabilmesi, dash yardımı hissi, kelebek ve N3 yerleri, yazıların okunurluğu, çıkışa ulaşma.
2. Tek kolla tutunmada ipucu değişmiyor. İpucu ikonlarının ekranın yanında kalıp kalmayacağı kullanıcıya soruldu.
3. Oda 6 silinecek: kavanoz tutorial'ı (`dash-jar-tutorial.md`) ile birlikte belge ve kod ayrıca temizlenmeli.
