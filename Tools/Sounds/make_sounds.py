# Freesound'daki CC0 kayıtlardan oyunun taş, çay ve kahvehane ortam seslerini üretir.
# Kullanım: python make_sounds.py <ham_klasör> <Assets/Resources/Sounds>
# Ham klasörde Freesound önizlemeleri <id>.mp3 adıyla durur (kaynaklar: Tools/Sounds/KAYNAKLAR.md).
# Gerekenler: numpy, scipy, soundfile (libsndfile 1.1+ mp3 okur).
import os
import sys

import numpy as np
import soundfile as sf
from scipy.signal import lfilter

SR = 44100
raw_dir, out_dir = sys.argv[1], sys.argv[2]


def load(sound_id):
    data, sr = sf.read(os.path.join(raw_dir, f"{sound_id}.mp3"), always_2d=True)
    mono = data.mean(axis=1)
    if sr != SR:
        # Basit doğrusal yeniden örnekleme (önizlemeler zaten 44,1 kHz).
        t = np.arange(0, len(mono) * SR / sr) * sr / SR
        mono = np.interp(t, np.arange(len(mono)), mono)
    return mono.astype(np.float64)


def save(rel, x, peak=None):
    path = os.path.join(out_dir, rel)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    if peak is not None:
        m = np.max(np.abs(x))
        if m > 0:
            x = x * (peak / m)
    sf.write(path, np.clip(x, -1, 1).astype(np.float32), SR, subtype="PCM_16")
    return path


def highpass(x, hz):
    # Birinci dereceden yüksek geçiren: y[n] = a*(y[n-1] + x[n] - x[n-1])
    a = np.exp(-2 * np.pi * hz / SR)
    return lfilter([a, -a], [1, -a], x)


def lowpass(x, hz, passes=2):
    a = np.exp(-2 * np.pi * hz / SR)
    for _ in range(passes):
        x = lfilter([1 - a], [1, -a], x)
    return x


def envelope(x, win):
    # Kayan ortalama, birikimli toplamla (uzun kayıtlarda np.convolve çok yavaş).
    c = np.concatenate(([0.0], np.cumsum(x * x)))
    half = win // 2
    idx = np.arange(len(x))
    lo = np.clip(idx - half, 0, len(x))
    hi = np.clip(idx - half + win, 0, len(x))
    return np.sqrt(np.maximum(c[hi] - c[lo], 0) / win)


def onsets(x, min_gap, rel=0.18):
    """Kısa zarfta hızlı yükselen ve yeterince güçlü vuruş başlangıçları."""
    env = envelope(highpass(x, 400), int(SR * 0.002))
    floor = np.percentile(env, 50)
    top = np.percentile(env, 99.7)
    thr = floor + (top - floor) * rel
    hits, i = [], 0
    while i < len(env):
        if env[i] > thr:
            j = min(len(env), i + int(SR * 0.012))
            peak = i + int(np.argmax(env[i:j]))
            start = max(0, i - int(SR * 0.004))
            hits.append((start, env[peak], peak))
            i = peak + min_gap
        else:
            i += 1
    return hits, env, floor


def cut_hits(x, max_len=0.30, min_gap=0.09, rel=0.18, keep=None):
    hits, env, floor = onsets(x, int(SR * min_gap), rel)
    out = []
    for k, (start, strength, peak) in enumerate(hits):
        nxt = hits[k + 1][0] if k + 1 < len(hits) else len(x)
        end = min(start + int(SR * max_len), nxt - int(SR * 0.003))
        if end - start < int(SR * 0.05):
            continue
        seg = x[start:end].copy()
        # Kuyrukta başka güçlü vuruş varsa (ikinci taş) temiz sayma.
        tail = env[peak + int(SR * 0.03):end]
        clean = 1.0 if len(tail) == 0 else float(strength / (np.max(tail) + 1e-9))
        n = len(seg)
        fade_in = int(SR * 0.002)
        seg[:fade_in] *= np.linspace(0, 1, fade_in)
        fade = np.ones(n)
        tail_n = int(n * 0.45)
        fade[-tail_n:] = np.linspace(1, 0, tail_n) ** 2
        seg *= fade
        out.append((clean * strength, seg))
    out.sort(key=lambda t: -t[0])
    return [s for _, s in out[:keep]] if keep else [s for _, s in out]


def steady_loop(x, seconds, xfade=3.0, search_step=1.0):
    """Ses yüksekliği en dengeli bölümü bulup uçlarını çapraz geçişle dikişsiz döngü yapar."""
    n = int(SR * seconds)
    win = int(SR * 0.5)
    env = envelope(x, win)[::win]
    best, best_score = 0, None
    span = n // win
    xf_bins = int(xfade * SR) // win + 2
    for s in range(0, max(1, len(env) - span - xf_bins), max(1, int(search_step * SR) // win)):
        seg = env[s:s + span]
        score = np.std(seg) / (np.mean(seg) + 1e-9) + 0.5 * (np.max(seg) / (np.mean(seg) + 1e-9))
        if best_score is None or score < best_score:
            best, best_score = s, score
    start = best * win
    xf = int(SR * xfade)
    seg = x[start:start + n + xf].copy()
    head = seg[:xf]
    tail = seg[n:n + xf]
    ramp = np.sin(np.linspace(0, np.pi / 2, xf)) ** 2
    loop = seg[:n].copy()
    loop[:xf] = head * ramp + tail * (1 - ramp)
    return loop, start / SR


report = []

# 1) Taş vuruşları: masaya konan domino taşları (329099, 329100, 197867).
hits = []
for sid in (329099, 329100, 197867):
    hits += cut_hits(load(sid), max_len=0.32, min_gap=0.10, rel=0.20)
hits = hits[:18]
for i, h in enumerate(hits):
    save(f"Tiles/tas_{i:02d}.wav", highpass(h, 90), peak=0.89)
    # Çuha: aynı vuruşun boğuk, kısa sürümü.
    soft = lowpass(h, 2300) * 0.9
    save(f"Tiles/cuha_{i:02d}.wav", highpass(soft, 120), peak=0.70)
report.append(f"taş vuruşu: {len(hits)} (+{len(hits)} çuha)")

# 2) Karıştırma: masada taş karıştırma (220839), en dengeli 2,6 sn'lik iki parça.
shuffle = load(220839)
for i, sec in enumerate((2.6, 1.8)):
    loop, at = steady_loop(shuffle[int(i * SR * 4):], sec, xfade=0.25, search_step=0.25)
    n = len(loop)
    loop[:int(SR * .03)] *= np.linspace(0, 1, int(SR * .03))
    loop[-int(SR * .4):] *= np.linspace(1, 0, int(SR * .4))
    save(f"Tiles/karistirma_{i:02d}.wav", highpass(loop, 120), peak=0.8)
report.append("karıştırma: 2")

# 3) Çay bardağı ve kaşık tıkırtıları (181256, 665189, 100463).
clinks = []
for sid in (181256, 665189, 100463):
    clinks += cut_hits(highpass(load(sid), 1200), max_len=0.45, min_gap=0.12, rel=0.30, keep=6)
clinks = clinks[:10]
for i, c in enumerate(clinks):
    save(f"Ambience/cay_{i:02d}.wav", c, peak=0.75)
report.append(f"çay tıkırtısı: {len(clinks)}")

# 4) Kahvehane ortamı: sakin konuşan küçük kalabalık (46310) ve kalabalık lokanta (422097).
room = highpass(load(46310), 70)
loop, at = steady_loop(room, 60.0)
save("Ambience/kahvehane_dongu.wav", loop, peak=0.6)
report.append(f"kahvehane döngüsü: 60 sn ({at:.0f}. saniyeden)")

busy = highpass(load(422097), 70)
loop, at = steady_loop(busy, 45.0)
save("Ambience/kalabalik_dongu.wav", loop, peak=0.6)
report.append(f"kalabalık döngüsü: 45 sn ({at:.0f}. saniyeden)")

# 5) Yan masa: kahvede domino oynayanlar (524696), uzak ve boğuk.
side = lowpass(highpass(load(524696), 90), 3200, passes=1)
loop, at = steady_loop(side, 30.0)
save("Ambience/yanmasa_dongu.wav", loop, peak=0.6)
report.append(f"yan masa döngüsü: 30 sn ({at:.0f}. saniyeden)")

# 6) Çay bahçesi: dışarıda konuşan insanlar (482990).
garden = highpass(load(482990), 70)
loop, at = steady_loop(garden, 45.0)
save("Ambience/bahce_dongu.wav", loop, peak=0.6)
report.append(f"bahçe döngüsü: 45 sn ({at:.0f}. saniyeden)")

print("\n".join(report))
