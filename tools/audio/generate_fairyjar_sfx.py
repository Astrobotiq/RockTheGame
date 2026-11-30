"""Peri ve cam kavanoz seslerini üretir (docs/peri-kavanoz-etkilesim-ses-plani.md B2, B4).

Çalıştır:  python tools/audio/generate_fairyjar_sfx.py
Girdi:     Assets/Audio/SFX/FairyJar/Source/*.wav  (CC0, kaynaklar SOURCE.txt'de)
           Assets/Audio/SFX/Notes/vibrafon_72.wav, vibrafon_76.wav, arp_79.wav  (VCSL, CC0)
Çıktı:     Assets/Audio/SFX/FairyJar/*.wav  (mono, 16-bit, 44.1 kHz)

Tonal sesler A minör pentatonikte (bounce pad notalarıyla aynı akort), kök örnekten perde kaydırma = yeniden örnekleme.
Vibrafon örnekleri dosya adındaki notadan bir oktav yukarıda çalar (72 → C6, 76 → E6; Notes/LICENSE.md).
Gereken: numpy. Rastgelelik sabit tohumlu, çıktı tekrarlanabilir.
"""
import os
import wave

import numpy as np

SR = 44100
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
SRC = os.path.join(ROOT, "Assets", "Audio", "SFX", "FairyJar", "Source")
NOTES = os.path.join(ROOT, "Assets", "Audio", "SFX", "Notes")
OUT = os.path.join(ROOT, "Assets", "Audio", "SFX", "FairyJar")
RNG = np.random.default_rng(11)


def load(path):
    with wave.open(path, "rb") as w:
        sr, ch, n = w.getframerate(), w.getnchannels(), w.getnframes()
        data = np.frombuffer(w.readframes(n), dtype=np.int16).astype(np.float32) / 32768.0
    if ch > 1:
        data = data.reshape(-1, ch).mean(axis=1)
    if sr != SR:
        data = resample(data, SR / sr)
    return data


def resample(x, ratio):
    """Uzunluğu ratio katına çeker (ratio < 1: hızlanır, perde yükselir)."""
    n = max(1, int(len(x) * ratio))
    return np.interp(np.linspace(0, len(x) - 1, n), np.arange(len(x)), x).astype(np.float32)


def shift(x, semitones):
    return resample(x, 2.0 ** (-semitones / 12.0))


def trim_silence(x, threshold=0.01):
    idx = np.where(np.abs(x) > threshold * np.max(np.abs(x)))[0]
    return x[idx[0]:] if len(idx) else x


def fade_out(x, seconds, length=None):
    if length is not None:
        x = x[:int(length * SR)]
    n = min(len(x), int(seconds * SR))
    x = x.copy()
    x[len(x) - n:] *= np.linspace(1.0, 0.0, n) ** 2
    return x


def mix(parts):
    """parts: (sinyal, başlangıç sn, kazanç) listesi."""
    end = max(int(t * SR) + len(s) for s, t, _ in parts)
    out = np.zeros(end, dtype=np.float32)
    for s, t, g in parts:
        i = int(t * SR)
        out[i:i + len(s)] += s * g
    return out


def highpass(x, hz):
    """Tek kutuplu yüksek geçiren (tonal seslerde gümbürtüyü keser, plan B3)."""
    a = np.exp(-2 * np.pi * hz / SR)
    y = np.zeros_like(x)
    prev_x = prev_y = 0.0
    for i, v in enumerate(x):
        prev_y = a * (prev_y + v - prev_x)
        prev_x = v
        y[i] = prev_y
    return y


def write(name, x, peak=0.85):
    x = x / max(1e-9, np.max(np.abs(x))) * peak
    path = os.path.join(OUT, name + ".wav")
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((np.clip(x, -1, 1) * 32767).astype(np.int16).tobytes())
    print(f"{name}.wav  {len(x) / SR:.2f} sn")


def src(name):
    return trim_silence(load(os.path.join(SRC, name + ".wav")))


def note(sample, root_midi, midi, length=0.9):
    """Örneği hedef notaya kaydırır, kısaltır, söndürür, 200 Hz altını keser."""
    return highpass(fade_out(shift(sample, midi - root_midi), 0.35, length), 200)


def main():
    # ---- Cam kırılması: OpenGameArt shatter + Kenney cam çatlağı (transient), 5 varyant ----
    shatter = fade_out(src("glass_breaking"), 0.35, 0.95)
    for k in range(5):
        crack = src(f"impact_glass_heavy_{k:03d}")
        body = shift(shatter, RNG.uniform(-1.0, 1.0))
        write(f"FairyJar-Break_{k}", mix([(crack, 0.0, 0.9), (body, 0.008, 0.8)]))

    # ---- Dokunma: Kenney hafif cam tıkı, değişmeden (5 varyant) ----
    for k in range(5):
        write(f"FairyJar-Touch_{k}", src(f"impact_glass_light_{k:03d}"), peak=0.7)

    # ---- Tok vuruş: Kenney yumuşak ağır darbe, biraz pes (5 varyant) ----
    for k in range(5):
        write(f"FairyJar-Thump_{k}", shift(src(f"impact_soft_heavy_{k:03d}"), -3), peak=0.8)

    # ---- Zincir kopması: pluck (yukarı kayan perde hissi için iki katman) + boncuk şıkırtısı, 3 varyant ----
    pluck = src("pluck_002")
    coins = fade_out(src("handle_coins"), 0.25, 0.6)
    for k, semis in enumerate((0, 2, -2)):
        write(f"FairyJar-ChainSnap_{k}", mix([
            (shift(pluck, semis), 0.0, 1.0),
            (shift(pluck, semis + 5), 0.03, 0.45),
            (shift(coins, RNG.uniform(-1, 1)), 0.05, 0.55),
        ]))

    # ---- Peri toplama 'pop'u: Kenney drop, bir tık tiz ----
    write("Fairy-CollectPop", shift(src("drop_002"), 3), peak=0.6)

    # ---- Tonal (VCSL) ----
    vib_c6 = trim_silence(load(os.path.join(NOTES, "vibrafon_72.wav")))  # gerçekte C6 = 84
    vib_e6 = trim_silence(load(os.path.join(NOTES, "vibrafon_76.wav")))  # gerçekte E6 = 88
    harp_g5 = trim_silence(load(os.path.join(NOTES, "arp_79.wav")))      # G5 = 79

    def vib(midi, length=0.9):
        return note(vib_c6, 84, midi, length) if abs(midi - 84) <= abs(midi - 88) else note(vib_e6, 88, midi, length)

    # İmza (hak yenilendi): E5 → A5 harp, üstünde bir oktav yukarı vibrafon parıltısı. Varyasyonsuz.
    write("FairyJar-SlingshotRefill", mix([
        (note(harp_g5, 79, 76, 0.5), 0.0, 1.0),
        (note(harp_g5, 79, 81, 0.7), 0.085, 1.0),
        (vib(93, 0.6), 0.085, 0.35),
    ]))

    # Peri kurtuldu: A5 – C6 – E6 yükselen arpej.
    write("Fairy-Freed", mix([(vib(81, 0.5), 0.0, 0.9), (vib(84, 0.5), 0.07, 0.9), (vib(88, 0.8), 0.14, 1.0)]), peak=0.75)

    # Hedefe vardı: tek E6 pingi.
    write("Fairy-Arrive", vib(88, 0.6), peak=0.55)

    # Yeniden doğdu: ters çalınan C6 (kısa, 'geri geldi').
    rev = fade_out(vib(84, 0.45), 0.05)[::-1].copy()
    write("Fairy-Respawn", fade_out(rev, 0.03), peak=0.55)

    # Uçup gidiyor (dash sonrası, toplanamaz): yukarı süzülen, kısılan koşu.
    run = [(vib(m, 0.4), i * 0.055, 1.0 - i * 0.17) for i, m in enumerate((81, 84, 86, 88, 91))]
    write("Fairy-FlyAway", mix(run), peak=0.6)

    # Boncuk tıkı (FJS4): kısa, kuru C7 (marimba/glock karakteri). Perdeyi oyun kaydırır (A6, C7, E7; sarkan ipte +3).
    bead = vib(96, 0.2)
    bead = bead * np.exp(-np.arange(len(bead)) / SR / 0.045)
    write("FairyJar-Bead", bead, peak=0.6)

    # Canlı peri parıltısı (FJS4): yumuşak D7; perdeyi oyun pentatonik yürüyüşle kaydırır (A6–G7).
    write("Fairy-Twinkle", vib(98, 0.7), peak=0.5)


if __name__ == "__main__":
    main()
