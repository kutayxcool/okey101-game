# Kahvehane karakterleri

Depo kökünde PowerShell ile çalıştırın.

```powershell
$blender = "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe"
& $blender -b --python-exit-code 1 -P Tools/Blender/make_characters.py -- "$PWD"
& $blender -b --python-exit-code 1 -P Tools/Blender/verify_characters.py -- "$PWD"
```

İlk komut Amca, Emekli, Genc, Abi ile bunlardan türetilen Hoca, Bakkal, Muhtar ve Delikanli dosyalarını yeniden üretir (türetilmişler `tailoring.VARIANTS` içinde: taban gövde, renk değişiklikleri, ölçü, takke/sakal/bıyık ve `face` ile yüz genişliği, çene, burun, kaş kalınlığı/eğimi, yanak ve çene ucu). Tek kişi için ilk komutun sonuna örneğin `--only Amca` ekleyin. Yeni karakter eklerseniz Unity'de `CharacterSetup.Styles` ve `Avatars.Names` listelerinin sonuna da ekleyip Okey → Kurulum çalıştırın. İkinci komut sekiz FBX'i yeniden açar ve geometriyi, ölçeği, ağırlıkları, doku yollarını ve dosya boyutlarını kontrol eder.

- Varsayılan seçim MPFB2 ve kullanıcı kitaplığını arar. Erişim yoksa `tailoring.py` ile özgün, giyinik modeller üretir. Bu depodaki ilk çıktı bu yöntemle alındı. Aynı modeller için `--source procedural` ekleyin.
- Yalnız MPFB2 için `--source mpfb` ekleyin. Blender 5.2 içinde `bl_ext.user_default.mpfb` ve `extensions/.user/user_default/mpfb/data` altındaki CC0 paketleri gerekir. Bu yol kısıtlı ortamda denenemedi. Kod [HumanService](https://github.com/makehumancommunity/mpfb2/blob/master/src/mpfb/services/humanservice.py) ve [TargetService](https://github.com/makehumancommunity/mpfb2/blob/master/src/mpfb/services/targetservice.py) arayüzlerini kullanır.
- FBX ve yanındaki `<Ad>.fbm` doku klasörü `Assets/ThirdParty/Characters/<Ad>/` içindedir. Unity'de Rig sekmesinde Humanoid ve Create From This Model seçimini ve kemik eşlemelerini kontrol edin.
- `Tools/Blender/out/` içindeki `<Ad>.blend`, `preview_<Ad>.png` ve üretim yöntemini kaydeden `<Ad>.json` Git'e girmez. Sahne dosyaları dokuları FBX'in yanından okur.
