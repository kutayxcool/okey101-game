# Uygulamanın kendi resimleri: günlük görev sandığı (kapalı, açık), turnuva kupası, hilal.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
setup(); INK = lambda: mat("#101014", .06, coat=1)
MOR, KOYU = '#8A3AF0', '#3A0E8A'
def govde(w, g):
    add(D(box((.86, .54, .36), .05, (0, 0, -.46)), box((.76, .44, .3), .02, (0, 0, -.18))), w)
    add(U(*[box((.055, .57, .38), .02, (q, 0, -.46)) for q in (-.80, 0, .80)], box((.89, .57, .05), .02, (0, 0, -.13)), box((.89, .57, .05), .02, (0, 0, -.79))), g)
def kilit(g):
    add(U(box((.17, .06, .20), .04, (0, -.60, -.16)), cyl(.10, .05, (0, -.62, -.16), axis='y')), g); add(U(ball(.05, (0, -.68, -.13)), box((.022, .04, .07), .01, (0, -.68, -.21))), INK())
def kapali():
    w, g = mat(MOR, .22, coat=1, sss=.1, bottom=KOYU), GOLD(.14); govde(w, g); u = np.sqrt((Y * .92) ** 2 + (Z + .10) ** 2)
    add(np.maximum(np.maximum(u - .52, np.abs(X) - .86), -.09 - Z), w); add(np.maximum(np.maximum(np.maximum(u - .56, .40 - u), np.min([np.abs(X - q) for q in (-.80, 0, .80)], axis=0) - .055), -.10 - Z), g)
    add(slab(star(5, .17, .08), .05, .02, at=(-.42, -.50, .14), puff=.12), GOLD(.1)); add(slab(star(5, .17, .08), .05, .02, at=(.42, -.50, .14), puff=.12), GOLD(.1)); kilit(g); tilt(16, 20)
def acik():
    w, g = mat(MOR, .22, coat=1, sss=.1, bottom=KOYU), GOLD(.14); govde(w, g); yl, zl = Y - .60, Z - .34; u = np.sqrt((yl * .92) ** 2 + zl ** 2); L = np.maximum(np.maximum(u - .55, np.abs(X) - .86), yl)
    add(D(L, np.maximum(np.maximum(u - .45, np.abs(X) - .78), yl - .3)), w); add(np.maximum(np.maximum(np.maximum(u - .59, .43 - u), np.min([np.abs(X - q) for q in (-.80, 0, .80)], axis=0) - .055), yl - .02), g); add(np.maximum(np.maximum(u - .59, .50 - u), np.maximum(np.abs(X) - .89, np.abs(yl) - .04)), g)
    r = np.random.RandomState(5); add(U(ball((.74, .44, .30), (0, 0, -.08)), *[cyl(.14, .028, (r.uniform(-.60, .60), r.uniform(-.44, .16), .12 + r.uniform(-.06, .16)), rx=r.uniform(-60, 60), ry=r.uniform(-50, 50), e=.015) for _ in range(34)]), GOLD(.16))
    for c, p, s in (('#FF2A4A', (-.40, -.34, .22), .14), ('#2A8AFF', (.38, -.36, .20), .13), ('#2AE07A', (.02, -.42, .16), .12)):
        o = add(np.max([np.abs((X - p[0]) * math.cos(q) + (Z - p[2]) * math.sin(q)) for q in np.linspace(0, math.pi, 4, endpoint=False)] + [np.abs(Y - p[1])], axis=0) - s, gem(c)); o.data.shade_flat()
    kilit(g); tilt(16, 20)
def kupa():
    g = GOLD(.12); add(D(lathe([(.10, -.78), (.12, -.50), (.14, -.30), (.40, -.10), (.58, .30), (.62, .86), (.56, .88)]), lathe([(.02, .02), (.40, .20), (.53, .50), (.55, 1.0)])), g); add(torus(.60, .05, (0, 0, .86), axis='z'), GOLD(.08))
    add(mirror(tube(curve([(.56, 0, .66), (.92, 0, .72), (.98, 0, .34), (.72, 0, .04), (.44, 0, -.04)], 22), .06)), g); add(U(lathe([(.13, -.70), (.30, -.72), (.36, -.80), (.02, -.80)]), torus(.15, .05, (0, 0, -.44), axis='z')), g)
    add(box((.42, .42, .13), .04, (0, 0, -.92)), mat('#5A1AA8', .2, coat=1, bottom='#2A0A5A')); add(box((.24, .03, .06), .01, (0, -.43, -.92)), GOLD(.1)); add(slab(star(5, .27, .13), .05, .02, at=(0, -.58, .36), rx=-8, puff=.14), candy('#FF3A5A', '#B8102A')); tilt(8, 16)
def hilal():
    add(D(ball((.86, .30, .86)), ball((.74, .60, .74), (.40, 0, .22)), k=.03), mat('#FFE8A0', .3, coat=.8, sss=.2, bottom='#F0B84A', emit=.25, emit_color='#FFD86A')); add(slab(star(5, .24, .11), .05, .03, at=(.42, -.05, .30), puff=.14), mat('#FFFFFF', .2, coat=1, emit=.3)); tilt(4, 10)
run(dict(sandik0=kapali, sandik1=acik, kupa=kupa, gece=hilal), 'u_')
