"""Kapıda uygulamasının yiyecek ve içecekleri ile uygulama simgesi."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
setup(224, 72)
import random
rnd = random.Random(5)
W = lambda: mat('#FFFFFF', .22, coat=.8, bottom='#DDE2EC')
CREAM = lambda: mat('#FFF4DC', .45, sss=.2)
def glass(c, b=None): return mat(c, .04, coat=1, trans=.55, ior=1.45, bottom=b)
def bottle(c, b, label, stripe, cap_c, r=.27, neck=.095, h=1.0, body=.30):
    add(lathe([(r * .86, -h), (r, -h + .07), (r, body - .28), (r * .82, body - .08), (neck * 1.25, body + .16), (neck, body + .34), (neck, h - .14), (neck * 1.18, h - .12), (neck * 1.18, h - .05)]), glass(c, b))
    add(lathe([(neck * 1.45, h - .10), (neck * 1.45, h), (neck * 1.2, h + .04)]), cap_c)
    lo, hi = -h + .20, body - .34; add(np.maximum(cyl(r + .014, (hi - lo) / 2, (0, 0, (hi + lo) / 2), e=.01), -(cyl(r - .03, 2))), mat(label, .4, coat=.4)); add(np.maximum(cyl(r + .024, .055, (0, 0, (hi + lo) / 2), e=.01), -(cyl(r - .03, 2))), mat(stripe, .35, coat=.4))
    add(ball((.11, .03, .11), (0, -r - .012, (hi + lo) / 2)), GOLD())
def plate(r=1.0, z=-.35, c=None): add(lathe([(r * .55, z - .07), (r * .62, z - .07), (r, z + .05), (r, z + .08), (r * .62, z - .01), (.01, z - .01)]), c or W())
def seeds(points, s, m): add(U(*[ball((s, s * .6, s * .62), p, ry=rnd.uniform(0, 180)) for p in points]), m)

def simit():
    f = None
    for i in range(44):
        a = 2 * math.pi * i / 44; b = a * 5; p = (math.cos(a) * (.66 + .07 * math.cos(b)), .09 * math.sin(b), math.sin(a) * (.66 + .07 * math.cos(b))); q = ball(.215, p); f = q if f is None else U(f, q, k=.05)
    add(f, mat('#C9762A', .38, coat=.5, bottom='#8E4212', noise=None)); pts = []
    for i in range(110):
        a = rnd.uniform(0, 6.283); t = rnd.uniform(-1.05, 1.05); R = .66 + .23 * math.sin(t); pts.append((math.cos(a) * R, -.245 * math.cos(t) - .012, math.sin(a) * R))
    seeds(pts, .036, mat('#FFEFC4', .4)); return dict(pad=1.1)
def tost():
    sq = [(-.72, -.62), (.72, -.62), (.74, .40), (.52, .62), (-.52, .62), (-.74, .40)]
    for y, c in ((-.16, '#E0A04E'), (.24, '#D08A3A')): add(slab(smooth(sq, 4), .13, .09, at=(0, y, 0)), mat(c, .5, bottom='#A85E1E'))
    add(slab([(-.76, -.64), (.76, -.64), (.80, .3), (.55, .64), (-.55, .64), (-.80, .3)], .05, .04, at=(0, .04, 0)), mat('#FFC93A', .3, coat=.6)); add(U(*[tube([(-.2 + x, .02, -.62), (-.18 + x, -.10, -.80 - d)], .06, .045) for x, d in ((-.2, 0), (.16, .08), (.5, -.03))]), mat('#FFC93A', .3, coat=.6))
    add(U(*[box((.70, .02, .035), .02, (0, -.30, z)) for z in (-.38, -.13, .12, .37)]), mat('#8A4414', .6)); tilt(14, -30); return dict(pad=1.08)
def bowl(c, soup, top): 
    add(lathe([(.34, -.55), (.40, -.55), (.44, -.46), (.86, .02), (.92, .22), (.96, .24), (.98, .20), (.90, -.06), (.48, -.50)]) if False else D(lathe([(.36, -.56), (.42, -.50), (.80, -.12), (.95, .24)]), lathe([(.30, -.42), (.70, -.10), (.88, .30)])), c); add(cyl(.86, .03, (0, 0, .10), e=.02), soup); top(); tilt(34, 0); return dict(pad=1.06)
def corba():
    def top():
        add(tube(curve([(-.40, .1, .12), (-.10, -.22, .125), (.24, -.12, .12), (.10, .18, .12), (-.12, .06, .12)]), .032), mat('#D8401A', .3, coat=.8)); add(slab([(-.24, 0), (.24, 0), (.17, .17), (0, .24), (-.17, .17)], .07, .03, at=(.45, .1, .16), rx=-20), mat('#FFE23A', .25, coat=.8, sss=.3)); seeds([(rnd.uniform(-.5, .5), rnd.uniform(-.5, .4), .15) for _ in range(16)], .035, mat('#3E9A2E', .5))
    return bowl(mat('#2F7FA8', .15, coat=1, bottom='#14466A'), mat('#F2A02A', .22, coat=.8), top)
def iskembe():
    def top():
        add(tube(curve([(-.48, .05, .12), (-.1, .28, .125), (.25, .1, .12), (.05, -.25, .12), (-.25, -.12, .12)]), .040), mat('#C8301A', .25, coat=1)); add(U(ball((.10, .08, .12), (.40, -.28, .20)), ball((.09, .08, .11), (.52, -.16, .20))), mat('#FFF8EC', .35, sss=.3)); seeds([(rnd.uniform(-.5, .5), rnd.uniform(-.5, .4), .15) for _ in range(12)], .03, mat('#8A2A14', .5))
    return bowl(mat('#B8482A', .3, coat=.6, bottom='#6A2010'), mat('#FBF0D2', .25, coat=.7), top)
def lahmacun():
    add(cyl(.92, .045, e=.04), mat('#E8B878', .6, bottom='#B87838')); add(cyl(.80, .055, e=.03), mat('#C8431E', .5, noise=('#6E1E0A', 7, .35)))
    seeds([(rnd.uniform(-.55, .55), rnd.uniform(-.55, .5), .075) for _ in range(34)], .05, mat('#3FA030', .5)); add(U(*[torus(.13, .02, (x, y, .08), axis='z') for x, y in ((-.3, .2), (.25, -.3), (.36, .28))]), mat('#F4D8F0', .3)); add(slab([(-.24, 0), (.24, 0), (.17, .17), (0, .24), (-.17, .17)], .07, .03, at=(-.42, -.42, .10), rx=-30), mat('#FFE23A', .25, coat=.8, sss=.3)); tilt(38, 0); return dict(pad=1.06)
def doner():
    add(lathe([(.20, -1.05), (.26, -1.02), (.40, .30), (.40, .36)]), mat('#F6EDE0', .6, bottom='#D9C8B0')); add(U(*[box((.42, .42, .012), .01, (0, 0, z)) for z in ()]) if False else np.maximum(cyl(.415, .10, (0, 0, .05), e=.02), -cyl(.33, 3)), mat('#D8301E', .4)); add(lathe([(.36, .20), (.39, .48), (.35, .60)]), mat('#EBC48A', .55, bottom='#C08040'))
    add(U(*[ball((.12, .10, .15), (.20 * math.cos(a), .20 * math.sin(a), .66 + .05 * math.sin(a * 3)), ry=a * 40) for a in np.linspace(0, 5.6, 8)], ball(.16, (0, 0, .68)), k=.02), mat('#8A4218', .45, coat=.4, noise=('#4E200A', 9, .35))); add(U(*[ball((.10, .03, .12), (x, -.27, z), ry=t) for x, z, t in ((-.22, .64, 30), (.06, .66, -20), (.26, .62, 10))]), mat('#5DB03A', .4)); add(U(ball((.10, .06, .08), (-.08, -.28, .60)), ball((.09, .06, .07), (.20, -.26, .70))), mat('#E8321E', .2, coat=1)); tilt(12, 0, 16); return dict(pad=1.06)
def pide():
    o = [(-1.12, 0), (-.62, .34), (0, .42), (.62, .34), (1.12, 0), (.62, -.34), (0, -.42), (-.62, -.34)]; add(slab(smooth(o, 5), .11, .10, puff=.10), mat('#D8923E', .45, coat=.4, bottom='#9A5418')); i = [(x * .78, z * .66) for x, z in o]; add(slab(smooth(i, 5), .20, .06, at=(0, -.04, 0)), mat('#FFCE4A', .3, coat=.7, noise=('#E08A1E', 6, .3)))
    add(U(*[ball((.10, .05, .09), (x, -.25, z)) for x, z in ((-.52, .06), (-.24, -.10), (.02, .12), (.28, -.08), (.54, .06))]), mat('#B82A18', .3, coat=.7)); add(U(*[ball((.06, .04, .05), (x, -.25, z)) for x, z in ((-.38, .14), (-.10, .02), (.16, .16), (.42, .10), (.12, -.16), (-.42, -.12))]), mat('#3E8E2E', .35, coat=.6)); tilt(-14, 0, 14); return dict(pad=1.06)
def adana():
    add(slab(smooth([(-1.0, -.50), (1.0, -.56), (1.06, .20), (.5, .42), (-.6, .40), (-1.06, .1)], 5), .06, .05, at=(0, .28, 0)), mat('#F0D2A0', .6, noise=('#C08A4A', 4, .32))); add(cap((-1.22, 0, .02), (1.22, 0, .02), .035), SILVER()); f = None
    for i in range(12): q = ball((.13, .17, .20), (-.80 + i * .145, 0, .02 + .012 * math.sin(i * 2.1))); f = q if f is None else U(f, q, k=.05)
    add(f, mat('#8E3A18', .38, coat=.6, noise=('#4A1808', 7, .32))); add(tube(curve([(-.62, -.16, -.40), (-.2, -.18, -.46), (.12, -.16, -.40)]), .11, .04), mat('#4E9A2E', .25, coat=.8, noise=('#25400E', 5, .3))); add(U(ball((.19, .14, .17), (.56, -.10, -.36)), k=.02), mat('#E03A1E', .2, coat=1, noise=('#7A1808', 4, .25))); tilt(-8, 0, 10); return dict(pad=1.05)
def kahvalti():
    plate(1.05, -.2); m = {}; add(ball((.34, .30, .05), (-.36, .18, -.13)), CREAM()); add(ball((.13, .13, .09), (-.36, .18, -.09)), mat('#FFA81E', .12, coat=1)); add(U(*[ball((.12, .12, .05), (x, y, -.13)) for x, y in ((.18, .46), (.40, .36), (.02, .28))]), mat('#E8321E', .15, coat=1)); add(U(*[ball(.075, (x, y, -.12)) for x, y in ((-.55, -.30), (-.40, -.42), (-.62, -.12), (-.24, -.50))]), mat('#1E1A2A', .12, coat=1)); add(U(box((.16, .11, .07), .02, (.10, -.30, -.10)), box((.16, .11, .07), .02, (.18, -.10, -.09))), CREAM()); add(U(*[cyl(.10, .03, (x, y, -.12)) for x, y in ((.44, -.42), (.56, -.26))]), mat('#7AC85A', .3))
    add(lathe([(.14, -.12), (.16, -.10), (.11, .06), (.17, .28), (.18, .30)], (.60, .10, 0)), glass('#D8401A', '#A02008')); tilt(36, 0); return dict(pad=1.05)
def su(): bottle('#BFE6FF', '#6AB8F0', '#2F8AE8', '#FFFFFF', mat('#2F6FE0', .3, coat=.6), r=.30, neck=.12, body=.42); return dict(pad=1.06)
def ayran():
    add(D(lathe([(.46, -.78), (.54, -.74), (.60, .10), (.62, .50), (.64, .52)]), lathe([(.42, -.6), (.52, .3), (.56, .6)])), COPPER()); add(torus(.60, .035, (0, 0, .50), axis='z'), COPPER()); add(U(*[ball((.16, .16, .12), (.34 * math.cos(a), .34 * math.sin(a), .50 + .03 * math.sin(a * 5))) for a in np.linspace(0, 5.7, 10)], ball((.36, .36, .20), (0, 0, .50)), k=.05), mat('#FFFFFF', .5, sss=.3)); add(U(*[cyl(.625, .018, (0, 0, z)) for z in (-.40, .22)]), mat('#8C3B16', .3, 1)); add(ball((.10, .03, .13), (.12, -.30, .66), ry=30), mat('#4EB03A', .4)); tilt(16, 0); return dict(pad=1.06)
def gazoz(): bottle('#F8F2D8', '#E8D8A0', '#F07A1E', '#FFF2C8', GOLD(), r=.27); return dict(pad=1.06)
def soda(): bottle('#4AB86A', '#14703A', '#FFFFFF', '#1E8A4A', SILVER(), r=.31, neck=.10, h=.86, body=.16); return dict(pad=1.06)
def fincan(liquid):
    add(lathe([(.55, -.56), (.90, -.44), (.92, -.40), (.55, -.50), (.01, -.50)]), W()); add(torus(.90, .025, (0, 0, -.41), axis='z'), GOLD()); add(D(lathe([(.24, -.48), (.30, -.44), (.46, -.10), (.50, .26)]), lathe([(.20, -.36), (.40, -.06), (.45, .34)])), W()); add(torus(.485, .022, (0, 0, .26), axis='z'), GOLD()); add(torus(.17, .045, (.56, 0, .02), axis='y'), W()); add(cyl(.44, .02, (0, 0, .17)), liquid)
def kahve(): fincan(mat('#5A2C12', .2, coat=1, noise=('#C08A4A', 5, .30))); add(torus(.475, .06, (0, 0, -.02), axis='z') if False else np.maximum(cyl(.482, .045, (0, 0, .08), e=.01), -cyl(.40, 2)), mat('#1E4FA0', .2, coat=1)); tilt(26, 0); return dict(pad=1.06)
def bira(): bottle('#7A3A10', '#3A1604', '#F4E2B0', '#C02A1E', GOLD()); return dict(pad=1.06)
def altili():
    for x in (-.52, 0, .52):
        for y in (.24, -.24): add(lathe([(.21, -.3), (.21, .10), (.08, .34), (.075, .66), (.095, .68), (.095, .74)], (x, y, 0)), glass('#7A3A10', '#4A1E06')); add(lathe([(.115, .70), (.115, .79), (.09, .82)], (x, y, 0)), GOLD())
    add(U(box((.80, .50, .42), .04, (0, 0, -.42)), slab([(-.80, -.1), (.80, -.1), (.30, .42), (-.30, .42)], .04, .03, at=(0, 0, .10))), mat('#C8301E', .35, coat=.5, bottom='#8A1810')); add(box((.62, .02, .20), .015, (0, -.505, -.42)), mat('#F6E6BC', .4)); add(ball((.15, .03, .15), (0, -.53, -.42)), GOLD()); tilt(16, -24); return dict(pad=1.05)
def sigara():
    add(box((.50, .24, .66), .05, (0, 0, -.20)), W()); add(U(box((.505, .245, .20), .05, (0, 0, .24))), mat('#C8241E', .3, coat=.8, bottom='#8E1410')); add(slab([(-.20, -.10), (.20, -.10), (.0, .20)], .02, .015, at=(0, -.25, -.34)), mat('#C8241E', .3, coat=.6)); xs = (-.26, -.02, .24)
    for x, h in zip(xs, (.98, 1.14, .92)): add(cap((x, -.02, .3), (x, -.02, h - .22), .092), mat('#FFFDF8', .6)); add(cyl(.095, .13, (x, -.02, h - .10), e=.03), mat('#E09A4A', .5, noise=('#B86E22', 12, .3)))
    tilt(10, -24, 10); return dict(pad=1.05)
def enerji():
    add(lathe([(.26, -.95), (.34, -.86), (.34, .74), (.27, .88), (.29, .92), (.25, .90)]), mat('#1E2A8A', .22, .5, coat=1, bottom='#0A0F3A')); add(U(lathe([(.30, .80), (.27, .89), (.29, .93), (.25, .94), (.23, .90)]), lathe([(.25, -.97), (.33, -.88), (.33, -.84)])), SILVER()); add(slab([(.06, .52), (-.20, -.04), (-.03, -.04), (-.10, -.52), (.20, .10), (.03, .10), (.16, .52)], .06, .03, at=(0, -.33, -.05)), mat('#FFE02A', .2, coat=1, emit=.35, emit_color='#FFC81E')); tilt(14, 0, 8); return dict(pad=1.06)
def baklava():
    plate(1.05, -.3, mat('#2F7FA8', .15, coat=1, bottom='#14466A'))
    for x, y in ((-.36, .24), (.30, .30), (-.02, -.30)):
        d = [(-.38, 0), (0, .26), (.38, 0), (0, -.26)]
        for k, c in enumerate(('#C8782A', '#E09A3E', '#C8782A', '#F0B04E')):
            q = np.maximum(poly2(X - x, Y - y, d) - .03, np.abs(Z + .24 - k * .085) - .040); add(q, mat(c, .25, coat=.9))
        add(U(*[ball((.045, .045, .035), (x + rnd.uniform(-.14, .14), y + rnd.uniform(-.09, .09), .065)) for _ in range(9)]), mat('#6CB038', .5))
    tilt(38, 0); return dict(pad=1.05)
def kurabiye():
    f = np.maximum(np.abs(np.sqrt(X * X + (Y * 1.5) ** 2 + (Z - .02) ** 2) - .66) - .055, -(Z + .30 - .55 * np.abs(X))); g = U(ball((.62, .30, .46), (-.24, 0, .06), ry=-34), ball((.62, .30, .46), (.24, 0, .06), ry=34), k=.05); g = D(g, U(cap((0, 0, -.9), (0, 0, -.16), .30, .02)), k=.06); add(g, mat('#E8A84A', .35, coat=.6, bottom='#B86E1E')); add(slab([(-.10, -.10), (1.02, .16), (.99, .36), (-.14, .10)], .012, .008, at=(.02, -.30, -.50)), mat('#FFFFFF', .6)); add(U(*[box((.10, .006, .016), .004, (.24 + i * .24, -.316, -.405 + i * .056), ry=-13) for i in range(3)]), mat('#D8301E', .5)); return dict(pad=1.08)
def ilac():
    add(slab([(-.78, -.52), (.78, -.52), (.78, .52), (-.78, .52)], .03, .03, at=(0, .16, 0)), SILVER(.3))
    for i in range(3):
        for j in range(2): x, z = -.48 + i * .48, -.24 + j * .48; add(ball((.18, .13, .18), (x, .08, z)), mat('#FFFFFF', .1, coat=1, bottom='#C8D4E8'))
    a = (-.02, -.34, -.62); add(np.maximum(cap((-.34, -.34, -.62), (.38, -.34, -.40), .155), X - .02), mat('#E8322A', .12, coat=1)); add(np.maximum(cap((-.34, -.34, -.62), (.38, -.34, -.40), .155), -X + .02), W()); tilt(6, -16, -8); return dict(pad=1.06)
def cay():
    add(lathe([(.50, -.86), (.80, -.76), (.82, -.72), (.50, -.80), (.01, -.80)]), W()); add(torus(.80, .022, (0, 0, -.73), axis='z'), mat('#D8301E', .3, coat=1)); p = [(.30, -.76), (.37, -.70), (.40, -.44), (.27, -.02), (.33, .30), (.44, .62)]; add(lathe([(r, z) for r, z in smooth(p + [(0, .62), (0, -.76)], 5)[:26] if z < .38] + [(.35, .38)]), mat('#E0401C', .04, coat=1, sss=.25, bottom='#A01C08', emit=.22, emit_color='#D8300C')); add(D(lathe([(.345, .36), (.40, .50), (.445, .62)]), lathe([(.30, .30), (.375, .50), (.425, .66)])), mat('#F4FBFF', .05, trans=.75, ior=1.1, coat=1)); add(torus(.44, .018, (0, 0, .61), axis='z'), GOLD()); add(cap((.55, -.35, -.66), (-.30, -.62, -.66), .035), SILVER()); tilt(20, 0); return dict(pad=1.06)
def rtile():
    r = .46; a = np.abs(X) - 1.0 + r; c = np.abs(Z) - 1.0 + r; d = np.sqrt(np.maximum(a, 0) ** 2 + np.maximum(c, 0) ** 2) + np.minimum(np.maximum(a, c), 0) - r; e = .06; h = np.abs(Y - .32) - .12 + e; d = d + e
    return np.minimum(np.maximum(d, h), 0) + np.sqrt(np.maximum(d, 0) ** 2 + np.maximum(h, 0) ** 2) - e
def kapida():
    add(rtile(), mat('#FF5A3A', .2, coat=.8, bottom='#C81E3A')); dark = mat('#2A2230', .3, coat=.8)
    for x in (-.42, .46): add(torus(.155, .065, (x, -.05, -.42), axis='y'), dark); add(cyl(.10, .06, (x, -.05, -.42), axis='y'), SILVER())
    add(U(tube([(.46, -.05, -.30), (.34, -.05, .10), (.24, -.05, .30)], .06), tube([(.30, -.05, -.10), (.12, -.05, -.34), (-.16, -.05, -.34)], .075), slab([(-.64, -.36), (-.18, -.36), (-.10, -.06), (-.52, -.02)], .12, .06), cap((.10, -.05, .33), (.30, -.05, .30), .04), k=.03), W()); add(cap((-.48, -.07, .02), (-.14, -.07, .0), .06), dark); add(box((.24, .16, .20), .05, (-.44, -.08, .28)), mat('#FFC83A', .2, coat=1, bottom='#F08A1E')); add(box((.25, .165, .025), .01, (-.44, -.08, .30)), W()); add(ball((.07, .06, .07), (.40, -.14, .06)), mat('#FFF2A0', .1, emit=.6)); return dict(scale=2.04)
run({('i_' if f is kapida else 'y_') + f.__name__: f for f in (simit, tost, corba, lahmacun, doner, pide, adana, kahvalti, su, ayran, gazoz, soda, kahve, bira, altili, sigara, iskembe, enerji, baklava, kurabiye, ilac, cay, kapida)}, '')
