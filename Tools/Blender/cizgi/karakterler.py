"""Çizgi film karakterlerini üretir.

blender -b --python-exit-code 1 -P Tools/Blender/cizgi/karakterler.py -- <proje kökü> [--only Amca ...] [--out klasör] [--onizle]
"""
import argparse
import json
import math
import sys
import time
from pathlib import Path

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))

import bpy
import numpy as np

import onizle
from alan import *
from govde import *
from kisi import Kisi
from yuz import Yuz


def tint(color, smooth=.22, metal=0): return dict(color=color, smooth=smooth, metal=metal)


# Ten, göz ve saç dokudan renklenir; gerisinin rengi buradadır.
ORTAK = dict(Skin=tint('ffffff', .34), Hand=tint('ffffff', .34), Eye=tint('ffffff', .86), Hair=tint('ffffff', .36), Metal=tint('e3ae45', .72, .85), Sole=tint('2a1a12', .30))


def kasket(y, band_z=1.440, scale=1.):
    """Sekiz dilimli kasket ve siperi."""
    g = Alan((0, -.030, 1.475), (.215, .245, .115), .0022)
    X, Y, Z = g.X, g.Y, g.Z
    Z = Z - .024
    zc = Z - .22 * (Y + .03)
    q = np.sqrt((X / .192) ** 2 + ((Y + .010) / .212) ** 2 + ((zc - 1.485) / .078) ** 2) + 1e-6
    crown = (q - 1) * .078 * 1.15
    an = np.arctan2(X, -(Y + .01))
    rd = np.hypot(X, Y + .01)
    d8 = rd * np.abs(np.sin(((an * 8 / (2 * np.pi) + .5) % 1 - .5) * 2 * np.pi / 8))
    tp = np.clip((zc - 1.47) * 30, 0, 1)
    crown = crown + .0040 * np.exp(-(d8 / .005) ** 2) * tp + .0035 * np.sin(38 * X + 12 * Y) * np.cos(30 * Y - 18 * X) * np.clip(rd * 8 - .4, 0, 1)
    e = np.sqrt((X / .141) ** 2 + ((Y - .004) / .157) ** 2)
    band = np.maximum((e - 1) * .148, np.abs(zc - band_z) - .026)
    f = U(crown, band, k=.022)
    knob = np.sqrt((X / .017) ** 2 + ((Y + .012) / .017) ** 2 + ((Z - 1.565) / .009) ** 2) * .009 - .009
    f = U(f, knob, k=.004)
    zb = Z - (1.430 - 2.2 * X ** 2 + .16 * (Y + .145))
    pl = np.sqrt((X / .150) ** 2 + ((Y + .130) / .125) ** 2)
    brim = I(I((pl - 1) * .13, np.abs(zb) - .0085, k=.008), Y + .045, k=.006)

    def check(v):  # tüvit
        a, b, c = v.T
        t = .5 + .25 * np.sin(a * 330 + b * 120) + .25 * np.sin(b * 330 - a * 120)
        w = np.maximum(np.exp(-((((a + .3) % .046) - .023) / .0016) ** 2), np.exp(-((((b + .3) % .046) - .023) / .0016) ** 2))
        return grey(v, .74, np.clip(t * .45 + w * .55, 0, 1))
    o = g.mesh(f, 'kasket')
    y.k.add(o, 'Hat', 1500, 'Head', check(co(o)), head=True, bump=YUN, hide=lambda v: (v[:, 2] < 1.475) & (np.hypot(v[:, 0] / .125, (v[:, 1] - .004) / .142) < 1))
    o = g.mesh(brim, 'siper')
    y.k.add(o, 'Hat', 420, 'Head', check(co(o)), head=True, bump=YUN)


def yan_sac(y, dark, light, top=1.475, ense=1.232, favori=True, kalin=0., alin=.035):
    """Tepesi açık: yanları ve enseyi saran oluklu saç."""
    q = y.p
    g = Alan((0, .010, 1.345), (.185, .190, .165), .0021)
    X, Y, Z = g.X, g.Y, g.Z
    a, b, c = q['kafa']
    hs = U(g.E((0, .012, q['kafa_z']), (a + .008 + kalin, b + .007 + kalin, c + .006 + kalin)), g.E((0, .030, 1.29), (a - .004 + kalin, .112 + kalin, .085)), k=.05)
    keep = np.maximum(-(Y + alin - .35 * (Z - 1.33)), Z - top)
    keep = np.maximum(keep, ense + .10 * np.abs(X) - Z)
    hs = np.maximum(hs, keep)
    if favori: hs = U(hs, g.mir(g.T([(a - .004, -.030, 1.36), (a - .003, -.044, 1.325), (a - .008, -.050, 1.292)], [.017, .015, .004])), k=.012)
    kz = q['kulak_z']
    hs = D(hs, g.mir(g.E((.150, .008, kz), (.034, .040, .054))), k=.010)
    an = np.arctan2(X, Y)
    hs = hs + .0024 * np.sin(44 * (an + .9 * (Z - 1.3)))
    o = g.mesh(hs, 'sac')
    v = co(o)
    t = .5 + .5 * np.sin(-44 * (np.arctan2(v[:, 0], v[:, 1]) + .9 * (v[:, 2] - 1.3)))
    inner = y.p['kafa'][0] * .93
    y.k.add(o, 'Hair', 1500, 'Head', mixc(np.tile(rgb(dark), (len(v), 1)), rgb(light), t * .6), head=True,
            hide=lambda w: np.sqrt((w[:, 0] / inner) ** 2 + (w[:, 1] / (b * .93)) ** 2 + ((w[:, 2] - q['kafa_z']) / (c * .93)) ** 2) < 1)


def azimut(X, Y):
    """0 önde, 180 arkada."""
    return np.degrees(np.abs(np.arctan2(X, -Y)))


def tepe_sac(y, dark, light, cizgi, kalin=.012, tepe=.018, kabar=None, akis='geri', fr=300, amp=.0022, tris=2000, ayrik=None, key='Hair', notr=False, bukle=None):
    """Başı saran dolu saç. cizgi: (açı, yükseklik) noktalarıyla saç çizgisi; kabar: ızgaradan ek hacim üreten işlev."""
    q = y.p
    g = Alan((0, -.005, 1.405), (.205, .235, .205), .0022)
    X, Y, Z = g.X, g.Y, g.Z
    a, b, c = q['kafa']
    kz = q['kafa_z']
    an = azimut(X, Y)
    grow = kalin + tepe * ss(kz + .02, kz + .11, Z)
    base = U(g.E((0, .008, kz), (a, b, c)), g.E((0, .030, 1.29), (a - .008, .110, .085)), k=.05)
    hs = base - grow
    if kabar is not None: hs = U(hs, kabar(g), k=.030)
    line = np.interp(an, *zip(*cizgi))
    hs = I(hs, (line - Z) * .8, k=.012)
    e = q['kulak_z']
    hs = D(hs, g.mir(g.E((.152, .004, e + .002), (.034, .038, .052))), k=.010)
    if ayrik is not None: hs = D(hs, g.T([(ayrik, -.150, kz + .080), (ayrik * .95, -.060, kz + c + .022), (ayrik * .8, .040, kz + c + .022)], [.0055, .0060, .002]), k=.010)
    top = ss(kz + .02, kz + .10, Z)
    if akis == 'geri': ph = X * top + (Z + .55 * Y) * (1 - top)
    elif akis == 'yan': ph = (np.arctan2(Z - 1.462, -Y - .055) * -.085 + .10 * X) * top + (Z + .35 * Y) * (1 - top)
    else: ph = Z + .2 * Y
    wave = np.sin(ph * fr) + .5 * np.sin(ph * fr * 1.73 + 2 * np.sin(Y * 30))
    if bukle is not None: wave = bukle(X, Y, Z)
    hs = hs + amp * wave * (.15 + .85 * ss(.004, .030, Z - line))  # saç çizgisi pürüzsüz kalsın
    o = g.mesh(hs, 'sac')
    v = co(o)
    i = tuple(np.clip(np.rint((v[:, j] - g.at[j]) / g.step).astype(int), 0, wave.shape[j] - 1) for j in range(3))
    t = np.clip(.5 - .42 * wave[i], 0, 1)
    c_ = grey(v, .62, 1 - t) if notr else mixc(np.tile(rgb(dark), (len(v), 1)), rgb(light), t)
    y.k.add(o, key, tris, 'Head', c_, head=True, hide=lambda w: np.sqrt((w[:, 0] / (a * .96)) ** 2 + ((w[:, 1] - .008) / (b * .96)) ** 2 + ((w[:, 2] - kz) / (c * .96)) ** 2) < 1)


def sakal(y, dark, light, ust, kalin=.018, uc=.020, fr=340, tris=1500):
    """Çeneyi saran sakal. ust: (açı, yükseklik) noktalarıyla üst sınırı."""
    q = y.p
    g = Alan((0, -.065, 1.205), (.170, .160, .130), .0020)
    X, Y, Z = g.X, g.Y, g.Z
    s = y.skull(g)
    an = azimut(X, Y - .02)
    f = s - kalin * ss(118, 80, an) - uc * np.exp(-(X / .06) ** 2) * ss(1.235, 1.165, Z) * (Y < -.03)
    line = np.interp(an, *zip(*ust))
    f = I(f, (Z - line) * .8, k=.010)
    f = I(f, np.where(an > 112, .05, (an - 112) * .002), k=.004)
    f = I(f, 1.128 - Z, k=.012)
    f = I(f, np.hypot(X, Y - .01) * -1 + .088 * ss(1.19, 1.15, Z), k=.004)
    mz = y.mouth(X)
    mw = q['agiz_w']
    lip = np.maximum(np.sqrt((X / (mw * 1.04)) ** 2 + ((Z - mz + .001) / .0135) ** 2) * .013 - .013, Y + .09)
    f = D(f, lip, k=.006)
    th = np.arctan2(X, -(Z - 1.33))
    wave = np.sin(th * fr * .16 + 3 * np.sin(Z * 34)) + .5 * np.sin(th * fr * .29 + Z * 60)
    f = f + .0017 * wave
    o = g.mesh(f, 'sakal')
    v = co(o)
    i = tuple(np.clip(np.rint((v[:, j] - g.at[j]) / g.step).astype(int), 0, wave.shape[j] - 1) for j in range(3))
    y.k.add(o, 'Hair', tris, 'Head', mixc(np.tile(rgb(dark), (len(v), 1)), rgb(light), np.clip(.55 - .4 * wave[i], 0, 1)), head=True, keys=y.fields)


def takke(y):
    """Beyaz örgü takke."""
    q = y.p
    g = Alan((0, .005, 1.490), (.165, .180, .075), .0018)
    X, Y, Z = g.X, g.Y, g.Z
    Z = Z + .10 * (Y - .01)
    a, b, _ = q['kafa']
    r = np.sqrt((X / (a + .010)) ** 2 + ((Y - .010) / (b + .008)) ** 2) * (a + .010)
    taper = (a + .010) - .10 * np.clip(Z - 1.452, 0, 1)
    f = I(r - taper, Z - 1.538 + .35 * r ** 2 * 4, k=.022)
    f = np.maximum(f, 1.440 - Z)
    f = f - .0035 * (np.abs(Z - 1.451) < .009)
    an = np.arctan2(X, Y)
    f = f + .0013 * np.sin(an * 34 + Z * 260) * np.sin(an * 34 - Z * 260) * (Z > 1.462)
    o = g.mesh(f, 'takke')
    y.k.add(o, 'Hat', 1000, 'Head', None, head=True, hide=lambda v: (v[:, 2] < 1.52) & (np.sqrt((v[:, 0] / (a + .004)) ** 2 + ((v[:, 1] - .010) / (b + .002)) ** 2) < .97))


def gozluk(y, w=.044, h=.036, r=.0052, kare=.55, one=-.168, tris=1100):
    """Kalın çerçeveli gözlük."""
    q = y.p
    ex, ez = q['goz']
    g = Alan((0, -.070, ez), (.180, .125, .055), .0017)
    pts = []
    for t in np.linspace(0, 2 * math.pi, 21):
        c, s_ = math.cos(t), math.sin(t)
        u, v = abs(c) ** (1 - kare * .5) * np.sign(c), abs(s_) ** (1 - kare * .5) * np.sign(s_)
        pts.append((ex + .003 + w * u, one + .020 * max(0, u) ** 2, ez - .002 + h * v))
    f = g.T(pts, [r, r * 1.05, r], 44)
    f = U(f, g.T([(ex + w + .001, one + .020, ez + .010), (.128, -.090, ez + .012), (.146, .000, ez + .012), (.146, .034, ez - .006)], [r * .95, r * .8, r * .7, r * .7], 20), k=.004)
    f = g.mir(f)
    f = U(f, g.T([(-(ex - w) - .002, one, ez + .004), (0, one - .005, ez + .010), (ex - w + .002, one, ez + .004)], [r * .9] * 3, 12), k=.004)
    o = g.mesh(f, 'gozluk')
    v = co(o)
    t = .5 + .5 * np.sin(v[:, 0] * 160 + 3 * np.sin(v[:, 2] * 130)) * np.sin(v[:, 2] * 190 + v[:, 1] * 90)
    y.k.add(o, 'Frame', tris, 'Head', grey(v, .55, t), head=True, density=.8)


def boru(y, name, pts, radii, key, color=None, tris=140, seg=10, n=12, weights='Head'):
    """Basit boru parça (kalem, ip, küpe)."""
    p = curve(pts, n)
    r = np.interp(np.linspace(0, 1, n), np.linspace(0, 1, len(radii)), radii)
    v, f = [], []
    for i in range(n):
        d = Vector(p[min(i + 1, n - 1)] - p[max(i - 1, 0)]).normalized().to_track_quat('Z', 'Y').to_matrix()
        for j in range(seg):
            a = 2 * math.pi * j / seg
            v.append(p[i] + np.array(d @ Vector((math.cos(a) * r[i], math.sin(a) * r[i], 0))))
    for i in range(n - 1):
        for j in range(seg): f.append((i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j))
    f += [tuple(range(seg))[::-1], tuple(range((n - 1) * seg, n * seg))]
    o = ag(name, v, f)
    y.k.add(o, key, 0, weights, color, head=weights == 'Head', lo=copy(o, name + '_lo'), density=.5)


def amca():
    k = Kisi('Amca', {**ORTAK, 'Hat': tint('8d7a66', .08), 'Jacket': tint('54433a', .10), 'Shirt': tint('f3ecdf', .14), 'Pants': tint('434a59', .10), 'Shoes': tint('6e3a1f', .52)})
    y = Yuz(k, golge_k=.42)
    y.head()
    y.eyes()
    y.teeth()
    y.tuft('biyik', [(.002, -.196, 1.252), (.046, -.198, 1.246), (.092, -.168, 1.224), (.124, -.130, 1.226), (.140, -.108, 1.246)], [.020, .031, .027, .016, .006], '#2E2723', '#7A7067', tris=1100)
    y.brows([(.018, -.166, 1.392), (.050, -.176, 1.408), (.090, -.148, 1.398), (.113, -.118, 1.376)], [.010, .0155, .012, .004], '#2E2723', '#6E645C')
    yan_sac(y, '#4A423D', '#9A9087')
    kasket(y)
    b = Govde(k)
    seen = b.vest()
    b.shirt(seen)
    b.sleeve('rulo', 'Shirt', 'Shirt')
    b.hand(bare=True)
    b.pants()
    b.shoes()
    return k


def ekose(v):
    """Takım elbise ekosesi."""
    a, b, c = v.T
    f = lambda t, w: np.exp(-((((t + 1) % .052) - .026) / w) ** 2)
    return grey(v, .72, np.clip(f(a + b * .3, .0022) * .55 + f(c, .0022) * .55 + .18 * np.sin(c * 900) * np.sin((a + b) * 900), 0, 1))


def emekli():
    k = Kisi('Emekli', {**ORTAK, 'Frame': tint('6b4326', .74), 'Jacket': tint('566684', .10), 'Shirt': tint('dce8f0', .14), 'Tie': tint('8e2f35', .30), 'Pants': tint('3f4656', .10), 'Shoes': tint('3b2820', .55), 'Trim': tint('f4efe4', .2)}, .985)
    y = Yuz(k, ten='#E8B498', kizil='#D07A66', kafa=(.128, .146, .124), yuz=(.122, .120, .112), yanak=(.056, .046, .052), yanak_at=(.073, -.086, 1.254), cene=(.050, .038, .034),
            cene_at=(-.104, 1.184), gerdan=(.098, .094, .042), burun=(1.04, 1.12, 1.02), burun_at=(-.214, 1.284), kirisik=1.4, torba=1.5, ust=17, alt=-21, aci=-7, iris='#5F7C88', agiz_z=1.206, egri=1.0, kulak=(.018, .037, .056), golge_k=0)
    y.head()
    y.eyes()
    y.teeth()
    y.tuft('biyik', [(.002, -.190, 1.240), (.034, -.192, 1.236), (.064, -.176, 1.222), (.082, -.156, 1.208)], [.016, .021, .017, .006], '#BDB7AC', '#FAF8F2', fr=520, sweep=.55, tris=800)
    y.brows([(.018, -.162, 1.394), (.052, -.174, 1.412), (.092, -.146, 1.404), (.122, -.112, 1.384)], [.009, .0165, .014, .005], '#C3BDB2', '#FAF8F2')
    yan_sac(y, '#BAB3A7', '#F7F4EC', top=1.462, kalin=.004, alin=.020)
    g = Alan((0, .010, 1.500), (.150, .110, .040), .0016)  # yana taranmış birkaç tel
    f = None
    for i, yy in enumerate((-.052, -.022, .008, .038, .066)):
        r = math.sqrt(max(.05, 1 - (yy / .146) ** 2))
        z = 1.385 + .1235 * r
        t = g.T([(.122 * r, yy + .012, 1.385 + .050 * r), (.075 * r, yy, 1.385 + .1035 * r), (0, yy - .008, z + .001), (-.070 * r, yy - .004, 1.385 + .106 * r), (-.105 * r, yy + .004, 1.385 + .072 * r)], [.005, .0062, .0056, .0045, .0015], 24)
        f = t if f is None else np.minimum(f, t)
    o = g.mesh(f, 'tel')
    k.add(o, 'Hair', 620, 'Head', rgb('#EDE9DF'), head=True)
    gozluk(y)
    b = Govde(k, ten='#E8B498', gobek=(.218, .204, .180), gobek_at=(-.034, .796), gogus=(.188, .134, .148), kalca=(.188, .160, .100), boyun=1.02)
    seen = b.suit(color=ekose, square=True)
    b.shirt(seen, acik=0, collar_open=.20, kanat=.040)
    b.tie()
    b.sleeve('uzun', 'Jacket', 'Shirt', color=ekose, bump=YUN)
    b.hand()
    b.pants(crease=1, belt=False)
    b.shoes()
    return k


def genc():
    k = Kisi('Genc', {**ORTAK, 'Jacket': tint('1f7a5c', .26), 'Trim': tint('f4f1e8', .2), 'Shirt': tint('f4f1e8', .2), 'Pants': tint('2b3a52', .16), 'Shoes': tint('f4f2ec', .4), 'Sole': tint('dfe3e6', .35)}, 1.03)
    y = Yuz(k, ten='#E9B08A', kizil='#D67F63', kafa=(.125, .142, .128), yuz=(.108, .112, .104), yuz_z=1.272, yanak=(.046, .040, .040), yanak_at=(.064, -.084, 1.284), cene=(.046, .040, .038), cene_at=(-.108, 1.180), tumsek=.026,
            gerdan=(.064, .070, .030), burun=(.78, .86, .86), burun_at=(-.192, 1.300), kok=.015, kirisik=0, torba=.15, gulus_cizgi=.5, boyun=.90, kas_kemik=.7, ust=41, alt=-27, aci=5, iris='#5B3618', agiz_z=1.222, agiz_w=.044, egri=6.5, aralik=.0030,
            allik=.55, golge_k=.12, kulak=(.017, .034, .050), kulak_ac=26)
    y.head()
    y.eyes()
    y.teeth()
    y.brows([(.020, -.156, 1.396), (.050, -.164, 1.413), (.086, -.140, 1.410), (.108, -.112, 1.394)], [.0085, .0125, .0100, .0035], '#1E1612', '#4A3A30', tris=360)

    def perciem(g):
        f = U(g.E((0, -.070, 1.512), (.104, .100, .052)), g.E((.018, -.135, 1.520), (.086, .052, .050), rx=-18), k=.03)
        return U(f, g.T([(-.070, -.120, 1.470), (-.010, -.176, 1.512), (.060, -.168, 1.548), (.104, -.110, 1.540)], [.022, .034, .032, .016], 20), k=.022)
    tepe_sac(y, '#17110E', '#5A4636', [(0, 1.462), (38, 1.452), (58, 1.415), (74, 1.400), (84, 1.300), (100, 1.300), (118, 1.285), (180, 1.240)], kalin=.0055, tepe=.020, kabar=perciem, akis='geri', fr=250, amp=.0030, tris=2300)
    b = Govde(k, ten='#E9B08A', gogus=(.174, .120, .150), gobek=(.160, .122, .172), gobek_at=(-.004, .800), kalca=(.160, .132, .098), omuz=(.062, .060, .056), kol=.90, bacak=.90, boyun=.94)
    seen = b.zipped(open_=1.010)
    b.shirt(seen, acik=0, collar=False, hem=.95, tris=500, bisiklet=True)
    X, Y, Z = b.g.X, b.g.Y, b.g.Z
    f = b.outer
    for i, zz in enumerate((.962, .938)):  # göğüste iki çapraz şerit
        b.patch(f, np.maximum(np.abs(Z - zz - .40 * np.abs(X)) - .0062, np.maximum(Y + .0, np.abs(X) - .158)), f'gogus_serit{i}', 'Trim', 260)
    b.sleeve('lastik', 'Jacket', 'Trim', stripes=(-.22, .22), r=.96)
    b.hand()
    b.pants(belt=False)
    b.shoes('spor')
    return k


def abi():
    k = Kisi('Abi', {**ORTAK, 'Jacket': tint('3a2a22', .52), 'Trim': tint('2a1e19', .46), 'Shirt': tint('8b8579', .14), 'Pants': tint('3c465a', .10), 'Shoes': tint('2f211b', .55), 'Metal': tint('c9ccd1', .74, .9)}, 1.02)
    y = Yuz(k, ten='#D9976F', kizil='#BE6A52', kafa=(.129, .146, .126), yuz=(.127, .120, .108), yanak=(.046, .040, .038), yanak_at=(.072, -.088, 1.286), cene=(.072, .046, .044), cene_at=(-.108, 1.182), cene_yarik=1,
            gerdan=(.088, .084, .034), burun=(.92, 1.06, .94), burun_at=(-.206, 1.292), kemer=.012, kas_kemik=1.45, kirisik=.7, torba=.6, ust=20, alt=-17, aci=4, iris='#3E2A18', agiz_z=1.214, agiz_w=.047, egri=.2, allik=.40, golge='#5E4F49', golge_k=.62)
    y.head()
    y.eyes()
    y.teeth()
    y.brows([(.014, -.166, 1.384), (.050, -.178, 1.398), (.092, -.150, 1.404), (.118, -.114, 1.390)], [.0105, .0160, .0135, .0045], '#16100D', '#40332B', tris=460)
    tepe_sac(y, '#120D0B', '#453831', [(0, 1.440), (22, 1.462), (46, 1.462), (62, 1.418), (76, 1.395), (85, 1.262), (99, 1.262), (118, 1.285), (180, 1.225)], kalin=.0075, tepe=.010, akis='geri', fr=270, amp=.0024, tris=1700)
    b = Govde(k, ten='#D9976F', gogus=(.206, .142, .156), gobek=(.188, .150, .172), gobek_at=(-.010, .800), kalca=(.176, .144, .100), omuz=(.076, .070, .062), kol=1.10, bacak=1.02, boyun=1.10)
    seen = b.zipped(open_=.930, rib=False, bump=DERI, slack=1.2, hem=.618)
    b.shirt(seen, acik=0, collar=False, hem=.86, tris=700)
    X, Y, Z = b.g.X, b.g.Y, b.g.Z
    f = b.outer
    for sx in (-1, 1):  # omuz apoleti, göğüs fermuarı
        b.patch(f, np.maximum(np.maximum(np.abs(Y - .004) - .020, .100 - X * sx), X * sx - .185), 'apolet', 'Jacket', 140, .0045, .002)
        d = np.abs(Z - .945 - .35 * (X * sx - .085)) - .0042
        b.patch(f, np.maximum(np.maximum(d, np.abs(X * sx - .095) - .034), Y), 'gfermuar', 'Metal', 110, .0040, .001)
        b.welt(f, sx, .120, .730, .034, .0060, tilt=.9)
    b.patch(f, np.maximum(np.abs(Z - .640) - .0170, 0 * X - 1), 'belkemer', 'Jacket', 520, .0055, .002, bump=DERI)
    b.patch(f, np.maximum(np.maximum(np.abs(np.abs(Z - .640) - .0145) - .0035, np.abs(X - .030) - .022), Y), 'toka', 'Metal', 130, .0070, .003)
    b.sleeve('uzun', 'Jacket', 'Jacket', bump=DERI, r=1.02, folds=1.3)
    b.hand()
    b.pants()
    b.shoes()
    return k


def hoca():
    k = Kisi('Hoca', {**ORTAK, 'Hat': tint('f6f2e8', .10), 'Jacket': tint('b9a27c', .10), 'Shirt': tint('f7f3ea', .14), 'Pants': tint('6b5f4d', .10), 'Shoes': tint('4a3224', .5), 'Trim': tint('8f7a58', .12), 'Metal': tint('5b4128', .5)}, .99)
    y = Yuz(k, ten='#DDA07A', kizil='#C9735A', kafa=(.128, .146, .130), yuz=(.118, .118, .110), yanak=(.055, .046, .046), yanak_at=(.071, -.092, 1.282), burun=(.98, 1.04, .96), burun_at=(-.206, 1.292), ust=25, alt=-20, aci=-6,
            iris='#5A3E22', egri=4.0, agiz_z=1.216, agiz_w=.042, kirisik=1.2, torba=1.2, dudak_renk='#B0604E')
    y.head()
    y.eyes()
    y.teeth()
    sakal(y, '#9E978B', '#F6F3EA', [(0, 1.196), (24, 1.206), (40, 1.244), (62, 1.262), (82, 1.300), (98, 1.330), (112, 1.330)], kalin=.016, uc=.030)
    y.tuft('biyik', [(.002, -.188, 1.246), (.034, -.190, 1.243), (.062, -.172, 1.226), (.078, -.150, 1.202)], [.013, .018, .015, .007], '#A8A195', '#F6F3EA', fr=560, sweep=.5, tris=700)
    y.brows([(.018, -.164, 1.394), (.050, -.174, 1.411), (.088, -.148, 1.404), (.112, -.120, 1.386)], [.0085, .0135, .0110, .004], '#A8A195', '#F6F3EA')
    yan_sac(y, '#9E978B', '#EDE9DF', top=1.470, ense=1.245, kalin=.001)
    takke(y)
    b = Govde(k, ten='#DDA07A', gobek=(.202, .180, .176), gobek_at=(-.026, .800), gogus=(.186, .130, .150))
    X, Y, Z = b.g.X, b.g.Y, b.g.Z
    # Önü açık uzun hırka: kenarı şeritli
    half = np.interp(Z, [.55, .74, .90, 1.02, 1.10], [.074, .050, .046, .066, .104]).astype(np.float32)
    hole = np.maximum(b.ax - half, Y + .01)
    base = b.tor - .0165
    f = D(D(base, hole, k=.006), np.maximum(b.r - .102, 1.060 - Z), k=.006)
    f = np.maximum(f + .0016 * np.sin(40 * Z + 14 * X), .585 - Z)
    b.outer = f
    b.add(f, 'hirka', 'Jacket', 2500, bump=YUN)
    e = b.ax - half
    band = np.maximum(np.maximum(np.abs(base - .0025) - .0058, np.abs(e - .010) - .0125), np.maximum(Y, .583 - Z))
    nb = U(b.tor, b.neck, k=.03)
    back = np.maximum(np.maximum(np.abs(nb - .0120) - .0055, np.abs(Z - 1.082 - .10 * Y) - .017), np.maximum(b.r - .150, -Y - .03))
    b.add(U(band, back, k=.006) - .0008 * np.sin(Z * 420), 'serit', 'Trim', 900, bump=YUN)
    for sx in (-1, 1): b.welt(f, sx, .118, .715, .034, .0095, 'Trim')
    b.shirt(hole, acik=0, collar=False, tris=1300)
    c = np.maximum(np.maximum(np.abs(nb - .0075) - .0048, 1.070 - Z), np.maximum(Z - 1.124, b.r - .150))
    b.add(D(c, np.maximum(b.ax - .006, Y), k=.004), 'hakim', 'Shirt', 460, bump=KUMAS)
    b.buttons(b.shirt_f, [(0, z) for z in (1.030, .960, .890, .820, .750, .685)], .0085)
    b.sleeve('uzun', 'Jacket', 'Trim', bump=YUN, r=1.02)
    b.hand()
    b.pants(belt=False)
    b.shoes()
    return k


def bakkal():
    k = Kisi('Bakkal', {**ORTAK, 'Jacket': tint('2f7048', .14), 'Shirt': tint('f0e6d2', .14), 'Pants': tint('5a4a3a', .10), 'Shoes': tint('3b2a20', .5), 'Kalem': tint('f0b429', .5)}, .975)
    y = Yuz(k, ten='#E3A07C', kizil='#CB6B55', kafa=(.134, .150, .130), yuz=(.140, .132, .114), yanak=(.062, .052, .052), yanak_at=(.076, -.092, 1.268), cene=(.054, .040, .036), cene_at=(-.112, 1.184), gerdan=(.116, .108, .050),
            burun=(1.20, 1.0, 1.08), burun_at=(-.212, 1.290), ust=33, alt=-23, aci=-2, iris='#3F2712', agiz_z=1.212, agiz_w=.050, egri=3.0, allik=.95, golge_k=.30, kirisik=.8, torba=1.1, kulak=(.018, .035, .050))
    y.head()
    y.eyes()
    y.teeth()
    y.tuft('biyik', [(.002, -.200, 1.250), (.040, -.202, 1.240), (.076, -.184, 1.214), (.096, -.162, 1.184)], [.021, .030, .025, .010], '#17110F', '#4B4039', fr=430, sweep=.55, tris=1000)
    y.brows([(.018, -.168, 1.394), (.054, -.180, 1.414), (.096, -.154, 1.406), (.122, -.122, 1.384)], [.011, .0175, .0140, .005], '#17110F', '#4B4039')
    yan_sac(y, '#1A1411', '#51453D', top=1.415, kalin=.006, alin=.000, favori=False)
    boru(y, 'kalem', [(.150, -.118, 1.392), (.156, -.040, 1.378), (.158, .040, 1.364)], [.0010, .0052, .0052, .0052, .0052, .0052, .0052], 'Kalem')
    b = Govde(k, ten='#E3A07C', gobek=(.232, .220, .186), gobek_at=(-.040, .796), gogus=(.200, .142, .150), kalca=(.198, .170, .102), omuz=(.070, .068, .060), kol=1.08, bacak=1.06, boyun=1.10)

    def cizgili(v):
        t = np.exp(-((((v[:, 0] + 1) % .0165) - .00825) / .0021) ** 2)
        return mixc(np.full((len(v), 3), .97), rgb('#6E90B8'), t * .75)
    b.shirt(None, acik=.50, taban=1.062, color=cizgili, tris=1900)
    X, Y, Z = b.g.X, b.g.Y, b.g.Z
    f = b.shirt_f
    # Önlük: göğüslük, etek, omuz askıları, cep
    half = np.interp(Z, [.56, .86, .93, 1.02], [.26, .235, .118, .092]).astype(np.float32)
    on = np.maximum(np.maximum(b.ax - half, Z - 1.018), np.maximum(.578 - Z, Y - .055 * ss(.95, .86, Z)))
    ap = I(np.abs(f - .0062) - .0042, on, k=.004)
    b.outer = f - .010
    b.add(ap, 'onluk', 'Jacket', 1700, bump=KUMAS)
    b.patch(b.outer, np.maximum(np.maximum(b.ax - .066, np.abs(Z - .725) - .040 - .006 * np.cos(X * 24)), Y), 'cep', 'Jacket', 260, .0040, .001)
    b.patch(f, np.maximum(np.abs(Z - .862 + .02 * Y) - .0085, -.050 - Y), 'kusak', 'Jacket', 360, .0045, .004)
    for sx in (-1, 1): b.patch(f, np.maximum(np.abs(X * sx - .082 - .030 * ss(1.02, 1.10, Z)) - .0115, np.maximum(1.005 - Z, 0 * X - 1)), 'aski', 'Jacket', 260, .0040, .004)
    b.sleeve('rulo', 'Shirt', 'Shirt', color=cizgili)
    b.hand(bare=True)
    b.pants(belt=False)
    b.shoes()
    return k


def muhtar():
    k = Kisi('Muhtar', {**ORTAK, 'Jacket': tint('2b3d66', .16), 'Trim': tint('b8323a', .3), 'Shirt': tint('f2f5f8', .16), 'Tie': tint('b8323a', .34), 'Pants': tint('263554', .16), 'Shoes': tint('1c1a1c', .62)}, 1.0)
    y = Yuz(k, ten='#E0A07C', kizil='#C66E55', kafa=(.127, .146, .130), yuz=(.122, .120, .110), yanak=(.052, .044, .044), yanak_at=(.071, -.090, 1.276), cene=(.060, .044, .042), cene_at=(-.110, 1.182), gerdan=(.092, .088, .038),
            burun=(.90, 1.10, .98), burun_at=(-.212, 1.290), kemer=.010, ust=27, alt=-21, aci=2, iris='#4C5B34', agiz_z=1.210, agiz_w=.047, egri=2.4, kirisik=1.0, torba=.9, golge_k=.22, kas_kemik=1.1)
    y.head()
    y.eyes()
    y.teeth()
    y.tuft('biyik', [(.003, -.190, 1.240), (.030, -.192, 1.237), (.056, -.178, 1.226), (.070, -.164, 1.216)], [.0105, .0135, .0105, .004], '#3E3833', '#A79F95', fr=620, sweep=.6, tris=600)
    y.brows([(.018, -.164, 1.398), (.052, -.174, 1.418), (.092, -.148, 1.414), (.118, -.116, 1.394)], [.0100, .0160, .0125, .0045], '#3E3833', '#8D857B')

    def dalga(g):
        return U(g.E((-.018, -.058, 1.503), (.106, .100, .042)), g.T([(.058, -.112, 1.482), (.022, -.142, 1.496), (-.040, -.136, 1.500), (-.092, -.088, 1.490), (-.122, -.020, 1.462)], [.010, .020, .024, .020, .008], 24), k=.030)
    tepe_sac(y, '#5B5651', '#C9C3BA', [(0, 1.456), (30, 1.462), (52, 1.440), (66, 1.412), (76, 1.395), (85, 1.285), (98, 1.285), (118, 1.285), (180, 1.236)], kalin=.0070, tepe=.012, kabar=dalga, akis='yan', fr=230, amp=.0026, ayrik=.060, tris=2100)
    b = Govde(k, ten='#E0A07C', gobek=(.200, .172, .176), gobek_at=(-.022, .800), gogus=(.196, .136, .152), omuz=(.072, .068, .060), kalca=(.180, .150, .100))

    def cizgi(v):
        t = np.exp(-((((v[:, 0] + .6 * v[:, 1] + 1) % .021) - .0105) / .0011) ** 2)
        return mixc(np.full((len(v), 3), .80), np.ones(3), t * .8)
    seen = b.suit(color=cizgi, square=True, dip=.845)
    b.shirt(seen, acik=0, collar_open=.20, kanat=.040)
    b.tie(low=.79, width=.033)
    b.sleeve('uzun', 'Jacket', 'Shirt', color=cizgi, bump=YUN)
    b.hand()
    b.pants(crease=1, belt=False)
    b.shoes()
    return k


def delikanli():
    k = Kisi('Delikanli', {**ORTAK, 'Jacket': tint('9c2f36', .24), 'Trim': tint('3b2024', .14), 'Shirt': tint('d9d6cf', .12), 'Pants': tint('4a6690', .12), 'Shoes': tint('f1eee6', .4), 'Sole': tint('c8463f', .35), 'Metal': tint('d9b45a', .72, .85)}, 1.02)
    y = Yuz(k, ten='#EDB590', kizil='#DB7F66', kafa=(.126, .140, .126), yuz=(.106, .110, .102), yuz_z=1.274, yanak=(.049, .042, .042), yanak_at=(.063, -.084, 1.282), cene=(.040, .036, .034), cene_at=(-.104, 1.184), gerdan=(.060, .066, .028), tumsek=.024,
            burun=(.70, .80, .78), burun_at=(-.188, 1.306), kok=.013, goz=(.053, 1.345), goz_r=.0425, boyun=.88, kas_kemik=.6, ust=40, alt=-27, aci=3, iris='#3F7A4C', iris_r=23, kirisik=0, torba=.1, gulus_cizgi=.45, agiz_z=1.226, agiz_w=.046, egri=9., aralik=.0055,
            kulak=(.017, .036, .053), kulak_ac=36, cil=.65, allik=.75)
    y.head()
    y.eyes()
    y.teeth(.012)
    y.brows([(.022, -.152, 1.404), (.052, -.160, 1.422), (.086, -.136, 1.420), (.106, -.110, 1.406)], [.0070, .0105, .0085, .003], '#5A341D', '#A8693C', tris=340)
    rng = np.random.default_rng(12)
    lobes = []
    for i in range(46):  # bukleler: tepede ve alında top top
        a, h = rng.uniform(0, 2 * math.pi), rng.uniform(.0, 1) ** .8
        r = math.sqrt(1 - (h * .92) ** 2)
        lobes.append((math.sin(a) * .128 * r, -.004 - math.cos(a) * .146 * r, 1.408 + .118 * h, rng.uniform(.026, .037)))
    lobes += [(x, -.140 + abs(x) * .35, 1.478 + .010 * math.cos(x * 40), .031) for x in (-.070, -.035, .004, .040, .074)]

    def bukleler(g):
        f = None
        for x, yy, z, r in lobes:
            if yy < -.05 and z < 1.455: continue
            e = np.sqrt((g.X - x) ** 2 + (g.Y - yy) ** 2 + (g.Z - z) ** 2) - r
            f = e if f is None else U(f, e, k=.007)
        return f

    def kivrim(X, Y, Z):
        d = np.full(X.shape, 9, np.float32)
        ph = np.zeros(X.shape, np.float32)
        for i, (x, yy, z, r) in enumerate(lobes):
            e = np.sqrt((X - x) ** 2 + (Y - yy) ** 2 + (Z - z) ** 2)
            m = e / r < d
            d = np.where(m, e / r, d)
            # Her buklenin kendi sarmalı
            t = np.arctan2(Z - z, (X - x) * math.cos(i) + (Y - yy) * math.sin(i))
            ph = np.where(m, np.sin(t * 2 + e * 330 + i), ph)
        return ph
    tepe_sac(y, '#54301A', '#C07A43', [(0, 1.458), (40, 1.448), (60, 1.412), (74, 1.390), (84, 1.300), (99, 1.300), (118, 1.275), (180, 1.225)], kalin=.0090, tepe=.012, kabar=bukleler, amp=.0021, tris=3000, bukle=kivrim)
    b = Govde(k, ten='#EDB590', gogus=(.168, .116, .150), gobek=(.154, .118, .172), gobek_at=(-.002, .800), kalca=(.156, .130, .098), omuz=(.062, .060, .056), kol=.90, bacak=.88, boyun=.92)
    seen = b.zipped(open_=.905, slack=1.6, ring=False)
    b.shirt(seen, acik=0, collar=False, hem=.84, tris=600, bisiklet=True)
    X, Y, Z = b.g.X, b.g.Y, b.g.Z
    # Kapüşon: ensede toplanan kalın kıvrım ve ipleri
    hood = b.g.T([(.070, -.088, 1.058), (.112, -.020, 1.100), (.090, .078, 1.104), (0, .118, 1.086), (-.090, .078, 1.104), (-.112, -.020, 1.100), (-.070, -.088, 1.058)], [.018, .026, .036, .046, .036, .026, .018], 40)
    hood = hood + .0022 * np.sin(np.arctan2(X, Y) * 16 + Z * 60)
    b.add(hood, 'kapuson', 'Shirt', 900, bump=KUMAS)
    for sx in (-1, 1):
        p = [b.front(b.shirt_f, sx * x, z)[0] - np.array((0, .006, 0)) for x, z in ((.046, 1.040), (.042, .995), (.040, .950))]
        boru(y, 'ip', p, [.0032, .0032, .0042], 'Trim', weights=b.torso)
    b.sleeve('lastik', 'Jacket', 'Trim', r=.98, folds=1.5)
    b.hand()
    b.pants(belt=False, cuff=1)
    b.shoes('spor')
    return k


def cemal():
    k = Kisi('CemalDayi', {**ORTAK, 'Jacket': tint('7a2430', .14), 'Shirt': tint('f8f5ee', .16), 'Tie': tint('1d1a1c', .3), 'Trim': tint('faf7f0', .10), 'Pants': tint('2c2a30', .14), 'Shoes': tint('1f1a19', .62)}, 1.04)
    y = Yuz(k, ten='#DE9C76', kizil='#C96C54', kafa=(.120, .140, .128), kafa_z=1.390, yuz=(.104, .112, .122), yuz_z=1.258, yanak=(.046, .040, .044), yanak_at=(.062, -.084, 1.276), cene=(.044, .042, .042), cene_at=(-.110, 1.166), gerdan=(.066, .072, .034),
            burun=(.92, 1.22, 1.16), burun_at=(-.220, 1.278), kemer=.014, boyun=.90, ust=28, alt=-23, aci=-4, iris='#4B2F18', agiz_z=1.200, agiz_w=.044, egri=5.0, kirisik=1.3, torba=1.2, golge_k=.26, kulak=(.018, .038, .058), kulak_ac=30)
    y.head()
    y.eyes()
    y.teeth()
    y.tuft('biyik', [(.002, -.192, 1.232), (.036, -.194, 1.230), (.076, -.166, 1.222), (.104, -.132, 1.230), (.112, -.118, 1.246)], [.0125, .0170, .0130, .0075, .003], '#2A2420', '#857B71', fr=520, sweep=-.35, tris=800)
    y.brows([(.018, -.158, 1.402), (.050, -.168, 1.425), (.086, -.142, 1.420), (.108, -.112, 1.396)], [.0090, .0140, .0110, .004], '#2A2420', '#857B71')
    tepe_sac(y, '#3A332E', '#A59B90', [(0, 1.492), (30, 1.490), (50, 1.462), (66, 1.420), (76, 1.395), (85, 1.280), (98, 1.280), (118, 1.285), (180, 1.236)], kalin=.0060, tepe=.004, akis='geri', fr=260, amp=.0024, tris=1700)
    b = Govde(k, ten='#DE9C76', gogus=(.174, .122, .150), gobek=(.166, .134, .172), gobek_at=(-.010, .800), kalca=(.164, .138, .100), omuz=(.062, .060, .056), kol=.94, bacak=.92, boyun=.94)
    seen = b.vest(chain=False, buttons=4, dip=.900)
    b.shirt(seen, acik=0, collar_open=.16, kanat=.036)
    X, Y, Z = b.g.X, b.g.Y, b.g.Z
    p, _ = b.front(b.shirt_f, 0, 1.062)
    kn = b.g.E(p + np.array((0, -.014, .002)), (.010, .010, .011))
    w1 = b.g.mir(b.g.T([p + np.array(q) for q in ((.004, -.012, .002), (.026, -.016, .003), (.050, -.012, .004))], [.006, .0135, .0185], 14))
    w1 = np.maximum(w1, np.abs(X) - .052)
    b.add(U(kn, w1, k=.004), 'papyon', 'Tie', 360, bump=KUMAS)
    # Omuzda havlu
    h = np.maximum(np.maximum(np.abs(X - .128) - .038, .930 - .03 * np.cos(X * 60) - Z), 0 * X - 1)
    b.patch(b.tor - .0125, np.maximum(h, np.abs(X - .128) - .038), 'havlu', 'Trim', 760, .0062, .006, bump=YUN)
    b.sleeve('rulo', 'Shirt', 'Shirt')
    b.hand(bare=True)
    b.pants(belt=False, crease=1)
    b.shoes()
    return k


def hanim():
    k = Kisi('Hanim', {**ORTAK, 'Hair': tint('7a4a30', .46), 'Jacket': tint('9c3348', .22), 'Shirt': tint('f6efe6', .2), 'Pants': tint('2e2a34', .16), 'Shoes': tint('2a1a20', .6), 'Sole': tint('1c1417', .5)}, .97)
    y = Yuz(k, ten='#F0BC9C', kizil='#E08474', kafa=(.122, .138, .126), yuz=(.100, .108, .096), yuz_z=1.276, yanak=(.044, .042, .042), yanak_at=(.058, -.084, 1.286), cene=(.036, .034, .030), cene_at=(-.098, 1.196), gerdan=(.045, .040, .014), tumsek=0,
            burun=(.36, .46, .42), burun_at=(-.146, 1.300), kok=.0075, boyun=.66, goz=(.0510, 1.350), goz_r=.0445, goz_y=-.102, goz_k=.020, ust=31, alt=-22, aci=8, iris='#5B7A3C', iris_r=28, kas_kemik=0, cukur=.5, kirisik=0, torba=0, gulus_cizgi=0, agiz_z=1.234, agiz_w=.0385, egri=6.5,
            aralik=0, yarik=.72, ince=(.0102, .0128, .0066), dudak_renk='#C4405A', kulak=(.014, .028, .040), kulak_ac=16, allik=.50, adim=.0016, ucgen=6400)
    y.head()
    y.eyes()
    y.teeth(.010)
    y.brows([(x, y.front(x, z) + .0005, z) for x, z in ((.022, 1.424), (.049, 1.434), (.077, 1.430), (.097, 1.412))], [.0040, .0056, .0044, .0014], '#4A2E20', '#6E4A34', tris=320, amp=0)
    # Kirpik: üst kapağın dış ucunda üç sivri tel; kapakla birlikte iner.
    for sx in (1, -1):
        at = y.eye * np.array((sx, 1, 1))
        R = y.p['goz_r'] + .0018
        for i, (b_, up) in enumerate(((58, 24), (46, 31), (32, 35))):
            a, e = math.radians(b_ + 6), math.radians(up)
            d = np.array((math.sin(a) * sx, -math.cos(a) * math.cos(e), math.cos(a) * math.sin(e) + .10))
            d /= np.linalg.norm(d)
            t = d + np.array((.35 * sx, .10, .55))
            t /= np.linalg.norm(t)
            p0 = at + d * R
            boru(y, 'kirpik', [p0, p0 + (d * .5 + t * .5) * .008, p0 + t * .017], [.0019, .0014, .0003], 'Skin', rgb('#1C1210'), seg=5, n=5)
            dn = np.array((0, .002, -(.030 + .006 * i)))
            k.parts[-1]['keys'] = lambda v, q=dn: dict(Kirp1=np.tile(q * .5 + np.array((0, -.004, 0)), (len(v), 1)), Kirp2=np.tile(q, (len(v), 1)), KasYukari=np.tile(q * -.22, (len(v), 1)), KasCatik=np.tile(q * .22, (len(v), 1)))
    # Omuza inen dalgalı saç
    g = Alan((0, .010, 1.300), (.215, .215, .285), .0025)
    X, Y, Z = g.X, g.Y, g.Z
    an = azimut(X, Y)
    a, b_, c = y.p['kafa']
    wave = np.sin(Z * 46 + 1.4 * np.sin(an * .05) + np.sign(X) * .6)
    loose = ss(1.40, 1.20, Z) - .9 * ss(1.13, 1.03, Z)  # uçlar içe kıvrılır
    cap = g.E((0, .010, 1.392), (a + .024, b_ + .022, c + .026))
    fall = np.sqrt((X / (.150 + .020 * loose + .012 * wave * loose)) ** 2 + ((Y - .032) / (.128 + .014 * loose + .010 * wave * loose)) ** 2) * .14 - .14
    fall = np.maximum(np.maximum(fall + .075 * ss(1.33, 1.50, Z), Z - 1.50), 1.050 + .010 * np.sin(an * .10) - Z)
    hs = U(cap, fall, k=.06)
    face = np.interp(Z, [1.02, 1.12, 1.22, 1.34, 1.43, 1.480, 1.50], [40, 52, 66, 70, 58, 26, 0]).astype(np.float32)
    hs = I(hs, (face - an) * .0021, k=.016)
    inner = U(g.E((0, .004, 1.385), (a + .001, b_ + .001, c + .002)), np.maximum(np.sqrt((X / .108) ** 2 + ((Y - .012) / .094) ** 2) * .1 - .1, Z - 1.40), k=.03)
    hs = D(hs, inner, k=.004)
    # Ayrımdan iki yana dökülen perçem: alnı yumuşatır, saç başlık gibi durmaz.
    def on(q, w):
        q, w = math.radians(q), math.radians(w)
        return (1.045 * a * math.cos(w) * math.sin(q), .008 - 1.045 * b_ * math.cos(w) * math.cos(q), 1.392 + 1.045 * c * math.sin(w))
    hs = U(hs, g.T([on(*p) for p in ((16, 66), (-8, 55), (-34, 42), (-60, 22), (-78, 0), (-88, -24))], [.008, .017, .021, .020, .015, .006], 32), k=.022)
    hs = U(hs, g.T([on(*p) for p in ((22, 65), (42, 52), (64, 30), (80, 6), (88, -18))], [.007, .015, .018, .014, .006], 28), k=.022)
    hs = D(hs, g.T([(.036, -.150, 1.478), (.034, -.070, 1.538), (.028, .040, 1.545)], [.004, .005, .002]), k=.010)
    side = np.where(X > .034, X - .034, .034 - X)
    top = ss(1.42, 1.52, Z)
    ph = (Y * .9 + side * .3) * top + (an * .0021 + .010 * wave) * (1 - top)
    st = np.sin(ph * 150) + .40 * np.sin(ph * 330 + 1 + 2 * np.sin(Z * 14))
    o = g.mesh(hs + (.0022 - .0010 * top) * st, 'sac')
    v = co(o)
    i = tuple(np.clip(np.rint((v[:, j] - g.at[j]) / g.step).astype(int), 0, st.shape[j] - 1) for j in range(3))
    k.add(o, 'Hair', 4600, 'Head', grey(v, .58, np.clip(.5 + .4 * st[i], 0, 1)), head=True)
    for sx in (1, -1): boru(y, 'kupe', [(sx * .112, -.046, 1.268), (sx * .113, -.047, 1.258), (sx * .113, -.047, 1.244), (sx * .113, -.047, 1.232)], [.0008, .0016, .0070, .001], 'Metal', n=10)
    b = Govde(k, ten='#F0BC9C', gogus=(.154, .108, .148), gobek=(.132, .104, .150), gobek_at=(.002, .835), kalca=(.166, .142, .108), omuz=(.056, .054, .050), kol=.80, bacak=.86, boyun=.80)
    b.tor = U(b.tor, b.g.mir(b.g.E((.066, -.086, .985), (.062, .056, .058))), k=.045)
    seen = b.suit(dip=.905, off=.0110, hem=.632, lapel=.040, buttons=1, wide=.080)
    b.shirt(seen, acik=.70, taban=1.005, collar=False, hem=.66, tris=900)
    b.sleeve('uzun', 'Jacket', 'Jacket', r=.94, folds=.6)
    b.hand(ince=.0028, oje='#B8324C')
    b.pants(belt=False, r=.94)
    b.shoes()
    return k


KISILER = dict(Amca=amca, Emekli=emekli, Genc=genc, Abi=abi, Hoca=hoca, Bakkal=bakkal, Muhtar=muhtar, Delikanli=delikanli, CemalDayi=cemal, Hanim=hanim)


def main():
    a = argparse.ArgumentParser()
    a.add_argument('root')
    a.add_argument('--only', nargs='*')
    a.add_argument('--out')
    a.add_argument('--onizle', nargs='*')
    a.add_argument('--ifade', default='{}')
    a.add_argument('--px', type=int, default=2048)
    a.add_argument('--kaba', type=float, default=1.)
    a.add_argument('--dokusuz', action='store_true', help='dokuları yeniden pişirme, eskisini kullan')
    a = a.parse_args(sys.argv[sys.argv.index('--') + 1:])
    Alan.kaba = a.kaba
    out = Path(a.out) if a.out else Path(a.root) / 'Assets/ThirdParty/Characters'
    for name in a.only or KISILER:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        t0 = time.time()
        k = KISILER[name]()
        print('YONTULDU', name, round(time.time() - t0), 'sn', flush=True)
        rig, meshes = k.finish(out, (a.px, a.px), textures=not a.dokusuz)
        if a.onizle is not None:
            listing = json.loads((out / name / (name + '.json')).read_text('utf8'))['materials']
            onizle.dress(name, out / name / (name + '.fbm'), listing)
            onizle.render(name, rig, meshes, out / name, a.onizle or ('yuz', 'boy'), json.loads(a.ifade))


if __name__ == '__main__': main()
