# Eğlence masalarının sesleri: top atışı, su, patlama, torba, bilek yatışı, piyon kırma. Hepsi burada hesaplanır, hazır kayıt yoktur.
# Kullanım: python sesler.py [çıktı klasörü]   (yoksa Assets/Resources/Sounds/Parti)
import os
import sys

import numpy as np
import soundfile as sf
from scipy.signal import butter, sosfilt

SR = 44100
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Resources/Sounds/Parti")
rng = np.random.default_rng(12)


def t(sec): return np.arange(int(SR * sec)) / SR
def noise(sec): return rng.standard_normal(int(SR * sec))
def band(x, lo=None, hi=None, order=2):
    if lo and hi: return sosfilt(butter(order, [lo, hi], "band", fs=SR, output="sos"), x)
    return sosfilt(butter(order, lo or hi, "high" if lo else "low", fs=SR, output="sos"), x)
def fall(sec, k, attack=.002):
    a = t(sec)
    return np.minimum(1, a / attack) * np.exp(-a * k)
def at(out, x, sec):
    i = int(sec * SR); n = min(len(x), len(out) - i)
    if n > 0: out[i:i + n] += x[:n]
def room(x, wet=.22, sec=.5):
    # Küçük oda: seyrek yansımalar ve yumuşak kuyruk.
    ir = noise(sec) * np.exp(-t(sec) * 9); ir = band(ir, 180, 4200)
    y = np.convolve(x, ir)[:len(x) + int(SR * sec)] / np.sqrt(np.sum(ir ** 2))
    d = np.zeros_like(y); d[:len(x)] = x
    return d + wet * y
def save(name, x, peak=.85):
    x = x - np.mean(x)
    end = int(SR * .03); x[-end:] *= np.linspace(1, 0, end)
    x = np.tanh(x / np.max(np.abs(x)) * 1.25)
    os.makedirs(OUT, exist_ok=True)
    sf.write(os.path.join(OUT, name + ".wav"), (x / np.max(np.abs(x)) * peak).astype(np.float32), SR, subtype="PCM_16")
    print(name, f"{len(x) / SR:.2f} sn")


def top():
    s = 1.1; a = t(s)
    boom = np.sin(2 * np.pi * np.cumsum(52 + 95 * np.exp(-a * 22)) / SR) * fall(s, 6)
    crack = band(noise(s), 500, 5200) * fall(s, 42, .0006)
    air = band(noise(s), hi=420) * fall(s, 7) * 2.2
    save("top", room(boom * 1.1 + crack * .55 + air * .5))


def su():
    s = 1.25; out = np.zeros(int(SR * s))
    at(out, band(noise(.5), 350, 2600) * fall(.5, 9, .012) * 1.1, 0)
    at(out, band(noise(.9), 1800, 9000) * fall(.9, 6, .05) * .5, .06)
    for _ in range(16):
        d = .05 + rng.random() * .09; a = t(d); f = 420 + rng.random() * 900
        at(out, np.sin(2 * np.pi * (f * a + 900 * a * a * 6)) * fall(d, 38, .004) * (.12 + .2 * rng.random()), .12 + rng.random() * .75)
    save("su", room(out, .16), .75)


def patlama(name, s, k, low):
    a = t(s)
    body = np.sin(2 * np.pi * np.cumsum(low + 70 * np.exp(-a * 14)) / SR) * fall(s, k * .8)
    rumble = band(noise(s), hi=260) * fall(s, k) * 3.2
    crack = band(noise(s), 700, 7000) * fall(s, 24, .0008)
    debris = np.zeros(len(a))
    for _ in range(int(s * 16)):
        d = .04 + rng.random() * .05
        at(debris, band(noise(d), 1200, 6500) * fall(d, 70, .001) * rng.random() * .35, .12 + rng.random() * (s - .3))
    save(name, room(body + rumble * .7 + crack * .7 + debris, .28, .7))


def torba():
    # Kadife torbada birbirine değen tahta kütükler.
    s = 1.15; out = np.zeros(int(SR * s))
    for i in range(30):
        d = .07; a = t(d); f = 900 + rng.random() * 1100
        k = np.sin(2 * np.pi * f * a) * fall(d, 85, .0008) + .5 * np.sin(2 * np.pi * f * 2.42 * a) * fall(d, 130, .0006)
        at(out, k * (.25 + .75 * rng.random()), .02 + (i / 30) * .95 + rng.random() * .04)
    cloth = band(noise(s), 300, 1900) * (.35 + .65 * np.abs(np.sin(t(s) * 9))) * .16
    save("torba", room(band(out, hi=4200) + cloth, .14), .7)


def bilek():
    s = .7; a = t(s)
    thud = np.sin(2 * np.pi * np.cumsum(74 + 60 * np.exp(-a * 30)) / SR) * fall(s, 13)
    slap = band(noise(s), 500, 3600) * fall(s, 48, .001)
    wood = np.sin(2 * np.pi * 205 * a) * fall(s, 26) * .5
    save("bilek", room(thud + slap * .5 + wood, .2))


def itis():
    # Bilek yüklenince kolun ve masanın gıcırtısı.
    s = .34; a = t(s)
    creak = np.zeros(len(a)); p = 0
    while p < s - .02:
        d = .014; b = t(d)
        at(creak, np.sin(2 * np.pi * (310 + 90 * p / s) * b) * fall(d, 260, .0005) * (.5 + .5 * rng.random()), p)
        p += .007 + .004 * rng.random()
    save("itis", room(creak + band(noise(s), 200, 900) * fall(s, 10, .05) * .25, .15, .3), .6)


def kir():
    s = .5; out = np.zeros(int(SR * s))
    for when, f, g in ((0, 620, 1), (.055, 830, .7), (.13, 700, .45), (.2, 760, .28)):
        a = t(.12)
        at(out, (np.sin(2 * np.pi * f * a) * fall(.12, 55, .0006) + .6 * np.sin(2 * np.pi * f * 2.6 * a) * fall(.12, 95, .0005) + band(noise(.12), 1500, 7000) * fall(.12, 160, .0004) * .5) * g, when)
    save("kir", room(out, .18), .8)


top(); su(); patlama("isabet", 1.3, 6, 46); patlama("batis", 2.3, 2.6, 36); torba(); bilek(); itis(); kir()
