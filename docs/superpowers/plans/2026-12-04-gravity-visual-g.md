# Yerçekimi görseli G (F + D): varsayılan bölge ve node, prototiplerin silinmesi

*Tarih: 2026-12-04. Planlayan: Opus. Uygulayan: Sonnet oturumu (görevler `TASKS.md`'de `GG1`–`GG5`).*

## Karar

Kullanıcı 2026-12-04'te G mockup'ını onayladı ("gayet beğendim"):
[`docs/ui-research/yercekimi-v4/g-f-arti-d.html`](../../ui-research/yercekimi-v4/g-f-arti-d.html). **Şartname bu HTML'dir**, varsayılan seçenekleriyle:

- Çıkıntı: **üçgen** (`tabShape = "tri"`)
- Delik: **daire** (`holeShape = "circle"`)
- Disk rengi: **alanın çerçeve rengi** (`discMode = "zone"`)
- Palet: Mavi aşağı / Kırmızı yukarı (F'nin varsayılanı), üçgen gücü 0.35

İstenen:
1. G, Unity'de **kalıcı** (prototip değil) bölge ve node görseli olur.
2. Varsayılan prefablar onu kullanır: `Assets/Prefab/New/Gravity/GravityZone.prefab` ve `Assets/Prefab/New/Node/Node-GravityFlip.prefab`.
3. Kullanıcının isteğiyle ("diğer gravity şeylerini de sil, materyal shader falan, artık onlara ihtiyacımız yok") eski yerçekimi görselleri silinir: A/B/C/D/F prototipleri ve yer tutucu oklar.

## Bugünkü durum (2026-12-04 itibarıyla doğrulandı)

- **Prototipler commit edilmemiş**, `feature/spike-path` çalışma ağacında takip dışı (`??`) duruyor: `Assets/Scripts/New-Scripts/Gravity/Prototypes/`, `Assets/Shader/GravityProto/`, `Assets/Material/GravityProto/`, `Assets/Prefab/New/Gravity/Prototypes/`, `Assets/Prefab/New/Room/RoomNew-GravityVisuals.prefab`. `FullRotationNode.cs`'teki `Progress` özelliği de commit edilmemiş (`M`). Prototip planı: [`2026-12-02-gravity-visual-prototypes.md`](2026-12-02-gravity-visual-prototypes.md).
- Prototip bölge/node prefabları, `GravityZone.prefab` ve `Node-GravityFlip.prefab`'ın **varyantları**.
- `GravityZone.prefab` bugün `GravityArrowsVisual` + `Shader/Mat_GravityArrows.mat` (`Shader/GravityArrows.shader`) kullanıyor. Bu prefabı kullananlar: `RoomNew-GravityTest` (oda 102), `RoomNew-GravityTestUpper` (103), `RoomNew-FairyTest`. `Node-GravityFlip.prefab`'ı kullananlar: `RoomNew-GravityTest`, `RoomNew-FairyTest`.
- `RoomNew-GravityVisuals.prefab` (5 bölmeli prototip test odası) `Assets/Scenes/TestRooms.unity`'de örneklenmiş.
- `Assets/Tests/PlayMode/GravityRulesTests.cs:767` `GravityArrowsVisual` ekliyor.

**Dal:** dal değiştirme. Aynı çalışma ağacında başka işler (spike path) sürüyor; iş şimdilik `feature/spike-path` ağacında commit'siz yapılır, ayırma ve commit kullanıcıyla sonra konuşulur. Çalışma ağacındaki ilgisiz değişikliklere (`M_CRTFilter.mat`, URP asset'leri, `TestRooms.unity`'nin başka kısımları, spike/renk dokümanları) dokunma, commit etme (CLAUDE.md kural 6).

## Mimari

Prototip kodu taban alınır, `Prototypes` namespace'inden çıkar:

| Yeni | Kaynak | Not |
|---|---|---|
| `New-Scripts/Gravity/GravityFlipState.cs` | `Prototypes/GravityFlipState.cs` | olduğu gibi taşınır, namespace `New_Scripts.Gravity` |
| `New-Scripts/Gravity/GravityZoneVisual.cs` | `Prototypes/GravityZoneShaderVisual.cs` | + temiz alan listesi (aşağıda), `_PlayerPos` kalkar (G kullanmıyor) |
| `New-Scripts/Gravity/GravityNodeVisual.cs` | `Prototypes/GravityNodeShaderVisual.cs` | + başlangıç açısı / yön, bölgenin dolgu rengi |
| `Assets/Shader/Gravity/GravityZone.shader` (`RockTheGame/Gravity/Zone`) | `GravityProto/GravityZone_F.shader` | G çevrilmesi |
| `Assets/Shader/Gravity/GravityNode.shader` (`RockTheGame/Gravity/Node`) | `GravityProto/GravityNode_D.shader` + F renkleri | G node'u |
| `Assets/Material/Gravity/Mat_GravityZone.mat`, `Mat_GravityNode.mat` | | |

Taşırken `.cs` dosyalarını **Unity içinden** taşı (`AssetDatabase.MoveAsset`, `unity command eval`) ki GUID ve prefab referansları kalsın; memory `unity-editor-cli-integration`. Yeniden adlandırılan sınıf için `.cs` dosya adı = sınıf adı olmalı; `MoveAsset` ile ad değiştirip sınıfı da yeniden adlandırınca GUID korunur.

Shader kuralları prototiplerle aynı: unlit, `Blend SrcAlpha OneMinusSrcAlpha`, prosedürel, `fwidth` ile kenar yumuşatma, `_Time.y` saati (`GravityFlipState.Now = Time.time`). HTML 1 birim = 15 px; px değerleri /15. HTML'de y aşağı, Unity'de yukarı: prototip shader'larındaki aynalama kalıbını kullan.

### Bölge shader'ı (G)

F shader'ı ile aynı: dolgu, 4×4 hücreli üçgen ızgarası (boyut hash'i, tek satır yarım hücre kaydırmalı), kayma 0.4 birim/sn (çevrilmede sürekli faz, F'deki gibi), çerçeve bandı 0.35 + ince açık iç çizgi, `_BoundaryEdges`. Değişenler (HTML `drawZone`, `modeF = false` dalı):

1. **Yerel çevrilme zamanı:** `lt(p) = (_Time.y - _FlipTime) - mesafe(p)/_WaveSpeed`, `_WaveSpeed = 60`.
   - `_WaveOriginMode = 0` (nokta): mesafe = `length(p - _WaveOrigin.xy)`; node'lu bölge.
   - `_WaveOriginMode = 1` (çizgi): mesafe = işaretli ilk sınır kenarına uzaklık (sol kenar için `p.x`); node'suz kısmi bölge, dalga sınırdan içeri yayılır (HTML Sahne A).
   - Bileşen: `waveOrigin` atanmışsa mod 0, değilse ve sınır kenarı varsa mod 1, hiçbiri yoksa mod 0 + bölge merkezi.
2. **Dolgu:** `lt < 0` ise önceki yönün dolgusu, değilse yeni yönün dolgusu (keskin cephe). F'deki tümden renk geçişi kalkar.
3. **Dalga cephesi:** cephede (`|mesafe - since*60| < 0.1`) yeni yönün çerçeve rengi, alfa `0.5 * (1 - since/0.8)`, `since < 0.8`. F'deki 0.35 sn'lik halka patlaması kalkar.
4. **Üçgenler** (her üçgen kendi `shownCenter`'ındaki `lt` ile):
   - `lt < 0`: önceki yön, önceki üçgen rengi.
   - `0 ≤ lt < 0.3`: dikey ölçek `sy = prev + (dir - prev) * easeOutBack(lt/0.3)` (`c1 = 1.9`), yeni renk. Üçgen düzleşip ters yönde aşarak açılır. SDF'te yerel y `sy`'ye bölünür; `|sy| < 0.02` iken üçgen çizilmez.
   - `lt ≥ 0.3`: yeni yön, yeni renk.
   - **Mürekkep nabzı:** `ink = inkAt(lt)` (0.04 sn'de 0.6'ya çık, 0.25 sn'ye kadar tut, 0.3 sn'de sön). Üçgen rengi yeni çerçeve rengine `ink` kadar karışır, alfa `a + (0.9 - a) * ink/0.6`.
   - F'deki yarım tur dönme kalkar.
5. **Çerçeve bandı rengi:** bandın ortasındaki `lt < 0` ise önceki, değilse yeni çerçeve rengi.
6. **Temiz alanlar:** üçgen alfası, verilen dairelerin her biri için `saturate((mesafe - r) / 1.0)` ile çarpılır. Shader'da en fazla 4 daire (`_Clear0.._Clear3`, xy merkez bölge UV'sinde, z yarıçap, z = 0 kapalı). Bileşende `[SerializeField] Transform[] clearAround` (en fazla 4) + `clearRadius = 2.4`; `waveOrigin` atanmışsa otomatik ilk daire. Odalarda gökkuşağı/diğer node'lar elle eklenir.
7. Bölge çevrilmesi animasyonu yalnızca `GravityZone.Flipped`'te başlar; ölüm sıfırlaması animasyonsuz (bugünkü `GravityFlipState` davranışı, değişmez).

### Node shader'ı (G)

D node'u (`GravityNode_D.shader`) taban; F renkleri ve HTML `drawNodeFD`:

- **Disk:** yarıçap 1.4 (21 px). Renk: `lerp(öncekiÇerçeve, yeniÇerçeve, ease(since/0.15))`; renkler bölge materyaliyle aynı (`_DownEdge #30346D`, `_UpEdge #8A2A22`). Materyalde `_DiscUseInk` (0/1) ile siyaha (`#140C1C`) alınabilir; varsayılan 0.
- **Çıkıntı (üçgen):** disk ile döner. HTML px'inde, yerçekimi eksenine göre yerel: `(r-4, -8)`, `(r+9, 0)`, `(r-4, 8)`. Yön: aşağı yerçekimi = ekranda aşağı.
- **Tık:** çevrilmede 0.22 sn yarım tur, `easeOutBack`; dönme yönü tur yönüyle aynı (`sgn`). "Punch" ölçeği `1 + 0.14·e^(-10t)·cos(26t)`, `t < 0.35` (D'deki gibi).
- **Delikler:** 8 daire, merkez yarıçapı `r - 5.5px`, delik yarıçapı `3px * o`. Açı `notchBase + sgn * (i+1)/8 * 2π`. `o = saturate((progress*8 - i - 0.7)/0.3)`. Çevrilmeden sonra tüm delikler 0.22 sn açık kalır, 0.3 sn'de kapanır (heal). Delik rengi = bölgenin node konumundaki **dolgu rengi** (yeni yön; dalga node'dan çıktığı için hemen).
- **D'deki saat yönü varsayımı kalkar:** `notchBase` ve `sgn` `FullRotationNode`'dan gelir. `FullRotationNode`'a yalnızca okuma özellikleri ekle: `StartAngle` (radyan, node'dan `InitializeNodeConnection`'daki `playerStartPosition`'a dünya açısı) ve `IsClockwise`. Bileşen bunları `_NotchBase` / `_TurnSign` olarak yazar (Unity açısı → HTML y-aşağı uzayına çevirirken işaret değişir; prototip D'deki `aPlayer = -_PlayerAngle` kalıbı).
- Bağlantı koparsa `FullRotationNode` ilerlemeyi zaten geri sarar (`lerpBackSpeed`); delikler kendiliğinden kapanır.
- F'nin dıştaki 4 küçük üçgeni ve kağıt halkası yok.

### Prefablar

- `GravityZone.prefab`: `GravityArrowsVisual` kaldırılır, `GravityZoneVisual` + `Mat_GravityZone` eklenir (`MeshFilter`/`MeshRenderer` zaten varsa yeniden kullan). Sorting: prototipteki gibi `Background` / 10.
- `Node-GravityFlip.prefab`: görsel çocuğuna `GravityNodeVisual` + `Mat_GravityNode` (quad 6×6). `Node-FullRotation`'dan gelen eski ilerleme görseli (ör. `Circle-BG` / `_Progress` materyali) bu varyantta kapatılır; hiyerarşiyi `unity command eval` ile oku, hangi objenin göründüğünü prototip `Node-GravityFlip-F.prefab`'ın neyi kapattığına bakarak belirle. Node'un `zone` alanı prefabda boş kalır; odada atanır (bugünkü `GravityFlipRotationEffect.zone` gibi).
- Odalar (`RoomNew-GravityTest`, `RoomNew-GravityTestUpper`, `RoomNew-FairyTest`): bölgenin `waveOrigin`'i o odadaki yerçekimi node'u, node görselinin `zone`'u odadaki bölge. Node'suz bölgelerde `boundaryEdges` kenarı doğru olsun (kısmi bölgede açık kenar).

### Silinecekler (GG4)

Kullanıcı istedi. Dosyalar takip dışı, **git'ten geri gelmez**; silmeden önce yeni görsellerin derlendiğini ve prefabların yeni bileşeni kullandığını doğrula. Unity içinden sil (`AssetDatabase.DeleteAsset`), `.meta`'lar birlikte gider.

- `Assets/Scripts/New-Scripts/Gravity/Prototypes/` (tamamı; `GravityFlipState` ve iki görsel bileşen GG1/GG2'de taşınmış olmalı), içindeki `GravityContactShadow.cs`, `GravityNodeShadowSpring.cs` dahil
- `Assets/Shader/GravityProto/` (A, B, C, D, F, `GravityContactShadow_C`, `GravityProtoPlaceholder`)
- `Assets/Material/GravityProto/`
- `Assets/Prefab/New/Gravity/Prototypes/`
- `Assets/Prefab/New/Room/RoomNew-GravityVisuals.prefab` ve `TestRooms.unity`'deki örneği (sahneyi `eval` ile düzenle, YAML'a elle dokunma)
- `Assets/Scripts/New-Scripts/Gravity/GravityArrowsVisual.cs`, `Assets/Shader/GravityArrows.shader`, `Assets/Shader/Mat_GravityArrows.mat`
- `GravityRulesTests.cs:767`: `GravityArrowsVisual` yerine `GravityZoneVisual` (testin amacı neyse onu koru; yalnızca görsel bileşen adı değişir)

Silinmeyecek: `docs/ui-research/yercekimi-v4/` HTML'leri (tasarım kaydı), prototip plan/spec dokümanları.

Sildikten sonra `grep -r "GravityProto\|GravityArrows\|New_Scripts.Gravity.Prototypes" Assets` boş dönmeli; sahnelerde/prefablarda eksik script (`Missing (Mono Script)`) olmamalı (`eval` ile `GameObjectUtility.GetMonoBehavioursWithMissingScriptCount` taraması).

### Doküman

`docs/systems/gravity.md` "Görsel" bölümü: yer tutucu oklar yerine G (bölge + node, çevrilme dalgası, temiz alanlar, bileşen alanları), "Son kod doğrulaması" tarihi. Prototip satırları varsa kaldır.

## Görevler

| Kod | Ne | Bitti sayılır |
|---|---|---|
| GG1 `#code` | Dal; `GravityFlipState` taşınır; `GravityZoneVisual` + `Gravity/Zone` shader + materyal (G çevrilmesi, çizgi/nokta dalga, temiz alanlar) | derleme temiz; F prototip prefabının bölgesine geçici olarak takıldığında Play Mode'da node çevirince renk dairesi ve üçgen dalgası görülür; ekran görüntüsü |
| GG2 `#code` | `FullRotationNode.StartAngle/IsClockwise`; `GravityNodeVisual` + `Gravity/Node` shader + materyal | derleme temiz; Play Mode'da iki yönde tur: delikler oyuncunun geçtiği yerde açılır, tur sonunda tık + heal; ekran görüntüleri |
| GG3 `#code` | Varsayılan prefablar (`GravityZone`, `Node-GravityFlip`) ve 3 odanın bağlantıları | oda 102/103 ve FairyTest'te yeni görsel, eski ok yok; PlayMode `GravityRulesTests` geçer |
| GG4 `#code` | Silme listesi + test güncellemesi + `gravity.md` | grep boş, eksik script yok; derleme + EditMode + tam PlayMode geçer |
| GG5 `#test` | Kullanıcı: oyunda gamepad ile bakış | seviye arka plan shader'ı üzerinde okunurluk (memory `readability-on-level-background`), bordo disk / diken karışması, renk dalgasının sertliği |

Kurallar: oyun hissi kullanıcının (kural 4); süre/hız değerleri HTML'deki gibi başlar, değişiklik önerisi kullanıcıya sorulur. Commit: GG4 sonunda tam PlayMode geçtikten sonra, kullanıcı isterse.
