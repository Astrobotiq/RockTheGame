# Yerçekimi taklası sprite'ı (GRS)

Yerçekimi dönerken (`PlayerGravityVisual` 0↔180° takla, `GravityFlipVisualDuration` 0.15 sn) Candy'nin arkadan görünen tek kare sprite'ı gösterilir. Yalnızca görünüm; fizik, yön ve kurallar değişmez.

## Kaynak

- Orijinal: `%USERPROFILE%/Downloads/1795678271289.png` (64×64 RGBA, saydam). Pembe kafa, sarı taç, turuncu gövde; **yüz yok** (arkadan görünüm).
- `Neon Yeşil Havuzda…` dosyaları yalnızca referans render, kullanılmaz.

## Bugünkü yapı

- `Player/Visual` kökü `PlayerGravityVisual` ile döner; `Player/Visual/Animation` üzerindeki Animator sprite'ı seçer.
- Controller: `Assets/Sprites/Candy/Candy.controller`. Parametreler: `Speed`, `IsGrounded`, `VerticalVelocity`, `IsSwinging`, `IsDashing`, `IsWallClimbing`, `IsWallSliding`, `DashTrigger`. Any State'ten 2 geçiş var (dash).
- Parametreleri `PlayerAnimationController` her karede yazar.
- Mevcut Candy sprite'ları: 64×64, PPU 24, pivot (32,32).
- Gözler ayrı obje (`PlayerEyesController`).

## GRS1: kurulum (#code)

1. Dosyayı `Assets/Sprites/Candy/GravityFlip.png` olarak kopyala (Unity CLI ile; `.meta`'yı elle yazma). İçe aktarma ayarlarını `Run.png`'den kopyala: Sprite (Single), PPU 24, pivot Center, filtre/sıkıştırma/mipmap aynı.
2. `Assets/Sprites/Candy/GravityFlip.anim`: tek kare, `SpriteRenderer.m_Sprite` = GravityFlip, loop açık.
3. `Candy.controller`:
   - Yeni bool `IsGravityFlipping`.
   - Yeni state `GravityFlip` (motion = GravityFlip.anim).
   - Any State → GravityFlip: koşul `IsGravityFlipping == true`, exit time yok, süre 0, `canTransitionToSelf = false`; dash geçişlerinden **önce** sıralanır.
   - GravityFlip → `Locomotion` (`IsGrounded`) ve → `JumpDownward-Idle` (havada): koşul `IsGravityFlipping == false`, süre 0. Mevcut hava/yer geçişleri o kareden devralır.
4. `PlayerGravityVisual`: `public bool IsFlipping => _angle != _target;`
5. `PlayerAnimationController`: `PlayerGravityVisual` referansı (Awake'te `GetComponentInParent`), her karede `animator.SetBool(IsGravityFlippingHash, gravityVisual.IsFlipping)`.
6. Gözler: takla süresince gizlenir (arkadan görünüşte yüz yok). `PlayerEyesController` göz renderer'larını `IsFlipping` iken kapatır, bitince açar. Göz konumu/aynalama mantığına dokunma.
7. Doğrulama: compile temiz; EditMode `GravityFlipVisualMathTests`; PlayMode `GravityRulesTests` (oyuncu kodu). Play Mode'da bölgeyi çevirip takla ortasında 1 kare yakala (sprite arkadan, gözler yok), takla sonunda normal animasyona döndüğünü gör.
8. `docs/systems/gravity.md` "Görsel" bölümüne bir madde + "Son kod doğrulaması" tarihi.

## GRS2: gamepad testi (#test)

- Sprite 0.15 sn'de ~9 kare görünür: fark ediliyor mu, yoksa fazla mı kısa?
- Gözlerin kaybolup geri gelmesi göze batıyor mu?
- Dash/swing sırasında çevirince sprite takılıyor ya da yanlış state'e dönüyor mu?
- Kısa gelirse seçenek (kullanıcının kararı): sprite'ı takla bittikten sonra birkaç kare daha tutmak (yeni `PlayerStatsSO` alanı) ya da `GravityFlipVisualDuration`'ı uzatmak.
