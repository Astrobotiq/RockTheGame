# Kavanoz tutorial'ı (oda 6, slingshot yenileme)

*Tasarım: [`../superpowers/specs/2026-11-29-fairy-jar-design.md`](../superpowers/specs/2026-11-29-fairy-jar-design.md) "Oda 6: kavanoz tutorial'ı", plan: [`../superpowers/plans/2026-11-29-fairy-jar.md`](../superpowers/plans/2026-11-29-fairy-jar.md). Son kod doğrulaması: 2026-11-30 (`DashJarTutorialFlowTests` 18/18, `DashJarTutorialHintsTests` 7/7, PlayMode `DashJarTutorialTests` 3/3, tam PlayMode 212/212). Oda 6 yerleşimi 2026-11-30'da sahte girdiyle uçtan uca denendi (aşağıda "Ölçümler"); ipuçlarının ekrandaki yeri gözle kontrol edilmedi, gamepad denemesi yapılmadı.*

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
- Sahne (`RoomNew-6 Variant.prefab`): `DynamicContent/FairyJar` (çileğin yerine; `fairyTarget` = `Circle (3)`), `DynamicContent/DashJarTutorial` (`DashJarTutorial` + `DashJarTutorialHints`, `slingshotNode` = `Circle (3)`, `obstacleMask` = Ground) ve altında üç ipucu grubu: `Hint-AimAtJar` (LS_All, "Aim at Jar"), `Hint-Dash` (X_Button, "Dash"), `Hint-SlingshotReady` (LT + RT, "Slingshot Ready"). Gruplar odanın kendi `Tutorial-Animation-TextEffect` gruplarının kopyası, Animator'ları `UnscaledTime`. `DynamicContent` altında, çünkü oda uyuyunca tutorial kapanmalı ve zaman geri gelmeli.

## Ölçümler

2026-11-30, NewScene oda 6, geçici PlayMode testiyle (sahte girdi; commit edilmedi):

- Node'lar x = 254.5'te: `Circle` 72.0, `Circle (1)` 93.7, `Circle (3)` 115.5. Çıkış bacası x 252–257, ağzı y 116.2; oda çıkışı ~125.6.
- `Circle (1)`'in 3 birim altından slingshot: tepe (254.5, 112.4). Tutorial `Aim`'e burada varır (112.8).
- **Slingshot, oyuncudan node'a doğru fırlatır** (`SlingshotState`: `midpoint − konum`). Bu yüzden son slingshot'ın bacadan çıkması için dash'in `Circle (3)`'ün **altında** bitmesi gerekir: yan tarafta biterse (ilk deneme, kavanoz (257.5, 112.4), dash sonu (258.95, 114.26)) slingshot yana gider, oyuncu en çok 115.3'e çıkar ve odadan çıkamaz.
- **Kavanoz: (255.65, 108.03)**, tepenin 1.15 sağında ve 4.75 altında. Yükselen oyuncu yanından 0.25 boşlukla geçer. Tepeden kavanoza (aşağı-sağ) dash: dash sonu (256.20, 105.74), son node'a **9.93** (kanca menzili 10), slingshot en yüksek 126.58 ile odadan çıkıyor. Kavanoz iki zincirle V şeklinde asılı: tavana (251.3, 116.2) ve (260.0, 116.2), kavanozun tam ortasında (baca açık olduğu için düz yukarı bağlanamıyor; 2026-11-30, geliştirici isteği). Zincir yalnızca görsel; sol kolu yükselen oyuncunun yolunu görsel olarak keser. Dash ile kırılınca peri node'a gitmez, yukarı uçup kaybolur.
- **Açık karar (geliştirici):** dash gerçekte ~7.2 birim yol alıyor (5 dash + dash sonrası düşüş + 0.08 sn donma rampası). Mevcut node'larla hem dik çıkış hem rahat menzil (≤ 9) aynı anda sağlanamıyor; 9.93 / 10 çok ince. Seçenekler: `Circle (3)`'ü 1–2 birim aşağı almak, kavanozu başka bir node'a taşımak ya da `Refilled`'da zamanı tam durdurmak yerine yavaşlatmak (oyuncu node'un altına sallanabilsin). Menzil kaybolursa akış zamanı bırakıp biter (kilitlenme yok), ama oyuncu node'a yetişemezse aşağı düşer.

## Bilinen kenar durumlar ve açık kararlar

1. **Dash hakkı:** tırmanış boyunca yere basılmadığı için oyuncu daha önce dash attıysa tutorial başlamaz. Yerleşim son node'a dash'siz varılabilecek şekilde kalmalı.
2. **Yazılar İngilizce**, oda 5 ile aynı ipucu grubu prefab'ları (`Tutorial-Animation-TextEffect` ailesi).
3. Gamepad testi yapılmadı: zaman durmaları, nişan toleransı, ikinci durmanın zamanlaması his kararı.
