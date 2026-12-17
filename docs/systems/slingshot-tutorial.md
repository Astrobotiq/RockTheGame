# Sapan tutorial'ı (oda 10: üç node + kelebek)

*Plan: [`../sapan-tutorial-plani.md`](../sapan-tutorial-plani.md) (ölçümler dahil). Son kod doğrulaması: 2026-12-17 (`SlingshotTutorialFlowTests` 37, `SlingshotTutorialHintsTests` 31; PlayMode `SlingshotTutorialTests` 5/5, oda 10'un gerçek geometrisiyle uçtan uca sahte girdili; oyun içi görüntüler). Gamepad denemesi yapılmadı.*

## Tasarım niyeti

Oda 10 slingshot'ı üç adımda öğretir: N1'de nasıl atılır, N2'de tekrar, hak bitince "kelebeğe dash at" ve kelebek alınınca ekranın üstünden inen N3'te "slingshot'ı tekrar kullan". Kelebek ve N3 başta odada yoktur: "hak bitti, kelebek yeniler, yeni node'da tekrar at" bağlantısını tasarımın kendisi gösterir. Oda 5 ([`swing-tutorial.md`](swing-tutorial.md)) ve oda 6 ([`dash-jar-tutorial.md`](dash-jar-tutorial.md)) ile aynı dil: zaman durur, yazılı ipucu çıkar. Oda 6 değişmedi (kavanoz öğretisi orada kalır, oda 10 "tekrar + serbest kelebek").

## Nasıl çalışıyor

Mantık saf: `Tutorial/SlingshotTutorialFlow.cs` (girdilerden `Step` ve `TargetTimeScale`, `DashJarTutorialFlow` sözleşmesi: `IsControllingTime` false'a döndüğü karede değer tam 1).

| Adım | Ne olur | Biter |
|---|---|---|
| `Wait1` / `Wait2` | İpucu yok. Hangi node menzildeyse onun turu başlar (N1'i atlayan doğrudan N2'den). | Oyuncu havada, anchor yok, `CanSlingshot`, node `TryCastGrapple` ile erişilebilir. |
| `Slow1` / `Slow2` | `timeScale` 1 → `SlowScale` (0.1), `RampInDuration` (0.15 sn). | Tepe (dikey hız ≤ 0) ve rampa bitti → `Hold`. Slingshot erken atılırsa `Sling`. Yere inme, anchor, hak ya da menzil kaybı → `Wait`. |
| `Hold1` / `Hold2` | Zaman 0. "SLINGSHOT" / "AGAIN!" + LT + RT. Tek kolla tutunma (`SwingingState`) zamanı durdurmaya devam eder. | `SlingshotState` → `Sling`. Güvenceler `Slow` ile aynı. |
| `Sling1` | Zaman 1. | Yere iniş (sütun) → `Wait2` (sütuna ulaşıldı bilgisi tutulur). |
| `Sling2` | Zaman 1, sapan dash'i sürüyor. | Dash bitip hava uçuşuna geçildi (`NormalState.IsSlingshotFlight`, havada) → `Freeze3`. |
| `Freeze3` | Zaman `Freeze3Duration` (0.15 sn) içinde 0'a. "OUT OF SLINGSHOT" oyuncunun üstünde. Kelebek kadraj dışından `FairyArriveDuration` (0.6 sn) içinde uçarak gelir (unscaled). | Kelebek vardı (`FairyState.Live`) ve rampa bitti → `AimFairy` (assisted modda `DashFairy`). |
| `AimFairy` | "DASH TO THE BUTTERFLY" + LS. | Sol stick kelebeğe `AimToleranceDeg` (20°) içinde `AimConfirmTime` (0.2 sn) sürdü → `DashFairy`. |
| `DashFairy` | Aynı yazı + dash tuşu. Zaman hâlâ 0. | `DashState` → `Dashing`. Nişan `AimLostGrace` (0.3 sn) kaybolursa `AimFairy`. |
| `Dashing` | Zaman 1. | Dash bitti ve kelebek toplandı (`Collectible.OnCollected`) → `Freeze4`. Toplanmadan bitti → `Wait2` (ceza yok; oyuncu düşer). Dash ortasında toplanırsa dash'in bitmesi beklenir. |
| `Freeze4` | Zaman `Freeze4Duration` (0.08 sn) içinde 0'a. N3 ekranın üstünden iner. | N3 oturdu (`TutorialNodeDrop.IsSettled`) → `Hold4`. |
| `Hold4` | "SLINGSHOT AGAIN" + LT + RT. | `SlingshotState` → `Done` (0.3 sn rampa). N3 erişilemiyor ya da yere inildi → `Done`, zaman hemen 1 (kilitlenme yok). |
| `Done` | Oturumda bir daha çalışmaz; kelebek ve N3 odada kalır (kelebek normal peri gibi 3 sn'de yeniden doğar). | — |

**Ölüm:** zaman hemen 1. `Done` değilse akış sütuna ulaşıldıysa `Wait2`'den, değilse `Wait1`'den başlar; kelebek (`Fairy.Hide`) ve N3 (`TutorialNodeDrop.Hide`) yeniden gizlenir. `Done`'dan sonra olduğu gibi kalır. **Pause:** hiçbir şey ilerlemez, `timeScale`'e yazılmaz. **Çok oyunculu** (`PauseManager.IsPauseBlocked`): tutorial çalışmaz, kelebek ve N3 baştan görünür. **Kapanma** (oda uykusu, Retry/Quit): `OnDisable` zamanı geri verir.

## Kelebek

`Fairy`'ye iki giriş eklendi: `Hide()` (görünmez, toplanamaz, `FairyState.Hidden`; ölümde kendiliğinden canlanmaz) ve `ArriveFrom(from, to, duration)` (mevcut `Flying` yolu ve yıldız izi, ama süre **unscaled**: zaman 0'dayken de gelir; `FairyJuice` aynı `dt`'yi okur; varınca `Live`, hedefte süzülür).

**Konum:** sapan dash'inin bittiği yerden, fırlatış yönünün **8 yöne yuvarlanmış** (`DashDirection.Snap8`, dash'in gideceği yön) halinde `FairyOffset` (4.5) ileride. Ham yönde durursa dash 1–2 birim ıskalıyordu (ölçüm). Önünde `Ground` varsa mesafe kısalır (en az 1.5). Kadraj dışından arkadan ve yukarıdan (`FairyStartDistance` 22) uçarak gelir.

## N3

`Tutorial/TutorialNodeDrop.cs` (N3'ün üstünde): `Hide()` görünmez ve kancalanamaz; `Drop()` dinlenme konumunun `NodeDropHeight` (16) üstünden `UiSpring` ile (ζ 0.7, ~`NodeDropDuration` 0.7 sn, **unscaled**) indirir; inerken collider kapalı; ilk temasta halka (`FairyFx.Ring(..., unscaled: true)`) ve kısa titreşim (`FairyVibrationSettingsSO.nodeLand`, 0.1 sn); oturunca collider açılır, `Settled` olayı gelir.

## Kamera

`SlingshotTutorialCamera.FocusFor` (EditMode testli): `Slow1`/`Hold1` oyuncu + N1 ortası; `Slow2`/`Hold2` oyuncu + N2; `Freeze3`/`AimFairy`/`DashFairy` oyuncu + kelebek; `Freeze4`/`Hold4` oyuncu + N3'ün yeri (kadraj inişten önce kurulur); diğerleri oyuncu kamerası. `DashJarTutorialCamera` kalıbı (`FrameArea` override, öncelik 100, zoom değişmez, zaman 0'da `IgnoreTimeScale`).

## İpuçları

`SlingshotTutorialHints.VisibleHints` (EditMode testli): her adımda en çok bir grup. `TutorialHintGroup` (stiffness 340, damping 22, unscaled). Gruplar oda 6'nın kavanoz ipuçlarının kopyası (`Tutorial-Text` + `UIAnimatorController` ikonları, Animator `UnscaledTime`): `Hint-Slingshot`, `Hint-Again`, `Hint-SlingshotAgain` (LT + RT, node'un halkasının üstünde), `Hint-DashAim` (LS), `Hint-DashPress` (X), `Hint-OutOfSlingshot` (yalnız yazı; açılırken oyuncunun `outOfOffset` üstüne taşınır). Oda 10'un kamerası ortho 20 (oda 6'da 7.58): kökler 2.2 kat büyük, yazı autosize kapalı, yazı 6.5. Metinler İngilizce. `ui-motion.md` kontrol listesi: giriş/çıkış yay, unscaled; seçim hareketi yok (statik ipucu); hareket his kararıdır, gamepad ile denenmedi.

## Kod

- `Tutorial/SlingshotTutorialSettingsSO.cs` + `Tutorial/SO/SlingshotTutorialSettings.asset`: `SlowScale`, `HoldScale`, `RampInDuration`, `RampOutDuration`, `Freeze3Duration`, `Freeze4Duration`, `AimConfirmTime`, `AimLostGrace`, `AimToleranceDeg`, `FairyOffset`, `FairyArriveDuration`, `FairyStartDistance`, `NodeDropDuration`, `NodeDropHeight`. His kararı; gamepad ile ayarlanır.
- `Tutorial/SlingshotTutorial.cs`: girdileri toplar, zamanı `TutorialTimeScale` ile yazar, kelebeği yerleştirir, N3'ü indirir, `StepChanged`.
- Sahne (`RoomNew-10-New Variant.prefab`): `DynamicContent/SlingshotTutorial` (`SlingshotTutorial` + `SlingshotTutorialHints` + `SlingshotTutorialCamera`) ve altında altı ipucu grubu; `Circle (2)` (N3) üstünde `TutorialNodeDrop`. `DynamicContent` altında, çünkü oda uyuyunca tutorial kapanmalı ve zaman geri gelmeli. Sahnede eski `RoomNew-10` de var: arama `RoomNew-10-New` kökünü seçmeli.

## Yerleşim ve ölçümler (2026-12-17)

Ayrıntı [`../sapan-tutorial-plani.md`](../sapan-tutorial-plani.md) "Ölçüm sonuçları". Özet: N1 `Circle (1)` y 55.25 (kenardan 1.5 birimden fazla önce zıplayan yakalayamaz); N2 `Circle` (749.18, 56.75) yerinde; N3 `Circle (2)` (772, 68). N1'den sapan stick'ten bağımsız sütuna (x ≈ 732.8) iniyor; N2'den sapan sonu ≈ (761.5, 64.1); N3'ten sapan çıkış duvarına (x 806–808, y 51–61) varıyor, bloğun üstüne (y 72) varmıyor: oyuncu duvardan tırmanır.

## Bilinen kenar durumlar ve açık kararlar

1. **Varsayımlar:** oda 6'ya dokunulmadı; kelebek ıskalanırsa yeniden gelmez (ölüm yeter); "USE [LS] TO WALK" yazısı kaldı; metinler plandakiler.
2. **Tek kolla tutunmada ipucu değişmez** (plandaki "RT söner, LT kalır" yapılmadı).
3. Sapan N3'ten çıkış bloğunun üstüne varmıyor; çıkışın duvar tırmanışı olduğu gamepad ile doğrulanmadı.
4. Gamepad testi yapılmadı (`SR7`): zaman durmaları, kelebek uzaklığı, N3 iniş hissi, yazıların okunurluğu.
