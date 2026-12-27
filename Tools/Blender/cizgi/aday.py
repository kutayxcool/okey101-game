"""Seçilsin diye üç yeni karakter tarzı: aynı delikanlının üç ayrı çizgi film yorumu."""
import argparse, json, math, sys, time
from pathlib import Path
sys.dont_write_bytecode = True
KOK = str(Path(__file__).resolve().parent)
sys.path.insert(0, KOK)
import bpy
import numpy as np
from mathutils import Vector
import onizle, karakterler as K
from alan import *
from govde import *
from kisi import Kisi
from yuz import Yuz

GIYSI = {**K.ORTAK, 'Jacket': K.tint('2f6f8f', .24), 'Trim': K.tint('f2b544', .2), 'Shirt': K.tint('f3efe4', .16), 'Pants': K.tint('3a4152', .12), 'Shoes': K.tint('f1eee6', .4), 'Sole': K.tint('e8a33a', .35), 'Metal': K.tint('d9b45a', .72, .85)}


def giyim(k, ten, **p):
    b = Govde(k, ten=ten, **p)
    seen = b.zipped(open_=.930, slack=1.2, ring=False)
    b.shirt(seen, acik=0, collar=False, hem=.86, tris=600, bisiklet=True)
    return b


def yumusak():
    """1 Yumuşak: iri parlak gözler, küçük burun, tombul yanak, pürüzsüz yüz."""
    k = Kisi('Yumusak', GIYSI, 1.0)
    ten = '#F0B894'
    y = Yuz(k, ten=ten, kizil='#E58A72', kafa=(.138, .150, .134), kafa_z=1.392, yuz=(.120, .118, .104), yuz_z=1.282, yanak=(.060, .048, .048), yanak_at=(.066, -.084, 1.272), cene=(.040, .036, .032), cene_at=(-.104, 1.196),
            gerdan=(.060, .066, .028), tumsek=.024, burun=(.62, .66, .66), burun_at=(-.184, 1.302), kok=.010, goz=(.058, 1.352), goz_r=.0500, goz_y=-.104, boyun=.82, kas_kemik=.35, ust=46, alt=-32, aci=4, iris='#6B4322', iris_r=27,
            kirisik=0, torba=0, gulus_cizgi=.25, agiz_z=1.226, agiz_w=.044, egri=10., aralik=.0030, dudak=.009, kulak=(.017, .034, .047), kulak_ac=30, allik=.85)
    y.head(); y.eyes(); y.teeth(.012)
    y.brows([(.026, -.150, 1.424), (.056, -.158, 1.441), (.090, -.132, 1.436), (.110, -.106, 1.422)], [.0075, .0115, .0090, .003], '#2A1B12', '#5E4028', tris=340)
    def perciem(g):
        f = U(g.E((-.020, -.095, 1.516), (.110, .090, .050)), g.E((.030, -.135, 1.520), (.080, .050, .046), rx=-16), k=.03)
        return U(f, g.T([(.088, -.110, 1.476), (.030, -.172, 1.500), (-.045, -.168, 1.528), (-.100, -.105, 1.540)], [.018, .032, .032, .018], 20), k=.022)
    K.tepe_sac(y, '#2A1A10', '#7A5232', [(0, 1.474), (38, 1.462), (58, 1.424), (74, 1.402), (84, 1.310), (100, 1.306), (118, 1.285), (180, 1.236)], kalin=.0070, tepe=.022, kabar=perciem, akis='geri', fr=170, amp=.0024)
    b = giyim(k, ten, gogus=(.168, .118, .148), gobek=(.158, .122, .172), gobek_at=(-.004, .800), kalca=(.160, .134, .098), omuz=(.062, .060, .056), kol=.94, bacak=.94, boyun=.86)
    b.sleeve('lastik', 'Jacket', 'Trim', r=.98, folds=1.1); b.hand(); b.pants(belt=False); b.shoes('spor')
    return k, dict(Head=1.16), dict(Gulus=.55)


def karikatur():
    """2 Karikatür: uzun yüz, patlak ve yarı kapalı gözler, koca burun, ince boyun ve ince kollar."""
    k = Kisi('Karikatur', GIYSI, 1.05)
    ten = '#E2A47C'
    y = Yuz(k, ten=ten, kizil='#C96F54', kafa=(.116, .134, .134), kafa_z=1.398, yuz=(.100, .108, .124), yuz_z=1.258, yanak=(.040, .036, .044), yanak_at=(.060, -.082, 1.262), cene=(.040, .038, .044), cene_at=(-.112, 1.158),
            gerdan=(.052, .060, .030), tumsek=.036, burun=(1.04, 1.16, 1.12), burun_at=(-.204, 1.292), kemer=.014, kok=.017, goz=(.047, 1.356), goz_r=.0490, goz_y=-.116, boyun=.70, kas_kemik=.5, ust=17, alt=-30, aci=-3, iris='#3E5A3A', iris_r=17,
            kirisik=.3, torba=1.0, gulus_cizgi=1.1, agiz_z=1.196, agiz_w=.052, egri=3., aralik=.0020, dudak=.0150, dudak_renk='#B45E4E', kulak=(.018, .040, .060), kulak_z=1.322, kulak_ac=40, allik=.55, golge_k=.30)
    y.head(); y.eyes(); y.teeth(.012)
    y.brows([(.012, -.170, 1.420), (.046, -.176, 1.434), (.082, -.146, 1.430), (.102, -.112, 1.412)], [.0110, .0150, .0120, .004], '#17100C', '#46362B', tris=460)
    def dik(g): return U(g.E((0, -.040, 1.545), (.090, .096, .060)), g.E((0, -.100, 1.556), (.070, .050, .044), rx=-22), k=.03)
    K.tepe_sac(y, '#17100C', '#54402F', [(0, 1.478), (36, 1.470), (56, 1.430), (74, 1.405), (84, 1.300), (100, 1.300), (118, 1.285), (180, 1.236)], kalin=.0050, tepe=.018, kabar=dik, akis='geri', fr=230, amp=.0024)
    b = giyim(k, ten, gogus=(.158, .108, .150), gobek=(.142, .112, .172), gobek_at=(-.002, .800), kalca=(.146, .122, .098), omuz=(.056, .054, .052), kol=.78, bacak=.78, boyun=.72)
    b.sleeve('lastik', 'Jacket', 'Trim', r=.86, folds=1.4); b.hand(); b.pants(belt=False, r=.86); b.shoes('spor')
    return k, dict(Head=1.10), dict(Gulus=.25)


def sade():
    """3 Sade: yuvarlak kafa, düğme gibi göz, kalın kaş, düz renk; oyuncak gibi temiz."""
    k = Kisi('Sade', GIYSI, .97)
    ten = '#EBAF88'
    y = Yuz(k, ten=ten, kizil='#E08A6E', kafa=(.146, .152, .138), kafa_z=1.372, yuz=(.138, .134, .118), yuz_z=1.290, yanak=(.050, .044, .044), yanak_at=(.070, -.086, 1.280), cene=(.050, .044, .036), cene_at=(-.092, 1.200),
            gerdan=(.066, .070, .028), tumsek=.016, burun=(.84, .74, .80), burun_at=(-.176, 1.302), kok=.004, goz=(.055, 1.356), goz_r=.0320, goz_y=-.122, boyun=.90, kas_kemik=0, cukur=.4, ust=62, alt=-50, aci=0, iris='#1A120E', iris_r=52,
            kirisik=0, torba=0, gulus_cizgi=0, agiz_z=1.232, agiz_w=.040, egri=12., aralik=.0026, dudak=.004, dudak_renk='#C4745A', kulak=(.028, .038, .048), kulak_z=1.322, kulak_ac=30, allik=.35)
    y.head(); y.eyes(); y.teeth(.010)
    y.brows([(.030, -.148, 1.418), (.056, -.150, 1.428), (.084, -.132, 1.422)], [.0110, .0125, .0100], '#2A1B12', '#3A281C', tris=340, amp=.0002)
    def top(g): return U(g.E((0, -.070, 1.500), (.124, .100, .056)), g.E((.050, -.112, 1.492), (.076, .056, .044)), k=.04)
    K.tepe_sac(y, '#2A1B12', '#3E2A1C', [(0, 1.456), (40, 1.446), (60, 1.412), (76, 1.390), (88, 1.312), (102, 1.306), (120, 1.290), (180, 1.240)], kalin=.0110, tepe=.020, kabar=top, akis='geri', fr=60, amp=.0010)
    b = giyim(k, ten, gogus=(.172, .126, .146), gobek=(.170, .136, .174), gobek_at=(-.006, .796), kalca=(.166, .142, .100), omuz=(.064, .064, .058), kol=1.02, bacak=1.04, boyun=.92)
    b.sleeve('lastik', 'Jacket', 'Trim', r=1.06, folds=.3); b.hand(); b.pants(belt=False, r=1.06); b.shoes('spor')
    return k, dict(Head=1.22), dict(Gulus=.35)


TARZ = dict(yumusak=yumusak, karikatur=karikatur, sade=sade)
a = argparse.ArgumentParser()
a.add_argument('out'); a.add_argument('--only', nargs='*'); a.add_argument('--px', type=int, default=1536); a.add_argument('--kaba', type=float, default=1.)
a = a.parse_args(sys.argv[sys.argv.index('--') + 1:])
Alan.kaba = a.kaba
out = Path(a.out)
for n in a.only or TARZ:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    t0 = time.time()
    k, olcek, ifade = TARZ[n]()
    print('YONTULDU', n, round(time.time() - t0), 'sn', flush=True)
    rig, meshes = k.finish(out, (a.px, a.px))
    name = k.name
    for b, s in olcek.items(): rig.pose.bones[b].scale = (s, s, s)
    onizle.dress(name, out / name / (name + '.fbm'), json.loads((out / name / (name + '.json')).read_text('utf8'))['materials'])
    onizle.render(name, rig, meshes, out, ('yuz', 'on', 'yan'), ifade)
    print('ÇİZİLDİ', n, round(time.time() - t0), 'sn', flush=True)
