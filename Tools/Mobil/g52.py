# Ölü ya da Diri: gümüş yıldız, fişeklik, kara şapka, mavi çizme, viski, demir harfler, ilanlı kuru kafa, çapraz tüfekler.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ortak import *
setup()
sapka = odunc('g51')['sapka']
DERI = lambda a='#A85A2A', b='#5A2810': mat(a, .45, coat=.6, noise=(b, 5))
def yildiz():
    add(torus(.90, .085, (0, .06, 0), axis='y'), SILVER(.14)); add(slab(star(6, .98, .54), .10, .05, puff=.22), SILVER(.12)); add(U(*[ball(.105, (math.cos(a) * .98, -.02, math.sin(a) * .98)) for a in np.linspace(math.pi / 2, math.pi * 2.5, 6, endpoint=False)]), SILVER(.08))
    add(cyl(.40, .06, (0, -.24, 0), axis='y', e=.03), mat('#8A1A1E', .2, coat=1, bottom='#3E060A')); add(torus(.40, .040, (0, -.28, 0), axis='y'), GOLD()); add(slab(star(5, .27, .125), .06, .03, at=(0, -.32, 0), puff=.20), GOLD(.1)); tilt(5, 14)
def fiseklik():
    u = np.sqrt(X * X + (Y * 1.5) ** 2); z = Z - .30; band = np.maximum(np.abs(u - .90) - .045, np.abs(z) - .17); add(band, DERI())
    add(np.maximum(np.abs(u - .955) - .012, np.abs(np.abs(z) - .125) - .014), mat('#F0D090', .6)); f = []; c = []
    for i in range(9):
        a = math.radians(-162 + i * 18 + (0 if i < 4 else 12)); x_, y_ = math.cos(a) * .97, math.sin(a) * .97 / 1.5; z_ = .30
        if abs(x_) < .24: continue
        f.append(cyl(.052, .16, (x_, y_, z_ - .02), e=.02)); c.append(ball((.052, .052, .10), (x_, y_, z_ + .14)))
    add(U(*f), GOLD(.14)); add(U(*c), COPPER(.18)); add(D(box((.21, .05, .20), .05, (0, -.64, .30)), box((.12, .2, .11), .03, (0, -.64, .30))), SILVER(.12)); add(box((.03, .05, .13), .015, (0, -.67, .30)), SILVER(.12))
    add(slab(smooth([(-.24, .30), (.24, .30), (.22, -.10), (.13, -.62), (0, -.72), (-.13, -.62), (-.22, -.10)], 4), .11, .07, at=(.62, -.44, -.28), ry=-10, puff=.10), DERI('#8E4420', '#4A1E0C')); add(slab(star(5, .12, .055), .03, .01, at=(.64, -.62, -.32), puff=.10), SILVER(.1))
    add(U(cap((.56, -.44, .06), (.60, -.44, .30), .10, .09), cap((.60, -.44, .30), (.44, -.44, .56), .10, .12), k=.05), mat('#E8D8C0', .3, coat=.8, noise=('#B89A78', 7))); add(U(box((.12, .08, .07), .03, (.60, -.44, .12)), torus(.085, .022, (.76, -.44, .08), axis='y')), SILVER(.14)); tilt(24, 8)
def sapka_():
    sapka(mat('#4A4456', .55, coat=.35, bottom='#16121E'), '#E8ECF4', -.24, 1.08, False); add(U(*[slab(star(4, .075, .035), .03, .01, at=(math.sin(a) * .50, -.46 * math.cos(a), -.14), rz=math.degrees(a)) for a in (-.9, -.45, 0, .45, .9)]), GOLD(.1))
    add(slab(smooth([(0, -.30), (.09, -.02), (.10, .34), (0, .62), (-.10, .34), (-.08, -.02)], 5), .03, .02, at=(.42, -.18, .16), ry=24, puff=.06), mat('#E83A2A', .4, coat=.6, bottom='#8A0E1A')); add(cap((.30, -.24, -.12), (.64, -.22, .62), .016, .006), mat('#FFF0E0', .4)); tilt(12, 14)
def cizme():
    m = mat('#2A5AB8', .35, coat=.8, bottom='#122A66'); sh = lathe([(.27, -.52), (.27, -.10), (.34, .50), (.40, .92)], at=(.18, 0, 0)); sh = np.maximum(sh, (Z - .86 + .10 * np.cos((X - .18) * 7)) * .8); foot = U(ball((.56, .25, .24), (-.18, 0, -.60)), ball((.30, .26, .28), (.18, 0, -.54)), k=.10); foot = np.maximum(foot, -.76 - Z); add(D(U(sh, foot, k=.10), lathe([(.20, .3), (.33, 1.0)], at=(.18, 0, 0))), m)
    add(U(box((.54, .25, .035), .03, (-.16, 0, -.78)), box((.16, .20, .11), .03, (.30, 0, -.88))), mat('#4A2410', .4, coat=.6)); w = mat('#FFE8B0', .5, coat=.4); y0 = -.31
    for d in (0, .16): add(tube(curve([(-.04, y0 - .02 - d * .12, .22 + d), (.10, y0 - .05 - d * .12, .40 + d), (.18, y0 - .06 - d * .12, .26 + d), (.26, y0 - .05 - d * .12, .40 + d), (.40, y0 - .02 - d * .12, .22 + d)], 18), .018), w)
    add(slab(star(5, .13, .06), .03, .01, at=(.18, -.30, -.04), puff=.12), GOLD(.1)); add(np.maximum(np.abs(np.sqrt((X - .18) ** 2 + Y * Y) - .30) - .03, np.abs(Z + .42) - .045), mat('#8A3A1A', .4, coat=.6)); add(cap((.44, 0, -.46), (.74, 0, -.44), .04, .035), SILVER(.12)); add(slab(star(8, .20, .09), .035, .015, at=(.84, 0, -.44)), SILVER(.1)); tilt(6, 16)
def viski():
    ic = lathe([(.50, -.56), (.60, .74)]); dis = lathe([(.56, -.82), (.60, -.78), (.70, .72), (.68, .74), (.62, .74)]); facet = .018 * np.cos(np.arctan2(Y, X) * 14) * np.clip((-Z - .05) / .3, 0, 1); add(D(dis + facet, ic), mat('#F4FBFF', .02, coat=1, trans=.97, ior=1.12)); add(np.maximum(ic + .03, Z - .22), mat('#FFA01E', .04, coat=1, trans=.2, emit=.95, emit_color='#FF8A0A', bottom='#D85A06'))
    add(U(box((.22, .22, .20), .06, (-.20, -.20, .20), ry=18, rz=20), box((.20, .20, .19), .06, (.24, -.12, .28), ry=-24, rz=40), box((.17, .17, .16), .05, (-.02, .20, .30), ry=10)), mat('#F4FCFF', .05, coat=1, trans=.6, ior=1.2, emit=.18))
    add(cap((-.98, -.42, -.70), (.10, -.72, -.80), .085, .10), mat('#7A4420', .7, noise=('#4A2610', 8))); add(cap((-1.02, -.41, -.70), (-.96, -.43, -.70), .075), mat('#FF6A1E', .4, emit=2.2, emit_color='#FF4A0A')); add(np.maximum(cap((-.98, -.42, -.70), (.10, -.72, -.80), .092, .107), np.abs(X + .20) - .07), mat('#D8202E', .3, coat=.8)); tilt(12, 10)
def ilan():
    p = mat('#F2DCA8', .75, noise=('#C89E5E', 4)); add(slab([(-.80, 1.0), (-.30, .97), (.10, 1.02), (.82, .98), (.80, .30), (.84, -.40), (.79, -1.0), (.20, -.97), (-.30, -1.02), (-.82, -.98), (-.79, -.30), (-.83, .40)], .03, .015, at=(0, .34, 0)), p); add(D(box((.70, .035, .86), .01, (0, .32, 0)), box((.665, .3, .825), .01, (0, .32, 0))), mat('#6A3418', .6))
    for o in text('ARANIYOR', mat('#5A2410', .6), 'PLAYBILL.TTF', fit=(1.2, .24), depth=.02, bevel=.005, at=(0, .28, .72)): pass
    b = mat('#F8F2E4', .4, coat=.6, bottom='#C8B898'); f = U(ball((.42, .40, .40), (0, -.08, .10)), ball((.27, .30, .24), (0, -.18, -.28)), mirror(ball((.13, .12, .11), (.27, -.30, -.06))), k=.07); f = D(f, mirror(ball((.135, .16, .125), (.165, -.46, .08), ry=-10)), k=.03); f = D(f, slab([(0, .10), (.07, -.07), (-.07, -.07)], .3, .02, at=(0, -.50, -.10)), k=.02); add(f, b)
    add(mirror(ball((.05, .05, .05), (.165, -.36, .08))), mat('#FF5A1E', .2, emit=2.5, emit_color='#FF4A0A')); add(U(*[box((.045, .05, .075), .02, (x_, -.44 + abs(x_) * .35, -.34)) for x_ in (-.18, -.09, 0, .09, .18)]), WHITE()); add(U(*[box((.040, .05, .06), .02, (x_, -.42 + abs(x_) * .35, -.475)) for x_ in (-.13, -.045, .045, .13)]), WHITE())
    m = mat('#6A3A22', .5, coat=.5, bottom='#2E140A'); u = np.sqrt(X * X + ((Y + .08) * 1.25) ** 2); z2 = Z - .20 * np.clip(np.abs(X) - .28, 0, 1) ** 1.3 * 1.6; br = np.maximum(np.abs(z2 - .36) - .035, u - .84) * .8; cr = D(ball((.42, .38, .42), (0, -.06, .52)), ball((.12, .5, .13), (0, -.06, .96)), k=.10); add(U(br, np.maximum(cr, .36 - Z), k=.05), m); add(np.maximum(ball((.445, .405, .46), (0, -.06, .50)), np.abs(Z - .45) - .05), mat('#D8202E', .3, coat=.8))
    yazi('WILD', (0, -.56, -.74), (1.72, .50), a='#FFF0A0', b='#FF9A1A', rim='#6A0E12', font='ROCKEB.TTF'); tilt(4, 10)
def tufekler():
    def tufek(k):
        a = lambda t, o=0, y=0: (k * (t * .74 - o * .68), .10 * k + y, t * .74 + o * .68 * 1); st, wd = SILVER(.16), mat('#A85A2A', .35, coat=.8, noise=('#5E2A10', 6))
        add(U(cap(a(.10), a(1.28), .050), cap(a(.10, .10), a(1.10, .10), .038)), st); add(U(cap(a(-.30), a(.28), .085, .07), cap(a(-.86, -.14), a(-.34, -.02), .15, .085), k=.06), wd); add(U(cap(a(-.36, 0), a(-.10, .0), .10), torus(.10, .024, a(-.28, -.16), axis='y')), GOLD(.16)); add(cap(a(-1.0, -.18), a(-.96, -.17), .15), IRON())
    tufek(1); tufek(-1); add(cyl(.42, .08, (0, -.26, .06), axis='y', e=.04), mat('#C82A1E', .25, coat=1, bottom='#6A0A0E')); add(torus(.42, .055, (0, -.30, .06), axis='y'), GOLD()); add(slab(star(5, .32, .15), .07, .04, at=(0, -.36, .10), puff=.26), SILVER(.08)); yazi('BONUS', (0, -.52, -.52), (1.62, .46), a='#FFE66A', b='#FF8A1A', rim='#4A0E08', font='ROCKEB.TTF'); tilt(5, 10)
T = (('#FF5A3A', '#9A1410'), ('#5AA0E8', '#1A3E88'), ('#B87AE8', '#5A2090'), ('#6AC87A', '#1A6A34'), ('#F0A03A', '#A8500A'))
run(dict(s0=yildiz, s1=fiseklik, s2=sapka_, s3=cizme, s4=viski, **harfler(5, font='PLAYBILL.TTF', rim='#6A6470', rim2='#2A2630', metal=.35, tones=T), s10=ilan, s11=tufekler), 'g52_')
