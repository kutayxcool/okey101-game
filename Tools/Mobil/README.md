# Mobil oyunların görselleri ve sesleri

`Assets/Resources/Mobil` altındaki her resim ve ses bu klasördeki betiklerle sıfırdan üretilir; dışarıdan dosya alınmaz.

- `kit.py`: modelleme takımı. Şekiller numpy ile uzaklık alanı olarak kurulur, OpenVDB ile ağa çevrilir, Blender 5.2'de Cycles ile çizilir.
- `g0.py` … `g11.py`, `g24.py` … `g30.py`, `g34.py` … `g70.py`: slotların simgeleri (sayı, oyunun numarasıdır). `viking.py`: dört hücrelik dev vikingin dilimleri. `bg*.py`, `duvar.py`, `zemin*.py`: arka planlar. `app.py`: telefon uygulama simgeleri. `el.py`: telefonu tutan el ve tuşlu telefon. `krup.py`: krupiyeler. `q.py`, `q2.py`, `q3.py`, `para.py`, `ates.py`: hızlı oyunların parçaları.
- `ortak.py`: üçüncü paketin ortak parçaları (kartlar, yüzler, küpler). `bg5.py`: o paketin on iki arka planı. `bg6.py`: dördüncü paketin, `bg7.py`: seçmeli oyunların, `bg8.py`: düşen ve büyüyen oyunların altışar, `bg9.py`: 64–70 arası oyunların yedi arka planı. `logosec.py`: seçmeli oyunların, `logodus.py`: düşen ve büyüyen oyunların, `logopara.py`: 64–70 arası oyunların adları. `uyg.py`: uygulamanın sandığı, kupası ve hilali (`tasi.py u`). `renk.py`: simgelerin baskın rengini `SlotLook.Tints` için yazar.
- `logo*.py`, `rakam.py`, `cerceve.py`, `kart.py`, `harita.py`, `sayfa.py`: PIL ile çizilen yazılar, rakamlar, çerçeveler, kartlar, şehir haritası ve simge sayfaları.
- `uyg.py`, `app.py`: uygulamanın sandığı, kupası ve telefonun uygulama simgeleri. `rozet.py`: kariyer defterinin madalyaları ve yetenek simgeleri.
- `ses.py`: bütün sesler ve arka plan ezgileri (numpy ve scipy).
- `ses2.py`: efektlerin ek sesleri (kalp atışı, havai fişek, rüzgâr, jeton).
- `ses3.py`: ikinci oyun paketinin ezgileri (deniz, kuzey, uzay, ejder, yarış) ve efektleri.
- `ses4.py`: üçüncü paketin ezgileri (İrlanda, yılbaşı, fiesta, gizem, ada) ve efektleri.
- `ses5.py`: dördüncü paketin ezgileri (kurtlu gece, yıldız sarayı) ve uluma.
- `ses6.py`: seçmeli oyunların ezgileri (gece konağı, savana) ve kanat sesi.
- `ses7.py`: düşen ve büyüyen oyunların ezgileri (çiftlik, neon).
- `ses8.py`: 64–70 arası oyunların ezgileri (tren, masal, soygun) ve sesleri (tren düdüğü, tıslama, vızıltı, kasa kapısı).
- `tasi.py`: bitmiş dosyaları `Assets/Resources/Mobil` altına taşır (depo kökünden çalıştırılır).

Blender betikleri: `blender -b -P Tools/Mobil/g0.py -- <tam yol verilmiş çıktı klasörü> [parça adları]`. Çıktı klasörünü tam yolla verin: Blender göreli yolu sürücünün köküne yazar.
