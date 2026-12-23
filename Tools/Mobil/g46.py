# Kurt Gecesi: ay ışığında kanyon hayvanları, her biri bakır halkalı bir rozetin önünde.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ortak import *
setup()
H = odunc('g27')
FUR = H['FUR']; tuft = H['tuft']
def rozet(f, a, b, tuy='#FFFFFF'):
    def g():
        add(cyl(.92, .05, (0, .62, 0), axis='y', e=.03), mat(a, .35, coat=.8, bottom=b)); add(torus(.92, .075, (0, .58, 0), axis='y'), COPPER())
        add(U(*[ball(.045, (math.cos(q) * .92, .50, math.sin(q) * .92)) for q in np.linspace(0, 2 * math.pi, 20, endpoint=False)]), candy('#2AD0D8', '#0A7A98')); f()
    return g
def kurt():
    c = mat('#8FA6C8', .5, coat=.3, bottom='#34466E'); w = mat('#F4F8FF', .5, coat=.3, bottom='#B8C8E4')
    f = U(ball((.50, .40, .44), (0, 0, .16)), ball((.24, .34, .20), (0, -.34, -.04)), k=.12); f = U(f, mirror(slab([(.12, .42), (.44, 1.04), (.52, .30)], .09, .05, puff=.12)), k=.05)
    f = tuft(f, [((sx * .40, .0, .06 - .15 * i), (sx * (.90 - .11 * i), .04, -.10 - .24 * i)) for sx in (1, -1) for i in range(4)], .19, .02); add(f, c)
    add(mirror(slab([(.22, .48), (.41, .86), (.45, .38)], .05, .03, at=(0, -.09, 0))), mat('#E8A8B0', .5)); add(U(mirror(ball((.19, .12, .16), (.20, -.33, .06), ry=24)), ball((.17, .26, .13), (0, -.46, -.12)), ball((.14, .16, .12), (0, -.36, -.26)), tuft(ball((.2, .1, .2), (0, -.10, -.42)), [((x_, -.14, -.40), (x_ * 1.3, -.16, -.92 + abs(x_) * .6)) for x_ in (-.24, -.12, 0, .12, .24)], .13, .02), k=.05), w)
    add(ball((.105, .08, .075), (0, -.71, -.02)), INK()); add(mirror(ball((.10, .07, .075), (.205, -.375, .20), ry=-20)), mat('#FFC82A', .06, coat=1, emit=.7, emit_color='#FFB01A')); add(mirror(ball((.040, .045, .055), (.200, -.435, .20))), INK()); add(mirror(ball(.020, (.180, -.475, .235))), WHITE()); add(mirror(cap((.08, -.40, .27), (.34, -.28, .38), .04, .02)), mat('#22304E', .5))
    yazi('WILD', (0, -.62, -.62), (1.72, .50), a='#FFF2A0', b='#FFA41A', rim='#16244E'); tilt(3, 6)
def kanyon():
    inside = np.sqrt(X * X + Z * Z) - .88; add(cyl(.88, .05, (0, .05, 0), axis='y', e=.02), mat('#FF9A4A', .4, coat=.6, bottom='#7A1E6A', emit=.35, emit_color='#FF5A3A')); add(torus(.93, .10, axis='y'), GOLD())
    add(np.maximum(cyl(.30, .02, (.10, -.04, .30), axis='y', e=.01), inside), mat('#FFF4C0', .3, emit=2, emit_color='#FFD86A'))
    kaya = lambda pts, y_, a, b: add(np.maximum(slab(pts, .06, .025, at=(0, y_, 0)), inside), mat(a, .7, bottom=b))
    kaya([(-1, -.1), (-.92, .42), (-.52, .44), (-.46, .10), (-.30, .06), (-.26, -.3), (.34, -.3), (.40, .20), (.52, .24), (.56, .50), (.92, .50), (1, -.1), (1, -1), (-1, -1)], -.06, '#E8602E', '#8A1E2A'); kaya([(-1, -.34), (-.60, -.18), (-.30, -.42), (.10, -.36), (.44, -.14), (1, -.30), (1, -1), (-1, -1)], -.14, '#8A2A3A', '#3A0E2E')
    kurt_ = [(.30, -.16), (.36, .06), (.44, .16), (.40, .30), (.50, .24), (.54, .20), (.62, .10), (.74, -.02), (.80, -.20), (.78, -.40), (.32, -.40)]; add(slab([(p - .10, q) for p, q in kurt_], .04, .02, at=(0, -.24, 0)), INK())
    yazi('BONUS', (0, -.36, -.58), (1.72, .46), a='#FFE66A', b='#FF7A1A', rim='#5A1030'); tilt(5, 10)
def ay():
    r = np.random.RandomState(4); f = ball(.94); pit = None
    for _ in range(11):
        a, q = r.uniform(0, 6.28), r.uniform(.42, .82); x_, z_ = math.cos(a) * q, math.sin(a) * q; s = r.uniform(.07, .17); b = ball(s, (x_, -math.sqrt(max(.02, .94 ** 2 - x_ * x_ - z_ * z_)) - s * .35, z_)); pit = b if pit is None else U(pit, b)
    add(D(f, pit, k=.04), mat('#FFF3C8', .5, coat=.35, bottom='#D8A84A', emit=.55, emit_color='#FFD98A')); add(torus(1.02, .035, (0, .1, 0), axis='y'), mat('#7FD0FF', .2, emit=1.3, emit_color='#5AB8FF')); tilt(0, 0)
T = (('#FFB45A', '#B8401A'), ('#5AB8FF', '#1A4AA8'), ('#D88AFF', '#6A2AA8'), ('#6AE0A0', '#1A7A5A'), ('#FF8A9A', '#A81A4A'))
run(dict(s0=rozet(H['bizon'], '#5A3AA0', '#1E1450'), s1=rozet(H['kartal'], '#2A8AD8', '#123A80'), s2=rozet(H['vasak'], '#1FA08A', '#0A4A58'), s3=rozet(H['at_'], '#E8903A', '#8A2A3A'), **harfler(4, font='ROCKEB.TTF', rim='#2A3A6A', rim2='#101838', tones=T), s9=kurt, s10=kanyon, s11=ay), 'g46_')
