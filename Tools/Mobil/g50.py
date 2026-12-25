# Yıldız Prensesi: mücevherli takılar, beş kristal, prenses, kanatlı dilek küresi.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ortak import *
setup()
PEMBE = lambda: candy('#FF7AC8', '#D82A8A'); INCI = lambda: mat('#FFF6FF', .12, coat=1, sss=.2, bottom='#E8C8F8')
def kolye():
    add(D(slab(heart(1.0), .16, .08, puff=.30, at=(0, .10, -.16)), slab(heart(.78), .9, .02, at=(0, 0, -.16))), GOLD(.14)); add(slab(heart(.82), .14, .08, puff=.40, at=(0, .02, -.16)), jelly('#FF3A7A', '#C80A4A')); add(ball((.10, .03, .06), (-.30, -.42, .20), ry=30), WHITE()); add(mirror(U(*[ball(.075, (math.sin(a) * .92, .12, .20 + math.cos(a) * .84)) for a in np.linspace(.10, 1.25, 7)])), INCI()); add(slab(star(5, .20, .09), .05, .03, at=(0, -.10, .60), puff=.14), GOLD(.1)); tilt(4, 12)
def tac():
    f = D(cyl(.80, .24, (0, 0, -.46), e=.05), cyl(.68, .5, (0, 0, -.46))); g = GOLD(.12); add(f, g); add(U(torus(.80, .06, (0, 0, -.68), axis='z'), torus(.80, .05, (0, 0, -.24), axis='z')), INCI())
    for i, (x_, h) in enumerate(((0, 1.0), (-.50, .72), (.50, .72), (-.80, .46), (.80, .46))): y_ = -math.sqrt(max(0, .80 ** 2 - x_ * x_)) * .95; add(slab([(-.20, 0), (.20, 0), (0, h * .92)], .06, .04, at=(x_, y_, -.28), puff=.08), g); add(slab(star(5, .17, .08), .05, .03, at=(x_, y_ - .02, -.28 + h * .98), puff=.14), mat('#FFF2A0', .1, coat=1, emit=.8, emit_color='#FFD84A'))
    for x_, c in ((0, ('#FF4A9A', '#C00A5A')), (-.44, ('#5AC8FF', '#0A6AD8')), (.44, ('#B87AFF', '#6A1AD0'))): add(ball((.12, .07, .13), (x_, -math.sqrt(.80 ** 2 - x_ * x_) - .02, -.46)), gem(*c))
    tilt(10, 8)
def hilal():
    f = D(cyl(.92, .20, (0, 0, 0), axis='y', e=.10), cyl(.76, .6, (.36, 0, .16), axis='y', e=.02), k=.08); add(f, mat('#FFE88A', .14, coat=1, bottom='#FFB02A', emit=.3, emit_color='#FFC84A')); add(slab(star(5, .40, .19), .09, .05, at=(.34, -.10, .14), puff=.32), mat('#FFFFFF', .1, coat=1, emit=.6, emit_color='#B8E8FF', bottom='#8AD0FF')); add(U(*[ball(r, (x_, -.24, z_)) for x_, z_, r in ((-.62, .34, .07), (-.74, .02, .09), (-.62, -.34, .07), (-.36, -.64, .06))]), PEMBE()); add(U(*[cap((x_, 0, z_), (x_, 0, z_ - l), .028) for x_, z_, l in ((-.30, -.76, .26), (.10, -.82, .22))]), GOLD()); add(U(*[slab(star(5, .13, .06), .04, .02, at=(x_, 0, z_), puff=.1) for x_, z_ in ((-.30, -1.10), (.10, -1.12))]), GOLD()); tilt(4, 14)
def asa():
    add(tube([(.62, 0, -1.0), (-.18, 0, .22)], .062, .055), PEMBE()); add(U(ball(.11, (.64, 0, -1.02)), torus(.09, .04, (.36, 0, -.60), axis='z', ry=-34), torus(.09, .04, (.02, 0, -.08), axis='z', ry=-34)), GOLD()); s = (-.34, .46); add(slab(star(5, .66, .31, 98), .12, .07, at=(s[0], -.02, s[1]), puff=.36), GOLD(.1)); add(slab(star(5, .40, .19, 98), .08, .05, at=(s[0], -.22, s[1]), puff=.30), jelly('#FF6AB8', '#D81A7A'))
    w = lambda k: slab(smooth([(0, 0), (.30, .26), (.66, .30), (.50, .10), (.58, -.04), (.36, -.06), (.36, -.20), (.12, -.14)], 5), .05, .04, at=(s[0] + k * .40, .06, s[1] - .34), puff=.14); add(w(1), INCI()); add(U(*[slab(star(4, r, r * .3), .03, .015, at=(x_, -.1, z_), puff=.05) for x_, z_, r in ((.40, .80, .20), (.72, .44, .14), (-.86, -.30, .16))]), mat('#FFFFFF', .2, emit=1.4, emit_color='#FFE8A0')); tilt(4, 10)
R = [(1, .16), (.98, -.02), (.72, -.28), (.42, -.36)]
def kristal(outline, dark, mid, light):
    def f(): stone(outline, R, dark, mid, light, (0, 0, 0), .94); add(slab(star(4, .20, .05), .02, .01, at=(-.30, -.42, .34)), mat('#FFFFFF', .2, emit=2.5)); tilt(5, 12)
    return f
def prenses():
    hair = mat('#FF9AD8', .35, coat=.8, bottom='#C83AA8'); d = mat('#FFFFFF', .4, coat=.6, bottom='#D8B8FF')
    add(U(ball((.62, .40, .60), (0, .16, .20)), mirror(tube(curve([(.44, .06, .34), (.72, .04, -.10), (.60, .0, -.52), (.82, -.04, -.92)], 14), .21, .06)), k=.08), hair); add(U(ball((.56, .34, .28), (0, .06, -.92)), k=0), d); kadin('#FFDCC4', '#8A3AE8', '#F03A7A', '#B83A8A')
    b = U(ball((.55, .42, .30), (0, .02, .50)), mirror(cap((.06, -.36, .56), (.44, -.30, .16), .13, .05)), k=.06); add(D(b, ball((.46, .30, .26), (0, -.40, .18)), k=.04), hair)
    add(U(slab([(-.44, 0), (-.36, .30), (-.20, .10), (0, .44), (.20, .10), (.36, .30), (.44, 0)], .05, .035, at=(0, -.26, .68), puff=.10)), GOLD(.1)); add(slab(star(5, .13, .06), .05, .02, at=(0, -.36, .84), puff=.14), mat('#8AE8FF', .1, coat=1, emit=1, emit_color='#4AC8FF')); add(mirror(slab(star(5, .11, .05), .04, .02, at=(.50, -.20, -.12), puff=.12)), GOLD()); add(U(*[ball(.055, (math.sin(a) * .30, -.24 - .10 * math.cos(a), -.62 - .05 * math.cos(a))) for a in np.linspace(-1.2, 1.2, 9)]), INCI()); add(ball((.09, .06, .11), (0, -.36, -.76)), gem('#FF4A9A', '#C00A5A')); tilt(3, 8)
def kure():
    # Ortası boş kalır; oyun üstüne çarpanı yazar.
    w = None
    for i, (L, a) in enumerate(((.98, 34), (.94, 14), (.82, -6), (.66, -26))): q = math.radians(a); c = cap((.30, .16 + .03 * i, .06 - .09 * i), (math.cos(q) * L * 1.14, .16 + .03 * i, math.sin(q) * L), .19, .085); w = c if w is None else U(w, c, k=.05)
    add(mirror(w), INCI()); add(ball(.62), jelly('#B86AFF', '#5A1AD0')); add(torus(.63, .055, (0, .0, 0), axis='y'), GOLD()); add(ball((.20, .04, .10), (-.22, -.54, .30), ry=34), WHITE()); add(slab(star(5, .20, .09), .05, .03, at=(0, -.10, .72), puff=.14), GOLD(.1)); tilt(3, 0)
damla = smooth([(0, 1), (.42, .42), (.70, -.18), (.50, -.76), (0, -.96), (-.50, -.76), (-.70, -.18), (-.42, .42)], 3)
run(dict(s0=kolye, s1=tac, s2=hilal, s3=asa, s4=kristal(heart(1, 22), '#A8041E', '#FF2A4A', '#FFA0A8'), s5=kristal(ngon(6, 1, 90), '#5A0AB0', '#B04AFF', '#E8C0FF'), s6=kristal(star(5, 1.04, .62), '#B87A04', '#FFD22A', '#FFF6B0'), s7=kristal(damla, '#047A3A', '#1AD86A', '#B0FFC8'), s8=kristal([(0, 1), (.74, .30), (.74, -.30), (0, -1), (-.74, -.30), (-.74, .30)], '#0A3AB0', '#2A9AFF', '#B0E4FF'), s9=prenses, s10=kure), 'g50_')
