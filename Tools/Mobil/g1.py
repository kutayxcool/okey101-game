import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
setup()
def kalp(): add(slab(heart(1.0), .34, .3, puff=.4), jelly('#FF3FA0', '#E3127A')); tilt(6, 14)
def yildiz(): add(slab(smooth(star(5, 1.06, .66), 6), .32, .28, puff=.36), jelly('#FFB01F', '#F06A00')); tilt(6, 14)
def fasulye():
    t = np.linspace(-1.15, 1.15, 13); f = None
    for i in range(12):
        a, b = t[i], t[i + 1]; r = .43 + .06 * abs(math.sin(a * 1.3))
        c = cap((.62 * math.sin(a) * 1.0, 0, -.05 + .78 * -math.cos(a) + .55), (.62 * math.sin(b), 0, -.05 - .78 * math.cos(b) + .55), r); f = c if f is None else U(f, c, k=.05)
    add(f, jelly('#A64BFF', '#6413D6')); tilt(6, 14, 28)
def ayi(c1, c2):
    f = ball((.52, .44, .56), (0, 0, -.30))
    f = U(f, ball((.46, .42, .42), (0, -.04, .48)), k=.12)
    f = U(f, mirror(ball(.17, (.34, 0, .82))), k=.06); f = D(f, mirror(ball(.09, (.35, -.17, .83))), k=.05)
    f = U(f, mirror(ball((.2, .22, .33), (.48, -.22, -.14), ry=-28)), k=.07)
    f = U(f, mirror(ball((.24, .30, .26), (.36, -.24, -.76))), k=.08)
    f = U(f, ball((.2, .16, .15), (0, -.40, .40)), k=.06)
    f = U(f, ball((.33, .12, .34), (0, -.36, -.30)), k=.08)
    add(f, jelly(c1, c2))
    face = U(mirror(ball((.055, .05, .07), (.17, -.415, .57))), ball((.07, .05, .05), (0, -.555, .45)))
    add(face, mat('#3A0F12', .15, coat=1)); tilt(4, 16)
def makine():
    add(ball(.66, (0, 0, .36)), mat('#FFFFFF', .02, trans=1, ior=1.08, coat=.6)).visible_shadow = False
    cols = ['#FF3B4E', '#FFD02B', '#46D93A', '#2BB8FF', '#A24BFF', '#FF8A1E', '#FF6FC0']; rnd = np.random.RandomState(4); sets = [None] * 7
    k = 0
    for z in (-.02, .2, .42, .62):
        R = math.sqrt(max(0, .5 ** 2 - (z - .36) ** 2)); m = max(1, int(2 * math.pi * R / .25))
        for i in range(m):
            a = 2 * math.pi * i / m + z * 5; b = ball(.125, (R * math.cos(a), R * math.sin(a), z)); j = k % 7; sets[j] = b if sets[j] is None else U(sets[j], b); k += 1
    for c, f in zip(cols, sets): add(f, mat(c, .2, coat=1, emit=.25))
    add(lathe([(.62, -1.05), (.66, -.98), (.6, -.9), (.44, -.4), (.5, -.3), (.52, -.22), (.4, -.2)]), candy('#FF2D43', '#A80B22')); add(U(torus(.5, .06, (0, 0, -.22), axis='z'), lathe([(.2, .98), (.24, 1.0), (.2, 1.08), (.08, 1.12), (.08, 1.18)])), GOLD())
    add(U(cyl(.17, .06, (0, -.5, -.6), axis='y'), box((.13, .05, .1), .03, (0, -.6, -.86))), SILVER()); add(box((.03, .05, .12), .02, (0, -.58, -.6)), GOLD()); tilt(8, 14)
run(dict(s0=kalp, s1=yildiz, s2=fasulye, s3=lambda: ayi('#FF3340', '#C4071C'), s4=lambda: ayi('#B04DFF', '#6A12D0'), s5=lambda: ayi('#FF8A1C', '#DE4B00'), s6=lambda: ayi('#54DE2E', '#149A1A'), s7=makine), 'g1_')
