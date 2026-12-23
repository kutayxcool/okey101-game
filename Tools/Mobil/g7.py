import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
setup()
def lale_pts(s=1): return [(x * s, z * s) for x, z in smooth([(0, -.5), (.34, -.34), (.46, .08), (.40, .62), (.20, .22), (0, .72), (-.20, .22), (-.40, .62), (-.46, .08), (-.34, -.34)], 5)]
def kaftan():
    body = slab(smooth([(-.18, .74), (.18, .74), (.36, .66), (.52, .1), (.66, -.95), (-.66, -.95), (-.52, .1), (-.36, .66)], 4), .16, .12, puff=.16); sl = mirror(cap((.34, 0, .56), (.84, 0, -.10), .19, .24)); add(U(body, sl, k=.06), mat('#C41E3A', .38, coat=.5, bottom='#8A0A26')); add(slab([(-.09, .74), (.09, .74), (.05, 0), (.14, -.97), (-.14, -.97), (-.05, 0)], .30, .03), mat('#1E3A8A', .4, coat=.4)); add(U(mirror(tube([(.10, -.28, .74), (.06, -.33, .0), (.15, -.31, -.95)], .03)), mirror(torus(.20, .035, (.84, 0, -.10), axis='z', ry=-34)), tube([(-.18, -.12, .76), (0, -.24, .70), (.18, -.12, .76)], .05)), GOLD())
    g = None
    for a, b, s_ in ((.32, .30, .20), (.38, -.18, .22), (.42, -.66, .24)): q = mirror(slab(lale_pts(s_ * 1.1), .035, .03, at=(a, -.30, b), puff=.05)); g = q if g is None else U(g, q)
    add(g, GOLD(.2)); add(U(*[ball(.045, (0, -.34, z_)) for z_ in (.5, .3, .1, -.1, -.3)]), GOLD()); tilt(4, 14)
def ibrik():
    add(lathe([(.36, -1.0), (.38, -.94), (.18, -.82), (.16, -.74), (.44, -.52), (.56, -.2), (.48, .1), (.20, .36), (.15, .62), (.24, .78), (.22, .82)]), COPPER(.16)); add(U(lathe([(.24, .82), (.22, .92), (.06, 1.04), (.04, 1.10)]), ball(.06, (0, 0, 1.14))), GOLD()); add(tube([(.46, 0, -.36), (.74, 0, -.2), (.80, 0, .18), (1.0, 0, .52)], .10, .05), COPPER(.16)); add(tube([(-.18, 0, .66), (-.52, 0, .70), (-.80, 0, .36), (-.78, 0, 0), (-.50, 0, -.22)], .055), GOLD()); add(U(torus(.555, .03, (0, 0, -.2), axis='z'), torus(.30, .03, (0, 0, .27), axis='z'), torus(.33, .03, (0, 0, -.60), axis='z')), GOLD()); tilt(8, 10)
def nazar():
    def disc(r, y, d=.12): return ball((r, d, r), (0, y, 0))
    add(ball((.92, .30, .92)), mat('#1438E0', .05, coat=1, trans=.2, bottom='#0A1E9A')); add(disc(.62, -.235), mat('#FFFFFF', .1, coat=1)); add(disc(.42, -.315), mat('#58C8FF', .08, coat=1)); add(disc(.20, -.40), mat('#0A0A1E', .05, coat=1)); add(torus(.92, .07, axis='y'), GOLD()); add(torus(.11, .035, (0, 0, 1.05), axis='y'), GOLD()); tilt(8, 16)
def lale():
    c = mat('#FF2F5E', .2, coat=.9, sss=.2, bottom='#C40A3A'); 
    for x_, r_, y_ in ((.24, 12, .06), (-.24, -12, .06)): add(slab(smooth([(0, -.55), (.26, -.30), (.30, .15), (.08, .72), (-.10, .72), (-.26, .15), (-.22, -.30)], 6), .12, .1, at=(x_, y_, .42), ry=r_, puff=.24), c)
    add(slab(smooth([(0, -.58), (.30, -.32), (.32, .10), (0, .78), (-.32, .10), (-.30, -.32)], 6), .12, .1, at=(0, -.16, .38), puff=.28), candy('#FF5A80', '#E01A4A')); add(cap((0, 0, -.1), (.04, 0, -1.1), .065), candy('#3FC23A', '#1A7A1E')); add(slab(smooth([(0, -.6), (.16, -.2), (.42, .56), (.02, .22), (-.10, -.2)], 6), .06, .05, at=(.16, -.02, -.5), puff=.16), candy('#4FD23A', '#1A8A1E')); add(slab(smooth([(0, -.6), (-.16, -.2), (-.46, .40), (-.02, .14), (.10, -.2)], 6), .06, .05, at=(-.10, -.02, -.55), puff=.16), candy('#4FD23A', '#1A8A1E')); tilt(4, 12)
def fincan():
    w = mat('#FFFFFF', .12, coat=1); add(lathe([(.4, -.68), (.86, -.52), (.90, -.47), (.84, -.46), (.4, -.60)]), w); add(D(lathe([(.20, -.60), (.28, -.55), (.50, -.10), (.56, .28), (.53, .31)]), lathe([(.18, -.40), (.44, -.06), (.50, .4)])), w); add(cyl(.485, .02, (0, 0, .20)), mat('#4A2410', .25, coat=1)); add(torus(.18, .05, (.64, 0, .02), axis='y'), GOLD()); add(U(torus(.54, .028, (0, 0, .29), axis='z'), torus(.875, .028, (0, 0, -.485), axis='z')), GOLD()); g = None
    x, y, z = P(); a = np.arctan2(y, x); r = np.sqrt(x * x + y * y); add(np.maximum(np.abs(z + .02) - .11 * np.abs(np.sin(a * 4)), np.abs(r - .52 - z * .15) - .022) * .7, mat('#1F54D8', .2, coat=1)); add(U(tube([(-.10, 0, .42), (-.18, 0, .60), (-.04, 0, .76), (-.12, 0, .96)], .05, .015), tube([(.14, 0, .42), (.06, 0, .58), (.20, 0, .72), (.12, 0, .88)], .045, .012)), mat('#FFFFFF', .8, trans=0, emit=.6)); tilt(20, 14)
def harf(c, a, b):
    def f(): text(c, mat(a, .2, coat=1, bottom=b), 'BERNHC.TTF', fit=(1.5, 1.66), depth=.14, bevel=.05, rim=GOLD(.16), rim_width=.05); tilt(6, 14)
    return f
def joker():
    add(slab(ngon(8, 1.0, 22.5), .10, .06, at=(0, .12, 0)), mat('#0F7A5A', .25, coat=.8, bottom='#064A38')); q = D(slab(ngon(8, 1.06, 22.5), .14, .05, at=(0, .12, 0)), slab(ngon(8, .92, 22.5), .4, .02, at=(0, .12, 0))); add(q, GOLD()); add(slab(ngon(8, .80, 0), .02, .02, at=(0, .0, 0)), mat('#14A87A', .3, coat=.6)); text('WILD', GOLD(.12), 'BERNHC.TTF', fit=(1.5, .62), depth=.14, bevel=.05, at=(0, -.14, 0), rim=mat('#7A0A1E', .2, coat=1), rim_width=.06); tilt(6, 14)
def kup():
    add(box((.70, .70, .70), .10), GOLD(.13)); g = None
    for s_ in (0, 1):
        f = slab(lale_pts(.72), .05, .04, puff=.08); 
    add(slab(lale_pts(.78), .05, .04, at=(0, -.70, -.02), puff=.1), mat('#E81E3E', .15, coat=1)); x, y, z = P((0, 0, 0), rz=90); a2 = slab(lale_pts(.78), .05, .04, at=(0, -.70, -.02), rz=0, puff=.1)
    e = None
    for s1 in (1, -1):
        for s2 in (1, -1):
            for q in (cap((s1 * .66, s2 * .66, -.66), (s1 * .66, s2 * .66, .66), .075), cap((-.66, s1 * .66, s2 * .66), (.66, s1 * .66, s2 * .66), .075), cap((s1 * .66, -.66, s2 * .66), (s1 * .66, .66, s2 * .66), .075)): e = q if e is None else U(e, q)
    add(e, mat('#FFE98A', .1, 1, emit=.15, emit_color='#FFB030')); tilt(22, 32)
run(dict(s0=kaftan, s1=ibrik, s2=nazar, s3=lale, s4=fincan, s5=harf('A', '#E8304A', '#8A0A26'), s6=harf('K', '#2F7BEF', '#0F2F94'), s7=harf('Q', '#18B89A', '#0A6A5A'), s8=harf('J', '#A24BE8', '#5A1C98'), s9=harf('10', '#FF9A2B', '#C4500A'), s10=joker, s11=kup), 'g7_')
