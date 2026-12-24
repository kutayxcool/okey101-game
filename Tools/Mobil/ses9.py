"""Isırma ve çiğneme sesi: kuru çıtırtı, ardından yumuşayan üç çiğneme."""
import os, numpy as np, soundfile as sf
from scipy.signal import butter, sosfilt
R = 44100; g = np.random.RandomState(12); n = int(1.15 * R); o = np.zeros(n)
bp = lambda x, a, b: sosfilt(butter(2, [a, b], 'band', fs=R, output='sos'), x)
def grain(at, d, a, lo, hi):
    k = int(d * R); i = int(at * R); x = bp(g.randn(k), lo, hi) * np.exp(-np.arange(k) / R * 7 / d) * np.minimum(1, np.arange(k) / 60); o[i:i + k] += x[:max(0, n - i)] * a
for _ in range(16): grain(g.uniform(0, .11), .02, g.uniform(.3, 1), 1200, 5200)
for c, a in ((.32, .5), (.58, .38), (.84, .26)):
    for _ in range(9): grain(c + g.uniform(0, .10), .035, a * g.uniform(.4, 1), 260, 1900)
sf.write(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/Resources/Mobil/Ses/isir.wav'), (o / np.abs(o).max() * .5).astype(np.float32), R, subtype='PCM_16')
