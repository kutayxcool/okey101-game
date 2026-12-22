"""Kart yüzü dokuları: Assets/Resources/Cards/Faces/k00..k51.png (+ k52 joker, arka.png).

Kimlik: id // 13 renk (0 Maça, 1 Kupa, 2 Karo, 3 Sinek), id % 13 + 1 değer (1 As ... 13 Papaz).
Renk işaretleri vektörle çizilir; yazı tipi Blender ile gelen Inter (SIL Open Font License).
Çalıştırma: python Tools/Cards/make_card_faces.py  (Pillow gerekir)
"""
import math
import os
import sys

from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "Resources", "Cards", "Faces")
FONT = r"C:\Program Files\Blender Foundation\Blender 5.2\5.2\datafiles\fonts\Inter.woff2"
W, H = 384, 540          # 74 x 104 mm oranı
SS = 3                   # kenar yumuşatma için büyük çizip küçült
PAPER = (247, 243, 233)
RED = (190, 24, 32)
BLACK = (22, 22, 26)
GOLD = (196, 152, 62)
RANKS = {1: "A", 11: "J", 12: "Q", 13: "K"}


def font(px):
    f = ImageFont.truetype(FONT, int(px))
    f.set_variation_by_axes([32, 760])  # optik boy, ağırlık (kalın)
    return f


# ---------- renk işaretleri (merkez cx, cy; boy s; flip: 180° dönük) ----------

def _rot(points, cx, cy, flip):
    if not flip:
        return points
    return [(2 * cx - x, 2 * cy - y) for x, y in points]


def heart(d, cx, cy, s, color, flip=False):
    r = s * .27
    left = [(cx - r * .95 + r * math.cos(math.radians(a)), cy - s * .18 + r * math.sin(math.radians(a))) for a in range(135, 361, 5)]
    right = [(cx + r * .95 + r * math.cos(math.radians(a)), cy - s * .18 + r * math.sin(math.radians(a))) for a in range(180, 406, 5)]
    d.polygon(_rot(left + right + [(cx, cy + s * .48)], cx, cy, flip), fill=color)


def diamond(d, cx, cy, s, color, flip=False):
    w, h = s * .36, s * .5
    pts = []
    # hafif içbükey kenarlı karo
    corners = [(cx, cy - h), (cx + w, cy), (cx, cy + h), (cx - w, cy)]
    for i in range(4):
        a, b = corners[i], corners[(i + 1) % 4]
        for k in range(10):
            t = k / 10
            x = a[0] + (b[0] - a[0]) * t
            y = a[1] + (b[1] - a[1]) * t
            bow = math.sin(t * math.pi) * s * .03
            x += (cx - x) * bow / s * 2.2
            y += (cy - y) * bow / s * 2.2
            pts.append((x, y))
    d.polygon(pts, fill=color)


def spade(d, cx, cy, s, color, flip=False):
    # ters kalp gövde + sap
    heart(d, cx, cy - s * .06 * (-1 if flip else 1), s * .92, color, not flip)
    # iki yuvarlağın sapla birleştiği yarığı kapat
    gap = [(cx - s * .12, cy + s * .02), (cx + s * .12, cy + s * .02), (cx, cy + s * .24)]
    d.polygon(_rot(gap, cx, cy, flip), fill=color)
    stem = [(cx - s * .04, cy + s * .14), (cx + s * .04, cy + s * .14), (cx + s * .17, cy + s * .5), (cx - s * .17, cy + s * .5)]
    d.polygon(_rot(stem, cx, cy, flip), fill=color)


def club(d, cx, cy, s, color, flip=False):
    r = s * .21
    centers = [(cx, cy - s * .24), (cx - s * .23, cy + s * .06), (cx + s * .23, cy + s * .06)]
    for x, y in centers:
        (x, y), = _rot([(x, y)], cx, cy, flip)
        d.ellipse((x - r, y - r, x + r, y + r), fill=color)
    mid = [(cx - s * .1, cy - s * .05), (cx + s * .1, cy - s * .05), (cx + s * .1, cy + s * .12), (cx - s * .1, cy + s * .12)]
    d.polygon(_rot(mid, cx, cy, flip), fill=color)
    stem = [(cx - s * .04, cy + s * .1), (cx + s * .04, cy + s * .1), (cx + s * .16, cy + s * .5), (cx - s * .16, cy + s * .5)]
    d.polygon(_rot(stem, cx, cy, flip), fill=color)


SUITS = [spade, heart, diamond, club]


def pip(d, suit, cx, cy, s, flip=False):
    SUITS[suit](d, cx, cy, s, RED if suit in (1, 2) else BLACK, flip)


# ---------- yüz ----------

PIPS = {
    2: [(.5, 0), (.5, 1)],
    3: [(.5, 0), (.5, .5), (.5, 1)],
    4: [(0, 0), (1, 0), (0, 1), (1, 1)],
    5: [(0, 0), (1, 0), (.5, .5), (0, 1), (1, 1)],
    6: [(0, 0), (1, 0), (0, .5), (1, .5), (0, 1), (1, 1)],
    7: [(0, 0), (1, 0), (.5, .25), (0, .5), (1, .5), (0, 1), (1, 1)],
    8: [(0, 0), (1, 0), (.5, .25), (0, .5), (1, .5), (.5, .75), (0, 1), (1, 1)],
    9: [(0, 0), (1, 0), (0, 1 / 3), (1, 1 / 3), (.5, .5), (0, 2 / 3), (1, 2 / 3), (0, 1), (1, 1)],
    10: [(0, 0), (1, 0), (.5, 1 / 6), (0, 1 / 3), (1, 1 / 3), (0, 2 / 3), (1, 2 / 3), (.5, 5 / 6), (0, 1), (1, 1)],
}


def text_center(d, xy, text, f, color, rotate=False, img=None):
    if not rotate:
        d.text(xy, text, font=f, fill=color, anchor="mm")
        return
    # 180° dönük yazı: ayrı katmanda çiz, döndür, yapıştır
    bbox = d.textbbox((0, 0), text, font=f, anchor="mm")
    w, h = bbox[2] - bbox[0] + 8, bbox[3] - bbox[1] + 8
    layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    ImageDraw.Draw(layer).text((w / 2, h / 2), text, font=f, fill=color, anchor="mm")
    layer = layer.rotate(180)
    img.alpha_composite(layer, (int(xy[0] - w / 2), int(xy[1] - h / 2)))


def corner(img, d, label, suit, color, s):
    # İri köşe (jumbo indeks): elde üst üste dizilince ve masanın öbür ucundan okunur.
    f = font(96 * s if len(label) == 1 else 64 * s)
    cx, top = 50 * s, 64 * s
    text_center(d, (cx, top), label, f, color)
    if suit is not None:
        pip(d, suit, cx, top + 80 * s, 54 * s)
    # karşı köşe, 180° dönük
    text_center(d, (W * s - cx, H * s - top), label, f, color, rotate=True, img=img)
    if suit is not None:
        pip(d, suit, W * s - cx, H * s - top - 80 * s, 54 * s, flip=True)


def base(s):
    img = Image.new("RGBA", (W * s, H * s), PAPER + (255,))
    d = ImageDraw.Draw(img)
    # ince iç çerçeve: kartın kenarını belli eder, yığında kartlar birbirinden ayrılır
    m = 10 * s
    d.rounded_rectangle((m, m, W * s - m, H * s - m), radius=14 * s, outline=(214, 206, 188), width=2 * s)
    return img, d


def face(card_id):
    s = SS
    img, d = base(s)
    suit, rank = card_id // 13, card_id % 13 + 1
    color = RED if suit in (1, 2) else BLACK
    label = RANKS.get(rank, str(rank))
    corner(img, d, label, suit, color, s)
    # işaret alanı
    x0, x1, y0, y1 = 112 * s, (W - 112) * s, 92 * s, (H - 92) * s
    if rank == 1:
        pip(d, suit, W * s / 2 + 8 * s, H * s / 2, 200 * s)
    elif rank <= 10:
        # Ortada iri sayı ve iri renk işareti: uzaktan bakınca kart hemen anlaşılır.
        text_center(d, (W * s / 2 + 8 * s, H * s / 2 - 62 * s), label, font(190 * s if rank < 10 else 160 * s), color)
        pip(d, suit, W * s / 2 + 8 * s, H * s / 2 + 92 * s, 128 * s)
    else:
        # Vale / Kız / Papaz: renkli çerçevede iri harf ve işaret
        fx0, fy0, fx1, fy1 = 100 * s, 92 * s, (W - 100) * s, (H - 92) * s
        d.rounded_rectangle((fx0, fy0, fx1, fy1), radius=18 * s, fill=(241, 233, 214), outline=GOLD, width=5 * s)
        d.rounded_rectangle((fx0 + 12 * s, fy0 + 12 * s, fx1 - 12 * s, fy1 - 12 * s), radius=12 * s, outline=color, width=3 * s)
        text_center(d, (W * s / 2, H * s / 2 - 50 * s), label, font(176 * s), color)
        pip(d, suit, W * s / 2, H * s / 2 + 94 * s, 112 * s)
        # süs: üst ve alt ortada küçük işaretler
        pip(d, suit, W * s / 2, fy0 + 40 * s, 34 * s)
        pip(d, suit, W * s / 2, fy1 - 40 * s, 34 * s, flip=True)
    return img.resize((W, H), Image.LANCZOS)


def joker():
    s = SS
    img, d = base(s)
    f = font(44 * s)
    for i, ch in enumerate("JOKER"):
        d.text((40 * s, (52 + i * 46) * s), ch, font=f, fill=RED, anchor="mm")
        text_center(d, (W * s - 40 * s, H * s - (52 + i * 46) * s), ch, f, BLACK, rotate=True, img=img)
    # iki renkli yıldız
    cx, cy, R, r = W * s / 2, H * s / 2 - 20 * s, 120 * s, 50 * s
    pts = []
    for k in range(10):
        a = math.radians(-90 + k * 36)
        rad = R if k % 2 == 0 else r
        pts.append((cx + rad * math.cos(a), cy + rad * math.sin(a)))
    d.polygon(pts, fill=RED)
    d.polygon([(x, y) for x, y in pts if x <= cx] + [(cx, cy + r)], fill=BLACK)
    d.text((W * s / 2, H * s / 2 + 150 * s), "JOKER", font=font(64 * s), fill=RED, anchor="mm")
    return img.resize((W, H), Image.LANCZOS)


def main():
    os.makedirs(OUT, exist_ok=True)
    for i in range(52):
        face(i).convert("RGB").save(os.path.join(OUT, f"k{i:02d}.png"), optimize=True)
    joker().convert("RGB").save(os.path.join(OUT, "k52.png"), optimize=True)
    print("OKEY kart yüzleri yazıldı:", OUT)


if __name__ == "__main__":
    main()
