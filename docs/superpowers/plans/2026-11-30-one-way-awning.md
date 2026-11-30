# Tek yönlü platform tentesi — uygulama planı

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Düz beyaz tek yönlü platformları, geçişte dilimleri oynayan "şekerci tentesi" görseliyle değiştirmek.

**Architecture:** `OneWayPlatform.prefab`'ın kök `SpriteRenderer`'ı kalkar; yerine collider'dan aşağı taşan sabit boyutlu bir `Visual` çocuğu gelir. Tek SDF shader her şeyi bu quad'ın dünya boyutundan çizer. `OneWayAwning` bileşeni teması algılar, sönümlü kalkışı `MaterialPropertyBlock` ile verir ve yerçekimi dönünce çocuğu aynalar.

**Tech Stack:** Unity 6000.3, URP 2D, el yazımı CG sprite shader, Unity Test Framework.

**Spec:** [`../specs/2026-11-30-one-way-awning-design.md`](../specs/2026-11-30-one-way-awning-design.md)

## Global Constraints

- Collider, katman (`OneWay`, 10), sorting layer (`Platform`, order 0) ve oynanış değişmez. Oyuncu koduna dokunulmaz.
- Renkler: mürekkep `#140C1C`, altın `#FFD23F`, mor `#4B1F8F`, turuncu `#F28C00`. Krem/beyaz dolgu yok.
- Yüzey 0.2 birim (üstten: mürekkep, altın, mor; eşit üç bant). Dilim 0.9 geniş; yüzeyin altına 0.55 sarkar.
- Dilim sayısı `max(1, round(genişlik / 0.9))`; yarım dilim yok. Soldan ilk dilim mor, sonra dönüşümlü.
- Boşta salınım ≤ 0.03 birim. Ses ve titreşim yok.
- Sahne/prefab işi yalnız `unity command eval` ile.
- **Ortak çalışma kopyası:** `feature/fairy-jar` dalında başka bir oturumun commit edilmemiş işi var. Dal değiştirme, commit atma, o dosyalara (`PlayerRuleTestBase.cs` dahil) dokunma. Commit'i kullanıcıya sor.

## Review Focus

1. Oyuncu platformda dururken kalkış tekrar tekrar tetiklenmemeli (Task 2 testi).
2. Dash hızıyla alttan geçiş kaçmamalı (Task 2 testi).
3. Yerçekimi dönüp ölümle geri gelince görsel de geri dönmeli (Task 2 testi).
4. Oda uyuyup uyanınca yarım kalmış kalkış donuk kalmamalı (Task 2 testi).
5. En dar platform (1.5) iki tam dilim, en geniş (14) tam sayıda dilim göstermeli (Task 3 gözle kontrol).

---

### Task 1: Shader ve materyal

**Files:**
- Create: `Assets/Shader/OneWayAwning.shader` (`Sprites/OneWayAwning`)
- Create: `Assets/Material/Platform/M_OneWayAwning.mat`

**Interfaces:**
- Produces: quad'ın **üst kenarı = basılan yüzey**; boyut `unity_ObjectToWorld` sütun uzunluklarından okunur (`RisoSlab.shader` gibi; `DisableBatching`, `Cull Off`, negatif y ölçeğinde aynalanır).
- Property'ler: `_InkColor`, `_GoldColor`, `_VioletColor`, `_AmberColor`; `_Deck` 0.2, `_ScallopWidth` 0.9, `_Hang` 0.55, `_Line` 0.08, `_SwayAmount` 0.02, `_SwaySpeed` 2, `_KickFrequency` 14, `_KickDecay` 3.2, `_KickLift` 0.6, `_KickFalloff` 1.0.
- Bileşenin yazacağı: `_HitX` (platform merkezine göre dünya birimi), `_HitAge` (sn; büyük değer = kapalı), `_HitStrength`.

- [ ] **Step 1: Shader'ı yaz**

Dilim geometrisi (yüzeyin üst kenarından aşağı ölçülür): düz yan kenarlar 0.09'dan başlar; alt uç yarım elips, yatay yarıçap dilimin yarısı, düşey yarıçap `min(0.4 × dilim, 0.55 × _Hang)`; en alt nokta `_Deck + _Hang`. Her dilim mürekkep konturlu. Yüzey bandı dilimlerin üstüne çizilir.

Dilim `i` için kalkış (yalnız yukarı):

```
x    = dilim merkezi (platform merkezine göre)
k    = _HitStrength * exp(-_KickDecay * _HitAge) * sin(_KickFrequency * _HitAge) * exp(-pow((x - _HitX) / _KickFalloff, 2))
lift = abs(k) * _Hang * _KickLift          // _HitAge > 1.6 ise 0
alt  = _Deck + _Hang - lift + sin(_Time.y * _SwaySpeed + i * 0.6) * _SwayAmount
```

Kenar yumuşatma `fwidth` ile.

- [ ] **Step 2: Materyali oluştur ve derlemeyi doğrula**

`unity command eval` ile materyali `Sprites/OneWayAwning` shader'ından yarat, `_HitAge = 100` ile kaydet.
Run: `unity command console_status` ve `Editor.log` içinde `Shader error` araması.
Expected: shader hatası yok.

---

### Task 2: `OneWayAwning` bileşeni

**Files:**
- Create: `Assets/Scripts/New-Scripts/Platform/OneWayAwning.cs`
- Test: `Assets/Tests/PlayMode/OneWayAwningTests.cs`

**Interfaces:**
- Consumes: Task 1'in `_HitX`, `_HitAge`, `_HitStrength`; `PlayerController.PlayerCollider`, `.Velocity`, `.GravitySign`.
- Produces:

```csharp
namespace New_Scripts.Platform
[RequireComponent(typeof(SpriteRenderer))]
public class OneWayAwning : MonoBehaviour   // Visual çocuğunda
{
    [SerializeField] BoxCollider2D platform;   // boşsa GetComponentInParent
    [SerializeField] float contactMargin = 0.05f, passStrength = 1f, landStrength = 0.6f;
    public int HitCount { get; }
    public float HitStrength { get; }
    public float HitAge { get; }               // vuruş yoksa float.PositiveInfinity
}
```

Davranış:
- Oyuncu `RisoSlabVisual`'daki gibi tembel aranır (0.5 sn'de bir).
- Temas = oyuncu collider sınırları, `contactMargin` kadar büyütülmüş platform sınırlarıyla kesişiyor. Yalnız temasın **başladığı** adım vuruş sayılır; `FixedUpdate`'te bakılır.
- `Velocity.y * GravitySign > 0` (yüzeye ters taraftan geliyor) → `passStrength`, değilse `landStrength`.
- Yaş `Time.deltaTime` ile ilerler (pause'da durur). `OnDisable` vuruşu ve temas bayrağını sıfırlar.
- Aynalama: `Awake`'te alınan yerel konum ve ölçek; her `LateUpdate`'te `y` bileşenleri `GravitySign` ile çarpılır.

- [ ] **Step 1: Testleri yaz**

`OneWayAwningTests : PlayerRuleTestBase`. Yardımcı: `SpawnBox("OneWay", konum, (6, 0.2))`, katman 10, altına `SpriteRenderer` + `OneWayAwning` taşıyan `Visual` çocuğu (yerel konum y = -1.625, ölçek y = 4.25).

| Test | Kurulum | Assert |
|---|---|---|
| `PassFromBelow_RegistersStrongHit` | platform üstte, `EnterAir` ile yukarı 15 u/s; oyuncu üste çıktığı anda bak | `HitCount == 1`, `HitStrength == 1` |
| `Landing_HitsOnce_StandingDoesNotRepeat` | platforma düş, `WaitForGround`, 60 fizik adımı bekle | `HitCount == 1`, `HitStrength == 0.6` |
| `DashSpeedPass_IsNotMissed` | alttan yukarı 40 u/s | `HitCount >= 1` |
| `GravityFlip_MirrorsVisual_AndRestores` | `SetGravitySign(-1)`, kare bekle, sonra `1` | çocuk `localPosition.y` ve `localScale.y` işaret değiştirir, sonra eski değere döner |
| `Disable_ClearsHit` | vuruştan sonra çocuğu kapat/aç | `HitAge == float.PositiveInfinity` |

`TearDown`: `Player.SetGravitySign(1)`.

- [ ] **Step 2: Testlerin derlenmediğini gör** (`OneWayAwning` yok).
- [ ] **Step 3: Bileşeni yaz.**
- [ ] **Step 4: Derle ve testleri çalıştır**

Run: `unity command recompile`, `recompile_status` → `completed`; `unity command run_tests --mode playmode --async_tests true --filter RockTheGame.Tests.PlayMode.OneWayAwningTests`, `test_status` ile bekle.
Expected: 5/5 geçer.

---

### Task 3: Prefab'a bağlama, oyunda doğrulama, doküman

**Files:**
- Modify: `Assets/Prefab/New/Platforms/OneWayPlatform/OneWayPlatform.prefab` (eval ile)
- Modify: `docs/systems/platforms.md` ("Tek yönlü platform", "Son kod doğrulaması")

**Interfaces:**
- Consumes: Task 1 materyali, Task 2 bileşeni.

- [ ] **Step 1: Prefab'ı değiştir**

`PrefabUtility.LoadPrefabContents`: kök `SpriteRenderer`'ın sprite'ını al, bileşeni kaldır; `Visual` çocuğu ekle (katman 10, yerel konum `(0, -1.625, 0)`, ölçek `(1, 4.25, 1)`; kök ölçeği y = 0.2 iken quad 0.85 birim: üstü collider üstü, altta 0.1 pay) + `SpriteRenderer` (aynı sprite, `M_OneWayAwning`, `Platform`/0) + `OneWayAwning`.

- [ ] **Step 2: Örnekleri doğrula**

Eval: `OneWay` katmanındaki her platform için kök `lossyScale.y == 0.2`, `Visual` çocuğu var, renderer materyali `M_OneWayAwning`. `TestRooms` sahnesindeki ters platform da dahil.
Expected: istisnasız; y ölçeği farklı örnek çıkarsa dur ve kullanıcıya söyle.

- [ ] **Step 3: Testler**

Run: tüm EditMode; PlayMode `GravityRulesTests` ve `OneWayAwningTests`.
Expected: hepsi geçer.

- [ ] **Step 4: Play Mode görüntüsü**

Oyun kamerasıyla (ortho ≥ 12) oda 9, 15, 16 ve 1.5 genişlikli platform (oda 20). Kontrol: dilimler tam, yüzey collider üstüyle hizalı, oda 16'da etek `Death (1)`/`Death (2)`'yi örtüyor mu. Örtüyorsa boyu kendin değiştirme; görüntüyle kullanıcıya sor.

- [ ] **Step 5: Dokümanı güncelle**

`platforms.md`: görsel, bileşen, ayar property'leri ve başlangıç değerleri, yerçekimi aynalaması. Kullanıcıdan gamepad testi iste (salınım, kalkış, okunurluk).
