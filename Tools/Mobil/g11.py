import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
setup()
LEAF = lambda: candy('#5FD62F', '#1F8A16')
def yuz(at=(0, 0, 0), s=1, wink=False):
    """Şenlikteki meyvelerin gülen yüzü."""
    x0, y0, z0 = at; e = None
    add(mirror(ball((.11 * s, .06, .135 * s), (.21 * s, y0, z0 + .10 * s))), mat('#FFFFFF', .08, coat=1)); add(mirror(ball((.065 * s, .05, .085 * s), (.20 * s, y0 - .045, z0 + .09 * s))), mat('#1A1012', .05, coat=1)); add(mirror(ball((.024 * s, .03, .028 * s), (.18 * s, y0 - .09, z0 + .125 * s))), mat('#FFFFFF', .1, emit=2))
    a = np.linspace(math.pi * 1.12, math.pi * 1.88, 9); add(tube([(math.cos(t) * .19 * s, y0 - .02 - .02 * math.sin(math.pi * i / 8), z0 - .06 * s + math.sin(t) * .15 * s) for i, t in enumerate(a)], .032 * s), mat('#5A1018', .3, coat=.6)); add(mirror(ball((.085 * s, .03, .05 * s), (.38 * s, y0 + .05, z0 - .06 * s))), mat('#FF8FA8', .5))
def leaf(at, ry, s=1): return slab(smooth([(0, -.02), (.13, .12), (.14, .26), (0, .44), (-.12, .24), (-.12, .1)]), .04, .035, at=at, ry=ry, rx=-12, puff=.12, s=s)
def cilek():
    prof = [(.05, -.98), (.22, -.90), (.40, -.66), (.58, -.30), (.70, .08), (.72, .36), (.62, .60), (.38, .72), (.05, .74)]
    f = lathe(smooth([(0, -1.0)] + prof[1:-1] + [(0, .74)], 4)[:-4]); add(f, candy('#FF2F45', '#C80A24')); s = None; r = 0
    for z_ in (.52, .28, .04, -.20, -.44, -.66):
        R = float(np.interp(z_, [p[1] for p in prof], [p[0] for p in prof])) + .005
        for i in range(9 if z_ > -.3 else 6):
            a = 2 * math.pi * (i + .5 * (r % 2)) / (9 if z_ > -.3 else 6); q = ball((.03, .03, .05), (math.cos(a) * R, math.sin(a) * R, z_)); s = q if s is None else U(s, q)
        r += 1
    add(s, mat('#FFE27A', .3, coat=.5)); add(U(*[leaf((0, 0, .74), a, 1.25) for a in (-96, -58, 0, 58, 96)], cap((0, 0, .74), (.04, 0, 1.12), .05)), LEAF()); yuz((0, -.68, .22), 1.05); tilt(6, 10)
def portakal(): add(ball(.80) + np.sin(X * 34) * np.sin(Y * 34) * np.sin(Z * 34) * .010, mat('#FF9A1A', .28, coat=.8, sss=.2, bottom='#F05A00')); add(leaf((.02, -.04, .80), 66, 1.6), LEAF()); add(cap((0, 0, .78), (-.02, 0, .95), .05), mat('#3F8A1E', .5)); yuz((0, -.76, -.04), 1.15); tilt(8, 8)
def erik(): add(ball((.76, .72, .80), (0, 0, -.06)), candy('#8E3CF2', '#4A10A8')); add(cap((0, 0, .6), (-.08, 0, .98), .04, .06), mat('#6B3A17', .5)); add(leaf((0, -.04, .72), 58, 1.3), LEAF()); yuz((0, -.70, -.08), 1.1); tilt(8, 8)
def elma(): 
    f = U(ball((.60, .62, .74), (-.26, 0, -.12)), ball((.60, .62, .74), (.26, 0, -.12)), k=.22); f = D(f, ball(.2, (0, 0, .74)), k=.2); add(f, candy('#6FDB3A', '#2A9A16')); add(cap((0, 0, .5), (.12, -.02, .96), .045, .065), mat('#6B3A17', .5)); add(leaf((.12, -.04, .72), 62, 1.3), LEAF()); yuz((0, -.62, -.10), 1.1); tilt(8, 8)
def uzum():
    pts = [(-.46, .4), (0, .46), (.46, .4), (-.24, .02), (.24, .02), (-.64, .06), (.64, .06), (-.42, -.34), (0, -.36), (.42, -.34), (-.2, -.7), (.2, -.7), (0, -1.0)]; f = None
    for i, (x, z) in enumerate(pts): b = ball(.285, (x, -.12 * ((i * 7) % 3 - 1), z)); f = b if f is None else U(f, b, k=.015)
    add(U(f, ball((.42, .30, .32), (0, -.16, .06)), k=.06), candy('#D84BFF', '#7A12B8')); add(cap((0, 0, .55), (.05, 0, 1.05), .05, .06), mat('#6B3A17', .5)); add(leaf((.04, -.1, .68), 64, 1.5), LEAF()); add(leaf((0, -.08, .72), -58, 1.2), LEAF()); yuz((0, -.45, .06), .9)
def limon(): f = U(ball((.84, .62, .64)), ball((.20, .15, .15), (.86, 0, 0)), ball((.16, .13, .13), (-.88, 0, 0)), k=.18); add(f, mat('#FFE62B', .2, coat=.9, sss=.2, bottom='#F5B400')); add(leaf((-.70, -.10, .16), 20, 1.3), LEAF()); yuz((0, -.60, -.02), 1.05); tilt(6, 8, -10)
def mersin():
    add(D(ball(.78), lathe([(.02, .62), (.26, .66), (.34, .95)]), k=.05), candy('#3F6BFF', '#1428B0')); x, y, z = P(); a = np.arctan2(y, x); r = np.sqrt(x * x + y * y); add(np.maximum(np.abs(r - .30 - (z - .72) * .5) - .035, np.maximum(.62 - z, z - .74 - .16 * np.abs(np.cos(a * 2.5)))) * .7, candy('#2A46C8', '#101E80')); yuz((0, -.74, -.06), 1.15); tilt(10, 8)
def ananas():
    b = ball((.60, .56, .72), (0, 0, -.28)); x, y, z = P((0, 0, -.28)); a = np.arctan2(y, x); g = np.minimum(np.abs(np.sin(a * 5 + z * 7)), np.abs(np.sin(a * 5 - z * 7))); add(b - .03 * np.clip(g * 2, 0, 1), GOLD(.12)); f = None
    for i, (an, L, w) in enumerate([(0, 1.0, .9), (-26, .92, .9), (26, .92, .9), (-54, .8, .8), (54, .8, .8), (-80, .6, .7), (80, .6, .7)]): q = slab(smooth([(0, -.02), (.14 * w, .18), (.06, .62 * L), (0, .78 * L), (-.06, .62 * L), (-.14 * w, .18)], 5), .04, .03, at=(0, .03 * i - .06, .34), ry=an, puff=.1); f = q if f is None else U(f, q)
    add(f, candy('#4FE04A', '#128A2E')); tilt(6, 12)
run(dict(s0=cilek, s1=portakal, s2=erik, s3=elma, s4=uzum, s5=limon, s6=mersin, s7=ananas), 'g11_')
