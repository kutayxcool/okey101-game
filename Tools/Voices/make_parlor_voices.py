# Kart masası sözleri (VoxCPM2): Batak, King, Pis Yedili ve Konken için oyuncuların dört sesi.
# make_voices_voxcpm.py'nin ürettiği referans_v*.wav klipleri kullanılır (aynı tını).
# Kullanım: python make_parlor_voices.py <referans klasörü> Assets/Resources/Voices [--kart] [--zar]
# Çıktı: Voices/v{n}/masa_{anahtar}.wav (kart sözleri ve zar sözleri; seçenek yoksa ikisi de)
import os
import sys

import numpy as np
import soundfile as sf
import torch
from voxcpm import VoxCPM

ref_root, out_root = sys.argv[1], sys.argv[2]
only = set(a.lstrip("-") for a in sys.argv[3:]) or {"kart", "zar"}

# Oyuncu sözleri: (anahtar, söz, duygu)
PLAYER = [
    ("pas", "Pas.", "calm, passing the bid"),
    ("ihale", "Ben alırım!", "confident, raising the bid"),
    ("koz", "Koz bu!", "decisive, slapping the table"),
    ("secim", "Bu el benden.", "confident, choosing the game"),
    ("renk", "Renk değişti!", "playful, teasing"),
    ("actim", "Açtım!", "proud and happy"),
    ("elendim", "Eyvah, elendim.", "disappointed, sighing"),
    ("bittim", "Bittim!", "triumphant, laughing a little"),
    ("atla", "Atla bakalım!", "teasing, playful"),
    ("don", "Dön geri!", "playful, laughing"),
    ("yedili", "Al sana yedili!", "mischievous, laughing"),
]

# Zar sözleri: tavlacıların atış adları ve sonuç nidaları.
DICE = [
    ("zar_66", "Düşeş!", "excited, slapping the board"),
    ("zar_55", "Dübeş!", "happy, excited"),
    ("zar_44", "Dört cihar!", "pleased, confident"),
    ("zar_33", "Dü se!", "pleased"),
    ("zar_22", "Dubara!", "amused"),
    ("zar_11", "Hep yek!", "groaning, laughing at bad luck"),
    ("zar_65", "Şeşbeş!", "delighted, calling the roll"),
    ("zar_kirdim", "Kırdım seni!", "teasing, laughing"),
    ("zar_mars", "Mars oldun!", "triumphant, mocking playfully"),
    ("zar_geldi", "Geldi işte!", "triumphant, cheering"),
    ("zar_yandim", "Yandım!", "frustrated, groaning"),
]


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


def say(text, path, ref=None, seed=7, min_s=0.25, max_s=4.0):
    for attempt in range(3):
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


lines = (PLAYER if "kart" in only else []) + (DICE if "zar" in only else [])
for v in range(4):
    ref = os.path.join(ref_root, f"referans_v{v}.wav")
    folder = os.path.join(out_root, f"v{v}")
    for i, (key, text, style) in enumerate(lines):
        d = say(f"({style}){text}", os.path.join(folder, f"masa_{key}.wav"), ref=ref, seed=211 + i + v * 7)
        print(f"v{v} {key} {d:.2f} sn", flush=True)
