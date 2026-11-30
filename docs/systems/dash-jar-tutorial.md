# Kavanoz tutorial'ı (oda 6, slingshot yenileme)

*Tasarım: [`../superpowers/specs/2026-11-29-fairy-jar-design.md`](../superpowers/specs/2026-11-29-fairy-jar-design.md) "Oda 6: kavanoz tutorial'ı", plan: [`../superpowers/plans/2026-11-29-fairy-jar.md`](../superpowers/plans/2026-11-29-fairy-jar.md). Son kod doğrulaması: 2026-11-30 (`DashJarTutorialFlowTests` 18/18, `DashJarTutorialHintsTests` 7/7, PlayMode `DashJarTutorialTests` 3/3, tam PlayMode 212/212). Oda 6 yerleşimi (DJ3) ve gamepad denemesi henüz yapılmadı.*

## Tasarım niyeti

Oda 6 slingshot'ın tanıtıldığı oda. Oyuncu son node'a vardığında hakkı bitmiş oluyor; tepede bir cam kavanoz var. Oyun iki kez duruyor: önce "kavanoza dash at", kavanoz kırılıp hak yenilenince "slingshot at". Böylece kavanoz ve "dash ile yenile" bağlantısı ilk karşılaşmada öğretilir. Kavanoz ve peri: [`collectibles.md`](collectibles.md).

## Nasıl çalışıyor

| Adım | Ne olur | Biter |
|---|---|---|
| `Waiting` | İpuçları gizli. | Oyuncu havada (`IsInNormalAir`), anchor yok, `!CanSlingshot`, `HasDashCharge`, kavanoz sağlam ve dash menzilinde (`DashDistance` + kavanoz yarı köşegeni, arada `obstacleMask` engeli yok). |
| `Slowing` | `timeScale` 1 → `SlowScale` (0.1), `RampInDuration` (0.15 sn). | Rampa bitti ve yerçekimine karşı hız ≤ 0 (tepe). Erken dash atılırsa doğrudan `Dashing`. |
| `Aim` | `timeScale` `HoldScale` (0). "Aim at Jar" + LS. | Sol stick kavanoza `AimToleranceDeg` (20°) içinde ve `AimConfirmTime` (0.2 sn) sürdü. |
| `Dash` | "Dash" + Batı tuşu. Zaman hâlâ 0. | Oyuncu `DashState`'e girdi. Nişan `AimLostGrace` (0.3 sn) kaybolursa `Aim`. |
| `Dashing` | Zaman anında 1 (rampa yok, dash kesilmesin), ipucu yok. | Dash bitti: kavanoz dash ile kırıldıysa `Refilled`, değilse (ıska) `Waiting`. |
| `Refilled` | Zaman `RefillFreezeDuration` (0.08 sn) içinde 0'a. "Slingshot Ready" + LT+RT. | `SlingshotState` ya da başka bir anchor → `Done` (0.3 sn rampa). İlk kol son node'a tutununca (`SwingingState`) zaman durmaya devam eder. |
| `Done` | Zaman 1'e rampa, ipuçları çıkar. Oturumda bir daha çalışmaz. | — |

Güvenceler: `Slowing`/`Aim`/`Dash`'te yere inmek, anchor, dash hakkının bitmesi, kavanozun menzilden çıkması ya da kırılması → `Waiting`, zaman hemen 1. `Refilled`'da node'a tutunmadan yere inmek ya da son node'un kanca menzilinden çıkması → `Done`, zaman hemen 1 (oyuncu zaman 0'da kilitlenmez). Ölümde akış `Waiting`'e döner (bittiyse kapalı kalır), zaman hemen 1. Bileşen kapanınca (oda uykusu, pause'dan Retry/Quit) zaman geri gelir. Çok oyunculu oturumda (`PauseManager.IsPauseBlocked`) çalışmaz. Pause'da hiçbir şey ilerlemez ve `timeScale`'e yazılmaz. Sayaçlar unscaled.

## Kod

- `Tutorial/DashJarTutorialSettingsSO.cs` + `Tutorial/SO/DashJarTutorialSettings.asset`: `SlowScale`, `HoldScale`, `RampInDuration`, `RampOutDuration`, `RefillFreezeDuration`, `AimConfirmTime`, `AimLostGrace`, `AimToleranceDeg`. His kararı; gamepad ile ayarlanır.
- `Tutorial/DashJarTutorialFlow.cs`: saf C#, girdilerden `Step` ve `TargetTimeScale` üretir (`DashJarTutorialFlowTests`). Sözleşme `SwingTutorialFlow` ile aynı: `IsControllingTime` false'a döndüğü karede değer tam 1.
- `Tutorial/DashJarTutorial.cs`: oyuncudan ve kavanozdan girdileri toplar; "dash ile kırıldı" bilgisini `FairyJar.Broken(jar, byDash)` olayından alır. Son node erişimi `SwingTutorial` ile aynı `TryCastGrapple` kontrolü. Zamanı `TutorialTimeScale` ile yazar. `StepChanged` olayı.
- `Tutorial/DashJarTutorialHints.cs`: `StepChanged`'e göre üç ipucu (`VisibleHints` tablosu, `DashJarTutorialHintsTests`), `TutorialHintGroup` ile (stiffness 340, damping 22, unscaled).
- Ortak yardımcılar `TutorialTimeScale`, `TutorialHintGroup`: [`swing-tutorial.md`](swing-tutorial.md) "Kod".
- Sahne: `RoomNew-6/DynamicContent/DashJarTutorial` (DJ3'te kurulacak). `DynamicContent` altında, çünkü oda uyuyunca tutorial kapanmalı ve zaman geri gelmeli.

## Ölçümler

DJ3'te (oda 6 yerleşimi) yazılacak: son slingshot'ın tepe noktası, kavanoz–tepe mesafesi (≤ 5), dash bitişi–son node mesafesi (≤ 9).

## Bilinen kenar durumlar ve açık kararlar

1. **Dash hakkı:** tırmanış boyunca yere basılmadığı için oyuncu daha önce dash attıysa tutorial başlamaz. Yerleşim son node'a dash'siz varılabilecek şekilde kalmalı.
2. **Yazılar İngilizce**, oda 5 ile aynı ipucu grubu prefab'ları (`Tutorial-Animation-TextEffect` ailesi).
3. Gamepad testi yapılmadı: zaman durmaları, nişan toleransı, ikinci durmanın zamanlaması his kararı.
