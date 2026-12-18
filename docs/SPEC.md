# Okey 101 Kahvehane — Tasarım Belgesi (tek doğru kaynak)

İki kişilik ekip GitHub üzerinden geliştirir (https://github.com/kutayxcool/okey101-game). Bu belge kuralların ve mimarinin ortak sözleşmesidir: kural, ağ mesajı, kontrol veya klasör yapısını değiştiren kişi bu belgeyi **aynı pull request içinde** günceller. Kurulum ve günlük çalışma düzeni için kökteki `README.md` dosyasına bakın.

## Teknoloji
- Unity 6000.6.7f1, URP (Universal Render Pipeline), Windows Standalone hedef.
- Ağ: Netcode for GameObjects 2.13.3 + Unity Transport (doğrudan IP, LAN). Relay/lobi servisi YOK.
- Girdi: Input System 1.20.1.
- Oda modelleri ve dokuları `Assets/ThirdParty/PolyHaven` altındaki CC0 kaynaklardan alınır (bkz. `Assets/ThirdParty/CREDITS.md`). Editör kurulumu URP malzemelerini, prefabları ve `RoomArt` kataloğunu `Assets/Art` altında üretir. Eksik varlıklar için mevcut basit şekiller kullanılır. Taşlar ve sesler kodla üretilir.
- Kod klasörleri ve assembly tanımları:
  - `Assets/Scripts/Core/` (`Okey.Core.asmdef`, `noEngineReferences: true`): saf C# — taşlar, deste, kurallar, per doğrulama, puanlama, oyun durum makinesi, bot YZ. Unity'ye bağımlı değil; birim testlenebilir.
  - `Assets/Scripts/Game/` (`Okey.Game.asmdef`): Netcode ağ katmanı, sahne, karakterler, etkileşim, UI.
  - `Assets/Scripts/Editor/` (`Okey.Editor.asmdef`): `ProjectSetup` (menü `Okey/Kurulum`), `ArtSetup` (malzeme/prefab/`RoomArt` kataloğu), `CharacterSetup` (karakter FBX içe aktarımı), `BuildTools` (`Okey/Windows Derle`).
  - `Assets/Tests/EditMode/` (`Okey.Tests.EditMode.asmdef`): Core için NUnit testleri. `Assets/Tests/GameEditMode/` (`Okey.Tests.Game.asmdef`): ağ maçı, eşya senkronu ve IK testleri.
  - `Assets/Art/` (üretilir): malzemeler, prefablar, `RoomArt.asset`. Elle düzenlemeyin; `Okey/Kurulum` yeniden üretir.
  - `Assets/ThirdParty/`: dışarıdan gelen veya Blender'da üretilen modeller/dokular (Git LFS). Kaynak ve lisans `CREDITS.md`'de.
  - `Tools/Blender/`: karakter üretici betikler. `Tools/Verify-Lan.ps1`: uçtan uca doğrulama.
- Tek sahne: `Assets/Scenes/Main.unity`. İçinde yalnızca Bootstrap (NetworkManager + UnityTransport + Bootstrap) vardır; oda, masa, karakterler ve arayüz çalışma anında koddan kurulur. Böylece sahne YAML çakışması neredeyse olmaz. Sahneye elle nesne eklemeyin; yeni şeyleri koddan (`Table/Room.cs`, `Table/RoomArt.cs`) kurun.

## Ağ modeli
- Host-otoriter: "Oyun Kur" diyen oyuncu NGO Host olur (sunucu+istemci). Tüm oyun durumu (`Okey.Core.GameState`) yalnızca host'ta tutulur ve değiştirilir.
- **Oyun Kur**: port (varsayılan 7777) ile Host başlatılır. Ekranda arkadaşlara verilecek LAN IPv4 adres(ler)i gösterilir. Bekleme odasında oyuncular listelenir; host "Başlat" deyince boş koltuklar botla dolar.
- **Oyuna Bağlan**: IP (+port) girilir → NGO Client. En fazla 4 insan.
- Oyun başladıktan sonra kopan insanın koltuğunu bot devralır; aynı isimle tekrar bağlanan koltuğu geri alır.
- İstemci → host: ServerRpc/Rpc ile niyetler: `Pick(tileId)`, `DrawStack()`, `TakeDiscard()`, `Drop(target)` (target: ıstaka satır/sütun | atık | per id), `Select(tileIds)`, `OpenMelds(groups)`, `MoveRack(tileId,row,col)`, `Prop(grab/release/use, item)`, `Look(yaw,pitch)` (≤10 Hz), `ConfirmEnd()`.
- Host → istemci: oyuncuya özel filtrelenmiş durum (kendi taşlarının yüzü; diğerlerinin yalnızca sayısı/yuvası, yüzü kapalı; deste yalnızca sayı; atıklar, perler, gösterge açık) + animasyon event'leri (`draw`, `takeDiscard`, `discard`, `pick`, `drop`, `open`, `addToMeld`, `prop`, `deal`, `handEnd`, `error`). Elde tutulan (held) taşı herkes görür, yüzünü yalnızca sahibi.
- Gizli bilgi sızmasın: başka oyuncunun taş yüzleri istemciye hiç gönderilmez (ClientRpc hedefli gönderim).

## Okey 101 kuralları (sunucu uygular)
- 106 taş: 4 renk (kirmizi, sari, mavi, siyah) × 1–13 × 2 adet + 2 sahte okey.
- Koltuklar 0–3, saat yönünün TERSİNE oynanır (bir oyuncunun "sağındaki" = sıradaki oyuncu, `(seat+1)%4`). Oyuncu taşını sağındakine atar; soldakinin (`(seat+3)%4`) attığını alabilir.
- Dağıtıcı rastgele seçilir (sonraki ellerde bir sağa kayar). Dağıtımı sunucu yapar. Gösterge rastgele açılır; okey = göstergenin aynı renkli bir üstü (13 → 1). Sahte okey, okey taşının değerini (renk+sayı) temsil eder. Okey taşı joker'dir.
- Dağıtıcının sağındaki oyuncu 22, diğerleri 21 taş alır. 22'li oyuncu çekmeden bir taş atarak başlar.
- Sıra: (1) ortadan çek VEYA soldakinin son atığını al, (2) isteğe bağlı el aç / işle, (3) bir taş at. Atılmadan sıra geçmez.
- Soldakinin atığını alan oyuncu, el açmamışsa bu taşla aynı tur içinde elini açmak zorundadır; açmışsa taşı aynı tur içinde bir pere/işlemeye kullanmak zorundadır. Kullanmadan atmaya çalışırsa: Sıkı modda ilk denemede atış reddedilir ve +101 ceza yazılır; oyuncu taşı yine de kullanamıyorsa ikinci denemede atışa izin verilir (oyun kilitlenmesin diye; ceza bir kez yazılır). Serbest modda yalnızca uyarı verilir.
- Perler: seri (aynı renk ardışık ≥3, 12-13-1 geçerli, 13-1-2 geçersiz) veya grup (aynı sayı, farklı renk, 3–4 taş). Okey herhangi bir taşın yerine geçer.
- El açma: Elindeki perlerin taş değerleri toplamı ≥ 101 (1 = 1 puan; okey yerine koyduğu taşın değerini alır). Alternatif: 5 çift (aynı renk aynı sayı; okey eşleşir) ile çift açma. Çiftten açan oyuncu sonra yalnızca çift işleyebilir/atabilir; başka oyuncu çiftle açmışsa, açmış diğer oyuncular ortaya çift ekleyebilir.
- Açan oyuncu sonraki turlarda masadaki herhangi bir pere (kendisinin veya başkasının) uygun taş işleyebilir; per üzerinde okey varsa ve oyuncu okeyin temsil ettiği gerçek taşı koyarsa okeyi alabilir (okey değiştirme).
- Açmamış oyuncu işleme yapamaz.
- Atılan taş, sonraki oyuncunun açılmış bir perine işlenebilecek durumdaysa (işler taş atma) atan oyuncuya +101 ceza. Okey atmak +101 ceza.
- El biter: (a) bir oyuncunun elinde taş kalmaz (son taşı atarak biter), veya (b) deste biter ve sıradaki oyuncu çekemez.
- El bitince oyun `handEnd` durumuna geçer; herkes K'ye basana kadar puanlar "geçici" gösterilir. Tüm insan oyuncular K'ye basınca (botlar otomatik onaylar) puanlar kesinleşir, yeni el için "Yeni El" (host) veya 10 sn sonra otomatik.
- Puanlama (düşük iyi): biten oyuncu −101 (okey atarak biterse −202, elden — hiç işlemeden tek seferde — biterse −202). Açmamış oyuncu +202. Açmış oyuncu: elinde kalan taşların toplamı (okey = 101). Çiftten açan oyuncunun cezaları ×2. Biten oyuncu çiftten açtıysa diğerlerinin cezaları ×2. Deste biterse kimse −101 almaz, herkes kalan cezasını yazar.
- Ayarlardan "Kural Denetimi: Sıkı / Serbest". Serbest modda sunucu geçersiz per/açmayı reddetmez, sadece uyarı event'i yollar (hileye açık, sonu K oylamasıyla onaylanır).

## Bot YZ (Assets/Scripts/Core/Bot)
- Saf fonksiyonlar: `planHand(tiles, okeyInfo)` → en yüksek puanlı per kombinasyonu (seri+grup, okey yerleştirme dahil; geri izlemeli arama, makul sürede), `bestPairs`, `chooseDiscard(state, seat)`, `shouldTakeDiscard`, `findLayoffs` (işleme).
- Atış seçimi: perlere katkısı olmayan, bir sonraki oyuncuya işlemeyen, sağdakinin işine yaramayacak taşı at (atık geçmişi gözlenir). Okeyi asla atma.
- 101'e ulaşınca açar (zorluk "kolay"da eşik daha geç, "zor"da çift açmayı da değerlendirir). Açtıktan sonra işler, elini bitirmeye çalışır.
- İnsan gibi görünmesi için hamle başına 0.8–2.0 sn gecikme ve aynı ağ event'lerini üretir (taş alma, elde tutma, atma). Arada çay/sigara içer.
- El sonunda K'yi otomatik onaylar.

## İstemci (Unity)
- Menü (UI Toolkit veya uGUI, koddan kurulabilir): **Oyun Kur**, **Oyuna Bağlan**, **Ayarlar**. Ayarlar PlayerPrefs'te: oyuncu adı, karakter (4 seçenek), fare hassasiyeti, ses seviyesi, grafik kalitesi, bot zorluğu (host), kural denetimi Sıkı/Serbest (host).
- Sahne: loş kahvehane (sıcak sarı ışık, duvarlar, birkaç masa/sandalye dekor); ortada kare yeşil çuhalı okey masası, 4 sandalye. Her oyuncunun önünde ahşap ıstaka (2 sıra × 15 yuva). Ortada deste ve gösterge. Her oyuncunun sağında atık yeri. Ortada açılmış perler, sahibine göre hizalı.
- Taşlar yuvarlatılmış, hafif parlak ve fildişi rengindedir. Ön yüzde renkli sayı, sahte okeyde yonca bulunur. Başkalarının ıstakasındaki taşlar bize arkası dönük.
- Kamera oturan oyuncunun göz hizasındadır. Fare sürekli bakışı yönlendirir. Yatay sınır ±110°, dikey sınır −80°..+35°. Aşağı bakınca kendi gövde ve bacakları görünür. Kafa yönü diğerlerine iletilir. Ortadaki noktanın hedefi vurgulanır.
- Düşük kalitede gölgeler, ekran efektleri ve kenar yumuşatma kapalıdır. Orta kalitede yumuşak gölgeler, ACES, hafif parlama, sıcak renk ayarı ve köşe karartması açılır. Yüksek kalite ayrıca SSAO kullanır. Orta ve yüksek kalitede MSAA 4x veya FXAA seçilebilir.
- 4 karakter, sıra = ayarlardaki karakter 1–4: (1) Amca: kasketli, bıyıklı, yelekli; (2) Emekli: göbekli, kır saçlı, gözlüklü, ekose ceketli; (3) Genç: eşofmanlı, kirli sakallı; (4) Abi: kel, deri ceketli. Riglenmiş FBX'ler `Assets/ThirdParty/Characters/<Ad>/` içindedir ve `Tools/Blender/make_characters.py` ile Blender 5.2'de üretilir (bkz. `Tools/Blender/README.md`). Unity'de animasyon klibi yoktur: `Characters/SeatedFigure.cs` kemikleri oturur poza koyar, baş senkronlanan bakışı izler, kollar `Characters/TwoBoneIK.cs` ile hedefe uzanır (taş, deste, atık, çay, sigara, ağız). Karakter bulunamazsa eski basit gövde (`PlayerFigure`) kullanılır.
- Ölçek notu: masa gerçekte olduğundan büyüktür (2,56 m, çuha 0,753 m yükseklikte). Karakterler `SeatedFigure.BodyScale = 1.18` ile büyütülür, birinci şahıs kamera `Board.CameraLift` kadar yukarıdadır. Masayı küçültmek isterseniz bu iki değeri birlikte ayarlayın.
- Her oyuncunun sol yanında küçük sehpa: ince belli cam bardakta çay (tabaklı), küllük, sigara (yanık ucu parlar, duman partikülü).
- E yalnızca ekranın ortasında hedeflenen sehpa nesnesini alır veya eldeki nesneyi bırakır. B basılıyken eldeki nesne ağza gider. Herkes görür.
- Sol tık, merkezdeki taşı alır. El hedefe süzülür ve diğerleri görür. Sağ tık taşı ıstaka yuvasına, sağdaki atık yerine veya ortadaki pere bırakır. Deste veya soldaki atık üzerine sol tık çekme veya alma işlemi yapar.
- Ctrl+sol tık: çoklu seçim (taşlar hafif kalkar, vurgulu). Seçim varken masa ortasına sağ tık → seçilenleri perlere ayırıp `OpenMelds`. Seçim varken ıstakaya sağ tık → seçilenleri o yuvadan itibaren yerleştir.
- HUD: sıra kimde, kalan deste, gösterge/okey, ıstakadaki perlerin anlık puanı ("Açmaya: 87/101"), skor tablosu (Tab), uyarılar, el sonu "Onaylamak için K" + kim onayladı.

## LAN sürümünü çalıştırma ve doğrulama

- Unity 6000.6.7f1 içinde `Okey/Kurulum` tek sahne olarak `Assets/Scenes/Main.unity` dosyasını oluşturur. Sahnedeki Bootstrap, sunucu açılırken `Assets/Settings/Session.prefab` nesnesini ağda oluşturur. Oyun ve menü aynı sahnede çalışır. Girdi ayarı değişmişse editörü yeniden başlatın.
- İlk oyuncu **Oyun Kur** ile port seçer. Diğer oyuncular **Oyuna Bağlan** ile kurucunun bekleme odasında görünen yerel IPv4 adresini ve aynı portu girer. Varsayılan port UDP 7777. Aynı makinede adres `127.0.0.1`. Her oyuncuya farklı ad verin. Koltuk geri alma yalnızca ada dayanır, bu yüzden güvenilen yerel ağda oynayın.
- Kurucu **Başlat** düğmesine bastığında boş yerleri botlar doldurur. Boşluk tuşu kamerayı ortalar. Shift + sağ tık, eldeki taşı perdeki okeyle değiştirmeyi dener. Çay seviyesi azalır ve bardak bırakılınca yenilenir. Esc menüyü açar, Tab basılıyken puan tablosu görünür. İki durumda da fare serbest kalır. Tab bırakıldıktan veya el sonu tablosu kapandıktan sonra oyun alanına tıklayarak bakışa dönülür. **Masadan Ayrıl** ile çıkılır. Kurucu ayrılırsa oturum kapanır.
- `Okey/Windows Derle` çıktısı `Builds/Windows/Okey101.exe`. Editör kapalıyken proje kökünden PowerShell ile `.\Tools\Verify-Lan.ps1` çalıştırıldığında kurulum, EditMode testleri, Windows derlemesi ve iki oyunculu yerel deneme sırayla yürütülür. Günlükler `Logs/` altında tutulur.
- Komut satırında kurucu için `-okeyHost -name A -okeyAutoStart`, ikinci oyuncu için `-okeyJoin 127.0.0.1 -name B` kullanılır. İsteğe bağlı `-okeyPort 7777` iki tarafta aynı olmalıdır. `-okeyAutoStart` iki insan bağlanınca başlatır. İki tarafta da `-okeySmoke` açıksa oyuncular normal RPC yoluyla otomatik hamle yapar ve dördüncü atıştan sonra çıkar. `-batchmode -nographics` ile görüntüsüz denemede `-okeySceneTest` eklenirse masa ve arayüz nesneleri de oluşturulur.

## Bilinen eksikler ve sıradaki işler
- Tam bir el, gerçek oyuncularla baştan sona elle denenmedi; şimdiye kadar otomatik testler (40 EditMode), iki kopyalı LAN denemesi ve ekran görüntüleriyle doğrulandı.
- Emekli karakterinin omuzları hâlâ biraz kabarık; diğer karakterlerin kıyafet hatları da yumuşatılabilir (`Tools/Blender/tailoring.py`).
- Tespih (Abi) yeni karakterde yok; istenirse sol ele bağlı ayrı bir nesne olarak eklenebilir.
- MakeHuman/MPFB2 ile daha gerçekçi karakter yolu yazıldı ama denenmedi (`--source mpfb`).
- Masa gerçek bir okey masasından büyük; küçültmek tüm `Board`/`Room` koordinatlarının birlikte ölçeklenmesini gerektirir.
- Ses yalnızca kodla üretilen taş tıkırtısından ibaret; ortam sesi (kahvehane uğultusu, çay kaşığı) yok.
- Koltuk geri alma yalnızca oyuncu adına dayanır; yalnızca güvenilen yerel ağda oynayın.
