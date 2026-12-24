# Oyunun kendi sahnelerinden çekilen kareleri defterdeki hikâye resimlerine çevirir.
# Önce: Okey101.exe -okeyCareerShots <klasör> -okeyCareerPart resim
# Sonra: python boya.py <klasör> <çıktı: Assets/Resources/Hikaye> [ad ...]
import sys, os
import numpy as np
from PIL import Image, ImageFilter, ImageEnhance, ImageDraw

W, H = 1024, 576


def kes(im, kutu=None):
    """Kareyi 16:9'a kırpar; kutu (x0,y0,x1,y1) 0–1 arasıdır."""
    if kutu: im = im.crop((int(kutu[0] * im.width), int(kutu[1] * im.height), int(kutu[2] * im.width), int(kutu[3] * im.height)))
    k = min(im.width / W, im.height / H)
    w, h = int(W * k), int(H * k)
    x, y = (im.width - w) // 2, (im.height - h) // 2
    return im.crop((x, y, x + w, y + h)).resize((W, H), Image.LANCZOS)


def kuwahara(a, r):
    """Kenarları koruyan fırça izi: her nokta, dört komşu kareden en düzgün olanının ortalamasını alır."""
    a = a.astype(np.float32)
    g = a.mean(2)
    pad = np.pad(a, ((r, r), (r, r), (0, 0)), 'edge')
    pg = np.pad(g, r, 'edge')
    def kare(x):
        c = np.cumsum(np.cumsum(x, 0), 1)
        c = np.pad(c, ((1, 0), (1, 0)) + (((0, 0),) if x.ndim == 3 else ()))
        n = r + 1
        return (c[n:, n:] - c[:-n, n:] - c[n:, :-n] + c[:-n, :-n]) / (n * n)
    m, m1, m2 = kare(pad), kare(pg), kare(pg * pg)
    var = m2 - m1 * m1
    h, w = g.shape
    best, out = np.full((h, w), 1e9, np.float32), np.zeros_like(a)
    for dy, dx in ((0, 0), (0, r), (r, 0), (r, r)):
        v = var[dy:dy + h, dx:dx + w]
        pick = v < best
        best[pick] = v[pick]
        out[pick] = m[dy:dy + h, dx:dx + w][pick]
    return out


def kagit(seed):
    r = np.random.default_rng(seed)
    g = r.normal(0, 1, (H, W)).astype(np.float32)
    f = np.asarray(Image.fromarray(((g * 20) + 128).clip(0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.1)), np.float32) - 128
    return f * 1.4


def kenar(guc):
    y, x = np.mgrid[0:H, 0:W]
    d = np.hypot((x - W / 2) / (W / 2), (y - H / 2) / (H / 2))
    return 1 - guc * np.clip(d - .45, 0, 1) ** 1.6


def boya(im, seed, isik=1.06, doygun=1.12, sicak=(1.04, 1.0, .93), golge=.78):
    # Koyuları açar: resim defterde küçük durur, karanlıkta yüz seçilmez.
    asil = (np.asarray(im, np.float32) / 255) ** golge
    im = Image.fromarray((asil * 255).astype(np.uint8))
    im = ImageEnhance.Color(ImageEnhance.Brightness(im).enhance(isik)).enhance(doygun)
    ham = np.asarray(im, np.float32)
    a = kuwahara(kuwahara(ham, 3), 2) * .72 + ham * .28
    # İnce mürekkep çizgisi: asıl karenin kenarları.
    g = np.asarray(im.convert('L').filter(ImageFilter.GaussianBlur(1.0)), np.float32)
    e = np.hypot(np.gradient(g, axis=0), np.gradient(g, axis=1))
    a *= (1 - .34 * np.clip((e - 8) / 36, 0, 1))[..., None]
    a = a * np.array(sicak) + kagit(seed)[..., None] * .5
    return Image.fromarray((a * kenar(.40)[..., None]).clip(0, 255).astype(np.uint8))


def eski(im, seed):
    """Solmuş fotoğraf: kahverengi ton, düşük karşıtlık, çizik, katlama izi ve lekeler."""
    r = np.random.default_rng(seed)
    g = np.asarray(im.convert('L').filter(ImageFilter.GaussianBlur(.9)), np.float32) / 255
    g = .15 + .80 * np.clip((g - .06) / .80, 0, 1) ** .92
    a = np.stack([g * 236 + 14, g * 206 + 10, g * 160 + 8], 2)
    a += kagit(seed)[..., None] * 1.3
    leke = Image.new('L', (W, H), 0)
    d = ImageDraw.Draw(leke)
    for _ in range(7):
        x, y, q = r.integers(0, W), r.integers(0, H), r.integers(30, 120)
        d.ellipse((x - q, y - q * .7, x + q, y + q * .7), fill=int(r.integers(14, 40)))
    a += np.asarray(leke.filter(ImageFilter.GaussianBlur(26)), np.float32)[..., None] * np.array((.9, .7, .3))
    cizik = Image.new('L', (W, H), 0)
    d = ImageDraw.Draw(cizik)
    for _ in range(16):
        x, y, u = r.integers(0, W), r.integers(0, H), r.integers(20, 130)
        d.line((x, y, x + r.integers(-14, 14), y + u), fill=int(r.integers(50, 120)), width=1)
    d.line((0, H * .52, W * .4, H * .515, W, H * .53), fill=200, width=2)
    d.line((W * .335, 0, W * .33, H), fill=130, width=2)
    a += np.asarray(cizik.filter(ImageFilter.GaussianBlur(.7)), np.float32)[..., None] * .55
    return Image.fromarray((a * kenar(.36)[..., None]).clip(0, 255).astype(np.uint8))


# ad: (kare, kırpma, boyama)
ISLER = {
    'foto': ('foto', (.10, .03, .90, .96), lambda i: eski(i, 3)),
    'h1': ('h1', None, lambda i: boya(i, 11, golge=.66)),
    'h2': ('h2_2', (.16, .06, .92, .82), lambda i: boya(i, 12, isik=1.15, golge=.66)),
    'h3': ('h3', (.18, .06, .98, .86), lambda i: boya(i, 13)),
    'h4': ('h4', (.12, .22, .82, .92), lambda i: boya(i, 14, isik=1.25, sicak=(1.0, 1.0, 1.04), golge=.58)),
    'h5': ('h5d', (0, .10, .82, .92), lambda i: boya(i, 15, isik=1.15, golge=.62)),
}

if __name__ == '__main__':
    src, out = sys.argv[1:3]
    os.makedirs(out, exist_ok=True)
    for ad in sys.argv[3:] or ISLER:
        kare, kutu, f = ISLER[ad]
        f(kes(Image.open(os.path.join(src, kare + '.png')).convert('RGB'), kutu)).save(os.path.join(out, ad + '.jpg'), quality=90)
        print(ad)
