exec(open(__import__('os').path.join(__import__('os').path.dirname(__import__('os').path.abspath(__file__)), 'bg.py'), encoding='utf-8').read())
AWAY = (0, -60, 0)
def deniz(m, z=-.7, h=.16, seed=1, y0=-9, y1=46, half=34):
    """Dalgalı su yüzeyi: yakına sık, uzağa seyrek ağ."""
    ys = y0 + (y1 - y0) * np.linspace(0, 1, 170) ** 1.7; xs = np.linspace(-half, half, 260); g = np.random.RandomState(seed); q = np.zeros((170, 260)); a, b = np.meshgrid(ys, xs, indexing='ij')
    for i in range(9): f = .5 * 1.42 ** i; t = g.uniform(-.7, .7) + math.pi / 2; q += np.sin((a * math.sin(t) + b * math.cos(t)) * f + g.uniform(0, 6)) / f ** .95 * .5
    v = np.stack([b, a, z + q * h], -1).reshape(-1, 3); i = np.arange(170 * 260).reshape(170, 260); f = np.stack([i[:-1, :-1], i[:-1, 1:], i[1:, 1:], i[1:, :-1]], -1).reshape(-1, 4)
    me = bpy.data.meshes.new('su'); me.from_pydata(v.tolist(), [], f.tolist()); me.shade_smooth(); me.materials.append(m); o = bpy.data.objects.new('su', me); S.collection.objects.link(o); return o
WATER = lambda a, b, r=.06: mat(a, r, coat=1, noise=(b, .5))
def rock(c='#6A6A78', d='#3E3E4C', n=2): return add(ball((1, .9, .8)) + .11 * np.sin(X * 5 + 1) * np.sin(Y * 4) * np.sin(Z * 5) + .05 * np.sin(X * 12) * np.sin(Z * 13 + Y * 9), flat(c, .9, noise=(d, n)))
def martı(at, s, rz=0): put(add(U(tube(curve([(-.9, 0, .30), (-.45, 0, .42), (0, 0, .05), (.45, 0, .42), (.9, 0, .30)], 18), .05, .05), ball((.13, .30, .10), (0, -.02, .02)), k=.05), flat('#FFFFFF', .6, emit=.2)), at, s, rz=rz)
def agac(c='#7A4A24'):
    """Palmiye: eğri gövde ve sarkan yapraklar (gövde, yaprak)."""
    t = add(U(*[ball((.10 - .03 * i / 14,) * 2 + (.10,), (.30 * (i / 14) ** 2, 0, -1.2 + 2.1 * i / 14)) for i in range(15)], k=.01), flat(c, .8)); y = None
    for a in np.linspace(0, 2 * math.pi, 9, endpoint=False):
        q = curve([(0, 0, 0), (.45 * math.cos(a), .45 * math.sin(a), .22), (.85 * math.cos(a), .85 * math.sin(a), .0), (1.05 * math.cos(a), 1.05 * math.sin(a), -.42)], 12); n = np.array([-math.sin(a), math.cos(a), 0]); f = None
        for i in range(11): w = .15 * math.sin(math.pi * (i + 1) / 12.5) + .02; p = np.array(q[i + 1]); g = cap(tuple(p - n * w - np.array([0, 0, w * .5])), tuple(p + n * w - np.array([0, 0, w * .5])), .035); f = g if f is None else np.minimum(f, g)
        f = np.minimum(f, tube(q, .03, .01)); y = f if y is None else np.minimum(y, f)
    return t, add(y, flat('#3FA84A', .5, coat=.3, bottom='#1E6A34'))
def mesale(at, s=1, col='#FF9A3A', p=140):
    put(add(cap((0, 0, -1.2), (0, 0, .2), .07), flat('#5A3418', .8)), at, s); put(add(ball((.17, .17, .30), (0, 0, .42)), mat('#FFD24A', .3, emit=9, emit_color=col)), at, s); lamp((at[0], at[1] - .4, at[2] + .7 * s), p, col, .3)
def acik():
    sky('#FFD9A0', '#7AC8F8', '#1E6AD0', .95, (.46, .56, .86)); sun((52, 0, 28), 3, '#FFE8C8'); eye((0, -9, 2.0), (0, 0, 2.2)); deniz(WATER('#1E8AD8', '#0A4A98'), h=.17); r = rock('#7A7A88', '#4A4A5A')
    for x, y, s in [(8.2, 7, 2.6), (6.6, 6.2, 1.4), (10.4, 6, 1.8), (-13, 24, 2.4), (-15.4, 25, 1.7)]: copy(r, (x, y, -.7), (s, s, s * .62), rz=x * 31)
    r.location = AWAY; h = 0
    for i, c in enumerate(('#FFFFFF', '#E8303A', '#FFFFFF', '#E8303A', '#FFFFFF')): q = lathe([(.50 - .045 * i, -.42), (.50 - .045 * (i + 1), .42)]); put(add(q, flat(c, .5, coat=.4)), (8.4, 7, 1.2 + i * 1.0), 1.22)
    put(add(U(cyl(.52, .06), torus(.50, .04, (0, 0, .16), axis='z')), flat('#2A3450', .4)), (8.4, 7, 5.9), 1.2); put(add(cyl(.26, .34), mat('#FFF2B0', .3, emit=9, emit_color='#FFE080')), (8.4, 7, 6.4), 1.2); put(add(U(lathe([(.42, -.2), (.02, .34)]), ball(.08, (0, 0, .38))), candy('#E8303A')), (8.4, 7, 7.1), 1.2)
    for x, y, s, c, rz in ((-6.6, 5, 1.7, '#E84A3A', 14), (-12, 15, 1.6, '#2AA86A', -12), (3, 26, 1.6, '#FFFFFF', 8)):
        a, b, z = P(); half = .32 * np.clip(1 - np.clip(-a - .1, 0, 2) ** 2 / 1.1, 0, 1); hull = np.maximum(np.maximum(np.abs(b) - half * (1.2 + .5 * z), z - .06 - .22 * np.clip(-a - .1, 0, 1)) * .8, np.maximum(-(z + .52), np.abs(a) - .98)); put(add(hull, flat(c, .4, coat=.5)), (x, y, .1), s, rz=rz); put(add(U(box((.26, .20, .22), .05, (.22, 0, .22))), flat('#FFFFFF', .4, coat=.4)), (x, y, .1), s, rz=rz); put(add(U(box((.29, .23, .04), .02, (.22, 0, .47)), cap((-.2, 0, 0), (-.2, 0, .98), .03), cap((-.2, 0, .9), (-.86, 0, .16), .012), cap((-.2, 0, .9), (.80, 0, .10), .012)), flat('#FFB02B', .5)), (x, y, .1), s, rz=rz)
    hills(flat('#6AA8C8', .8), 44, 6, 4.4, -1.6, 34, 5, .5); c = cloud(flat('#FFFFFF', .9, sss=.3, emit=.3), 9)
    for i, (x, y, z, s) in enumerate([(-12, 34, 12, 3.4), (4, 38, 15, 4), (17, 36, 11, 3), (-2, 30, 8, 1.8), (-20, 36, 9, 2.8)]): copy(c, (x, y, z), (s * 1.6, s, s), rz=i * 50)
    c.location = AWAY
    for a in (((-4.2, 6, 5.4), .5, 10), ((-2.6, 9, 6.2), .5, -14), ((3.6, 8, 6.0), .5, 20), ((-7.8, 9, 6.8), .5, 0)): martı(*a)
def koy():
    sky('#FF9A5A', '#7A4AA8', '#1A1A58', .75, (.44, .56, .80)); sun((62, 0, -40), 1.8, '#FFB08A'); eye((0, -9, 1.9), (0, 0, 2.2)); deniz(WATER('#1E7A9A', '#0A3458'), z=-.85, h=.10); put(add(ball(1), mat('#FFE8B8', .5, emit=6)), (-3, 60, 13), 3.4)
    sand = flat('#D8A868', .9, noise=('#B07E44', 3)); b = add(ball(1.2), sand)
    for x, y, sx, sy, sz in ((-9, -1, 5, 6, .9), (9.6, 0, 5, 7, .95), (0, -9, 9, 2.4, .5)): copy(b, (x, y, -1.05), (sx, sy, sz))
    b.location = AWAY; t, l = agac()
    for x, y, z, s, rz in ((-6.0, .5, 2.5, 2.3, 0), (-8.4, 3, 3.0, 2.8, 40), (6.6, 1.2, 2.6, 2.4, 180), (8.8, 4, 3.1, 2.9, 150), (-4.9, 4.4, 1.9, 1.8, 10)): copy(t, (x, y, z), s, rz=rz); a = math.radians(rz); copy(l, (x + .30 * s * math.cos(a), y + .30 * s * math.sin(a), z + .90 * s), s, rz=rz * 1.7)
    t.location = l.location = AWAY
    sk = D(U(ball((.80, .66, .72), (0, 0, .24)), ball((.48, .5, .42), (0, -.08, -.46)), k=.14), U(mirror(ball((.24, .5, .26), (.32, -.5, .14))), ball((.09, .4, .14), (0, -.56, -.20)), mirror(box((.05, .4, .16), .03, (.12, -.5, -.66)))), k=.05) + .03 * np.sin(X * 9) * np.sin(Y * 8) * np.sin(Z * 10); put(add(sk, flat('#8A8094', .9, noise=('#544C62', 2))), (8.2, 13, 2.0), 3.6, rz=-14); lamp((7.4, 10.6, 2.4), 260, '#6AFFB0', .4)
    wd = flat('#5A3018', .8, noise=('#34180A', 4)); x, y, z = P(); half = .34 * np.clip(1 - np.clip(-x - .2, 0, 1) ** 2 / .7, 0, 1); sh = .30 * np.clip(np.abs(x) - .1, 0, 1) ** 1.8 + .20 * (x > .52); put(add(np.maximum(np.maximum(np.abs(y) - half * (1.1 + .4 * z), z + .3 - sh) * .75, np.maximum(-(z + .90), np.abs(x) - .95)), wd), (-4.4, 16, 1.6), 2.9, rz=16)
    put(add(U(cap((-.36, 0, -.4), (-.36, 0, .95), .03), cap((.14, 0, -.4), (.14, 0, 1.2), .035), cap((.58, 0, -.4), (.58, 0, .8), .03)), wd), (-4.4, 16, 2.6), 2.9, rz=16); put(add(U(*[slab([(-w * .9, h), (w * .9, h), (w, -h), (-w, -h)], .03, .03, at=(a, -.08, c), puff=.4) for a, c, w, h in ((-.38, .34, .24, .26), (.12, .24, .30, .28), (.12, .76, .22, .18), (.56, .30, .19, .22))]), flat('#E8D8C0', .8)), (-4.4, 16, 2.7), 2.9, rz=16)
    br = add(U(lathe([(.42, -.6), (.54, 0), (.42, .6)]), torus(.49, .035, (0, 0, .33), axis='z'), torus(.49, .035, (0, 0, -.33), axis='z')), flat('#8A5226', .7, noise=('#54300F', 4))); 
    for x_, y_, s in ((-4.3, -1.6, .85), (-5.2, -1.1, .95), (5.3, -1.4, .9)): copy(br, (x_, y_, s * .6 - .55), s)
    br.location = AWAY; mesale((-3.5, .2, 1.0), 1.1); mesale((3.9, 0, 1.0), 1.1); st = add(ball(.05), mat('#FFFFFF', .5, emit=6)); [copy(st, (R.uniform(-34, 34), 58, R.uniform(16, 36)), R.uniform(.8, 2.4)) for _ in range(60)]; st.location = AWAY
def fiyort():
    sky('#8AD8E8', '#2A6A9A', '#0A1440', .75, (.42, .54, .80)); sun((55, 0, 34), 2.2, '#D8ECFF'); eye((0, -9, 1.9), (0, 0, 2.5)); deniz(WATER('#1A5A80', '#0A2C4C'), z=-.9, h=.09); x, y, z = P()
    r = np.sqrt(x * x + y * y); a = np.arctan2(y, x); n = .16 * np.sin(a * 5 + z * 3) + .09 * np.sin(a * 11 + z * 7 + 1) + .05 * np.sin(z * 19 + a * 3); f = np.maximum((r + (z - 1.1) * .62 + n * (1.2 - z) * .5) * .6, -z - 1.1); s = z - (.18 + .22 * np.sin(a * 7) + .10 * np.sin(a * 13)); m1 = add(I(f, -s), flat('#F4FAFF', .6, sss=.2)); m2 = add(I(f, s), flat('#4A5A78', .9, noise=('#28324C', 3)))
    for px, py, sc in ((-18, 32, 7), (-9, 40, 7.6), (2, 44, 6.4), (11, 40, 8), (21, 34, 7), (-26, 28, 6.5), (28, 30, 6)):
        for q in (m1, m2): copy(q, (px, py, sc * .95 - 1.4), (sc * 1.05, sc, sc), rz=px * 40)
    m1.location = m2.location = AWAY
    for i, (cx, h, c) in enumerate(((-16, 30, '#3AFFB0'), (-2, 34, '#5AE8FF'), (13, 31, '#8A7AFF'))):
        xs = np.linspace(-46, 46, 60); v = []; [v.extend([(cx + u, 70 + 3 * math.sin(u * .5 + i), h + 3 * math.sin(u * .35 + i * 2) - 8), (cx + u, 70 + 3 * math.sin(u * .5 + i), h + 3 * math.sin(u * .35 + i * 2) + 5)]) for u in xs]; me = bpy.data.meshes.new('kutup'); me.from_pydata(v, [], [(2 * k, 2 * k + 2, 2 * k + 3, 2 * k + 1) for k in range(59)]); mt = bpy.data.materials.new('k'); mt.use_nodes = True; nt_ = mt.node_tree; nt_.nodes.clear(); o_ = nt_.nodes.new('ShaderNodeOutputMaterial'); mx = nt_.nodes.new('ShaderNodeMixShader'); tr = nt_.nodes.new('ShaderNodeBsdfTransparent'); em = nt_.nodes.new('ShaderNodeEmission'); em.inputs[0].default_value = lin(c); em.inputs[1].default_value = 1.5; ge = nt_.nodes.new('ShaderNodeTexCoord'); sp = nt_.nodes.new('ShaderNodeSeparateXYZ'); cr = nt_.nodes.new('ShaderNodeValToRGB'); nt_.links.new(ge.outputs['Generated'], sp.inputs[0]); nt_.links.new(sp.outputs['Z'], cr.inputs[0]); e = cr.color_ramp.elements; e[0].color = (0, 0, 0, 1); e[1].color = (0, 0, 0, 1); q = e.new(.35); q.color = (.30, .30, .30, 1); nt_.links.new(cr.outputs[0], mx.inputs[0]); nt_.links.new(tr.outputs[0], mx.inputs[1]); nt_.links.new(em.outputs[0], mx.inputs[2]); nt_.links.new(mx.outputs[0], o_.inputs[0]); me.materials.append(mt); o = bpy.data.objects.new('kutup', me); S.collection.objects.link(o)
    sn = flat('#EAF4FF', .8, sss=.2); b = add(ball(1.2), sn); [copy(b, (sx * 8.6, 1.5, -1.0), (4.2, 6, .75)) for sx in (1, -1)]; b.location = AWAY; wd = flat('#7A4A28', .8, noise=('#4A2810', 4))
    for sx, py in ((-1, 7.6), (1, 8.4)): put(add(np.maximum(np.maximum(np.abs(X) + Z * .85 - .92, np.abs(Y) - 1.0), -Z - .6), wd), (sx * 7.6, py, 1.2), (2.1, 2.2, 2.3)); put(add(np.maximum(np.maximum(np.abs(np.abs(X) + Z * .85 - 1.0) - .07, np.abs(Y) - 1.12), -Z - .30), sn), (sx * 7.6, py, 1.2), (2.1, 2.2, 2.3)); put(add(box((.24, .04, .42), .03), mat('#FFC060', .4, emit=3.2, emit_color='#FF9A3A')), (sx * 7.6, py - 2.24, .75), 1.5); lamp((sx * 6.6, py - 3.2, 1.2), 170, '#FFA050', .4); put(add(mirror(tube(curve([(.05, 0, .75), (.22, 0, 1.1), (.10, 0, 1.28)], 8), .06, .02)), GOLD(.3)), (sx * 7.6, py - 2.3, 1.2), (2.1, 2.2, 2.3))
    d = add(U(tube(curve([(.5, 0, -1.2), (.10, 0, -.3), (.16, 0, .45), (-.20, 0, .78)], 24), .20, .13), slab(smooth([(-.62, .74), (-.18, 1.06), (.08, .84), (-.14, .60), (-.50, .60)], 5), .12, .06), mirror(ball(.05, (.0, 0, 0))) * 0 + 9, *[slab([(.18 + .06 * math.sin(i), -.7 + .25 * i), (.46, -.52 + .25 * i), (.22, -.48 + .25 * i)], .03, .02) for i in range(6)], k=.03), wd); put(d, (-4.6, .8, 1.4), 1.9, rz=-10); put(add(U(ball(.07, (-.24, -.16, .86)),), mat('#FF4A2A', .3, emit=4)), (-4.6, .8, 1.4), 1.9, rz=-10)
    for sx in (-1, 1): mesale((sx * 3.7, -.6, .7), .9)
    st = add(ball(.05), mat('#FFFFFF', .5, emit=6)); [copy(st, (R.uniform(-44, 44), 72, R.uniform(20, 44)), R.uniform(.8, 2.4)) for _ in range(70)]; st.location = AWAY; fl = add(ball(.5), flat('#FFFFFF', .8, emit=.8)); [copy(fl, (R.uniform(-9, 9), R.uniform(-4, 10), R.uniform(-.5, 7)), R.uniform(.03, .08)) for _ in range(90)]; fl.location = AWAY
def bozkir():
    sky('#FFC060', '#FF8A5A', '#5A4AA8', 1.0, (.44, .56, .86)); sun((68, 0, -28), 3.6, '#FFC080'); eye((0, -9, 1.7), (0, 0, 2.3)); plane(flat('#D8983A', .9, noise=('#A8681E', 1.2)), -.7); put(add(ball(1), mat('#FFF0B8', .5, emit=6)), (5, 62, 9), 5); hills(flat('#B0583E', .9, noise=('#7E3630', 2)), 40, 6, 5, -2, 30, 3, .6); hills(flat('#C88A3A', .9), 22, 6, 3.2, -1.7, 20, 6, .4)
    ms = flat('#C8583A', .8, noise=('#8E3426', 3)); me = add(np.maximum(cyl(.8, .8, e=.06) + .05 * np.sin(np.arctan2(Y, X) * 7) + .02 * np.sin(Z * 22) + Z * .10, -Z - .9), ms); [copy(me, (x, y, s * .52 - .8), (s * 1.1, s, s * .7), rz=x * 20) for x, y, s in ((-13, 30, 7), (-6, 36, 4.6), (15, 31, 7.5))]; me.location = AWAY
    gr = None; g = random.Random(4)
    for i in range(26): a = g.uniform(0, 6.28); r = g.uniform(0, .34); h = g.uniform(.6, 1.5); q = tube([(r * math.cos(a), r * math.sin(a), -1.1), (r * 1.4 * math.cos(a), r * 1.4 * math.sin(a), -1.1 + h * .6), (r * 2.4 * math.cos(a) + .06, r * 2.4 * math.sin(a), -1.1 + h)], .045, .008); gr = q if gr is None else np.minimum(gr, q)
    ms = [flat(c, .7, bottom=d) for c, d in (('#FFD060', '#A86A1A'), ('#F0B040', '#8A5010'), ('#FFE08A', '#B87A2A'))]; go = [add(gr, m) for m in ms]
    for i in range(190): s = 1 if i % 2 else -1; y = g.uniform(-4.5, 16); x = s * g.uniform(2.9 + max(0, y) * .10, 10 + max(0, y) * .3); k = g.uniform(.6, 1.15); copy(go[i % 3], (x, y, k * 1.1 - .75), (k, k, k * g.uniform(.8, 1.3)), rz=g.uniform(0, 360))
    for o in go: o.location = AWAY
    bz = add(U(ball((.62, .30, .40), (.10, 0, .05)), ball((.40, .32, .46), (-.36, 0, .18)), ball((.22, .2, .26), (-.82, 0, -.04)), *[cap((x, y, -.2), (x, y, -.80), .09, .06) for x in (-.40, .52) for y in (-.14, .14)], tube(curve([(.68, 0, .16), (.86, 0, -.02), (.84, 0, -.32)], 8), .035, .04), k=.10), flat('#4A2414', .9)); [copy(bz, (x, y, s * .8 - .72), s, rz=rz) for x, y, s, rz in ((-4.8, 11, 1.2, 8), (-7.4, 14, 1.3, -10), (-2.6, 17, 1.2, 14), (6.0, 12, 1.25, 176), (8.2, 16, 1.3, 190), (3.4, 20, 1.2, 172))]; bz.location = AWAY
    c = cloud(flat('#FFD8B0', .9, emit=.25), 8); [copy(c, (x, y, z), (s * 2.2, s, s * .55)) for x, y, z, s in ((-14, 46, 15, 4), (6, 50, 20, 4.4), (20, 46, 14, 3.4))]; c.location = AWAY
def uzay():
    sky('#1A0E3A', '#0E0828', '#05030F', .9, (.46, .60, .9)); sun((48, 0, 40), 3.2, '#D8E0FF'); eye((0, -9, 1.9), (0, 0, 2.6)); g = np.random.RandomState(6); n = 150; ys = np.linspace(-9, 34, n); xs = np.linspace(-26, 26, n); a, b = np.meshgrid(ys, xs, indexing='ij'); q = .16 * np.sin(a * .7 + 1) * np.sin(b * .6) + .06 * np.sin(a * 2.1) * np.sin(b * 1.9 + 2)
    for _ in range(46): cy, cx, r = g.uniform(-6, 30), g.uniform(-18, 18), g.uniform(.5, 2.4); d = np.hypot(a - cy, b - cx) / r; q += r * .30 * (np.where(d < 1, d ** 2 - 1, 0) * .7 + .45 * np.exp(-((d - 1.02) / .16) ** 2))
    v = np.stack([b, a, q - .75], -1).reshape(-1, 3); i = np.arange(n * n).reshape(n, n); f = np.stack([i[:-1, :-1], i[:-1, 1:], i[1:, 1:], i[1:, :-1]], -1).reshape(-1, 4); me = bpy.data.meshes.new('ay'); me.from_pydata(v.tolist(), [], f.tolist()); me.shade_smooth(); me.materials.append(flat('#7A6AA8', .9, noise=('#4A3C78', 1.4))); o = bpy.data.objects.new('ay', me); S.collection.objects.link(o)
    s = np.sin((Z * math.cos(.3) - X * math.sin(.3)) * 10 + .6 * np.sin(X * 4)) * .06; put(add(I(ball(1.0), s), flat('#FFB05A', .5, coat=.3)), (-15, 52, 20), 8); put(add(I(ball(1.0), -s), flat('#F0703A', .5, coat=.3)), (-15, 52, 20), 8); u = np.sqrt(X * X + Y * Y); put(add(np.maximum(np.abs(u - 1.05) - .22, np.abs(Z) - .02) * .8, flat('#FFE0B0', .5, emit=.12)), (-15, 52, 20), 12.4, ry=20, rx=20)
    put(add(ball(1), flat('#3A9AE8', .4, coat=.6, noise=('#3AC87A', 2))), (16, 50, 22), 4.4); put(add(ball(1), flat('#D86AC8', .6, noise=('#8A3A9A', 3))), (6, 56, 30), 2.2); st = add(ball(.05), mat('#FFFFFF', .5, emit=8)); [copy(st, (R.uniform(-50, 50), 66, R.uniform(-2, 48)), R.uniform(.8, 3.2)) for _ in range(260)]; st.location = AWAY
    cr = add(np.maximum.reduce([np.maximum(np.abs(X * math.cos(t) + Y * math.sin(t)) - .26, (np.abs(X * math.cos(t) + Y * math.sin(t)) * 1.3 + Z - 1.0) * .6) for t in (0, 1.05, 2.1)] + [-.9 - Z]), gem('#4FD8FF')); cr.data.shade_flat()
    for x, y, rr in sides(24, 3.6, 8.2, -1, 13, 5):
        c = rr.choice(['#2FD8FF', '#C85AFF', '#FF5AB0', '#5AFFB0']); sc = rr.uniform(.5, 1.2); m = mat(c, .05, trans=.3, ior=1.6, coat=1, emit=1.3)
        for k in range(3): copy(cr, (x + rr.uniform(-.4, .4), y + rr.uniform(-.3, .3), sc * .5 - .6), (sc * rr.uniform(.5, .9),) * 2 + (sc * rr.uniform(.7, 1.3),), ry=rr.uniform(-32, 32), rx=rr.uniform(-20, 20), m=m)
        if rr.random() < .35: lamp((x * .9, y - .5, .6), 60, c, .5)
    cr.location = AWAY; me_ = mat('#C8D0E0', .3, .7, bottom='#6A7490'); ye = flat('#FFB02B', .4, coat=.5)
    for sx, py, k in ((-1, 5, 1.5), (1, 7, 1.7)):
        put(add(U(cyl(.52, .30, (0, 0, .30), e=.08), mirror(U(cap((.42, 0, .10), (.90, -.1, -.85), .06), ball((.16, .16, .05), (.92, -.1, -.88)))), cap((0, .4, .1), (0, .9, -.85), .06), k=.02), me_), (sx * 7, py, 1.0 * k - .6), k); put(add(U(ball((.42, .42, .32), (0, 0, .64)), box((.54, .54, .06), .03, (0, 0, .30))), ye), (sx * 7, py, 1.0 * k - .6), k); put(add(U(*[ball((.12, .06, .12), (x, -.50, .32)) for x in (-.22, .22)]), mat('#8AF0FF', .1, emit=3)), (sx * 7, py, 1.0 * k - .6), k); put(add(U(cap((0, 0, .9), (0, 0, 1.25), .025), ball(.07, (0, 0, 1.25))), mat('#FF4A5A', .3, emit=3)), (sx * 7, py, 1.0 * k - .6), k); lamp((sx * 6.4, py - 2, 2), 120, '#8AE8FF', .4)
def ejder():
    sky('#FFE0C0', '#A8E0C8', '#4AA8A0', .95, (.44, .56, .84)); sun((48, 0, 32), 2.6, '#FFF0D8'); eye((0, -9, 1.8), (0, 0, 2.4)); plane(WATER('#3AA898', '#1E7A78', .03), -.8); x, y, z = P(); r = np.sqrt(x * x + y * y); a = np.arctan2(y, x); f = np.maximum(r - .34 - .10 * np.sin(z * 3 + 1) - .06 * np.sin(a * 3 + z * 4) + np.clip(z - .6, 0, 1) ** 2 * 1.4, -z - 1.2) * .8
    for m, y0, k in ((flat('#8AC8B8', .9), 46, 1.5), (flat('#5AA890', .9), 32, 1.1)):
        q = add(f, m); [copy(q, (cx, y0 + R.uniform(-3, 3), s * k * 3.6 - 1), (s * k * 4.6, s * k * 4, s * k * 3.8), rz=cx * 30) for cx, s in ((-24, 1.2), (-15, 1.7), (-8, 1.1), (9, 1.3), (16, 1.9), (25, 1.3))]; q.location = AWAY
    red = flat('#C8242A', .35, coat=.7); gr = flat('#1E7A5A', .4, coat=.6); go = GOLD(.25); roof = None
    prof = [(-1.25, .10), (-1.1, .02), (-.8, .0), (.8, .0), (1.1, .02), (1.25, .10), (.86, .16), (.62, .36), (-.62, .36), (-.86, .16)]
    for px, py, k in ((-7.2, 3, 1.25), (7.2, 3, 1.25)):
        for sx in (-1, 1): put(add(cyl(.17, 1.25), red), (px + sx * 1.5 * k, py, 1.2 * k), (k, k, 1.6 * k)); put(add(cyl(.24, .10), go), (px + sx * 1.5 * k, py, -.55), k)
        for zz, w in ((3.4, 1.9), (4.6, 1.35)): put(add(slab(prof, .5, .04), gr), (px, py, zz * k), (w * k, 1.2 * k, 1.5 * k)); put(add(slab([(-1.2, .0), (-1.2, -.08), (1.2, -.08), (1.2, .0)], .52, .03), go), (px, py, zz * k), (w * k * .92, 1.2 * k, 1.5 * k)); put(add(box((.95, .22, .16), .03), red), (px, py, (zz - .32) * k), (w * k, k, k))
        put(add(box((.42, .05, .24), .03), go), (px, py - .55 * k, 3.02 * k), k)
    ln = add(ball((.5, .5, .42)) + .02 * np.cos(np.arctan2(Y, X) * 14), mat('#FF3A2A', .4, emit=1.5, emit_color='#FF4A1E')); lc = add(U(cyl(.24, .05, (0, 0, .42)), cyl(.24, .05, (0, 0, -.42)), cap((0, 0, .4), (0, 0, 1.2), .012), cap((0, 0, -.45), (0, 0, -.95), .06, .02)), go)
    for x_, y_, z_, s in ((-4.5, 1, 4.8, .85), (4.5, 1, 4.8, .85), (-5.6, -1, 4.0, .8), (5.6, -1, 4.0, .8), (-3.2, 5, 6.2, .9), (3.2, 5, 6.2, .9)): copy(ln, (x_, y_, z_), s); copy(lc, (x_, y_, z_), s); lamp((x_, y_ - .7, z_ - .3), 60, '#FF8A4A', .4)
    ln.location = lc.location = AWAY; pad = add(D(cyl(1, .03), slab([(0, 0), (.4, -1.4), (-.1, -1.4)], 3, .02) if False else np.maximum(np.abs(np.arctan2(X, -Y)) - .22, -1) * 1.0), flat('#3AA85A', .4, coat=.6)); pe = None
    for i in range(12): t = i * .5236; q = ball((.14, .10, .34), (.28 * math.cos(t), .28 * math.sin(t), .12)); pe = q if pe is None else np.minimum(pe, q)
    lo = add(pe, flat('#FF9AC8', .4, coat=.4, sss=.2, bottom='#FFFFFF')); g = random.Random(3)
    for i in range(18): s = 1 if i % 2 else -1; px, py, k = s * g.uniform(2.4, 7), g.uniform(-4, 6), g.uniform(.4, .75); copy(pad, (px, py, -.78), (k, k, 1), rz=g.uniform(0, 360)); 
    for px, py, k in ((-3.6, -2.4, .8), (3.9, -1.8, .9), (-4.6, 1.5, .7), (5, 2.5, .8)): copy(pad, (px, py, -.77), (k, k, 1)); copy(lo, (px, py, -.55), k)
    pad.location = lo.location = AWAY; c = cloud(flat('#FFFFFF', .9, sss=.3, emit=.35), 8); [copy(c, (x_, y_, z_), (s * 2.4, s, s * .5)) for x_, y_, z_, s in ((-10, 24, 2.2, 2.4), (6, 27, 3.4, 2.8), (16, 24, 2, 2.4), (-18, 34, 9, 3), (4, 40, 13, 3))]; c.location = AWAY
def tezgah():
    sky('#3A1A5A', '#5A2A6A', '#1A0E3A', .6, (.42, .54, .8)); eye((0, -9, 2.5), (0, 0, 1.9)); sun((44, 0, 24), 1.4, '#FFD8B0'); wd = flat('#A8642E', .45, coat=.5, noise=('#6E3A14', 2)); put(add(box((1.2, .8, .08), .03) + .004 * (np.abs(np.sin(Y * 12)) < .08), wd), (0, -1.6, -.2), (9, 5, 3)); put(add(box((1.2, .04, 1.0), .02) + .01 * (np.abs(np.sin(X * 12)) < .1), flat('#6E3A14', .7)), (0, 6, .4), (9, 1, 2))
    a = flat('#E8303A', .7, sss=.1); b = flat('#FFF0D8', .7, sss=.1)
    for i in range(-9, 10): m = a if i % 2 else b; put(add(slab(smooth([(-.5, .9), (.5, .9), (.5, -.5), (.30, -.86), (0, -1.0), (-.30, -.86), (-.5, -.5)], 4), .05, .04, puff=.06), m), (i * 1.05, 1.5, 5.15), (1.06, 1, .9)); put(add(box((.5, 1.1, .03), .01), m), (i * 1.05, 3.4, 6.45), (1.06, 2.2, 1), rx=-24)
    for sx in (-1, 1): put(add(cyl(.11, 1.25), flat('#8A4A1E', .5, coat=.4)), (sx * 7.4, 1.4, 3), (1.4, 1.4, 3.4))
    bl = add(ball(.16), mat('#FFE0A0', .3, emit=10, emit_color='#FFC060'))
    for i in range(23): u = (i - 11) / 11; copy(bl, (u * 8.4, .8, 4.0 + .5 * (u * 3 % 1 - .5) ** 2 * 4), 1)
    bl.location = AWAY; [lamp((x, -.2, 4.2), 210, '#FFC880', .5) for x in (-6, -2, 2, 6)]; ay = [candy('#FF6A8A'), candy('#5AC8FF'), candy('#FFD24A'), candy('#8AE85A'), candy('#C88AFF')]
    br = add(U(ball((.55, .42, .52), (0, 0, -.2)), ball((.36, .34, .34), (0, -.06, .42)), mirror(ball(.14, (.28, 0, .72))), mirror(ball((.18, .16, .26), (.5, -.1, -.16))), mirror(ball((.2, .28, .18), (.3, -.26, -.62))), k=.05), candy('#D8904A')); fc = add(U(ball((.17, .10, .13), (0, -.36, .34))), flat('#FFF0D8')); ey = add(U(mirror(ball(.045, (.13, -.38, .52))), ball((.05, .03, .04), (0, -.46, .38))), DARK()); g = random.Random(2)
    for i in range(12):
        x = (i - 5.5) * 1.42; k = .82; m = ay[i % 5]
        for q in (br, fc, ey): copy(q, (x, 5.2, 2.55 + .62), k, m=m if q is br else None)
    put(add(box((1.2, .3, .05), .02), wd), (0, 5.2, 2.55), (8.6, 2, 1.4))
    for q in (br, fc, ey): q.location = AWAY
    st = add(ball(.05), mat('#FFFFFF', .5, emit=6)); [copy(st, (R.uniform(-30, 30), 50, R.uniform(8, 30)), R.uniform(.8, 2.4)) for _ in range(40)]; st.location = AWAY
def hipodrom():
    sky('#D8F0FF', '#8AC8FF', '#3A8AE8', 1.0, (.44, .54, .84)); sun((46, 0, 34), 3.2, '#FFF4E0'); eye((0, -9, 2.2), (0, 0, 2.0)); plane(flat('#5AB04A', .9, noise=('#3E8A34', 1)), -.7); put(add(box((1.2, .8, .03), .01), flat('#C88A54', .9, noise=('#A06A3A', 3))), (0, .5, -.7), (30, 6.2, 1)); w = flat('#FFFFFF', .4, coat=.5)
    for y in (-4.7, 5.8): put(add(cap((-1.2, 0, 0), (1.2, 0, 0), .045), w), (0, y, .3), (26, 1.6, 1.6)); [put(add(cap((0, 0, -.6), (0, 0, .3), .05), w), (x * 1.9, y, .1), 1.2) for x in range(-9, 10)]
    stand = flat('#E8ECF4', .5, coat=.2); put(add(slab([(-1, -1), (1, -1), (1, .7), (-1, -.7)], 1.0, .02), stand), (0, 17, 2.1), (3.6, 24, 3), rz=90); hd = add(U(ball(.32, (0, 0, .45)), ball((.42, .3, .5), (0, 0, -.2)), k=.05), flat('#FFFFFF')); ms = [flat(c, .8) for c in ('#E23A3F', '#FFFFFF', '#2A4A8A', '#FFC72B', '#E8A878', '#3AA86A')]; hs = [copy(hd, AWAY, m=m) for m in ms]; hd.location = AWAY
    for r in range(8):
        for i in range(58): q = bpy.data.objects.new('t', R.choice(hs).data); S.collection.objects.link(q); q.location = (-19 + i * .66 + (r % 2) * .3, 13.4 + r * .95, .7 + r * .58); q.scale = (.6,) * 3
    put(add(box((1.2, .8, .04), .02), flat('#D42A33', .5, coat=.3)), (0, 18.5, 7.6), (20, 8, 2), rx=7); [put(add(cyl(.08, 1.25), stand), (x * 6, 21, 4), (2, 2, 3.2)) for x in range(-3, 4)]
    fl = [candy(c) for c in ('#E8303A', '#FFC72B', '#2A7AE8', '#3AC86A', '#FFFFFF')]; [(put(add(cap((0, 0, -1.2), (0, 0, 1.2), .03), w), (x, 14.8, 8.1), .55), put(add(slab([(0, .3), (.9, .12), (0, -.1)], .02, .015), fl[i % 5]), (x, 14.8, 8.5), .9)) for i, x in enumerate(np.linspace(-15, 15, 11))]
    c = cloud(flat('#FFFFFF', .9, emit=.3), 9); [copy(c, (x, y, z), (s * 1.6, s, s)) for x, y, z, s in ((-14, 44, 17, 3.4), (8, 46, 20, 3.6), (22, 44, 15, 3))]; c.location = AWAY; hills(flat('#4A9A48', .8), 34, 9, 3.4, -.6, 30, 4, .7)
JOBS = dict(b24=acik, b25=koy, b26=fiyort, b27=bozkir, b29=uzay, b30=ejder, b32=tezgah, b33=hipodrom)
for n, f in JOBS.items():
    if ONLY and n not in ONLY: continue
    R.seed(4)
    for o in list(bpy.data.objects):
        if o.type == 'LIGHT': bpy.data.objects.remove(o, do_unlink=True)
    S.render.resolution_percentage = 150 if n == 'b33' else 100; f(); S.render.filepath = os.path.join(OUT, n + '.jpg'); bpy.ops.render.render(write_still=True); print('ÇİZİLDİ', n); clear()
