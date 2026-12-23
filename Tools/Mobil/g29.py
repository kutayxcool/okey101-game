import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
setup()
INK = lambda: mat('#101014', .06, coat=1)
def gezegen():
    b = ball(.66); k = Z * math.cos(.3) - X * math.sin(.3); s = np.sin(k * 11) * .06; add(I(b, s), mat('#FFC05A', .22, coat=1, bottom='#E0701A')); add(I(b, -s), mat('#FF8A3A', .22, coat=1, bottom='#B83A1A')); x, y, z = P((0, 0, 0), ry=-18, rx=-20); u = np.sqrt(x * x + y * y)
    add(np.maximum(np.abs(u - .93) - .10, np.abs(z) - .02) * .9, mat('#FFE8B0', .25, coat=1, bottom='#D88AE8')); add(np.maximum(np.abs(u - 1.12) - .055, np.abs(z) - .018) * .9, mat('#D88AFF', .25, coat=1)); tilt(0, 0)
def uzayli():
    m = mat('#7AE83A', .16, coat=1, sss=.25, bottom='#1E9A2A'); f = U(ball((.62, .46, .54), (0, 0, .10)), ball((.36, .34, .34), (0, -.04, -.30)), k=.14); f = U(f, mirror(U(cap((.26, 0, .54), (.44, 0, .88), .05), ball(.11, (.46, 0, .92)))), k=.03); add(f, m); add(U(ball((.50, .30, .28), (0, .06, -.86)),), mat('#3A4AE8', .3, coat=.8, bottom='#1A1A8A')); add(torus(.34, .06, (0, .02, -.62), axis='z'), GOLD())
    add(mirror(ball((.22, .12, .27), (.24, -.36, .14), ry=24)), mat('#0C0A1E', .03, coat=1)); add(mirror(ball((.06, .04, .08), (.20, -.475, .24), ry=24)), mat('#FFFFFF', .1, emit=1.2)); add(tube(curve([(-.14, -.38, -.34), (0, -.42, -.41), (.14, -.38, -.34)], 9), .026), mat('#0E5A1A', .3)); tilt(4, 10)
def kup():
    add(box((.66, .66, .66), .12), mat('#22D8FF', .04, coat=1, trans=.3, emit=.55, emit_color='#0AA8FF', bottom='#0A5AE8')); f = None
    for a in (-1, 1):
        for b in (-1, 1):
            for q in (cap((-.68, a * .68, b * .68), (.68, a * .68, b * .68), .085), cap((a * .68, -.68, b * .68), (a * .68, .68, b * .68), .085), cap((a * .68, b * .68, -.68), (a * .68, b * .68, .68), .085)): f = q if f is None else np.minimum(f, q)
    add(f, mat('#4A5470', .25, .7, coat=.6, bottom='#232A40')); bolt = [(.10, .46), (-.28, -.04), (-.04, -.04), (-.12, -.46), (.28, .08), (.04, .08)]; add(slab(bolt, .04, .03, at=(0, -.70, 0)), mat('#FFFFFF', .1, emit=1.6, emit_color='#D8FBFF')); add(U(*[ball(.13, (a * .68, b * .68, c * .68)) for a in (-1, 1) for b in (-1, 1) for c in (-1, 1)]), GOLD()); tilt(20, 38, 0)
def kristal(d, m, l):
    def f():
        import bmesh
        for (x_, y_, z0, h, r_, tx) in ((0, 0, -.72, 1.62, .27, 0), (-.40, .04, -.72, 1.10, .20, -20), (.40, .06, -.72, 1.20, .21, 18), (-.20, -.24, -.74, .72, .16, -9), (.26, -.26, -.74, .62, .15, 14)):
            bm = bmesh.new(); a_ = math.radians(tx)
            for q, t in ((.86, 0), (1, .12), (1, .74), (0.01, 1)):
                for i in range(6): a = 2 * math.pi * i / 6 + .3; px, py, pz = math.cos(a) * r_ * q, math.sin(a) * r_ * q, h * t; bm.verts.new((x_ + px * math.cos(a_) + pz * math.sin(a_), y_ + py, z0 + pz * math.cos(a_) - px * math.sin(a_)))
            bmesh.ops.convex_hull(bm, input=bm.verts); bmesh.ops.dissolve_limit(bm, angle_limit=.03, verts=bm.verts, edges=bm.edges); bm.normal_update(); me = bpy.data.meshes.new('k')
            for c in (d, m, l, '#FFFFFF'): me.materials.append(mat(c, .04, coat=1, trans=.25, ior=1.7, emit=.45, emit_color=m if c == '#FFFFFF' else c))
            for i, fc in enumerate(bm.faces): g = fc.normal.z * .7 - fc.normal.x * .8; fc.material_index = 3 if g > .78 else 2 if g > .3 else 1 if g > -.35 else 0; fc.smooth = False
            bm.to_mesh(me); bm.free(); o = bpy.data.objects.new('k', me); bpy.context.scene.collection.objects.link(o)
        n = .05 * np.sin(X * 9) * np.sin(Y * 8 + 1) * np.sin(Z * 9); add(U(ball((.72, .46, .22), (0, 0, -.78)), ball((.30, .3, .2), (-.40, -.16, -.72)), ball((.3, .3, .2), (.42, -.14, -.74)), k=.1) + n, mat('#5A5A78', .8, noise=('#2E2E48', 4))); tilt(8, 10)
    return f
def kizil():
    b = ball(.86); r = np.random.RandomState(5); cr = [np.array(v) / np.linalg.norm(v) * .90 for v in ((-.4, -1, .5), (.5, -1, .3), (.1, -1, -.35), (-.62, -1, -.2), (.2, -1, .85), (.75, -1, -.4), (-.15, -1, .15))]; rs = (.20, .26, .30, .15, .13, .14, .10)
    f = b
    for p, q in zip(cr, rs): f = D(U(f, torus(q * .95, .035, tuple(p * .96), axis='y', rz=math.degrees(math.atan2(p[0], -p[1])), rx=math.degrees(math.asin(p[2] / .9)) * -1) if False else ball((q * 1.16,) * 3, tuple(p * .90)) + .0 * f, k=.04), ball(q, tuple(p * 1.10)), k=.05)
    add(f, mat('#F0503A', .4, coat=.7, noise=('#A81E2A', 3))); tilt(4, 0)
def goktasi():
    r = np.random.RandomState(8); f = ball((.60, .54, .56), (-.22, 0, -.24)) + .07 * np.sin(X * 6 + 1) * np.sin(Y * 5) * np.sin(Z * 6 + 2); f = D(f, U(*[ball(q, p) for q, p in ((.20, (-.40, -.60, -.06)), (.16, (.10, -.56, -.36)), (.13, (-.50, -.48, -.56)), (.11, (-.08, -.60, .12)))]), k=.05); add(f, mat('#8A7A8E', .8, noise=('#4A3E58', 4))); fl = None
    for i, (a, b, q) in enumerate((((-.10, .12, .06), (.90, .20, 1.0), .34), ((.20, .10, -.20), (1.10, .14, .46), .24), ((-.36, .10, .20), (.36, .16, 1.10), .24), ((.06, -.10, .0), (.66, -.06, .66), .22))): t = cap(a, b, q, .02); fl = t if fl is None else U(fl, t, k=.06)
    add(fl, mat('#FF8A1E', .3, emit=1.3, emit_color='#FF5A0A')); add(U(cap((-.02, -.12, .06), (.60, -.10, .66), .20, .02), cap((.16, -.16, -.14), (.62, -.14, .22), .14, .02), k=.04), mat('#FFE04A', .3, emit=2, emit_color='#FFC81E')); tilt(0, 0)
def roket():
    w = mat('#FFFFFF', .12, coat=1, bottom='#C8D4F0'); add(lathe([(.02, 1.0), (.16, .82), (.30, .50), (.36, .12), (.33, -.26), (.24, -.52), (0, -.52)]), w); add(I(lathe([(.03, 1.02), (.17, .83), (.31, .50), (.37, .12), (.34, -.26)]) - .01, .46 - Z), candy('#FF3A44', '#C00E2A')); add(I(lathe([(.03, 1.02), (.17, .83), (.31, .50), (.37, .12), (.34, -.26), (.25, -.52)]) - .012, np.abs(Z + .30) - .05), candy('#FFB02B')); fin = lambda a: slab(smooth([(.26, -.06), (.62, -.40), (.66, -.84), (.24, -.50)], 4), .05, .04, rz=a)
    add(U(fin(0), fin(180), fin(-90)), candy('#FF3A44', '#C00E2A')); add(U(torus(.17, .05, (0, -.33, .16), axis='y'), cyl(.22, .07, (0, 0, -.58), e=.03)), SILVER()); add(ball((.15, .07, .15), (0, -.33, .16)), mat('#5AD0FF', .04, coat=1, bottom='#1A4AC0')); add(U(cap((0, 0, -.66), (0, 0, -1.14), .19, .02), cap((-.08, 0, -.66), (-.16, 0, -.94), .10, .02), cap((.08, 0, -.66), (.16, 0, -.94), .10, .02), k=.05), mat('#FF9A1E', .3, emit=1.6, emit_color='#FF6A0A')); add(cap((0, -.1, -.66), (0, -.12, -.92), .10, .02), mat('#FFF08A', .3, emit=2.4)); tilt(6, 20, 32)
def lazer(row, col):
    def f():
        d = mat('#4A5470', .22, .75, coat=.6, bottom='#1E2438'); add(U(cyl(.46, .16, axis='y', e=.06), torus(.46, .07, (0, -.10, 0), axis='y')), d); core = '#FF2A6A' if row and not col else '#2AE0FF' if col and not row else '#C84AFF'; add(ball((.30, .20, .30), (0, -.16, 0)), mat(core, .04, coat=1, emit=1.4, emit_color=core)); add(ball((.09, .05, .09), (-.08, -.34, .10)), mat('#FFFFFF', .1, emit=2)); add(U(*[ball(.045, (math.cos(a) * .46, -.17, math.sin(a) * .46)) for a in np.linspace(.39, 6.67, 8, endpoint=False)]), GOLD())
        for a in ([0, 180] if row else []) + ([90, 270] if col else []): add(U(cap((.44, 0, 0), (.74, 0, 0), .15, .12), torus(.13, .045, (.72, 0, 0), axis='x')) if False else slab([(.40, .17), (.66, .13), (.66, -.13), (.40, -.17)], .12, .05, ry=-a), d); add(slab([(.60, .17), (.70, .17), (.70, -.17), (.60, -.17)], .15, .04, ry=-a), GOLD()); add(slab([(.72, .10), (.98, .10), (.98, .20), (1.22, 0), (.98, -.20), (.98, -.10), (.72, -.10)], .05, .03, ry=-a), mat(core, .1, emit=2, emit_color=core))
        tilt(6, 0)
    return f
run(dict(s0=gezegen, s1=uzayli, s2=kup, s3=kristal('#0A3AC0', '#1E9AFF', '#8AE4FF'), s4=kizil, s5=kristal('#5A0AA8', '#B03AFF', '#ECB0FF'), s6=goktasi, s7=roket, s8=lazer(1, 0), s9=lazer(0, 1), s10=lazer(1, 1)), 'g29_')
