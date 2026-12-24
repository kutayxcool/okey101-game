# Dev Meyveler: yüzü gülen iri meyveler; yedi, yıldız (joker), çan (saçılım).
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ortak import *
setup()
YES = lambda: mat('#4AD03A', .3, coat=.8, bottom='#167A1E')
def yuz(y=-.60, z=0, s=1, x=0):
    """Meyvenin gülen yüzü: iki göz, ağız, yanaklar."""
    for q in (-1, 1): add(ball((.13 * s, .07 * s, .16 * s), (x + q * .22 * s, y, z + .12 * s)), WHITE()); add(ball((.075 * s, .05 * s, .10 * s), (x + q * .20 * s, y - .052 * s, z + .10 * s)), INK()); add(ball((.03 * s, .02 * s, .035 * s), (x + q * .20 * s - .03 * s, y - .095 * s, z + .145 * s)), WHITE()); add(ball((.085 * s, .03 * s, .05 * s), (x + q * .38 * s, y + .06 * s, z - .10 * s)), mat('#FF6A8A', .5, sss=.3))
    add(I(ball((.17 * s, .06 * s, .15 * s), (x, y + .01 * s, z - .08 * s)), Z - (z - .08 * s)), mat('#8A0E22', .3, coat=.6)); add(ball((.09 * s, .04 * s, .05 * s), (x, y - .025 * s, z - .185 * s)), mat('#FF7A9A', .3))
def yaprak(at, ry, s=1): add(slab([(p * s, q * s) for p, q in smooth([(0, 0), (.18, .20), (.14, .48), (0, .66), (-.14, .48), (-.18, .20)], 6)], .05, .035, at=at, ry=ry, puff=.2), YES())
def sap(z, x=.12): add(tube(curve([(0, 0, z), (.02, 0, z + .16), (x, -.02, z + .30)], 8), .055, .042), mat('#7A4A1E', .5))
def yedi(): text('7', mat('#FF2A3A', .08, coat=1, bottom='#A80416'), 'SHOWG.TTF', fit=(1.5, 1.8), depth=.22, bevel=.07, rim=mat('#FFD83A', .12, .6, coat=1, bottom='#E07A0A'), rim_width=.10, grow=-.01, soft=True); add(U(*[slab(star(4, r, r * .22), .02, .01, at=p) for r, p in ((.26, (-.50, -.6, .60)), (.15, (.52, -.6, .30)))]), mat('#FFFFFF', .2, emit=2)); tilt(6, 14)
def karpuz():
    f = slab([(-1.0, .34), (1.0, .34)] + [(math.cos(a) * 1.0, .34 + math.sin(a) * 1.10) for a in np.linspace(0, -math.pi, 26)[1:-1]], .30, .05); k = lambda r, d: slab([(-r, .36), (r, .36)] + [(math.cos(a) * r, .36 + math.sin(a) * (r + .10)) for a in np.linspace(0, -math.pi, 26)[1:-1]], d, .05)
    add(f, mat('#2FB83A', .15, coat=1, bottom='#0E6A1E')); add(k(.90, .32), mat('#E8FFC0', .3, coat=.8)); add(k(.82, .36), mat('#FF3A4E', .12, coat=1, sss=.3, bottom='#E01430')); add(U(*[ball((.035, .03, .06), (x, -.36, z), ry=x * 40) for x, z in ((-.60, .18), (.60, .18), (-.56, -.18), (.56, -.18), (0, -.56), (-.30, -.46), (.30, -.46))]), INK()); yuz(-.36, -.02, 1.0); tilt(6, 10)
def uzum():
    m = mat('#9A3AF0', .08, coat=1, sss=.35, bottom='#5A0EB0'); add(U(*[ball(.235, (x, y, z)) for x, y, z in ((-.52, 0, .34), (-.17, .04, .40), (.18, .04, .40), (.52, 0, .34), (-.36, -.10, .06), (.36, -.10, .06), (-.40, .06, -.20), (.40, .06, -.20), (-.20, -.02, -.46), (.20, -.02, -.46), (0, 0, -.74), (0, .20, 0))]), m); add(ball((.37, .34, .36), (0, -.10, .02)), m); yuz(-.435, .02, .80); sap(.56, .16); yaprak((-.02, -.04, .62), -62, 1.0); yaprak((.10, -.04, .60), 60, .85); tilt(6, 8)
def cilek():
    add(lathe(smooth([(.02, -.92), (.34, -.52), (.62, .02), (.58, .36), (.30, .52), (.04, .50)], 5)[:26]), mat('#FF2A3E', .1, coat=1, sss=.3, bottom='#D00A24')); add(U(*[ball((.028, .022, .042), (math.sin(a) * r, -math.cos(a) * r - .005, z)) for z, r, n, o in ((.34, .58, 9, 0), (.02, .615, 9, .3), (-.44, .39, 6, 0), (-.66, .23, 5, .3)) for a in (np.arange(n) * 2 * math.pi / n + o) if abs(a % (2 * math.pi) - math.pi) < 2.5 or z < -.3]), mat('#FFE07A', .3))
    for v in (-78, -40, 0, 40, 78): yaprak((0, -.10, .46), v, .66)
    sap(.48); yuz(-.60, .06, .95); tilt(6, 6)
def yuvarlak(a, b, seed=2):
    r = np.random.RandomState(seed); f = ball((.82, .74, .80), (0, 0, -.08)); q = r.normal(size=(60, 3)); q /= np.linalg.norm(q, axis=1)[:, None]; add(D(f, U(*[ball(.028, (p[0] * .83, p[1] * .75, p[2] * .81 - .08)) for p in q]), k=.02), mat(a, .18, coat=1, sss=.3, bottom=b))
def portakal(): yuvarlak('#FF9A1E', '#F0620A'); sap(.66, .10); yaprak((.02, -.10, .70), 66, .95); yuz(-.74, -.02, 1.05); tilt(6, 6)
def limon(): add(U(ball((.80, .66, .62), (0, 0, -.06)), mirror(ball((.20, .18, .16), (.80, 0, -.06))), k=.16), mat('#FFE22E', .16, coat=1, sss=.3, bottom='#F0A80A')); yaprak((.30, -.10, .48), 48, .80); sap(.50, .06); yuz(-.66, -.04, .98); tilt(6, 6, -10)
def erik(): f = ball((.74, .68, .78), (0, 0, -.08)); add(D(f, tube(curve([(.10, -.52, .62), (.02, -.76, .30), (.40, -.70, -.05), (.50, -.62, -.4)], 14), .012), k=.10), mat('#6A4AF8', .10, coat=1, sss=.3, bottom='#3A12B8')); sap(.62, .10); yaprak((.04, -.08, .68), -58, .85); yuz(-.68, -.06, 1.0); tilt(6, 6)
def kiraz():
    m = mat('#F0142E', .06, coat=1, sss=.25, bottom='#9A0418'); add(U(ball((.46, .44, .46), (-.46, 0, -.38)), k=0), m); add(ball((.46, .44, .46), (.46, .02, -.46)), m); add(U(tube(curve([(-.44, 0, .04), (-.30, 0, .46), (.10, 0, .86)], 12), .04), tube(curve([(.46, 0, -.04), (.40, 0, .44), (.10, 0, .86)], 12), .04)), mat('#5A8A1E', .4)); yaprak((.10, -.02, .84), 82, 1.0); yaprak((.08, -.02, .84), -70, .8)
    yuz(-.42, -.38, .66, -.46); yuz(-.40, -.46, .66, .46); tilt(6, 4)
def yildiz(): add(slab(smooth(star(5, 1.0, .56), 5), .16, .10, puff=.42), mat('#FFD62A', .1, .35, coat=1, bottom='#FF9A0A')); yuz(-.52, .10, .92); yazi('WILD', (0, -.60, -.58), (1.62, .46), a='#FFFFFF', b='#8AE0FF', rim='#C8146A', font='SHOWG.TTF'); tilt(4, 8)
def can():
    g = GOLD(.08); add(lathe([(.84, -.62), (.80, -.52), (.60, -.30), (.52, .20), (.36, .56), (.14, .70), (.10, .74)]), g); add(U(torus(.80, .06, (0, 0, -.56), axis='z'), torus(.145, .05, (0, 0, .84), axis='y')), g); add(ball(.17, (0, 0, -.72)), mat('#C8780A', .2, .6)); add(U(mirror(slab(smooth([(.04, 0), (.40, .20), (.44, -.18)], 6), .08, .05, at=(0, -.30, .62), puff=.3)), ball((.10, .10, .10), (0, -.34, .62))), mat('#FF2A4A', .15, coat=1)); yuz(-.58, .02, .86); yazi('BONUS', (0, -.88, -.66), (1.80, .46), a='#FFFFFF', b='#FFD83A', rim='#C8146A', font='SHOWG.TTF'); tilt(6, 8)
run(dict(s0=yedi, s1=karpuz, s2=uzum, s3=cilek, s4=portakal, s5=limon, s6=erik, s7=kiraz, s8=yildiz, s9=can), 'g62_')
