# Level Backgrounds Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** `NewScene`'in düz mavi arka planı yerine shader'la çizilen iki süs deseni: "Tarama" ve "Şekiller".

**Architecture:** `Main Camera`'nın çocuğu olan büyük, sabit bir quad `Background` sorting layer'ının en gerisinde durur; materyali stil seçer. Desen dünya konumundan hesaplanır. C# kodu yoktur.

**Tech Stack:** Unity 6000.3.10f1, URP 2D renderer, elle yazılmış unlit shader (`CGPROGRAM`, `RisoDot.shader` kalıbı).

**Spec:** `docs/superpowers/specs/2026-11-26-level-backgrounds-design.md`

**Spec'ten fark:** spec "quad boyu kameraya uyar, küçük bileşen" diyordu. Quad baştan her zoom'u örtecek kadar büyük (200×120 birim) yapılırsa bileşen gerekmez.

## Global Constraints

- Oynanış işlevi yok, kendi kendine hareket yok (`_Time` kullanılmaz), elle yerleştirme yok, yazı/panel yok.
- Pixel art değil: tüm kenarlar `fwidth` ile yumuşatılır.
- Güç başlangıcı: şekiller 0.35, tarama 0.25. Parallax 0.1 (0 = dünyaya sabit, 1 = ekrana yapışık).
- Son renk her iki stilde `lerp(_BaseColor, desenRengi, _Strength)`; alfa 1.
- Sahne işi yalnız `unity command eval` ile; `.unity` elle yazılmaz. Editör Play Mode'daysa sahneyi değiştirmeden önce kullanıcıdan çıkmasını iste.
- `NewScene.unity` içinde commit edilmemiş değişiklikler var: onları geri alma.
- Commit yalnız kullanıcı isteyince.
- Shader yorumları Türkçe, adlar İngilizce.

## Review Focus

Otomatik testi yok (saf shader); her biri ekran görüntüsüyle ya da oyunda kontrol edilir.

- Negatif ve büyük dünya koordinatları (x ≈ -200 ve +400): desen bozulmadan, ızgara dikişi olmadan sürmeli.
- Hücre sınırını aşan şekil: kesilmiş görünmemeli.
- Zoom aralığı (ortho 8 → 12 ve oda geçişi): arka plan ekranı hep örtmeli, titreşim/moiré göze batmamalı.
- Mevcut `Background` layer dekoru (gnome, iskelet, duş borusu, yatan adam): desenin önünde kalmalı.
- 21:9 görüntü oranı: kenarlarda boşluk olmamalı.

---

### Task 1: Ortak altyapı, Tarama stili, sahne bağlantısı

**Files:**
- Create: `Assets/Shader/LevelBackground.cginc`
- Create: `Assets/Shader/BackgroundHatch.shader`
- Create: `Assets/Material/Background/M_BackgroundHatch.mat`
- Modify: `Assets/Scenes/NewScene.unity` (yalnız eval ile)

**Interfaces:**
- Produces (`LevelBackground.cginc`):
  - `struct v2f { float4 pos : SV_POSITION; float2 world : TEXCOORD0; }` ve `v2f vertBackground(appdata_base v)`
  - `float2 BackgroundPos(float2 world)` = `world - _WorldSpaceCameraPos.xy * _Parallax`
  - `float Hash21(float2 p)`, `float ValueNoise(float2 p)` (0..1, negatif girdide düzgün)
  - `float Coverage(float sdf)` = `fwidth` ile 0..1 kapsama (sdf < 0 iç)
  - Ortak uniform'lar: `_BaseColor`, `_Strength`, `_Scale`, `_Parallax`, `_Seed`
- Produces (sahne): `Main Camera/LevelBackground` GameObject'i.

- [ ] **Step 1: `LevelBackground.cginc`'i yaz** (yukarıdaki arayüz).

- [ ] **Step 2: `BackgroundHatch.shader`'ı yaz** (`RockTheGame/Background/Hatch`)

Ek property'ler: `_LineColor` #77C888, `_Spacing` 0.35 (dünya birimi), `_LineWidth` 0.45 (aralığa oran), `_Wobble` 0.35 (aralığa oran). `_BaseColor` #5270A6, `_Strength` 0.25.
İki çizgi ailesi ±45°; her çizginin konumu ve kalınlığı çizgi indeksine ve çizgi boyunca `ValueNoise`'a göre oynar (el baskısı düzensizliği). İki ailenin birleşimi tek renktir (üst üste binen yer koyulaşmaz).

- [ ] **Step 3: Derlemeyi doğrula**

Run: `unity command eval 'var s=UnityEngine.Shader.Find("RockTheGame/Background/Hatch"); return s==null?"yok":UnityEditor.ShaderUtil.ShaderHasError(s).ToString();'`
Expected: `False`

- [ ] **Step 4: Materyali ve quad'ı eval ile kur**

Built-in Quad; ad `LevelBackground`; `Camera.main`'in çocuğu; `localPosition (0,0,20)`, `localScale (200,120,1)`; `MeshCollider` silinir; `sortingLayerName = "Background"`, `sortingOrder = -32768`; gölge kapalı; materyal `M_BackgroundHatch`. Sahneyi işaretleyip kaydet (kaydetmek kullanıcının bekleyen sahne değişikliklerini de yazar; önce söyle).

- [ ] **Step 5: Ekran görüntüsüyle kontrol et**

Run: `unity command capture_game_view --camera "Main Camera" --width 1920 --height 1080 --save_path Temp_bg/hatch.png`, sonra bir de `--width 2560 --height 1080`.
Expected: ekran tümüyle desenli, dekor ve platformlar önde. PNG'leri scratchpad'e taşı, `Assets/Temp_bg` ve `.meta`'larını sil.
Kamerayı geçici olarak x = -200 ve x = 400'e taşıyıp aynı kontrolü yap, konumu geri al (sahneyi bu haldeyken kaydetme).

### Task 2: Şekiller stili ve doküman

**Files:**
- Create: `Assets/Shader/BackgroundShapes.shader`
- Create: `Assets/Material/Background/M_BackgroundShapes.mat`
- Create: `docs/systems/background.md`
- Modify: `docs/systems/README.md` (indekse satır)

**Interfaces:**
- Consumes: Task 1'deki `LevelBackground.cginc` ve `Main Camera/LevelBackground`.

- [ ] **Step 1: `BackgroundShapes.shader`'ı yaz** (`RockTheGame/Background/Shapes`)

`_BaseColor` #F2EFE8, `_Strength` 0.35, `_Density` 0.6 (hücrenin dolu olma olasılığı), `_Wobble` 0.06 (dünya birimi).
Palet: kırmızı #E55D40, pembe #F57A8E, turkuaz #1FB7B2, sarı #FDD98A, mor #AD6A9C, siyah #0A0A0A.

Üç katman, hepsi hücre + `_Seed` hash'iyle; komşu 3×3 hücre değerlendirilir:

| Katman | Hücre (birim) | İçerik |
|---|---|---|
| Büyük şekiller | 7 | daire, kare, dikdörtgen, üçgen; boy 1.5–4.5; rastgele dönüş; %75 kontur (kalınlık 0.1), %25 dolu |
| Küçük kareler | 1.5 | yalnız düşük frekanslı gürültünün yüksek olduğu kümelerde; boy 0.35–0.6; dolu; hafif dönük |
| Dama kümeleri | 13 | olasılık `_Density * 0.4`; 0.6 birimlik karelerden elmas biçimli (yarıçap 2–3 kare) dama; siyah, 1–2 karesi renkli |

Titrek kenar: SDF'ye `(ValueNoise(p * 4) - 0.5) * _Wobble` eklenir.
Kesişim: iki büyük şeklin iç alanı örtüşüyor ve en az biri doluysa, örtüşme hash'le seçilen üçüncü bir palet rengine boyanır.

- [ ] **Step 2: Derlemeyi doğrula** (Task 1 Step 3'teki komut, `.../Shapes`). Expected: `False`

- [ ] **Step 3: Materyali oluştur, quad'a geçici ata, Task 1 Step 5 kontrollerini tekrarla**

Expected: ek olarak hücre sınırında kesik şekil yok; kesişimlerde üçüncü renk görünüyor; beyaz oda blokları hâlâ seçiliyor (seçilmiyorsa kullanıcıya söyle).

- [ ] **Step 4: `docs/systems/background.md`'yi yaz**

Ne olduğu, quad'ın yeri, stilin materyalden nasıl değiştirildiği, property tablosu, riskler (CRT moiré, beyaz bloklar), "Son kod doğrulaması" tarihi.

- [ ] **Step 5: Kullanıcıya teslim**

İki stilin görüntüsünü gönder, quad'da hangi materyalin kaldığını söyle (varsayılan: Tarama), gamepad ile hareket halinde bakmasını iste: dikkat dağıtıyor mu, titriyor mu, güç ve parallax uygun mu.
