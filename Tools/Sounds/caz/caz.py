"""Salonun müzik dolabındaki altı caz parçası. Ezgiler bu oyun için yazıldı; her çalgı numpy ile sıfırdan üretilir.
Kullanım: python Tools/Sounds/caz/caz.py <çıktı klasörü> [parça adları]"""
import sys, os, numpy as np, soundfile as sf
from scipy.signal import butter, sosfilt, fftconvolve
from concurrent.futures import ProcessPoolExecutor
R = 44100; P2 = 2 * np.pi
hz = lambda m: 440 * 2 ** ((m - 69) / 12)
def fil(x, f, kind='low', o=2): return sosfilt(butter(o, np.minimum(f, R * .45), kind, fs=R, output='sos'), x)
def T(d): return np.arange(int(d * R)) / R

# ---------- Çalgılar (tek ses, tek kanal) ----------
def piano(m, d, v, g):
    f = hz(m); n = int((d + .45) * R); t = np.arange(n) / R; o = np.zeros(n); B = 3.5e-4 * 2 ** ((m - 60) / 12) * .5
    for k in range(1, 15):
        fk = f * k * np.sqrt(1 + B * k * k)
        if fk > 9500: break
        a = np.exp(-(k - 1) * (.52 - .22 * v)) * (1 if k % 7 else .35) / (1 + .02 * k)
        dec = (1.1 + .42 * k) * (.55 + .45 * 2 ** ((m - 60) / 14)); ph = g.uniform(0, P2)
        o += a * (np.exp(-t * dec) * .7 + np.exp(-t * dec * .28) * .3) * (np.sin(P2 * fk * t + ph) + .5 * np.sin(P2 * fk * 1.0009 * t + ph * 1.7))
    kn = int(.035 * R); o[:kn] += fil(g.randn(kn), 2300) * np.exp(-np.arange(kn) / R * 130) * .28 * v
    rel = np.ones(n); r0 = int(d * R); rel[r0:] = np.exp(-(np.arange(n - r0)) / R * 11)
    return o * np.minimum(1, t / .0016) * rel * v * .30
def bass(m, d, v, g):
    f = hz(m); n = int((d + .10) * R); t = np.arange(n) / R; slide = 1 - .028 * np.exp(-t * 34) * (g.rand() < .45); ph = P2 * np.cumsum(f * slide) / R; o = np.zeros(n)
    for k, a in enumerate((1, .62, .40, .22, .13, .08, .05), 1): o += a * np.sin(k * ph + .3 * k) * np.exp(-t * (1.5 + .95 * k))
    kn = int(.03 * R); o[:kn] += fil(g.randn(kn), (300, 1500), 'band') * np.exp(-np.arange(kn) / R * 120) * .55
    o = np.tanh(o * 1.15); r0 = int(d * R); e = np.ones(n); e[r0:] = np.exp(-np.arange(n - r0) / R * 45)
    return o * np.minimum(1, t / .004) * e * v * .62
def vibes(m, d, v, g):
    f = hz(m); n = int((d + 1.0) * R); t = np.arange(n) / R; trem = 1 - .24 * (1 + np.sin(P2 * 5.2 * t + g.uniform(0, 1))) / 2
    o = np.sin(P2 * f * t) * np.exp(-t * 1.9) + .30 * np.sin(P2 * f * 3.99 * t) * np.exp(-t * 6.5) + .10 * np.sin(P2 * f * 9.9 * t) * np.exp(-t * 26); r0 = int((d + .25) * R); e = np.ones(n); e[r0:] = np.exp(-np.arange(n - r0) / R * 7)
    return o * trem * np.minimum(1, t / .002) * e * v * .42
def horn(m, d, v, g, kind):
    """sax: geniş, nefesli; tp: sordinli trompet, dar ve genizden."""
    f = hz(m); n = int((d + .06) * R); t = np.arange(n) / R; dd = n / R; scoop = 2 ** (-(.9 if kind == 'sax' else .35) * np.exp(-t * 24) * (.4 + .6 * g.rand()) / 12)
    vib = 1 + (.0075 if kind == 'sax' else .0045) * np.sin(P2 * (5.1 + .5 * g.rand()) * t) * np.clip((t - .22) * 3.2, 0, 1); ph = np.cumsum(f * scoop * vib) / R
    at = .035 if kind == 'sax' else .020; swell = np.minimum(1, t / at) * (.74 + .26 * np.sin(np.pi * np.minimum(1, t / dd) ** .7)) * np.minimum(1, (dd - t) / .055).clip(0, 1); o = np.zeros(n); br = .55 + .45 * v
    for k in range(1, 22):
        fk = f * k
        if fk > 9000: break
        if kind == 'sax': a = (1 / k ** 1.12) * (1 + 1.5 * np.exp(-((fk - 620) / 260) ** 2) + 1.1 * np.exp(-((fk - 1250) / 380) ** 2) + .5 * np.exp(-((fk - 2600) / 600) ** 2)); hi = np.exp(-max(0, fk - 1500) / (1500 * br))
        else: a = (1 / k ** .62) * (.10 + 1.8 * np.exp(-((fk - 1650) / 520) ** 2) + .55 * np.exp(-((fk - 3000) / 700) ** 2) + .38 * np.exp(-((fk - 700) / 350) ** 2)); hi = np.exp(-max(0, fk - 3200) / 1800)
        o += a * hi * np.sin(P2 * k * ph + .5 * k) * (swell ** (1 + .12 * k))
    noise = fil(g.randn(n), (900, 5200) if kind == 'sax' else (2200, 7000), 'band'); o += noise * swell * (.085 if kind == 'sax' else .04); o += noise * np.exp(-t * 60) * .12
    return o * v * (.20 if kind == 'sax' else .19)
def guitar(m, d, v, g):
    f = hz(m); n = int((d + .15) * R); N = R / f; k = int(N); buf = fil(g.uniform(-1, 1, k + 1), 1700); buf -= buf.mean(); buf /= np.abs(buf).max() + 1e-9
    reps = int(n / N) + 2; rows = np.empty((reps, k + 1)); cur = buf.copy(); damp = .9945 - .0015 * max(0, (m - 60) / 12)
    for i in range(reps): rows[i] = cur; cur = damp * (.5 * cur + .25 * np.roll(cur, 1) + .25 * np.roll(cur, -1))
    x = np.arange(n); row = (x / N).astype(int); frac = x / N - row; p = frac * (k + 1); i0 = p.astype(int) % (k + 1); w = p - p.astype(int); o = rows[row, i0] * (1 - w) + rows[row, (i0 + 1) % (k + 1)] * w
    e = np.ones(n); r0 = int(d * R); e[r0:] = np.exp(-np.arange(n - r0) / R * 26); return fil(o, 2600) * np.minimum(1, x / R / .002) * e * v * .60
def ride(v, g, d=1.5, bell=False):
    t = T(d); o = np.zeros(len(t)); fs = np.array([3127, 3761, 4333, 5077, 5839, 6581, 7723, 8861]) * (1 + g.uniform(-.004, .004, 8))
    for i, f in enumerate(fs): o += np.sin(P2 * f * t + g.uniform(0, P2) + 1.6 * np.sin(P2 * f * .37 * t)) * np.exp(-t * (3.6 + i * .5)) / 8
    if bell: o += .8 * np.sin(P2 * 1180 * t) * np.exp(-t * 7) * .3
    nz = fil(g.randn(len(t)), 6200, 'high'); o = o * .9 + nz * (np.exp(-t * 26) * .40 + np.exp(-t * 4.2) * .085); return o * np.minimum(1, t / .001) * v * .20
def foot(v, g): t = T(.09); return fil(g.randn(len(t)), 6500, 'high') * np.exp(-t * 62) * v * .22
def kick(v): t = T(.26); return np.sin(P2 * (46 * t + 1.35 * (1 - np.exp(-t * 34)))) * np.exp(-t * 15) * v * .50
def stick(v, g): t = T(.11); return (np.sin(P2 * 1720 * t) * np.exp(-t * 78) * .5 + np.sin(P2 * 830 * t) * np.exp(-t * 60) * .4 + fil(g.randn(len(t)), (1200, 5200), 'band') * np.exp(-t * 95) * .5) * v * .30
def brush(d, v, g): t = T(d); return fil(g.randn(len(t)), (1500, 7800), 'band') * (np.sin(np.pi * t / d) ** 1.4) * v * .085
def tap(v, g): t = T(.16); return fil(g.randn(len(t)), (900, 6800), 'band') * np.exp(-t * 33) * v * .24
def shaker(v, g): t = T(.075); return fil(g.randn(len(t)), 5200, 'high') * np.sin(np.pi * t / .075) ** 2 * v * .13

# ---------- Orkestra ----------
class Band:
    def __init__(s, bpm, beats, seed, swing=.66): s.q = 60 / bpm; s.n = int((beats * s.q + 3.2) * R); s.L = np.zeros(s.n); s.Rr = np.zeros(s.n); s.wet = np.zeros(s.n); s.g = np.random.RandomState(seed); s.sw = swing
    def at(s, b):
        k = int(np.floor(b + 1e-6)); f = b - k                                      # vuruş içi: sekizlikler üçlemeye yaslanır
        return (k + (f * 2 * s.sw if f < .5 else s.sw + (f - .5) * 2 * (1 - s.sw))) * s.q
    def put(s, b, x, pan=0, wet=.2, human=.006):
        i = max(0, int((s.at(b) + s.g.normal(0, human)) * R)); x = x[:max(0, s.n - i)]; a = (pan + 1) * np.pi / 4; s.L[i:i + len(x)] += x * np.cos(a) * 1.2; s.Rr[i:i + len(x)] += x * np.sin(a) * 1.2; s.wet[i:i + len(x)] += x * wet
    def dur(s, b, l): return max(.05, s.at(b + l) - s.at(b))
    def done(s, path):
        n = int(1.5 * R); g = np.random.RandomState(9); out = []
        for ch in (s.L, s.Rr):
            ir = g.randn(n) * np.exp(-np.arange(n) / R * 4.6); ir = fil(fil(ir, 4300), 240, 'high'); ir[:int(.012 * R)] = 0; ir /= np.sqrt((ir ** 2).sum()); out.append(ch + fftconvolve(s.wet, ir)[:s.n] * .85)
        x = np.stack(out, 1); x = np.stack([fil(x[:, i], 38, 'high') for i in (0, 1)], 1); x = x / np.sqrt((x ** 2).mean()) * .115; x = np.tanh(x * 1.25) / 1.25; f = int(2.4 * R); x[-f:] *= np.linspace(1, 0, f)[:, None] ** 1.5; x *= .86 / max(.86, np.abs(x).max())
        with sf.SoundFile(path, 'w', R, 2, format='OGG', subtype='VORBIS', compression_level=.55) as o:
            for i in range(0, len(x), R): o.write(x[i:i + R].astype(np.float32))
        print(os.path.basename(path), f'{len(x) / R:.0f} sn', f'tepe {np.abs(x).max():.2f}', f'{os.path.getsize(path) // 1024} KB', flush=True)

Q = dict(maj7=(0, 4, 7, 11), m7=(0, 3, 7, 10), dom=(0, 4, 7, 10), dim=(0, 3, 6, 9), m7b5=(0, 3, 6, 10), six=(0, 4, 7, 9), m6=(0, 3, 7, 9), alt=(0, 4, 8, 10))
SCALE = dict(maj7=(0, 2, 4, 7, 9, 11), m7=(0, 2, 3, 5, 7, 9, 10), dom=(0, 2, 4, 5, 7, 9, 10), dim=(0, 2, 3, 5, 6, 8, 9, 11), m7b5=(0, 3, 5, 6, 8, 10), six=(0, 2, 4, 7, 9), m6=(0, 2, 3, 5, 7, 9, 11), alt=(0, 1, 3, 4, 6, 8, 10))
BLUES = (0, 3, 5, 6, 7, 10)
NOTE = {n: i for i, n in enumerate(('C', 'Db', 'D', 'Eb', 'E', 'F', 'Gb', 'G', 'Ab', 'A', 'Bb', 'B'))}
def ch(s): r, q = s.split(':'); return NOTE[r], q
def bars(txt): return [[ch(c) for c in b.split()] for b in txt.split('|')]
def chord_at(form, bar, beat, per=4): c = form[bar % len(form)]; return c[min(len(c) - 1, int(beat * len(c) / per))]
def near(pcs, m, lo, hi): return min((p + 12 * o for p in pcs for o in range(1, 9) if lo <= p + 12 * o <= hi), key=lambda x: (abs(x - m), x))
def voicing(r, q, last, g):
    """Köksüz piyano dizilişi: üçlü, yedili, dokuzlu, on üçlü; önceki akora en yakın çevrim."""
    iv = Q[q]; top = {'maj7': 2, 'six': 2, 'm7': 2, 'dom': 9 if g.rand() < .5 else 2, 'm6': 2, 'alt': 1, 'm7b5': 5, 'dim': 2}[q]; pcs = [(r + i) % 12 for i in (iv[1], iv[3], top)] + ([(r + iv[2]) % 12] if g.rand() < .6 else [])
    return sorted(near([p], last + k * 4 - 4, 50, 76) for k, p in enumerate(pcs))
def walk(b, form, choruses, per=4, v=.8, start=0):
    m = 36
    for bar in range(choruses * len(form)):
        for q in range(per):
            r, k = chord_at(form, bar, q, per); nr, _ = chord_at(form, bar + (q == per - 1), (q + 1) % per, per); at = start + bar * per + q; change = q == 0 or chord_at(form, bar, q - 1, per)[0] != r
            if change: m = near([r], m, 28, 47)
            elif (q == per - 1) or nr != r: t = near([nr], m, 28, 47); m = t + b.g.choice([-1, 1, -1, 2 if t < 40 else -2])
            else: m = near([(r + i) % 12 for i in (Q[k][1:3] if q % 2 else SCALE[k])], m + b.g.choice([-3, 3, 4, -4]), 28, 48)
            b.put(at, bass(m, b.dur(at, .94), v * (1 if q % 2 == 0 else .92) * b.g.uniform(.9, 1.05), b.g), -.06, .05, .004)
            if b.g.rand() < .10: b.put(at + .5, bass(m, b.dur(at + .5, .3), v * .5, b.g), -.06, .05, .004)
def comp(b, form, choruses, per=4, v=.42, start=0, inst=piano, busy=.5, pan=-.28):
    last = 60; hits = ([(0, .5)], [(1.5, .4)], [(0, 1.6)], [(.5, .3), (2.5, .5)], [(1, .4), (2.5, 1.2)], [(3.5, .9)], [(0, .4), (1.5, .5)], []) if per == 4 else ([(0, .8)], [(1, .4), (2, .4)], [(0, 2)], [(1.5, .8)], [])
    for bar in range(choruses * len(form)):
        for at, ln in hits[b.g.randint(len(hits))] if b.g.rand() < busy + .35 else ():
            r, q = chord_at(form, bar + (at >= per - .5), 0 if at >= per - .5 else at, per); vo = voicing(r, q, last, b.g); last = vo[1]; g = v * b.g.uniform(.75, 1.1)
            for i, m in enumerate(vo): b.put(start + bar * per + at + i * .006, inst(m, b.dur(start + bar * per + at, ln), g, b.g), pan, .24)
def drums(b, n, kind, per=4, start=0, v=1):
    for bar in range(n):
        for q in range(per):
            at = start + bar * per + q
            if kind == 'swing':
                b.put(at, ride(v * (.85 if q % 2 else .68) * b.g.uniform(.85, 1.1), b.g), .34, .10, .003)
                if q % 2: b.put(at + .5, ride(v * .42 * b.g.uniform(.8, 1.2), b.g, 1.0), .34, .10, .004); b.put(at, foot(v * .8, b.g), .22, .08, .002)
                b.put(at, kick(v * .22), 0, .04)
                if b.g.rand() < .13: b.put(at + .5, tap(v * b.g.uniform(.25, .55), b.g), -.1, .16)
            elif kind == 'brush':
                b.put(at, brush(b.dur(at, 1.05), v * (1 if q % 2 == 0 else .8), b.g), -.12 if q % 2 else .12, .14)
                if q % 2: b.put(at, tap(v * .52, b.g), .05, .16); b.put(at, foot(v * .55, b.g), .22, .08)
                if q % 2 and b.g.rand() < .7: b.put(at + .5, tap(v * .20, b.g), .05, .16)
                if q == 0: b.put(at, kick(v * .32), 0, .04)
            elif kind == 'waltz':
                b.put(at, ride(v * (.9 if q == 0 else .55), b.g), .34, .10, .003)
                if q == 1: b.put(at + .5, ride(v * .36, b.g, 1.0), .34, .10); b.put(at, foot(v * .7, b.g), .22, .08)
                if q == 2: b.put(at, foot(v * .5, b.g), .22, .08)
                if q == 0: b.put(at, kick(v * .42), 0, .04)
        if kind == 'bossa':
            at = start + bar * per
            for i in range(8): b.put(at + i * .5, shaker(v * (1 if i % 2 == 0 else .6) * b.g.uniform(.85, 1.1), b.g), .36, .10, .002)
            for x in ((0, 1.5, 3) if bar % 2 == 0 else (1, 2.5)): b.put(at + x, stick(v * .75, b.g), -.22, .20, .002)
            for x in (0, 1.5, 2, 3.5): b.put(at + x, kick(v * (.62 if x in (0, 2) else .40)), 0, .04, .002)
        if kind != 'bossa' and bar % 8 == 7:
            for i, x in enumerate((per - 1, per - .5)): b.put(start + bar * per + x, tap(v * (.5 + .25 * i), b.g), -.15 + .2 * i, .2)
        if bar % 16 == 0: b.put(start + bar * per, ride(v * .9, b.g, 2.6), -.36, .22)
def line(form, g, mode, lo, hi, per=4, blues=False, rest=.18, dens=.62, home=None):
    """Doğaçlama: cümleler hâlinde yürür, kuvvetli vuruşta akor sesine iner, cümle sonunda uzar ve susar."""
    out = []; m = home or (lo + hi) // 2; n = len(form) * per; b = 0; up = 1
    while b < n - .5:
        phrase = g.choice([3, 4, 6, 7, 8]); end = min(n - .5, b + phrase); b += g.choice([0, .5, .5, 1])
        while b < end:
            r, q = chord_at(form, int(b // per), b % per, per); strong = abs(b - round(b)) < .01 and int(round(b)) % 2 == 0
            pcs = [(r + i) % 12 for i in Q[q]] if strong else [(form[0][0][0] + i) % 12 for i in BLUES] if blues and g.rand() < .55 else [(r + i) % 12 for i in SCALE[q]]
            if g.rand() < .22 or not lo + 3 < m < hi - 3: up = -up if lo + 3 < m < hi - 3 else (1 if m <= lo + 3 else -1)
            m = near([p for p in pcs if p != m % 12] or pcs, m + up * g.choice([1, 2, 2, 3, 4]), lo, hi); ln = .5 if g.rand() < dens else g.choice([1, 1, 1.5]); last = b + ln >= end
            if last: ln = g.choice([1.5, 2, 2.5])
            out.append((b, min(ln, n - b), m, g.uniform(.72, 1) * (1.06 if strong else .9))); b += ln
        b = np.ceil(b * 2) / 2 + (g.choice([1, 1.5, 2]) if g.rand() < .5 + rest else .5)
    return out
def solo(b, notes, inst, start=0, pan=.18, v=.8, wet=.34, legato=.93):
    for at, ln, m, k in notes: b.put(start + at, inst(m, b.dur(start + at, ln * legato if ln <= .5 else ln - .08), v * k, b.g), pan, wet, .007)
def tune(txt, tr=0):
    """Yazılı ezgi: 'ses:uzunluk' (vuruş); r susma. Ses MIDI numarasıdır."""
    b = 0; o = []
    for w in txt.split():
        m, l = w.split(':'); l = float(l)
        if m != 'r': o.append((b, l, int(m) + tr, 1 if abs(b % 1) < .01 else .86))
        b += l
    return o
sax = lambda m, d, v, g: horn(m, d, v, g, 'sax')
tp = lambda m, d, v, g: horn(m, d, v, g, 'tp')

# ---------- Parçalar ----------
def mavi_duman(p):
    F = bars('F:dom | Bb:dom | F:dom | C:m7 F:dom | Bb:dom | B:dim | F:dom | A:m7b5 D:alt | G:m7 | C:dom | F:dom D:alt | G:m7 C:dom'); b = Band(74, 48 * 3, 11); walk(b, F, 3, v=.82); drums(b, 36, 'brush'); comp(b, F, 3, v=.46, busy=.6)
    head = tune('r:.5 60:.5 63:.5 65:1 63:.5 65:.5 68:.5  67:1 65:.5 63:.5 r:2  r:.5 60:.5 63:.5 65:1 68:.5 70:.5 72:.5  70:1 68:.5 65:.5 r:2  r:.5 65:.5 68:.5 70:1 68:.5 70:.5 73:.5  72:1.5 70:.5 68:1 65:1  r:.5 72:.5 70:.5 68:.5 67:.5 65:.5 63:.5 65:.5  66:1 63:1 62:2  r:.5 62:.5 65:.5 69:1 67:.5 65:.5 62:.5  64:1 67:.5 70:1.5 68:1  65:2.5 r:.5 63:.5 65:.5  60:2 r:2')
    solo(b, head, sax, 0, .12, .92); solo(b, line(F, b.g, 0, 58, 80, blues=True, rest=.3, dens=.5), sax, 48, .12, .92); solo(b, [(a, l, m, k) for a, l, m, k in line(F, b.g, 0, 64, 88, blues=True, rest=.25, dens=.6) if a < 24], piano, 96, -.18, .62, .28); solo(b, [x for x in head if x[0] >= 24], sax, 96, .12, .92); b.done(p)
def gece_vapuru(p):
    A = bars('D:m7 | D:m7 | G:dom | G:dom | C:maj7 | A:alt | D:m7 | G:dom'); B = bars('E:m7b5 | A:alt | D:m7 | D:m6 | F:m6 | C:maj7 A:dom | D:m7 G:alt | C:six'); F = A + B; b = Band(126, 64 * 3, 23, .5); drums(b, 48, 'bossa', v=.9)
    for bar in range(48):
        r, q = chord_at(F, bar, 0); m = near([r], 38, 31, 45); r2, q2 = chord_at(F, bar, 2.5); m2 = near([(r2 + 7) % 12] if r2 == r else [r2], m + 3, 31, 47)
        for at, n, l, v in ((0, m, 1.4, .8), (1.5, m, .45, .55), (2, m2, 1.4, .72), (3.5, m2, .45, .5)): b.put(bar * 4 + at, bass(n, b.dur(bar * 4 + at, l), v, b.g), -.06, .05, .003)
        vo = voicing(r, q, 60, b.g)
        for at, l in ((0, .4), (1, .4), (2.5, .4), (3.5, .7)) if bar % 2 == 0 else ((.5, .4), (1.5, .4), (3, .8)):
            for i, n in enumerate(voicing(*chord_at(F, bar, at), 59, b.g) if at >= 2 else vo): b.put(bar * 4 + at + i * .01, guitar(n, b.dur(bar * 4 + at, l), .52 * b.g.uniform(.85, 1.1), b.g), -.34, .22, .003)
    head = tune('77:1.5 76:.5 74:1 72:1  69:3 r:1  74:1.5 72:.5 71:1 69:1  67:3 r:1  72:1.5 71:.5 67:1 64:1  68:1 70:.5 73:1.5 r:1  72:1 69:1 65:1.5 67:.5  69:1 71:2 r:1   79:1.5 77:.5 76:1 74:1  73:2 70:1 69:1  77:1.5 76:.5 74:1 69:1  71:3 r:1  80:1.5 79:.5 77:1 74:1  76:1.5 79:.5 r:1 76:1  74:1 77:.5 76:1 75:.5 71:1  72:3 r:1')
    solo(b, head, vibes, 0, .22, .95, .3); solo(b, line(F, b.g, 0, 62, 86, rest=.25, dens=.55), guitar, 64, .16, 1.0, .3); solo(b, head, vibes, 128, .22, .95, .3); b.done(p)
def son_istaka(p):
    A = bars('Bb:six G:dom | C:m7 F:dom | Bb:six G:alt | C:m7 F:dom | F:m7 Bb:dom | Eb:maj7 Ab:dom | D:m7 G:alt | C:m7 F:dom'); A2 = A[:6] + bars('C:m7 F:dom | Bb:six'); B = bars('D:dom | D:dom | G:dom | G:dom | C:dom | C:dom | F:dom | F:alt'); F = A + A2 + B + A2; b = Band(152, 128 * 2, 31); walk(b, F, 2, v=.80); drums(b, 64, 'swing'); comp(b, F, 2, v=.44)
    a = '70:.5 r:.5 74:.5 77:1 75:.5 74:.5 72:.5  r:.5 72:.5 75:.5 79:1 77:.5 75:.5 73:.5  74:1 r:.5 70:.5 71:.5 74:.5 77:.5 80:.5  79:1.5 77:.5 75:1 72:1  r:.5 77:.5 80:.5 79:.5 77:.5 75:.5 74:.5 72:.5  70:1 75:1 78:1.5 75:.5  '; e1 = '77:1 74:.5 71:1 68:.5 67:1  72:1 r:1 69:.5 72:.5 r:1  '; e2 = '75:.5 72:.5 74:.5 75:.5 77:.5 75:.5 72:.5 69:.5  70:1.5 r:2.5  '
    br = 'r:.5 78:.5 81:.5 78:.5 76:1 74:1  r:1 72:.5 74:1.5 r:1  r:.5 77:.5 79:.5 77:.5 74:1 71:1  r:1 74:.5 77:1.5 r:1  r:.5 76:.5 79:.5 76:.5 74:1 72:1  r:1 70:.5 72:1.5 r:1  69:.5 72:.5 75:.5 79:.5 77:1 75:1  73:.5 72:.5 70:.5 69:.5 r:2  '
    solo(b, tune(a + e1 + a + e2 + br + a + e2), tp, 0, .16, .95); s1 = line(F, b.g, 0, 60, 84, rest=.2, dens=.72); solo(b, [x for x in s1 if x[0] < 63], sax, 128, .1, .85); s2 = line(F, b.g, 0, 65, 91, rest=.2, dens=.72); solo(b, [x for x in s2 if 64 <= x[0] < 95], piano, 128, -.16, .66, .26); solo(b, tune(a + e2), tp, 128 + 96, .16, .95); b.done(p)
def kadife_koltuk(p):
    A = bars('Eb:maj7 C:m7 | F:m7 Bb:dom | G:m7 C:alt | F:m7 Bb:alt | Bb:m7 Eb:dom | Ab:maj7 Db:dom | G:m7 C:alt | F:m7 Bb:dom'); A2 = A[:6] + bars('F:m7 Bb:dom | Eb:six'); F = A + A2; b = Band(63, 64 * 2, 41, .62); drums(b, 32, 'brush', v=.85)
    for bar in range(32):
        for h in (0, 2):
            r, q = chord_at(F, bar, h); at = bar * 4 + h; m = near([r], 38, 29, 44); b.put(at, bass(m, b.dur(at, 1.7), .74, b.g), -.06, .05); b.put(at + 1.5, bass(near([(r + 7) % 12], m, 29, 47), b.dur(at + 1.5, .45), .42, b.g), -.06, .05)
            for i, n in enumerate(voicing(r, q, 58, b.g)): b.put(at + i * .035, piano(n, b.dur(at, 1.8), .42 * b.g.uniform(.85, 1.05), b.g), -.2, .30)
    head = tune('70:1.5 67:.5 72:1.5 70:.5  68:1 65:.5 63:.5 62:1.5 r:.5  70:1.5 65:.5 73:1 72:.5 70:.5  68:1.5 72:.5 71:2  73:1.5 72:.5 70:1 67:1  72:1.5 70:.5 68:1 65:1  70:1 67:.5 65:.5 64:1.5 r:.5  65:1 68:1 74:1.5 r:.5  70:1.5 67:.5 72:1.5 70:.5  68:1 65:.5 63:.5 62:1.5 r:.5  70:1.5 65:.5 73:1 72:.5 70:.5  68:1.5 72:.5 71:2  73:1.5 72:.5 70:1 67:1  72:1.5 75:.5 77:1.5 73:.5  72:1 68:.5 67:.5 65:1 62:1  63:3 r:1')
    solo(b, head, sax, 0, .12, .95, .42, .97); s = line(F, b.g, 0, 65, 89, rest=.3, dens=.55); solo(b, [x for x in s if x[0] < 31], piano, 64, -.1, .66, .34); solo(b, [x for x in head if x[0] >= 32], sax, 64, .12, .95, .42, .97); b.done(p)
def uc_bant(p):
    F = bars('C:m7 | F:m7 | C:m7 | C:m7 | F:m7 | F:m7 | C:m7 | C:m7 | Ab:dom | G:alt | C:m7 | D:m7b5 G:alt'); b = Band(196, 48 * 6, 53, .60); walk(b, F, 6, v=.78); drums(b, 72, 'swing', v=.95); comp(b, F, 6, v=.42, busy=.45)
    h = tune('r:.5 72:.5 75:.5 72:.5 78:.5 77:1 75:.5  r:.5 72:.5 r:3  r:.5 72:.5 75:.5 72:.5 78:.5 77:1 75:.5  r:.5 72:.5 r:.5 70:.5 72:2  r:.5 77:.5 80:.5 77:.5 83:.5 82:1 80:.5  r:.5 77:.5 r:3  r:.5 72:.5 75:.5 72:.5 78:.5 77:1 75:.5  r:.5 72:.5 r:3  80:1 78:.5 75:1 72:1.5  79:1 77:.5 74:1 71:1.5  72:1.5 r:2.5  r:4')
    for st in (0, 240): solo(b, h, tp, st, .24, .72); solo(b, [(a, l, m - 12, k) for a, l, m, k in h], sax, st, -.02, .74)
    solo(b, line(F + F, b.g, 0, 58, 82, blues=True, rest=.1, dens=.82), sax, 48, .06, .84); solo(b, line(F + F, b.g, 0, 64, 92, blues=True, rest=.1, dens=.85), piano, 144, -.16, .64, .24); b.done(p)
def cinaralti_valsi(p):
    A = bars('F:maj7 | D:m7 | G:m7 | C:dom | A:m7 | D:alt | G:m7 | C:dom'); B = bars('Bb:maj7 | Bb:m6 | A:m7 | D:alt | G:m7 | C:dom | F:six | G:m7'); F = A + B; b = Band(144, 48 * 4, 67, .64); drums(b, 64, 'waltz', 3); comp(b, F, 4, 3, .44, busy=.6)
    for bar in range(64):
        r, q = chord_at(F, bar, 0, 3); m = near([r], 38, 29, 45); b.put(bar * 3, bass(m, b.dur(bar * 3, 1.8), .82, b.g), -.06, .05, .004); b.put(bar * 3 + 2, bass(near([(r + Q[q][2]) % 12] if b.g.rand() < .6 else [chord_at(F, bar + 1, 0, 3)[0] + 1], m + 3, 29, 48), b.dur(bar * 3 + 2, .85), .62, b.g), -.06, .05, .004)
    h = tune('76:2 72:1  69:2 r:1  74:2 70:1  67:2 r:1  72:1.5 71:.5 72:1  78:2 75:1  74:1.5 72:.5 70:1  67:2 r:1  77:2 74:1  73:1.5 70:.5 67:1  76:2 72:1  75:1.5 74:.5 72:1  70:1 74:1 77:1  76:1.5 74:.5 70:1  69:3  r:3')
    solo(b, h, vibes, 0, .2, .95, .3); solo(b, line(F, b.g, 0, 62, 88, 3, rest=.25, dens=.6), piano, 48, -.12, .66, .28); solo(b, line(F, b.g, 0, 62, 88, 3, rest=.25, dens=.55), vibes, 96, .2, .9, .3); solo(b, h, vibes, 144, .2, .95, .3); b.done(p)

SONGS = dict(caz0=mavi_duman, caz1=gece_vapuru, caz2=son_istaka, caz3=kadife_koltuk, caz4=uc_bant, caz5=cinaralti_valsi)
def run(a): SONGS[a[0]](os.path.join(a[1], a[0] + '.ogg'))
if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True); names = sys.argv[2:] or list(SONGS)
    with ProcessPoolExecutor(3) as ex: list(ex.map(run, [(n, out) for n in names]))
