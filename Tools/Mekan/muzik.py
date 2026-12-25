# Mekân müzikleri: beş parça da burada bestelenir ve sentezlenir; dışarıdan kayıt ya da örnek kullanılmaz.
# Kullanım: python Tools/Mekan/muzik.py Assets/Resources/Mekan/Muzik   (numpy, scipy, soundfile)
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import numpy as np
import soundfile as sf
from scipy.signal import butter, lfilter, sosfilt

SR = 32000
NOTES = {n: i for i, n in enumerate(["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"])}


def hz(n, cents=0):
    """'A4' ya da midi numarası -> frekans."""
    m = n if isinstance(n, (int, float)) else NOTES[n[:-1]] + 12 * (int(n[-1]) + 1)
    return 440 * 2 ** ((m - 69 + cents / 100) / 12)


def t_(d):
    return np.arange(int(d * SR)) / SR


def band(x, lo=None, hi=None, order=2):
    if lo and hi:
        return sosfilt(butter(order, [lo, hi], "band", fs=SR, output="sos"), x)
    return sosfilt(butter(order, lo or hi, "high" if lo else "low", fs=SR, output="sos"), x)


class Tape:
    """Parçanın bandı: notalar üstüne yazılır; sonu başına sarar, döngüde dikiş duyulmaz."""

    def __init__(self, seconds, seed):
        self.n = int(seconds * SR)
        self.dry = np.zeros(self.n)
        self.wet = np.zeros(self.n)
        self.r = np.random.default_rng(seed)

    def put(self, x, at, vol=1.0, room=.25):
        i = (int(at * SR) + np.arange(len(x))) % self.n
        np.add.at(self.dry, i, x * vol)
        if room:
            np.add.at(self.wet, i, x * vol * room)

    def finish(self, room=1.4, peak=.86, warm=9000):
        # Oda: yoğunluğu artan, tizi sönen kuyruk (dairesel katlama; döngü bozulmaz).
        t = t_(room * 1.6)
        ir = self.r.standard_normal(len(t)) * np.exp(-t * 6.9 / room)
        ir = band(ir, 180, 5200) * np.minimum(1, t * 60)
        ir /= np.sqrt(np.sum(ir ** 2))
        k = np.zeros(self.n)
        k[:len(ir)] = ir
        out = self.dry + np.fft.irfft(np.fft.rfft(self.wet) * np.fft.rfft(k), self.n)
        f = np.fft.rfftfreq(self.n, 1 / SR)
        out = np.fft.irfft(np.fft.rfft(out) * (f / 45) ** 2 / (1 + (f / 45) ** 2) / (1 + (f / warm) ** 4) ** .5, self.n)
        out /= np.max(np.abs(out))
        out = np.tanh(out * 1.35) / np.tanh(1.35)
        return out * peak


# ---------- Çalgılar ----------

_pluck = {}


def pluck(f, d, bright=.5, decay=.996, seed=0, body=(180, 420)):
    """Karplus-Strong tel; bright mızrabın sertliği."""
    key = (round(f, 2), round(d, 2), bright, decay, seed)
    if key in _pluck:
        return _pluck[key]
    n = int(d * SR)
    period = SR / f - .5
    k = int(period)
    frac = period - k
    r = np.random.default_rng(int(f * 10) + seed)
    burst = np.zeros(n)
    x = r.uniform(-1, 1, k + 1)
    x = lfilter([1 - (1 - bright) * .9], [1, -(1 - bright) * .9], x)
    comb = max(1, int(k * .17))
    x = x - np.roll(x, comb) * .8
    burst[:min(n, len(x))] = (x - x.mean())[:min(n, len(x))]
    g = decay ** (110 / max(110, f) * .6 + .4)
    a = np.zeros(k + 3)
    a[0] = 1
    a[k] = -g * (1 - frac) * .5
    a[k + 1] = -g * .5
    a[k + 2] = -g * frac * .5
    y = lfilter([1], a, burst)
    y += .35 * band(y, *body)
    y *= np.minimum(1, (n - np.arange(n)) / (.03 * SR))
    y /= np.max(np.abs(y)) + 1e-9
    _pluck[key] = y
    return y


def course(f, d, bright=.5, decay=.996, spread=4):
    """Çift tel: biri birkaç sent dik, birkaç milisaniye geç."""
    a = pluck(f, d, bright, decay, 0)
    b = pluck(f * 2 ** (spread / 1200), d, bright, decay, 7)
    s = int(.004 * SR)
    out = a.copy()
    out[s:] += .8 * b[:-s]
    return out / 1.7


def env(n, a, r, d=0, s=1.0):
    e = np.ones(n) * s
    k = max(1, min(n, int(a * SR)))
    e[:k] = np.linspace(0, 1, k) ** 1.2
    if d:
        m = np.arange(n - k)
        e[k:] = s + (1 - s) * np.exp(-m / (d * SR))
    k = max(1, min(n, int(r * SR)))
    e[-k:] *= np.linspace(1, 0, k) ** 1.4
    return e


def wind(f, d, harm, breath=0, vib=5.2, depth=9, attack=.05, slide=None, seed=0):
    """Üflemeli ve yaylılar: harmonik toplamı, geç başlayan titreme, istenirse kaydırarak giriş."""
    t = t_(d)
    n = len(t)
    cents = depth * np.sin(2 * np.pi * vib * t) * np.clip((t - .18) / .35, 0, 1)
    if slide:
        cents = cents + slide * np.exp(-t / .045)
    ph = 2 * np.pi * np.cumsum(f * 2 ** (cents / 1200)) / SR
    e = env(n, attack, min(.12, d * .35))
    y = np.zeros(n)
    for i, h in enumerate(harm, 1):
        if h and f * i < SR * .45:
            y += h * np.sin(ph * i + i) * e ** (1 + .15 * i)
    if breath:
        r = np.random.default_rng(seed + int(f))
        y += breath * band(r.standard_normal(n), f * .9, min(f * 3.2, SR * .45)) * e
    return y / sum(abs(h) for h in harm)


NEY = [1, .62, .30, .22, .08, .05]
KLARNET = [1, .08, .62, .06, .38, .05, .20, .03, .10]
KEMAN = [1, .72, .55, .42, .30, .24, .17, .12, .09, .06]
AKORDEON = [1, .5, .62, .3, .4, .22, .2, .15, .12]


def accordion(f, d, vol=1):
    return vol * (wind(f, d, AKORDEON, vib=4.6, depth=3, attack=.06) + wind(f * 2 ** (9 / 1200), d, AKORDEON, vib=4.2, depth=3, attack=.06)) / 2


def keys(f, d, hard=.5):
    """Piyano: hafif uyumsuz harmonikler, tizler çabuk söner."""
    t = t_(d)
    y = np.zeros(len(t))
    for i in range(1, 10):
        fi = f * i * (1 + .00035 * i * i) ** .5
        if fi > SR * .45:
            break
        y += np.sin(2 * np.pi * fi * t + i * .7) * (1 / i ** (1.9 - hard)) * np.exp(-t * (1.1 + .55 * i) * (f / 260) ** .35)
    y[:int(.004 * SR)] *= np.linspace(0, 1, int(.004 * SR))
    return y * np.minimum(1, (len(t) - np.arange(len(t))) / (.05 * SR)) / 2.2


def rhodes(f, d, bell=.35):
    t = t_(d)
    mod = bell * np.exp(-t * 7) * np.sin(2 * np.pi * f * 14 * t) + .8 * np.exp(-t * 2.2) * np.sin(2 * np.pi * f * t)
    y = np.sin(2 * np.pi * f * t + mod) * np.exp(-t * 1.35) * (1 + .12 * np.sin(2 * np.pi * 4.6 * t))
    return y * env(len(t), .004, .06)


def vibes(f, d):
    t = t_(d)
    y = np.sin(2 * np.pi * f * t) * np.exp(-t * 1.3) + .22 * np.sin(2 * np.pi * f * 4 * t) * np.exp(-t * 6) + .06 * np.sin(2 * np.pi * f * 10 * t) * np.exp(-t * 18)
    return y * (1 + .28 * np.sin(2 * np.pi * 5.4 * t)) * env(len(t), .003, .08) / 1.3


def pad(f, d, cut=1400):
    t = t_(d)
    y = np.zeros(len(t))
    for c in (-8, -3, 4, 9):
        ff = f * 2 ** (c / 1200)
        y += 2 * ((ff * t + c * .13) % 1) - 1
    return band(y / 4, hi=cut) * env(len(t), min(.9, d * .4), min(.9, d * .35))


def dum(d=.5, f=68):
    t = t_(d)
    return np.sin(2 * np.pi * (f * t + 7 * (1 - np.exp(-t * 34)) * .32)) * np.exp(-t * 9) + .12 * np.exp(-t * 90) * np.sin(2 * np.pi * 900 * t)


def tek(r, tone=880, d=.16):
    t = t_(d)
    return (.55 * band(r.standard_normal(len(t)), 1700, 6200) * np.exp(-t * 60) + .6 * np.sin(2 * np.pi * tone * t) * np.exp(-t * 42) + .3 * np.sin(2 * np.pi * tone * 1.63 * t) * np.exp(-t * 55))


def zil(r, d=.3, lo=5200):
    t = t_(d)
    return band(r.standard_normal(len(t)), lo, 13000) * np.exp(-t * 16) * np.minimum(1, t * 900)


def brush(r, d):
    t = t_(d)
    return band(r.standard_normal(len(t)), 1800, 9000) * np.sin(np.pi * np.clip(t / d, 0, 1)) ** 1.6


def ride(r, d=.9):
    t = t_(d)
    y = band(r.standard_normal(len(t)), 4200, 12000) * np.exp(-t * 7) * .5
    for f in (3170, 4210, 5330, 6840):
        y += .16 * np.sin(2 * np.pi * f * t + f) * np.exp(-t * 9)
    return y


def bass(f, d):
    y = pluck(f, d, .16, .9965, 3, (70, 240))
    t = t_(d)
    return (y + .55 * np.sin(2 * np.pi * f * t[:len(y)]) * np.exp(-t[:len(y)] * 3.2)) / 1.4


def line(text):
    """'A4:1 -:.5 C5:1.5' -> [(nota, uzunluk)]"""
    return [(a.split(":")[0], float(a.split(":")[1])) for a in text.split()]


# ---------- Parçalar ----------

def plak():
    """Eski plak: hüzünlü tango; keman, akordeon, piyano. Plak cızırtısıyla."""
    q = 60 / 112
    bars = 32
    t = Tape(bars * 4 * q, 11)
    chords = "Dm Dm Gm Gm A7 A7 Dm Dm Dm D7 Gm Gm Dm A7 Dm Dm F F C C Gm Dm A7 A7 Bb Bb F F Gm A7 Dm Dm".split()
    notes = {"Dm": ("D2", "A2", ["F3", "A3", "D4"]), "Gm": ("G2", "D2", ["G3", "A#3", "D4"]), "A7": ("A2", "E2", ["G3", "C#4", "E4"]), "D7": ("D2", "A2", ["F#3", "A3", "C4"]),
             "F": ("F2", "C2", ["F3", "A3", "C4"]), "C": ("C2", "G2", ["G3", "C4", "E4"]), "Bb": ("A#2", "F2", ["F3", "A#3", "D4"])}
    for b, c in enumerate(chords):
        root, fifth, up = notes[c]
        at = b * 4 * q
        for k, (beat, n) in enumerate([(0, root), (1.5, root), (2, fifth), (3, root)]):
            t.put(bass(hz(n), q * 1.1), at + beat * q, .50 if k != 1 else .26, .08)
        for beat in (0, 1.5, 2, 3) if b % 4 != 3 else (0, 1, 2, 3):
            for n in up:
                t.put(keys(hz(n), q * .7, .6), at + beat * q + t.r.uniform(0, .008), .105, .3)
        if b >= 16:
            for n in up:
                t.put(accordion(hz(n), q * 3.8), at, .085, .35)
    tune = line("A4:1.5 A4:.5 A4:1 G4:1  F4:1 E4:1 D4:2  A#4:1.5 A#4:.5 A#4:1 A4:1  G4:3 -:1  "
                "C#5:1.5 C#5:.5 C#5:1 A#4:1  A4:1 G4:1 E4:2  F4:1 E4:.5 F4:.5 A4:1 G4:.5 F4:.5  D4:3 -:1  "
                "A4:1 D5:1 D5:1 E5:1  F5:1.5 E5:.5 D5:1 C5:1  A#4:1.5 A4:.5 A#4:1 D5:1  G4:3 A4:1  "
                "A4:1 F4:1 D5:1.5 A4:.5  G4:1 E4:1 C#5:1.5 A4:.5  D5:2 A4:1 F4:1  D4:3 -:1")
    at = 0
    for n, d in tune:
        if n != "-":
            t.put(wind(hz(n), d * q * .96, KEMAN, vib=5.8, depth=14, attack=.07, slide=-45 if d >= 1 else None), at * q, .34, .5)
        at += d
    second = line("C5:2 A4:1 C5:1  F5:3 E5:1  E5:2 C5:1 E5:1  G5:3 F5:1  D5:2 A#4:1 D5:1  F5:2 E5:1 D5:1  C#5:2 E5:2  A4:3 A4:1  "
                  "D5:1.5 C5:.5 A#4:2  F5:1.5 D5:.5 A#4:2  C5:1.5 A#4:.5 A4:2  F5:3 E5:1  D5:1 A#4:1 G4:2  C#5:1 E5:1 G5:2  F5:1.5 E5:.5 D5:1 A4:1  D5:3 -:1")
    at = 64
    for n, d in second:
        if n != "-":
            t.put(accordion(hz(n), d * q * .96), at * q, .30, .45)
            if d >= 2:
                t.put(wind(hz(n) / 2, d * q * .9, KEMAN, vib=5.4, depth=10, attack=.2), at * q, .13, .5)
        at += d
    out = t.finish(1.3, 1)
    # Plak: dar bant, cızırtı ve çıtırtı.
    out = band(band(np.tile(out, 2), 260), hi=4300)[t.n:]  # iki kez sarılır: süzgecin girişi dikişte duyulmaz
    r = t.r
    hiss = band(r.standard_normal(t.n), 900, 5200) * .006
    pops = np.zeros(t.n)
    for i in r.integers(0, t.n - 400, int(t.n / SR * 7)):
        pops[i:i + 60] += r.uniform(.01, .07) * r.choice([-1, 1]) * np.exp(-np.arange(60) / 9)
    out = out / np.max(np.abs(out)) + hiss + band(pops, 700, 6000)
    return out / np.max(np.abs(out)) * .84


def bogaz():
    """Boğaz havası: nihavent, düyek; ud ve kanun eşliğinde ney."""
    q = 60 / 88
    bars = 24
    t = Tape(bars * 4 * q, 23)
    r = t.r
    chords = "Gm Gm Cm Gm Eb F Gm Gm Gm Cm F Bb Eb Cm D Gm Bb F Cm Gm Eb Cm D Gm".split()
    notes = {"Gm": ["G2", "D3", "G3", "A#3", "D4"], "Cm": ["C3", "G3", "C4", "D#4", "G4"], "Eb": ["D#2", "A#2", "G3", "A#3", "D#4"], "F": ["F2", "C3", "F3", "A3", "C4"],
             "Bb": ["A#2", "F3", "A#3", "D4", "F4"], "D": ["D2", "A2", "F#3", "A3", "D4"]}
    for b, c in enumerate(chords):
        at = b * 4 * q
        n = notes[c]
        for k, (beat, i) in enumerate([(0, 0), (.5, 2), (1, 1), (1.5, 3), (2, 0), (2.5, 4), (3, 2), (3.5, 3)]):
            t.put(course(hz(n[i]) / (1 if i else 1), q * 1.8, .30, .9955, 5), at + beat * q + r.uniform(0, .012), .30 if k in (0, 4) else .19, .25)
        # Kanun: üst seslerde titrek gezinti.
        if b % 2 == 1:
            for k in range(8):
                f = hz(n[2 + k % 3]) * 2
                t.put(course(f, .9, .75, .992, 3), at + (2 + k * .25) * q, .085 + .02 * (k % 2), .45)
        # Düyek: düm tek tek düm tek.
        for beat, w in [(0, "d"), (.5, "t"), (1.5, "t"), (2, "d"), (3, "t"), (3.5, "k")]:
            if w == "d":
                t.put(dum(.5, 74), at + beat * q, .34, .12)
            else:
                t.put(tek(r, 760 if w == "t" else 980), at + beat * q, .10 if w == "t" else .06, .2)
    tune = line("-:1 D5:1 G5:1.5 F5:.5  D#5:.5 D5:.5 C5:.5 D5:2.5  C5:1 D#5:1 G5:1 F5:.5 D#5:.5  D5:3 -:1  "
                "D#5:1 G5:1 A#5:1.5 A5:.5  A5:.5 G5:.5 F5:1 C5:1 D#5:1  D5:1.5 C5:.5 A#4:1 A4:1  G4:3 -:1  "
                "D5:1 D5:.5 C5:.5 A#4:1 D5:1  C5:1.5 D#5:.5 G5:2  F5:1 D#5:.5 D5:.5 C5:1 A4:1  A#4:3 -:1  "
                "G5:1 F5:.5 D#5:.5 D5:1 D#5:1  C5:1 D5:.5 D#5:.5 G5:1 D#5:1  D5:1.5 C5:.5 A4:1 F#4:1  G4:3 -:1  "
                "F5:1.5 D5:.5 A#4:1 D5:1  C5:1 F5:1 A5:1.5 G5:.5  G5:1 D#5:1 C5:1 D#5:1  D5:3 -:1  "
                "A#5:1 A5:.5 G5:.5 D#5:1 G5:1  G5:.5 F5:.5 D#5:.5 D5:.5 C5:1 D#5:1  D5:1 F#5:1 A5:1 C5:1  G5:3 -:1")
    at = 0
    for n, d in tune:
        if n != "-":
            t.put(wind(hz(n), d * q * .98, NEY, breath=.30, vib=4.7, depth=16, attack=.09, slide=-60 if d >= 1 else -25), at * q, .40, .75)
        at += d
    return t.finish(2.2)


def caz():
    """Yavaş caz: elektrikli piyano, yürüyen bas, fırça, vibrafon."""
    q = 60 / 76
    bars = 24
    t = Tape(bars * 4 * q, 31)
    r = t.r
    sw = .64  # sallanan sekizlik
    prog = "Dm9 G13 Cmaj Am7 Dm9 G13 Em7 A7 Fmaj Fm6 Cmaj A7 Dm9 G13 Cmaj Cmaj Am7 D9 Gm7 C9 Fmaj Bb9 Em7 A7".split()
    voic = {"Dm9": ["F3", "A3", "C4", "E4"], "G13": ["F3", "A3", "B3", "E4"], "Cmaj": ["E3", "G3", "B3", "D4"], "Am7": ["G3", "B3", "C4", "E4"], "Em7": ["G3", "B3", "D4", "F#4"],
            "A7": ["G3", "A#3", "C#4", "F4"], "Fmaj": ["A3", "C4", "E4", "G4"], "Fm6": ["G#3", "C4", "D4", "F4"], "D9": ["F#3", "A3", "C4", "E4"], "Gm7": ["F3", "A3", "A#3", "D4"],
            "C9": ["E3", "A3", "A#3", "D4"], "Bb9": ["G#3", "C4", "D4", "G4"]}
    walk = {"Dm9": ["D2", "F2", "A2", "G#2"], "G13": ["G2", "F2", "D2", "C#2"], "Cmaj": ["C2", "E2", "G2", "G#2"], "Am7": ["A2", "G2", "E2", "D#2"], "Em7": ["E2", "G2", "B2", "A#2"],
            "A7": ["A2", "G2", "E2", "D#2"], "Fmaj": ["F2", "A2", "C3", "E2"], "Fm6": ["F2", "G#2", "C3", "C#2"], "D9": ["D2", "F#2", "A2", "G#2"], "Gm7": ["G2", "A#2", "D3", "C#2"],
            "C9": ["C2", "E2", "G2", "F#2"], "Bb9": ["A#2", "D2", "F2", "F2"]}
    for b, c in enumerate(prog):
        at = b * 4 * q
        for k, n in enumerate(walk[c]):
            t.put(bass(hz(n), q * 1.05), at + k * q + r.uniform(0, .01), .62, .06)
        for beat, v, d in [(0, 1, 1.7), (1 + sw, .7, 1.3)] if b % 2 == 0 else [(sw, .85, 1.5), (3 - 1 + sw, .75, 1.6)]:
            for n in voic[c]:
                t.put(rhodes(hz(n), d * q), at + beat * q + r.uniform(0, .01), .125 * v, .35)
        for k in range(4):
            t.put(brush(r, q * .92), at + k * q, .050 if k % 2 == 0 else .030, .2)
            t.put(ride(r), at + k * q, .040, .25)
            if k % 2 == 1:
                t.put(ride(r, .6), at + (k + sw) * q, .026, .25)
                t.put(zil(r, .09, 6500), at + k * q, .06, .1)
        t.put(dum(.35, 52), at, .16, .05)
    tune = line("-:1 E5:.64 F5:.36 A5:2  G5:1 E5:.64 D5:.36 B4:2  -:1 G5:1 E5:.64 D5:.36 B4:1  C5:3 -:1  "
                "-:1 F5:.64 E5:.36 C5:.64 A4:.36 E5:1  D5:2.64 B4:1.36  -:1 G5:.64 F#5:.36 D5:1 B4:1  C#5:3 -:1  "
                "C5:1 E5:1 G5:1.64 A5:.36  G#5:2 F5:.64 D5:1.36  E5:2.64 D5:.36 B4:1  A#4:2 G5:1 F5:1  "
                "E5:.64 F5:.36 A5:1 C6:2  B5:.64 A5:.36 E5:1 D5:2  B4:.64 D5:.36 E5:3  -:4  "
                "-:1 C5:.64 E5:.36 G5:2  F#5:1 E5:.64 C5:.36 A4:2  -:1 A#4:.64 D5:.36 F5:1 A5:1  G5:2.64 E5:1.36  "
                "-:.64 C5:.36 E5:1 G5:1 A5:1  G#5:2 G5:.64 F5:1.36  D5:1 F#5:1 G5:1 B5:1  A5:2 G5:.64 E5:1.36")
    at = 0
    for n, d in tune:
        if n != "-":
            t.put(vibes(hz(n), max(d, 1.2) * q * 1.3), at * q + r.uniform(0, .014), .27, .6)
        at += d
    return t.finish(1.5)


def kina():
    """Kına gecesi: dokuz sekizlik oyun havası; klarnet, bağlama, darbuka, zil."""
    e = 60 / 248          # sekizlik
    bars = 40
    t = Tape(bars * 9 * e, 47)
    r = t.r
    chords = ("Am Am Dm Am E E Am Am " * 2 + "C G C E Dm Am E Am " + "Am Am Dm Am E E Am Am " + "F G Am Am Dm E Am Am").split()
    notes = {"Am": ("A2", "E3", "A3", "C4"), "Dm": ("D3", "A3", "D4", "F4"), "E": ("E2", "B2", "E3", "G#3"), "C": ("C3", "G3", "C4", "E4"), "G": ("G2", "D3", "G3", "B3"), "F": ("F2", "C3", "F3", "A3")}
    for b, c in enumerate(chords):
        at = b * 9 * e
        n = notes[c]
        # Bağlama tezenesi: 2+2+2+3.
        for k, i in [(0, 0), (1, 2), (2, 1), (3, 2), (4, 0), (5, 2), (6, 1), (7, 2), (8, 3)]:
            t.put(course(hz(n[i]), .55, .62, .990, 7), at + k * e + r.uniform(0, .006), .24 if k in (0, 2, 4, 6) else .14, .2)
        t.put(bass(hz(n[0]), e * 2.4), at, .42, .05)
        t.put(bass(hz(n[1]) / (1 if n[1][-1] == "2" else 2), e * 2.6), at + 6 * e, .34, .05)
        for k, w in enumerate("d.t.d.tkt"):
            if w == "d":
                t.put(dum(.34, 82), at + k * e, .46, .1)
            elif w != ".":
                t.put(tek(r, 900 if w == "t" else 1150), at + k * e, .21 if w == "t" else .12, .15)
        for k in (0, 2, 4, 6, 7, 8):
            t.put(zil(r, .16), at + k * e, .055 if k in (0, 6) else .034, .15)
    A = ("A4:2 C5:1 B4:1 A4:2 E5:3  E5:1 D5:1 C5:1 B4:1 C5:2 A4:3  D5:2 F5:1 E5:1 D5:2 C5:3  C5:1 B4:1 A4:2 E5:2 E5:3  "
         "E5:1 F5:1 E5:1 D5:1 B4:2 G#4:3  B4:1 C5:1 D5:1 C5:1 B4:2 E5:3  C5:1 B4:1 A4:1 B4:1 C5:1 B4:1 A4:3  A4:6 -:3  ")
    B = ("G5:2 E5:1 F5:1 G5:2 E5:3  D5:1 E5:1 F5:1 E5:1 D5:2 B4:3  E5:2 G5:1 F5:1 E5:2 C5:3  B4:1 C5:1 D5:1 C5:1 B4:2 G#4:3  "
         "D5:2 F5:1 E5:1 D5:2 A4:3  C5:1 D5:1 E5:1 D5:1 C5:2 A4:3  B4:1 C5:1 D5:1 F5:1 E5:2 G#4:3  A4:6 -:3  ")
    C = ("A5:2 G5:1 F5:1 A5:2 F5:3  G5:1 F5:1 E5:1 D5:1 G5:2 B4:3  C5:1 D5:1 E5:2 A5:2 E5:3  E5:1 D5:1 C5:1 B4:1 A4:2 E5:3  "
         "F5:2 E5:1 D5:1 F5:2 A4:3  G#4:1 B4:1 D5:1 F5:1 E5:2 E5:3  C5:1 B4:1 A4:1 B4:1 C5:1 B4:1 A4:3  A4:6 -:3  ")
    at = 0
    for part, lead in ((A, "s"), (A, "k"), (B, "k"), (A, "k"), (C, "k")):
        for n, d in line(part):
            if n != "-":
                f = hz(n, -14 if n[0] == "B" and n[1] != "#" else 0)
                if lead == "k":
                    t.put(wind(f, d * e * .95, KLARNET, breath=.05, vib=6, depth=18, attack=.025, slide=-70 if d >= 2 else -20), at * e, .36, .4)
                # Bağlama ezgiyi birlikte ya da tek başına çalar.
                t.put(course(f, max(.35, d * e * 1.4), .7, .992, 6), at * e, .34 if lead == "s" else .15, .3)
                if lead == "s":
                    t.put(course(f / 2, max(.35, d * e * 1.4), .55, .992, 6), at * e, .16, .3)
            at += d
    return t.finish(1.0)


def gece():
    """Gece yolu: yavaş elektronik; yumuşak davul, sönük arpej, geniş yaylılar."""
    q = 60 / 84
    bars = 24
    t = Tape(bars * 4 * q, 59)
    r = t.r
    prog = ("Am Am F F C C G G " * 3).split()
    prog[20:24] = ["Dm", "Dm", "E", "E"]
    notes = {"Am": ["A2", "E3", "A3", "C4", "E4", "G4"], "F": ["F2", "C3", "A3", "C4", "E4", "G4"], "C": ["C2", "G2", "G3", "C4", "E4", "B4"], "G": ["G2", "D3", "G3", "B3", "D4", "A4"],
             "Dm": ["D2", "A2", "A3", "D4", "F4", "E4"], "E": ["E2", "B2", "G#3", "B3", "E4", "D4"]}
    side = np.ones(t.n)
    for b, c in enumerate(prog):
        at = b * 4 * q
        n = notes[c]
        if b % 2 == 0:
            for x in n[1:5]:
                t.put(pad(hz(x), 8 * q + .5, 1100), at, .10, .5)
        for k in range(16):
            i = [2, 3, 4, 5, 4, 3, 2, 4][k % 8]
            t.put(rhodes(hz(n[i]) * (2 if k % 8 == 7 else 1), q * .9, .55), at + k * q / 4, .10 + .04 * (k % 4 == 0), .55)
        for beat, d in [(0, 1.4), (1.75, .6), (2.5, 1.2)]:
            tt = t_(d * q)
            f = hz(n[0])
            y = np.sin(2 * np.pi * f * tt) + .3 * np.sin(2 * np.pi * 2 * f * tt) * np.exp(-tt * 5)
            t.put(y * env(len(tt), .01, .08, .5, .6), at + beat * q, .30, .02)
        if b >= 2:
            for beat in (0, 2.5):
                t.put(dum(.42, 50), at + beat * q, .62, .03)
            for beat in (1, 3):
                tt = t_(.22)
                t.put(band(r.standard_normal(len(tt)), 900, 6500) * np.exp(-tt * 24), at + beat * q, .20, .35)
            for k in range(8):
                t.put(zil(r, .07, 7000), at + k * q / 2, .05 if k % 2 else .028, .05)
    tune = line("-:4 -:4 -:2 E5:1 G5:1  A5:3 G5:1  E5:4  -:1 D5:1 E5:1 G5:1  D5:4  -:4  "
                "E5:2 A5:1 B5:1  C6:3 B5:1  A5:2 G5:1 E5:1  G5:4  E5:1 G5:1 C6:2  B5:2 G5:2  D5:4  -:2 B4:1 D5:1  "
                "C5:2 E5:2  A5:3 G5:1  F5:2 E5:1 C5:1  E5:4  F5:1 E5:1 D5:2  A4:2 D5:2  B4:2 E5:1 F5:1  E5:4")
    at = 0
    for n, d in tune:
        if n != "-":
            y = wind(hz(n), d * q * .98, [1, .35, .14, .05], vib=5, depth=10, attack=.08, slide=-35)
            t.put(y, at * q, .23, .9)
            t.put(y, at * q + q * .75, .07, .9)
        at += d
    return t.finish(2.4, warm=7500)


SONGS = {"plak": plak, "bogaz": bogaz, "caz": caz, "kina": kina, "gece": gece}


def make(name, out):
    y = SONGS[name]()
    # libsndfile uzun bir diziyi tek seferde ogg'ye yazarken çöker; parça parça yazılır.
    with sf.SoundFile(Path(out) / f"{name}.ogg", "w", SR, 1, format="OGG", subtype="VORBIS") as f:
        for i in range(0, len(y), 8192):
            f.write(y[i:i + 8192].astype(np.float32))
    third = len(y) // 3
    level = [20 * np.log10(np.sqrt(np.mean(y[i * third:(i + 1) * third] ** 2))) for i in range(3)]
    spec = np.abs(np.fft.rfft(y)) ** 2
    f = np.fft.rfftfreq(len(y), 1 / SR)
    share = [spec[(f >= a) & (f < b)].sum() / spec.sum() for a, b in ((0, 150), (150, 600), (600, 2500), (2500, 16000))]
    return f"{name}: {len(y) / SR:.1f} sn, seviye {' '.join(f'{v:.1f}' for v in level)} dB, tepe {np.abs(y).max():.2f}, pay {' '.join(f'{v:.2f}' for v in share)}, dikiş {abs(y[0] - y[-1]):.3f}"


if __name__ == "__main__":
    out = sys.argv[1]
    Path(out).mkdir(parents=True, exist_ok=True)
    names = sys.argv[2:] or list(SONGS)
    with ProcessPoolExecutor(5) as pool:
        for text in pool.map(make, names, [out] * len(names)):
            print(text)
