# Köpekbalığı Dalışı: dört köpekbalığı, dalış takımı, büyük beyaz (joker), su mayını (saçılım), altın köpekbalığı, yosun.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ortak import *
setup()
def balik(ust, alt, karin='#F4FAFF', benek=None, cekic=False, testere=False, m=None, goz='#1A1A22', yazili=False):
    """Bakana doğru yüzen köpekbalığı: gövde, yüzgeçler, solungaç, diş dolu ağız."""
    d = m or mat(ust, .22, coat=1, sss=.12, bottom=alt, noise=None); b = d if m else mat(karin, .3, coat=.8, sss=.2)
    govde = U(ball((.60, .50, .50), (0, 0, .06)), ball((.42, .36, .30), (0, -.22, .16)), k=.16); kan = [slab(smooth([(0, -.10), (.16, .10), (.04, .66), (-.06, .30)], 5), .06, .04, at=(0, .10, .42), puff=.10), mirror(slab(smooth([(.42, .02), (.96, -.30), (1.02, -.52), (.52, -.24)], 5), .055, .04, at=(0, .06, -.06), puff=.10)), cap((0, .3, .1), (.34, .9, .20), .30, .10), slab(smooth([(0, 0), (.16, .44), (.02, .26), (-.10, -.34), (-.04, 0)], 5), .05, .03, at=(.44, .92, .20))]
    if cekic: kan.append(U(box((.86, .17, .10), .09, (0, -.34, .30)), k=0))
    add(U(govde, *kan, k=.07), d); add(np.maximum(ball((.52, .485, .44), (0, -.06, -.10)), Z + .02), b)
    agiz = ball((.34, .30, .17), (0, -.40, -.16)); add(agiz, mat('#8A1020', .3, coat=.9, bottom='#3A0410')); dis = mat('#FFFFFF', .15, coat=1)
    add(U(*[cap((math.sin(a) * .30, -.42 - .30 * math.cos(a) + .02, -.045 - .03 * math.cos(a)), (math.sin(a) * .28, -.44 - .28 * math.cos(a), -.165 - .02 * math.cos(a)), .046, .008) for a in np.linspace(-1.25, 1.25, 9)], *[cap((math.sin(a) * .27, -.42 - .27 * math.cos(a), -.30), (math.sin(a) * .27, -.42 - .29 * math.cos(a), -.205), .040, .008) for a in np.linspace(-1.1, 1.1, 8)]), dis)
    ex, ez = (.80, .32) if cekic else (.33, .24); ey = -.36 if cekic else -.40; add(mirror(ball((.095, .07, .095), (ex, ey, ez))), mat('#FFFBE0', .1, coat=1)); add(mirror(ball((.055, .045, .070), (ex - .015, ey - .045, ez))), mat(goz, .1, coat=1)); add(mirror(ball((.018, .02, .02), (ex - .04, ey - .085, ez + .03))), WHITE()); add(mirror(cap((ex - .12, ey - .05, ez + .07), (ex + .10, ey, ez + .14), .045, .03)), d)
    add(mirror(U(*[cap((.52 + .035 * i, -.10 + .09 * i, .16), (.50 + .035 * i, -.12 + .09 * i, -.10), .018) for i in range(3)])), mat(alt, .4) if not m else m)
    if benek: r = np.random.RandomState(5); add(I(U(govde, *kan, k=.07) - .012, U(*[ball(r.uniform(.05, .11), (r.uniform(-.55, .55), r.uniform(-.55, .1), r.uniform(.16, .60))) for _ in range(22)])), mat(benek, .3, coat=.8))
    if testere: add(U(box((.075, .40, .035), .03, (0, -.78, .16)), *[cap((s * .06, -.50 - .10 * i, .16), (s * .19, -.54 - .10 * i, .16), .035, .008) for i in range(6) for s in (-1, 1)]), mat('#D8E4E8', .3, coat=.8, bottom='#7A98A8'))
def mavi(): balik('#3A9AF0', '#0E3E9A'); tilt(8, 20)
def cekic(): balik('#5AD0C8', '#0E6A72', cekic=True); tilt(10, 14)
def benekli(): balik('#F0A83A', '#A8540A', '#FFF4DC', benek='#7A3408'); tilt(8, 20)
def testere(): balik('#A87AF0', '#4A1E9A', '#F0E8FF', testere=True); tilt(16, 26)
def kask():
    c = COPPER(.18); add(U(ball((.62, .60, .60), (0, 0, .14)), cyl(.52, .12, (0, 0, -.52), e=.05), k=.10), c); add(U(ball((.80, .56, .20), (0, 0, -.74)), k=0), c); add(U(torus(.33, .075, (0, -.52, .16), axis='y'), torus(.52, .045, (0, 0, -.44), axis='z')), GOLD(.12)); add(ball((.30, .10, .30), (0, -.52, .16)), mat('#0E3A5A', .03, coat=1, bottom='#1E9AC8')); add(U(*[cap((x, -.62, -.10), (x, -.62, .42), .026) for x in (-.11, .11)], *[cap((-.27, -.62, z), (.27, -.62, z), .026) for z in (.08, .26)]), GOLD(.12))
    add(mirror(U(torus(.17, .05, (.60, -.10, .16), axis='x'), k=0)), GOLD(.12)); add(mirror(cyl(.15, .05, (.60, -.10, .16), axis='x', e=.02)), mat('#0E3A5A', .03, coat=1, bottom='#1E9AC8')); add(U(*[cyl(.05, .035, (math.cos(a) * .62, math.sin(a) * .44, -.60), e=.02) for a in np.arange(10) * .628]), GOLD(.12)); add(U(ball((.05, .02, .09), (-.12, -.625, .28), ry=30)), mat('#FFFFFF', .1, emit=1)); tilt(8, 18)
def tup():
    y = mat('#FFD02A', .12, coat=1, bottom='#E07A0A'); add(mirror(U(cyl(.30, .56, (.34, 0, -.16), e=.16), k=0)), y); add(mirror(cyl(.31, .06, (.34, 0, -.34), e=.02)), INK()); add(U(mirror(cyl(.09, .09, (.34, 0, .48), e=.02)), cap((-.34, 0, .60), (.34, 0, .60), .055), cyl(.12, .07, (0, -.02, .62), axis='y', e=.03)), SILVER(.1)); add(tube(curve([(.06, -.06, .64), (.50, -.30, .90), (.86, -.36, .40), (.66, -.46, -.14)], 20), .042), INK()); add(cyl(.15, .07, (.62, -.50, -.26), axis='y', e=.04), mat('#E8303A', .25, coat=1)); text('O2', mat('#1A4A9A', .3), 'ariblk.ttf', fit=(.36, .24), depth=.02, bevel=.008, at=(-.34, -.30, .06)); tilt(8, 16)
def palet():
    def bir(x, ry, a, b): add(U(slab(smooth([(-.14, .62), (.14, .62), (.20, .10), (.42, -.78), (.14, -.90), (-.14, -.90), (-.42, -.78), (-.20, .10)], 5), .055, .04, at=(x, 0, 0), ry=ry, puff=.05), k=0), mat(a, .25, coat=.9, bottom=b)); q = math.radians(ry); add(U(*[slab([(k - .022, .10), (k + .022, .10), (k * 1.9 + .022, -.80), (k * 1.9 - .022, -.80)], .10, .02, at=(x, -.01, 0), ry=ry) for k in (-.15, 0, .15)]), mat(b, .3, coat=.8)); add(U(ball((.20, .16, .26), (x + math.sin(q) * .56, -.06, math.cos(q) * .56), ry=ry), k=0), INK())
    bir(-.36, -14, '#2AE0C0', '#0A7A78'); bir(.36, 14, '#2AE0C0', '#0A7A78'); tilt(10, 8)
def kamera():
    k = mat('#FF7A1E', .2, coat=.9, bottom='#C83E06'); add(U(box((.70, .30, .44), .12, (0, 0, -.06)), box((.24, .22, .12), .06, (-.18, 0, .46)), k=.04), k); add(U(torus(.32, .07, (.06, -.34, -.06), axis='y'), mirror(U(cap((.70, 0, -.30), (.92, -.04, -.30), .06), cap((.92, -.04, -.40), (.92, -.04, .30), .085)))), INK()); add(cyl(.30, .10, (.06, -.34, -.06), axis='y'), IRON()); add(ball((.24, .12, .24), (.06, -.42, -.06)), mat('#1A2AA8', .02, coat=1, bottom='#2AC8F0')); add(ball((.06, .03, .06), (-.03, -.53, .04)), mat('#FFFFFF', .1, emit=1.4)); add(cyl(.075, .05, (.46, 0, .42), e=.02), mat('#F0202E', .2, coat=1)); add(cyl(.13, .05, (-.18, -.22, .46), axis='y', e=.02), mat('#FFFFE0', .1, coat=1, emit=1.6)); tilt(10, 18)
def beyaz():
    balik('#C8DCEC', '#5A7A9A'); yazi('WILD', (0, -.86, -.62), (1.70, .46), a='#FFFFFF', b='#5AD0FF', rim='#0A2A6A', font='SHOWG.TTF'); tilt(7, 10)
def mayin():
    k = mat('#3A4458', .3, .6, coat=.8, bottom='#10141E'); add(ball(.60, (0, 0, .10)), k); u = [(math.cos(a) * math.cos(b), math.sin(a) * math.cos(b), math.sin(b)) for b, n in ((1.57, 1), (.62, 5), (-.25, 6), (-1.0, 4)) for a in np.arange(n) * 6.283 / n + b]; add(U(*[cap((q[0] * .56, q[1] * .56, q[2] * .56 + .10), (q[0] * .78, q[1] * .78, q[2] * .78 + .10), .075, .055) for q in u]), k); add(U(*[ball(.085, (q[0] * .82, q[1] * .82, q[2] * .82 + .10)) for q in u]), mat('#FF2A1E', .15, coat=1, emit=.9)); add(U(torus(.605, .03, (0, 0, .10), axis='z')), IRON()); add(U(*[slab(star(4, r, r * .2), .02, .01, at=p) for r, p in ((.22, (-.24, -.8, .44)),)]), mat('#FFFFFF', .2, emit=1.8))
    yazi('BONUS', (0, -.72, -.56), (1.80, .48), a='#FFF0A0', b='#FF8A1A', rim='#6A0A12', font='SHOWG.TTF'); tilt(6, 14)
def altin():
    g = GOLD(.1); balik('#FFD02A', '#C87A0A', m=g, goz='#7A1010'); add(U(*[slab(star(4, r, r * .2), .02, .01, at=p) for r, p in ((.26, (-.58, -.7, .62)), (.17, (.62, -.7, .50)), (.13, (.18, -.8, .82)))]), mat('#FFFFFF', .2, emit=2.4)); tilt(8, 16)
def yosun():
    r = np.random.RandomState(9); arka = box((1.0, .10, 1.0), .10, (0, .20, 0)); add(arka, mat('#0E4A3A', .5, coat=.5, bottom='#062A2E'))
    for i, (x, h, c, b) in enumerate(((-.78, .98, '#2AA84A', '#0A5A3A'), (-.44, .80, '#7AD03A', '#1E7A2A'), (-.12, 1.0, '#1E9A6A', '#0A4A42'), (.20, .86, '#4AC83A', '#0E6A2E'), (.52, 1.0, '#2AB87A', '#0A5648'), (.82, .84, '#8AD84A', '#2A8A2A'))):
        pts = [(x + .11 * math.sin(k * 1.35 + i * 1.7), -.04 - .10 * (i % 2), -1.0 + (h + 1.0) * k / 7) for k in range(8)]; p = curve(pts, 26); add(U(*[ball((.125 * (1 - .55 * j / 26), .05, .10), q, ry=30 * math.cos(j * .7 + i)) for j, q in enumerate(p)], k=.05), mat(c, .3, coat=.8, sss=.2, bottom=b))
    add(U(*[ball(q, p) for q, p in ((.07, (-.60, -.34, .30)), (.05, (-.52, -.34, .48)), (.09, (.36, -.34, -.10)), (.055, (.46, -.34, .12)), (.045, (.06, -.34, .66)))]), mat('#D8FFFF', .03, coat=1, trans=.7, ior=1.1, emit=.35)); return {'scale': 2.06}
run(dict(s0=mavi, s1=cekic, s2=benekli, s3=testere, s4=kask, s5=tup, s6=palet, s7=kamera, s8=beyaz, s9=mayin, s10=altin, s11=yosun), 'g65_')
