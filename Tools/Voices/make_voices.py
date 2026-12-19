# Piper (pip install piper-tts) ve tr_TR-dfki-medium modeliyle T sözlerini 4 sesle üretir.
# Kullanım: python make_voices.py <tr_TR-dfki-medium.onnx> Assets/Resources/Voices/lines.txt Assets/Resources/Voices
# Model lisansı CC BY-NC-SA 4.0 (DFKI); ticari dağıtımda sesler değiştirilmelidir.
import sys, io, wave, numpy as np
from piper import PiperVoice, SynthesisConfig
model, lines_path, out_root = sys.argv[1], sys.argv[2], sys.argv[3]
voice = PiperVoice.load(model)
rate = voice.config.sample_rate
lines = [l.strip() for l in io.open(lines_path, encoding='utf-8') if l.strip()]
# (perde oranı, konuşma hızı): Amca, Emekli, Genç, Abi
variants = [(0.88, 1.05), (0.80, 1.15), (1.10, 0.92), (0.74, 1.00)]
def synth(text, length):
    buf = io.BytesIO()
    with wave.open(buf, 'wb') as w:
        voice.synthesize_wav(text, w, syn_config=SynthesisConfig(length_scale=length, noise_scale=0.6, noise_w_scale=0.8))
    buf.seek(0)
    with wave.open(buf, 'rb') as r:
        return np.frombuffer(r.readframes(r.getnframes()), dtype=np.int16).astype(np.float32) / 32768
import os
for v, (pitch, tempo) in enumerate(variants):
    d = os.path.join(out_root, f"v{v}"); os.makedirs(d, exist_ok=True)
    for i, text in enumerate(lines):
        x = synth(text, tempo * pitch)          # önce uzat, sonra yeniden örnekle: perde değişir, hız korunur
        n = int(len(x) / pitch)
        y = np.interp(np.linspace(0, len(x) - 1, n), np.arange(len(x)), x)
        nz = np.where(np.abs(y) > 0.01)[0]
        if len(nz): y = y[max(0, nz[0] - 600): nz[-1] + 1500]
        y = y / max(1e-6, np.abs(y).max()) * 0.89
        with wave.open(os.path.join(d, f"emote_{i:02d}.wav"), 'wb') as w:
            w.setnchannels(1); w.setsampwidth(2); w.setframerate(rate)
            w.writeframes((y * 32767).astype(np.int16).tobytes())
print("ok", len(lines), "lines x", len(variants), "voices @", rate)
