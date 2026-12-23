import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
setup()
def ucak():
    red = mat('#F23A34', .16, coat=1, bottom='#A80E18'); w = mat('#FFFFFF', .2, coat=1)
    add(U(ball((1.02, .23, .25), (0, 0, 0)), cap((-.5, 0, .02), (-1.12, 0, .16), .18, .05), k=.1), red); add(U(ball((.24, .16, .17), (.24, 0, .22))), mat('#9FE0FF', .05, coat=1, metal=.2, bottom='#2A7AC8'))
    add(slab(smooth([(-.36, 0), (.30, 0), (.10, -.16), (-.44, -.16)], 4), .92, .05, at=(.02, -.04, .0), rx=0), red) if False else None
    x, y, z = P((.06, 0, -.02)); add(np.maximum(np.maximum(np.abs(z + np.abs(y) * -.10) - .045, np.abs(x + np.abs(y) * .22) - .30 + np.abs(y) * .10), np.abs(y) - 1.12) , red); add(np.maximum(np.maximum(np.abs(z + np.abs(y) * -.10) - .05, np.abs(x + np.abs(y) * .22) - .305 + np.abs(y) * .10), np.abs(np.abs(y) - .86) - .09), w)
    x, y, z = P((-1.0, 0, .14)); add(np.maximum(np.maximum(np.abs(z) - .035, np.abs(x + np.abs(y) * .3) - .17), np.abs(y) - .42), red); add(slab(smooth([(-1.20, .60), (-.98, .60), (-.74, .14), (-1.10, .12)], 3), .04, .03), red); add(slab(smooth([(-1.17, .52), (-1.01, .52), (-.93, .36), (-1.12, .36)], 3), .05, .03), w)
    add(U(ball((.14, .11, .11), (1.02, 0, 0))), GOLD()); add(U(ball((.03, .05, .42), (1.10, 0, 0), rx=30)), mat('#3A2A24', .3, coat=.6)); add(U(cap((.24, -.14, -.2), (.28, -.2, -.44), .03), cap((.24, .14, -.2), (.28, .2, -.44), .03)), SILVER()); add(U(cyl(.12, .05, (.28, -.22, -.48), axis='y'), cyl(.12, .05, (.28, .22, -.48), axis='y')), mat('#22222A', .5)); add(np.maximum(U(ball((1.03, .235, .255), (0, 0, 0))), np.abs(Z + .02) - .035), w); tilt(12, -24); return dict(size=(512, 288))
def elmas():
    x, y, z = P((0, 0, .1)); n = 8; f = z - .42
    for i in range(n):
        a = 2 * math.pi * i / n; u = x * math.cos(a) + y * math.sin(a); f = np.maximum(f, (u + (z - .12) * .95 - .98) * .72); f = np.maximum(f, (u - (z - .12) * .86 - .98) * .76); a += math.pi / n; u = x * math.cos(a) + y * math.sin(a); f = np.maximum(f, (u + (z - .12) * .62 - .985) * .84); f = np.maximum(f, (u - (z - .12) * 1.02 - .985) * .70)
    o = add(f, mat('#5AF0D8', .02, trans=.12, ior=2.1, coat=1, emit=.22, bottom='#0AA8C8')); m = o.modifiers.new('b', 'EDGE_SPLIT'); m.split_angle = math.radians(14); tilt(18, 11)
def mayin():
    f = ball(.66); add(f, mat('#3A3E4C', .2, coat=1, bottom='#15171F')); s = None
    for d in [(1, 0, 0), (-1, 0, 0), (0, 0, 1), (0, 0, -1), (0, -1, 0), (.7, -.2, .7), (-.7, -.2, .7), (.7, -.2, -.7), (-.7, -.2, -.7), (.5, -.75, .4), (-.5, -.75, .4)]: v = np.array(d, float); v /= np.linalg.norm(v); c = cap(v * .55, v * .96, .14, .07); s = c if s is None else U(s, c)
    add(s, mat('#5A6072', .2, coat=.8, metal=.6)); add(ball((.17, .08, .17), (0, -.62, 0)), mat('#FF2A2A', .1, emit=2.5, coat=1)); add(torus(.19, .04, (0, -.62, 0)), SILVER())
def kutu(c, b):
    def f(): add(box((.98, .20, .98), .20), mat(c, .16, coat=1, bottom=b)); add(box((.80, .05, .80), .16, (0, -.19, 0)), mat(c, .2, coat=.6, bottom=b, emit=.12))
    return f
def acik(): add(D(box((.98, .16, .98), .20), box((.84, .2, .84), .14, (0, -.22, 0)), k=.05), mat('#16305E', .4, coat=.4, bottom='#0A1834'))
def top(c, b):
    def f(): add(ball(.95), mat(c, .1, coat=1, bottom=b))
    return f
def civi(): add(ball(.9), mat('#F2F4FF', .12, coat=1, metal=.3, bottom='#8A94C8'))
def tavuk(kac=0):
    w = mat('#FFFFFF', .5, coat=.2, bottom='#E0D8E8'); r = candy('#FF3A3A', '#C01020'); o = candy('#FFB020', '#F0800A'); dy = .06 * kac
    add(U(ball((.58, .52, .50), (-.05, 0, -.28)), ball((.32, .31, .34), (.34, 0, .40)), cap((.24, 0, 0), (.32, 0, .3), .34, .28), tube([(-.45, 0, -.12), (-.80, 0, .26), (-.92, 0, .52)], .26, .08), k=.12), w); add(U(ball((.36, .14, .24), (-.12, -.46, -.22), ry=16), ball((.18, .1, .12), (-.44, -.46, -.12), ry=20), k=.06), mat('#F0E8F4', .5, bottom='#C8BCD8'))
    add(U(ball((.13, .07, .15), (.24, 0, .76)), ball((.13, .07, .17), (.40, 0, .80)), ball((.10, .07, .12), (.54, 0, .72)), k=.04), r); add(U(ball((.08, .07, .15), (.60, -.03, .14)), ball((.07, .06, .12), (.54, -.12, .12)), k=.03), r); add(U(cap((.58, 0, .40), (.86, 0, .32), .10, .02)), o); add(ball((.075, .05, .09), (.42, -.27, .48)), mat('#141018', .06, coat=1)); add(ball(.025, (.44, -.315, .52)), mat('#FFFFFF', .1, emit=2))
    for s, sh in ((-.14, .16 * kac), (.12, -.16 * kac)): add(U(cap((s * .6 - .02, -s, -.72), (s * .6 - .02 + sh, -s, -1.02), .045), *[cap((s * .6 - .02 + sh, -s, -1.04), (s * .6 + .2 + sh, -s + q, -1.06), .04, .03) for q in (-.1, 0, .1)]), o)
    tilt(10, 18)
def ezik():
    add(U(ball((.62, .3, .5), (0, 0, 0)), *[ball((.2, .12, .24), (math.cos(a) * .62, 0, math.sin(a) * .5), ry=-math.degrees(a) + 90) for a in np.linspace(0, 6.28, 9)[:-1]], k=.12), mat('#FFFFFF', .6, bottom='#E0D0D8'))
    for s in (-.2, .2): add(U(cap((s - .09, -.32, .02), (s + .09, -.32, .2), .03), cap((s - .09, -.32, .2), (s + .09, -.32, .02), .03)), mat('#22161E', .4))
    add(cap((-.06, -.32, -.14), (.1, -.36, -.18), .07, .03), candy('#FFB020'))
def araba(c, b, kind=0):
    """Tepeden görünüş: araç aşağı doğru gider."""
    def f():
        m = mat(c, .12, coat=1, bottom=None); g = mat('#1C2A40', .05, coat=1); L = 1.05 if kind != 1 else 1.22
        if kind == 1: add(box((.50, .34, .82), .08, (0, 0, .28)), mat('#F4F4F8', .3, coat=.6)); add(box((.48, .34, .34), .14, (0, -.02, -.82)), m); add(box((.40, .12, .10), .05, (0, -.30, -.88)), g); add(box((.52, .3, .03), .02, (0, -.05, -.52)), DARK()); [add(box((.44, .01, .03), .008, (0, -.35, z_)), mat('#C8CCD8', .4)) for z_ in (-.2, .1, .4, .7)]
        else:
            add(U(box((.50, .24, L), .22), box((.52, .14, .9), .16)), m); add(box((.40, .20, .52), .18, (0, -.16, .10)), m); add(D(box((.42, .17, .54), .18, (0, -.17, .10)), box((.32, .5, .30), .12, (0, -.2, .12))), g)
            if kind == 2: add(box((.20, .08, .09), .04, (0, -.40, .10)), mat('#FFE04A', .3, emit=1.2)); 
            if kind == 3: add(U(*[box((.07, .03, 1.02), .02, (s_ * .13, -.255, 0)) for s_ in (1, -1)]), mat('#FFFFFF', .3, coat=1)) 
        add(U(*[ball((.10, .08, .06), (s_ * .33, -.08, -L + .04)) for s_ in (1, -1)]), mat('#FFF6D0', .1, emit=2.5)); add(U(*[ball((.10, .08, .05), (s_ * .33, -.08, L - .04)) for s_ in (1, -1)]), mat('#FF3020', .1, emit=1.5)); add(U(*[box((.10, .14, .20), .05, (s_ * .5, .1, z_)) for s_ in (1, -1) for z_ in (-.62, .62)]), mat('#16161C', .6)); return dict(size=(160, 320) if kind != 1 else (160, 352))
    return f
def kapak(): add(cyl(.95, .10, axis='y', e=.04), mat('#8A92A4', .35, .8, bottom='#4A5060')); add(torus(.78, .05, (0, -.1, 0)), SILVER(.3)); add(torus(.44, .04, (0, -.1, 0)), SILVER(.3))
def altin(sym=None):
    def f(): add(cyl(.95, .13, axis='y', e=.05), GOLD(.16)); add(torus(.80, .07, (0, -.12, 0)), GOLD(.12)); add(slab(star(5, .56, .27), .06, .04, at=(0, -.13, 0), puff=.10), GOLD(.1)); tilt(6, 20)
    return f
def kapi(open_, kind=0):
    def f():
        arch = lambda s, d, y0: np.maximum(np.where(Z > .3 * s, np.sqrt(X ** 2 + (Z - .3) ** 2) - .68 * s, np.maximum(np.abs(X) - .68 * s, -Z - 1.08 * s)), np.abs(Y - y0) - d); st = mat('#A49CC8', .7, noise=('#726A9A', 6)); add(D(arch(1.22, .22, 0), arch(1.0, 1, 0)) - .02, st)
        if not open_:
            wd = mat('#B8743A', .5, coat=.4, noise=('#7E4618', 7)); a = arch(.98, .08, .02); gr = np.minimum.reduce([np.abs(X - q) for q in (-.4, -.13, .13, .4)]); add(np.maximum(a, .02 - gr), wd); ir = mat('#3A3E50', .35, .8); add(I(arch(.97, .13, .02), np.minimum(np.abs(Z - .28), np.abs(Z + .62)) - .06), ir); add(torus(.11, .03, (.36, -.14, -.16)), GOLD()); add(U(*[ball(.045, (q, -.12, z_)) for q in (-.5, -.27, 0, .27, .5) for z_ in (.28, -.62)]), GOLD())
        else:
            add(arch(1.0, .05, .16), mat('#FFE8A0' if kind == 0 else '#3A0A14', .5, emit=1.4 if kind == 0 else .25))
        tilt(3, 0); return dict(size=(208, 256))
    return f
def kuru():
    w = mat('#F4ECDC', .4, coat=.5, bottom='#C8B898'); f = U(ball((.66, .6, .60), (0, 0, .22)), box((.36, .34, .30), .12, (0, -.10, -.48)), k=.14); f = D(f, mirror(ball((.19, .3, .21), (.26, -.55, .16))), k=.05); f = D(f, slab([(-.09, -.30), (.09, -.30), (0, -.08)], .3, .02, at=(0, -.6, 0)), k=.03)
    for q in (-.2, -.07, .07, .2): f = D(f, box((.012, .3, .12), .005, (q, -.45, -.66)), k=.02)
    add(f, w); add(mirror(ball(.08, (.26, -.42, .16))), mat('#FF3A2A', .2, emit=3)); tilt(4, 10)
def futbol():
    phi = (1 + 5 ** .5) / 2; vs = []
    for a in (-1, 1):
        for b in (-phi, phi): vs += [(0, a, b), (a, b, 0), (b, 0, a)]
    r = ball(.95); m = None; n = np.sqrt(X * X + Y * Y + Z * Z) + 1e-6; q = np.full(X.shape, -9., np.float32)
    for v in vs: v = np.array(v); v = v / np.linalg.norm(v); q = np.maximum(q, (X * v[0] + Y * v[1] + Z * v[2]) / n)
    s = (math.cos(math.radians(19.5)) - q) * .95 * 2.2; add(I(r, -s), mat('#FFFFFF', .22, coat=.8)); add(I(r, s), mat('#1C1E28', .22, coat=.8)); tilt(20, 30)
def kaleci(pose):
    def f():
        sh = mat('#FFC72B', .5, coat=.2, bottom='#F08A0A'); sk = mat('#F0B088', .5, sss=.2); bl = mat('#1C2A5A', .5); gl = mat('#3FE07A', .4, coat=.4); hr = mat('#3A2214', .7); wh = mat('#FFFFFF', .5)
        if pose == 0: arms = [((.24, .30), (.52, .12), (.66, .38)), ((-.24, .30), (-.52, .12), (-.66, .38))]; legs = [((.13, -.28), (.24, -.62), (.24, -.98)), ((-.13, -.28), (-.24, -.62), (-.24, -.98))]
        else: arms = [((.22, .34), (.34, .64), (.26, .98)), ((-.22, .34), (-.26, .68), (-.06, 1.0))]; legs = [((.13, -.28), (.30, -.62), (.20, -1.0)), ((-.13, -.28), (-.20, -.66), (-.32, -1.02))]
        add(U(box((.25, .16, .30), .13, (0, 0, .06)), k=0), sh); T = lambda q: [(a, 0, b) for a, b in q]
        for q in arms: add(U(tube(T(q), .105, .085)), sh); add(ball((.13, .11, .14), (q[2][0], 0, q[2][1])), gl)
        add(box((.24, .16, .12), .08, (0, 0, -.26)), bl)
        for q in legs: add(tube(T((q[0], q[1])), .12, .10), sk); add(tube(T((q[1], q[2])), .095, .075), wh); add(ball((.10, .17, .07), (q[2][0], -.06, q[2][1] - .04)), bl)
        add(ball((.17, .17, .19), (0, -.01, .60)), sk); add(np.maximum(ball((.185, .185, .20), (0, .02, .63)), .64 - Z - Y * .5), hr); add(mirror(ball((.022, .02, .03), (.06, -.175, .60))), mat('#1A1012', .2)); add(cap((-.05, -.17, .50), (.05, -.17, .50), .012), mat('#8A3A30', .5)); add(box((.10, .02, .12), .02, (0, -.16, .08)), wh); return dict(size=(256, 320))
    return f
def hedef(): add(U(torus(.86, .06), torus(.46, .06)), mat('#FFFFFF', .3, emit=.8)); add(U(*[cap((math.cos(a) * .62, 0, math.sin(a) * .62), (math.cos(a) * 1.08, 0, math.sin(a) * 1.08), .05) for a in (0, 1.571, 3.142, 4.712)]), mat('#FF4A3A', .3, emit=.8))
def hediye(c, b, r):
    def f(): add(box((.72, .72, .56), .06, (0, 0, -.30)), candy(c, b)); add(box((.80, .80, .16), .06, (0, 0, .28)), candy(c, b)); q = candy(r); add(U(box((.15, .74, .58), .03, (0, 0, -.30)), box((.74, .15, .58), .03, (0, 0, -.30)), box((.15, .82, .18), .03, (0, 0, .28)), box((.82, .15, .18), .03, (0, 0, .28))), q); add(U(mirror(torus(.21, .075, (.24, 0, .62), axis='y', ry=-20)), ball(.12, (0, 0, .50)), k=.03), q); tilt(18, 28)
    return f
def cip(c):
    def f():
        x, y, z = P(); a = np.arctan2(z, x); d = cyl(.95, .13, axis='y', e=.04); s = np.sin(a * 6) * .3 - .05; r = np.sqrt(x * x + z * z); e = np.maximum(-s, .68 - r); add(I(d, np.minimum(-e, 9) if False else np.maximum(s, .70 - r)), mat('#FFFFFF', .3, coat=.6)); add(D(d, np.maximum(s, .70 - r)), mat(c, .3, coat=.6)); add(torus(.62, .035, (0, -.12, 0)), mat('#FFFFFF', .3, coat=.6))
    return f
def rulet():
    order = [0, 32, 15, 19, 4, 21, 2, 25, 17, 34, 6, 27, 13, 36, 11, 30, 8, 23, 10, 5, 24, 16, 33, 1, 20, 14, 31, 9, 22, 18, 29, 7, 28, 12, 35, 3, 26]; red = {1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36}; r = np.sqrt(X * X + Z * Z); th = np.mod(np.arctan2(X, Z), 2 * math.pi); n = len(order)
    seg = np.mod(np.floor(th / (2 * math.pi) * n + .5), n).astype(int); col = np.array([0 if q == 0 else 1 if q in red else 2 for q in order])[seg]; b = np.maximum(np.abs(Y) - .05, np.maximum(r - 1.02, .52 - r))
    for k, c in enumerate(('#1FA85A', '#D42038', '#1C1C24')): add(np.maximum(b, np.where(col == k, -.05, .05)), mat(c, .2, coat=1))
    add(np.maximum(np.abs(Y + .01) - .07, np.minimum(np.abs(r - 1.03) - .03, np.abs(r - .52) - .02)), GOLD(.15)); d = np.abs(np.mod(th / (2 * math.pi) * n + .5, 1)) ; w = np.minimum(d, 1 - d) * 2 * math.pi / n * r; add(np.maximum(np.maximum(w - .008, np.abs(Y + .02) - .06), np.maximum(r - 1.02, .52 - r)), GOLD(.2)) if False else None
    add(np.maximum(np.abs(Y) - .04 - .10 * np.clip(.5 - r, 0, 1), r - .51), mat('#7A3A1C', .25, coat=1, noise=('#4A1E0C', 5))); add(U(lathe([(.16, -.1), (.12, .1), (.07, .22), (.10, .30)], rx=0) * 0 + 9, ball((.17, .2, .17), (0, -.08, 0)), *[U(cap((0, -.1, 0), (math.cos(a) * .34, -.1, math.sin(a) * .34), .035, .025), ball(.06, (math.cos(a) * .36, -.1, math.sin(a) * .36))) for a in (0, 1.571, 3.142, 4.712)]), GOLD(.12))
    for i, q in enumerate(order): 
        a = 2 * math.pi * i / n; t = text(str(q), mat('#FFFFFF', .5, emit=.6), 'arialbd.ttf', size=.115, depth=.004, bevel=0, at=(math.sin(a) * .90, -.075, math.cos(a) * .90), tilt=math.degrees(a))
    return dict(size=(640, 640), pad=1.02)
def cark_ok(): add(slab(smooth([(0, -.95), (.55, .35), (.5, .85), (0, 1.0), (-.5, .85), (-.55, .35)], 5), .14, .1, puff=.2), candy('#FF3A4A', '#B00A1E')); add(ball((.20, .12, .20), (0, -.30, .50)), GOLD())
def kilit(): add(box((.62, .24, .50), .12, (0, 0, -.38)), GOLD(.18)); add(tube([(-.38, 0, 0), (-.38, 0, .42), (-.25, 0, .72), (0, 0, .84), (.25, 0, .72), (.38, 0, .42), (.38, 0, 0)], .10), SILVER()); add(U(ball((.11, .05, .11), (0, -.25, -.30)), box((.045, .05, .16), .02, (0, -.25, -.46))), DARK()); tilt(6, 14)
run(dict(ucak=ucak, elmas=elmas, mayin=mayin, kapali=kutu('#3F8AE8', '#1C4AA8'), acik=acik, top=top('#FF5A9A', '#D0205A'), civi=civi, tavuk0=lambda: tavuk(0), tavuk1=lambda: tavuk(1), tavuk2=lambda: tavuk(-1), ezik=ezik, araba0=araba('#E8303A', ''), araba1=araba('#2A7AE8', '', 1), araba2=araba('#FFC21E', '', 2), araba3=araba('#2AB86A', '', 3), araba4=araba('#8A4AE0', ''), kapak=kapak, altin=altin(), kapi0=kapi(False), kapi1=kapi(True), kapi2=kapi(True, 1), kuru=kuru, futbol=futbol, kaleci0=kaleci(0), kaleci1=kaleci(1), hedef=hedef, hediye0=hediye('#8A3AF0', '#4A10B0', '#FFD02B'), hediye1=hediye('#FF4A7A', '#C01048', '#FFFFFF'), hediye2=hediye('#2AB8E8', '#0A6AB8', '#FFD02B'), cip=cip('#D42038'), rulet=rulet, ok=cark_ok, kilit=kilit), 'q_')
