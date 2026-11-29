"""VCSL (CC0) kayıtlarından bounce pad nota örneklerini hazırlar.

Çalıştır:  python -I tools/audio/prepare_bounce_notes.py <ham dosyaların klasörü>
Kaynak:    https://github.com/sgossner/VCSL (dosya adları aşağıda SOURCES'ta)
Çıktı:     Assets/Audio/SFX/Notes/<enstruman>_<kök midi>.wav  (mono, 16-bit, 44.1 kHz)

Baştaki sessizlik kırpılır, perde tam notaya düzeltilir, ses 1.2 sn'de söndürülür.
Dosya adındaki midi paletteki NoteZone.rootMidi'dir. Vibrafon kayıtları gerçekte bir oktav yukarıdadır
(72 -> 84 çalar): kulak testinde bu register beğenildi, palet aralığı (A4-G6) ise enstrümanlar arasında ortak.
Gereken: numpy, scipy.
"""
import os
import sys

import numpy as np
from scipy.io import wavfile

SR = 44100
LENGTH = 1.2
FADE = 0.25
OUT = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Audio", "SFX", "Notes")

# (kaynak dosya, çıktı adı, kaydın gerçekte çalması gereken midi)
SOURCES = [
    ("Vibes_soft_C5_v1_rr1_Main.wav", "vibrafon_72", 84),
    ("Vibes_soft_E5_v1_rr1_Main.wav", "vibrafon_76", 88),
    ("KSHarp_C5_mf1.wav", "arp_72", 72),
    ("KSHarp_G5_mf1.wav", "arp_79", 79),
]


def hz(midi):
    return 440.0 * 2.0 ** ((midi - 69) / 12.0)


def load(path):
    rate, data = wavfile.read(path)
    data = data.astype(np.float64)
    if data.ndim > 1:
        data = data.mean(axis=1)
    data /= np.abs(data).max()
    data = data[max(0, np.argmax(np.abs(data) > 0.03) - 64):]
    if rate != SR:
        data = np.interp(np.arange(int(len(data) * SR / rate)) * rate / SR, np.arange(len(data)), data)
    return data


def cents_off(data, midi):
    """Hedef frekansın +-70 cent çevresindeki en güçlü FFT tepesinin cent sapması."""
    x = data[:SR]
    size = len(x) * 8
    spec = np.abs(np.fft.rfft(x * np.hanning(len(x)), size))
    freqs = np.fft.rfftfreq(size, 1.0 / SR)
    target = hz(midi)
    mask = (freqs > target * 2 ** (-70 / 1200)) & (freqs < target * 2 ** (70 / 1200))
    return 1200 * np.log2(freqs[mask][np.argmax(spec[mask])] / target)


def process(data, midi):
    ratio = 2.0 ** (-cents_off(data, midi) / 1200.0)  # perde düzeltme
    data = np.interp(np.arange(int(len(data) / ratio)) * ratio, np.arange(len(data)), data)
    data = data[: int(SR * LENGTH)].copy()
    fade = int(SR * FADE)
    data[-fade:] *= np.linspace(1.0, 0.0, fade)
    data[:64] *= np.linspace(0.0, 1.0, 64)  # tık önleyici
    return data / np.abs(data).max() * 0.7


def main(source_dir):
    for file_name, out_name, midi in SOURCES:
        data = process(load(os.path.join(source_dir, file_name)), midi)
        wavfile.write(os.path.join(OUT, out_name + ".wav"), SR, (data * 32767).astype(np.int16))
        print("%-12s %.2f sn  kalan sapma %+.1f cent" % (out_name, len(data) / SR, cents_off(data, midi)))


if __name__ == "__main__":
    main(sys.argv[1])
