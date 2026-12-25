import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
setup()
def zar():
    def die(at, s, rz, rx, ry, c, b):
        x, y, z = P(at, ry=ry, rx=rx, rz=rz, s=s); q = lambda a, e: np.abs(a) - .62 + e; r = .16; a_, b_, c_ = q(x, r), q(y, r), q(z, r); f = (np.sqrt(np.maximum(a_, 0) ** 2 + np.maximum(b_, 0) ** 2 + np.maximum(c_, 0) ** 2) + np.minimum(np.maximum(a_, np.maximum(b_, c_)), 0) - r) * s
        dots = None; g = .30
        for face, pts in {0: [(0, 0)], 1: [(-g, -g), (g, g), (0, 0), (-g, g), (g, -g)], 2: [(-g, -g), (g, g), (0, 0)]}.items():
            for u, v in pts:
                w = {0: (u, -.70, v), 1: (.70, u, v), 2: (u, v, .70)}[face] if False else {0: (u, -.68, v), 1: (.68, u, v), 2: (u, v, .68)}[face]; d = (np.sqrt((x - w[0]) ** 2 + (y - w[1]) ** 2 + (z - w[2]) ** 2) - .135) * s; dots = d if dots is None else np.minimum(dots, d)
        add(D(f, dots, k=.01), mat(c, .12, coat=1, bottom=b)); add(I(dots, f + .015), mat('#FFFFFF', .2, coat=.5))
    die((-.42, 0, -.16), .78, 30, 24, 8, '#FF3A4A', '#B00A20'); die((.56, -.2, .28), .62, -38, 20, -16, '#3A8AF0', '#0F3AA0'); return {}
def cark():
    r = np.sqrt(X * X + Z * Z); th = np.mod(np.arctan2(X, Z), 2 * math.pi); n = 12; seg = np.floor(th / (2 * math.pi) * n).astype(int); cs = ['#F2364A', '#FFC21E', '#2F8AF0', '#8E3AF0', '#2FC46A', '#FF7A1E']
    for k in range(6): add(np.maximum(np.maximum(np.abs(Y) - .06, r - .94), np.where(seg % 6 == k, -.05, .05)), mat(cs[k], .2, coat=1))
    add(torus(.97, .07), GOLD(.12)); add(U(*[ball(.045, (math.cos(a) * .97, -.08, math.sin(a) * .97)) for a in np.linspace(0, 2 * math.pi, 24, endpoint=False)]), mat('#FFF6D0', .2, emit=2.4)); add(ball((.22, .16, .22), (0, -.05, 0)), GOLD(.1)); add(slab(star(5, .13, .06), .04, .02, at=(0, -.21, 0), puff=.1), mat('#FFFFFF', .2, coat=1)); add(slab([(-.12, 1.22), (.12, 1.22), (0, .84)], .07, .03, at=(0, -.14, 0)), candy('#FF2A3A')); return {}
run(dict(zar=zar, cark=cark), 'q_')
