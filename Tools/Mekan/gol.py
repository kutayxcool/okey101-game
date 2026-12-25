# Salonun gol sevinci: onlarca sesin aynı anda "gooool" diye yükselmesi, alkış ve ıslık. Hepsi burada üretilir.
# Kullanım: python Tools/Mekan/gol.py  ->  Assets/Resources/Mekan/gol.ogg
import numpy as np, soundfile as sf
from scipy.signal import lfilter

R = 44100
rng = np.random.default_rng(7)
N = int(R * 5.2)
t = np.arange(N) / R
out = np.zeros((N, 2))


def formant(x, freqs):
    y = np.zeros_like(x)
    for f, bw, g in freqs:
        r = np.exp(-np.pi * bw / R)
        y += g * lfilter([1 - r], [1, -2 * r * np.cos(2 * np.pi * f / R), r * r], x)
    return y


for v in range(46):
    start, length = rng.uniform(0, .38), rng.uniform(2.6, 4.6)
    base = rng.uniform(150, 260) * (1.7 if v % 7 == 0 else 1)
    u = np.clip((t - start) / length, 0, 1)
    pitch = base * (1 + .34 * np.sin(np.pi * np.clip(u * 1.25, 0, 1)) + .012 * np.sin(2 * np.pi * rng.uniform(4.5, 6.5) * t + v))
    phase = np.cumsum(pitch) / R + rng.random()
    saw = 2 * (phase % 1) - 1 + .25 * rng.standard_normal(N)
    k = rng.uniform(.9, 1.12)
    voice = formant(saw, [(520 * k, 90, 1), (930 * k, 110, .7), (2500 * k, 180, .16), (3300 * k, 220, .08)])
    env = np.clip((t - start) / .16, 0, 1) * np.clip((start + length - t) / 1.5, 0, 1) ** 1.4
    pan = rng.uniform(.15, .85)
    gain = rng.uniform(.5, 1)
    out[:, 0] += voice * env * gain * (1 - pan)
    out[:, 1] += voice * env * gain * pan
out /= np.abs(out).max()

# Alkış: kısa gürültü patlamaları.
clap = np.zeros((N, 2))
for c in range(620):
    at = int(R * rng.uniform(.5, 4.7))
    n = int(R * .018)
    if at + n >= N:
        continue
    burst = rng.standard_normal(n) * np.exp(-np.arange(n) / (R * .0035))
    burst = formant(burst, [(rng.uniform(900, 2100), 500, 1)])
    p = rng.uniform(.1, .9)
    fade = np.clip((4.9 - at / R) / 1.8, 0, 1)
    clap[at:at + n, 0] += burst * (1 - p) * fade
    clap[at:at + n, 1] += burst * p * fade
clap /= np.abs(clap).max()

whistle = np.zeros(N)
for a, d, f in ((.7, .7, 2300), (1.7, .9, 2600), (3.0, .6, 2450)):
    u = (t - a) / d
    on = (u > 0) & (u < 1)
    f0 = f * (1 + .16 * np.sin(np.pi * np.clip(u, 0, 1)))
    whistle += on * np.sin(2 * np.pi * np.cumsum(f0) / R) * np.sin(np.pi * np.clip(u, 0, 1)) ** .5
mix = out * .82 + clap * .34 + (whistle * .045)[:, None]
# Salonun kısa yankısı.
wet = np.zeros_like(mix)
for d, g in ((.031, .30), (.047, .24), (.071, .18), (.103, .12)):
    k = int(d * R)
    wet[k:] += mix[:-k, ::-1] * g
mix = np.tanh((mix + wet) * 1.25)
mix *= np.clip((5.2 - t) / .5, 0, 1)[:, None] * .86 / np.abs(mix).max()
sf.write('Assets/Resources/Mekan/gol.ogg', mix, R, format='OGG', subtype='VORBIS')
print('gol.ogg', round(len(mix) / R, 1), 'sn')
