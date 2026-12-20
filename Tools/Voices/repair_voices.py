# make_voices_voxcpm.py ile üretilen klipleri Türkçe konuşma tanımayla (faster-whisper) dinler;
# metne yeterince benzemeyen klipleri aynı referans sesle yeniden üretir ve en iyi adayı tutar.
# Kullanım: python repair_voices.py Assets/Resources/Voices <referans_klasörü> [sesler, örn. 0123]
import difflib
import os
import re
import sys

import numpy as np
import soundfile as sf
import torch
from faster_whisper import WhisperModel

out_root, ref_root = sys.argv[1], sys.argv[2]
only = sys.argv[3] if len(sys.argv) > 3 else "0123"
limit = float(sys.argv[4]) if len(sys.argv) > 4 else 0.8

# make_voices_voxcpm.py'deki listeleri oradan oku (betik çalıştırılmadan).
import ast
tree = ast.parse(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "make_voices_voxcpm.py"), encoding="utf-8").read())
ns = {n.targets[0].id: ast.literal_eval(n.value) for n in tree.body
      if isinstance(n, ast.Assign) and isinstance(n.targets[0], ast.Name) and n.targets[0].id in ("LINES", "CHATTER", "LAUGH")}

TARGETS = [(f"emote_{i:02d}.wav", t, s) for i, (t, s) in enumerate(ns["LINES"])]
TARGETS += [(f"sohbet_{i:02d}.wav", t, s) for i, (t, s) in enumerate(ns["CHATTER"])]
TARGETS += [("gulme_00.wav", ns["LAUGH"][0], ns["LAUGH"][1])]


def norm(s):
    s = s.replace("I", "ı").replace("İ", "i").lower()
    return re.sub(r"[^a-zçğıöşü]", "", s)


asr = WhisperModel("small", device="cpu", compute_type="int8")


def score(path, text):
    segs, _ = asr.transcribe(path, language="tr", beam_size=3)
    heard = " ".join(s.text for s in segs)
    return difflib.SequenceMatcher(None, norm(heard), norm(text)).ratio(), heard.strip()


tts = None
for v in only:
    folder = os.path.join(out_root, f"v{v}")
    ref = os.path.join(ref_root, f"referans_v{v}.wav")
    for name, text, style in TARGETS:
        path = os.path.join(folder, name)
        if not os.path.exists(path):
            continue
        best, heard = score(path, text)
        if best >= limit:
            continue
        print(f"v{v} {name} '{text}' duyulan '{heard}' ({best:.2f}) -> yeniden", flush=True)
        if tts is None:
            from voxcpm import VoxCPM
            tts = VoxCPM.from_pretrained("openbmb/VoxCPM2", load_denoiser=False)
        sr = tts.tts_model.sample_rate
        tmp = path + ".aday.wav"
        for attempt in range(8):
            torch.manual_seed(1000 + attempt * 37 + sum(map(ord, name)))
            wav = np.asarray(tts.generate(text=f"({style}){text}", reference_wav_path=ref, cfg_value=2.0, inference_timesteps=12))
            env = np.abs(wav)
            idx = np.where(env > 0.02 * env.max())[0]
            if len(idx) == 0:
                continue
            a, b = max(0, idx[0] - int(sr * .03)), min(len(wav), idx[-1] + int(sr * .12))
            y = wav[a:b].astype(np.float64)
            f = int(sr * .01)
            y[:f] *= np.linspace(0, 1, f)
            y[-f * 4:] *= np.linspace(1, 0, f * 4)
            y = y / (np.abs(y).max() + 1e-9) * .89
            sf.write(tmp, y.astype(np.float32), sr, subtype="PCM_16")
            s, h = score(tmp, text)
            if s > best:
                best, heard = s, h
                os.replace(tmp, path)
            if best >= 0.85:
                break
        if os.path.exists(tmp):
            os.remove(tmp)
        print(f"   en iyi '{heard}' ({best:.2f})", flush=True)
print("onarım bitti")
