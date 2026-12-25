"""Tombala, Kızma Birader ve Amiral Battı masalarının baskılı yüzleri.

Çalıştırma: python Tools/Masa/dokular.py  (Pillow, numpy ve scipy ister; Assets/Resources/Masa'ya yazar)
Bütün çizimler bu dosyada hesaplanır; yazılar Windows'un Georgia, Bookman ve Bahnschrift yazı tipleriyle basılır.
"""
import math, os, pathlib
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from scipy.ndimage import gaussian_filter

OUT = pathlib.Path(os.environ.get("MASA_OUT") or pathlib.Path(__file__).resolve().parents[2] / "Assets/Resources/Masa")
F = "C:/Windows/Fonts/"
rng = np.random.default_rng(90)


def font(name, size):
    return ImageFont.truetype(F + name, int(size))


def middle(d, x, y, text, f, fill, stroke=0, ink=None):
    b = d.textbbox((0, 0), text, font=f, stroke_width=stroke)
    d.text((x - (b[0] + b[2]) / 2, y - (b[1] + b[3]) / 2), text, font=f, fill=fill, stroke_width=stroke, stroke_fill=ink)


def noise(w, h, *scales):
    n = np.zeros((h, w), np.float32)
    for s, a in scales:
        g = gaussian_filter(rng.standard_normal((h, w)).astype(np.float32), s, mode="wrap")
        n += a * g / g.std()
    return n


def shade(im, n):
    a = np.asarray(im).astype(np.float32) * (1 + n[..., None])
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))


def rgb(h):
    return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5))


def mix(a, b, t):
    a, b = rgb(a), rgb(b)
    return tuple(int(x + (y - x) * t) for x, y in zip(a, b))


# ---------- Tombala: 10x10 göz. 1-90 sayılı, 91-100 boş göz çiçekleri ----------
def tulip(d, x, y, r, ink):
    """Boş gözün lalesi: üç yaprak, sap ve iki yan yaprak."""
    for t in (-1, 0, 1):
        pts = []
        for i in range(25):
            u = i / 24
            w = math.sin(math.pi * u) ** .8 * r * .23
            pts.append((x + t * r * (.30 * u ** .7) - w * (1 if t >= 0 else .8), y + r * .12 - u * r * .78))
        for i in range(24, -1, -1):
            u = i / 24
            w = math.sin(math.pi * u) ** .8 * r * .23
            pts.append((x + t * r * (.30 * u ** .7) + w * (1 if t <= 0 else .8), y + r * .12 - u * r * .78))
        d.polygon(pts, fill=ink)
    d.line([x, y + r * .05, x, y + r * .85], fill=ink, width=max(2, int(r * .07)))
    for t in (-1, 1):
        d.polygon([(x, y + r * .82), (x + t * r * .28, y + r * .45), (x + t * r * .52, y + r * .12), (x + t * r * .42, y + r * .55)], fill=ink)


def cards(size=2048):
    k = 2
    n = size * k
    c = n / 10
    im = Image.new("RGB", (n, n), "#f4ead2")
    d = ImageDraw.Draw(im)
    f = font("BOOKOSB.TTF", c * .56)
    for i in range(100):
        x, y = (i % 10 + .5) * c, (i // 10 + .5) * c
        if i < 90:
            middle(d, x, y, str(i + 1), f, "#1d2a4d")
            if i + 1 in (6, 9, 60, 66, 68, 69, 86, 89, 90):
                w = c * (.13 if i < 9 else .26)
                d.rectangle([x - w, y + c * .29, x + w, y + c * .31], fill="#1d2a4d")
        else:
            back = ["#b8433a", "#2f6fa3", "#3c8455", "#c98a24", "#7a4a93", "#2d8a8a", "#a4513f", "#51606e", "#93703a", "#5d7f3a"][i - 90]
            d.rectangle([x - c / 2, y - c / 2, x + c / 2, y + c / 2], fill=back)
            tulip(d, x, y - c * .02, c * .36, mix(back, "#fff3da", .42))
        d.rectangle([x - c / 2, y - c / 2, x + c / 2, y + c / 2], outline="#6b5a3f", width=max(1, int(c * .016)))
    im = im.resize((size, size), Image.LANCZOS)
    return shade(im, noise(size, size, (1.1, .010), (7, .014)))


def barrels(size=2048):
    """Kütüklerin tornalanmış üst yüzü: halka damar, kırmızı çember, yakma sayı."""
    c = size // 10
    y, x = np.mgrid[0:c, 0:c].astype(np.float32)
    big = Image.new("RGB", (size, size), "#8a5b30")
    f = font("BOOKOSB.TTF", c * 2 * .43)
    for i in range(90):
        ox, oy = rng.uniform(-.16, .16, 2)
        u, v = (x + .5) / c * 2 - 1, (y + .5) / c * 2 - 1
        r = np.hypot(u - ox, (v - oy) * rng.uniform(.92, 1.08))
        rings = np.sin(r * rng.uniform(34, 46) + 1.6 * np.sin(np.arctan2(v, u) * 2 + rng.uniform(0, 6)) * .5)
        tone = .90 + .055 * rings - .10 * r + .02 * noise(c, c, (1.2, 1.0))
        base = np.array([224, 178, 116], np.float32)
        a = np.clip(base * tone[..., None], 0, 255).astype(np.uint8)
        t = Image.fromarray(a).resize((c * 2, c * 2), Image.BICUBIC)
        d = ImageDraw.Draw(t)
        m = c
        d.ellipse([m - c * .82, m - c * .82, m + c * .82, m + c * .82], outline="#a52a1f", width=int(c * .075))
        middle(d, m, m, str(i + 1), f, "#2a1509")
        if i + 1 in (6, 9, 60, 66, 68, 69, 86, 89, 90):
            w = c * (.17 if i < 9 else .34)
            d.rectangle([m - w, m + c * .44, m + w, m + c * .49], fill="#2a1509")
        big.paste(t.resize((c, c), Image.LANCZOS), ((i % 10) * c, (i // 10) * c))
    # Son sıra: kütüğün gövde damarı (yan yüz) ve boş yüz.
    side = noise(c * 10, c, (1.0, .35))
    grain = gaussian_filter(rng.standard_normal((c, c * 10)), (14, .9))
    grain = grain / grain.std()
    a = np.array([206, 158, 98], np.float32) * (1 + .07 * grain + .012 * side)[..., None]
    big.paste(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)), (0, c * 9))
    return big


# ---------- Kızma Birader tahtası ----------
SEATS = ["#c62b2b", "#1f5fae", "#2b8a45", "#e0a417"]        # koltuk 0 (alt), 1 (sağ), 2 (üst), 3 (sol)


def turn(p, s):
    x, z = p
    for _ in range(s):
        x, z = -z, x
    return x, z


TRACK = [(1, -5), (1, -4), (1, -3), (1, -2), (1, -1), (2, -1), (3, -1), (4, -1), (5, -1), (5, 0)]
HOME = [(0, -4), (0, -3), (0, -2), (0, -1)]
YARD = [(3.05, -3.95), (3.95, -3.95), (3.05, -3.05), (3.95, -3.05)]
HALF = 5.95                                                  # tahtanın yarısı, hane cinsinden (ParlorTable.Kizma ile aynı)


def kizma(size=2048):
    k = 2
    n = size * k
    u = n / (2 * HALF)
    im = Image.new("RGB", (n, n), "#efdfba")
    d = ImageDraw.Draw(im)

    def P(p):
        return n / 2 + p[0] * u, n / 2 - p[1] * u

    def disc(p, r, fill, line=None, w=0):
        x, y = P(p)
        d.ellipse([x - r * u, y - r * u, x + r * u, y + r * u], fill=fill, outline=line, width=int(w * u))

    # Dış çerçeve ve ince çizgi
    m = .16 * u
    d.rectangle([m, m, n - m, n - m], outline="#6d3b1e", width=int(.075 * u))
    d.rectangle([m * 1.9, m * 1.9, n - m * 1.9, n - m * 1.9], outline="#b98b4d", width=int(.025 * u))
    # Yolun altındaki açık şerit
    for a, b in ((1.62, 5.62), (5.62, 1.62)):
        x0, y0 = P((-a, b))
        x1, y1 = P((a, -b))
        d.rounded_rectangle([x0, y0, x1, y1], int(.36 * u), fill="#f8efd6")
    # Köşelerdeki bekleme evleri
    for s, col in enumerate(SEATS):
        cx, cz = turn((3.5, -3.5), s)
        x, y = P((cx, cz))
        r = 1.36 * u
        d.rounded_rectangle([x - r, y - r, x + r, y + r], int(.42 * u), fill=mix(col, "#ffffff", .10), outline=mix(col, "#1c0f06", .45), width=int(.06 * u))
        r = 1.14 * u
        d.rounded_rectangle([x - r, y - r, x + r, y + r], int(.32 * u), fill="#fbf4e0", outline=mix(col, "#1c0f06", .25), width=int(.028 * u))
        for p in YARD:
            q = turn(p, s)
            disc(q, .375, mix(col, "#ffffff", .22), mix(col, "#1c0f06", .4), .05)
            disc(q, .24, mix(col, "#ffffff", .60))
    # Yol: sıra çizgisi, sonra haneler
    path = [turn(p, s) for s in range(4) for p in TRACK]
    for a, b in zip(path, path[1:] + path[:1]):
        d.line([*P(a), *P(b)], fill="#7b5a36", width=int(.07 * u))
    for i, p in enumerate(path):
        s = i // 10
        if i % 10 == 0:
            disc(p, .43, SEATS[s], mix(SEATS[s], "#1c0f06", .5), .055)
            disc(p, .31, mix(SEATS[s], "#ffffff", .78))
            # Başlangıç oku: gidiş yönünü gösterir
            a = turn((0, 1), s)
            b = turn((1, 0), s)
            tri = [(p[0] + a[0] * .20, p[1] + a[1] * .20), (p[0] - a[0] * .13 + b[0] * .17, p[1] - a[1] * .13 + b[1] * .17),
                   (p[0] - a[0] * .03, p[1] - a[1] * .03), (p[0] - a[0] * .13 - b[0] * .17, p[1] - a[1] * .13 - b[1] * .17)]
            d.polygon([P(q) for q in tri], fill=SEATS[s])
        else:
            disc(p, .40, "#fffaf0", "#4b3018", .05)
            disc(p, .29, "#f3e7cb")
    # Ev yolları
    for s, col in enumerate(SEATS):
        d.line([*P(turn((0, -5), s)), *P(turn((0, -1), s))], fill=mix(col, "#1c0f06", .3), width=int(.09 * u))
        disc(turn((0, -5), s), .40, "#fffaf0", "#4b3018", .05)
        a = turn((0, -5), s)
        disc(a, .16, col)
        for i, p in enumerate(HOME):
            q = turn(p, s)
            disc(q, .41, col, mix(col, "#1c0f06", .5), .05)
            disc(q, .29, mix(col, "#ffffff", .30))
            middle(d, *P(q), str(i + 1), font("georgiab.ttf", .36 * u), mix(col, "#1c0f06", .35))
    # Orta: dört renkli yıldız
    for s, col in enumerate(SEATS):
        a, b, c = turn((0, -.58), s), turn((.58, 0), s), (0, 0)
        d.polygon([P(a), P(turn((.17, -.17), s)), P(c)], fill=col)
        d.polygon([P(a), P(turn((-.17, -.17), s)), P(c)], fill=mix(col, "#1c0f06", .35))
    im = im.resize((size, size), Image.LANCZOS)
    # Yazı: her kenarda, o kenarda oturana düz okunur.
    word = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    wd = ImageDraw.Draw(word)
    un = size / (2 * HALF)
    for i, t in enumerate(("KIZMA", "BİRADER")):
        middle(wd, size / 2 + (-3.55 if i == 0 else 3.55) * un, size / 2 + 5.33 * un, t, font("georgiab.ttf", .42 * un), "#6d2a18")
    for s in range(4):
        r = word.rotate(90 * s, Image.BICUBIC)
        im.paste(r, (0, 0), r)
    return shade(im, noise(size, size, (.8, .010), (18, .018)))


# ---------- Amiral Battı ----------
LETTERS = "ABCDEFGHIJ"


def sea(size=1024):
    """Kendi denizimiz: dalgalı lacivert su, açık çizgiler. Sol ve üst kenarda harf ve sayı (12 birim: 1 kenar + 10 + 1)."""
    k = 2
    n = size * k
    u = n / 12
    slow, fast = noise(n, n, (70, 1.0)), noise(n, n, (24, 1.0))
    y, x = np.mgrid[0:n, 0:n].astype(np.float32) / n
    # Üst üste binen uzun dalgalar; tepeleri ince ve açık.
    crest = np.abs(np.sin(y * 46 + x * 5 + slow * 1.5 + fast * .5)) ** 7 * .75 + np.abs(np.sin(y * 71 - x * 9 + slow * 2.1)) ** 11 * .45
    warp = crest + slow * .35 - .4
    lo, hi = np.array(rgb("#0d3c5e"), np.float32), np.array(rgb("#2b81a6"), np.float32)
    t = np.clip(.42 + warp * .18, 0, 1)[..., None]
    im = Image.fromarray(np.clip(lo + (hi - lo) * t, 0, 255).astype(np.uint8))
    d = ImageDraw.Draw(im)
    grid(d, n, u, "#0a2436", "#cfe7ee", "#eaf6fa")
    return im.resize((size, size), Image.LANCZOS)


def grid(d, n, u, frame, line, ink):
    for box in ((0, 0, n, u), (0, 11 * u, n, n), (0, 0, u, n), (11 * u, 0, n, n)):
        d.rectangle(box, fill=frame)
    for i in range(11):
        w = int(u * (.045 if i in (0, 10) else .028))
        d.line([u + i * u, u, u + i * u, 11 * u], fill=line, width=w)
        d.line([u, u + i * u, 11 * u, u + i * u], fill=line, width=w)
    f = font("bahnschrift.ttf", u * .58)
    for i in range(10):
        middle(d, u * 1.5 + i * u, u * .52, str(i + 1), f, ink)
        middle(d, u * .5, u * 1.5 + i * u, LETTERS[i], f, ink)


def radar(size=1024):
    """Rakibin denizi: koyu yeşil radar camı, halkalar ve ince çizgiler."""
    k = 2
    n = size * k
    u = n / 12
    y, x = np.mgrid[0:n, 0:n].astype(np.float32)
    r = np.hypot(x - n / 2, y - n / 2) / (n / 2)
    glow = np.clip(1.05 - r * .75, .25, 1)
    a = np.array(rgb("#0f4a3c"), np.float32) * glow[..., None]
    ring = np.exp(-((r * 4 % 1 - .5) / .012) ** 2)
    a += ring[..., None] * np.array([18, 70, 48], np.float32)
    a *= 1 + .02 * noise(n, n, (1.2, 1.0))[..., None]
    im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
    d = ImageDraw.Draw(im)
    d.line([n / 2, u, n / 2, 11 * u], fill="#1f7a5c", width=int(u * .05))
    d.line([u, n / 2, 11 * u, n / 2], fill="#1f7a5c", width=int(u * .05))
    grid(d, n, u, "#07201a", "#3fae86", "#9af0c8")
    return im.resize((size, size), Image.LANCZOS)


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    for name, im in (("tombala_kart", cards()), ("tombala_kutuk", barrels()), ("kizma", kizma()), ("deniz", sea()), ("radar", radar())):
        im.save(OUT / f"{name}.jpg", quality=93)
        print(name, im.size)
