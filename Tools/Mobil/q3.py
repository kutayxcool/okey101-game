"""Keno topları, bardak ve bilye, dörtnala koşan altı at (sekiz kare)."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
setup()
def keno(c, b):
    def f(): add(ball(.95), mat(c, .06, coat=1, bottom=b)); add(I(ball(.965), np.sqrt((X - .0) ** 2 + (Z - .0) ** 2) - .60), mat('#FFFFFF', .12, coat=1)); return {'size': (128, 128)}
    return f
def bardak():
    m = mat('#E8283A', .12, coat=1, bottom='#8A0A24'); add(U(lathe([(.50, 1.0), (.56, .94), (.80, -.86), (.72, -.90), (0, -.90), (0, 1.0)]), k=0), m); g = GOLD(.14); add(U(torus(.80, .075, (0, 0, -.86), axis='z'), torus(.54, .05, (0, 0, .93), axis='z'), torus(.735, .035, (0, 0, -.42), axis='z'), torus(.625, .035, (0, 0, .46), axis='z')), g)
    add(slab(star(5, .27, .12), .05, .03, at=(0, -.69, .02), puff=.12), g); tilt(8, 0); return {'size': (256, 288)}
def bilye(): add(ball(.95), mat('#FFD23B', .06, coat=1, bottom='#E8640A', emit=.12)); return {'size': (128, 128)}
COAT = [('#B8602E', '#6A2A10', '#2A1208'), ('#4A3A34', '#1E1614', '#0C0808'), ('#E8E4E0', '#A8A0A0', '#C8C0B8'), ('#E0A050', '#A0641E', '#FFF0D0'), ('#8A4426', '#4A1C0C', '#1A0A06'), ('#8E96A6', '#4E5668', '#E8ECF4')]
SILK = [('#F02A3A', '#FFFFFF'), ('#2A6AF0', '#FFD23B'), ('#2FB84A', '#FFFFFF'), ('#FFC21A', '#1A1A2A'), ('#A03AE8', '#FFFFFF'), ('#FF7A1E', '#1A2A6A')]
def at(h, k):
    def f():
        t = 2 * math.pi * k / 8; c, d, mane = COAT[h]; s1, s2 = SILK[h]; bob = .05 * math.sin(t + .6); pitch = .07 * math.sin(t); m = mat(c, .3, coat=.7, bottom=d); hv = mat('#1A1210', .3, coat=.6)
        def B(x_, z_): return x_ * math.cos(pitch) - z_ * math.sin(pitch), x_ * math.sin(pitch) + z_ * math.cos(pitch) + bob - .06
        def b3(x_, z_, y_=0): a, b = B(x_, z_); return (a, y_, b)
        nod = .08 * math.sin(t + 2.2); body = U(ball((.44, .21, .22), b3(-.02, .02)), ball((.27, .22, .26), b3(-.42, .06)), ball((.25, .20, .26), b3(.32, .02)), k=.08); neck = cap(b3(.40, .10), b3(.74 + nod * .3, .50 - nod), .175, .10); head = U(cap(b3(.74 + nod * .3, .54 - nod), b3(1.04 + nod * .2, .30 - nod * 1.4), .115, .066), k=0); ear = cap(b3(.70 + nod * .3, .62 - nod), b3(.66 + nod * .3, .75 - nod), .035, .01)
        body = U(body, neck, head, ear, k=.06); legs = None; hoof = None
        for front, side, ph in ((1, -1, 0), (1, 1, .55), (0, -1, 3.0), (0, 1, 3.5)):
            p = t + ph; hx, hz = (.34, -.08) if front else (-.46, -.04); a = (.72 if front else .78) * math.sin(p) + (.10 if front else -.05); lift = max(0, math.cos(p)); kn = (1.45 if front else -1.15) * lift + (0 if front else -.18); l1, l2 = (.36, .40) if front else (.38, .42); y_ = side * .11
            x0, z0 = B(hx, hz); x1, z1 = x0 + math.sin(a) * l1, z0 - math.cos(a) * l1; a2 = a - kn if front else a + (-kn) * -1; x2, z2 = x1 + math.sin(a2) * l2, z1 - math.cos(a2) * l2; a3 = a2 + (.5 if lift < .3 else -.5) * (1 if front else 1)
            q = U(cap((x0, y_, z0), (x1, y_, z1), .13 if not front else .105, .062), cap((x1, y_, z1), (x2, y_, z2), .058, .042), k=.02); legs = q if legs is None else np.minimum(legs, q); w = cap((x2, y_, z2), (x2 + math.sin(a3) * .07, y_, z2 - math.cos(a3) * .07), .05, .062); hoof = w if hoof is None else np.minimum(hoof, w)
        add(U(body, legs, k=.05), m); add(hoof, hv); hm = mat(mane, .5, coat=.4); mn = None
        for i in range(6): u = i / 5; x_, z_ = .36 + .34 * u + nod * .3 * u, .26 + .40 * u - nod * u; q = tube(curve([b3(x_, z_ - .03), b3(x_ - .14, z_ + .06 + .03 * math.sin(t + i)), b3(x_ - .30, z_ + .01 + .07 * math.sin(t * 1 + i * .9))], 7), .062, .01); mn = q if mn is None else np.minimum(mn, q)
        tl = [tube(curve([b3(-.64, .16), b3(-.84, .22 + .04 * math.sin(t)), b3(-1.06, .12 + .10 * math.sin(t + 1) + e), b3(-1.24, .02 + .14 * math.sin(t + 1.8) + e * 1.8)], 12), .075, .012) for e in (-.05, .02, .08)]; add(U(mn, *tl), hm); add(ball((.028, .02, .03), b3(.84 + nod * .3, .50 - nod * 1.1, -.085)), mat('#0A0606', .05, coat=1))
        cl = np.maximum(ball((.27, .235, .27), b3(-.08, .06)), np.abs(X - B(-.08, .06)[0]) - .21); add(np.maximum(cl, B(-.08, -.10)[1] - Z), mat('#FFFFFF', .4, coat=.4)); br = mat('#1A1A2A', .3, coat=.6); add(U(tube([b3(.96 + nod * .2, .37 - nod * 1.35, -.08), b3(.78 + nod * .3, .60 - nod, -.10)], .016), tube([b3(.94 + nod * .2, .34 - nod * 1.35, -.08), b3(.52, .40, -.14), b3(.24, .44, -.12)], .014)), br)
        jb = .03 * math.sin(t + 1.4); J = lambda x_, z_, y_=0: (B(x_, z_)[0], y_, B(x_, z_)[1] + jb); tor = cap(J(-.20, .50), J(.10, .72), .125, .11); s = np.sin((X * .75 + Z * .66) * 26) * .06; ma, mb = mat(s1, .25, coat=.8), mat(s2, .25, coat=.8); arm = tube([J(.10, .72, -.13), J(.16, .52, -.17), J(.32, .48, -.10)], .055, .045); add(I(tor, s), ma); add(I(tor, -s), mb); add(arm, ma); add(ball(.045, J(.34, .48, -.10)), mat('#F0B48A', .5, sss=.2))
        add(U(tube([J(-.20, .46, -.13), J(.06, .36, -.21), J(-.10, .16, -.22)], .075, .055)), mat('#FFFFFF', .35, coat=.5)); add(U(cap(J(-.10, .16, -.22), J(-.02, .02, -.22), .055, .05), cap(J(-.02, .02, -.22), J(.06, .02, -.22), .045)), hv); add(ball((.105, .10, .115), J(.24, .84)), mat('#F0B48A', .5, sss=.2)); add(U(np.maximum(ball((.135, .13, .13), J(.23, .88)), J(.23, .87)[2] - Z), cap(J(.28, .875), J(.40, .855), .03, .02)), ma); add(ball(.035, J(.23, 1.01)), mb)
        return {'size': (256, 192), 'scale': 2.72}
    return f
J_ = dict(keno0=keno('#2A7AF0', '#0E2A90'), keno1=keno('#FFC21A', '#F0600A'), keno2=keno('#3AD06A', '#0A7A3A'), bardak=bardak, bilye=bilye); J_.update({f'at{h}_{k}': at(h, k) for h in range(6) for k in range(8)})
run(J_, 'q_')
