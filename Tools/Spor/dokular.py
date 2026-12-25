"""Bilardo toplarının, dart tahtasının ve salon afişlerinin kaplamaları.

Çalıştırma: python Tools/Spor/dokular.py  (Pillow ve numpy ister; Assets/Resources/Spor'a yazar)
Bütün çizimler bu dosyada hesaplanır; yazılar Windows'un Arial/Georgia yazı tipleriyle basılır.
"""
import math, pathlib, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

OUT = pathlib.Path(__file__).resolve().parents[2] / "Assets/Resources/Spor"
F = "C:/Windows/Fonts/"
rng = np.random.default_rng(147)


def font(name, size):
    return ImageFont.truetype(F + name, size)


# ---------- Toplar: enlem-boylam açılımı 512x256 ----------
COLORS = ["#f3efe2", "#f2b417", "#1d4fb0", "#d3202a", "#5a2a86", "#ef6a1b", "#0f7a44", "#7d1f2b", "#17171a"]


def ball(n, plain=None, dots=None):
    k = 4
    w, h = 512 * k, 256 * k
    ivory = "#f3efe2"
    base = plain or (COLORS[n] if n <= 8 else ivory)
    im = Image.new("RGB", (w, h), base)
    d = ImageDraw.Draw(im)
    if n > 8:
        d.rectangle([0, h * .315, w, h * .685], fill=COLORS[n - 8])
    if n > 0 and not plain:
        r = h * .135
        for cx in (w * .25, w * .75):
            d.ellipse([cx - r, h / 2 - r, cx + r, h / 2 + r], fill=ivory)
            f = font("arialbd.ttf", int(h * .165))
            box = d.textbbox((0, 0), str(n), font=f)
            d.text((cx - (box[0] + box[2]) / 2, h / 2 - (box[1] + box[3]) / 2), str(n), font=f, fill="#141414")
            if n in (6, 9):
                d.rectangle([cx - h * .045, h / 2 + h * .083, cx + h * .045, h / 2 + h * .096], fill="#141414")
    if dots:
        # Falso görünsün diye altı küçük nokta: dört yanda ve kutuplarda.
        r = h * .038
        for u in (0, .25, .5, .75, 1):
            d.ellipse([w * u - r, h / 2 - r, w * u + r, h / 2 + r], fill=dots)
        d.rectangle([0, 0, w, h * .034], fill=dots)
        d.rectangle([0, h * .966, w, h], fill=dots)
    return im.resize((512, 256), Image.LANCZOS)


# ---------- Dart tahtası ----------
ORDER = [20, 1, 18, 4, 13, 6, 10, 15, 2, 17, 3, 19, 7, 16, 8, 11, 14, 9, 12, 5]
EDGE = 225.5


def board(size=2048):
    k = 2
    n = size * k
    y, x = np.mgrid[0:n, 0:n].astype(np.float32)
    x = (x + .5) / n * 2 * EDGE - EDGE
    y = EDGE - (y + .5) / n * 2 * EDGE
    r = np.hypot(x, y)
    a = (np.degrees(np.arctan2(x, y)) + 369) % 360
    odd = (a // 18).astype(int) % 2 == 0
    black, cream = np.array([.105, .098, .094]), np.array([.87, .79, .62])
    red, green = np.array([.70, .085, .085]), np.array([.035, .37, .185])
    rgb = np.where(odd[..., None], black, cream)
    ring = ((r >= 96) & (r <= 108)) | ((r >= 158) & (r <= 170))
    rgb = np.where(ring[..., None], np.where(odd[..., None], red, green), rgb)
    rgb = np.where((r <= 17)[..., None], green, rgb)
    rgb = np.where((r <= 7.5)[..., None], red, rgb)
    rgb = np.where((r > 170)[..., None], np.array([.062, .060, .060]), rgb)
    # Sisal lifi: ince, yönsüz benek; ok deliklerinden aşınan yerler biraz koyu.
    fibre = Image.fromarray(np.clip(rng.normal(128, 50, (n // 2, n // 2)), 0, 255).astype(np.uint8))
    fibre = np.asarray(fibre.filter(ImageFilter.GaussianBlur(1.1)).resize((n, n), Image.BICUBIC)).astype(np.float32)
    fibre = (fibre - fibre.mean()) / fibre.std()
    rgb = rgb * (1 + .055 * fibre[..., None])
    worn = np.zeros((n, n), np.float32)
    for (deg, rad, s, g) in [(0, 102, 15, .20), (0, 130, 26, .10), (198, 102, 13, .14), (180, 102, 12, .10), (0, 0, 13, .12), (108 + 18 * 7, 164, 10, .10)]:
        px, py = math.sin(math.radians(deg)) * rad, math.cos(math.radians(deg)) * rad
        worn += g * np.exp(-((x - px) ** 2 + (y - py) ** 2) / (2 * s * s))
    holes = (rng.random((n // 6, n // 6)) < .06 * np.asarray(Image.fromarray(worn).resize((n // 6, n // 6)))).astype(np.float32)
    holes = np.asarray(Image.fromarray(holes).resize((n, n), Image.BILINEAR))
    rgb = rgb * (1 - .35 * worn[..., None]) * (1 - .55 * np.clip(holes, 0, 1)[..., None])
    im = Image.fromarray((np.clip(rgb, 0, 1) * 255).astype(np.uint8))
    # Telin gölgesi (tel ayrıca örgü olarak kurulur).
    shade = Image.new("L", (n, n), 0)
    d = ImageDraw.Draw(shade)
    s = n / (2 * EDGE)
    c = n / 2
    for q in (7.5, 17, 96, 108, 158, 170):
        d.ellipse([c - q * s + 5, c - q * s + 7, c + q * s + 5, c + q * s + 7], outline=170, width=int(2.0 * s))
    for i in range(20):
        t = math.radians(i * 18 + 9)
        d.line([c + math.sin(t) * 17 * s + 5, c - math.cos(t) * 17 * s + 7, c + math.sin(t) * 170 * s + 5, c - math.cos(t) * 170 * s + 7], fill=170, width=int(1.8 * s))
    im = Image.composite(Image.new("RGB", (n, n), (8, 7, 6)), im, shade.filter(ImageFilter.GaussianBlur(5)))
    # Sayılar: beyaz tel sayılar, çift halkasının dışında; alttakiler de dik okunur.
    d = ImageDraw.Draw(im)
    f = font("bahnschrift.ttf", int(27 * s))
    for i, v in enumerate(ORDER):
        t = math.radians(i * 18)
        px, py = c + math.sin(t) * 196 * s, c - math.cos(t) * 196 * s
        tile = Image.new("L", (int(60 * s), int(60 * s)), 0)
        q = ImageDraw.Draw(tile)
        q.text((tile.width / 2, tile.height / 2), str(v), font=f, fill=255, anchor="mm")
        deg = i * 18
        tile = tile.rotate(-(deg if deg <= 90 or deg >= 270 else deg - 180), Image.BICUBIC)
        im.paste(Image.new("RGB", tile.size, (232, 232, 226)), (int(px - tile.width / 2), int(py - tile.height / 2)), tile)
    return im.resize((size, size), Image.LANCZOS)


# ---------- Afişler ----------
def icons():
    """Ekrandaki top simgeleri: 8x3 göz, her göz 96 piksel; ilk 16 bilardo, sonra üç bantın üç topu."""
    sheet = Image.new("RGBA", (96 * 8, 96 * 3), (0, 0, 0, 0))
    carom = [("#f4f0e4", "#c22a22"), ("#f0b51c", "#a3211d"), ("#c01f22", "#f1ead6")]
    for i in range(19):
        big = Image.new("RGBA", (384, 384), (0, 0, 0, 0))
        disc_ball(big, 192, 192, 180, i if i < 16 else 0, None if i < 16 else ball(0, *carom[i - 16]))
        sheet.paste(big.resize((96, 96), Image.LANCZOS), (i % 8 * 96, i // 8 * 96))
    return sheet


def paper(w, h, top, bottom):
    g = np.linspace(0, 1, h)[:, None, None]
    a = np.array(top) * (1 - g) + np.array(bottom) * g
    a = np.repeat(a, w, 1) + rng.normal(0, 3.2, (h, w, 1))
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))


def disc_ball(im, cx, cy, r, n, skin=None):
    """Afişteki top: küreye sarılmış açılım, ışığı sol üstte."""
    src = np.asarray((skin or ball(n)).convert("RGB")).astype(np.float32) / 255
    s = int(r * 2)
    y, x = np.mgrid[0:s, 0:s]
    x, y = (x + .5 - r) / r, (y + .5 - r) / r
    z = np.sqrt(np.clip(1 - x * x - y * y, 0, 1))
    inside = np.clip((1 - np.hypot(x, y)) * r, 0, 1)
    u = (.25 + np.arctan2(x, z) / (2 * math.pi)) % 1
    v = .5 + np.arcsin(np.clip(y, -1, 1)) / math.pi
    c = src[np.clip((v * 255).astype(int), 0, 255), np.clip((u * 511).astype(int), 0, 511)]
    light = np.clip(-.5 * x - .62 * y + .6 * z, 0, 1)
    spec = np.clip(1 - np.hypot(x + .36, y + .42) * 5.2, 0, 1) ** .7
    c = np.clip(c * (.25 + .85 * light[..., None]) + spec[..., None] * .85, 0, 1)
    im.paste(Image.fromarray((c * 255).astype(np.uint8)), (int(cx - r), int(cy - r)), Image.fromarray((inside * 255).astype(np.uint8)))


def poster_pool():
    w, h = 720, 1024
    im = paper(w, h, (14, 40, 78), (7, 16, 34))
    d = ImageDraw.Draw(im)
    for i in range(26):
        a = i * 2 * math.pi / 26
        d.polygon([(w / 2, 560), (w / 2 + 1300 * math.cos(a), 560 + 1300 * math.sin(a)), (w / 2 + 1300 * math.cos(a + .12), 560 + 1300 * math.sin(a + .12))], fill=(18, 52, 98))
    glow = Image.new("L", (w, h), 0)
    ImageDraw.Draw(glow).ellipse([110, 310, 610, 810], fill=120)
    im.paste(Image.new("RGB", (w, h), (52, 118, 190)), (0, 0), glow.filter(ImageFilter.GaussianBlur(70)))
    rows, r = [[1], [9, 2], [10, 8, 3], [11, 4, 12, 13], [5, 14, 6, 15, 7]], 57
    for i, row in enumerate(rows):
        for j, n in enumerate(row):
            disc_ball(im, w / 2 + (j - i / 2) * 2 * r, 360 + i * r * 1.74, r, n)
    d = ImageDraw.Draw(im)
    d.text((w / 2, 118), "SEKİZ TOP", font=font("impact.ttf", 128), fill=(255, 214, 92), anchor="mm")
    d.text((w / 2, 222), "HER PERŞEMBE TURNUVA", font=font("arialbd.ttf", 38), fill=(238, 240, 246), anchor="mm")
    d.rectangle([60, 836, w - 60, 842], fill=(255, 214, 92))
    d.text((w / 2, 890), "KAZANAN MASADA KALIR", font=font("impact.ttf", 56), fill=(238, 240, 246), anchor="mm")
    d.text((w / 2, 958), "Mahalle Bilardo Salonu", font=font("georgiai.ttf", 38), fill=(255, 214, 92), anchor="mm")
    return im


def poster_dart(b):
    w, h = 720, 1024
    im = paper(w, h, (176, 34, 26), (96, 14, 14))
    small = b.resize((560, 560), Image.LANCZOS)
    mask = Image.new("L", (560 * 2, 560 * 2), 0)
    ImageDraw.Draw(mask).ellipse([4, 4, 1116, 1116], fill=255)
    im.paste(small, (80, 286), mask.resize((560, 560), Image.LANCZOS))
    d = ImageDraw.Draw(im)
    d.text((w / 2, 150), "180!", font=font("impact.ttf", 230), fill=(250, 236, 206), anchor="mm")
    # Üç ok üçlü yirmide.
    for (dx, dy, c) in [(-16, 0, (240, 196, 60)), (2, 5, (230, 230, 230)), (17, -3, (70, 140, 220))]:
        x, y = 360 + dx, 566 - 102 / EDGE * 280 + dy
        d.line([x, y, x + 70 + dx * 2, y + 96], fill=(205, 205, 210), width=9)
        d.polygon([(x + 70 + dx * 2, y + 96), (x + 120 + dx * 2, y + 118), (x + 112 + dx * 2, y + 166), (x + 82 + dx * 2, y + 150)], fill=c)
    d.text((w / 2, 902), "DART GECESİ", font=font("impact.ttf", 84), fill=(250, 236, 206), anchor="mm")
    d.text((w / 2, 972), "Cuma 21.00  ·  501, çiftle biter", font=font("arialbd.ttf", 32), fill=(250, 236, 206), anchor="mm")
    return im


def poster_rules():
    w, h = 720, 1024
    im = paper(w, h, (236, 224, 192), (214, 198, 160))
    d = ImageDraw.Draw(im)
    ink = (52, 38, 26)
    d.rectangle([28, 28, w - 28, h - 28], outline=ink, width=6)
    d.rectangle([44, 44, w - 44, h - 44], outline=ink, width=2)
    d.text((w / 2, 130), "SALON KURALLARI", font=font("georgiab.ttf", 52), fill=ink, anchor="mm")
    d.line([120, 190, w - 120, 190], fill=ink, width=3)
    rules = ["Masaya bardak konmaz.", "Istaka omuzda taşınmaz.", "Çuhaya oturulmaz.", "Beyazı sokan rakibe verir.", "Siyahı erken sokan ısmarlar.",
             "Dart atılırken önden geçilmez.", "Hesap masada kalmaz.", "Kaybeden topları dizer."]
    for i, t in enumerate(rules):
        d.text((84, 256 + i * 78), f"{i + 1}.", font=font("georgiab.ttf", 38), fill=(150, 34, 26))
        d.text((140, 256 + i * 78), t, font=font("georgia.ttf", 36), fill=ink)
    d.text((w / 2, 934), "Müdüriyet", font=font("georgiai.ttf", 44), fill=ink, anchor="mm")
    return im


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    for i in range(16):
        ball(i).save(OUT / f"top_{i}.png", optimize=True)
    ball(0, "#f4f0e4", "#c22a22").save(OUT / "karambol_0.png", optimize=True)
    ball(0, "#f0b51c", "#a3211d").save(OUT / "karambol_1.png", optimize=True)
    ball(0, "#c01f22", "#f1ead6").save(OUT / "karambol_2.png", optimize=True)
    icons().save(OUT / "simge.png", optimize=True)
    b = board()
    b.save(OUT / "tahta.jpg", quality=93)
    poster_pool().save(OUT / "afis_0.jpg", quality=90)
    poster_dart(b).save(OUT / "afis_1.jpg", quality=90)
    poster_rules().save(OUT / "afis_2.jpg", quality=90)
    print(sum(p.stat().st_size for p in OUT.iterdir()) // 1024, "KB")
