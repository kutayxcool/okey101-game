"""Çarşının, yokuşun ve kordonun yiyecekleri. Kullanımı yemek.py gibidir."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
setup(224, 72)
import random
rnd = random.Random(11)
W = lambda: mat('#FFFFFF', .22, coat=.8, bottom='#DDE2EC')
def glass(c, b=None): return mat(c, .04, coat=1, trans=.55, ior=1.45, bottom=b)
def plate(r=1.0, z=-.35, c=None): add(lathe([(r * .55, z - .07), (r * .62, z - .07), (r, z + .05), (r, z + .08), (r * .62, z - .01), (.01, z - .01)]), c or W())
def tumbler(liquid, top=.42, r=.46, h=.74):
    """Düz bardak: sıvı dış yüzdedir, cam yalnız üstünde görünür; dipte ve ağızda beyaz halka."""
    add(lathe([(.01, -h), (r * .90, -h), (r * .93, -h + .05), (r * 1.0, top), (.01, top)]), liquid)
    add(D(lathe([(r * 1.0, top - .02), (r * 1.08, h)]), lathe([(r * .93, top - .1), (r * 1.01, h + .1)])), mat('#F4FBFF', .05, trans=.75, ior=1.1, coat=1))
    add(torus(r * 1.055, .020, (0, 0, h), axis='z'), W()); add(lathe([(.01, -h - .07), (r * .86, -h - .07), (r * .90, -h), (.01, -h)]), W())
def jar(lid, r=.70, top=.30):
    """Kavanoz: cam gövde çizilmez, dibi, omzu ve iki parıltı çizgisi camı anlatır; içi olduğu gibi görünür."""
    add(lathe([(.01, -.84), (r * .90, -.84), (r, -.76), (r, -.70), (r * .94, -.70), (.01, -.74)]), mat('#CFE4F2', .08, coat=1)); add(torus(r * .92, .045, (0, 0, top + .10), axis='z'), mat('#DCECF6', .08, coat=1))
    for x, w in ((-.52, .045), (-.40, .018)): add(cap((x * r / .7, -.60, -.52), (x * r / .7, -.60, .14), w), mat('#FFFFFF', .1, coat=1))
    add(lathe([(r * .92, top + .14), (r * .98, top + .16), (r * .98, top + .34), (r * .90, top + .40), (.01, top + .40)]), lid)
def leaf(x, y, z, a, s=1.0, c='#3FA04A'):
    add(ball((.26 * s, .035, .13 * s), (x, y, z), ry=a), mat(c, .4, coat=.5, bottom='#1E6A2A'))

def nane():
    tumbler(mat('#D9E88A', .05, coat=1, sss=.3, bottom='#9AB83A', emit=.12, emit_color='#C8E060'))
    add(cyl(.30, .045, (.10, -.10, .40), e=.03), mat('#FFE04A', .25, coat=1)); add(cyl(.24, .05, (.10, -.10, .41), e=.03), mat('#FFF2A0', .3, coat=.6))
    for x, a, z in ((-.20, 40, .62), (-.02, -35, .72), (-.34, 5, .50)): leaf(x, -.12, z, a)
    tilt(16, 0); return dict(pad=1.06)
def zencefil():
    add(lathe([(.01, -.72), (.58, -.72), (.66, -.62), (.68, .22), (.56, .38), (.01, .38)]), mat('#C8701A', .1, coat=1, sss=.3, bottom='#7A3808'))
    add(lathe([(.60, .38), (.62, .40), (.62, .62), (.56, .66), (.01, .66)]), GOLD())
    add(lathe([(.69, -.44), (.705, -.42), (.705, .02), (.69, .04)]), mat('#FFF4DC', .5)); add(ball((.20, .03, .13), (0, -.71, -.20), ry=20), mat('#E0A04E', .5))
    g = U(ball((.34, .20, .20), (.72, -.42, -.60), ry=14), ball((.18, .15, .16), (1.0, -.44, -.44)), ball((.15, .14, .14), (.58, -.46, -.40)), ball((.14, .13, .12), (.88, -.44, -.76)), k=.08)
    add(g, mat('#E8C07A', .6, bottom='#B8823A', noise=('#A8702A', 9, .2))); tilt(10, 0); return dict(pad=1.06)
def kuruyemis():
    add(lathe([(.02, -1.0), (.08, -.98), (.56, .22), (.58, .24), (.02, .20)]), mat('#E8D6B0', .7, bottom='#B89A6A'))
    add(tube(curve([(-.50, -.24, .16), (-.10, -.52, .06), (.34, -.42, .12)]), .035), mat('#C8301A', .5))
    for i in range(34):
        a, r = rnd.uniform(0, 6.28), .46 * math.sqrt(rnd.random()); z = .34 + .30 * (1 - r / .5) + rnd.uniform(-.04, .04); p = (r * math.cos(a), r * math.sin(a), z); k = i % 3
        add(ball((.115, .105, .115) if k == 0 else (.13, .10, .10) if k == 1 else (.09, .075, .08), p, ry=rnd.uniform(0, 180)), mat(('#F0CE86', '#A85E2A', '#4A1E3A')[k], .4, coat=.4))
    tilt(12, 0); return dict(pad=1.06)
def cubes(color, dark, nut=None):
    plate(1.05, -.42, mat('#F6E6EC', .2, coat=1, bottom='#D8B8C8'))
    for x, y, z, a in ((-.42, .10, -.16, 12), (.34, .20, -.16, -16), (-.02, -.36, -.16, 30), (-.06, .06, .34, -8)):
        c = box((.27, .27, .24), .07, (x, y, z), rz=a); add(c, mat(color, .22, sss=.4, coat=.3, bottom=dark))
        add(U(*[ball(.030, (x + rnd.uniform(-.24, .24), y + rnd.uniform(-.24, .24), z + .245)) for _ in range(16)]), mat('#FFFFFF', .8))
        if nut: add(U(*[ball((.06, .05, .05), (x + rnd.uniform(-.2, .2), y - .272, z + rnd.uniform(-.16, .16))) for _ in range(5)]), mat(nut, .4))
    tilt(26, 0); return dict(pad=1.05)
def gullokum(): return cubes('#F07A9E', '#B83A66')
def fistiklokum(): return cubes('#E8C46A', '#B07A1E', '#5CA83A')
def akide():
    colors = [jelly(c) for c in ('#E0301E', '#F58A1E', '#D81E52', '#F2C02A', '#46B052')]
    parts = [[] for _ in colors]
    for k, z in enumerate(np.linspace(-.60, .16, 6)):
        for i in range(11):
            a = i * 2 * math.pi / 11 + k * .3; r = .50 if i % 2 else .53; parts[(i + k * 2) % 5].append(box((.12, .12, .10), .045, (r * math.cos(a), r * math.sin(a), z), rz=rnd.uniform(0, 90), ry=rnd.uniform(-25, 25)))
    add(cyl(.46, .44, (0, 0, -.22)), mat('#C8341E', .4))
    for m, p in zip(colors, parts): add(U(*p), m)
    jar(mat('#C8301A', .3, coat=.8)); add(ball(.10, (0, 0, .78)), GOLD()); tilt(8, 0); return dict(pad=1.05)
def demirhindi():
    tumbler(mat('#7A1E12', .05, coat=1, sss=.2, bottom='#3E0A06', emit=.10, emit_color='#A02A18'))
    for p in ((-.14, -.10, .42), (.16, .04, .44), (-.02, .16, .40)): add(box((.13, .13, .13), .04, p, rz=rnd.uniform(0, 60), ry=20), mat('#EAF6FF', .05, trans=.6, coat=1))
    add(tube([(.20, .0, .2), (.42, .0, 1.02)], .045), mat('#F2C84A', .3, coat=.6)); tilt(14, 0); return dict(pad=1.05)
def pogaca():
    for x, y, z in ((-.40, .24, -.12), (.42, .20, -.12), (0, -.24, .02)):
        add(ball((.52, .48, .36), (x, y, z)), mat('#D8923A', .32, coat=.6, bottom='#A85E1E', noise=('#F0B85A', 3, .3)))
        add(U(*[ball((.035, .035, .022), (x + rnd.uniform(-.24, .24), y + rnd.uniform(-.24, .10), z + .335)) for _ in range(9)]), mat('#2A2230', .5))
    plate(1.08, -.40); tilt(24, 0); return dict(pad=1.05)
def aycoregi():
    f = None
    for i in range(23):
        a = math.radians(-20 + i * 220 / 22); t = i / 22; r = .30 * math.sin(math.pi * (.12 + .76 * t)) + .06 + .025 * (i % 3 == 0); q = ball((r, r * .9, r), (.62 * math.cos(a), 0, .62 * math.sin(a) - .20)); f = q if f is None else U(f, q, k=.04)
    add(f, mat('#8E4A1E', .3, coat=.8, bottom='#5A2A0E', noise=('#C87A32', 4, .35)))
    add(U(*[ball((.030, .022, .030), (.62 * math.cos(a) + rnd.uniform(-.14, .14), -.30, .62 * math.sin(a) - .20 + rnd.uniform(-.12, .12))) for a in np.linspace(.1, 3.0, 22)]), mat('#FFFFFF', .7)); return dict(pad=1.08)
def ekmek():
    add(ball((1.0, .56, .52), (0, 0, 0)), mat('#C8802E', .5, bottom='#8E4E16', noise=('#F0C88A', 4, .35)))
    for x in (-.52, -.18, .18, .52): add(ball((.055, .30, .20), (x, -.20, .34), ry=24, rx=-22), mat('#F6DCA8', .7))
    tilt(20, -16); return dict(pad=1.08)
def tursusuyu():
    tumbler(mat('#C81E4A', .05, coat=1, sss=.2, bottom='#7A0A2A', emit=.12, emit_color='#E0305A'))
    add(cap((-.16, -.06, .30), (-.28, -.10, .92), .12, .10), mat('#4E9A2E', .3, coat=.8, bottom='#2E6A1A')); add(cap((.12, .02, .3), (.30, .0, .96), .09, .02), mat('#E8321E', .15, coat=1)); add(cap((.29, 0, .95), (.33, 0, 1.06), .028), mat('#3FA030', .4)); tilt(12, 0); return dict(pad=1.05)
def tursu():
    add(cyl(.50, .46, (0, 0, -.22)), mat('#D8E8A0', .2, coat=.8, bottom='#A8C060'))
    for i in range(34):
        a = i * 2.3998; z = -.60 + .024 * i; x, y = .52 * math.cos(a), .52 * math.sin(a); k = i % 4
        if k == 0: add(cap((x, y, z - .12), (x * .98, y * .98, z + .12), .10), mat('#5CA02E', .3, coat=.8))
        elif k == 1: add(ball((.14, .14, .12), (x, y, z)), mat('#E8321E', .15, coat=1))
        elif k == 2: add(ball((.15, .10, .15), (x, y, z)), mat('#F08A1E', .3, coat=.6))
        else: add(ball((.14, .12, .14), (x, y, z)), mat('#F8F4DC', .4, coat=.4))
    jar(mat('#2F8A4A', .3, coat=.8)); tilt(8, 0); return dict(pad=1.05)
def midye():
    plate(1.08, -.36, mat('#2F7FA8', .15, coat=1, bottom='#14466A'))
    for i, (x, y) in enumerate(((-.52, .20), (0, .40), (.52, .20), (-.34, -.28), (.34, -.28))):
        a = 90 + i * 17; add(ball((.33, .22, .11), (x, y, -.18), rz=a), mat('#1E2634', .12, coat=1, bottom='#0A0E16')); add(ball((.26, .16, .09), (x, y, -.09), rz=a), mat('#F0A24A', .45, noise=('#FFE2A0', 9, .3)))
    add(D(ball(.26, (.02, .02, .08)), box((.4, .4, .3), .01, (.02, -.32, .30), rx=30)), mat('#FFD83A', .3, coat=.8)); tilt(34, 0); return dict(pad=1.05)
def balikekmek():
    for z, s in ((-.20, 1), (.26, 1)): add(ball((1.02, .44, .24), (0, .06, z)), mat('#E0A45A', .5, bottom='#A8682A', noise=('#F6D29A', 4, .3)))
    add(ball((.92, .20, .12), (0, -.34, .04)), mat('#C8D0D8', .3, coat=.8, bottom='#8E98A4', noise=('#6A5A3A', 5, .3)))
    for x in (-.6, -.2, .24, .62): leaf(x, -.38, .16, 20 * (1 if x > 0 else -1), .9, '#6CC03A')
    add(U(*[torus(.13, .028, (x, -.40, -.02), axis='y') for x in (-.42, .06, .46)]), mat('#E8D8F0', .3, coat=.6)); tilt(8, -12); return dict(pad=1.07)
def dondurma():
    add(lathe([(.02, -1.04), (.05, -1.02), (.40, .02), (.44, .04), (.44, .12), (.02, .12)]), mat('#E0A04E', .5, bottom='#B06A22', noise=('#8E4E16', 14, .25)))
    for z, r, c, b in ((.26, .42, '#FFF6E0', '#E8D2A8'), (.66, .36, '#F07A9E', '#C04A72'), (1.0, .28, '#7AC06A', '#3E8A3A')): add(U(ball((r, r, r * .84), (0, 0, z)), torus(r * .82, r * .16, (0, 0, z - r * .5), axis='z'), k=.06), mat(c, .5, sss=.3, bottom=b))
    return dict(pad=1.05)
run({'y_' + f.__name__: f for f in (nane, zencefil, kuruyemis, gullokum, fistiklokum, akide, demirhindi, pogaca, aycoregi, ekmek, tursusuyu, tursu, midye, balikekmek, dondurma)}, '')
