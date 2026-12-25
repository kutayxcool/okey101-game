import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ortak import *
setup()
def goz():
    sk = mat('#2A7A6A', .35, coat=.9, noise=('#0E4A44', 7)); lid = D(ball((.86, .46, .70), (0, .10, .02)), slab(smooth([(-.66, 0), (-.28, .36), (.28, .36), (.66, 0), (.28, -.32), (-.28, -.32)], 6), .8, .05), k=.05); add(lid, sk); add(ball((.60, .36, .42), (0, .06, .02)), mat('#FFF4B8', .05, coat=1, bottom='#E8A83A')); add(ball((.27, .10, .30), (0, -.255, .02)), mat('#9AFF3A', .05, coat=1, emit=.8, emit_color='#5AE01E')); add(ball((.085, .06, .24), (0, -.325, .02)), INK()); add(ball((.05, .03, .05), (-.14, -.345, .16)), WHITE())
    for i, a in enumerate(np.linspace(-math.pi * .06, math.pi * 1.06, 8)):
        c, s = math.cos(a), math.sin(a); w = .30 * (1 if i % 2 else -1); p = curve([(c * .66, .06, s * .50), (c * .92, .02, s * .74), (c * 1.02 - s * w * .6, -.10, s * .90 + c * w * .6), (c * .92 - s * w * 1.3, -.20, s * .98 + c * w * 1.2)], 16); add(tube(p, .13, .035), sk); add(U(*[ball(.036, (p[q][0], p[q][1] - .10 * (1 - q / 18), p[q][2])) for q in (3, 6, 9)]), mat('#E8F0A8', .3, coat=.6))
    tilt(4, 8)
def tilsim():
    g = GOLD(); add(slab(smooth([(0, .84), (.62, .50), (.72, -.16), (.34, -.76), (0, -.92), (-.34, -.76), (-.72, -.16), (-.62, .50)], 5), .10, .07, puff=.20), g); add(U(torus(.44, .045, (0, -.26, -.02), axis='y'), *[cap((math.cos(a) * .44, -.25, math.sin(a) * .44 - .02), (math.cos(a) * .62, -.20, math.sin(a) * .62 - .02), .04, .02) for a in np.arange(10) * math.pi / 5]), g); add(ball((.36, .18, .36), (0, -.20, -.02)), gem('#1ED8A8')); add(ball((.07, .05, .28), (0, -.37, -.02)), INK()); add(torus(.14, .045, (0, 0, .96), axis='y'), g); add(U(*[torus(.09, .028, (s * (.16 + .13 * i), 0, 1.02 + .10 * i), axis='y' if i % 2 else 'z') for s in (-1, 1) for i in range(3)]), g); add(U(*[ball(.05, (s * x_, -.20, z_)) for s in (-1, 1) for x_, z_ in ((.50, .42), (.56, -.24), (.28, -.66))]), gem('#FF3A5A')); tilt(6, 14)
def yuzuk():
    m = SILVER(.18); add(torus(.60, .15, (0, .10, -.34), axis='y'), m); b = mat('#F0F2F6', .18, .7, coat=.6, bottom='#8E98AC'); sk = U(ball((.48, .44, .42), (0, -.06, .50)), box((.27, .26, .20), .10, (0, -.18, .14)), mirror(ball((.13, .12, .10), (.32, -.30, .36))), k=.07); sk = D(sk, U(mirror(ball((.15, .22, .14), (.19, -.42, .46), ry=8)), slab([(-.07, .20), (.07, .20), (0, .34)], .3, .02, at=(0, -.40, 0)), k=.01), k=.03); add(sk, b); add(mirror(ball((.10, .07, .095), (.19, -.40, .46))), mat('#FF2A3A', .05, coat=1, emit=1.4, emit_color='#FF1A2A')); add(U(*[box((.040, .05, .075), .018, (-.21 + .084 * i, -.42, .05)) for i in range(6)]), WHITE()); add(U(*[cap((-.24 + .096 * i, -.40, -.05), (-.24 + .096 * i, -.40, .14), .012) for i in range(6)]), INK()); tilt(8, 24)
def yilan():
    s = mat('#2AC86A', .2, coat=1, noise=('#0A6A3A', 9)); g = GOLD(); p = curve([(math.cos(a) * r, .02 * math.sin(a * 3), math.sin(a) * r - .06) for a, r in zip(np.linspace(1.9, 1.9 + math.pi * 2.05, 18), np.linspace(.66, .70, 18))], 60); add(tube(p, .13, .06), s); 0
    h = np.array(p[0]); add(U(ball((.24, .17, .18), (h[0] - .10, -.10, h[2] + .10), ry=-28), ball((.13, .12, .10), (h[0] + .12, -.14, h[2] + .02)), k=.06), s); add(U(ball((.055, .05, .065), (h[0] - .16, -.25, h[2] + .15)), ball((.055, .05, .065), (h[0] + .02, -.25, h[2] + .15))), mat('#FFD23B', .05, coat=1, emit=.6)); add(U(ball((.02, .03, .05), (h[0] - .16, -.295, h[2] + .15)), ball((.02, .03, .05), (h[0] + .02, -.295, h[2] + .15))), INK()); add(U(tube([(h[0] + .20, -.20, h[2] - .02), (h[0] + .32, -.26, h[2] - .10), (h[0] + .44, -.26, h[2] - .06)], .026), tube([(h[0] + .32, -.26, h[2] - .10), (h[0] + .40, -.26, h[2] - .20)], .024)), candy('#FF2A4A'))
    add(U(torus(.32, .05, (0, -.04, -.62), axis='y'), ball((.10, .08, .08), (0, -.04, -.30))), g); add(ball((.28, .18, .28), (0, -.06, -.62)), gem('#A83AFF')); tilt(6, 10)
R1 = [(1, 0), (.86, -.20), (.58, -.30), (.9, .22)]
def tas(o, d, m, l):
    def f(): stone(o, R1, d, m, l, s=.90); tilt(6, 14)
    return f
def rune(o, d, m, l, lines):
    def f():
        stone(o, [(1, 0), (.84, -.22), (.9, .22)], d, m, l, s=.92); add(U(*[tube([(a[0], -.255, a[1]), (b[0], -.255, b[1])], .042) for a, b in lines]), mat('#FFFFFF', .2, emit=1.6, emit_color=l)); tilt(6, 14)
    return f
def kitap():
    lt = mat('#6A2A8A', .45, coat=.6, noise=('#3A0E5A', 6)); pg = mat('#F4E4BC', .7, noise=('#D0B47A', 20)); g = GOLD(); add(U(box((.70, .05, .90), .04, (0, -.20, 0)), box((.70, .05, .90), .04, (0, .22, 0)), np.maximum(cyl(.26, .90, (-.66, .01, 0)), X + .56), k=.02), lt); add(box((.64, .16, .83), .02, (.02, .01, 0)), pg)
    add(U(*[slab([(0, 0), (.30, 0), (0, .30)], .06, .03, at=(sx * .72, -.24, sz * .92), ry={(-1, -1): 0, (1, -1): 90, (1, 1): 180, (-1, 1): -90}[(sx, sz)]) for sx, sz in ((1, -1), (1, 1), (-1, 1), (-1, -1))]), g); add(U(torus(.36, .035, (0, -.26, .06), axis='y'), *[tube([(math.cos(a) * .35, -.26, math.sin(a) * .35 + .06), (math.cos(a + 4 * math.pi / 5) * .35, -.26, math.sin(a + 4 * math.pi / 5) * .35 + .06)], .024) for a in np.arange(5) * 2 * math.pi / 5 + math.pi / 2]), g); add(ball((.15, .08, .11), (0, -.28, .06)), mat('#9AFF3A', .05, coat=1, emit=.9, emit_color='#5AE01E')); add(ball((.03, .05, .10), (0, -.345, .06)), INK()); add(U(box((.10, .24, .07), .03, (.72, .0, .0))), g); yazi('WILD', (0, -.42, -.62), (1.5, .44), rim='#2A0A4A'); tilt(6, 22)
def muhur():
    b = STONE('#8A98A8', '#4A5668'); add(D(cyl(.92, .16, axis='y', e=.05), torus(.72, .05, (0, -.17, 0), axis='y'), k=.01), b); gl = mat('#5AF0D8', .2, emit=1.5, emit_color='#1EE0C0'); add(torus(.72, .034, (0, -.15, 0), axis='y'), gl)
    add(U(tube(curve([(math.cos(a) * r, -.18, math.sin(a) * r) for a, r in zip(np.linspace(0, 5 * math.pi, 30), np.linspace(.08, .52, 30))], 60), .045, .035)), gl); add(U(*[slab([(-.05, -.06), (.05, -.06), (0, .08)], .03, .02, at=(math.cos(a) * .83, -.17, math.sin(a) * .83), ry=math.degrees(a) - 90) for a in np.arange(12) * math.pi / 6]), gl); add(D(cyl(.98, .10, (0, .04, 0), axis='y', e=.04), cyl(.90, .3, (0, 0, 0), axis='y')), GOLD()); tilt(6, 12)
hx = [(0, 1.0), (.84, .50), (.84, -.50), (0, -1.0), (-.84, -.50), (-.84, .50)]
run(dict(s0=goz, s1=tilsim, s2=yuzuk, s3=yilan,
    s4=rune(hx, '#0A1E9A', '#2A7AFF', '#9AD0FF', [((-.24, .40), (-.24, -.40)), ((-.24, .40), (.26, .10)), ((.26, .10), (-.24, -.10))]),
    s5=rune(ngon(8, 1, 22.5), '#00581E', '#1ED860', '#A0FFB8', [((0, .42), (0, -.42)), ((0, .42), (.28, .14)), ((0, .42), (-.28, .14))]),
    s6=rune([(0, 1.0), (.78, .30), (.52, -.80), (-.52, -.80), (-.78, .30)], '#8A0014', '#FF2A44', '#FF9AA0', [((-.26, -.38), (0, .40)), ((0, .40), (.26, -.38)), ((-.18, -.12), (.18, -.12))]),
    s7=rune([(-.62, .86), (.62, .86), (.92, .30), (0, -1.0), (-.92, .30)], '#4A0A8A', '#A83AFF', '#E0B0FF', [((-.28, .46), (.28, .0)), ((.28, .46), (-.28, .0)), ((0, .24), (0, -.44))]), s8=kitap, s9=muhur), 'g43_')
