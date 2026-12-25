"""Oyun rehberi (kitapçık) görsellerini üretir.

Kullanım:
    python rehber_gorselleri.py <masa_görüntüleri_kökü> <çıktı_klasörü> [oyun numaraları]

<masa_görüntüleri_kökü> içinde shots_v2_g{oyun}/ klasörleri beklenir
(okey101.exe -okeyGame N -okeyShots <klasör> ile alınır). Çıktı:
Assets/Resources/Rehber/g{oyun}_{sayfa}.jpg — Interface.Rehber.cs sayfa sırasıyla aynı.
"""
import math
import os
import random
import sys

from PIL import Image, ImageDraw, ImageFilter, ImageFont

W, H = 720, 540
PAPER = (243, 232, 206)
INK = (58, 36, 20)
SOFT = (122, 90, 58)
RED, YEL, BLU, BLK = (192, 46, 38), (214, 140, 22), (30, 92, 168), (30, 30, 30)
GREEN = (44, 120, 70)
FONTS = "C:/Windows/Fonts/"


def font(size, bold=False, italic=False):
    name = "segoeuib.ttf" if bold else "segoeuii.ttf" if italic else "segoeui.ttf"
    return ImageFont.truetype(FONTS + name, size)


def sym(size):
    return ImageFont.truetype(FONTS + "seguisym.ttf", size)


def paper():
    im = Image.new("RGB", (W, H), PAPER)
    px = im.load()
    rnd = random.Random(7)
    for _ in range(9000):
        x, y = rnd.randrange(W), rnd.randrange(H)
        k = rnd.randint(-10, 6)
        r, g, b = px[x, y]
        px[x, y] = (r + k, g + k, b + k)
    return im


def text(d, xy, s, size=24, fill=INK, bold=False, anchor="la", italic=False):
    d.text(xy, s, font=font(size, bold, italic), fill=fill, anchor=anchor)


def shadow_box(im, box, radius, fill, outline=None, blur=5, offset=(3, 4)):
    x0, y0, x1, y1 = box
    sh = Image.new("RGBA", im.size, (0, 0, 0, 0))
    ImageDraw.Draw(sh).rounded_rectangle((x0 + offset[0], y0 + offset[1], x1 + offset[0], y1 + offset[1]), radius, fill=(0, 0, 0, 90))
    sh = sh.filter(ImageFilter.GaussianBlur(blur))
    im.paste(sh, (0, 0), sh)
    ImageDraw.Draw(im).rounded_rectangle(box, radius, fill=fill, outline=outline, width=2)


# ---------- Taş, kart, zar, tuş ----------

def tile(im, x, y, num, color, w=56, h=80, okey=False, fake=False):
    shadow_box(im, (x, y, x + w, y + h), 8, (250, 244, 228), outline=(196, 180, 150))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((x + 3, y + h - 12, x + w - 3, y + h - 4), 4, fill=(232, 222, 198))
    if fake:
        cx, cy, r = x + w / 2, y + h / 2 - 6, w * .3
        pts = []
        for i in range(10):
            a = math.pi / 2 + i * math.pi / 5
            rr = r if i % 2 == 0 else r * .45
            pts.append((cx + rr * math.cos(a), cy - rr * math.sin(a)))
        d.polygon(pts, fill=GREEN)
        return
    text(d, (x + w / 2, y + h / 2 - 8), str(num), int(h * .46), color, True, "mm")
    d.ellipse((x + w / 2 - 5, y + h - 30, x + w / 2 + 5, y + h - 20), fill=color)
    if okey:
        d.rounded_rectangle((x - 4, y - 4, x + w + 4, y + h + 4), 10, outline=(230, 170, 40), width=4)


SUITS = {"S": ("♠", BLK), "H": ("♥", RED), "D": ("♦", RED), "C": ("♣", BLK)}


def card(im, x, y, rank, suit, w=78, h=110, back=False, rot=0):
    layer = Image.new("RGBA", (w + 24, h + 24), (0, 0, 0, 0))
    ld = ImageDraw.Draw(layer)
    ld.rounded_rectangle((14, 15, w + 14, h + 15), 9, fill=(0, 0, 0, 70))
    layer = layer.filter(ImageFilter.GaussianBlur(4))
    ld = ImageDraw.Draw(layer)
    box = (10, 10, w + 10, h + 10)
    if back:
        ld.rounded_rectangle(box, 9, fill=(140, 36, 36), outline=(250, 240, 220), width=4)
        lines = Image.new("RGBA", layer.size, (0, 0, 0, 0))
        for i in range(0, w + h, 12):
            ImageDraw.Draw(lines).line((10 + i, 10, 10, 10 + i), fill=(170, 60, 56), width=2)
        mask = Image.new("L", layer.size, 0)
        ImageDraw.Draw(mask).rounded_rectangle((13, 13, w + 7, h + 7), 6, fill=255)
        layer.paste(lines, (0, 0), Image.composite(lines.getchannel("A"), Image.new("L", layer.size, 0), mask))
        ld = ImageDraw.Draw(layer)
        ld.rounded_rectangle(box, 9, outline=(250, 240, 220), width=4)
    else:
        ch, col = SUITS[suit]
        ld.rounded_rectangle(box, 9, fill=(253, 251, 246), outline=(190, 180, 160), width=2)
        ld.text((18, 14), rank, font=font(int(h * .22), True), fill=col)
        ld.text((19, 14 + int(h * .24)), ch, font=sym(int(h * .17)), fill=col)
        ld.text((10 + w / 2, 10 + h / 2 + 6), ch, font=sym(int(h * .42)), fill=col, anchor="mm")
    if rot:
        layer = layer.rotate(rot, resample=Image.BICUBIC, expand=True)
    im.paste(layer, (int(x - 10), int(y - 10)), layer)


PIPS = {1: [(0, 0)], 2: [(-1, -1), (1, 1)], 3: [(-1, -1), (0, 0), (1, 1)], 4: [(-1, -1), (1, -1), (-1, 1), (1, 1)],
        5: [(-1, -1), (1, -1), (0, 0), (-1, 1), (1, 1)], 6: [(-1, -1), (1, -1), (-1, 0), (1, 0), (-1, 1), (1, 1)]}


def die(im, x, y, n, s=64, rot=0, tint=(253, 251, 246)):
    layer = Image.new("RGBA", (s + 24, s + 24), (0, 0, 0, 0))
    ld = ImageDraw.Draw(layer)
    ld.rounded_rectangle((14, 15, s + 14, s + 15), s // 6, fill=(0, 0, 0, 80))
    layer = layer.filter(ImageFilter.GaussianBlur(4))
    ld = ImageDraw.Draw(layer)
    ld.rounded_rectangle((10, 10, s + 10, s + 10), s // 6, fill=tint, outline=(170, 160, 140), width=2)
    c, q, r = 10 + s / 2, s * .27, s * .085
    for px, py in PIPS[n]:
        col = RED if n == 1 else (30, 30, 30)
        ld.ellipse((c + px * q - r, c + py * q - r, c + px * q + r, c + py * q + r), fill=col)
    if rot:
        layer = layer.rotate(rot, resample=Image.BICUBIC, expand=True)
    im.paste(layer, (int(x - 10), int(y - 10)), layer)


def key(im, x, y, label, w=None, h=46):
    f = font(20, True)
    w = w or max(46, int(f.getlength(label)) + 26)
    shadow_box(im, (x, y, x + w, y + h), 8, (70, 52, 38), offset=(0, 4), blur=2)
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((x + 3, y + 2, x + w - 3, y + h - 7), 6, fill=(96, 72, 52))
    d.text((x + w / 2, y + h / 2 - 3), label, font=f, fill=(250, 238, 214), anchor="mm")
    return w


def arrow(d, a, b, fill=SOFT, width=5):
    d.line((a, b), fill=fill, width=width)
    ang = math.atan2(b[1] - a[1], b[0] - a[0])
    for s in (-1, 1):
        d.line((b, (b[0] - 16 * math.cos(ang + s * .5), b[1] - 16 * math.sin(ang + s * .5))), fill=fill, width=width)


def badge(im, x, y, s, fill=GREEN, size=22):
    d = ImageDraw.Draw(im)
    f = font(size, True)
    w = f.getlength(s) + 24
    shadow_box(im, (x - w / 2, y - 20, x + w / 2, y + 20), 14, fill, blur=3, offset=(2, 3))
    d.text((x, y - 1), s, font=f, fill=(255, 250, 238), anchor="mm")


def cross(d, x, y, s=26):
    d.line((x - s, y - s, x + s, y + s), fill=RED, width=7)
    d.line((x - s, y + s, x + s, y - s), fill=RED, width=7)


def heading(d, s):
    text(d, (W / 2, 34), s, 30, INK, True, "mm")
    d.line((W / 2 - 170, 62, W / 2 + 170, 62), fill=(160, 128, 88), width=2)


# ---------- Fotoğraf ----------

def photo(path):
    src = Image.open(path).convert("RGB")
    sw, sh = src.size
    cw = int(sh * 4 / 3)
    src = src.crop(((sw - cw) // 2, 0, (sw - cw) // 2 + cw, sh)).resize((W, H), Image.LANCZOS)
    # Hafif sıcak ton ve köşe gölgesi: kitaptaki baskı fotoğrafı gibi.
    vign = Image.new("L", (W, H), 0)
    vd = ImageDraw.Draw(vign)
    for i in range(40):
        vd.rectangle((i * 3, i * 3, W - i * 3, H - i * 3), outline=int(120 - i * 3))
    vign = vign.filter(ImageFilter.GaussianBlur(30))
    dark = Image.new("RGB", (W, H), (20, 12, 6))
    return Image.composite(dark, src, vign)


# ---------- Sayfalar ----------

def okey_indicator():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "Gösterge → Okey")
    tile(im, 170, 130, 7, RED, 84, 120)
    arrow(d, (290, 190), (420, 190), width=6)
    tile(im, 460, 130, 8, RED, 84, 120, okey=True)
    text(d, (212, 280), "Gösterge", 24, SOFT, True, "mm")
    text(d, (502, 280), "Okey (aynı renk +1)", 24, SOFT, True, "mm")
    tile(im, 190, 340, 13, BLU, 56, 80)
    arrow(d, (268, 380), (330, 380), width=4)
    tile(im, 350, 340, 1, BLU, 56, 80, okey=True)
    text(d, (440, 380), "13'ten sonra 1", 22, SOFT, anchor="lm")
    tile(im, 190, 440, 0, BLK, 56, 80, fake=True)
    text(d, (270, 480), "Sahte okey = okeyin kendisi", 22, SOFT, anchor="lm")
    return im


def okey_melds():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "Seri ve Grup")
    text(d, (40, 100), "Seri", 26, INK, True)
    for i, n in enumerate(range(4, 8)):
        tile(im, 150 + i * 64, 84, n, BLU)
    badge(im, 560, 124, "aynı renk, sıralı")
    text(d, (40, 230), "Grup", 26, INK, True)
    for i, c in enumerate((RED, YEL, BLK)):
        tile(im, 150 + i * 64, 214, 9, c)
    badge(im, 520, 254, "aynı sayı, farklı renk")
    text(d, (40, 360), "Olmaz", 26, RED, True)
    for i, n in enumerate((12, 13, 1)):
        tile(im, 150 + i * 64, 344, n, YEL)
    cross(d, 245, 384, 40)
    text(d, (380, 384), "13'ten sonra 1 gelmez", 22, RED, anchor="lm")
    tile(im, 150, 450, 5, BLK, 44, 64); tile(im, 198, 450, 0, BLK, 44, 64, fake=False, okey=True)
    ImageDraw.Draw(im).text((220, 474), "?", font=font(30, True), fill=(200, 150, 40), anchor="mm")
    tile(im, 246, 450, 7, BLK, 44, 64)
    text(d, (310, 482), "Okey eksik taşın yerine geçer (5-6-7)", 22, SOFT, anchor="lm")
    return im


def okey_open():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "Açmak için en az 101")
    rows = [([(10, RED), (11, RED), (12, RED), (13, RED)], "46"),
            ([(11, YEL), (11, BLU), (11, BLK)], "33"),
            ([(7, BLU), (8, BLU), (9, BLU)], "24")]
    y = 90
    for tiles, s in rows:
        for i, (n, c) in enumerate(tiles):
            tile(im, 90 + i * 60, y, n, c, 52, 74)
        text(d, (470, y + 37), "= " + s, 30, INK, True, "lm")
        y += 100
    d.line((440, 392, 640, 392), fill=INK, width=3)
    text(d, (470, 420), "103", 38, GREEN, True, "lm")
    badge(im, 600, 420, "Açılır!")
    text(d, (90, 470), "ya da aynı renk-aynı sayı 5 çift ile çiftten aç", 22, SOFT, italic=True)
    return im


def okey_turn():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "Sıra: Çek → Aç/İşle → At")
    boxes = [("1", "Çek", "Ortadan ya da\nsoldakinin atığı"), ("2", "Aç / İşle", "İstersen perleri\nindir, taş işle"), ("3", "At", "Sağındakine\nbir taş at")]
    for i, (n, t, sub) in enumerate(boxes):
        x = 40 + i * 225
        shadow_box(im, (x, 120, x + 190, 330), 16, (250, 242, 222), outline=(190, 160, 120))
        badge(im, x + 95, 120, n, (120, 80, 40), 24)
        text(d, (x + 95, 180), t, 28, INK, True, "mm")
        d.multiline_text((x + 95, 260), sub, font=font(20), fill=SOFT, anchor="mm", align="center", spacing=6)
        if i < 2:
            arrow(d, (x + 196, 225), (x + 222, 225), width=5)
    tile(im, 120, 380, 3, RED, 52, 74)
    tile(im, 340, 380, 6, BLU, 52, 74); tile(im, 396, 380, 6, YEL, 52, 74); tile(im, 452, 380, 6, BLK, 52, 74)
    tile(im, 590, 380, 9, BLK, 52, 74)
    text(d, (W / 2, 500), "Dağıtıcının sağındaki 22 taşla başlar, çekmeden atar.", 20, SOFT, anchor="mm", italic=True)
    return im


def score_table(title, rows, size=24):
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, title)
    y = 100
    step = min(64, (H - 130) // len(rows))
    for left, right, col in rows:
        d.rounded_rectangle((50, y, W - 50, y + step - 10), 10, fill=(250, 243, 225), outline=(200, 175, 135))
        text(d, (70, y + (step - 10) / 2), left, size, INK, anchor="lm")
        text(d, (W - 70, y + (step - 10) / 2), right, size + 2, col, True, "rm")
        y += step
    return im


def keys_page(title, rows):
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, title)
    y = 92
    step = min(66, (H - 110) // len(rows))
    for keys, label in rows:
        x = 40
        for k in keys:
            x += key(im, x, y, k) + 8
        text(d, (max(x + 10, 250), y + 20), label, 21, INK, anchor="lm")
        y += step
    return im


def pisti_capture():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "Aynı sayı ya da Vale yığını alır")
    for i, (r, s) in enumerate((("4", "D"), ("K", "S"), ("7", "H"))):
        card(im, 110 + i * 14, 110 + i * 8, r, s, rot=(i - 1) * 6)
    card(im, 330, 120, "7", "C")
    arrow(d, (322, 175), (236, 175), width=6)
    text(d, (440, 175), "7 üstüne 7:\nyığın senin", 24, INK, True, "lm")
    for i, (r, s) in enumerate((("2", "C"), ("Q", "D"), ("5", "S"))):
        card(im, 110 + i * 14, 330 + i * 8, r, s, rot=(i - 1) * 6)
    card(im, 330, 340, "J", "S")
    arrow(d, (322, 395), (236, 395), width=6)
    text(d, (440, 395), "Vale her\nyığını alır", 24, INK, True, "lm")
    return im


def pisti_pisti():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "Pişti!")
    card(im, 140, 110, "9", "D"); card(im, 250, 128, "9", "S", rot=-8)
    badge(im, 520, 170, "PİŞTİ  +10", (176, 60, 40), 28)
    card(im, 140, 320, "J", "H"); card(im, 250, 338, "J", "C", rot=-8)
    badge(im, 520, 380, "VALE PİŞTİSİ  +20", (176, 60, 40), 28)
    text(d, (W / 2, 505), "Yerde tek kart varken aynısını atmak", 22, SOFT, anchor="mm", italic=True)
    return im


def pisti_points():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "Kart puanları")
    items = [("A", "S", "1"), ("J", "D", "1"), ("2", "C", "2"), ("10", "D", "3")]
    for i, (r, s, p) in enumerate(items):
        x = 60 + i * 160
        card(im, x, 110, r, s, 96, 134)
        badge(im, x + 48, 290, p + " sayı", (120, 80, 40), 22)
    shadow_box(im, (110, 360, 610, 470), 16, (250, 242, 222), outline=(190, 160, 120))
    text(d, (W / 2, 395), "En çok kartı toplayan taraf", 24, INK, True, "mm")
    text(d, (W / 2, 438), "+3 sayı", 30, GREEN, True, "mm")
    return im


def bj_values():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "Kartların değeri")
    card(im, 60, 100, "7", "H", 70, 100); text(d, (95, 225), "7", 26, INK, True, "mm")
    for i, r in enumerate(("J", "Q", "K")):
        card(im, 200 + i * 34, 100, r, "SHD"[i], 70, 100)
    text(d, (270, 225), "10", 26, INK, True, "mm")
    card(im, 420, 100, "A", "C", 70, 100); text(d, (455, 225), "1 ya da 11", 24, INK, True, "mm")
    card(im, 200, 290, "A", "S", 90, 126); card(im, 300, 300, "K", "H", 90, 126, rot=-7)
    badge(im, 540, 350, "BLACKJACK", (20, 90, 60), 28)
    text(d, (540, 400), "3:2 öder", 26, GREEN, True, "mm")
    return im


def bj_moves():
    rows = [("Kart Çek", "bir kart daha"), ("Dur", "elinle kal"), ("İkiye Katla", "bahis ×2, tek kart"),
            ("Böl", "aynı iki kartı ayır (en çok 4 el)"), ("Sigorta", "krupiye As gösterince, 2:1")]
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "Hamleler")
    for i, (b, s) in enumerate(rows):
        y = 96 + i * 84
        shadow_box(im, (50, y, 260, y + 58), 12, (25, 107, 86), blur=3)
        text(d, (155, y + 29), b, 24, (255, 246, 228), True, "mm")
        text(d, (290, y + 29), s, 22, INK, anchor="lm")
    return im


def poker_ranks():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "El sıralaması")
    hands = [("Floş Royal", "10S JS QS KS AS"), ("Sıralı Floş", "5H 6H 7H 8H 9H"), ("Kare", "9S 9H 9D 9C 2S"),
             ("Full", "KS KH KD 4C 4S"), ("Floş", "2D 7D 9D JD KD"), ("Kent", "4C 5D 6S 7H 8C"),
             ("Üçlü", "QS QH QD 5C 2D"), ("Döper", "JS JH 6D 6C 3S"), ("Per", "AS AH 9D 5C 2S"), ("Yüksek kart", "AS JD 8C 5H 2S")]
    for i, (name, cs) in enumerate(hands):
        col, row = i // 5, i % 5
        x, y = 30 + col * 350, 86 + row * 90
        text(d, (x, y + 34), f"{i + 1}.", 20, SOFT, True, "lm")
        for j, c in enumerate(cs.split()):
            card(im, x + 28 + j * 30, y + 8, c[:-1], c[-1], 40, 58)
        text(d, (x + 200, y + 36), name, 19, INK, True, "lm")
    return im


def flow(title, steps, foot=None):
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, title)
    n = len(steps)
    for i, (t, sub) in enumerate(steps):
        y = 92 + i * ((H - 140) // n)
        shadow_box(im, (110, y, 610, y + 58), 14, (250, 242, 222), outline=(190, 160, 120))
        badge(im, 110, y + 29, str(i + 1), (120, 80, 40), 20)
        text(d, (150, y + 29), t, 24, INK, True, "lm")
        text(d, (590, y + 29), sub, 20, SOFT, anchor="rm")
    if foot:
        text(d, (W / 2, H - 26), foot, 20, SOFT, anchor="mm", italic=True)
    return im


def roulette_bets():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "Bahisler ve ödemeler")
    reds = {1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36}
    x0, y0, cw, ch = 96, 90, 46, 50
    d.rounded_rectangle((x0 - 52, y0, x0 - 4, y0 + ch * 3), 8, fill=(30, 120, 60))
    text(d, (x0 - 28, y0 + ch * 1.5), "0", 22, (255, 255, 255), True, "mm")
    for c in range(12):
        for r in range(3):
            n = c * 3 + (3 - r)
            x, y = x0 + c * cw, y0 + r * ch
            d.rectangle((x, y, x + cw, y + ch), fill=(28, 100, 56), outline=(230, 220, 190))
            d.ellipse((x + 8, y + 8, x + cw - 8, y + ch - 8), fill=RED if n in reds else (20, 20, 20))
            text(d, (x + cw / 2, y + ch / 2), str(n), 16, (255, 255, 255), True, "mm")

    def chip(x, y, col=(230, 190, 60)):
        d.ellipse((x - 13, y - 13, x + 13, y + 13), fill=col, outline=(255, 255, 255), width=3)
    chip(x0 + 4 * cw + cw / 2, y0 + ch / 2)               # tek sayı
    chip(x0 + 6 * cw, y0 + ch * 1.5, (90, 160, 230))        # ikili
    chip(x0 + 9 * cw, y0 + ch * 2, (220, 90, 90))           # köşe
    rows = [("Tek sayı", "35:1"), ("İkili (iki sayı)", "17:1"), ("Sıra (üç sayı)", "11:1"), ("Köşe / İlk dört", "8:1"),
            ("Altılı", "5:1"), ("Düzine / Sütun", "2:1"), ("Renk, Tek/Çift, 1-18/19-36", "1:1")]
    for i, (a, b) in enumerate(rows):
        y = 262 + i * 38
        text(d, (90, y), a, 21, INK, anchor="lm")
        text(d, (630, y), b, 22, GREEN, True, "rm")
        d.line((90, y + 17, 630, y + 17), fill=(214, 198, 168), width=1)
    return im


def batak_bid():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "İhale")
    bubbles = [(150, 140, "5"), (360, 110, "Pas"), (570, 140, "7"), (360, 300, "8!")]
    for x, y, s in bubbles:
        shadow_box(im, (x - 70, y - 36, x + 70, y + 36), 30, (252, 247, 234), outline=(190, 160, 120))
        text(d, (x, y), s, 30, INK, True, "mm")
    badge(im, 360, 380, "En yüksek ihale kozu seçer: ♠", (120, 80, 40), 22)
    text(d, (W / 2, 450), "Tekli en az 5 · Eşli en az 7", 24, SOFT, True, "mm")
    text(d, (W / 2, 490), "Tutturamayan ihale kadar eksi yazar", 21, RED, anchor="mm", italic=True)
    return im


def batak_trick():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "Renge uy, yükselt, yoksa koz")
    card(im, 80, 120, "K", "H"); text(d, (120, 260), "Açılan", 22, SOFT, True, "mm")
    card(im, 260, 120, "A", "H"); text(d, (300, 260), "Yükseltti", 22, GREEN, True, "mm")
    card(im, 440, 120, "4", "S"); text(d, (480, 260), "Kupa yok:\nkoz attı", 20, BLU, True, "mm")
    badge(im, 480, 330, "Levhayı ♠ koz alır", (30, 92, 168), 22)
    text(d, (W / 2, 420), "Koz kırılmadan koz açılmaz.", 24, INK, True, "mm")
    return im


def batak_bury():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "Gömmeli")
    for i in range(4):
        card(im, 90 + i * 40, 110, "", "S", 70, 100, back=True)
    text(d, (170, 240), "Ortadaki 4 kart", 22, SOFT, True, "mm")
    arrow(d, (310, 160), (420, 160), width=6)
    for i, (r, s) in enumerate((("3", "D"), ("2", "C"), ("5", "D"), ("4", "C"))):
        card(im, 450 + i * 40, 110, r, s, 70, 100, rot=-5)
    text(d, (540, 240), "4 kartı göm", 22, SOFT, True, "mm")
    shadow_box(im, (110, 320, 610, 450), 16, (250, 242, 222), outline=(190, 160, 120))
    text(d, (W / 2, 355), "Koz Maça", 28, INK, True, "mm")
    text(d, (W / 2, 405), "Koz hep ♠ · herkes kaç levha alacağını söyler", 21, SOFT, anchor="mm")
    return im


def king_penalties():
    rows = [("El Almaz (her levha)", "−50", RED), ("Kupa Almaz (her ♥)", "−30", RED), ("Erkek Almaz (K, J)", "−60", RED),
            ("Kız Almaz (her Q)", "−100", RED), ("Rıfkı (♥ Papaz)", "−320", RED), ("Son İki (her levha)", "−180", RED),
            ("Koz (her levha)", "+50", GREEN)]
    return score_table("King puanları", rows, 22)


def king_trump():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "Koz oyunu: her levha +50")
    for i in range(4):
        card(im, 100 + i * 32, 130, "", "S", 72, 102, back=True, rot=(i - 1.5) * 5)
    arrow(d, (300, 180), (390, 180), width=6)
    badge(im, 520, 180, "+50 × levha", GREEN, 28)
    text(d, (W / 2, 360), "3 ceza + 2 koz seçme hakkın var", 24, INK, True, "mm")
    text(d, (W / 2, 410), "Her ceza oyunu en çok iki kez oynanır", 21, SOFT, anchor="mm")
    return im


def pis_special():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "Özel kartlar")
    items = [("7", "H", "Sıradaki 3 kart çeker"), ("8", "C", "Sıradaki atlanır"), ("A", "S", "Sıradaki atlanır"),
             ("10", "D", "Yön değişir"), ("J", "S", "Her kartın üstüne, rengi sen seç")]
    for i, (r, s, t) in enumerate(items):
        y = 84 + i * 88
        card(im, 70, y, r, s, 54, 76)
        text(d, (160, y + 38), t, 24, INK, True, "lm")
    return im


def elimination(title, foot):
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, title)
    players = [("Ali", 38), ("Sen", 64), ("Cemal", 92), ("Hasan", 118)]
    for i, (n, p) in enumerate(players):
        y = 110 + i * 82
        text(d, (60, y + 18), n, 24, INK, True, "lm")
        d.rounded_rectangle((180, y, 640, y + 36), 10, fill=(232, 220, 196))
        w = int(460 * min(p, 130) / 130)
        d.rounded_rectangle((180, y, 180 + w, y + 36), 10, fill=RED if p > 101 else (120, 160, 90))
        text(d, (190 + w, y + 18), str(p), 20, INK, True, "lm")
    x101 = 180 + int(460 * 101 / 130)
    d.line((x101, 96, x101, 446), fill=RED, width=3)
    text(d, (x101, 84), "101", 22, RED, True, "mm")
    badge(im, 520, 476, "101'i geçen elenir", (176, 60, 40), 22)
    text(d, (60, 476), foot, 20, SOFT, anchor="lm", italic=True)
    return im


def konken_turn():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "Desteden çek ya da yerden al")
    for i in range(5):
        card(im, 120 + i * 3, 120 - i * 3, "", "S", 84, 120, back=True)
    text(d, (165, 280), "Deste", 22, SOFT, True, "mm")
    card(im, 470, 120, "8", "D", 84, 120)
    text(d, (512, 280), "Yerdeki kart", 22, SOFT, True, "mm")
    text(d, (W / 2, 350), "ya da", 22, SOFT, anchor="mm", italic=True)
    text(d, (W / 2, 410), "Yerden aldığın kartı o el kullanmalısın.", 23, INK, True, "mm")
    text(d, (W / 2, 460), "Sonra bir kart at.", 22, SOFT, anchor="mm")
    return im


def konken_open():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "İlk açılış en az 51")
    for i, r in enumerate(("9", "10", "J", "Q")):
        card(im, 70 + i * 52, 100, r, "H", 64, 90)
    text(d, (420, 145), "= 9+10+10+10 = 39", 22, INK, True, "lm")
    for i, s in enumerate("SDC"):
        card(im, 70 + i * 52, 230, "5", s, 64, 90)
    text(d, (420, 275), "= 15", 22, INK, True, "lm")
    d.line((410, 340, 640, 340), fill=INK, width=3)
    text(d, (420, 375), "54", 36, GREEN, True, "lm")
    badge(im, 580, 375, "Açılır!")
    text(d, (W / 2, 470), "Joker her kartın yerine geçer", 21, SOFT, anchor="mm", italic=True)
    return im


def dice_sum():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "En büyük toplam kazanır")
    rows = [("Ali", 3, 4), ("Sen", 6, 5), ("Cemal", 2, 6), ("Hasan", 5, 4)]
    for i, (n, a, b) in enumerate(rows):
        y = 96 + i * 98
        text(d, (60, y + 34), n, 24, INK, True, "lm")
        die(im, 200, y, a, 64, rot=-6); die(im, 290, y + 4, b, 64, rot=8)
        text(d, (400, y + 34), f"= {a + b}", 28, GREEN if a + b == 11 else INK, True, "lm")
        if a + b == 11:
            badge(im, 580, y + 34, "Potu alır!", GREEN)
    return im


def barbut_combos():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "Kazandıran ve yakan zarlar")
    text(d, (60, 96), "Kazandırır", 26, GREEN, True)
    for i, (a, b) in enumerate(((6, 6), (5, 5), (3, 3), (6, 5))):
        x = 60 + i * 160
        die(im, x, 140, a, 58); die(im, x + 66, 140, b, 58)
    text(d, (60, 260), "Yakar", 26, RED, True)
    for i, (a, b) in enumerate(((1, 1), (2, 2), (1, 2))):
        x = 60 + i * 160
        die(im, x, 304, a, 58); die(im, x + 66, 304, b, 58)
    text(d, (W / 2, 450), "Ötekilerde sıra geçer", 24, SOFT, True, "mm")
    text(d, (W / 2, 492), "Yanmayan tek oyuncu kalırsa o kazanır", 21, SOFT, anchor="mm", italic=True)
    return im


def tavla_board(title, mode):
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, title)
    bx0, by0, bx1, by1 = 60, 84, 660, 470
    shadow_box(im, (bx0, by0, bx1, by1), 10, (92, 54, 30))
    d.rectangle((bx0 + 14, by0 + 14, bx1 - 14, by1 - 14), fill=(226, 204, 160))
    mid = (bx0 + bx1) / 2
    d.rectangle((mid - 14, by0 + 14, mid + 14, by1 - 14), fill=(92, 54, 30))
    pw = (mid - 14 - bx0 - 14) / 6
    for half in range(2):
        left = bx0 + 14 if half == 0 else mid + 14
        for i in range(6):
            x = left + i * pw
            col = (140, 40, 28) if (i + half) % 2 == 0 else (40, 34, 30)
            d.polygon([(x, by0 + 14), (x + pw, by0 + 14), (x + pw / 2, by0 + 170)], fill=col)
            col2 = (40, 34, 30) if (i + half) % 2 == 0 else (140, 40, 28)
            d.polygon([(x, by1 - 14), (x + pw, by1 - 14), (x + pw / 2, by1 - 170)], fill=col2)

    def checker(px, py, white=True):
        d.ellipse((px - 19, py - 19, px + 19, py + 19), fill=(244, 238, 220) if white else (176, 38, 32), outline=(60, 40, 30), width=2)

    def stack(point, n, white, top):
        half = 0 if point < 6 else 1
        i = point % 6
        left = bx0 + 14 if half == 0 else mid + 14
        x = left + i * pw + pw / 2
        for k in range(n):
            y = by0 + 34 + k * 38 if top else by1 - 34 - k * 38
            checker(x, y, white)
        return x
    if mode == "move":
        stack(0, 2, True, False)
        x1 = stack(3, 1, False, False)
        stack(7, 3, False, True)
        stack(10, 2, True, True)
        d.line((bx0 + 14 + pw / 2, by1 - 80, x1, by1 - 110), fill=(30, 140, 60), width=5)
        arrow(d, (x1 - 40, by1 - 110), (x1, by1 - 70), fill=(30, 140, 60))
        die(im, 470, 230, 3, 54); die(im, 540, 236, 5, 54)
        badge(im, 330, 280, "Tek pula gel: kır!", (176, 60, 40))
    elif mode == "bar":
        checker(mid, (by0 + by1) / 2 - 22, False)
        checker(mid, (by0 + by1) / 2 + 22, True)
        stack(8, 2, False, True); stack(2, 3, True, False)
        badge(im, mid, (by0 + by1) / 2 + 80, "Kırık pul önce girer", (120, 80, 40))
    else:
        for p, n in ((6, 4), (7, 3), (8, 4), (9, 4)):
            stack(p, n, False, True)
        badge(im, mid, (by0 + by1) / 2 + 30, "MARS  ×2", (176, 60, 40), 34)
        shadow_box(im, (mid - 210, (by0 + by1) / 2 + 74, mid + 210, (by0 + by1) / 2 + 122), 12, (250, 242, 222), outline=(190, 160, 120))
        text(d, (mid, (by0 + by1) / 2 + 98), "Hiç pul çıkaramayan: bahis iki kat", 22, INK, True, "mm")
    return im


def tavla_intro():
    im = tavla_board("Tavla", "move")
    return im


# ---------- Sayfa listesi ----------

# ---------- Dart ve bilardo ----------
SPOR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Resources", "Spor")


def dart_board():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "Halkalar ve puanlar")
    board = Image.open(os.path.join(SPOR, "tahta.jpg")).convert("RGBA").resize((400, 400), Image.LANCZOS)
    mask = Image.new("L", (400, 400), 0)
    ImageDraw.Draw(mask).ellipse((3, 3, 397, 397), fill=255)
    im.paste(board, (28, 104), mask)
    cx, cy, k = 228, 304, 200 / 225.5
    rows = [("Çift halka", "sayı × 2", BLU, (164, -20)), ("Üçlü halka", "sayı × 3", RED, (102, 6)),
            ("Yeşil merkez", "25 puan", GREEN, (12, -6)), ("Kırmızı merkez", "50 puan, çift sayılır", RED, (0, 0))]
    for i, (name, worth, color, (x, y)) in enumerate(rows):
        ty = 124 + i * 92
        text(d, (470, ty), name, 26, color, True)
        text(d, (470, ty + 32), worth, 20, SOFT)
        d.line((462, ty + 20, cx + x * k, cy + y * k), fill=(255, 255, 255), width=6)
        d.line((462, ty + 20, cx + x * k, cy + y * k), fill=color, width=3)
        d.ellipse((cx + x * k - 5, cy + y * k - 5, cx + x * k + 5, cy + y * k + 5), fill=color, outline=(255, 255, 255))
    text(d, (470, 490), "En yüksek ok: T20 = 60", 20, INK, True)
    return im


def dart_finish():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "Bitiriş örnekleri")
    rows = [("170", ["T20", "T20", "BULL"]), ("100", ["T20", "D20"]), ("60", ["20", "D20"]), ("40", ["D20"]), ("32", ["D16"])]
    text(d, (92, 104), "Kalan", 20, SOFT); text(d, (250, 104), "Atılacak oklar", 20, SOFT)
    for i, (left, way) in enumerate(rows):
        y = 138 + i * 66
        text(d, (118, y + 25), left, 34, INK, True, "mm")
        for j, w in enumerate(way):
            color = RED if w[0] == "T" else GREEN if w[0] in "DB" else INK
            shadow_box(im, (250 + j * 130, y, 366 + j * 130, y + 50), 12, (255, 251, 240), color, 4, (2, 3))
            text(ImageDraw.Draw(im), (308 + j * 130, y + 25), w, 26, color, True, "mm")
        d = ImageDraw.Draw(im)
    text(d, (W // 2, 492), "Son ok hep yeşil: çift ya da kırmızı merkez", 22, GREEN, True, "mm")
    return im


def ball(im, n, x, y, size=66):
    sheet = Image.open(os.path.join(SPOR, "simge.png")).convert("RGBA")
    c = sheet.width // 8
    b = sheet.crop((n % 8 * c, n // 8 * c, n % 8 * c + c, n // 8 * c + c)).resize((size, size), Image.LANCZOS)
    im.paste(b, (int(x - size / 2), int(y - size / 2)), b)


def pool_groups():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "Takımlar")
    for i, (name, first, color) in enumerate((("Düzler", 1, RED), ("Çizgililer", 9, BLU))):
        y = 150 + i * 138
        text(d, (60, y - 44), name, 26, color, True)
        for j in range(7):
            ball(im, first + j, 100 + j * 86, y + 30, 74)
    ball(im, 8, 100, 446, 88)
    text(d, (164, 420), "Siyah sekiz: yedi topun bitince", 24, INK, True)
    text(d, (164, 452), "Onu sokan maçı kazanır, erken sokan kaybeder", 20, SOFT)
    return im


def pool_fouls():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "Faul sayılanlar")
    rows = [(0, "Beyaz deliğe girdi"), (12, "Önce rakibin topuna değdi"), (3, "Hiçbir topa değmedi"), (5, "Değdi ama hiçbir top banda gitmedi")]
    for i, (n, s) in enumerate(rows):
        y = 146 + i * 76
        ball(im, n, 110, y, 60)
        cross(d, 150, y + 18, 18)
        text(d, (196, y), s, 25, INK, True, "lm")
    shadow_box(im, (60, 442, W - 60, 506), 14, (222, 238, 224), GREEN, 4, (2, 3))
    text(ImageDraw.Draw(im), (W // 2, 474), "Ceza: beyaz top rakibin eline geçer", 25, GREEN, True, "mm")
    return im


def pool_carom():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "Örnek bir sayı")
    x0, y0, x1, y1 = 70, 116, 650, 406
    shadow_box(im, (x0 - 22, y0 - 22, x1 + 22, y1 + 22), 16, (92, 52, 28))
    d = ImageDraw.Draw(im)
    d.rectangle((x0, y0, x1, y1), fill=(34, 104, 60), outline=(22, 74, 42), width=6)
    way = [(170, 352), (424, 250), (548, 122), (644, 214), (470, 400), (300, 190)]
    for a, b in zip(way, way[1:]):
        d.line((*a, *b), fill=(250, 246, 230), width=4)
    for i, (x, y) in enumerate(way[2:5]):
        d.ellipse((x - 17, y - 17, x + 17, y + 17), fill=RED, outline=(255, 255, 255), width=2)
        text(d, (x, y), str(i + 1), 20, (255, 255, 255), True, "mm")
    ball(im, 16, *way[0], 40); ball(im, 18, 440, 228, 40); ball(im, 17, 286, 176, 40)
    text(d, (W // 2, 462), "Beyaz önce kırmızıya değer, üç bant görür, sarıya ulaşır", 23, INK, True, "mm")
    text(d, (W // 2, 498), "Üç bant ikinci toptan önce tamamlanmalı", 20, SOFT, False, "mm")
    return im


# ---------- Eğlence masaları ----------

SEAT = [(198, 43, 43), (31, 95, 174), (43, 138, 69), (224, 164, 23)]


def speech(im, x, y, s, fill=(250, 242, 222), ink=INK, size=24, tail=1):
    """Konuşma balonu; tail kuyruğun yönü (sola -1, sağa 1)."""
    d = ImageDraw.Draw(im)
    w = font(size, True).getlength(s) + 40
    shadow_box(im, (x - w / 2, y - 27, x + w / 2, y + 27), 18, fill, outline=(150, 118, 78))
    d.polygon([(x + tail * 18, y + 25), (x + tail * 46, y + 25), (x + tail * 52, y + 48)], fill=fill)
    text(d, (x, y - 1), s, size, ink, True, "mm")


def tombala_prizes():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "Çinkolar ve tombala")
    rows = [[0, 12, 0, 34, 41, 0, 68, 0, 85], [7, 0, 25, 0, 0, 53, 60, 74, 0], [0, 19, 28, 0, 46, 0, 0, 77, 90]]
    x0, y0, cw, ch = 72, 96, 64, 58
    shadow_box(im, (x0 - 8, y0 - 8, x0 + cw * 9 + 8, y0 + ch * 3 + 8), 10, (190, 44, 40))
    for r, row in enumerate(rows):
        for c, n in enumerate(row):
            box = (x0 + c * cw + 2, y0 + r * ch + 2, x0 + (c + 1) * cw - 2, y0 + (r + 1) * ch - 2)
            d.rectangle(box, fill=(250, 240, 214) if n else (206, 70, 60))
            if not n:
                continue
            cx, cy = (box[0] + box[2]) / 2, (box[1] + box[3]) / 2
            text(d, (cx, cy - 1), str(n), 28, INK, True, "mm")
            if r == 0 or n in (7, 25, 53):
                d.ellipse((cx - 25, cy - 25, cx + 25, cy + 25), outline=(226, 60, 40), width=6)
    d.rectangle((x0 - 2, y0 - 1, x0 + cw * 9 + 2, y0 + ch + 1), outline=(236, 180, 40), width=5)
    for i, (name, share, sub, col) in enumerate([("1. çinko", "%15", "bir satır", (176, 128, 40)), ("2. çinko", "%25", "iki satır", (60, 110, 150)), ("Tombala", "%60", "bütün kart", GREEN)]):
        y = 316 + i * 66
        w = 100 + int(share[1:]) * 5
        shadow_box(im, (190, y, 190 + w, y + 46), 12, col)
        text(d, (174, y + 22), name, 24, INK, True, "rm")
        text(d, (206, y + 22), share, 26, (255, 250, 238), True, "lm")
        text(d, (204 + w, y + 22), sub, 20, SOFT, anchor="lm")
    return im


def pawn(im, x, y, col, s=1.0):
    d = ImageDraw.Draw(im)
    dark = tuple(int(c * .7) for c in col)
    d.ellipse((x - 21 * s, y - 7 * s, x + 21 * s, y + 9 * s), fill=dark)
    d.polygon([(x - 18 * s, y), (x + 18 * s, y), (x + 7 * s, y - 40 * s), (x - 7 * s, y - 40 * s)], fill=col)
    d.ellipse((x - 11 * s, y - 45 * s, x + 11 * s, y - 36 * s), fill=dark)
    d.ellipse((x - 13 * s, y - 67 * s, x + 13 * s, y - 41 * s), fill=col)
    d.ellipse((x - 7 * s, y - 62 * s, x - 1 * s, y - 55 * s), fill=(255, 240, 230))


def spots(d, y, xs, r=27, fills=None):
    d.line((xs[0], y, xs[-1], y), fill=(120, 90, 58), width=4)
    for i, x in enumerate(xs):
        f = (fills or {}).get(i, (250, 242, 222))
        d.ellipse((x - r, y - r * .72, x + r, y + r * .72), fill=f, outline=(90, 62, 38), width=3)


def kizma_kick():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "Kırmak ve eve girmek")
    xs = [110, 200, 290, 380, 470, 560]
    die(im, 60, 92, 3, 50, 8)
    spots(d, 210, xs)
    pawn(im, xs[1], 208, SEAT[0]); pawn(im, xs[4], 208, SEAT[1])
    d.arc((xs[1] + 6, 100, xs[4] - 6, 250), 190, 350, fill=GREEN, width=6)
    arrow(d, (xs[4] - 22, 146), (xs[4] - 12, 164), GREEN, 6)
    d.arc((xs[4], 96, 690, 240), 200, 330, fill=RED, width=5)
    text(d, (650, 232), "başa", 22, RED, True, "mm"); text(d, (650, 258), "döner", 22, RED, True, "mm")
    text(d, (W / 2, 278), "Rakibin üstüne gelen kırar", 24, INK, True, "mm")
    d.line((80, 308, 640, 308), fill=(190, 160, 120), width=2)
    xs = [120, 210, 300, 390, 480, 570]
    spots(d, 410, xs, fills={i: (214, 96, 88) for i in range(2, 6)})
    for i in range(2, 6):
        text(d, (xs[i], 410), str(i - 1), 22, (255, 244, 230), True, "mm")
    pawn(im, xs[1], 408, SEAT[0]); pawn(im, xs[4], 408, SEAT[0])
    d.arc((xs[1] + 6, 316, xs[3] - 4, 446), 195, 345, fill=GREEN, width=6)
    arrow(d, (xs[3] - 20, 354), (xs[3] - 8, 372), GREEN, 6)
    cross(d, xs[5], 372, 13)
    text(d, (W / 2, 474), "Evde piyon atlanmaz, tam sayı gerekir", 24, INK, True, "mm")
    text(d, (W / 2, 508), "Evdeki piyonu kimse kıramaz", 20, SOFT, anchor="mm")
    return im


def blof_lay():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "Kapalı at, sayıyı söyle")
    for i, (r, s) in enumerate([("3", "S"), ("7", "H"), ("7", "C"), ("9", "D"), ("J", "S"), ("K", "H")]):
        card(im, 92 + i * 92, 388 - (40 if i in (1, 3) else 0), r, s, 84, 118)
    for i in range(2):
        card(im, 300 + i * 34, 196, "", "S", 78, 110, back=True, rot=6 - i * 9)
    arrow(d, (230, 340), (318, 300), GREEN, 5); arrow(d, (408, 340), (372, 300), GREEN, 5)
    speech(im, 330, 118, "“İki tane yedi”")
    text(d, (560, 226), "Biri 7, biri 9:", 22, SOFT, anchor="mm")
    text(d, (560, 256), "bu bir blöf", 26, RED, True, "mm")
    return im


def blof_call():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "“Blöf!” deyince")
    for k, (cards, title, sub, col) in enumerate([([("7", "H"), ("9", "D")], "Yalan", "yığını atan alır", RED), ([("7", "H"), ("7", "S")], "Doğru", "yığını sen alırsın", GREEN)]):
        x = 190 + k * 340
        shadow_box(im, (x - 150, 170, x + 150, 480), 16, (250, 242, 222), outline=(190, 160, 120))
        for i, (r, s) in enumerate(cards):
            card(im, x - 92 + i * 96, 196, r, s, 88, 124)
        badge(im, x, 372, title, col, 26)
        text(d, (x, 420), sub, 23, INK, True, "mm")
        text(d, (x, 450), "haklı çıkan yeni turu açar", 17, SOFT, anchor="mm")
    speech(im, W / 2, 112, "“İki tane yedi” … “Blöf!”", size=22, tail=-1)
    return im


def bilek_gauge():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "İbreyi ortada yakala")
    def bar(y, zone, at, label, note):
        x0, x1, c = 90, 630, 360
        shadow_box(im, (x0, y, x1, y + 50), 10, (34, 38, 36))
        half = (x1 - x0) / 2 * zone
        d.rectangle((c - half, y + 5, c + half, y + 45), fill=(38, 142, 84))
        d.rectangle((c - half * .35, y + 5, c + half * .35, y + 45), fill=(226, 184, 40))
        px = c + (x1 - x0) / 2 * at
        d.rectangle((px - 4, y - 9, px + 4, y + 59), fill=(255, 252, 244), outline=(80, 60, 40))
        text(d, (x0, y - 22), label, 22, INK, True, "lm"); text(d, (x1, y - 22), note, 20, SOFT, anchor="rm")
    bar(122, .30, .03, "Başlangıç", "geniş dilim, yavaş ibre")
    bar(232, .20, .15, "Üst üste isabet", "dilim daralır, ibre hızlanır")
    bar(342, .30, .62, "Kaçırınca", "dilim genişler, güç düşer")
    x = 176
    for k, col in (("Sarı", (190, 146, 20)), ("Yeşil", GREEN), ("Dışarısı", RED)):
        badge(im, x, 440, k, col, 21); x += 184
    text(d, (176, 478), "en güçlü itiş", 19, INK, anchor="mm"); text(d, (360, 478), "iyi itiş", 19, INK, anchor="mm"); text(d, (544, 478), "itmez, yorar", 19, INK, anchor="mm")
    key(im, 250, 494, "Space", h=40); text(d, (356, 513), "ya da sol tık", 20, INK, anchor="lm")
    return im


def sea_grid(im, x0, y0, n, cell, base=(24, 84, 116)):
    d = ImageDraw.Draw(im)
    shadow_box(im, (x0 - 8, y0 - 8, x0 + n * cell + 8, y0 + n * cell + 8), 8, (84, 50, 28))
    d.rectangle((x0, y0, x0 + n * cell, y0 + n * cell), fill=base)
    for i in range(n + 1):
        d.line((x0 + i * cell, y0, x0 + i * cell, y0 + n * cell), fill=(150, 190, 200), width=1)
        d.line((x0, y0 + i * cell, x0 + n * cell, y0 + i * cell), fill=(150, 190, 200), width=1)


def ship(im, x0, y0, cell, c, r, n, down=False, fill=(150, 162, 170)):
    d = ImageDraw.Draw(im)
    w, h = (cell * .56, cell * n - 10) if down else (cell * n - 10, cell * .56)
    x = x0 + c * cell + ((cell - w) / 2 if down else 5); y = y0 + r * cell + (5 if down else (cell - h) / 2)
    d.rounded_rectangle((x, y, x + w, y + h), min(w, h) / 2, fill=fill, outline=(50, 58, 62), width=3)
    for i in range(1, n):
        px, py = (x + w / 2, y + h * i / n) if down else (x + w * i / n, y + h / 2)
        d.ellipse((px - 5, py - 5, px + 5, py + 5), fill=(66, 76, 82))


def sea_place():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "Gemilerini diz")
    for k in range(2):
        x0, y0, cell = 60 + k * 330, 110, 45
        sea_grid(im, x0, y0, 6, cell)
        ship(im, x0, y0, cell, 0, 1, 4)
        if k == 0:
            ship(im, x0, y0, cell, 2, 3, 3); ship(im, x0, y0, cell, 0, 3, 2, True)
        else:
            ship(im, x0, y0, cell, 2, 2, 3, fill=(196, 92, 80)); ship(im, x0, y0, cell, 4, 3, 2, True, fill=(196, 92, 80))
        badge(im, x0 + 135, 412, "Olur" if k == 0 else "Olmaz", GREEN if k == 0 else RED, 24)
        text(d, (x0 + 135, 452), "arada boş kare var" if k == 0 else "gemiler birbirine değiyor", 20, INK, anchor="mm")
    key(im, 196, 480, "R", h=42); text(d, (254, 500), "ya da sağ tık: gemiyi çevirir", 20, INK, anchor="lm")
    return im


def sea_shoot():
    im = paper(); d = ImageDraw.Draw(im)
    heading(d, "Çiviler ne söyler?")
    x0, y0, cell = 60, 104, 50
    sea_grid(im, x0, y0, 8, cell, (14, 46, 34))
    ship(im, x0, y0, cell, 1, 1, 3, fill=(158, 42, 34))
    around = [(c, r) for r in (0, 1, 2) for c in range(0, 5) if not (r == 1 and 1 <= c <= 3)]
    def peg(c, r, hit):
        x, y = x0 + (c + .5) * cell, y0 + (r + .5) * cell
        d.ellipse((x - 11, y - 9, x + 11, y + 13), fill=(8, 26, 20))
        d.ellipse((x - 11, y - 12, x + 11, y + 10), fill=(226, 52, 34) if hit else (242, 240, 232))
        d.ellipse((x - 6, y - 8, x - 1, y - 3), fill=(255, 210, 200) if hit else (255, 255, 255))
    for c, r in around:
        peg(c, r, False)
    for c in (1, 2, 3):
        peg(c, 1, True)
    for c, r in ((6, 3), (1, 4), (3, 6), (6, 6)):
        peg(c, r, False)
    peg(5, 5, True)
    for c, r in ((4, 5), (6, 5), (5, 4), (5, 6)):
        x, y = x0 + c * cell, y0 + r * cell
        d.rectangle((x + 4, y + 4, x + cell - 4, y + cell - 4), outline=(240, 196, 60), width=4)
    for y, t, s in ((132, "Kırmızı", "isabet, bir daha at"), (212, "Beyaz", "karavana, sıra geçer"), (292, "Kızıl gemi", "battı, çevresi boş"), (372, "Sarı kareler", "şimdi buraları dene")):
        text(d, (490, y), t, 25, INK, True, "lm"); text(d, (490, y + 28), s, 20, SOFT, anchor="lm")
    return im


def pages(shots):
    def ph(g, name):
        for n in (name, "oturan.png", "genel_guney.png"):
            p = os.path.join(shots, f"shots_v2_g{g}", n)
            if os.path.exists(p):
                return lambda p=p: photo(p)
        return paper
    okey_keys = [(["Sol tık"], "Taşı al / bırak / at / işle"), (["G", "H"], "Perlere / çiftlere göre diz"),
                 (["Ctrl", "Tık"], "Çoklu taş seç"), (["F"], "Seçili taşları indir / işle"), (["V"], "Yere ser"),
                 (["Boşluk"], "Kuş bakışı"), (["Shift"], "Yakınlaş, atıkları aç"), (["Tab"], "Puan tablosu"), (["Esc"], "Oyun menüsü")]
    card_keys = lambda first: keys_page("Kontroller", [(["Sol tık"], first), (["Sağ tık"], "Seçimi bırak"), (["Alt"], "Basılı tut: etrafa bak"),
                                                        (["Tab"], "Puan tablosu"), (["Enter"], "Sohbet"), (["Esc"], "Oyun menüsü")])
    dice_keys = keys_page("Kontroller", [(["Sol tık"], "Sıran gelince zar at"), (["Enter"], "Zar at"), (["Zar At"], "Alttaki düğme"),
                                         (["Alt"], "Basılı tut: etrafa bak"), (["Esc"], "Oyun menüsü")])
    return {
        0: [ph(0, "oturan.png"), okey_indicator, okey_melds, okey_open, okey_turn,
            lambda: score_table("Puanlar (düşük iyi)", [("Biten", "−101", GREEN), ("Okey atarak / elden biten", "−202", GREEN),
                                                        ("Elini açmayan", "+202", RED), ("Açan: elde kalan taşlar", "toplamı", INK),
                                                        ("Elde kalan okey", "101", RED), ("Okey atmak (cezalı)", "+101", RED),
                                                        ("İşlenecek taşı atmak", "+101", RED)], 22),
            lambda: keys_page("Kontroller", okey_keys)],
        1: [ph(1, "oturan.png"), pisti_capture, pisti_pisti, pisti_points, ph(1, "kartlar_ust.png")],
        2: [ph(2, "oturan.png"), bj_values, bj_moves, ph(2, "krupiye_0.png"),
            lambda: keys_page("Bahis koymak", [(["Sürükle"], "Çubukla miktarı seç ya da yaz"), (["Sol tık"], "Bahis halkasına fiş koy"),
                                               (["Sağ tık"], "Fişi geri al"), (["1", "2", "3", "4", "5"], "Hamle kısayolları"),
                                               (["Alt"], "Basılı tut: etrafa bak"), (["Esc"], "Oyun menüsü")])],
        3: [ph(3, "oturan.png"), poker_ranks,
            lambda: flow("Bahis turları", [("Körler", "küçük ve büyük kör"), ("Dağıtım", "2 kapalı kart"), ("Flop", "ortaya 3 kart"),
                                           ("Turn", "4. kart"), ("River", "5. kart"), ("Açma", "en iyi el kazanır")],
                         "Her turda: Pas · Gör · Artır · Çekil"),
            ph(3, "masa_ust_0.png"), ph(3, "arayuz.png")],
        4: [ph(4, "cark_0.png"), roulette_bets, ph(4, "masa_ust_0.png"), ph(4, "krupiye_0.png")],
        5: [ph(5, "oturan.png"), batak_bid, batak_trick, batak_bury, lambda: card_keys("Kartı at (gömmede seç)")],
        6: [ph(6, "oturan.png"), king_penalties, king_trump, lambda: card_keys("Kartı at")],
        7: [ph(7, "oturan.png"), pis_special, lambda: elimination("Ceza ve elenme", "Son kalan potu alır"), lambda: card_keys("Kartı at, desteden çek")],
        8: [ph(8, "oturan.png"), konken_turn, konken_open, lambda: elimination("Ceza ve elenme", "Son kalan maçı alır"),
            lambda: card_keys("Kartı seç / at")],
        9: [ph(9, "oturan.png"), dice_sum, lambda: dice_keys],
        10: [ph(10, "oturan.png"), barbut_combos, lambda: dice_keys],
        11: [ph(11, "masa_ust_0.png"), lambda: tavla_board("Pulları oynamak", "move"), lambda: tavla_board("Kırık pul", "bar"),
             lambda: tavla_board("Mars", "mars"), ph(11, "yan_0.png")],
        14: [ph(14, "hat.png"), dart_board, ph(14, "dart_y1.png"), dart_finish],
        15: [ph(15, "masa.png"), pool_groups, ph(15, "nisan_sade.png"), pool_fouls, pool_carom],
        16: [ph(16, "yan.png"), ph(16, "kart.png"), tombala_prizes],
        17: [ph(17, "yan.png"), ph(17, "masa_ust2.png"), kizma_kick],
        18: [ph(18, "yan.png"), blof_lay, blof_call],
        19: [ph(19, "yandan_3.png"), bilek_gauge],
        20: [ph(20, "yan2.png"), sea_place, sea_shoot],
    }


def main():
    shots, out = sys.argv[1], sys.argv[2]
    os.makedirs(out, exist_ok=True)
    only = [int(a) for a in sys.argv[3:]]        # istenirse yalnız verilen oyunlar
    for g, makers in pages(shots).items():
        if only and g not in only:
            continue
        for i, make in enumerate(makers):
            im = make()
            if callable(im):
                im = im()
            im.convert("RGB").save(os.path.join(out, f"g{g}_{i + 1}.jpg"), quality=86, optimize=True)
            print(f"g{g}_{i + 1}")


if __name__ == "__main__":
    main()
