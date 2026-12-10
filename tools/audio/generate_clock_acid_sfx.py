"""İnen saatin asite batış seslerini sentezler (docs/saat-asit-batis-plani.md A1, A2, A3).

Çalıştır:  python tools/audio/generate_clock_acid_sfx.py
Çıktı:     Assets/Audio/SFX/ClockAcid/*.wav  (mono, 16-bit, 44.1 kHz)

- Acid_Plop_1..3   asite giriş: düşen "bloop" + kısa sıçrama gürültüsü + cızırtı kuyruğu (0.4 sn)
- Acid_Glup        tamamen batınca üç yükselen kabarcık (0.45 sn)
- Acid_Bubbles     batmış saat çalarken boğuk çalmanın üstüne binen kabarcık kümesi (1.4 sn, alçak geçirilmiş)
- Acid_SizzleLoop  batarken çalan kesintisiz cızırtı döngüsü (3 sn). Döngü dairesel kurulur: gürültü FFT ile dairesel
                   süzülür, çıtırtılar ve kabarcıklar dairesel yerleşir, genlik dalgalanması tam turla biter; ek yeri duyulmaz.

Tik ve çalmanın boğukluğu dosya değil: oyunda AudioLowPassFilter (ClockAcidSink). Gereken: numpy. Sabit tohum.
"""
import os
import wave

import numpy as np

SR = 44100
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
OUT = os.path.join(ROOT, "Assets", "Audio", "SFX", "ClockAcid")
RNG = np.random.default_rng(23)


def t_axis(seconds):
    return np.arange(int(SR * seconds)) / SR


def sweep(f0, f1, seconds, curve=3.0):
    """Üstel frekans süpürmesi (bloop/kabarcık)."""
    t = t_axis(seconds)
    f = f0 * (f1 / f0) ** ((t / seconds) ** (1.0 / curve))
    return np.sin(2 * np.pi * np.cumsum(f) / SR)


def env(n, attack, decay):
    t = np.arange(n) / SR
    a = np.clip(t / max(attack, 1e-4), 0, 1)
    return a * np.exp(-t / max(decay, 1e-4))


def band(x, lo, hi, circular=False):
    """FFT bant geçiren. circular=False iken sıfır doldurup keser (tek atımlık sesler)."""
    n = len(x)
    m = n if circular else n * 2
    spec = np.fft.rfft(x, m)
    freqs = np.fft.rfftfreq(m, 1 / SR)
    soft = np.clip((freqs - lo) / (lo * 0.3 + 1), 0, 1) * np.clip((hi - freqs) / (hi * 0.3 + 1), 0, 1)
    return np.fft.irfft(spec * soft, m)[:n]


def place(buf, sound, at, circular=False):
    start = int(at * SR)
    for i in range(len(sound)):
        j = start + i
        if circular:
            buf[j % len(buf)] += sound[i]
        elif j < len(buf):
            buf[j] += sound[i]


def bubble(f0, seconds, rise=2.2):
    s = sweep(f0, f0 * rise, seconds, curve=1.5)
    return s * env(len(s), 0.004, seconds * 0.45)


def crackle(n_events, length, lo=2500, hi=9000, circular=False):
    buf = np.zeros(length)
    for _ in range(n_events):
        click = RNG.standard_normal(int(SR * RNG.uniform(0.002, 0.008)))
        click *= env(len(click), 0.0003, 0.002) * RNG.uniform(0.3, 1.0)
        place(buf, click, RNG.uniform(0, length / SR), circular)
    return band(buf, lo, hi, circular)


def fade_out(x, seconds):
    n = min(len(x), int(SR * seconds))
    x = x.copy()
    x[-n:] *= np.linspace(1, 0, n) ** 2
    return x


def write(name, x, peak=0.85):
    x = x - np.mean(x)
    x = x / (np.max(np.abs(x)) + 1e-9) * peak
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, name + ".wav")
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((x * 32767).astype("<i2").tobytes())
    print(path, f"{len(x) / SR:.2f} s")


def plop(variant):
    length = int(SR * 0.4)
    buf = np.zeros(length)
    f0 = [240, 210, 275][variant]
    body = sweep(f0, f0 * 0.42, 0.16) * env(int(SR * 0.16), 0.002, 0.05)
    place(buf, body, 0.0)
    splash = band(RNG.standard_normal(int(SR * 0.09)), 900, 4500) * env(int(SR * 0.09), 0.001, 0.025) * 0.8
    place(buf, splash, 0.005)
    tail = crackle(40, int(SR * 0.3)) * np.linspace(1, 0, int(SR * 0.3)) ** 1.5 * 0.5   # cızırtı ≈6 dB altta
    place(buf, tail, 0.07)
    return fade_out(buf, 0.06)


def glup():
    length = int(SR * 0.45)
    buf = np.zeros(length)
    for at, f in ((0.0, 150), (0.12, 185), (0.27, 160)):
        place(buf, bubble(f, 0.09, rise=2.8), at)
    thump = sweep(90, 55, 0.12) * env(int(SR * 0.12), 0.003, 0.04) * 0.5
    place(buf, thump, 0.0)
    return fade_out(buf, 0.05)


def bubbles():
    length = int(SR * 1.4)
    buf = np.zeros(length)
    for i in range(16):
        at = RNG.uniform(0, 1.1) * (0.5 + 0.5 * i / 16)
        amp = 0.4 + 0.6 * (1 - i / 16)
        place(buf, bubble(RNG.uniform(200, 520), RNG.uniform(0.05, 0.11)) * amp, at)
    return fade_out(band(buf, 80, 1600), 0.3)   # suyun altından


def sizzle_loop(seconds=3.0):
    n = int(SR * seconds)
    hiss = band(RNG.standard_normal(n), 2200, 7500, circular=True) * 0.35
    t = np.arange(n) / SR
    # Yavaş dalgalanma: frekanslar tam tur (3 sn'de 2 ve 5 tur), döngü ek yerinde süreklilik
    hiss *= 0.75 + 0.15 * np.sin(2 * np.pi * 2 / seconds * t) + 0.1 * np.sin(2 * np.pi * 5 / seconds * t + 1.3)
    loop = hiss + crackle(260, n, circular=True) * 0.9
    pops = np.zeros(n)
    for _ in range(9):
        place(pops, bubble(RNG.uniform(380, 900), RNG.uniform(0.03, 0.06)) * RNG.uniform(0.15, 0.35),
              RNG.uniform(0, seconds), circular=True)
    return loop + pops


if __name__ == "__main__":
    for v in range(3):
        write(f"Acid_Plop_{v + 1}", plop(v))
    write("Acid_Glup", glup())
    write("Acid_Bubbles", bubbles(), peak=0.7)
    write("Acid_SizzleLoop", sizzle_loop(), peak=0.6)
