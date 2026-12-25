import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
setup()
def kesim(pts, c1, c2, deep=.5):
    x, y, z = P(); f = np.abs(y) - deep; p = np.array(pts); n = len(p)
    for i in range(n):
        a, b = p[i], p[(i + 1) % n]; e = b - a; q = np.array([e[1], -e[0]]); q /= np.linalg.norm(q); q = -q if q @ a < 0 else q; d = q @ a; g = x * q[0] + z * q[1] - d
        f = np.maximum(f, g); f = np.maximum(f, (g + np.abs(y) * .8 - .02) * .78); f = np.maximum(f, (g + .22 + (np.abs(y) - .28) * 1.9) * .46)
    o = add(f, mat(c1, .03, trans=.18, ior=1.8, coat=1, emit=.16, bottom=c2)); m = o.modifiers.new('b', 'EDGE_SPLIT'); m.split_angle = math.radians(22)
def elmas():
    x, y, z = P((0, 0, .1)); n = 8; f = z - .42
    for i in range(n):
        a = 2 * math.pi * i / n; u = x * math.cos(a) + y * math.sin(a); f = np.maximum(f, (u + (z - .12) * .95 - .98) * .72); f = np.maximum(f, (u - (z - .12) * .86 - .98) * .76)
        a += math.pi / n; u = x * math.cos(a) + y * math.sin(a); f = np.maximum(f, (u + (z - .12) * .62 - .985) * .84); f = np.maximum(f, (u - (z - .12) * 1.02 - .985) * .70)
    o = add(f, mat('#A8ECFF', .02, trans=.12, ior=2.1, coat=1, emit=.14, bottom='#2A9CF0')); m = o.modifiers.new('b', 'EDGE_SPLIT'); m.split_angle = math.radians(14); tilt(18, 11)
def harf(c, a, b):
    def f(): text(c, mat(a, .25, coat=.8, bottom=b), 'STENCIL.TTF', fit=(1.6, 1.6), depth=.14, bevel=.045, rim=mat('#5A4A44', .4, .7, bottom='#2E2422'), rim_width=.06); tilt(6, 14)
    return f
def dinamit():
    f = None
    for i, (a, b) in enumerate([(0, 0), (.36, .02), (-.36, .02), (.18, .32), (-.18, .32), (.18, -.30), (-.18, -.30)]): c = cyl(.19, .66, (a, b, -.12), e=.03); f = c if f is None else U(f, c)
    add(f, candy('#F23A2E', '#B0101A')); add(U(*[torus(.555, .06, (0, 0, z_), axis='z') for z_ in (.16, .04, -.40, -.52)]), mat('#3A2A22', .6)); fuse = tube([(0, -.05, .5), (.04, -.05, .78), (.24, -.05, .92), (.42, -.05, .86)], .035); add(fuse, mat('#E8DCC0', .7)); add(slab(star(8, .24, .10), .05, .03, at=(.50, -.06, .84), puff=.1), mat('#FFE46A', .3, emit=3)); add(box((.40, .05, .20), .03, (0, -.52, -.18)), mat('#FFF3D8', .5)); text('TNT', mat('#2A1A14', .5), 'STENCIL.TTF', fit=(.62, .24), depth=.02, bevel=.005, at=(0, -.60, -.18)); tilt(12, 18)
def kulce():
    def bar(at, ry=0): 
        x, y, z = P(at, rz=ry); t = (z + .19) / .38 * .10; a = np.abs(x) - .62 + t + .05; b = np.abs(y) - .30 + t + .05; c = np.abs(z) - .19 + .05; return np.sqrt(np.maximum(a, 0) ** 2 + np.maximum(b, 0) ** 2 + np.maximum(c, 0) ** 2) + np.minimum(np.maximum(a, np.maximum(b, c)), 0) - .05
    add(U(bar((-.40, .06, -.44)), bar((.88 - .0, .06, -.44)) if False else bar((.42, -.62, -.44), 0)), GOLD(.16)); add(bar((0, -.24, -.04), 18), GOLD(.12)); tilt(24, 30); return {}
def kulce2():
    def bar(at, rz=0):
        x, y, z = P(at, rz=rz); t = np.clip((z + .26) / .52, 0, 1) * .12; a = np.abs(x) - .50 + t + .04; b = np.abs(y) - .25 + t + .04; c = np.abs(z) - .26 + .04; return np.sqrt(np.maximum(a, 0) ** 2 + np.maximum(b, 0) ** 2 + np.maximum(c, 0) ** 2) + np.minimum(np.maximum(a, np.maximum(b, c)), 0) - .04
    add(bar((-.53, 0, -.53)), GOLD(.14)); add(bar((.53, 0, -.53)), GOLD(.14)); add(bar((0, 0, 0)), GOLD(.12)); g = None
    for a, b in ((-.53, -.53), (.53, -.53), (0, 0)): q = box((.22, .02, .055), .015, (a, -.215, b)); g = q if g is None else U(g, q)
    add(g, mat('#E08A10', .3, .9)); tilt(22, 20)
run(dict(s0=elmas, s1=lambda: (kesim(ngon(8, .95, 22.5), '#FF2B4A', '#A8001E'), tilt(10, 16))[1:0] or None, s2=lambda: (kesim([(-.52, .9), (.52, .9), (.8, .62), (.8, -.62), (.52, -.9), (-.52, -.9), (-.8, -.62), (-.8, .62)], '#24E070', '#04883A'), tilt(10, 16))[1:0] or None,
    s3=lambda: (kesim([(0, 1.02), (.62, .34), (.72, -.2), (.44, -.78), (0, -.98), (-.44, -.78), (-.72, -.2), (-.62, .34)], '#2B8BFF', '#0A32C0'), tilt(10, 16))[1:0] or None, s4=lambda: (kesim(ngon(6, .95, 0), '#B84BFF', '#5A0AC8'), tilt(10, 16))[1:0] or None,
    s5=harf('A', '#FF6A3A', '#C42A0A'), s6=harf('K', '#4FB2FF', '#1460C8'), s7=harf('Q', '#D06BFF', '#7A1CC8'), s8=harf('J', '#4CDB6A', '#128A3E'), s9=harf('10', '#FFC02B', '#D4760A'), s10=dinamit, s11=kulce2), 'g6_')
