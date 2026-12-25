# Rakun Soyguncu: mücevher kutusu, fötr şapka, el feneri, maymuncuk, rakun (saçılım), gökkuşağı, üç değerde para, yonca, altın çömlek.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ortak import *
setup()
def kutu():
    k = mat('#7A2A9A', .25, coat=.9, bottom='#380A54'); add(D(box((.78, .50, .34), .08, (0, 0, -.50)), box((.68, .40, .30), .05, (0, 0, -.26))), k); add(box((.78, .07, .44), .07, (0, .52, .26), rx=-14), k); add(U(torus(.02, .02, (0, 0, 9)), D(box((.80, .52, .05), .03, (0, 0, -.20)), box((.68, .40, .2), .03, (0, 0, -.20))), D(box((.80, .09, .46), .05, (0, .50, .26), rx=-14), box((.68, .4, .34), .05, (0, .46, .26), rx=-14))), GOLD(.1)); add(box((.68, .03, .34), .04, (0, .44, .25), rx=-14), mat('#E83A6A', .6, sss=.2))
    r = np.random.RandomState(7); add(U(*[ball(.075, (math.sin(a) * .52, -.40 - .06 * math.cos(a * 2), -.12 - .16 * abs(math.cos(a)))) for a in np.linspace(-1.5, 1.5, 13)]), mat('#FFF8F0', .1, coat=1, sss=.3)); add(U(ball((.60, .34, .22), (0, 0, -.18)), *[cyl(.13, .028, (r.uniform(-.5, .5), r.uniform(-.3, .2), r.uniform(-.02, .14)), rx=r.uniform(-60, 60), ry=r.uniform(-60, 60), e=.012) for _ in range(12)]), GOLD(.1))
    for x, z, a, b, c, q in ((-.34, .16, '#8A0014', '#F01E3A', '#FF9AA8', .24), (.34, .18, '#04562A', '#1EC86A', '#B0FFD0', .22), (.02, .26, '#0A2A9A', '#2A7AFF', '#B0DCFF', .28)): stone(ngon(8, 1, 22.5), ((.4, -.5), (.75, -.4), (1, -.1), (.4, .4)), a, b, c, (x, -.24, z), q)
    add(cyl(.10, .04, (0, -.53, -.42), axis='y', e=.02), GOLD(.1)); tilt(14, 18)
def sapka():
    m = mat('#4A5268', .6, coat=.25, bottom='#1C2030'); u = np.sqrt(X * X + (Y * 1.2) ** 2); z2 = Z + .34 - .20 * np.clip(np.abs(X) - .30, 0, 1) ** 1.3; tepe = D(ball((.56, .46, .62), (0, .02, -.10)), U(ball((.12, .5, .20), (0, 0, .56)), mirror(ball((.12, .16, .20), (.30, -.40, .34)))), k=.14); add(U(np.maximum(np.abs(z2) - .045, u - 1.0) * .8, np.maximum(tepe, -.34 - Z), k=.06), m); add(np.maximum(ball((.585, .485, .65), (0, .02, -.10)), np.abs(Z + .18) - .10), mat('#E8303A', .35, coat=.8, bottom='#8A0A16')); add(slab(smooth([(0, 0), (.12, .30), (.05, .66), (-.10, .30)], 5), .04, .025, at=(.50, -.26, -.14), ry=20, puff=.06), mat('#5AE0A0', .4, coat=.6, bottom='#1A8A5A')); tilt(14, 16)
def fener():
    k = mat('#E8303A', .2, coat=.9, bottom='#8A0A16'); add(U(cap((.44, 0, -.62), (-.02, 0, .02), .19), k=0), k); add(U(cap((.02, 0, -.04), (-.22, 0, .30), .20, .42), k=0), SILVER(.16)); add(cap((-.22, -.06, .30), (-.28, -.10, .38), .35), mat('#FFC81E', .1, coat=1, emit=1.1, emit_color='#FFB01A')); add(ball(.20, (-.34, -.34, .44)), mat('#FFFFFF', .1, emit=3, emit_color='#FFF6C0')); add(U(*[cap((.44 - .46 * t - .10, .0, -.62 + .64 * t), (.44 - .46 * t + .10, .0, -.62 + .64 * t), .195) for t in (.04, .5, .94)]), IRON()); add(box((.06, .05, .11), .03, (.20, -.18, -.28), ry=-35), mat('#FFD02A', .2, coat=1))
    add(slab([(-.36, .30), (-.02, .58), (-.40, 1.20), (-1.10, .62)], .03, .02, at=(0, .20, 0)), mat('#FFF2A0', .4, trans=.75, ior=1.02, emit=.55, emit_color='#FFE88A')); tilt(6, 10)
def maymuncuk():
    s = SILVER(.14); add(U(torus(.26, .055, (0, 0, .62), axis='y')), GOLD(.1))
    for x, ry, uc in ((-.30, 24, 0), (0, 0, 1), (.30, -24, 2)):
        a = math.radians(ry); p = lambda d, k=0: (-math.sin(a) * d + math.cos(a) * k + x * .2, -.08 + .05 * uc, .42 - math.cos(a) * d - math.sin(a) * k); kol = U(cap(p(-.04), p(.42), .085, .075), cap(p(.42), p(1.16), .042, .036))
        add(kol, s); add(cap(p(-.02), p(.34), .105, .095), mat(('#3A8AF0', '#E8303A', '#2AB86A')[uc], .25, coat=.9)); add([U(cap(p(1.16), p(1.16, .16), .036), cap(p(1.16, .16), p(1.04, .16), .034)), U(cap(p(1.16), p(1.22, .12), .036), cap(p(1.0), p(1.0, .12), .034)), U(cap(p(1.16), p(1.08, -.15), .036, .02))][uc], s)
    tilt(6, 14)
def rakun():
    g = mat('#9AA4B4', .6, sss=.2, bottom='#5A6272'); k = mat('#22242E', .55, coat=.2); w = mat('#F4F6FA', .55, sss=.25); bas = U(ball((.62, .48, .50), (0, 0, .02)), mirror(ball((.22, .16, .24), (.44, .06, .44))), k=.07); add(bas, g); add(mirror(ball((.13, .06, .15), (.44, -.08, .44))), k); add(U(mirror(ball((.22, .12, .15), (.24, -.38, .09), ry=18)), k=0), k); add(U(ball((.20, .26, .16), (0, -.38, -.14)), mirror(cap((.10, -.40, .27), (.40, -.24, .26), .06, .04)), mirror(ball((.16, .14, .18), (.44, -.18, -.14))), k=.04), w)
    add(mirror(ball((.095, .06, .10), (.22, -.48, .10))), WHITE()); add(mirror(ball((.055, .045, .065), (.205, -.525, .10))), mat('#3AC8F0', .1, coat=1)); add(mirror(ball((.028, .03, .036), (.20, -.558, .10))), INK()); add(ball((.085, .06, .065), (0, -.63, -.08)), INK()); add(tube(curve([(-.12, -.60, -.22), (0, -.62, -.26), (.16, -.56, -.17)], 10), .018), INK()); add(cap((.07, -.60, -.24), (.07, -.60, -.31), .025, .012), WHITE())
    s = mat('#2A3A5A', .5, coat=.4, bottom='#101A30'); u = np.sqrt(X * X + (Y * 1.2) ** 2); add(U(np.maximum(np.abs(Z - .46 + .12 * np.clip(-Y, 0, 1)) - .035, u - .62) * .8, np.maximum(D(ball((.40, .36, .42), (0, .04, .56)), ball((.10, .4, .14), (0, 0, .98)), k=.1), .46 - Z), k=.05), s); add(np.maximum(ball((.42, .38, .45), (0, .04, .56)), np.abs(Z - .55) - .06), mat('#E8303A', .3, coat=.8)); add(ball((.58, .34, .28), (0, .06, -.72)), s)
    yazi('BONUS', (0, -.60, -.74), (1.76, .46), a='#FFF6A0', b='#FFA01A', rim='#1A2A5A', font='BERNHC.TTF'); tilt(4, 10)
def gokkusagi():
    for i, c in enumerate(('#FF2E3A', '#FF8A1E', '#FFE02A', '#3AD85A', '#2A9AFF', '#8A4AF0')): R = .92 - i * .098; add(np.maximum(torus(R, .062, (0, 0, -.32), axis='y'), -.34 - Z), mat(c, .12, coat=1, emit=.45))
    b = mat('#FFFFFF', .7, sss=.3, bottom='#D0E0F8'); add(U(*[ball((q, q * .8, q * .8), (s * (.62 + x), -.10, -.42 + z)) for s in (-1, 1) for q, x, z in ((.24, 0, 0), (.18, .24, -.05), (.18, -.22, -.05), (.17, .06, .14))], k=.06), b); add(U(*[slab(star(4, r, r * .2), .02, .01, at=p) for r, p in ((.26, (0, -.4, .20)), (.15, (-.44, -.4, .62)), (.13, (.50, -.4, .56)))]), mat('#FFFFFF', .2, emit=2.6)); tilt(6, 8)
def para(m, tas):
    def f():
        sikke(m(.12)); stone(ngon(8, 1, 22.5), ((.4, -.5), (.75, -.4), (1, -.1), (.4, .4)), *tas, (0, -.30, .10), .30); tilt(2, 10)
    return f
def yoncas():
    g = GOLD(.1); add(U(cyl(.94, .08, (0, .16, 0), axis='y', e=.05)), mat('#0E5A2A', .3, coat=.8, bottom='#063A18')); add(torus(.92, .07, (0, .10, 0), axis='y'), g); yonca(.92, (0, -.10, .04)); tilt(2, 8); return {'scale': 2.10}
def comlek():
    kupun(mat('#2A2E3A', .25, .5, coat=.9, bottom='#0A0C12')); yonca(.36, (0, -.78, -.34)); add(U(*[slab(star(4, r, r * .2), .02, .01, at=p) for r, p in ((.24, (.30, -.6, .74)), (.15, (-.40, -.6, .62)))]), mat('#FFFFFF', .2, emit=2.4)); tilt(12, 10)
T = (('#FF6A5A', '#A81420'), ('#6AB0F0', '#2A4AA0'), ('#C89AE8', '#5A2A98'), ('#6AD89A', '#14784A'), ('#FFC85A', '#C8700A'))
run(dict(s0=kutu, s1=sapka, s2=fener, s3=maymuncuk, **harfler(4, 'A K Q J', font='BERNHC.TTF', rim='#3A4664', rim2='#141A2C', tones=T), s8=rakun, s9=gokkusagi, s10=para(COPPER, ('#7A2A0A', '#E8783A', '#FFD0A0')), s11=para(SILVER, ('#1A3A7A', '#4A9AF0', '#D0ECFF')), s12=para(GOLD, ('#7A0014', '#F01E3A', '#FFA0B0')), s13=yoncas, s14=comlek), 'g67_')
