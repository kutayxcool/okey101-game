# Yirmi Süper Meyve: kesik meyveler, alevli yedi.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ortak import *
setup()
G = odunc('g9'); LEAF, STEM, leaf = G['LEAF'], G['STEM'], G['leaf']
def yedi():
    for x_, z_, s, r in ((-.60, .40, .56, 12), (.62, .44, .56, -12), (-.30, .74, .56, 5), (.32, .78, .56, -5), (0, .86, .62, 0), (-.52, -.20, .48, 14), (.50, -.24, .48, -14)): alev((x_, .40, z_), s, ry=r)
    text('7', mat('#FFFFFF', .10, coat=1, bottom='#FFC21A'), 'ariblk.ttf', fit=(1.25, 1.62), depth=.22, bevel=.06, at=(.03, -.06, -.06), rim=mat('#E0101E', .15, coat=1, bottom='#8A0412'), rim_width=.12, soft=True); tilt(6, 14)
def karpuz():
    pts = [(math.cos(a) * .98, .34 + math.sin(a) * .98) for a in np.linspace(math.pi, 2 * math.pi, 40)]; k = lambda s, d: slab([(x_ * s, .34 + (z_ - .34) * s) for x_, z_ in pts], d, .05)
    add(k(1, .24), candy('#1F9A32', '#0A5A1C')); add(k(.90, .262), mat('#E8FFC8', .3, coat=.8)); add(k(.82, .285), jelly('#FF3A4A', '#D80E2A'))
    add(U(*[ball((.045, .03, .075), (x_, -.29, z_), ry=r) for x_, z_, r in ((-.48, .16, 20), (-.18, .18, 8), (.16, .18, -8), (.48, .16, -20), (-.32, -.10, 20), (0, -.12, 0), (.32, -.10, -20), (-.12, -.34, 8), (.16, -.34, -10))]), INK()); tilt(8, 16, -10)
def uzum():
    pts = [(-.46, .4), (0, .46), (.46, .4), (-.24, .02), (.24, .02), (-.66, .06), (.66, .06), (-.42, -.34), (0, -.36), (.42, -.34), (-.2, -.7), (.2, -.7), (0, -1.0)]
    add(U(*[ball((.27, .27, .30), (x_, -.13 * ((i * 7) % 3 - 1), z_)) for i, (x_, z_) in enumerate(pts)], k=.012), jelly('#7A3AF0', '#3A0A9A')); add(tube(curve([(-.20, 0, 1.0), (0, 0, .86), (.05, 0, .55)], 8), .06, .045), STEM()); add(leaf((.04, -.12, .66), 70, 1.7), LEAF()); add(leaf((0, -.10, .70), -64, 1.5), LEAF())
def armut():
    f = U(ball((.60, .56, .56), (0, 0, -.38)), ball((.34, .33, .42), (.04, 0, .34)), k=.34); n = np.sin(X * 40) * np.sin(Y * 40) * np.sin(Z * 40) * .004; add(f + n, mat('#D8F03A', .22, coat=.9, sss=.2, bottom='#7AB80E')); add(ball((.17, .06, .30), (-.28, -.40, -.18), ry=14), mat('#F4FFB0', .2, coat=1)); add(tube(curve([(.05, 0, .70), (.08, 0, .88), (.20, 0, 1.04)], 8), .05, .065), STEM()); add(leaf((.10, -.04, .80), 66, 1.6), LEAF()); tilt(8, 10, 6)
def yarim(dis, disb, ic, icb, n=9, r=.60):
    """Meyvenin kesik yüzü: kabuk, beyaz zar, dilimler."""
    def g(at):
        a0, b0, c0 = at; add(cyl(r, .13, at, axis='y', e=.05), candy(dis, disb)); add(cyl(r * .92, .10, (a0, b0 - .045, c0), axis='y', e=.02), mat('#FFF8DC', .4, coat=.6)); w = []
        for i in range(n):
            a = 2 * math.pi * i / n; h = math.pi / n * .84; w.append(slab(smooth([(math.cos(a) * r * .14, math.sin(a) * r * .14), (math.cos(a - h) * r * .78, math.sin(a - h) * r * .78), (math.cos(a) * r * .86, math.sin(a) * r * .86), (math.cos(a + h) * r * .78, math.sin(a + h) * r * .78)], 4), .06, .03, at=(a0, b0 - .12, c0), puff=.12))
        add(U(*w), mat(ic, .10, coat=1, sss=.2, bottom=icb, emit=.22, emit_color=ic))
    return g
def portakal():
    f = ball(.62, (.28, .22, .26)); add(f + np.sin(X * 34) * np.sin(Y * 34) * np.sin(Z * 34) * .010, mat('#FF9A1A', .28, coat=.8, sss=.2, bottom='#F05A00')); add(leaf((.30, .10, .84), 62, 1.6), LEAF()); add(leaf((.26, .16, .84), -50, 1.2), LEAF()); yarim('#FF9A1A', '#F06A00', '#FFA82A', '#FF7A0A')((-.26, -.42, -.28)); tilt(6, 10)
def limon():
    f = U(ball((.66, .50, .50), (.22, .22, .30), ry=-20), ball((.15, .12, .12), (.86, .22, .53)), k=.16); add(f + np.sin(X * 30) * np.sin(Y * 30) * np.sin(Z * 30) * .007, mat('#FFE62B', .24, coat=.9, sss=.2, bottom='#F5B400')); add(leaf((-.28, .10, .62), -34, 1.5), LEAF()); yarim('#FFE62B', '#F0B800', '#FFF27A', '#FFD61A', 8, .58)((-.24, -.40, -.26)); tilt(6, 10)
def erik():
    f = U(ball((.52, .50, .62), (-.02 + .22, .18, .22)), ball((.52, .50, .62), (.30, .18, .22)), k=.2); f = D(f, cap((.24, -.55, .84), (.24, -.58, -.4), .09), k=.14); add(f, candy('#5A3AE8', '#2A0E9A')); add(cap((.24, .1, .74), (.16, .1, 1.04), .04, .055), STEM()); add(leaf((.24, .02, .82), 60, 1.4), LEAF())
    add(ball((.50, .16, .56), (-.36, -.38, -.30)), candy('#5A3AE8', '#2A0E9A')); add(ball((.44, .08, .50), (-.36, -.50, -.30)), mat('#FFC85A', .25, coat=.9, sss=.2, bottom='#FF9A2A')); add(ball((.17, .11, .25), (-.36, -.56, -.32)), mat('#8A4A1E', .5, coat=.5, noise=('#5A2A0E', 9))); tilt(6, 10)
def wild():
    for x_, z_, s, r in ((-.78, .22, .52, 18), (.78, .22, .52, -18), (-.50, .60, .60, 9), (.50, .60, .60, -9), (0, .74, .72, 0)): alev((x_, .40, z_), s, ry=r)
    add(D(slab(ngon(8, .80, 22.5), .16, .07, at=(0, .10, -.04)), slab(ngon(8, .64, 22.5), .8, .03, at=(0, 0, -.04))), GOLD()); add(slab(ngon(8, .66, 22.5), .10, .04, at=(0, .08, -.04), puff=.10), candy('#E8142A', '#8A0418')); yazi('WILD', (0, -.24, -.06), (1.86, .62), a='#FFF6B0', b='#FFB01A', rim='#5A0410'); tilt(5, 10)
def yildiz():
    add(slab(star(5, 1.04, .52), .15, .08, puff=.42), GOLD(.10)); add(slab(star(5, .74, .37), .10, .05, at=(0, -.22, 0), puff=.32), mat('#FF4A2A', .10, coat=1, bottom='#C0081E')); add(slab(star(5, .34, .17), .08, .04, at=(0, -.42, 0), puff=.30), mat('#FFF2A0', .1, coat=1, emit=.7, emit_color='#FFD84A')); tilt(6, 14)
run(dict(s0=yedi, s1=karpuz, s2=uzum, s3=armut, s4=portakal, s5=limon, s6=erik, s7=G['kiraz'], s8=wild, s9=yildiz), 'g47_')
