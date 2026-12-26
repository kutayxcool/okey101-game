# Yapay zekâ ajanları için proje talimatları (Gemini, Claude, Codex)

Bu dosya, bu projede çalışan bir kod ajanının her oturumun başında okuması içindir. İnsanlar için başlangıç: `README.md`. Kurallar ve mimari: `docs/SPEC.md` (tek doğru kaynak; önce onu oku).

## Proje özeti
- Unity **6000.6.7f1**, URP 17.6, Netcode for GameObjects 2.13.3 (LAN, doğrudan IP), Input System 1.20.1. Hedef: Windows.
- Birinci şahıs kahvehane okey 101 simülatörü; 4 koltuk, eksik oyuncu yerine bot.
- Kullanıcı ile **Türkçe** konuş. Oyundaki tüm metinler Türkçe. Kod tanımlayıcıları İngilizce olabilir.

## Mimari kuralları (bozma)
- `Assets/Scripts/Core/` saf C#'tır (`noEngineReferences: true`). İçine `UnityEngine` referansı ekleme. Okey kuralları, puanlama, bot YZ buradadır ve birim testlidir.
- Host otoriterdir: oyun durumu (`Okey.Core.GameState`) yalnızca host'ta değişir. İstemciler yalnızca niyet (RPC) gönderir. Başka oyuncunun taş yüzlerini istemciye asla gönderme.
- Tek sahne `Assets/Scenes/Main.unity` neredeyse boştur; oda, masa, karakterler ve arayüz çalışma anında koddan kurulur (`Assets/Scripts/Game/Table/Room.cs`, `RoomArt.cs`, `Board.cs`, `UI/Interface.cs`).
- **`.unity`, `.prefab`, `.mat`, `.asset` YAML dosyalarını elle yazma veya düzenleme.** Bunları `Assets/Scripts/Editor/` içindeki editör betikleri (`ProjectSetup`, `ArtSetup`, `CharacterSetup`) üretir. Değişiklik gerekiyorsa betiği değiştir ve kurulumu yeniden çalıştır.
- `Assets/Art/` üretilen klasördür. `Assets/ThirdParty/` dış/üretilmiş varlıklardır (Git LFS); yeni varlık eklersen lisansını (tercihen CC0) `Assets/ThirdParty/CREDITS.md`'ye yaz.
- Kural, ağ mesajı, kontrol veya klasör yapısını değiştirirsen `docs/SPEC.md`'yi aynı değişiklikte güncelle.
- `Packages/manifest.json`'a gerekmedikçe paket ekleme; eklersen nedenini SPEC'e yaz.

## Komutlar (Windows, PowerShell, depo kökünden)
Unity editörü bu projeyi açıkken toplu (batch) komutlar çalışmaz ("proje kilitli"). Önce editörü kapat.

```powershell
$U = "C:\Program Files\Unity\Hub\Editor\6000.6.7f1\Editor\Unity.exe"
$P = (Get-Location).Path
# Kurulum: URP, malzemeler, prefablar, karakterler, Main sahnesi
& $U -batchmode -quit -projectPath $P -executeMethod Okey.EditorTools.ProjectSetup.Run -logFile "$P\Logs\setup.log"
# EditMode testleri (-quit KULLANMA)
& $U -batchmode -projectPath $P -runTests -testPlatform EditMode -testResults "$P\Logs\editmode-results.xml" -logFile "$P\Logs\tests.log"
# Windows derlemesi -> Builds\Windows\Kiraathane.exe
& $U -batchmode -quit -projectPath $P -executeMethod Okey.EditorTools.BuildTools.BuildWindows -logFile "$P\Logs\build.log"
# Hepsi + iki kopyalı LAN denemesi
.\Tools\Verify-Lan.ps1
```

- Başarı ölçütleri: kurulum günlüğünde `OKEY kurulum tamamlandı`, `error CS` yok; test XML'inde `failed="0"` (şu an 40 test); derleme günlüğünde `OKEY Windows Succeeded errors=0`.
- Komutlar uzun sürer (kurulum/derleme birkaç dakika). Zaman aşımını en az 15–25 dakika tut.
- İki kopyalı yerel deneme argümanları: kurucu `-okeyHost -okeyAutoStart -name A`, katılan `-okeyJoin 127.0.0.1 -name B`. `-okeyAutoStart` en az 2 insan bağlanınca başlatır. Görüntüsüz: `-batchmode -nographics -okeySmoke -okeySceneTest`. Günlükte `OKEY ` ile başlayan satırlara bak. `-okey…` seçenekleriyle açılan oyun hoparlörden ses çıkarmaz; ses dinlenecekse `-okeySesli` eklenir.

## Bilinen tuzaklar
- Kum havuzlu (sandbox) ajanlarda Unity lisans servisine bağlanılamayabilir ("Licensing initialization failed"). O zaman Unity toplu komutları çalışmaz; kullanıcıdan komutu kendi terminalinde çalıştırmasını iste. Testleri Unity dışında Mono ile koşturmak `mono.exe` çökme penceresi açabilir; tercih etme.
- Masa gerçekte olduğundan büyüktür (2,56 m). Karakterler `SeatedFigure.BodyScale` ile büyütülür, kamera `Board.CameraLift` ile yükseltilir; birini değiştirirsen diğerini de kontrol et.
- Karakterlerde animasyon klibi yok; oturma pozu ve kollar koddan (`Characters/SeatedFigure.cs`, `TwoBoneIK.cs`). Karakter modelleri `Tools/Blender/cizgi/karakterler.py` ile Blender 5.2'de üretilir (`Tools/Blender/README.md`).
- `Builds/`, `Library/`, `Logs/`, `Tools/Blender/out/` Git'e girmez.

## Git ve iş akışı
- `main` her zaman derlenen ve testleri geçen sürümdür. İş için dal aç (`ozellik/kisa-ad`), bitince pull request. Kullanıcı açıkça istemedikçe `main`'e doğrudan itme, force push yapma.
- İki kişi (kullanıcı ve arkadaşı) aynı depoda çalışır; kullanıcının onayı olmadan başkasının dalını silme veya geçmişini yeniden yazma.
- Commit etmeden önce testleri çalıştır. Gizli anahtar veya kişisel bilgi commit etme.

## Sıradaki işler
`docs/SPEC.md` → "Bilinen eksikler ve sıradaki işler" bölümüne bak. En önemlisi: tam bir eli gerçek oyuncularla baştan sona deneyip kontrollerde çıkan hataları düzeltmek.
