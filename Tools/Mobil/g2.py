import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
setup()
def tas(c1, c2, pts, table=.62):
    """Yüzleri kesik mücevher: çokgenin kenarları öne doğru eğimlenir."""
    x, y, z = P(); f = np.abs(y) - .42; n = len(pts); p = np.array(pts)
    for i in range(n):
        a, b = p[i], p[(i + 1) % n]; e = b - a; nrm = np.array([e[1], -e[0]]); nrm /= np.linalg.norm(nrm)
        if nrm @ a < 0: nrm = -nrm
        d = nrm @ a; g = x * nrm[0] + z * nrm[1] - d; f = np.maximum(f, g)
        f = np.maximum(f, (g + (np.abs(y) - .10) * .95) * .72); f = np.maximum(f, (g + .20 + (np.abs(y) - .28) * 2.0) * .45)
    o = add(f, gem(c1, c2)); o.data.shade_flat() if False else None
    m = o.modifiers.new('b', 'EDGE_SPLIT'); m.split_angle = math.radians(24)
    x2 = np.maximum(poly2(x, z, [(q[0] * 1.13, q[1] * 1.13) for q in pts]), -poly2(x, z, [(q[0] * 1.0, q[1] * 1.0) for q in pts])); a = x2 + .03; b = np.abs(y) - .14 + .03
    add(np.minimum(np.maximum(a, b), 0) + np.sqrt(np.maximum(a, 0) ** 2 + np.maximum(b, 0) ** 2) - .03, GOLD()); tilt(8, 14)
def tac():
    base = D(cyl(.80, .2, (0, 0, -.6), e=.05), cyl(.66, .5, (0, 0, -.6))); x, y, z = P(); a = np.arctan2(y, x); r = np.sqrt(x * x + y * y); R = .76 + (z + .6) * .12
    top = .12 + .72 * np.abs(np.cos(a * 2.5 + math.pi / 2 * 0 + .0)) ** 1.4
    wall = np.maximum(np.maximum(np.abs(r - R) - .05, z - (top - .1)), -.62 - z) * .7
    add(U(base, wall, k=.03), GOLD(.16))
    bl = None; gm = None; g2 = None
    for i in range(5):
        an = math.pi * 2 * i / 5 + 0; q = (math.cos(an) * .88, math.sin(an) * .88, .80); b = ball(.115, q); bl = b if bl is None else U(bl, b)
        an += math.pi / 5; w = ball((.13, .13, .16), (math.cos(an) * .82, math.sin(an) * .82, -.6)); gm = w if gm is None else U(gm, w)
        an += math.pi / 5; w = ball(.09, (math.cos(an) * .82, math.sin(an) * .82, -.6)); g2 = w if g2 is None else U(g2, w)
    add(bl, gem('#FF3B55', '#B00020')); add(gm, gem('#3BC4FF', '#0A5FD8')); add(g2, gem('#5BFF6B', '#0A9A2A')); add(U(torus(.8, .05, (0, 0, -.79), axis='z'), torus(.8, .045, (0, 0, -.42), axis='z')), GOLD(.12)); tilt(14, -54)
def saat():
    glass = lathe([(.02, -.72), (.42, -.70), (.44, -.5), (.34, -.22), (.07, 0), (.34, .22), (.44, .5), (.42, .70), (.02, .72)]); add(glass, mat('#FFFFFF', .02, trans=1, ior=1.06, coat=.6)).visible_shadow = False
    add(lathe([(.01, -.68), (.38, -.67), (.36, -.5), (.18, -.3), (.01, -.2)]), mat('#FFD23B', .5, noise=('#F0A018', 22), emit=.35)); add(U(lathe([(.01, .02), (.06, .06), (.24, .24), (.32, .36), (.01, .3)]), cap((0, 0, .1), (0, 0, -.3), .018)), mat('#FFD23B', .4, emit=.4))
    f = None
    for z in (-.84, .84): g = U(cyl(.62, .1, (0, 0, z), e=.05), cyl(.5, .08, (0, 0, z * 1.13), e=.05)); f = g if f is None else U(f, g)
    for i in range(3):
        a = .5 + i * 2.094; c = (math.cos(a) * .5, math.sin(a) * .5); f = U(f, cap((*c, -.8), (*c, .8), .05), ball(.085, (*c, 0)))
    add(f, GOLD()); tilt(8, 12, 12)
def yuzuk():
    add(U(torus(.62, .12, (0, 0, -.3), axis='y'), cyl(.3, .12, (0, 0, .42), e=.04), k=.08), GOLD(.14)); x, y, z = P((0, 0, .66)); r = np.sqrt(x * x + y * y); f = np.maximum(np.maximum(r - .42, (r + (z - .05) * 1.1 - .44) * .67), (r - (z + .32) * 1.35 - .1) * .6)
    f = np.maximum(f, z - .24); o = add(f, gem('#FF2FA0', '#9A0AD8')); s = None
    for i in range(6): a = i * math.pi / 3; c = cap((math.cos(a) * .27, math.sin(a) * .27, .42), (math.cos(a) * .43, math.sin(a) * .43, .74), .045); s = c if s is None else U(s, c)
    add(s, GOLD(.14)); tilt(14, 30)
def kadeh():
    add(D(lathe([(.46, -1.0), (.48, -.94), (.3, -.86), (.1, -.7), (.09, -.5), (.16, -.42), (.09, -.34), (.12, -.22), (.4, -.02), (.56, .3), (.6, .74), (.56, .78)]), lathe([(.3, .1), (.48, .34), (.52, .9)])), GOLD(.16)); add(cyl(.5, .03, (0, 0, .62)), mat('#8E0A34', .08, coat=1))
    g = None
    for i in range(6): a = i * math.pi / 3 + .3; b = ball((.1, .1, .12), (math.cos(a) * .56, math.sin(a) * .56, .34)); g = b if g is None else U(g, b)
    add(g, gem('#3BE06B', '#0A8A3A')); add(mirror(tube([(.56, 0, .62), (.82, 0, .66), (.9, 0, .42), (.72, 0, .16), (.48, 0, .08)], .05)), GOLD(.16)); tilt(12, 16)
def tanri():
    skin = mat('#F6C49A', .45, sss=.2); hair = mat('#F4F7FF', .35, coat=.4, bottom='#A9BCE8')
    add(U(ball((.40, .40, .46), (0, 0, .16)), ball((.09, .14, .1), (0, -.42, .08)), k=.06), skin)
    w = None
    for x_, z_, r_ in [(0, -.36, .30), (.2, -.30, .22), (-.2, -.30, .22), (.12, -.62, .22), (-.12, -.62, .22), (0, -.84, .16), (.34, -.12, .17), (-.34, -.12, .17), (0, -.12, .13), (.16, -.10, .1), (-.16, -.10, .1)]:
        b = ball((r_, r_ * .9, r_ * 1.1), (x_, -.2, z_)); w = b if w is None else U(w, b, k=.05)
    for i in range(9): a = math.pi * (i / 8); b = ball(.2, (math.cos(a) * .47, .06, .32 + math.sin(a) * .38)); w = U(w, b, k=.05)
    add(w, hair); add(mirror(cap((.07, -.42, .34), (.27, -.38, .40), .05, .035)), hair); add(mirror(ball((.07, .05, .06), (.15, -.40, .22))), mat('#9BEBFF', .1, emit=3.5))
    f = None
    for s_ in (1, -1):
        for i in range(6): a = math.radians(20 + i * 24); b = ball((.05, .03, .12), (s_ * (.60 * math.cos(a * .9) + .0), -.12, .30 + .56 * math.sin(a * .9)), ry=s_ * (math.degrees(a * .9) - 60)); f = b if f is None else U(f, b)
    add(f, GOLD(.14)); bolt = [(.05, .55), (.3, .6), (.14, .22), (.34, .24), (-.12, -.55), (.02, -.06), (-.18, -.04)]
    for s_ in (1, -1): add(slab([(p[0] * s_, p[1]) for p in (bolt if s_ > 0 else bolt[::-1])], .06, .04, at=(s_ * .78, -.1, -.42), s=.95, puff=.1), mat('#FFE23B', .2, coat=1, emit=1.1, bottom='#FF9A0A'))
    tilt(6, 0)
def kure(c1, c2):
    add(ball(.74), mat(c1, .03, trans=.35, ior=1.3, coat=1, emit=.55, bottom=c2)); r = U(torus(.80, .07, axis='y'), D(torus(.80, .13, axis='y'), box((1.2, 1, .52), .02)))
    add(r, GOLD(.14)); w = mirror(slab(smooth([(0, 0), (.28, .32), (.5, .36), (.36, .1), (.42, -.12), (.2, -.2)], 5), .08, .05, at=(.76, 0, 0), puff=.1)); add(w, GOLD(.14)); tilt(4, 0)
run(dict(s0=tac, s1=saat, s2=yuzuk, s3=kadeh, s4=lambda: tas('#FF2B3E', '#A80018', ngon(6, .92, 90)), s5=lambda: tas('#B24BFF', '#5A10C8', [(-.55, .82), (.55, .82), (.86, .1), (0, -.92), (-.86, .1)]), s6=lambda: tas('#FFD800', '#FF9400', [(-.92, .5), (.92, .5), (0, -.92)]) ,
    s7=lambda: tas('#2FE06B', '#058A34', [(-.5, .9), (.5, .9), (.78, .6), (.78, -.6), (.5, -.9), (-.5, -.9), (-.78, -.6), (-.78, .6)]), s8=lambda: tas('#2B9BFF', '#0A3FC8', ngon(10, .9, 0)), s9=tanri,
    s10=lambda: kure('#38D86B', '#0A7A34'), s11=lambda: kure('#4BB4FF', '#0A3FC8'), s12=lambda: kure('#C04BFF', '#5A0AC8'), s13=lambda: kure('#FF4B4B', '#A80018')), 'g2_')
