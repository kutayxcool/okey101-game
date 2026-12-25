import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
setup()
SUGAR = lambda: mat('#FFFFFF', .35, coat=.3)
def leafy(at, ry, s=1, c='#4FD02A'):
    return slab(smooth([(0, -.02), (.12, .12), (.13, .26), (0, .42), (-.1, .24), (-.1, .1)]), .04, .035, at=at, ry=ry, rx=-12, puff=.12, s=s)
def kalp():
    add(slab(heart(1.02), .30, .26, puff=.34), candy('#FF2B4E', '#C8062F')); tilt(6, 14)
def kup():
    add(box((.72, .72, .72), .24), candy('#B63BFF', '#6A0FD0')); tilt(24, 38)
def yildiz():
    add(slab(smooth(star(5, 1.08, .62), 5), .28, .24, puff=.3), candy('#59E22B', '#1E9A12')); tilt(6, 14)
def damla():
    pts = smooth([(0, 1.05), (.22, .62), (.62, .1), (.74, -.35), (.5, -.82), (0, -1), (-.5, -.82), (-.74, -.35), (-.62, .1), (-.22, .62)])
    add(slab(pts, .3, .26, puff=.36), candy('#27B8FF', '#0A5FD8')); tilt(6, 14)
def elma():
    f = U(ball((.60, .62, .74), (-.26, 0, -.12)), ball((.60, .62, .74), (.26, 0, -.12)), k=.22); f = D(f, ball(.2, (0, 0, .74)), k=.2); f = D(f, ball(.16, (0, 0, -.98)), k=.14)
    add(f, candy('#FF3A2E', '#B50D1E')); add(cap((0, 0, .5), (.12, -.02, .96), .045, .065), mat('#6B3A17', .5)); add(leafy((.12, -.04, .72), 62, 1.25), candy('#5FD62F', '#2C8E16')); tilt(8, 0)
def erik():
    f = U(ball((.66, .64, .8), (-.14, 0, -.08)), ball((.66, .64, .8), (.14, 0, -.08)), k=.2); f = D(f, cap((0, -.9, .8), (0, -.95, -.8), .11), k=.16)
    add(f, candy('#8E3CF2', '#4A10A8')); add(cap((0, 0, .6), (-.08, 0, .98), .04, .06), mat('#6B3A17', .5)); add(leafy((0, -.04, .72), 58, 1.2), candy('#5FD62F', '#2C8E16')); tilt(8, 12)
def karpuz():
    a = np.linspace(0, math.pi, 30); wedge = lambda R, z0: [(R * math.cos(t), z0 - R * math.sin(t) * .98) for t in a]
    red = slab(wedge(.84, .42), .3, .1); white = slab(wedge(.94, .42), .28, .1); green = slab(wedge(1.08, .42), .29, .1)
    cut = lambda f, g: D(f, g)
    add(red, candy('#FF3B55', '#E01A3C')); add(D(white, slab([(x, z + .02) for x, z in wedge(.83, .43)], .5, .1)), mat('#E9FFD0', .3, coat=.6)); add(D(green, slab(wedge(.93, .44), .6, .1)), candy('#2FBE3A', '#0E7A24'))
    seeds = None
    for x, z in [(-.5, .2), (-.18, .12), (.18, .14), (.5, .2), (-.32, -.12), (.02, -.2), (.36, -.12), (-.1, -.42), (.16, -.4)]:
        s = ball((.045, .05, .075), (x, -.3, z)); seeds = s if seeds is None else U(seeds, s)
    add(seeds, mat('#2A1010', .2, coat=1)); tilt(8, 16, -6)
def uzum():
    pts = [(-.46, .4), (0, .46), (.46, .4), (-.24, .02), (.24, .02), (-.64, .06), (.64, .06), (-.42, -.34), (0, -.36), (.42, -.34), (-.2, -.7), (.2, -.7), (0, -1.0)]
    f = None
    for i, (x, z) in enumerate(pts):
        b = ball(.285, (x, -.12 * ((i * 7) % 3 - 1), z)); f = b if f is None else U(f, b, k=.015)
    add(f, candy('#C23BFF', '#5D12B8')); add(cap((0, 0, .55), (.05, 0, 1.05), .05, .06), mat('#6B3A17', .5)); add(leafy((.04, -.1, .68), 64, 1.5), candy('#6BE033', '#2C8E16')); add(leafy((0, -.08, .72), -58, 1.2), candy('#6BE033', '#2C8E16')); tilt(4, 0)
def muz():
    t = np.linspace(-1.05, 1.0, 15); pts = [(1.0 * math.sin(a) * .98, 0, .62 - 1.12 * math.cos(a) * 1.0 + .18) for a in t]
    f = None
    for i in range(14):
        w = .08 + .2 * math.sin(math.pi * (i + .5) / 14) ** .7; w2 = .08 + .2 * math.sin(math.pi * min(.98, (i + 1.5) / 14)) ** .7
        c = cap(pts[i], pts[i + 1], w, w2); f = c if f is None else U(f, c, k=.05)
    add(f, candy('#FFDD2B', '#F2A20A')); add(U(ball(.095, pts[0]), cap(pts[-1], (pts[-1][0] + .06, 0, pts[-1][2] + .17), .075, .085)), mat('#7A5418', .5)); tilt(0, 10, -14)
def lolipop():
    n = 8
    disc = cyl(.80, .20, (0, 0, .28), axis='y', e=.17); x, y, z = P((0, 0, .28)); r = np.sqrt(x * x + z * z); a = np.arctan2(z, x)
    s = np.sin(a * 3 + r * 7.5) * r / 3.2
    add(I(disc, -s + .0, k=.012), candy('#FF4FA3')); add(I(disc, s, k=.012), mat('#FFFFFF', .14, coat=1, sss=.2)); add(cap((0, .02, -.5), (0, .02, -1.22), .075), SUGAR())
    bow = U(slab(smooth([(0, 0), (.34, .2), (.42, 0), (.34, -.2)]), .07, .06, at=(.04, -.16, -.54), puff=.1), slab(smooth([(0, 0), (-.34, .2), (-.42, 0), (-.34, -.2)]), .07, .06, at=(-.04, -.16, -.54), puff=.1), ball(.12, (0, -.2, -.54)))
    add(bow, candy('#FFD23B', '#FF9A0A')); tilt(4, 12)
def bomba():
    cols = ['#FF3B4E', '#FF9A1E', '#FFE02B', '#46D93A', '#2BB8FF', '#A24BFF']; b = ball(.80, (0, 0, -.12)); x, y, z = P((0, 0, -.12), ry=24); v = z
    for i, c in enumerate(cols):
        lo = .80 - 1.6 * i / 6; hi = lo - 1.6 / 6; add(I(b, np.maximum(v - lo, hi - v), k=.02), candy(c))
    add(cyl(.2, .1, (.0, 0, .74), e=.04), GOLD()); add(tube([(0, 0, .8), (.06, 0, .94), (.2, 0, 1.02), (.34, 0, .98)], .04), mat('#F4E2C0', .6)); add(slab(star(6, .22, .09), .06, .03, at=(.42, -.02, .96), puff=.1), mat('#FFE98A', .3, emit=3)); tilt(6, 10)
run(dict(s0=kalp, s1=kup, s2=yildiz, s3=damla, s4=elma, s5=erik, s6=karpuz, s7=uzum, s8=muz, s9=lolipop, s10=bomba), 'g0_')
