# Kıraathane

Aynı yerel ağdaki (LAN) veya internet üzerinden arkadaşlarla oynanan, birinci şahıs kahvehane oyunları simülatörü (Okey 101, Pişti, Dama, kart, zar, salon ve kumar masaları). 4 kişiden az oyuncu varsa boş koltuklara bot oturur.

- **Kurallar, ağ yapısı, kontroller ve mimari:** [`docs/SPEC.md`](docs/SPEC.md). Bu belge ekibin ortak sözleşmesidir.
- **Yapay zekâ ajanları (Gemini, Claude, Codex) için talimatlar:** [`GEMINI.md`](GEMINI.md) (ayrıca `AGENTS.md`, `CLAUDE.md` buraya yönlendirir).
- **Dış varlıklar ve lisanslar:** [`Assets/ThirdParty/CREDITS.md`](Assets/ThirdParty/CREDITS.md). Söz sesleri dışında hepsi CC0.

## Gerekenler

| Araç | Sürüm | Not |
|---|---|---|
| Unity | **6000.6.7f1** (Windows Build Support) | Farklı sürüm proje dosyalarında çakışma çıkarır. Unity Hub'dan tam bu sürümü kurun. |
| Git + **Git LFS** | Git for Windows ile gelir | Modeller ve dokular LFS'te. LFS yoksa modeller boş metin dosyası olarak iner. |
| Blender | 5.2 | Yalnızca karakterleri yeniden üretmek için gerekir. |

## İlk kurulum

```powershell
git lfs install
git clone https://github.com/kutayxcool/okey101-game.git
```

1. Unity Hub → **Add → Add project from disk** → klonlanan klasörü seçin, sürüm 6000.6.7f1.
2. Proje açılınca menüden **Okey → Kurulum** çalıştırın. URP ayarlarını, malzemeleri, prefabları, karakterleri ve `Main` sahnesini üretir. Girdi ayarı değiştiyse Unity yeniden başlatmanızı ister.
3. `Assets/Scenes/Main.unity` sahnesini açıp **Play**'e basın, ya da **Okey → Windows Derle** ile `Builds/Windows/Kiraathane.exe` üretin.

## Oynamak

- **Oyun Kur**: Bekleme odasında senin yerel IP adreslerin görünür. Arkadaşların bunlardan birini kullanır. **Başlat** deyince boş koltuklara bot oturur.
- **Oyuna Bağlan**: Kurucunun IP adresi ve port (varsayılan 7777). Windows Güvenlik Duvarı izin isterse "Özel ağ" için izin verin.
- Kontroller: fareyle bak, ortadaki nokta neyi gösteriyorsa sol tık alır, sağ tık bırakır. Ctrl+sol tık çoklu seçim. Ortaya sağ tık seçili taşları per olarak açar. E çay/sigara alır-bırakır, B basılı tutunca içer. Tab puan tablosu, Esc menü. El bitince herkes K'ye basar. Ayrıntı: SPEC "İstemci" bölümü.

## Birlikte çalışma düzeni

- `main` her zaman derlenen ve testleri geçen sürümdür. Doğrudan `main`'e itmeyin.
- Her iş için dal açın: `git switch -c ozellik/kisa-ad`. Bitince GitHub'da pull request açın, diğer kişi bakıp birleştirir.
- Pull request'ten önce Unity kapalıyken depo kökünde şunu çalıştırın. Kurulum, testler, Windows derlemesi ve iki oyunculu yerel deneme sırayla çalışır:

  ```powershell
  .\Tools\Verify-Lan.ps1
  ```

  Ya da Unity içinde **Window → General → Test Runner → EditMode → Run All**.
- Kural, ağ mesajı, kontrol veya klasör yapısı değiştiyse `docs/SPEC.md`'yi aynı pull request'te güncelleyin.
- **Çakışmayı önlemek için:**
  - Sahne (`Main.unity`) neredeyse boştur; oda, masa ve karakterler koddan kurulur. Sahneye elle nesne eklemeyin, kodla ekleyin.
  - `Assets/Art/` klasörü `Okey → Kurulum` ile üretilir; elle düzenlemeyin, üreten editör betiğini (`Assets/Scripts/Editor/`) değiştirin.
  - Aynı anda aynı dosyada çalışmamak için kimin neyle uğraştığını önceden konuşun (örneğin biri `Core/` kuralları, diğeri `Game/` görselleri).
- Yeni model veya doku eklerken: yalnızca lisansı uygun (tercihen CC0) varlık kullanın, `Assets/ThirdParty/` altına koyun ve `CREDITS.md`'ye yazın. `.fbx/.png/.jpg/...` dosyaları otomatik olarak LFS'e gider (`.gitattributes`).

## Klasörler

| Klasör | İçerik |
|---|---|
| `Assets/Scripts/Core/` | Saf C# okey kuralları, puanlama, bot YZ. Unity'den bağımsız. |
| `Assets/Scripts/Game/` | Ağ (Netcode), masa ve oda kurulumu, karakterler, eşyalar, girdi, arayüz. |
| `Assets/Scripts/Editor/` | `Okey → Kurulum` ve `Okey → Windows Derle` menüleri. |
| `Assets/Tests/` | EditMode testleri (Core kuralları ve oyun katmanı). |
| `Assets/ThirdParty/` | Poly Haven modelleri/dokuları, Blender'da üretilmiş karakterler (LFS). |
| `Assets/Art/` | Üretilen malzemeler ve prefablar (elle düzenlemeyin). |
| `Tools/` | `Verify-Lan.ps1` doğrulama betiği, `Blender/` karakter üretici. |
| `docs/SPEC.md` | Kurallar ve mimari sözleşmesi. |

Bilinen eksikler ve sıradaki işler SPEC'in son bölümündedir.
