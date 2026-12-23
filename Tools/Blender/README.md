# Kahvehane karakterleri

On kişi (`Amca`, `Emekli`, `Genc`, `Abi`, `Hoca`, `Bakkal`, `Muhtar`, `Delikanli`, `CemalDayi`, `Hanim`) `Tools/Blender/cizgi/` içindeki koddan yontulur. Depo kökünde PowerShell ile:

```powershell
$blender = "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe"
& $blender -b --python-exit-code 1 -P Tools/Blender/cizgi/karakterler.py -- "$PWD" --only Amca
```

`--only` verilmezse onu da üretilir. Bir kişi ekran kartıyla yaklaşık iki üç dakika sürer. Hızlı deneme için: `--px 1024 --kaba 1.5 --out <klasör> --onizle yuz yan boy` (küçük doku, kaba ızgara, resimleriyle). `--dokusuz` dokuları pişirmeden yalnız modeli yazar. `--ifade '{"Gulus":1}'` önizlemede yüz şekli açar.

| Dosya | İş |
|---|---|
| `alan.py` | Uzaklık alanı (yumuşak birleştirme, kesme, boru, elips) ve ızgaradan yüzey |
| `yuz.py` | Baş (`tumsek`: ağız ve çenenin ne kadar önde durduğu), kapaklar, göz, diş, kaş, bıyık ve yüz şekilleri |
| `govde.py` | Gövde, gömlek, ceket, kol, el, pantolon, ayakkabı |
| `kisi.py` | İskelet, ağırlıklar, sadeleştirme, doku açma ve pişirme, FBX yazma |
| `karakterler.py` | Kişilerin tarifleri ve komut satırı |
| `onizle.py` | Önizleme resimleri |

- Çıktı `Assets/ThirdParty/Characters/<Ad>/` içine yazılır: `<Ad>.fbx`, `<Ad>.json` (malzemelerin rengi, parlaklığı) ve `<Ad>.fbm/` (`_Bas`, `_Govde` renk ve `_N` normal dokuları). Betik kişinin 32 binden az üçgen ve 16 MB'tan küçük olduğunu, yüzeylerin dışa baktığını denetler.
- Sonra Unity'de Okey → Kurulum çalıştırın (`CharacterSetup`). Yeni oynanabilir kişiyi `KISILER`, `CharacterSetup.Styles` ve `Avatars.Names` listelerinin sonuna ekleyin.
- Kıyafet dokuları gri tonludur ki oyunda rengi değişebilsin; asıl renk `<Ad>.json` içindedir.

`make_card.py` oyun kâğıdının modelini üretir.

`eski/`: önceki modellerin üreticileri, yalnız kayıt içindir. Çalıştırmayın, yeni modellerin üstüne yazar.
