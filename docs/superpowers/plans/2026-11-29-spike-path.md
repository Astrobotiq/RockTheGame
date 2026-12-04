# Diken Yolu (SpikePath) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Node ve blokların etrafına açı/yarıçapla tanımlanan, shader ile çizilen ve öldürme alanı otomatik üretilen diken yolu.

**Architecture:** Saf statik `SpikePathMath` şekli (yay/oval, yuvarlak kutu, çizgi) görünür aralıklarla kesilmiş alt yollara (nokta, normal, teğet, s) çevirir. `SpikePath` bileşeni bunlardan şerit mesh (UV0 = s,n; UV1.x = L; UV2 = yerel teğet) ve alt yol başına trigger `EdgeCollider2D` üretir; `RockTheGame/SpikePath` shader'ı şekilden habersiz, dikenleri UV'den çizer (Yumuşak / Kuvars).

**Tech Stack:** Unity 6000.3.10f1, URP 2D Renderer, C# (`RockTheGame.Runtime` / `RockTheGame.Editor`), CG shader, NUnit EditMode.

**Spec:** `docs/superpowers/specs/2026-11-29-spike-path-design.md` (görsel referans: `docs/ui-research/spike-arc/preview.html`, `<script>` içindeki GLSL).

## Global Constraints

- Kod `Assets/Scripts/New-Scripts/Death/SpikePath/`, namespace `New_Scripts.Death`; editör kodu `Assets/Scripts/New-Scripts/Editor/`; testler `Assets/Tests/EditMode/`, namespace `RockTheGame.Tests`.
- Yorumlar Türkçe (çevredeki dosyalar gibi), tanımlayıcılar İngilizce.
- Öldürme: trigger collider + mevcut `DeathZone` (değiştirilmez), obje `Death` katmanında (8).
- Sorting: `Platform` katmanı, order 1.
- Ayarlanabilir değerler: şekil/ölçü bileşende; öldürme payları `SpikePathSettingsSO`'da; renkler materyalde.
- Başlangıç değerleri: diken boyu 1.0, aralık 0.6, gövde 0.16 (2026-12-03; ilk değer 0.6 / 0.45 / 0.24 idi), incelme 1.2; `killFraction` Yumuşak 0.55, Kuvars 0.25 (2026-12-03; ilk 0.35 / 0.2); `endInset` 0.45 (2026-12-03; ilk 0.4).
- Kapsam dışı: serbest eğri, dönme, Kristal/Düz sivri/Yıldız topuz stilleri, mevcut Tilemap dikenlerini değiştirmek.
- Her `.cs` değişikliğinden sonra: `unity command recompile`, `recompile_status` `completed`/`up_to_date` olana kadar bekle; hata `%LOCALAPPDATA%/Unity/Editor/Editor.log` içindeki `error CS` satırlarından okunur.
- Sahne/obje işleri yalnız `unity command eval`; `.unity` dosyası elle düzenlenmez. Geçici çekim objeleri işten sonra silinir, sahne kaydedilmez (SP7 hariç).
- Commit: `feature/spike-path` dalında, task başına bir commit, push yok. İlgisiz çalışma ağacı değişikliklerine dokunma.

## Review Focus

1. **Kapalı halka dikişi** (görünür aralık listesi boş): 0°'de diken yarım kalmamalı, incelme uygulanmamalı → SP2 testi `ClosedLoop_LastSampleRepeatsFirstWithFullLength`.
2. **Aralık 0°/360°'yi geçiyor** (ör. 300 → 60): tek parça 120°'lik yol olmalı, iki parça ya da 240° değil → SP2 testi `RangeWrappingZero_IsSingle120DegreePath`.
3. **Çok kısa aralık** (kısaltma payından kısa): collider üretilmemeli, hata atmamalı; görsel incelerek kaybolur → SP2 testi `TrimLongerThanPath_ReturnsEmpty`, SP3 testi `TinyRange_NoColliderNoException`.
4. **Ölçekli/yansıtılmış obje** (lossyScale ≠ 1): s ve n birimleri bozulur → SP6'da inspector uyarısı; SP3 bileşeni ölçeği yok sayıp yerel uzayda kurar.
5. **Değer değiştirirken collider sızıntısı** (aralık sayısı 3 → 1): fazla `EdgeCollider2D`'ler silinmeli, sahnede birikmemeli → SP3 testi `RangeCountShrinks_ExtraCollidersRemoved`.

---

### Task SP1: Şekil örnekleme (`SpikePathMath`, 1. kısım)

**Files:**
- Create: `Assets/Scripts/New-Scripts/Death/SpikePath/SpikePathTypes.cs`
- Create: `Assets/Scripts/New-Scripts/Death/SpikePath/SpikePathMath.cs`
- Test: `Assets/Tests/EditMode/SpikePathMathTests.cs`

**Interfaces:**
- Produces:
  - `enum SpikePathShape { Arc, RoundedBox, Line }`, `enum SpikeDirection { Both, Outward, Inward }`, `enum SpikeStyle { Soft = 0, Quartz = 1 }`
  - `struct PathSample { Vector2 Position; Vector2 Normal; Vector2 Tangent; float S; }` (Normal "dışa": merkezden uzağa; çizgide +Y. Tangent = s'nin arttığı yön.)
  - `static Vector2 SpikePathMath.OvalPointAtPolarAngle(float radiusX, float radiusY, float angleDeg)`
  - `static Vector2 SpikePathMath.RoundedBoxPointAtPolarAngle(Vector2 halfSize, float cornerRadius, float angleDeg)` (merkezden o açıdaki ışının çevreyi kestiği nokta)
  - `static float SpikePathMath.ClampCornerRadius(Vector2 halfSize, float cornerRadius, float minRadius)` → `[minRadius, min(halfSize.x, halfSize.y)]`
  - `static List<PathSample> SpikePathMath.SampleAngles(SpikePathShape shape, Vector2 size, float cornerRadius, float startDeg, float endDeg)` (yalnız Arc/RoundedBox; `size` Arc'ta (rx, ry), kutuda halfSize; uçlar dahil)
  - `const float MaxAngleStepDeg = 5f`, `const float MaxSegmentLength = 0.5f`

- [ ] **Step 1: Write the failing tests** (`SpikePathMathTests`; `Vector2EqualityComparer` için `using UnityEngine.TestTools.Utils;`)

```csharp
[Test] public void Oval_PolarAngle_HitsAxes() {
  Assert.That(SpikePathMath.OvalPointAtPolarAngle(3f, 2f, 0f), Is.EqualTo(new Vector2(3f, 0f)).Using(Vector2EqualityComparer.Instance));
  Assert.That(SpikePathMath.OvalPointAtPolarAngle(3f, 2f, 90f).y, Is.EqualTo(2f).Within(1e-4f));
  var p = SpikePathMath.OvalPointAtPolarAngle(3f, 2f, 45f);              // kutupsal açı, parametrik değil
  Assert.That(Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg, Is.EqualTo(45f).Within(1e-3f)); }
[Test] public void RoundedBox_PolarAngle_OnEdgesAndCorner() {
  var hs = new Vector2(4f, 2f);
  Assert.That(SpikePathMath.RoundedBoxPointAtPolarAngle(hs, 1f, 0f).x, Is.EqualTo(4f).Within(1e-4f));
  Assert.That(SpikePathMath.RoundedBoxPointAtPolarAngle(hs, 1f, 90f).y, Is.EqualTo(2f).Within(1e-4f));
  var c = SpikePathMath.RoundedBoxPointAtPolarAngle(hs, 1f, 24.7259f) - new Vector2(3f, 1f); // köşe merkezi (3,1); 24.73° = atan2(1+√½, 3+√½), köşe yayının ortası (45° üst kenarı (2,2)de keser)
  Assert.That(c.magnitude, Is.EqualTo(1f).Within(1e-3f)); }
[Test] public void Circle_FullSweep_LengthIsTwoPiR() {
  var s = SpikePathMath.SampleAngles(SpikePathShape.Arc, new Vector2(3f, 3f), 0f, 0f, 360f);
  Assert.That(s[s.Count - 1].S, Is.EqualTo(2f * Mathf.PI * 3f).Within(0.02f)); }
[Test] public void Samples_RespectStepLimits_AndNormalsPointOutward() {
  var s = SpikePathMath.SampleAngles(SpikePathShape.RoundedBox, new Vector2(4f, 2f), 1f, -30f, 200f);
  for (int i = 1; i < s.Count; i++) Assert.That(Vector2.Distance(s[i].Position, s[i-1].Position), Is.LessThanOrEqualTo(SpikePathMath.MaxSegmentLength + 1e-4f));
  foreach (var p in s) { Assert.That(Vector2.Dot(p.Normal, p.Position), Is.GreaterThan(0f)); Assert.That(Mathf.Abs(Vector2.Dot(p.Normal, p.Tangent)), Is.LessThan(1e-3f)); } }
[Test] public void ClampCornerRadius_Bounds() {
  Assert.That(SpikePathMath.ClampCornerRadius(new Vector2(4f, 2f), 0.1f, 0.5f), Is.EqualTo(0.5f));
  Assert.That(SpikePathMath.ClampCornerRadius(new Vector2(4f, 2f), 9f, 0.5f), Is.EqualTo(2f)); }
```

- [ ] **Step 2: Run tests, verify they fail** — `unity command run_tests --mode EditMode --filter RockTheGame.Tests.SpikePathMathTests` → derleme hatası / FAIL.

- [ ] **Step 3: Implement the types and the four functions.** Örnekleme: açı adımı ≤ `MaxAngleStepDeg`, ardışık noktalar arası > `MaxSegmentLength` ise ara açı ekle. `S` kümülatif kiriş uzunluğu. Teğet merkezi farkla (uçlarda tek yönlü), normal = teğetin dikmesi, `Dot(normal, position) > 0` olacak şekilde çevrilir. `endDeg < startDeg` ise `endDeg += 360`.

- [ ] **Step 4: Run tests, verify pass** (aynı komut) → 5 PASS.

- [ ] **Step 5: Commit** — `feat(spikepath): şekil örnekleme matematiği (SP1)`.

---

### Task SP2: Alt yollar, öldürme bandı, hedefe oturma (`SpikePathMath`, 2. kısım)

**Files:**
- Modify: `Assets/Scripts/New-Scripts/Death/SpikePath/SpikePathTypes.cs`, `SpikePathMath.cs`
- Test: `Assets/Tests/EditMode/SpikePathMathTests.cs`

**Interfaces:**
- Consumes: SP1.
- Produces:
  - `sealed class SubPath { List<PathSample> Samples; float Length; bool Closed; }`
  - `static List<SubPath> SpikePathMath.BuildSubPaths(SpikePathShape shape, Vector2 size, float cornerRadius, float lineLength, IReadOnlyList<Vector2> visibleRanges)` — Arc/kutuda aralıklar derece (x başlangıç, y bitiş), boş liste = kapalı tam halka (`Closed = true`, son örnek ilk örneğin konumunu `S = Length` ile tekrarlar). Çizgide aralıklar birim, soldan (`-lineLength/2`) ölçülür, boş liste = tam çizgi; normal +Y.
  - `static float SpikePathMath.KillHalfThickness(float core, float spikeHeight, float killFraction)` = `core/2 + spikeHeight*killFraction`
  - `static Vector2 SpikePathMath.KillBand(SpikeDirection dir, float core, float spikeHeight, float killFraction)` → (x = normal yönünde ofset, y = edgeRadius). Both: (0, k). Outward: (H·kf/2, (core + H·kf)/2). Inward: (−H·kf/2, (core + H·kf)/2).
  - `static List<Vector2> SpikePathMath.OffsetAndTrim(SubPath path, float offset, float trimEachEnd)` — noktaları normal boyunca kaydırır, her uçtan yol uzunluğu boyunca `trimEachEnd` keser (kapalı yolda kesmez). Kalan uzunluk ≤ 0 ise boş liste.
  - `static float SpikePathMath.FitCenterline(float targetExtent, float fitGap, SpikeDirection dir, float core, float spikeHeight, float killFraction)` = `targetExtent + fitGap - band.x + band.y` (öldürme alanının hedefe bakan kenarı hedeften `fitGap` uzakta).

- [ ] **Step 1: Write the failing tests**

```csharp
[Test] public void ClosedLoop_LastSampleRepeatsFirstWithFullLength() {
  var p = SpikePathMath.BuildSubPaths(SpikePathShape.Arc, new Vector2(3f,3f), 0f, 0f, new List<Vector2>());
  Assert.That(p.Count, Is.EqualTo(1)); Assert.That(p[0].Closed, Is.True);
  var a = p[0].Samples[0]; var b = p[0].Samples[p[0].Samples.Count-1];
  Assert.That(Vector2.Distance(a.Position, b.Position), Is.LessThan(1e-4f));
  Assert.That(b.S, Is.EqualTo(p[0].Length).Within(1e-5f)); }
[Test] public void RangeWrappingZero_IsSingle120DegreePath() {
  var p = SpikePathMath.BuildSubPaths(SpikePathShape.Arc, new Vector2(2f,2f), 0f, 0f, new List<Vector2>{ new Vector2(300f, 60f) });
  Assert.That(p.Count, Is.EqualTo(1));
  Assert.That(p[0].Length, Is.EqualTo(2f * Mathf.PI * 2f / 3f).Within(0.02f)); }
[Test] public void TwoRanges_TwoOpenPaths_EndsAtRangeAngles() {
  var p = SpikePathMath.BuildSubPaths(SpikePathShape.Arc, new Vector2(2f,2f), 0f, 0f, new List<Vector2>{ new Vector2(0f,90f), new Vector2(180f,270f) });
  Assert.That(p.Count, Is.EqualTo(2)); Assert.That(p[1].Closed, Is.False);
  Assert.That(p[1].Samples[0].Position, Is.EqualTo(new Vector2(-2f,0f)).Using(new Vector2EqualityComparer(1e-4f))); }
[Test] public void Line_RangesInUnitsFromLeft() {
  var p = SpikePathMath.BuildSubPaths(SpikePathShape.Line, Vector2.zero, 0f, 10f, new List<Vector2>{ new Vector2(1f, 4f) });
  Assert.That(p[0].Samples[0].Position.x, Is.EqualTo(-4f).Within(1e-5f));
  Assert.That(p[0].Length, Is.EqualTo(3f).Within(1e-5f)); Assert.That(p[0].Samples[0].Normal, Is.EqualTo(Vector2.up)); }
[Test] public void KillBand_Values() {   // core .24, H .6, kf .35
  Assert.That(SpikePathMath.KillBand(SpikeDirection.Both, .24f, .6f, .35f), Is.EqualTo(new Vector2(0f, .33f)).Using(new Vector2EqualityComparer(1e-5f)));
  Assert.That(SpikePathMath.KillBand(SpikeDirection.Outward, .24f, .6f, .35f), Is.EqualTo(new Vector2(.105f, .225f)).Using(new Vector2EqualityComparer(1e-5f)));
  Assert.That(SpikePathMath.KillBand(SpikeDirection.Inward, .24f, .6f, .35f), Is.EqualTo(new Vector2(-.105f, .225f)).Using(new Vector2EqualityComparer(1e-5f))); }
[Test] public void KillBand_StaysInsideDrawnSolidPart() {   // cömert bant: dışa uzanım ≤ gövde + H*kf (dikenlerin dibi)
  foreach (SpikeDirection d in System.Enum.GetValues(typeof(SpikeDirection))) { var b = SpikePathMath.KillBand(d, .24f, .6f, .2f);
    Assert.That(Mathf.Abs(b.x) + b.y, Is.LessThanOrEqualTo(.12f + .6f * .2f + 1e-5f)); } }
[Test] public void OffsetAndTrim_ShortensBothEnds() {
  var p = SpikePathMath.BuildSubPaths(SpikePathShape.Line, Vector2.zero, 0f, 10f, new List<Vector2>())[0];
  var pts = SpikePathMath.OffsetAndTrim(p, .5f, 1f);
  Assert.That(pts[0], Is.EqualTo(new Vector2(-4f, .5f)).Using(new Vector2EqualityComparer(1e-4f)));
  Assert.That(pts[pts.Count-1].x, Is.EqualTo(4f).Within(1e-4f)); }
[Test] public void TrimLongerThanPath_ReturnsEmpty() {
  var p = SpikePathMath.BuildSubPaths(SpikePathShape.Line, Vector2.zero, 0f, 1f, new List<Vector2>())[0];
  Assert.That(SpikePathMath.OffsetAndTrim(p, 0f, .6f), Is.Empty); }
[Test] public void FitCenterline_KeepsGapToKillEdge() {   // hedef 0.5, boşluk 1
  Assert.That(SpikePathMath.FitCenterline(.5f, 1f, SpikeDirection.Both, .24f, .6f, .35f), Is.EqualTo(1.83f).Within(1e-4f));
  Assert.That(SpikePathMath.FitCenterline(.5f, 1f, SpikeDirection.Outward, .24f, .6f, .35f), Is.EqualTo(1.62f).Within(1e-4f));
  Assert.That(SpikePathMath.FitCenterline(.5f, 1f, SpikeDirection.Inward, .24f, .6f, .35f), Is.EqualTo(1.83f).Within(1e-4f)); }
```

- [ ] **Step 2: Run, verify fail** — `--filter RockTheGame.Tests.SpikePathMathTests` → yeni testler FAIL.
- [ ] **Step 3: Implement.** Arc/kutu alt yolları `SampleAngles` ile; `S` her alt yolda 0'dan başlar. Kapalı halka 0°'den 360°'ye örneklenip son örnek ilkinin konumuna eşitlenir. Kesme `S` üzerinden doğrusal ara değerle.
- [ ] **Step 4: Run, verify pass** — SP1 + SP2 testleri PASS.
- [ ] **Step 5: Commit** — `feat(spikepath): alt yollar, öldürme bandı ve hedefe oturma matematiği (SP2)`.

---

### Task SP3: `SpikePath` bileşeni, mesh, collider, ayar SO'su

**Files:**
- Create: `Assets/Scripts/New-Scripts/Death/SpikePath/SpikePathSettingsSO.cs`, `SpikePathMeshBuilder.cs`, `SpikePath.cs`
- Create asset: `Assets/Scripts/New-Scripts/Death/SO/SpikePathSettings.asset`
- Test: `Assets/Tests/EditMode/SpikePathComponentTests.cs`

**Interfaces:**
- Consumes: SP1, SP2.
- Produces:
  - `SpikePathSettingsSO : ScriptableObject` (`[CreateAssetMenu(menuName = "RockTheGame/Hazard/Spike Path Settings")]`): `float softKillFraction = 0.35f`, `float quartzKillFraction = 0.2f`, `float endInset = 0.4f`, `float KillFraction(SpikeStyle style)`.
  - `static void SpikePathMeshBuilder.Build(Mesh mesh, IReadOnlyList<SubPath> paths, float extentOut, float extentIn)` — alt yol başına şerit; köşe başına iki tepe (n = +extentOut, −extentIn); UV0 = (S, n), UV1 = (Length, Closed ? 1 : 0), UV2 = yerel teğet.
  - `SpikePath : MonoBehaviour`, `[ExecuteAlways]`, `[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]`. Serileştirilen alanlar (inspector adları spec §5.2–5.3): `shape`, `radii` (Vector2), `halfSize` (Vector2), `cornerRadius`, `lineLength`, `visibleRanges` (`List<Vector2>`), `style`, `direction`, `spikeHeight = 0.6f`, `spacing = 0.45f`, `coreThickness = 0.24f`, `taperLength = 1.2f`, `fitTarget` (Component), `fitGap = 0.5f`, `settings` (SpikePathSettingsSO). Public: `void Rebuild()`, `IReadOnlyList<SubPath> SubPaths`, `Vector2 CurrentKillBand`.
  - MPB property adları (SP4/SP5 shader'ı bunları okur): `_Style`, `_SpikeHeight`, `_Spacing`, `_Core`, `_Taper`, `_Dir` (0 Both, 1 Outward, 2 Inward).

- [ ] **Step 1: Write the failing tests** (`SpikePathComponentTests`; her test `new GameObject` + `AddComponent<SpikePath>()`, `ScriptableObject.CreateInstance<SpikePathSettingsSO>()` atar, `TearDown`'da `DestroyImmediate`.)

```csharp
[Test] public void TwoRanges_TwoTriggerEdgeColliders_WithBandRadius() {   // Both, Soft: k = .12 + .6*.35
  sp.visibleRanges = new List<Vector2>{ new(0,90), new(180,270) }; sp.Rebuild();
  var cols = sp.GetComponents<EdgeCollider2D>();
  Assert.That(cols.Length, Is.EqualTo(2));
  foreach (var c in cols) { Assert.That(c.isTrigger, Is.True); Assert.That(c.edgeRadius, Is.EqualTo(.33f).Within(1e-4f)); } }
[Test] public void RangeCountShrinks_ExtraCollidersRemoved() {
  sp.visibleRanges = new List<Vector2>{ new(0,60), new(120,180), new(240,300) }; sp.Rebuild();
  sp.visibleRanges = new List<Vector2>{ new(0,60) }; sp.Rebuild();
  Assert.That(sp.GetComponents<EdgeCollider2D>().Length, Is.EqualTo(1)); }
[Test] public void TinyRange_NoColliderNoException() {
  sp.radii = new Vector2(1f,1f); sp.visibleRanges = new List<Vector2>{ new(0,10) };
  Assert.DoesNotThrow(() => sp.Rebuild());
  Assert.That(sp.GetComponents<EdgeCollider2D>().Length, Is.EqualTo(0)); }
[Test] public void Mesh_HasUvChannels_AndCoversSpikes() {
  sp.Rebuild(); var m = sp.GetComponent<MeshFilter>().sharedMesh; var uv = new List<Vector2>(); m.GetUVs(0, uv);
  Assert.That(m.vertexCount, Is.GreaterThan(0));
  Assert.That(uv.Max(v => v.y), Is.GreaterThanOrEqualTo(.12f + .6f)); }    // dışa: gövde + diken boyu sığar
[Test] public void QuartzStyle_UsesQuartzKillFraction() {
  sp.style = SpikeStyle.Quartz; sp.Rebuild();
  Assert.That(sp.CurrentKillBand.y, Is.EqualTo(.12f + .6f * .2f).Within(1e-4f)); }
```

- [ ] **Step 2: Run, verify fail** — `--filter RockTheGame.Tests.SpikePathComponentTests`.
- [ ] **Step 3: Implement.**
  - `extentOut`/`extentIn`: dikenli tarafta `core/2 + spikeHeight*1.4 + 0.1` (Kuvars'ın yatık ve uzun ortası, nefes ve kontur payı); dikensiz tarafta `core/2 + 0.1`.
  - Collider: alt yol başına `OffsetAndTrim(path, band.x, band.y + settings.endInset)`; boşsa collider yok. Mevcut `EdgeCollider2D`'ler yeniden kullanılır, fazlası silinir. `OnValidate` içinde bileşen silinemez: editörde silme/ekleme `EditorApplication.delayCall` ile ertelenir (`#if UNITY_EDITOR`), `Rebuild()` doğrudan çağrıldığında anında yapılır.
  - Mesh `hideFlags = HideFlags.DontSave`, asset olarak kaydedilmez; `OnEnable`'da yeniden kurulur (prefab/oda uyanması). `OnDestroy`'da mesh yok edilir.
  - `cornerRadius` kurulumda `ClampCornerRadius(halfSize, cornerRadius, extentIn)` ile sınırlanır.
  - Kurulum yerel uzayda, transform ölçeği yok sayılır (uyarı SP6'da).
  - MPB: Get → Set (renderer'da başka değer varsa korunsun).
- [ ] **Step 4: Run, verify pass**; ardından tüm EditMode: `unity command run_tests --mode EditMode` → hepsi PASS.
- [ ] **Step 5: Create settings asset** — `unity command eval` ile `SpikePathSettings.asset` oluştur, varsayılanlar spec değerleri.
- [ ] **Step 6: Commit** — `feat(spikepath): SpikePath bileşeni, şerit mesh ve öldürme collider'ları (SP3)`.

---

### Task SP4: Shader — gövde, Yumuşak stil, kontur, materyal

**Files:**
- Create: `Assets/Shader/SpikePath.shader` (`Shader "RockTheGame/SpikePath"`), `Assets/Material/Hazard/M_SpikePath.mat`

**Interfaces:**
- Consumes: SP3 vertex verisi (UV0 = (s, n), UV1 = (L, closed), UV2 = yerel teğet) ve MPB adları.
- Produces: materyal property'leri `_Light`, `_Mid`, `_Dark`, `_Ink` (renk), `_OutlineWidth` (birim, varsayılan 0.07), `_Style` dalı (0 bu task'ta, 1 SP5'te).

- [ ] **Step 1: Write the shader.** Yapı `Assets/Shader/HazardAcid.shader` gibi (CG, `Queue=Transparent`, `Blend One OneMinusSrcAlpha`, `ZWrite Off`, `Cull Off`). Fragment, önizlemenin `main` fonksiyonunu `pathCoords` olmadan taşır: `s, n, L` doğrudan UV'den; `edge = closed ? 1e3 : min(s, L - s)`; `spikesSide` (iki katman, `hash`, `sdTri`), gövde, Yumuşak'taki `smin` birleşimi ve degrade renk, kontur. `_Time.y` nefes ve dalga için. Kenar yumuşatma `fwidth(d)`. Renk başlangıcı "Mor kristal": light (0.72,0.74,1.00), mid (0.38,0.40,0.95), dark (0.20,0.16,0.55), ink (0.07,0.05,0.18).
- [ ] **Step 2: Create material**, `SpikePath`'in varsayılan materyali olarak kullanılacak (SP6 menüsü atar).
- [ ] **Step 3: Verify visually.** `unity command eval` ile sahnede geçici bir `SpikePath` (radii 3, aralık (200, 340), Both) + oda 9 node'unun yanına (348.9, 137.92) taşınmış `Main Camera` kopyası (ortho 6.4, `LevelBackground` çocuğuyla) kur; `capture_game_view --camera <ad> --save_path SpikePathShots/sp4_soft.png` ile çek; objeleri sil, PNG'yi `docs/ui-research/spike-arc/shots/`'a taşı, `Assets/SpikePathShots` ve `.meta`'yı sil. Beklenen: önizlemedeki Yumuşak görünüm, dikenler yay boyunca eşit, uçlar inceliyor, kontur görünüyor. Yön Outward ve Inward için birer çekim daha.
- [ ] **Step 4: Commit** — `feat(spikepath): SpikePath shader'ı ve Yumuşak stil (SP4)`.

---

### Task SP5: Shader — Kuvars stil ve ekran uzayı ışık

**Files:**
- Modify: `Assets/Shader/SpikePath.shader`

**Interfaces:**
- Consumes: SP4.
- Produces: `_Style = 1` → Kuvars.

- [ ] **Step 1: Port `quartzSide` and the quartz colour branch** from the preview (üçlü prizma kümeleri, yüz rengi, yüz çizgisi, kayan parıltı). `lightSide`: UV2 yerel teğet → `mul((float3x3)unity_ObjectToWorld, float3(t,0)).xy` normalize, `sign(dot(worldTangent, normalize(float2(-1,1))))`. Yumuşak dalı değişmez.
- [ ] **Step 2: Verify visually** — SP4 Step 3'teki kurulumla `_Style` 1 için Arc, RoundedBox (halfSize (3,2), corner 1, kapalı) ve Line (length 8) çekimleri; ayrıca `M_BackgroundHatch` arka planıyla bir çekim. Beklenen: aydınlık yüz daire çevresinde hep sol üstte (alt yayda ve üst yayda aynı tarafta), kapalı kutuda 0°'de dikiş yok.
- [ ] **Step 3: Commit** — `feat(spikepath): Kuvars kümesi stili (SP5)`.

---

### Task SP6: Editör — inspector, tutamaçlar, hedefe otur, menü, prefab

**Files:**
- Create: `Assets/Scripts/New-Scripts/Editor/SpikePathEditor.cs`
- Create asset: `Assets/Prefab/New/Death/SpikePath.prefab`

**Interfaces:**
- Consumes: `SpikePath` alanları ve `Rebuild()` (SP3), `SpikePathMath.FitCenterline` (SP2), `M_SpikePath` (SP4), `SpikePathSettings.asset` (SP3).

- [ ] **Step 1: Inspector** (`[CustomEditor(typeof(SpikePath))]`):
  - En üstte iki büyük düğme `Yumuşak | Kuvars` (`GUILayout.Toolbar`), tek tıkla `style` + `Rebuild`.
  - Şekle göre yalnız ilgili alanlar: Arc → `radii`; RoundedBox → `halfSize`, `cornerRadius`; Line → `lineLength`. Aralıklar etiketi şekle göre "derece" ya da "birim".
  - Uyarılar (`HelpBox`): `cornerRadius` sınırlandıysa; `transform.lossyScale` (1,1) değilse ("ölçek 1 olmalı; boyu yarıçapla ayarla"); iç uzanım yarıçapla sınırlandıysa ("iki yana/içe diken bu yarıçapta iç tarafı doldurur; Dışa kullan ya da yarıçapı büyüt", koşul `SpikePath.InnerExtentClamped`, SP4 sonrası eklendi).
  - "Hedefe otur" düğmesi: hedefte `CircleCollider2D` varsa `radius * max(|lossyScale.x|, |lossyScale.y|)`, yoksa `Renderer`/`Collider2D` `bounds.extents`. Arc → `radii = (FitCenterline(ext.x), FitCenterline(ext.y))` (daire hedefte ikisi aynı); RoundedBox → `halfSize` eksen başına; Line → değişmez, düğme gri. Öldürme payı `settings.KillFraction(style)`. `Undo.RecordObject`.
- [ ] **Step 2: Scene handles** (`OnSceneGUI`, `Undo` destekli): Arc'ta (rx,0) ve (0,ry) yarıçap tutamaçları; RoundedBox'ta köşe noktasında halfSize tutamacı; Line'da iki uç; her görünür aralığın iki ucu şekil üzerinde sürüklenebilir (açı = tutamacın kutupsal açısı, tam dereceye yuvarla). Öldürme bandını (offset + edgeRadius) yarı saydam kırmızı çiz.
- [ ] **Step 3: Menu** `[MenuItem("GameObject/RockTheGame/Diken Yolu", false, 10)]`: seçili objenin child'ı (yoksa kök) olarak `SpikePath` objesi; katman `Death`, `MeshRenderer` sorting `Platform`/1, `M_SpikePath`, `SpikePathSettings`, `DeathZone`; varsayılan Arc radii (3,3), aralık (200, 340). Seçili objede collider/renderer varsa onu `fitTarget` yapıp "Hedefe otur" uygula.
- [ ] **Step 4: Prefab** — menüyle kurulan objeden `Assets/Prefab/New/Death/SpikePath.prefab` (`unity command eval`, `PrefabUtility.SaveAsPrefabAsset`), sonra geçici objeyi sil.
- [ ] **Step 5: Verify** — derleme temiz; `unity command eval` ile menüyü bir node seçiliyken çalıştır, oluşan objede katman 8, `DeathZone`, collider sayısı 1, `radii.x` = `FitCenterline(0.5, 0.5, Both, .16, 1.0, .35)` = 1.43 (yeni varsayılanlarla) olduğunu döndür; objeyi sil. Tutamaçlar ve inspector'ın elle denenmesi geliştiricide (SP7).
- [ ] **Step 6: Commit** — `feat(spikepath): inspector, sahne tutamaçları, menü ve prefab (SP6)`.

---

### Task SP7: Test odası, Play Mode kontrolü, doküman (#level)

**Files:**
- Modify: `Assets/Prefab/New/Room/RoomNew-MovingNodeTest.prefab` (yalnız `unity command eval` ile)
- Modify: `docs/systems/hazards.md`, `docs/systems/README.md` (gerekirse)

- [ ] **Step 1: Place instances** in `RoomNew-MovingNodeTest`: statik node (`Node-Static`, (-162.4, 23)) etrafında Yumuşak yay (aralık 200–340, hedefe oturmuş); hareketli node'un child'ı olarak Kuvars tam halka; odanın tabanında Kuvars düz çizgi (Outward); bir blok etrafında Yumuşak yuvarlak kutu, iki boşluklu. Hareketli ebeveyn için Rigidbody2D gerekiyorsa `MovingDeath` kurulumunu örnek al.
- [ ] **Step 2: Play Mode check** — oyuncuyu (`PlayerController` konumu `eval` ile) sırayla: bandın ortasına → ölmeli; yayın boşluğuna ve uçtan 0.5 birim dışına → ölmemeli; Kuvars kümeleri arasındaki boşluğun dikenli üst kısmına → ölmemeli. Hareketli node'daki halkanın node'la taşındığını iki karede doğrula. Sonuçları raporla.
- [ ] **Step 3: Shots** — `--source screen` ile Play Mode'da iki arka planda (`M_BackgroundShapes`, `M_BackgroundHatch`) çekim, `docs/ui-research/spike-arc/shots/`.
- [ ] **Step 4: Docs** — `hazards.md`: Türler tablosuna "Diken yolu" satırı, kısa bölüm (kurulum, şekiller, stiller, cömert bant ve değerleri, editör kullanımı, kod/dosya yolları), "Son kod doğrulaması" tarihi. Tilemap dikenleriyle ilişkisi (bilinen notlar 4'e ek).
- [ ] **Step 5: Full PlayMode suite** (player kodu değişmedi ama sahne değişti): `unity command run_tests --mode playmode --async_tests true`, `test_status` ile bekle, sonucu raporla.
- [ ] **Step 6: Commit** — `feat(spikepath): test odası ve doküman (SP7)`.

---

### Task SP8: Gamepad testi (#test, geliştirici)

- [ ] Oda `RoomNew-MovingNodeTest`'te: okunurluk (iki arka plan, node halkasının önünde, CRT ile), Yumuşak/Kuvars hissi, uç sıyırma bağışlaması (`killFraction`), diken boyu/aralık, renk adayı. Kararlar `docs/feel-notlari.md`'ye; değer değişiklikleri `SpikePathSettings.asset` ve `M_SpikePath`'te.
