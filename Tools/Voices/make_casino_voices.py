# Kumar masası sözleri (VoxCPM2): oyuncuların dört sesi ve ayrı bir krupiye sesi.
# make_voices_voxcpm.py'nin ürettiği referans_v*.wav klipleri kullanılır (aynı tını).
# Kullanım: python make_casino_voices.py <referans klasörü> Assets/Resources/Voices
# Çıktı: Voices/v{n}/kumar_{anahtar}.wav ve Voices/krupiye/{anahtar}.wav
import os
import sys

import numpy as np
import soundfile as sf
import torch
from voxcpm import VoxCPM

ref_root, out_root = sys.argv[1], sys.argv[2]

# Oyuncu sözleri: (anahtar, söz, duygu)
PLAYER = [
    ("pas", "Pas.", "disappointed, giving up the hand"),
    ("kontrol", "Kontrol.", "calm, tapping the table"),
    ("gordum", "Gördüm.", "confident, calm"),
    ("artir", "Artırıyorum!", "confident, raising the stakes"),
    ("hepsi", "Hepsi ortada!", "bold and excited, going all in"),
    ("kazandim", "Pot benim!", "triumphant, laughing a little"),
    ("blackjack", "Blackjack!", "very excited, shouting with joy"),
    ("battim", "Battım ya!", "frustrated, groaning"),
    ("tuttu", "Tuttu!", "happy and relieved"),
    ("kart", "Kart.", "short, calm request"),
    ("dur", "Duruyorum.", "calm and decisive"),
    ("katla", "İkiye katlıyorum!", "daring, excited"),
    ("bol", "Bölüyorum.", "thoughtful, decisive"),
    ("kapandi", "Hadi bakalım, dönsün.", "excited, anticipating"),
    ("bahisler", "Bu sefer kırmızı gelecek.", "hopeful, casual"),
]

# Krupiye: kibar, net, profesyonel.
DEALER_DESC = "A Turkish male casino croupier in his thirties, clear polite professional voice, calm and steady"
DEALER_REF_TEXT = "Hoş geldiniz beyler. Masamızda limitler belli, iyi oyunlar dilerim."
DEALER = [
    ("bahisler", "Bahislerinizi yapın lütfen.", "polite, inviting"),
    ("kapandi", "Bahisler kapandı.", "firm, clear announcement"),
    ("blackjack", "Blackjack, tebrikler.", "pleasant, congratulating"),
    ("battim", "Battı.", "neutral, matter of fact"),
    ("tuttu", "Kazandınız.", "polite, pleasant"),
    ("kart", "Kart.", "neutral, short"),
    ("dur", "Duruyor.", "neutral, short"),
    ("katla", "İkiye katlandı.", "neutral, clear"),
    ("bol", "Eller bölündü.", "neutral, clear"),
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


for v in range(4):
    ref = os.path.join(ref_root, f"referans_v{v}.wav")
    folder = os.path.join(out_root, f"v{v}")
    for i, (key, text, style) in enumerate(PLAYER):
        d = say(f"({style}){text}", os.path.join(folder, f"kumar_{key}.wav"), ref=ref, seed=131 + i + v * 7)
        print(f"v{v} {key} {d:.2f} sn", flush=True)

dealer_dir = os.path.join(out_root, "krupiye")
os.makedirs(dealer_dir, exist_ok=True)
dref = os.path.join(ref_root, "referans_krupiye.wav")
d = say(f"({DEALER_DESC}){DEALER_REF_TEXT}", dref, seed=303, min_s=2.0, max_s=8.0)
print(f"krupiye referans {d:.2f} sn", flush=True)
for i, (key, text, style) in enumerate(DEALER):
    d = say(f"({style}){text}", os.path.join(dealer_dir, f"{key}.wav"), ref=dref, seed=171 + i)
    print(f"krupiye {key} {d:.2f} sn", flush=True)
