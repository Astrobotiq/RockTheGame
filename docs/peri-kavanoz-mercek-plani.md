# Peri ve kavanoz: C2 "Ters Mercek" uygulama planı

> **Uygulayan ajan için:** superpowers:executing-plans (ya da subagent-driven-development) ile task task ilerle.

**Hedef:** Kavanoz kavanoz olarak, peri de göz yerine kanatlı bir şey olarak okunsun; camın içi arka planın tersini iri desenle göstersin.

**Yaklaşım:** Yalnız görünüm. `FairyJarGlass` ve `FairyBody` shader'ları yeniden yazılır, arka planın açık/koyu bilgisi tek bir global shader değeriyle verilir. Referans: [`ui-research/fairy-jar/v3-yonler.html`](ui-research/fairy-jar/v3-yonler.html), **C2** bölümü (`jarC`, `lensPattern`, `fairyMoth`, `sparkles`). Ölçü ya da renkte belirsizlik olursa sayfadaki kod esastır; sayfada y aşağı, shader'da y yukarı.

**Bu plan `peri-kavanoz-gorsel-plani.md`'deki J2 + P5 görünümünün yerini alır.** Zincir (Z2) aynen kalır.

## Genel kurallar

- Kurallar J1–J5, collider'lar (kavanoz 0.8 × 1.0, ölçek 2; peri toplama yarıçapı), zincir `attachOffset` ve ip fiziği **değişmez**. Davranışa dokunmak gerekirse dur ve sor.
- Piksel art değil: SDF + `fwidth` (`FairyJarCommon.cginc`).
- Renkler: mürekkep `#140C1C`, krem `#FFFBE0`, kâğıt `#F1E6C7`, kırmızı `#FC1E00`, sarı `#FCAE04`, tarama içi çizgi `#30346D`, şekil renkleri `#1FB7B2` `#F57A8E` `#FDD98A`.
- Sahne ya da prefab kaydetmeden ve Play Mode'a girmeden önce kullanıcıya sor.
- Her task'ta derleme temiz olmalı (`unity command recompile` + `recompile_status`). Push yok.

## Review Focus

1. **Arka plan kapalı** (`NewScene`'de `LevelBackground` şu an kapalı, kamera düz `#71BAEA`): kavanoz açık zemin takımıyla (mürekkep kontur, koyu iç) çizilmeli.
2. **Kullanılmış peri** (alfa `SpentAlpha`): kelebek ve parıltılar birlikte sönmeli.
3. **Kavanozdan çıkış ve sıfırlama:** kelebek renkleri cam içinden serbest hâle, ölümde geri dönmeli.
4. **Görsel collider'dan büyük** (kavanoz ~2.3 × 3, collider 1.6 × 2): kanattan geçen dash kırmaz. Playtest'te hissedilirse insan karar verir; collider'a kendiliğinden dokunma.
5. **Dar yerler:** oda 6 dikenli boşluğu ve tutorial yazıları büyüyen kavanozla çakışmamalı.

---

### Task 1: Arka planın açık/koyu bilgisi

**Dosyalar:**
- Oluştur: `Assets/Scripts/New-Scripts/Background/LevelBackdropStyle.cs`
- Oluştur: `Assets/Tests/EditMode/LevelBackdropStyleTests.cs`
- Değiştir: `Assets/Scripts/New-Scripts/Editor/LevelBackgroundWindow.cs`
- Sahne (kullanıcı onayıyla): `NewScene` → `Main Camera/LevelBackground`'a bileşen

**Üretir:** global shader float `_BackdropDark` (0 açık, 1 koyu); `LevelBackdropStyle.IsDark(Color) : bool`, `Apply()`.

- [ ] Testi yaz: `IsDark_HatchBase_True` → `IsDark(new Color(0.322f,0.439f,0.651f))` true; `IsDark_ShapesBase_False` → `(0.949f,0.937f,0.910f)` false; `IsDark_ClearBlue_False` → `#71BAEA` false.
- [ ] Çalıştır, derleme hatasıyla başarısız olduğunu gör.
- [ ] Uygula: `[ExecuteAlways]`, `[RequireComponent(typeof(Renderer))]`. Koyuluk: `0.2126r + 0.7152g + 0.0722b < 0.5`, kaynak `sharedMaterial` `_BaseColor`. `OnEnable` → `Apply()`; `OnDisable` → 0 yazar.
- [ ] `LevelBackgroundWindow` materyali değiştirince `Apply()` çağırsın.
- [ ] `unity command run_tests --mode EditMode --filter LevelBackdropStyleTests` → 3/3.
- [ ] Commit: `feat(background): arka planın açık/koyu bilgisi global shader değeri`

### Task 2: Mercek kavanoz

**Dosyalar:**
- Değiştir: `Assets/Shader/FairyJarGlass.shader`
- Değiştir: `Assets/Scripts/New-Scripts/Collectible/FairyJarJuice.cs`
- Değiştir: `Assets/Material/FairyJar/M_FairyJarGlass.mat`, `M_FairyJarLidPiece.mat` (`_LidColor` kırmızı)
- Değiştir: `Assets/Prefab/New/Collectable/FairyJar.prefab`

**Tüketir:** `_BackdropDark`. **Üretir:** renderer property'si `_LensOrigin` (Vector4, kavanozun dünya konumu).

Yerel ölçüler (kök ölçek 2'den önce):

| Parça | Merkez | Yarım boy / yarıçap |
|---|---|---|
| Gövde | (0, -0.2) | (0.575, 0.525), üst köşe 0.2, alt 0.175 |
| Boyun | (0, 0.4) | (0.36, 0.1), gövdeyle yumuşak birleşim 0.06 |
| Kapak | (0, 0.615) | (0.48, 0.125), köşe 0.05, mürekkep kontur 0.065 |
| Kapak kareleri (krem) | y 0.65, x adımı 0.17 | 0.08 × 0.08 |

- Dış kontur gövde dışında 0.105 (açık zemin mürekkep, koyu zemin krem); iç kenar 0.06 (tersi).
- İç, açık zemin: mürekkep dolgu + karo 0.95 içinde daire (r 0.275), üçgen, kare (kenar 0.45) **konturları**, kalınlık 0.11.
- İç, koyu zemin: kâğıt dolgu + `#30346D` çapraz çizgiler, aralık 0.475, kalınlık 0.12, alfa 0.75.
- Desen kayması: `frac` ile `(-_LensOrigin.xy * 1.6 + (0, _Time.y * 0.12)) mod 1.9` (dünya birimi; yerele 2'ye böl).
- Solda eğik beyaz yansıma bandı, alfa 0.3.
- `_Crack` karesi kalır; çatlak çizgisi koordinatları 1.44 ile büyür.

- [ ] Shader'ı yaz; J2'nin nokta, kayık kontur ve boil property'lerini sil. `_QuadRect` = (-0.72, -0.85, 0.72, 0.85).
- [ ] `FairyJarJuice`: `LateUpdate`'te `_LensOrigin`'i yaz; `_Crack` ile **aynı** `MaterialPropertyBlock` (biri diğerini silmesin).
- [ ] Prefab: `Intact/Glass` ölçek (1.44, 1.7, 1), konum (0,0); `Broken/LidPiece` y 0.615.
- [ ] `FairyJarRulesTests` + `DashJarTutorialTests` PlayMode → hepsi geçer.
- [ ] Commit: `feat(fairy): mercek kavanoz görseli (C2)`

### Task 3: Kelebek peri

**Dosyalar:**
- Değiştir: `Assets/Shader/FairyBody.shader`, `Assets/Material/FairyJar/M_FairyBody.mat`
- Oluştur: `Assets/Material/FairyJar/M_FairyBodyInGlass.mat` (`_InGlass` 1)
- Değiştir: `Assets/Scripts/New-Scripts/Collectible/FairyJuice.cs`
- Değiştir: `Assets/Prefab/New/Collectable/Fairy.prefab`, `FairyJar.prefab`

**Tüketir:** `_BackdropDark`. **Üretir:** shader property'si `_InGlass` (0/1).

Birimler: 1x'te dünya birimi; `_QuadRect` = (-1.75, -1.75, 1.75, 1.75), `Body` ölçeği 1.75 (`Visual` 2 ile 3.5 birim).

- Üst kanat (kırmızı): elips merkez (±0.58, 0.45), yarıçap (0.52, 0.36), dışa 30°. Alt kanat (sarı): (±0.38, -0.35), (0.3, 0.36).
- Kanat çırpma: x ölçeği `0.55 + 0.45 * abs(sin(9t))`.
- Gövde elipsi (0, -0.05), (0.13, 0.52); iki anten (0, 0.42) → (±0.34, 0.8), kalınlık 0.08.
- Kontur 0.13 ve gövde dolgusu: `dark = _InGlass ? 1 - _BackdropDark : _BackdropDark`; dark ise krem, değilse mürekkep.
- `_InGlass` 1: kelebek 0.84 ölçekli, parıltı yok. 0: dört adet 4 köşeli parıltı, yarıçap 1.35, açı `i·τ/4 + 1.1t`, boy `0.34·sin(π·frac(1.3t + i/4))`, dolgu açıkta sarı / koyuda krem, mürekkep kontur 0.05.
- Alfa `i.color.a` ile (`Fairy.SetAlpha`).

- [ ] Shader'ı yaz.
- [ ] `FairyJuice`: `Awake`, `Released` ve `WasReset`'te `Body`'ye `_InGlass = State == InJar` yaz.
- [ ] Prefab: iki prefab'da `Body` ölçeği 1.75; `LightScreen` ve `LightTint` **kapatılır** (silinmez); kavanoz içindeki `Body`'ye `M_FairyBodyInGlass`.
- [ ] Fairy/jar PlayMode testleri → hepsi geçer.
- [ ] Commit: `feat(fairy): kelebek peri görseli (C2)`

### Task 4: Gözle kontrol ve belgeler

- [ ] Geçici, `HideAndDontSave` bir kamerayla oda 6 (ortho 12) ve oda 16 (ortho 22) çek: Şekiller, Tarama, arka plan kapalı. `LevelBackground`'un geçici kopyasında bileşen `_BackdropDark`'ı kendisi yazmalı. Sahne kirlenmemeli.
- [ ] Çekimleri C2 sayfasıyla yan yana kullanıcıya göster; Review Focus 5'i bak.
- [ ] Kullanıcı onaylarsa Play Mode'da kırılma, parçalar, kopma, sönük peri.
- [ ] `docs/systems/collectibles.md` ve `background.md` (+ "Son kod doğrulaması"), `peri-kavanoz-gorsel-plani.md` başına "yerini bu plan aldı" notu, GDD'de peri/kavanoz görünümü geçiyorsa güncelle.
- [ ] Tam PlayMode paketi (merge öncesi). Gamepad/okunabilirlik testi FJV4'te, kullanıcıda.
- [ ] Commit: `docs: mercek kavanoz görseli`
