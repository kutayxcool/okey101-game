# VoxCPM2 (OpenBMB, Apache-2.0) ile oyuncu sözlerini dört farklı erkek sesiyle, duygulu olarak üretir.
# Önce her ses için yazılı tariften bir referans klip tasarlanır, sonra bütün sözler o referansla
# (aynı tını) ve söze uygun duygu talimatıyla seslendirilir. Yan masalar için kısa sohbet ve gülme
# klipleri de üretilir.
# Kurulum: pip install torch --index-url https://download.pytorch.org/whl/cu124 ; pip install voxcpm soundfile
# Kullanım: python make_voices_voxcpm.py Assets/Resources/Voices
# Not: Sesler yapaydır (yapay zekâ ile üretildi); KAYNAKLAR.md'de belirtilir.
import os
import sys

import numpy as np
import soundfile as sf
import torch
from voxcpm import VoxCPM

out_root = sys.argv[1]
only = sys.argv[2] if len(sys.argv) > 2 else ""

VOICES = [
    "A Turkish man in his sixties, deep and slightly raspy smoker's voice, warm, relaxed, coffeehouse regular",
    "A middle-aged Turkish man in his forties, medium pitch, lively, talkative and humorous",
    "A young Turkish man in his twenties, bright energetic voice, casual street talk",
    "An old Turkish man in his seventies, low gravelly voice, slow, calm and wise",
]
REFERENCE_TEXT = "Hoş geldin kardeşim, otur bakalım. Bir el okey atalım, çaylar benden."

# lines.txt ile aynı sıra: (söz, duygu talimatı)
LINES = [
    ("Evet.", "calm, agreeing"),
    ("Hayır.", "firm, slightly annoyed"),
    ("Olur.", "relaxed and friendly"),
    ("Bilmem.", "uncertain, shrugging"),
    ("Bekle biraz.", "calm, asking to wait a moment"),
    ("Hadi oyna!", "impatient, urging"),
    ("Çaylar geldi!", "cheerful, calling out loudly"),
    ("Okey döner mi?", "curious, questioning"),
    ("Hile var!", "suspicious and angry, raised voice"),
    ("Helal olsun!", "impressed, warm praise"),
    ("Bittim!", "triumphant and excited"),
    ("Şansına küs.", "teasing, mocking"),
    ("Bu el benim.", "confident, boastful"),
    ("Yazık oldu.", "disappointed, sighing"),
    ("Eyvallah.", "warm thanks, relaxed"),
    ("Bir çay daha!", "cheerful, calling out"),
]

# Yan masalardaki uzak sohbet: kısa, gündelik cümleler.
CHATTER = [
    ("Valla bu el zor geçti.", "casual conversation, relaxed"),
    ("Sen at bakalım, görelim.", "casual, teasing"),
    ("Çay soğudu yine.", "mild complaint, casual"),
    ("Dün akşam maçı izledin mi?", "casual question, chatty"),
    ("Ooo, kim gelmiş!", "surprised and happy greeting"),
    ("Yok yok, o taşı vermem.", "playful refusal"),
]
LAUGH = ("Hahaha, olmaz öyle şey!", "laughing heartily while speaking")


def trim(x, sr, thr=0.02):
    """Baştaki ve sondaki sessizliği at, kısa yumuşak geçiş ekle, tepe seviyesini eşitle."""
    env = np.abs(x)
    idx = np.where(env > thr * np.max(env))[0]
    if len(idx) == 0:
        return x
    a = max(0, idx[0] - int(sr * 0.03))
    b = min(len(x), idx[-1] + int(sr * 0.12))
    y = x[a:b].astype(np.float64)
    f = int(sr * 0.01)
    y[:f] *= np.linspace(0, 1, f)
    y[-f * 4:] *= np.linspace(1, 0, f * 4)
    return y / (np.max(np.abs(y)) + 1e-9) * 0.89


model = VoxCPM.from_pretrained("openbmb/VoxCPM2", load_denoiser=False)
sr = model.tts_model.sample_rate


def say(text, path, ref=None, seed=7, min_s=0.25, max_s=4.5):
    for attempt in range(3):
        # PyPI'deki voxcpm generate() seed almaz; tohumu torch ile sabitle.
        torch.manual_seed(seed + attempt * 101)
        kw = dict(text=text, cfg_value=2.0, inference_timesteps=12)
        if ref:
            kw["reference_wav_path"] = ref
        wav = trim(np.asarray(model.generate(**kw)), sr)
        dur = len(wav) / sr
        if min_s <= dur <= max_s:
            break
    sf.write(path, wav.astype(np.float32), sr, subtype="PCM_16")
    return dur


for v, desc in enumerate(VOICES):
    if only and str(v) not in only:
        continue
    folder = os.path.join(out_root, f"v{v}")
    os.makedirs(folder, exist_ok=True)
    ref = os.path.join(out_root, f"referans_v{v}.wav")
    d = say(f"({desc}){REFERENCE_TEXT}", ref, seed=11 + v, min_s=2.0, max_s=8.0)
    print(f"v{v} referans {d:.2f} sn", flush=True)
    for i, (text, style) in enumerate(LINES):
        d = say(f"({style}){text}", os.path.join(folder, f"emote_{i:02d}.wav"), ref=ref, seed=21 + i)
        print(f"v{v} söz {i:02d} {text} {d:.2f} sn", flush=True)
    for i, (text, style) in enumerate(CHATTER):
        d = say(f"({style}){text}", os.path.join(folder, f"sohbet_{i:02d}.wav"), ref=ref, seed=51 + i, max_s=5.0)
        print(f"v{v} sohbet {i:02d} {d:.2f} sn", flush=True)
    d = say(f"({LAUGH[1]}){LAUGH[0]}", os.path.join(folder, "gulme_00.wav"), ref=ref, seed=77, max_s=5.0)
    print(f"v{v} gülme {d:.2f} sn", flush=True)
