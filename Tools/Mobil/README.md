# Mobil oyunların görselleri ve sesleri

`Assets/Resources/Mobil` altındaki her resim ve ses bu klasördeki betiklerle sıfırdan üretilir; dışarıdan dosya alınmaz.

- `kit.py`: modelleme takımı. Şekiller numpy ile uzaklık alanı olarak kurulur, OpenVDB ile ağa çevrilir, Blender 5.2'de Cycles ile çizilir.
- `g0.py` … `g11.py`: on iki slotun simgeleri. `bg*.py`, `duvar.py`, `zemin.py`: arka planlar. `app.py`: telefon uygulama simgeleri. `el.py`: telefonu tutan el ve tuşlu telefon. `krup.py`: krupiyeler. `q.py`, `q2.py`, `para.py`, `ates.py`: hızlı oyunların parçaları.
- `logo*.py`, `rakam.py`, `cerceve.py`, `kart.py`, `harita.py`, `sayfa.py`: PIL ile çizilen yazılar, rakamlar, çerçeveler, kartlar, şehir haritası ve simge sayfaları.
- `ses.py`: bütün sesler ve arka plan ezgileri (numpy ve scipy).
- `ses2.py`: efektlerin ek sesleri (kalp atışı, havai fişek, rüzgâr, jeton).
- `tasi.py`: bitmiş dosyaları `Assets/Resources/Mobil` altına taşır (depo kökünden çalıştırılır).

Blender betikleri: `blender -b -P Tools/Mobil/g0.py -- <tam yol verilmiş çıktı klasörü> [parça adları]`. Çıktı klasörünü tam yolla verin: Blender göreli yolu sürücünün köküne yazar.
