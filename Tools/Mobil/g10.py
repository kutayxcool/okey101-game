import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
setup()
def lokum(c, b, bits=None, bitc='#7FCB3A', top=None):
    base = box((.70, .70, .56), .16); add(base, mat(c, .14, coat=.5, sss=.4, trans=.25, ior=1.3, bottom=b)); x, y, z = P(); r = np.random.RandomState(3); f = None
    for i in range(46):                                    # pudra şekeri üstte ve kenarlarda
        q = ball((.05 + r.rand() * .09, .05 + r.rand() * .09, .03), (r.uniform(-.6, .6), r.uniform(-.6, .6), .555)); f = q if f is None else U(f, q, k=.03)
    add(f, mat('#FFFFFF', .9, emit=.12))
    if bits:
        g = None
        for i in range(bits):
            s = i % 2; u, v = r.uniform(-.5, .5), r.uniform(-.4, .36); at = (u, -.70, v) if s == 0 else (-.70, u, v); q = ball((.10, .10, .07) if s == 0 else (.10, .10, .07), at, ry=r.uniform(0, 180)); g = q if g is None else U(g, q)
        add(g, mat(bitc, .3, coat=.6))
    if top: top()
    tilt(24, 38)
def kutu():
    add(box((.80, .62, .40), .05, (0, 0, -.40)), mat('#B01A3A', .3, coat=.8, bottom='#7A0A22')); add(U(box((.84, .66, .03), .02, (0, 0, -.02)), box((.84, .66, .03), .02, (0, 0, -.78))), GOLD()); add(box((.82, .05, .52), .04, (0, .66, .46), rx=-10), mat('#B01A3A', .3, coat=.8, bottom='#8A0E2A')); add(box((.70, .03, .40), .02, (0, .60, .46), rx=-10), mat('#F7DFA0', .4)); cs = ['#FF6FA0', '#8FD94A', '#FFD23B', '#FF9ABE', '#FFFFFF', '#FF6FA0']; k = 0
    for y_ in (-.28, .22):
        for x_ in (-.48, 0, .48): add(box((.21, .21, .19), .06, (x_, y_, .06)), mat(cs[k], .2, coat=.4, sss=.4)); k += 1
    t = slab(smooth([(0, -.26), (.18, -.18), (.25, .05), (.21, .32), (.10, .12), (0, .38), (-.10, .12), (-.21, .32), (-.25, .05), (-.18, -.18)], 4), .03, .02, at=(0, -.64, -.40), puff=.06); add(t, GOLD(.12)); tilt(26, 18)
def baklava():
    f = None; p = [(0, .86), (.80, 0), (0, -.86), (-.80, 0)]
    for i in range(7): 
        x, y, z = P((0, 0, -.42 + i * .13)); d2 = poly2(x, y, [(a * (1 - .012 * i), b * .92) for a, b in p]); a = d2 + .03; b = np.abs(z) - .058 + .02; add(np.minimum(np.maximum(a, b), 0) + np.sqrt(np.maximum(a, 0) ** 2 + np.maximum(b, 0) ** 2) - .02, mat('#F2B04A' if i % 2 else '#D8842A', .25, coat=.9, noise=('#B8601A', 6))) if i != 3 else add(np.minimum(np.maximum(a, b), 0) + np.sqrt(np.maximum(a, 0) ** 2 + np.maximum(b, 0) ** 2) - .02, mat('#7FB82A', .6, noise=('#4A7A14', 12)))
    r = np.random.RandomState(5); g = None
    for i in range(26): a, b = r.normal(0, .17), r.normal(0, .15); q = box((.05, .05, .045), .02, (a, b, .44 + .10 * math.exp(-(a * a + b * b) * 16)), rz=r.uniform(0, 90), rx=r.uniform(-30, 30)); g = q if g is None else U(g, q)
    add(g, mat('#8FD23A', .5, noise=('#4F8A1A', 10))); tilt(34, 20)
def bardak():
    prof = [(.30, -.80), (.38, -.76), (.42, -.50), (.27, .02), (.29, .30), (.42, .66), (.43, .70)]; add(D(lathe(prof), lathe([(.25, -.70), (.33, -.66), (.36, -.48), (.22, .02), (.24, .32), (.37, .68), (.39, .8)])), mat('#FFFFFF', .02, trans=1, ior=1.08, coat=.8)).visible_shadow = False
    add(lathe([(.24, -.69), (.325, -.65), (.355, -.48), (.215, .02), (.235, .32), (.315, .52)]), mat('#C8321A', .05, coat=1, trans=.25, emit=.35, bottom='#8A1208')); add(lathe([(.4, -1.0), (.78, -.90), (.84, -.84), (.78, -.83), (.5, -.90), (.3, -.86)]), mat('#FFFFFF', .12, coat=1, bottom='#E8E0D8')); add(U(torus(.80, .035, (0, 0, -.85), axis='z'), torus(.425, .022, (0, 0, .70), axis='z')), GOLD()); add(U(cap((.40, -.52, -.80), (.86, -.18, -.74), .028), ball((.12, .08, .04), (.36, -.55, -.80))), SILVER()); add(box((.10, .10, .08), .03, (-.46, -.40, -.78), rz=20), mat('#FFFFFF', .8)); tilt(16, 14)
def gul():
    pet = None
    for i in range(3): a = i * 2.1; q = ball((.13, .05, .16), (math.cos(a) * .08, -.74, .02 + math.sin(a) * .08), ry=math.degrees(a)); pet = q if pet is None else U(pet, q, k=.02)
    add(U(*[ball((.12, .045, .10), (math.cos(a) * .17, -.725, .02 + math.sin(a) * .17), ry=-math.degrees(a)) for a in np.linspace(0, 2 * math.pi, 6, endpoint=False)]), mat('#FF2F6A', .3, coat=.6)); add(ball((.09, .06, .09), (0, -.76, .02)), mat('#C40A3A', .3, coat=.6))
def cezve():
    c = COPPER(.14); add(D(lathe([(.46, -.80), (.52, -.72), (.50, -.4), (.34, .10), (.40, .34), (.44, .38)]), lathe([(.40, -.66), (.42, -.4), (.27, .10), (.33, .5)])), c); add(cyl(.31, .05, (0, 0, .20), e=.03), mat('#6A3A1A', .5, coat=.4, noise=('#3A1C0A', 9))); add(U(*[ball((.10, .10, .05), (math.cos(a) * .16, math.sin(a) * .16, .26)) for a in np.linspace(0, 6.28, 7)]), mat('#C08A54', .7)); add(tube([(.36, 0, .24), (.60, 0, .42), (1.16, 0, .74)], .07, .055), mat('#5A2E14', .35, coat=.8)); add(U(torus(.41, .03, (0, 0, .36), axis='z'), cyl(.09, .1, (.46, 0, .32), axis='x', e=.03)), GOLD()); add(slab([(-.44, .30), (-.62, .42), (-.40, .42)], .07, .03), c)
    x, y, z = P(); a = np.arctan2(y, x); r = np.sqrt(x * x + y * y); add(np.maximum(np.abs(z + .42) - .06 - .06 * np.abs(np.sin(a * 5)), np.abs(r - .505) - .03) * .7, GOLD()); tilt(16, 14); return {}
run(dict(s0=kutu, s1=baklava, s2=bardak, s3=lambda: lokum('#FF5F9A', '#E0246A', top=gul), s4=lambda: lokum('#A8DB4A', '#6AA81E', 14, '#3F7A14'), s5=lambda: lokum('#3FD8C0', '#129A8A', 8, '#E8FFF8'), s6=lambda: lokum('#FFD93B', '#F5A20A', 8, '#FFF3B0'), s7=lambda: lokum('#FFF6EE', '#FFE2CC', 16, '#FFFFFF'), s8=cezve), 'g10_')
