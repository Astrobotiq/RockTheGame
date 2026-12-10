# Ulaşım yolları (reach paths): seviye tasarımı için ölçülmüş hareket izleri

**Sorun:** Seviye kurarken oyuncunun zıplamayla ne kadar yükseldiği, zıplama + dash ile ne kadar ileri gittiği bilinmiyor; platformlar deneme yanılmayla yerleşiyor.

**Karar (2026-12-06, kullanıcı):** Yollar formülle **hesaplanmaz**, gerçek oyuncu kodu sabit girdilerle koşturularak **ölçülür**. Play Mode'da elle oynanan iz kaydı seçilmedi.

Neden formül değil: `JumpHeight`/`TimeToApex` yalnızca başlangıç. Tepede süzülme (`ApexHangGravityMultiplier`), düşüşte artan yerçekimi (`FallGravityMultiplier`), erken bırakma (`JumpEndEarlyGravityMultiplier`), hava sürtünmesi (`AirDrag`, `AirOverspeedReduce`), dash sonu kalan hız (`DashEndMomentumMultiplier`) ve Hyper gerçek yolu değiştiriyor. Ayrı bir simülasyon zamanla oyuncu kodundan kayar; ölçüm kaymaz.

## Parçalar

### 1. Veri: `ReachPathLibrarySO` (RP1)

`Assets/Scripts/New-Scripts/LevelDesign/` (namespace `New_Scripts.LevelDesign`, `RockTheGame.Runtime`).

- `ReachPath`: `Id` (ör. `jump-full-run`), `DisplayName` (Türkçe), `Category` (enum: `Jump`, `GroundDash`, `AirDash`, `Hyper`, `Wall`, `Fall`), `Color`, `Vector2[] Points` (başlangıca göre, sağa bakan oyuncu, her fizik adımında bir nokta), `float StepSeconds`, `Notes` (girdi tarifi).
- Türetilen ölçüler (saf, test edilebilir; `ReachPathMetrics`): en yüksek nokta (`Apex`, x ve y), başlangıç yüksekliğine geri indiği x (`DistanceAtStartHeight`; inmiyorsa yok), toplam süre.
- `ReachPathLibrarySO`: `List<ReachPath>`, `CapturedAt` (ISO tarih), `StatsFingerprint` (string).
- `PlayerStatsFingerprint.Compute(PlayerStatsSO)`: `JsonUtility.ToJson(stats)` üzerinden kararlı bir hash. Ayarlar değişince ölçümün eskidiği buradan anlaşılır.
- Asset: `Assets/Scripts/New-Scripts/LevelDesign/SO/ReachPaths.asset`.
- EditMode testleri: metrikler (elle verilen nokta dizileriyle apex/mesafe, başlangıç yüksekliğine hiç inmeyen yol, tek noktalı yol), parmak izi (aynı değer → aynı hash, bir alan değişince farklı hash).

### 2. Ölçüm: PlayMode yakalayıcı (RP2, RP3)

`Assets/Tests/PlayMode/ReachPathCapture.cs`, `PlayerRuleTestBase`'den türer (NewScene, `Origin` 5000,5000, `FakeInput`, `SpawnFloor`/`SpawnWall`, `ApplyInputNow`, kare hızından bağımsız girdi kuralları oradaki yorumdaki gibi).

- `[Explicit, Category("ReachCapture")]`: normal PlayMode koşusunda **çalışmaz**, assert'i yok, kural testi değil.
- Her hareket: oyuncuyu sıfırla → zemine oturt (`SettleOnFloor` deseni, `HyperRulesTests`) → girdiyi ver → her `WaitForFixedUpdate` sonrası `PlayerRigidbody.position - start` kaydet.
- **Kayıt ne zaman biter:** başlangıçtan 2 sn sonra ya da y < −12 olunca.
- **Zemin:** `SpawnFloor`'un 60 birimlik zemini kullanılmaz, yollar yere çarpıp kesilirdi. Bunun yerine başlangıç noktasında **biten** bir zemin kurulur (`SpawnBox`: sağ kenarı x = 0 + 0.5, sola doğru 20 birim). Önü boş, böylece yol alçak platformlara inişi de gösterir. **Bütün hareketler kenarda başlar.**
- **Koşarak başlayanlar** (`*-run`, `fall-run`, `jumpdash-*`): oyuncu kenarın 4 birim gerisinden sağa tam çubukla koşar (yerde hız anında `MoveSpeed`, ivme yok); merkez x = 0'a vardığı fizik adımında girdi verilir (adım 0.2 birim olduğu için başlangıç kenardan en çok 0.2 birim ileride olabilir) (zıpla / devam et) ve kayıt o adımda başlar. `MoveSpeed`'e ulaştığı kayıtta doğrulanır (ulaşamadıysa yakalayıcı hata verir).
- **Yerinde başlayanlar** kenarda durarak başlar.
- Hit stop (dash çarpması) ve `DashJar` gibi sahne etkileri kayda karışmasın: `WaitForHitStopEnd` her harekette.
- Sonucu `#if UNITY_EDITOR` altında `AssetDatabase` ile `ReachPaths.asset`'e yazar (yoksa oluşturur), `CapturedAt` ve `StatsFingerprint`'i doldurur, `SaveAssets`. PlayMode test asmdef'i `includePlatforms: []` olduğu için editörde `UnityEditor` erişilebilir; gerekirse `UnityEditor` referansı eklenir.
- **Komut (RP2'de doğrulandı):** Pipeline'ın `run_tests --filter` seçeneği `[Explicit]` testi atlıyor (0/0). Test, Unity'nin test API'si ile tam adıyla çağrılınca koşuyor:
  ```
  unity command eval 'var api = UnityEngine.ScriptableObject.CreateInstance<UnityEditor.TestTools.TestRunner.Api.TestRunnerApi>(); api.Execute(new UnityEditor.TestTools.TestRunner.Api.ExecutionSettings(new UnityEditor.TestTools.TestRunner.Api.Filter { testMode = UnityEditor.TestTools.TestRunner.Api.TestMode.PlayMode, testNames = new[] { "RockTheGame.Tests.PlayMode.ReachPathCapture.CaptureAll" } })); return "started";'
  ```
  Sonuç `Editor.log`'da `[ReachCapture]` satırları olarak çıkar (her yol: tepe, başlangıç yüksekliğine dönüş, nokta sayısı). RP6 menüsü aynı çağrıyı yapar.

**Hareket listesi (sağa bakan oyuncu, sol çubuk tam):**

| Id | Kategori | Girdi | Görev |
|---|---|---|---|
| `jump-full-run` | Jump | tam hızla koşarken zıpla, zıplamayı basılı tut | RP2 |
| `jump-short-run` | Jump | koşarken zıpla, 1 karede bırak | RP2 |
| `jump-full-still` | Jump | yerinde zıpla, havada sağa tam çubuk | RP2 |
| `jump-vertical` | Jump | yerinde dik zıpla, çubuk boş | RP2 |
| `fall-run` | Fall | tam hızla kenardan yürüyerek düş | RP2 |
| `dash-ground-right` | GroundDash | yerde → dash | RP2 |
| `dash-ground-upright` | GroundDash | yerde ↗ dash | RP2 |
| `hyper` | Hyper | yerde ↘ dash + zıpla (`HyperRulesTests` zamanlaması) | RP2 |
| `jumpdash-apex-right` | AirDash | koşarak tam zıpla, tepede (vy ≤ 0 ilk adım) → dash | RP3 |
| `jumpdash-apex-upright` | AirDash | aynı, ↗ | RP3 |
| `jumpdash-apex-up` | AirDash | aynı, ↑ | RP3 |
| `jumpdash-apex-downright` | AirDash | aynı, ↘ | RP3 |
| `jumpdash-early-upright` | AirDash | koşarak zıpla, 3. fizik adımında ↗ dash | RP3 |
| `walljump-slide` | Wall | sağ duvarda kayarken zıpla (yol duvardan sola doğru, kaydedip aynala değil: gerçek yön) | RP3 |
| `walljump-climb-neutral` | Wall | sağ duvara tutunmuşken çubuk boş zıpla (`ClimbVerticalJumpVelocity`) | RP3 |
| `walljump-climb-drift` | Wall | tutunmuşken zıpla, havada sola çubuk (tutunma zıplaması hep dik: `WallJumpForce` hiçbir yerde kullanılmıyor) | RP3 |

Duvar hareketlerinin başlangıç noktası duvara değen oyuncunun merkezidir; sahnedeki prob da duvara değen konuma konur.

**Kapsam dışı:** kanca/sallanma (node konumuna bağlı, yol değil), sapan, spiral, LaunchPad, ters yerçekimi (prob ileride dikey aynalayabilir), hareketli platform hızı.

### 3. Gösterim: `ReachProbe` (RP4)

`Assets/Scripts/New-Scripts/LevelDesign/ReachProbe.cs` (Runtime bileşeni, çizim yalnızca editörde; oyunda hiçbir şey yapmaz).

- Odaya konan boş bir nesne; konumu = oyuncunun ayağı değil **merkezi** (oyuncu kutusu 1×1, zeminde merkez zemin + 0.5). Gizmo'da kutu çizilir ki doğru yere oturtmak kolay olsun.
- Alanlar: `ReachPathLibrarySO Library`, kategori başına aç/kapa, tek tek yol seçimi (Id listesi; boşsa kategoriler geçerli), `FaceLeft` (x aynası), `ShowPlayerBoxes` (her 0.1 sn'de bir 1×1 hayalet kutu: tavan/köşe boşluğu için), `ShowLabels`.
- `OnDrawGizmos` / seçiliyken daha parlak (`OnDrawGizmosSelected`): yollar kendi rengiyle çizgi; apex'te küçük işaret + etiket ("4.0↑ 3.6→"), başlangıç yüksekliğine dönüş noktasında etiket (`Handles.Label`, `#if UNITY_EDITOR`).
- **Eskime uyarısı:** `Library.StatsFingerprint`, sahnedeki oyuncunun `PlayerStatsSO`'suna (yoksa proje asset'i `Player/SO/PlayerStats.asset`) göre farklıysa etiket kırmızı "ölçüm eski: yeniden ölç" yazar.
- Okunurluk: çizgiler 2 piksel değil Gizmos inceliğinde kalır, ama renkler seviye arka planında seçilebilir olmalı (kategori başına doygun, birbirinden ayrık renk; `Jump` beyaz/sarı, `AirDash` camgöbeği, `Hyper` macenta, `Wall` turuncu, `Fall` gri, `GroundDash` yeşil).
- Prefab: `Assets/Prefab/New/LevelDesign/ReachProbe.prefab` (asset işleri `unity command eval` ile).

**RP4'te yapılan (2026-12-06):** `ReachProbe` + saf `ReachProbeMath` (`ToWorld`, `BoxIndices`, `Label`; `ReachProbeMathTests`). Seçili değilken yollar soluk çizgi (`unselectedAlpha` 0.45), seçiliyken kalın çizgi + hayalet kutular + tepe noktası + aynı yükseklik işareti + etiket ("↑tepe ↔mesafe"). Duvar yolları varsayılan kapalı (`showWall`), çünkü başlangıçları duvara değen oyuncu. Kutunun kenar tarafında aşağı doğru kısa çizgi, platform kenarını gösterir. Prefab `Assets/Prefab/New/LevelDesign/ReachProbe.prefab`, `EditorOnly` etiketli (build'e girmez).

### 4. Belge ve kolaylık (RP6)

- `docs/systems/reach-paths.md`: ne işe yarar, prob nasıl kullanılır, nasıl yeniden ölçülür, **ölçü tablosu** (her yol: apex, başlangıç yüksekliğine dönüş mesafesi, süre; asset'ten üretilir, elle uydurulmaz), "Son kod doğrulaması" tarihi. `docs/systems/README.md`'ye bağla; `movement-core.md` ve `wall-movement.md`'ye birer satır link.
- Editör menüsü `Rock/Ulaşım yollarını yeniden ölç` (`RockTheGame.Editor`): `TestRunnerApi` ile yakalayıcıyı PlayMode'da koşturur, bitince asset'i seçer. Ayar değiştiren biri tek tıkla günceller.

## Görevler

RP1 → RP2 → RP3 sırayla (aynı dosyalar). RP4 yalnızca RP1'e bağlı; RP2 bitmeden de elle yazılmış örnek bir asset ile geliştirilebilir. RP5 her şey bittikten sonra.

- **RP1** `#code` veri türleri, metrikler, parmak izi + EditMode testleri.
- **RP2** `#code` yakalayıcı iskeleti + yer hareketleri (8 yol), asset'e yazma.
- **RP3** `#code` hava dash ve duvar hareketleri (8 yol).
- **RP4** `#code` `ReachProbe` + prefab + eskime uyarısı.
- **RP5** `#test` doğruluk ve işe yarama: bir odaya prob koy, aynı hareketleri gamepad ile yap, iz ile oyuncu örtüşüyor mu (özellikle kısa zıplama ve tepede dash, çünkü bunlar zamanlamaya en duyarlı), etiketler arka planda okunuyor mu, eksik hareket var mı.
- **RP6** `#code` sistem belgesi, ölçü tablosu, yeniden ölçme menüsü.

## Bilinen riskler

- ~~Explicit testin `--filter` ile koşup koşmadığı~~: koşmuyor; `TestRunnerApi` ile koşuyor (yukarıdaki komut). Hit stop adımları kayda yazılmaz (oyuncu durur, yol aynı).
- Kısa zıplama "1 karede bırak" kare hızına bağlı olabilir: girdi `ApplyInputNow` ile ve adım sayılarak verilmeli (`PlayerRuleTestBase` yorumu).
- `CelesteVariableJump` şu an kapalı; açılırsa kısa zıplama yolu değişir. Parmak izi bunu yakalar.
