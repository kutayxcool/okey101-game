import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
setup()
STEM = lambda: mat('#7A4A1E', .5, coat=.3)
LEAF = lambda: candy('#5FD62F', '#1F8A16')
def leaf(at, ry, s=1): return slab(smooth([(0, -.02), (.13, .12), (.14, .26), (0, .44), (-.12, .24), (-.12, .1)]), .04, .035, at=at, ry=ry, rx=-12, puff=.12, s=s)
def yedi():
    pts = [(-.74, .92), (.74, .92), (.74, .52), (.26, -.12), (.10, -.94), (-.46, -.94), (-.30, -.10), (.12, .42), (-.34, .42), (-.40, .26), (-.74, .26)]
    f = slab(smooth(pts, 1), .22, .14, puff=.22); add(f, candy('#FF2A2A', '#B00012')); g = D(slab([(x * 1.13, z * 1.11) for x, z in pts], .18, .06, at=(0, .06, 0)), slab(pts, .8, .02)); add(g, GOLD(.12)); tilt(6, 14)
def can():
    add(D(lathe([(.86, -.62), (.90, -.54), (.66, -.34), (.56, .1), (.46, .52), (.22, .74), (.05, .78)]), lathe([(.74, -.70), (.70, -.6), (.5, -.2), (.3, .3)])), GOLD(.12)); add(U(torus(.845, .06, (0, 0, -.57), axis='z'), torus(.60, .03, (0, 0, -.18), axis='z')), GOLD(.1)); add(ball(.18, (0, 0, -.70)), mat('#E8A01A', .15, 1)); add(torus(.14, .055, (0, 0, .90), axis='y'), GOLD()); b = U(mirror(slab(smooth([(0, 0), (.36, .22), (.46, 0), (.36, -.22)]), .08, .07, at=(.02, -.42, .52), puff=.14)), ball(.12, (0, -.50, .52))); add(b, candy('#FF2A3A', '#B80A1A')); tilt(12, 8, 8)
def karpuz():
    b = ball((.84, .80, .74), (0, 0, 0)); x, y, z = P(rz=0); a = np.arctan2(z, y + .001 * 0); st = np.sin(np.arctan2(z, -y) * 7 + np.sin(x * 9) * .5) * .06 - .012; add(I(b, -st, k=.01), candy('#2FBE3A', '#0E7A24')); add(I(b, st, k=.01), candy('#0F6A24', '#064A16')); add(tube([(.80, 0, .06), (.96, 0, .16), (1.0, -.02, .32)], .05, .035), STEM()); tilt(10, -28, -18)
def uzum():
    pts = [(-.46, .4), (0, .46), (.46, .4), (-.24, .02), (.24, .02), (-.64, .06), (.64, .06), (-.42, -.34), (0, -.36), (.42, -.34), (-.2, -.7), (.2, -.7), (0, -1.0)]; f = None
    for i, (x, z) in enumerate(pts): b = ball(.285, (x, -.12 * ((i * 7) % 3 - 1), z)); f = b if f is None else U(f, b, k=.015)
    add(f, candy('#8E3CF2', '#4A10A8')); add(cap((0, 0, .55), (.05, 0, 1.05), .05, .06), STEM()); add(leaf((.04, -.1, .68), 64, 1.5), LEAF()); add(leaf((0, -.08, .72), -58, 1.2), LEAF())
def erik():
    f = U(ball((.66, .64, .8), (-.14, 0, -.08)), ball((.66, .64, .8), (.14, 0, -.08)), k=.2); f = D(f, cap((0, -.9, .8), (0, -.95, -.8), .11), k=.16); add(f, candy('#C22BE0', '#7A0AA0')); add(cap((0, 0, .6), (-.08, 0, .98), .04, .06), STEM()); add(leaf((0, -.04, .72), 58, 1.3), LEAF()); tilt(8, 12)
def portakal():
    b = ball(.80); n = np.sin(X * 34) * np.sin(Y * 34) * np.sin(Z * 34) * .010; add(b + n, mat('#FF9A1A', .28, coat=.8, sss=.2, bottom='#F05A00')); add(U(ball((.11, .11, .05), (0, 0, .80)), cap((0, 0, .8), (.03, 0, .94), .04)), mat('#3F8A1E', .5)); add(leaf((.02, -.04, .82), 66, 1.6), LEAF()); add(leaf((0, .04, .82), -60, 1.2), LEAF()); tilt(12, 0)
def limon():
    f = U(ball((.82, .60, .60)), ball((.20, .15, .15), (.84, 0, 0)), ball((.16, .13, .13), (-.86, 0, 0)), k=.18); n = np.sin(X * 30) * np.sin(Y * 30) * np.sin(Z * 30) * .008; add(f + n, mat('#FFE62B', .24, coat=.9, sss=.2, bottom='#F5B400')); add(leaf((-.74, -.10, .10), 28, 1.4), LEAF()); tilt(8, 14, -24)
def kiraz():
    for x_, z_ in ((-.44, -.44), (.46, -.56)): add(D(ball((.44, .42, .42), (x_, 0, z_)), ball(.12, (x_, 0, z_ + .46)), k=.12), candy('#FF1E33', '#A80014'))
    add(U(tube([(-.44, 0, -.08), (-.30, 0, .40), (.16, 0, .96)], .045), tube([(.46, 0, -.20), (.42, 0, .36), (.16, 0, .96)], .045), ball(.08, (.16, 0, .97))), mat('#4F9A1E', .4, coat=.5)); add(leaf((.16, -.03, .92), 74, 1.7), LEAF()); tilt(8, 6)
def yildiz():
    add(slab(star(5, 1.04, .50), .22, .1, puff=.42), GOLD(.08)); o = D(slab(star(5, 1.20, .60), .16, .06, at=(0, .08, 0)), slab(star(5, 1.02, .49), .9, .02)); add(o, candy('#FF3A2A', '#C00A10')); tilt(6, 14)
run(dict(s0=yedi, s1=can, s2=karpuz, s3=uzum, s4=erik, s5=portakal, s6=limon, s7=kiraz, s8=yildiz), 'g9_')
