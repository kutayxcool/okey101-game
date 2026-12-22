# Ses kaynakları ve lisanslar

## Kayıtlar (Freesound, hepsi CC0 1.0 — kamu malı, atıf zorunlu değil)

`make_sounds.py` bu kayıtların Freesound yüksek kaliteli önizlemelerinden (`<id>.mp3`) oyun seslerini üretir.
Önizleme adresi her ses sayfasında yer alır: `https://freesound.org/s/<id>/`.

| Kullanım | Freesound no | Başlık | Kaydeden |
|---|---|---|---|
| Taş vuruşları (ıstaka, çuha) | 329099 | Domino pieces 1 | Macif |
| Taş vuruşları | 329100 | Domino pieces 2 | Macif |
| Taş vuruşları | 197867 | domino stone on the table | Millavsb |
| Taş karıştırma / dağıtma | 220839 | Shuffling Dominos | RobertWulfman |
| Çay bardağı ve kaşık | 181256 | tea stir | tembelkaptan |
| Çay bardağı ve kaşık | 665189 | Spoon Stirring Glass | Solar01 |
| Çay bardağı ve kaşık | 100463 | cay_doldurma_ve_karistirma_edited | ozanoguzhaktanir |
| Kahvehane uğultusu (Mahalle Kahvesi) | 46310 | 0105coffeehouse | moxobna |
| Kalabalık uğultu (Cerrahpaşalılar) | 422097 | Restaurant Atmosphere (crowded) | felix.blume |
| Çay bahçesi uğultusu | 482990 | People talking at cafe ambience | priesjensen |

Lisans: https://creativecommons.org/publicdomain/zero/1.0/

## Konuşma sesleri

Oyuncu sözleri, yan masa sohbetleri ve gülmeler **yapay zekâ ile üretilmiştir**; gerçek bir kişinin sesi değildir.
Model: [VoxCPM2](https://huggingface.co/openbmb/VoxCPM2) (OpenBMB), Apache-2.0 lisansı.
Her karakterin sesi yazılı bir tariften tasarlandı (`Tools/Voices/make_voices_voxcpm.py`), sözler o sesle
duygu talimatıyla seslendirildi ve Türkçe konuşma tanımayla kontrol edilip gerekirse yeniden üretildi
(`Tools/Voices/repair_voices.py`, faster-whisper `small`).
Kumar masası sözleri ve ayrı krupiye sesi aynı modelle `Tools/Voices/make_casino_voices.py` ile üretildi
(`Assets/Resources/Voices/v*/kumar_*.wav`, `Assets/Resources/Voices/krupiye/*.wav`).
