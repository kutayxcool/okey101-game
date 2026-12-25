# Gök ile Yeraltı: iki tanrı, yıldırım mızrağı, kanatlı at, üç başlı köpek, mermer harfler, kadim sütun, tanrılar kapısı, çarpışma.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ortak import *
setup()
MERMER = lambda: mat('#F4F0FA', .3, coat=.6, noise=('#B8B4D0', 4, .30, .52))
MAVI = lambda e=1.6: mat('#7AD8FF', .2, coat=1, emit=e, emit_color='#2A9AFF', bottom='#2A7AF0')
KOR = lambda e=1.4: mat('#FFB03A', .3, coat=.6, emit=e, emit_color='#FF4A0A', bottom='#FF2A0A')
SIMSEK = [(.10, 1.0), (-.34, .08), (-.06, .10), (-.22, -1.0), (.36, -.02), (.06, .0), (.40, 1.0)]
def simsek(at, s, ry=0, m=None): add(slab([(p * s, q * s) for p, q in SIMSEK], .07 * s, .03, at=at, ry=ry, puff=.08), m or MAVI())
def kivir(pts, r, r2, m): add(U(*[tube(curve(p, 14), r, r2) for p in pts], k=.03), m)
def gok():
    simsek((-.78, .20, .30), .62, 16); simsek((.80, .20, .30), .62, -16); erkek('#F6C8A0', '#2A8AF0', '#F0F0F8', '#C06A50', True); h = mat('#FFFFFF', .5, coat=.3, sss=.2, bottom='#B8C4E8')
    add(U(np.maximum(ball((.50, .48, .52), (0, .08, .16)), .20 - Z - .5 * np.clip(Y, 0, 1)), *[ball(r, p) for r, p in ((.17, (-.44, .02, .22)), (.17, (.44, .02, .22)), (.16, (-.52, .06, -.04)), (.16, (.52, .06, -.04)), (.15, (-.24, -.18, .58)), (.16, (0, -.22, .62)), (.15, (.24, -.18, .58)))], k=.05), h)
    kivir([[(sx * x0, -.30 + abs(x0) * .3, -.24), (sx * (x0 + .06), -.46 + abs(x0) * .3, -.52), (sx * x0 * .7, -.42, -.90 + abs(x0) * .5)] for sx in (1, -1) for x0 in (.06, .20, .34)], .13, .04, h); add(mirror(tube(curve([(.02, -.47, -.12), (.18, -.45, -.15), (.36, -.34, -.24)], 10), .075, .025)), h); add(tube(curve([(-.09, -.44, -.215), (0, -.465, -.225), (.09, -.44, -.215)], 8), .024), mat('#B0503E', .4))
    add(U(torus(.46, .035, (0, .02, .42), axis='z', rx=-10), mirror(U(*[ball((.045, .03, .10), (math.sin(a) * .47, -.46 * math.cos(a) + .02, .50 + .02 * i), ry=18) for i, a in enumerate((.25, .55, .85, 1.15))]))), GOLD(.1)); add(U(ball((.66, .38, .30), (0, .10, -.98))), MERMER()); add(mirror(ball(.09, (.46, -.18, -.84))), GOLD(.1)); tilt(3, 10)
def yeralti():
    for x_, z_, s, r in ((-.62, .30, .66, 20), (.62, .30, .66, -20), (-.36, .70, .70, 9), (.36, .70, .70, -9), (0, .82, .80, 0)): alev((x_, .30, z_), s, a='#FFC23A', b='#FF2A0A', ry=r)
    erkek('#8E9AC8', '#FF5A1E', '#1A1428', '#5A2A4A', True); add(mirror(ball((.03, .03, .035), (.162, -.442, .145))), mat('#FFD23A', .2, emit=2, emit_color='#FF8A0A')); h = mat('#241C38', .35, coat=.8, bottom='#0A0614')
    kivir([[(sx * x0, -.30 + abs(x0) * .3, -.26), (sx * (x0 + .03), -.46 + abs(x0) * .3, -.50), (sx * x0 * .4, -.44, -.88 + abs(x0) * .8)] for sx in (1, -1) for x0 in (.05, .16, .28)], .11, .025, h); add(mirror(tube(curve([(.02, -.465, -.13), (.18, -.44, -.17), (.32, -.34, -.32)], 10), .05, .015)), h); add(tube(curve([(-.09, -.44, -.215), (0, -.460, -.205), (.09, -.44, -.215)], 8), .022), mat('#6A2A4A', .4)); add(mirror(ball((.09, .12, .24), (.41, .0, -.06))), h)
    c = mat('#3A3450', .2, .7, coat=1, bottom='#120E20'); band = np.maximum(np.abs(np.sqrt(X * X + (Y - .02) ** 2) - .46) - .035, np.abs(Z - .40) - .09); add(U(band, *[slab([(-.07, 0), (.07, 0), (0, .36 if i % 2 == 0 else .24)], .04, .02, at=(math.sin(a) * .46, .02 - math.cos(a) * .46, .46), rz=math.degrees(a)) for i, a in enumerate((-1.3, -.65, 0, .65, 1.3))], np.maximum(ball((.47, .45, .40), (0, .04, .30)), .36 - Z)), c); add(mirror(tube(curve([(.42, .02, .44), (.72, .0, .52), (.80, -.04, .88), (.62, -.06, 1.06)], 16), .10, .02)), mat('#E8D8C0', .3, coat=.8, bottom='#8A6A5A'))
    add(ball((.07, .05, .08), (0, -.47, .40)), mat('#FF5A2A', .06, coat=1, emit=1.2, emit_color='#FF3A0A')); add(ball((.68, .38, .32), (0, .10, -.98)), mat('#3A1E3A', .45, coat=.5, bottom='#160A1A')); add(mirror(U(*[slab([(-.07, 0), (.07, 0), (0, .24)], .04, .02, at=(.44 + .1 * i, -.10, -.80 - .05 * i), ry=24 + 14 * i) for i in range(3)])), c); tilt(3, 10)
def mizrak():
    add(U(cap((-.62, .06, -.92), (.40, .06, .50), .055)), GOLD(.14)); add(U(*[torus(.085, .03, (-.62 + 1.02 * t, .06, -.92 + 1.42 * t), axis='z', ry=-35.7) for t in (.08, .35, .42, .70, .77)]), mat('#2A6AE8', .2, coat=1)); add(slab(smooth([(0, 1.0), (.20, .40), (.34, .10), (.10, .06), (.08, -.10), (-.08, -.10), (-.10, .06), (-.34, .10), (-.20, .40)], 2), .06, .03, at=(.46, .04, .40), ry=35.7, s=.72, puff=.10), GOLD(.1))
    simsek((.10, -.16, .16), .98, 30); add(slab([(p * .52, q * .52) for p, q in SIMSEK], .09, .02, at=(.10, -.24, .16), ry=30, puff=.05), mat('#FFFFFF', .2, emit=2.2, emit_color='#D8F4FF')); add(U(*[slab(star(4, r, r * .24), .03, .01, at=p) for r, p in ((.22, (-.66, -.1, .56)), (.16, (.74, -.1, -.30)), (.13, (-.30, -.1, .92)), (.12, (.30, -.1, -.80)))]), mat('#E8FAFF', .2, emit=2, emit_color='#8AD8FF')); tilt(5, 12)
def at_():
    kanat = None
    for j, (L, m) in enumerate(((1.0, mat('#FFFFFF', .5, coat=.4, bottom='#A8C8F0')), (.74, mat('#D8ECFF', .5, coat=.4, bottom='#6AA8E8')), (.48, GOLD(.2)))):
        q = None
        for i in range(7): a = math.radians(84 - i * 15); c = cap((.30, -.50 - .05 * j, -.66), (.30 + math.cos(a) * L * .92, -.50 - .05 * j, -.66 + math.sin(a) * L * 1.02), .06, .105 - .01 * j); q = c if q is None else U(q, c)
        add(q, m)
    A = boya(odunc('g27'), {'#B8562A': '#FFFFFF', '#6A2408': '#B8C8F0', '#2A1208': '#FFD86A', '#0E0402': '#F08A1A', '#5A2A18': '#F0C0B8', '#2A6AE8': '#2A8AF0'}); A['at_']()
def kopek():
    m = mat('#5A4A6A', .5, coat=.4, bottom='#241A34'); d = mat('#2E2440', .5, coat=.4, bottom='#120C1E'); ko = mat('#FFB02A', .1, emit=2.4, emit_color='#FF5A0A')
    def bas(at, s, ry, y=0):
        c, n = math.cos(math.radians(ry)), math.sin(math.radians(ry)); p = lambda x_, y_, z_: (at[0] + (x_ * c + z_ * n) * s, at[1] + y_ * s, at[2] + (-x_ * n + z_ * c) * s); b = lambda r, x_, y_, z_: ball(tuple(q * s for q in r), p(x_, y_, z_), ry=ry); two = lambda f: U(f(1), f(-1))
        add(U(b((.42, .38, .40), 0, 0, .10), b((.24, .34, .20), 0, -.34, -.10), b((.20, .24, .11), 0, -.28, -.28), two(lambda k: cap(p(k * .24, 0, .36), p(k * .36, .04, .84), .14 * s, .03 * s)), k=.06 * s), m); add(two(lambda k: b((.10, .06, .055), k * .19, -.36, .19)), ko); add(two(lambda k: cap(p(k * .06, -.40, .24), p(k * .32, -.30, .36), .05 * s, .03 * s)), d); add(b((.10, .08, .07), 0, -.67, -.02), INK()); add(b((.17, .22, .045), 0, -.40, -.20), mat('#C81E2E', .4, coat=.6)); add(U(two(lambda k: cap(p(k * .12, -.58, -.15), p(k * .12, -.60, -.30), .035 * s, .006 * s)), two(lambda k: cap(p(k * .10, -.48, -.27), p(k * .10, -.50, -.16), .028 * s, .006 * s))), WHITE())
    add(U(ball((.62, .36, .40), (0, .24, -.72)), cap((0, .2, -.5), (0, .10, .05), .30, .26), cap((-.2, .24, -.5), (-.52, .14, -.10), .26, .20), cap((.2, .24, -.5), (.52, .14, -.10), .26, .20), k=.08), m); bas((-.56, .06, -.02), .72, -16); bas((.56, .06, -.02), .72, 16); bas((0, -.10, .26), .92, 0)
    add(U(torus(.32, .06, (0, -.02, -.22), axis='z', rx=14), *[cap((math.sin(a) * .34, -.02 - .34 * math.cos(a), -.24), (math.sin(a) * .50, -.02 - .52 * math.cos(a), -.28), .045, .006) for a in (-.9, -.45, 0, .45, .9)]), GOLD(.14)); tilt(4, 6)
def sutun():
    g = GOLD(.14); w = MERMER(); fl = .022 * np.cos(np.arctan2(Y, X) * 14); add(np.maximum(cyl(.36, .66, (0, 0, .02), e=.03) + fl, -99), w); add(U(cyl(.52, .07, (0, 0, -.74), e=.03), cyl(.60, .07, (0, 0, -.88), e=.03), cyl(.44, .05, (0, 0, -.62), e=.03)), g); add(U(box((.66, .46, .08), .03, (0, 0, .92)), cyl(.42, .06, (0, 0, .70), e=.03)), g)
    for sx in (1, -1): add(tube(curve([(sx * (.48 + math.cos(t) * (.20 - .024 * i)), -.36, .74 + math.sin(t) * (.20 - .024 * i)) for i, t in enumerate(np.linspace(1.4, -5.2, 9))], 34), .055, .035), g)
    simsek((-.62, -.10, .10), .52, 14); alev((.66, -.10, .02), .50, ry=-10); yazi('WILD', (0, -.56, -.20), (1.90, .60), a='#FFFFFF', b='#FFC83A', rim='#2A1E6A', font='FELIXTI.TTF'); tilt(5, 10)
def kapi():
    w = MERMER(); g = GOLD(.14); add(slab([(-.02, -.80), (-.56, -.80), (-.56, .46), (-.02, .46)], .03, .02, at=(0, .10, 0)), mat('#5AC8FF', .2, emit=1.4, emit_color='#1A8AFF', bottom='#D8F6FF')); add(slab([(.02, -.80), (.56, -.80), (.56, .46), (.02, .46)], .03, .02, at=(0, .10, 0)), mat('#FF4A1A', .2, emit=1.4, emit_color='#FF3A0A', bottom='#FFC83A')); add(box((.035, .05, .64), .01, (0, .06, -.17)), WHITE())
    for sx in (1, -1): add(cyl(.17, .60, (sx * .70, -.02, -.16), e=.02) + .014 * np.cos(np.arctan2(Y + .02, X - sx * .70) * 12), w); add(U(cyl(.22, .05, (sx * .70, -.02, .48), e=.02), cyl(.23, .06, (sx * .70, -.02, -.80), e=.02)), g)
    add(slab([(-1.0, .54), (1.0, .54), (1.0, .66), (0, 1.12), (-1.0, .66)], .22, .03), w); add(slab([(-.72, .68), (.72, .68), (0, 1.0)], .24, .02), mat('#2A4AA8', .3, coat=.8, bottom='#122060')); add(cyl(.12, .27, (0, 0, .80), axis='y', e=.02), g); add(box((1.04, .28, .07), .02, (0, 0, -.90)), w); simsek((-.30, -.06, -.06), .40, 10, WHITE()); alev((.30, -.06, -.14), .38)
    yazi('BONUS', (0, -.46, -.66), (1.84, .46), a='#FFF6B0', b='#FFA81A', rim='#3A1450', font='ALGER.TTF'); tilt(6, 8)
def carpisma():
    r = np.sqrt(X * X + Z * Z); a = np.arctan2(Z, X); d = np.maximum(r - .80, np.abs(Y) - .10); s = X * .92 + Z * .40 + .06 * np.sin(Z * 9); add(np.maximum(d, s + .03), mat('#3AA8FF', .15, coat=1, emit=.5, emit_color='#1A7AFF', bottom='#0E3AB8')); add(np.maximum(d, .03 - s), mat('#FF4A1E', .15, coat=1, emit=.5, emit_color='#FF3A0A', bottom='#B00E0A')); add(np.maximum(d - .01, np.abs(s) - .04), mat('#FFFFFF', .2, emit=2.5, emit_color='#FFF0B0'))
    add(torus(.84, .085, axis='y') + .014 * np.cos(a * 24), GOLD(.12)); simsek((-.60, -.16, .30), .52, 24); alev((.58, -.16, .22), .52, ry=-14)
    for o in text('VS', mat('#FFFFFF', .14, coat=1, bottom='#FFD23A'), 'ariblk.ttf', fit=(1.10, .78), depth=.14, bevel=.05, at=(0, -.34, -.08), rim=mat('#1A0E3A', .3, coat=.8), rim_width=.09, soft=True, shear=.12): pass
    tilt(5, 8)
T = (('#FF7A5A', '#B0241A'), ('#5AB8FF', '#1450C0'), ('#C08AFF', '#5E22B0'), ('#5AD8A0', '#127A54'), ('#FFC04A', '#C86A0E'))
run(dict(s0=gok, s1=yeralti, s2=mizrak, s3=at_, s4=kopek, **harfler(5, font='PERTIBD.TTF', rim='#F0ECF8', rim2='#A8A0C8', tones=T), s10=sutun, s11=kapi, s12=carpisma), 'g54_')
