# Mekânlara asılan on tablo: sahneler PIL ve numpy ile çizilir, hepsine aynı yağlıboya fırça izi ve tuval dokusu verilir.
# Kullanım (depo kökünden): python Tools/Mekan/tablo.py
import numpy as np, os
from PIL import Image, ImageDraw, ImageFilter
from scipy.ndimage import gaussian_filter as gf, uniform_filter as uf, map_coordinates, zoom
W, H = 960, 680; OUT = 'Assets/Resources/Mekan/'; SRC = 'Assets/Resources/Mobil/'
os.makedirs(OUT, exist_ok=True)
y, x = np.mgrid[0:H, 0:W].astype(np.float32); u, v = x / W, y / H
hx = lambda h: np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)], np.float32)
def grad(*st):
    p = [a for a, _ in st]; return np.dstack([np.interp(v, p, [hx(c)[k] for _, c in st]) for k in range(3)]).astype(np.float32)
def noise(s, seed, sy=None):
    sy = sy or s; g = np.random.RandomState(seed); return zoom(g.rand(int(H / sy) + 4, int(W / s) + 4), (sy, s), order=3)[:H, :W].astype(np.float32)
def fbm(s, seed): return .5 * noise(s, seed) + .27 * noise(s / 2, seed + 1) + .15 * noise(s / 4, seed + 2) + .08 * noise(s / 8, seed + 3)
def mask(draw, blur=1.2):
    m = Image.new('L', (W * 2, H * 2)); draw(ImageDraw.Draw(m)); m = m.resize((W, H), Image.LANCZOS)
    return gf(np.asarray(m, np.float32) / 255, blur)[..., None]
def lay(i, m, c): return i * (1 - m) + (hx(c) if isinstance(c, str) else c) * m
def poly(i, pts, c, blur=1.2): return lay(i, mask(lambda d: d.polygon([(a * W * 2, b * H * 2) for a, b in pts], 255), blur), c)
def oval(i, cx, cy, rx, ry, c, blur=1.2): return lay(i, mask(lambda d: d.ellipse([(cx - rx) * W * 2, (cy - ry) * H * 2, (cx + rx) * W * 2, (cy + ry) * H * 2], 255), blur), c)
def line(i, pts, w, c, blur=1): return lay(i, mask(lambda d: d.line([(a * W * 2, b * H * 2) for a, b in pts], 255, int(w * W * 2), 'curve'), blur), c)
def side(c, k=.45):          # soldan ışık alan silindir gölgesi
    return lambda x0, x1: hx(c) * (1.18 - k * 1.6 * np.clip((u - x0) / (x1 - x0), 0, 1) + .12 * np.exp(-((u - x0 - .25 * (x1 - x0)) / (.08 * (x1 - x0))) ** 2))[..., None]

def oil(i, r=5, strokes=1.0, seed=1):
    """Kuwahara süzgeci: rengi dört komşu bölgeden en durgun olanından alır; sonra fırça izi ve tuval."""
    i = np.clip(i, 0, 1); g = i.mean(2); best = np.full((H, W), 9., np.float32); o = i.copy(); m = uf(g, 2 * r + 1); s = uf(g * g, 2 * r + 1) - m * m
    c = np.dstack([uf(i[..., k], 2 * r + 1) for k in range(3)])
    for dy, dx in ((-r, -r), (-r, r), (r, -r), (r, r), (0, -r), (0, r), (-r, 0), (r, 0)):
        t = np.roll(s, (dy, dx), (0, 1)); b = t < best; best = np.where(b, t, best); o = np.where(b[..., None], np.roll(c, (dy, dx), (0, 1)), o)
    gy, gx = np.gradient(gf(g, 5)); a = np.arctan2(gx, -gy) + (fbm(160, seed) - .5) * 2.4; n = np.random.RandomState(seed).rand(H, W).astype(np.float32); k = np.zeros_like(n)
    for q in range(-9, 10): k += map_coordinates(n, [np.clip(y + np.sin(a) * q * 1.3, 0, H - 1), np.clip(x + np.cos(a) * q * 1.3, 0, W - 1)], order=1)
    k = gf(k / 19, .7) - .5; ey = np.gradient(k, axis=0)
    can = (np.sin(x * 2.1) * np.sin(y * 2.1)) * .012
    return np.clip(o * (1 + (k * 1.5 + ey * 2.6) * strokes)[..., None] + can[..., None], 0, 1)
def crop(name, box):
    im = Image.open(SRC + name + '.jpg').convert('RGB'); w, h = im.size; b = [int(box[0] * w), int(box[1] * h), int(box[2] * w)]; b.append(int(b[1] + (b[2] - b[0]) * H / W))
    return np.asarray(im.crop(b).resize((W, H), Image.LANCZOS), np.float32) / 255
def save(n, i, **k):
    i = oil(i, **k); e = np.minimum(np.minimum(u, 1 - u) * W, np.minimum(v, 1 - v) * H); i *= (.86 + .14 * np.clip(e / 60, 0, 1))[..., None]
    Image.fromarray((i * 255).astype('uint8')).save(OUT + f't{n}.jpg', quality=91)

def bosphorus(): save(0, crop('w0', (0, .415, 1)), r=4)
def night():
    i = grad((0, '0B1238'), (.6, '24408A'), (.82, '5A6AAE'), (1, '1A1E3A')); f = fbm(300, 5); sw = np.sin((f * 9 + u * 3 - v * 2) * 3.1)
    i = i * (1 + .28 * sw[..., None]) + np.clip(sw, 0, 1)[..., None] ** 4 * hx('8FB4F0') * .22
    for cx, cy, r in ((.80, .2, .075), (.18, .16, .03), (.34, .3, .024), (.5, .12, .034), (.64, .33, .022), (.1, .38, .02), (.42, .46, .018), (.93, .45, .02)):
        d = np.hypot((u - cx) * W / H, v - cy); w = np.exp(-(d / r) ** 2) + .55 * np.exp(-((d - r * 1.9) / (r * .5)) ** 2) + .3 * np.exp(-((d - r * 3) / (r * .6)) ** 2); i += w[..., None] * hx('FFE08A') * .8
    i = poly(i, [(0, .78), (.2, .66), (.42, .74), (.66, .62), (1, .74), (1, 1), (0, 1)], '16224A', 4); i = poly(i, [(0, .9), (.3, .82), (.62, .88), (1, .8), (1, 1), (0, 1)], '0D1530', 3)
    g = np.random.RandomState(3)
    for k in range(26):
        a, b = g.uniform(.3, .95), g.uniform(.80, .95); s = g.uniform(.012, .022); i = poly(i, [(a, b), (a + s * 2, b), (a + s * 2, b - s * 2), (a + s, b - s * 3.4), (a, b - s * 2)], '1E2C58'); i = poly(i, [(a + s * .6, b - s * .5), (a + s * 1.3, b - s * .5), (a + s * 1.3, b - s * 1.5), (a + s * .6, b - s * 1.5)], 'FFC75A')
    i = poly(i, [(.08, 1), (.1, .7), (.13, .44), (.16, .24), (.19, .46), (.215, .72), (.24, 1)], '0A1622', 3); save(1, i, r=4, strokes=1.7)
def tulips(): save(2, crop('w5', (0, .635, 1)), r=4)
def citymap():
    i = crop('harita', (.0, .28, 1)); g = i.mean(2, keepdims=True); sea = np.clip((i[..., 2:3] - i[..., 0:1]) * 4 - .5, 0, 1); red = np.clip((i[..., 0:1] - i[..., 2:3]) * 5, 0, 1); p = hx('E8D3A4') * (.72 + g * 1.5); o = p * (1 - sea) + hx('8FA9A0') * (.8 + g * .6) * sea
    o = lay(o, red, 'A8301E'); o *= (.86 + .28 * fbm(220, 8))[..., None]
    for a in (.25, .5, .75): o *= (1 - .10 * np.exp(-((u - a) * W / 3) ** 2))[..., None]
    c = (.87, .2); 
    for k in range(16):
        t = k * np.pi / 8; r = .075 if k % 4 == 0 else .045; o = poly(o, [(c[0] + np.sin(t) * r, c[1] - np.cos(t) * r * W / H), (c[0] + np.sin(t + .3) * .014, c[1] - np.cos(t + .3) * .02), (c[0], c[1])], '6A3A1E' if k % 2 else '3A2A1E', .6)
    e = np.minimum(np.minimum(u * W, (1 - u) * W), np.minimum(v * H, (1 - v) * H)); o = lay(o, ((e > 22) & (e < 27) | (e > 33) & (e < 35))[..., None].astype(np.float32), '6A4A2A'); save(3, o, r=2, strokes=.5)
def tea():
    i = grad((0, '7A2A1E'), (.55, 'A8482A'), (.62, '5A2A18'), (1, '3A1A10')) * (.8 + .4 * fbm(200, 2))[..., None]
    i = poly(i, [(0, .66), (1, .58), (1, 1), (0, 1)], '1F5A5A', 2) * (.85 + .3 * fbm(60, 4))[..., None]
    for k in range(9): i = line(i, [(k * .13 - .1, 1), (k * .11 + .06, .6)], .004, '2F7A74', 1.5)
    i = oval(i, .47, .82, .23, .075, '1A2E2E', 9); i = oval(i, .5, .80, .2, .065, 'E8E0D0'); i = oval(i, .5, .795, .17, .052, 'C83A2A'); i = oval(i, .5, .79, .155, .045, 'F0E8DA'); i = oval(i, .5, .785, .09, .026, 'C0B49E', 2)
    p = [(-.075, .28), (-.07, .36), (-.045, .47), (-.052, .58), (-.07, .68), (-.062, .76), (-.04, .785)]; gl = [(.5 + a, b) for a, b in p] + [(.5 - a, b) for a, b in reversed(p)]
    tea_ = [(.5 + a * .93, b) for a, b in p[1:]] + [(.5 - a * .93, b) for a, b in reversed(p[1:])]
    i = lay(i, mask(lambda d: d.polygon([(a * W * 2, b * H * 2) for a, b in gl], 255)) * .5, 'F0D8C0'); s = np.clip((u - .43) / .14, 0, 1); col = hx('B8340C')[None, None] * (1.25 - .7 * s)[..., None] + hx('FF9A2A') * (np.exp(-((s - .3) / .12) ** 2) * .5)[..., None]
    i = lay(i, mask(lambda d: d.polygon([(a * W * 2, b * H * 2) for a, b in tea_], 255)), col); i = oval(i, .5, .36, .066, .018, 'E8702A'); i = line(i, [(.443, .3), (.462, .46), (.448, .6), (.446, .7)], .006, 'FFF4E0', 1.5); i = oval(i, .5, .285, .075, .018, 'D8B8A0', 1); i = oval(i, .5, .285, .066, .013, '9A4A30')
    for a, b in ((.66, .8), (.71, .83)): i = poly(i, [(a, b), (a + .04, b - .02), (a + .055, b + .02), (a + .012, b + .045)], 'FBF6EA'); i = poly(i, [(a + .012, b + .045), (a + .055, b + .02), (a + .055, b + .05), (a + .014, b + .075)], 'C8BCA8')
    i = line(i, [(.3, .86), (.42, .80), (.5, .79)], .007, 'D8D8DC'); i = oval(i, .29, .865, .03, .016, 'C8C8CC')
    for k in range(3): i = lay(i, np.clip(np.exp(-((u - .5 - (k - 1) * .035 - .022 * np.sin(v * 22 + k * 2)) / .011) ** 2) * np.clip((.27 - v) * 6, 0, 1) * np.clip(v * 7, 0, 1), 0, 1)[..., None] * .33, 'FFE8D0')
    save(4, i, r=4)
def tram():
    i = grad((0, 'E8C890'), (.5, 'F0DAB0'), (.7, 'C8A880'), (1, '6A5A50')) * (.9 + .2 * fbm(200, 9))[..., None]; g = np.random.RandomState(6)
    for s in (0, 1):
        for k in range(5):
            d = k / 5; a = .02 + d * .33; b = a + .085 - d * .035; top = .02 + d * .3; bot = .8 - d * .2; c = ['B8644A', 'D8A868', '8A9AA0', 'C8886A', 'A89A80'][(k + s * 2) % 5]
            q = [(a, top), (b, top + .05), (b, bot - .04), (a, bot)]; q = [(1 - p, r) for p, r in q] if s else q; i = poly(i, q, hx(c) * (.95 - .22 * s))
            for r_ in range(5):
                yy = top + .06 + r_ * (bot - top) / 6; w = (b - a) * .3; cx = (a + b) / 2; cx = 1 - cx if s else cx; i = poly(i, [(cx - w, yy), (cx + w, yy), (cx + w, yy + .055 * (1 - d * .5)), (cx - w, yy + .055 * (1 - d * .5))], '4A3A3A' if g.rand() < .7 else 'FFE0A0')
    i = poly(i, [(.36, .62), (.64, .62), (1, 1), (0, 1)], '5A5054', 3)
    for a, b in ((.47, .32), (.53, .68)): i = line(i, [(a, .62), (b, 1)], .006, 'C8C0B8')
    i = oval(i, .5, .885, .23, .04, '2A2426', 8); i = line(i, [(.5, .0), (.5, .26)], .003, '2A2A2A'); i = line(i, [(.5, .27), (.44, .06)], .004, '2A2A2A')
    B = lambda p, c: poly(i, p, c); i = B([(.33, .32), (.36, .27), (.64, .27), (.67, .32), (.67, .86), (.33, .86)], 'B01C20'); i = B([(.33, .32), (.36, .27), (.64, .27), (.67, .32)], 'E8DEC8'); i = B([(.33, .33), (.67, .33), (.67, .60), (.33, .60)], 'E8DCC0'); i = B([(.62, .33), (.67, .33), (.67, .86), (.62, .86)], hx('8A1418'))
    for a, b in ((.35, .43), (.445, .555), (.57, .65)): i = B([(a, .36), (b, .36), (b, .57), (a, .57)], '3A4A5A'); i = B([(a + .008, .37), (a + .03, .37), (a + .012, .5), (a + .008, .5)], '9AB4C4')
    i = B([(.42, .285), (.58, .285), (.58, .325), (.42, .325)], '1A1A1A'); i = B([(.43, .293), (.57, .293), (.57, .317), (.43, .317)], 'FFD878')
    i = oval(i, .5, .70, .035, .05, 'D8B868'); i = oval(i, .5, .70, .028, .04, 'FFF6D0'); i = line(i, [(.33, .62), (.67, .62)], .006, 'D8B04A'); i = line(i, [(.33, .8), (.67, .8)], .005, 'D8B04A'); i = B([(.35, .86), (.65, .86), (.62, .9), (.38, .9)], '2A2628')
    d = np.hypot((u - .5) * W / H, v - .7); i += (np.exp(-(d / .09) ** 2) * .5)[..., None] * hx('FFE0A0'); save(5, i, r=4)
def lighthouse():
    i = grad((0, '2A3A6A'), (.35, '8A5A7A'), (.58, 'F0A060'), (.64, 'F8C880'), (.645, '3A5A7A'), (1, '12243A')); cl = np.clip(fbm(260, 12) * 1.8 - .85 + v * .3, 0, 1) * (v < .62); i = i * (1 - cl[..., None] * .55) + hx('F8B488') * cl[..., None] * .5
    wv = np.sin(v * 190 + fbm(90, 3) * 14) * np.clip((v - .64) * 6, 0, 1); i += wv[..., None] * hx('FFC890') * (.05 + .22 * np.exp(-((u - .3) / .13) ** 2))[..., None]
    i = oval(i, .3, .63, .045, .062, 'FFF0C0', 2) if False else i; d = np.hypot((u - .3) * W / H, v - .6); s = (v < .645); i += (np.exp(-(d / .05) ** 4) * s + .35 * np.exp(-(d / .2) ** 2))[..., None] * hx('FFE0A0')
    i = poly(i, [(.5, .8), (.56, .69), (.64, .665), (.72, .64), (.82, .66), (.92, .7), (1, .74), (1, 1), (.44, 1), (.47, .9)], '2A2A34', 2); i = poly(i, [(.5, .8), (.56, .69), (.64, .665), (.72, .645), (.70, .74), (.6, .82)], '6A5A5A', 3)
    t = [(.685, .66), (.70, .26), (.76, .26), (.775, .66)]; i = lay(i, mask(lambda q: q.polygon([(a * W * 2, b * H * 2) for a, b in t], 255)), side('F0E4D4')(.685, .775))
    for a, b in ((.34, .42), (.50, .58)): w = lambda q: .0075 * (.66 - q) / .4; i = lay(i, mask(lambda q: q.polygon([((.685 + 2 * w(a)) * W * 2, a * H * 2), ((.775 - 2 * w(a)) * W * 2, a * H * 2), ((.775 - 2 * w(b)) * W * 2, b * H * 2), ((.685 + 2 * w(b)) * W * 2, b * H * 2)], 255)), side('C0302A')(.685, .775))
    i = poly(i, [(.69, .262), (.77, .262), (.77, .245), (.69, .245)], '2A2A30'); i = poly(i, [(.71, .245), (.75, .245), (.75, .18), (.71, .18)], 'FFF0B0'); i = poly(i, [(.703, .18), (.73, .125), (.757, .18)], '8A2420')
    a = np.arctan2(v - .212, (u - .73) * W / H); b = np.exp(-((np.abs(a) - np.pi + .10) / .06) ** 2) + .8 * np.exp(-((a + .12) / .05) ** 2); r = np.hypot((u - .73) * W / H, v - .212); i += (b * np.exp(-r * 1.4) * .75)[..., None] * hx('FFF0B8') + (np.exp(-(r / .05) ** 2))[..., None] * hx('FFF0C0')
    save(6, i, r=4)
def vase():
    i = grad((0, '4A5A4A'), (.64, '6A7A5E'), (.66, '7A5236'), (1, '4A2E1C')) * (.8 + .4 * fbm(180, 14))[..., None]; i += (np.exp(-(((u - .28) / .3) ** 2 + ((v - .25) / .4) ** 2)) * .16)[..., None] * hx('FFF0C0'); i = oval(i, .56, .87, .2, .05, '2A1810', 10); g = np.random.RandomState(12)
    for k in range(11):
        a = -1.05 + k * .21; q = (.5 + np.sin(a) * .22, .36 - np.cos(a) * .24 * (.8 + .3 * g.rand())); i = line(i, [(.5, .5), (.5 + np.sin(a) * .1, .4), q], .005, '3A6A2A'); i = poly(i, [(q[0] + .02, q[1] + .09), (q[0] + .05, q[1] + .01), (q[0] + .035, q[1] + .1)], '4A7A34', 2)
        c = ['D8242A', 'F0B030', 'E8E0F0', 'D83A7A', 'E8602A'][k % 5]
        for s, dk in ((-.022, .82), (.022, .62), (0, 1.05)): i = poly(i, [(q[0] + s - .021, q[1] + .015), (q[0] + s - .014, q[1] - .055), (q[0] + s * .7, q[1] - .085), (q[0] + s + .016, q[1] - .05), (q[0] + s + .021, q[1] + .015), (q[0] + s * .5, q[1] + .045)], np.clip(hx(c) * dk, 0, 1))
    p = [(.05, .47), (.045, .5), (.032, .53), (.06, .59), (.1, .67), (.105, .73), (.085, .81), (.05, .86), (.055, .88)]; sh = [(.5 - a, b) for a, b in p] + [(.5 + a, b) for a, b in reversed(p)]; m = mask(lambda d: d.polygon([(a * W * 2, b * H * 2) for a, b in sh], 255)); base = side('F2EEE2', .4)(.395, .605)
    s = (u - .5) / np.interp(v, [b for a, b in p], [a for a, b in p]); th = np.arcsin(np.clip(s, -1, 1)); a = np.abs(np.sin(th * 4)); b = np.abs(((v - .5) * 7) % 1 - .5) * 2; motif = ((a - .75) ** 2 + (b - .5) ** 2 < .1) * 1.; red = ((a - .75) ** 2 + (b - .5) ** 2 < .022) * 1.; band = (np.abs(v - .56) < .008) | (np.abs(v - .82) < .009) | (np.abs(v - .485) < .008); lig = (base / hx('F2EEE2'))
    base = lay(base, gf(np.maximum(motif, band * 1.), .8)[..., None], lig * hx('1F4AA0')); base = lay(base, gf(red, .8)[..., None], lig * hx('C83020')); i = lay(i, m, base); i = line(i, [(.43, .66), (.425, .73), (.44, .79)], .008, 'FFFFFF', 3)
    for a, b in ((.3, .86), (.34, .9), (.7, .88)): i = oval(i, a, b, .022, .02, 'D8242A', 2)
    save(7, i, r=3)
def sail():
    i = grad((0, '6AA8D8'), (.5, 'C8E4F0'), (.56, 'F0F0E0'), (.565, '2A7AA0'), (.8, '1A5A88'), (1, '0E3A60')); cl = np.clip(fbm(240, 22) * 2.2 - .95, 0, 1) * (v < .56); i = i * (1 - cl[..., None]) + cl[..., None] * hx('FFFFFF')
    i = poly(i, [(0, .56), (.12, .52), (.26, .535), (.4, .56)], '6A8A9A', 3); i = poly(i, [(.7, .56), (.84, .505), (1, .53), (1, .56)], '5A7A8C', 3); wv = np.sin(v ** .6 * 210 + fbm(70, 5) * 16) * np.clip((v - .565) * 5, 0, 1); i += wv[..., None] * hx('E0F8FF') * .13
    def boat(i, cx, by, s, a, b):
        i = oval(i, cx, by + .04 * s, .15 * s, .03 * s, '0E3450', 5); i = line(i, [(cx, by), (cx, by - .52 * s)], .005 * s, '6A4A2A'); i = poly(i, [(cx - .006, by - .5 * s), (cx - .075 * s, by - .26 * s), (cx - .13 * s, by - .05 * s), (cx - .006, by - .04 * s)], a, 1.5); i = poly(i, [(cx + .01, by - .46 * s), (cx + .06 * s, by - .25 * s), (cx + .1 * s, by - .05 * s), (cx + .01, by - .05 * s)], b, 1.5)
        i = poly(i, [(cx - .145 * s, by - .02 * s), (cx + .15 * s, by - .03 * s), (cx + .11 * s, by + .045 * s), (cx - .1 * s, by + .045 * s)], '7A2A1E'); return line(i, [(cx - .145 * s, by - .02 * s), (cx + .15 * s, by - .03 * s)], .006 * s, 'E8D8B8')
    i = boat(i, .8, .6, .32, 'E8E0D0', 'C8C0B0'); i = boat(i, .2, .615, .42, 'E0A040', 'C88030'); i = boat(i, .5, .79, 1.2, 'FBF6EA', 'E0D8C4')
    for a, b in ((.28, .2), (.34, .16), (.72, .24)): i = line(i, [(a - .02, b - .012), (a, b + .004), (a + .02, b - .014)], .003, '3A4A5A')
    save(8, i, r=4)
def ebru():
    X, Y = u * 5.2, v * 3.7
    for k, (fx, fy, am) in enumerate(((1.1, .7, .55), (2.3, 1.9, .27), (4.1, 3.7, .12))): X, Y = X + am * np.sin(fy * Y * 1.7 + k * 1.3), Y + am * np.cos(fx * X * 1.5 + k * 2.1)
    comb = Y * 1.5 + .28 * np.sin(X * 6.28); t = (comb % 1); pal = [hx(c) for c in ('1E5A6A', 'E8DCC0', 'B8302A', 'E0A83A', '24346A', 'E8DCC0', '2A7A5A')]; idx = (np.floor(comb * 1).astype(int)) % 7; i = np.zeros((H, W, 3), np.float32)
    for k in range(7): i[idx == k] = pal[k]
    vein = np.exp(-((t - .06) / .03) ** 2) + np.exp(-((t - .5 - .1 * np.sin(X * 9)) / .02) ** 2) * .8; i = lay(i, np.clip(vein, 0, 1)[..., None], 'F4ECD8'); i = np.dstack([gf(i[..., k], 1.1) for k in range(3)])
    for cx, cy, c in ((.3, .52, 'C8203A'), (.52, .36, 'E86A2A'), (.72, .56, 'C8203A')):
        i = line(i, [(cx, cy), (cx + .02, cy + .22), (cx - .01, .95)], .009, '2A6A3A', 1.6); i = poly(i, [(cx + .012, cy + .3), (cx + .08, cy + .12), (cx + .05, cy + .33)], '3A7A44', 1.6)
        for s, dk in ((-.03, .85), (.03, .72), (0, 1.1)): i = poly(i, [(cx + s - .028, cy + .03), (cx + s - .03, cy - .06), (cx + s * 1.3, cy - .16), (cx + s + .03, cy - .06), (cx + s + .028, cy + .03), (cx, cy + .075)], np.clip(hx(c) * dk, 0, 1), 1.4)
        i = line(i, [(cx, cy - .12), (cx, cy + .05)], .004, 'FBE8C0', 1.4)
    save(9, i, r=2, strokes=.6)
import sys
for f in (bosphorus, night, tulips, citymap, tea, tram, lighthouse, vase, sail, ebru):
    if len(sys.argv) < 2 or f.__name__ in sys.argv: f(); print(f.__name__, flush=True)
