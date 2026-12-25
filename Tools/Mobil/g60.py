# Obur Tavşan: ahır, traktör, korkuluk, süt güğümü, mısır, kabak, domates, bezelye, turp, tavşan (joker), ayçiçeği (saçılım), havuç.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ortak import *
setup()
YES = lambda: mat('#4AC83A', .35, coat=.6, bottom='#1A7A1E')
def yaprak(at, ry, s=1, m=None): add(slab([(p * s, q * s) for p, q in smooth([(0, 0), (.16, .22), (.10, .52), (0, .70), (-.10, .52), (-.16, .22)], 6)], .05, .035, at=at, ry=ry, puff=.18), m or YES())
def ahir():
    k = mat('#E0342A', .45, coat=.3, bottom='#96140E'); b = mat('#FFF4E4', .4); add(U(box((.72, .46, .46), .04, (0, 0, -.36)), slab([(-.72, .08), (.72, .08), (.46, .54), (0, .80), (-.46, .54)], .46, .03)), k)
    d = mat('#6A3E2A', .5, bottom='#3A1E12'); add(U(*[slab([(a[0], a[1]), (c[0], c[1]), (c[0] * 1.02, c[1] + .10), (a[0] * 1.02, a[1] + .10)], .56, .03) for a, c in (((-.86, .06), (-.50, .56)), ((-.50, .56), (0, .84)), ((0, .84), (.50, .56)), ((.50, .56), (.86, .06)))]), d)
    add(D(box((.32, .05, .36), .02, (0, -.48, -.46)), box((.26, .2, .30), .01, (0, -.5, -.46))), b); add(U(cap((-.26, -.50, -.76), (.26, -.50, -.16), .035), cap((.26, -.50, -.76), (-.26, -.50, -.16), .035)), b); add(D(cyl(.17, .05, (0, -.48, .36), axis='y'), cyl(.12, .2, (0, -.5, .36), axis='y')), b); add(cyl(.12, .03, (0, -.47, .36), axis='y'), mat('#3A1A10', .6)); tilt(8, 22)
def traktor():
    g = mat('#28B84A', .16, coat=1, bottom='#0A6A22'); add(U(box((.46, .26, .20), .08, (-.36, 0, .02)), box((.34, .30, .16), .06, (.34, 0, -.08)), k=.04), g); s = mat('#1A1A22', .55); y = mat('#FFD02A', .2, coat=.9, bottom='#E08A0A')
    for x, z, r, w in ((.42, -.36, .44, .13), (-.52, -.54, .26, .10)):
        for q in (-.36, .36): add(U(torus(r * .78, r * .26, (x, q, z), axis='y'), *[box((.05, w, r * .16), .02, (x + math.sin(a) * r, q, z + math.cos(a) * r), ry=math.degrees(a)) for a in np.arange(12) * math.pi / 6]), s); add(cyl(r * .52, w * .9, (x, q, z), axis='y'), y); add(cyl(r * .16, w * 1.2, (x, q, z), axis='y'), IRON())
    add(U(*[cap((x, q, .10), (x * .96, q, .66), .035) for x in (.14, .62) for q in (-.24, .24)]), IRON()); add(box((.36, .34, .05), .04, (.38, 0, .70)), g); add(U(cap((-.46, .06, .2), (-.46, .06, .52), .05), cyl(.07, .04, (-.46, .06, .54))), IRON()); add(ball((.05, .06, .06), (-.82, -.14, .06)), mat('#FFF6D0', .05, coat=1, emit=1)); tilt(8, 26)
def korkuluk():
    h = mat('#F6CE7A', .75, noise=('#C8903A', 8), bottom='#D89A44'); add(U(ball((.42, .38, .40), (0, 0, .10))), h); s = mat('#7A4A1E', .7, noise=('#4A2A0E', 6)); add(U(cyl(.70, .05, (0, 0, .40), e=.04), lathe([(.44, .40), (.40, .70), (.24, .90), (.06, 1.0)]), k=.06), s); add(torus(.42, .05, (0, 0, .50), axis='z'), mat('#E03A3A', .4))
    add(mirror(cyl(.095, .05, (.16, -.36, .16), axis='y', e=.03)), mat('#2A3A8A', .15, coat=1)); add(slab([(0, .10), (.08, -.06), (-.08, -.06)], .05, .02, at=(0, -.40, .02), puff=.1), mat('#FF7A2A', .4)); add(U(tube(curve([(-.24, -.31, -.06), (0, -.40, -.17), (.24, -.31, -.06)], 12), .022), *[cap((x, -.37, z - .05), (x, -.38, z + .05), .016) for x, z in ((-.12, -.13), (0, -.17), (.12, -.13))]), INK())
    add(U(ball((.60, .32, .30), (0, .06, -.66)), k=0), mat('#3A7AD8', .6, noise=('#E03A4A', 3), bottom='#1A3A8A')); r = np.random.RandomState(4); add(U(*[cap((x, -.1 + r.uniform(-.1, .1), -.36), (x * 1.5 + r.uniform(-.08, .08), -.22, -.58 + r.uniform(-.05, .05)), .022, .012) for x in np.linspace(-.44, .44, 16)]), mat('#FFE08A', .6)); tilt(6, 12)
def gugum():
    s = mat('#F4F8FF', .16, .25, coat=1, bottom='#A8B8D0'); add(lathe([(.50, -.86), (.54, -.80), (.54, -.10), (.46, .12), (.30, .30), (.28, .52), (.36, .60)]), s); add(U(torus(.54, .035, (0, 0, -.60), axis='z'), torus(.54, .035, (0, 0, -.16), axis='z')), s); add(U(cyl(.38, .05, (0, 0, .66), e=.04), ball((.24, .24, .10), (0, 0, .74)), ball(.07, (0, 0, .86))), mat('#3A9AF0', .2, coat=1, bottom='#1250A8')); add(mirror(torus(.15, .04, (.52, 0, .10), axis='y')), s)
    add(U(ball((.24, .05, .24), (0, -.52, -.38)), k=0), mat('#FFFFFF', .2, coat=.8)); add(U(slab(heart(.15, 40), .03, .02, at=(0, -.58, -.38), puff=.1)), mat('#FF5A7A', .2, coat=1)); tilt(12, 14)
def misir():
    f = lathe([(.12, -.72), (.30, -.50), (.36, -.10), (.32, .36), (.18, .74), (.05, .88)]); x, y, z = X, Y, Z; f = f - .030 * np.cos(np.arctan2(y, x) * 13) * np.cos(z * 34); add(f, mat('#FFD62E', .16, coat=1, sss=.2, bottom='#F09A0A'))
    for at, ry, s in (((-.10, -.24, -.86), -26, 1.45), ((.12, -.26, -.86), 28, 1.40), ((0, .28, -.86), -6, 1.6), ((-.02, -.36, -.90), 4, .95)): yaprak(at, ry, s)
    tilt(6, 0, 16)
def kabak():
    a = np.arctan2(Y, X); f = ball((.88, .78, .64), (0, 0, -.12)) + .05 * np.abs(np.sin(a * 4)) ** .6 * -1 + .05; f = np.maximum(f, -(ball(.16, (0, 0, .58)))); add(f, mat('#FF8A1E', .24, coat=.9, sss=.15, bottom='#D04A06')); add(tube(curve([(0, 0, .36), (.02, 0, .60), (.14, -.04, .78), (.28, -.06, .80)], 12), .10, .065), mat('#5A8A2A', .5, bottom='#2E5A14')); yaprak((.05, -.30, .44), 74, .9); add(tube(curve([(-.05, -.2, .46), (-.32, -.42, .50), (-.46, -.44, .34), (-.36, -.52, .26)], 16), .024), YES()); tilt(14, 10)
def domates():
    add(U(*[ball((.52, .50, .62), (math.cos(t) * .24, math.sin(t) * .24, -.10)) for t in np.arange(5) * 1.2566], k=.16), mat('#FF2E22', .08, coat=1, sss=.3, bottom='#B80A12')); add(U(*[slab(smooth([(0, 0), (.10, .20), (0, .56), (-.10, .20)], 6), .035, .03, at=(0, 0, 0), puff=.1) * 1 for _ in (0,)], k=0) if False else U(*[cap((0, 0, .52), (math.cos(t) * .42, math.sin(t) * .42, .50 - .05 * (i % 2)), .075, .02) for i, t in enumerate(np.arange(6) * 1.047 + .3)], k=.05), YES()); add(tube(curve([(0, 0, .50), (.02, 0, .68), (.12, -.02, .80)], 8), .055, .045), YES()); tilt(18, 8)
def bezelye():
    k = mat('#5AD83A', .2, coat=.9, bottom='#1E8A1E'); p = curve([(-.88, 0, .30), (-.40, 0, -.12), (.20, 0, -.26), (.88, 0, .06)], 24); f = None
    for i, q in enumerate(p): r = .30 * math.sin(math.pi * (i + 1.2) / 26) ** .6; b = ball(r, q); f = b if f is None else U(f, b, k=.05)
    add(D(f, tube([(q[0], -.30, q[2] + .03) for q in p[4:-4]], .20), k=.03), k); add(U(*[ball(r, (p[i][0], -.17, p[i][2] + .01)) for i, r in ((5, .15), (9, .19), (13, .205), (17, .185), (20, .14))]), mat('#B0F85A', .1, coat=1, sss=.25, bottom='#4AC82A')); add(tube(curve([(-.86, 0, .30), (-1.0, 0, .46), (-.96, 0, .60)], 8), .05, .035), k); tilt(6, 0)
def turp():
    add(U(ball((.56, .52, .52), (0, 0, -.12)), cap((0, 0, -.5), (.06, 0, -1.0), .13, .02), k=.16), mat('#F01E6A', .12, coat=1, sss=.2, bottom='#D81458')); add(U(cap((.02, 0, -.62), (.07, 0, -1.02), .125, .022), ball((.24, .23, .10), (.01, 0, -.60)), k=.06), mat('#FFF4F8', .3, coat=.6, sss=.3)); add(U(*[tube(curve([(x * .3, 0, .30), (x * .7, 0, .56), (x * 1.3, 0, .74)], 8), .045) for x in (-.24, 0, .24)]), YES())
    for x, ry in ((-.20, -36), (0, 2), (.20, 38)): yaprak((x, -.02, .52), ry, .78)
    tilt(8, 6, 14)
def tavsan():
    t = mat('#FFFFFF', .45, sss=.3, coat=.2, bottom='#D8D4E8'); p = mat('#FFA8C0', .4, sss=.3); add(U(ball((.44, .40, .40), (0, 0, .04)), mirror(ball((.22, .22, .19), (.17, -.16, -.14))), mirror(tube(curve([(.16, .04, .36), (.24, .04, .70), (.30, .02, 1.02)], 10), .125, .105)), k=.07), t); add(mirror(tube(curve([(.18, -.07, .46), (.25, -.08, .70), (.30, -.09, .94)], 8), .058, .05)), p)
    gozler(.17, -.36, .14, .115, '#3A8AE8'); add(ball((.07, .05, .05), (0, -.42, -.02)), mat('#FF6A90', .2, coat=1)); add(tube(curve([(-.13, -.385, -.12), (0, -.42, -.17), (.13, -.385, -.12)], 10), .02), INK()); add(box((.065, .03, .075), .015, (0, -.405, -.22)), WHITE()); add(mirror(ball((.08, .03, .05), (.29, -.32, -.03))), mat('#FFB8CC', .5)); add(U(ball((.42, .32, .30), (0, .04, -.56))), t)
    add(cap((.38, -.40, -.34), (.12, -.52, -.62), .125, .03), mat('#FF8A1E', .25, coat=.9, bottom='#E05A06')); add(U(*[cap((.38, -.38, -.33), (.38 + x, -.36, -.12), .035, .02) for x in (-.05, .05, .14)]), YES()); yazi('WILD', (0, -.60, -.84), (1.60, .44), a='#FFF6A0', b='#FF9A1A', rim='#2A6A12', font='SHOWG.TTF'); tilt(3, 8)
def aycicegi():
    s = mat('#FFC81E', .3, coat=.6, sss=.2, bottom='#FF8A0A'); add(U(*[slab(smooth([(0, .38), (.13, .62), (0, .98), (-.13, .62)], 6), .045, .035, at=(0, .06 * (i % 2), .08), ry=i * 22.5, puff=.14) for i in range(16)]), s); f = ball((.44, .18, .44), (0, -.02, .08)); add(f + .014 * np.cos(X * 60) * np.cos(Z * 60), mat('#7A4216', .5, bottom='#4A220A')); gozler(.14, -.18, .16, .075, '#3A2010'); add(tube(curve([(-.15, -.215, .0), (0, -.235, -.08), (.15, -.215, .0)], 10), .022), INK())
    yazi('BONUS', (0, -.42, -.66), (1.72, .46), a='#FFF6A0', b='#FF9A1A', rim='#2A6A12', font='SHOWG.TTF'); tilt(4, 10)
def havuc():
    f = lathe([(.03, -.98), (.12, -.70), (.26, -.20), (.33, .20), (.26, .42)]); f = f + .016 * np.maximum(0, np.cos(Z * 26)) ** 6; add(f, mat('#FF8A1E', .2, coat=1, sss=.25, bottom='#E85006'))
    for x, ry, s in ((-.08, -34, .80), (0, 0, .95), (.08, 34, .80), (-.03, -14, .85), (.05, 18, .85)): yaprak((x, .02, .36), ry, s)
    tilt(6, 0, 24)
run(dict(s0=ahir, s1=traktor, s2=korkuluk, s3=gugum, s4=misir, s5=kabak, s6=domates, s7=bezelye, s8=turp, s9=tavsan, s10=aycicegi, s11=havuc), 'g60_')
