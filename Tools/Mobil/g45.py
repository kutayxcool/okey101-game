import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ortak import *
setup()
G = odunc('g9')
def yedi():
    text('7', mat('#FF2A3A', .10, coat=1, bottom='#A80A1A'), 'ariblk.ttf', fit=(1.05, 1.5), depth=.20, bevel=.06, at=(0, -.10, .0), rim=GOLD(), rim_width=.09, soft=True); add(U(*[slab(star(4, r, r * .28), .04, .02, at=p, puff=.06) for p, r in (((-.62, -.2, .62), .20), ((.66, -.2, -.40), .24), ((.60, -.2, .74), .13))]), mat('#FFFFFF', .2, emit=1.4)); tilt(6, 14)
def fis():
    c = candy('#1E6AF0', '#0A2A9A'); g = GOLD(); add(cyl(.92, .16, axis='y', e=.05), c); add(U(*[slab([(math.cos(a + e) * q, math.sin(a + e) * q) for e, q in ((-.17, .70), (-.17, .945), (0, .955), (.17, .945), (.17, .70), (0, .71))], .175, .015) for a in np.arange(8) * math.pi / 4]), WHITE()); add(U(torus(.64, .04, (0, -.17, 0), axis='y'), cyl(.56, .03, (0, -.17, 0), axis='y')), g); sp = [(x, -y + .02) for x, y in heart(.30)]; add(U(slab(sp, .05, .03, at=(0, -.21, .06), puff=.10), slab([(-.05, .1), (.05, .1), (.13, -.16), (-.13, -.16)], .05, .02, at=(0, -.21, -.20))), INK()); tilt(6, 22)
def maca():
    add(box((.62, .05, .90), .04), mat('#FFFFFF', .2, coat=1)); add(D(box((.56, .02, .84), .02, (0, -.055, 0)), box((.52, .2, .80), .02, (0, -.055, 0))), GOLD()); k = INK(); sp = lambda s, at: U(slab([(x * s, -y * s + .02) for x, y in heart(1)], .05, .03, at=at, puff=.14), slab([(-.10 * s, .3 * s), (.10 * s, .3 * s), (.34 * s, -.72 * s), (-.34 * s, -.72 * s)], .05, .02, at=(at[0], at[1], at[2] - .42 * s))); add(sp(.42, (0, -.08, .08)), k); text('A', INK(), 'ariblk.ttf', fit=(.22, .24), depth=.03, bevel=.01, at=(-.40, -.08, .62)); text('A', INK(), 'ariblk.ttf', fit=(.22, .24), depth=.03, bevel=.01, at=(.40, -.08, -.62)); tilt(4, 18)
def rulet():
    n = 16; add(U(torus(.90, .11, axis='y')), WOOD('#A85A28', '#8A4418'))
    for i in range(n): a0, a1 = i / n * 2 * math.pi, (i + 1) / n * 2 * math.pi; add(slab([(math.cos(a) * q, math.sin(a) * q) for q, r in ((.82, (a0 + .01, a1 - .01)), (.44, (a1 - .01, a0 + .01))) for a in r], .06, .015), candy('#12B04A' if i == 0 else '#E8202E' if i % 2 else '#1A1A22'))
    g = GOLD(); add(U(torus(.82, .035, (0, -.07, 0), axis='y'), torus(.44, .035, (0, -.07, 0), axis='y'), cyl(.43, .06, (0, 0, 0), axis='y'), lathe([(.20, 0), (.14, .16), (.06, .30), (.10, .36)], rx=-90) if 0 else ball((.18, .30, .18), (0, -.08, 0)), *[cap((0, -.22, 0), (math.cos(a) * .32, -.20, math.sin(a) * .32), .04, .05) for a in np.arange(4) * math.pi / 2 + .4]), g); add(ball(.085, (.55, -.16, .30)), WHITE()); tilt(6, 20)
def yildiz():
    add(slab(star(5, 1.0, .48), .13, .08, puff=.42), mat('#B84AFF', .10, coat=1, bottom='#4A0EB8')); add(slab(star(5, 1.06, .52), .06, .04, at=(0, .10, 0)), GOLD()); add(slab(star(5, .40, .19), .06, .04, at=(0, -.40, 0), puff=.20), candy('#FFE05A', '#FF9A0A')); tilt(6, 12)
def zar(n=0, c='#F4F4FA', dot='#D8202E'):
    def f():
        m = mat(c, .12, coat=1, sss=.15); b = box((.74, .74, .74), .16); d = {1: [(0, 0)], 2: [(-1, 1), (1, -1)], 3: [(-1, 1), (0, 0), (1, -1)], 4: [(-1, 1), (1, 1), (-1, -1), (1, -1)], 5: [(-1, 1), (1, 1), (0, 0), (-1, -1), (1, -1)], 6: [(-1, 1), (1, 1), (-1, 0), (1, 0), (-1, -1), (1, -1)]}
        if n:
            front = [(x_ * .38, -.76, z_ * .38) for x_, z_ in d[n]]; r = .19 if n == 1 else .14; add(D(b, U(*[ball((r, .07, r), p) for p in front]), k=.01), m); add(U(*[ball((r * .92, .04, r * .92), (p[0], -.715, p[2])) for p in front]), candy(dot)); s = {1: 2, 2: 3, 3: 1, 4: 5, 5: 6, 6: 4}[n]; t = 7 - s; t = t if t not in (n, 7 - n) else {1: 3, 2: 1, 3: 2, 4: 1, 5: 3, 6: 2}[n]
            add(U(*[ball((.12, .12, .035), (x_ * .36, y_ * .36, .735)) for x_, y_ in d[t]], *[ball((.035, .12, .12), (-.735, y_ * .36, z_ * .36)) for y_, z_ in d[s]]), candy(dot))
        else:
            add(b, m); add(slab(star(5, .50, .24), .07, .04, at=(0, -.76, .20), puff=.20), GOLD()); yazi('WILD', (0, -.80, -.42), (1.30, .46), a='#FFFFFF', b='#FFE08A', rim='#7A0E16', font='ariblk.ttf'); add(U(*[slab(star(5, .24, .11), .04, .02, at=(0, 0, .76), rx=90, puff=.08)]), GOLD())
        tilt(9, 13); return dict(scale=2.0)
    return f
run(dict(s0=yedi, s1=fis, s2=maca, s3=rulet, s4=G['kiraz'], **harfler(5, font='BROADW.TTF', rim='#FFD23B', rim2='#A8600E'), s10=yildiz, s11=zar(0, '#D82A3A'), **{f's{11 + i}': zar(i) for i in range(1, 7)}), 'g45_')
