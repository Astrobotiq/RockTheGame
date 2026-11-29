# Bounce pad nota örnekleri

## Kullanılanlar: `vibrafon_*.wav`, `arp_*.wav`

Kaynak: [VCSL, Versilian Community Sample Library](https://github.com/sgossner/VCSL), **CC0 1.0** (ticari kullanım serbest, atıf gerekmez). İndirme: 2026-11-29.

| Proje dosyası | VCSL dosyası |
|---|---|
| `vibrafon_72` | `Idiophones/Struck Idiophones/Vibraphone/Soft Mallets/Vibes_soft_C5_v1_rr1_Main.wav` |
| `vibrafon_76` | `Idiophones/Struck Idiophones/Vibraphone/Soft Mallets/Vibes_soft_E5_v1_rr1_Main.wav` |
| `arp_72` | `Chordophones/Composite Chordophones/Concert Harp/KSHarp_C5_mf1.wav` |
| `arp_79` | `Chordophones/Composite Chordophones/Concert Harp/KSHarp_G5_mf1.wav` |

- Üretici: `tools/audio/prepare_bounce_notes.py` (kırpma, perde düzeltme, 1.2 sn söndürme).
- Dosya adındaki sayı paletteki `rootMidi`. Vibrafon gerçekte bir oktav yukarıda çalar (72 → 84), bilerek.

## Kullanılmayanlar: `sitar_*`, `fmbell_*`, `reverse_*`, `phasesynth_*`

Projede sentezlenmişti (`tools/audio/generate_bounce_notes.py`), kulak testinde beğenilmedi; palet artık bunlara bakmıyor.
