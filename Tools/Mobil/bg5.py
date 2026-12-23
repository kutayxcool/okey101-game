"""Üçüncü oyun paketinin on iki arka planı (b34 … b45). Yardımcılar bg.py ve bg4.py'den gelir."""
import os as _o
_src = open(_o.path.join(_o.path.dirname(_o.path.abspath(__file__)), 'bg4.py'), encoding='utf-8').read(); exec(_src[:_src.index('\nJOBS = ')])

def many(o, spots):
    """Aynı parçayı verilen yerlere dizer: (x, y, z, ölçek[, dönüş])."""
    for p in spots: copy(o, p[:3], p[3], rz=p[4] if len(p) > 4 else 0)
    o.location = AWAY
def stars(n=70, y=62, x=44, z0=14, z1=44, c='#FFFFFF', seed=2):
    s = add(ball(.05), mat(c, .5, emit=7)); g = random.Random(seed); [copy(s, (g.uniform(-x, x), y, g.uniform(z0, z1)), g.uniform(.8, 2.6)) for _ in range(n)]; s.location = AWAY
def ground(m, z=-.7, h=.35, seed=1, y0=-9, y1=46, half=34, flat_mid=4.5):
    """Ortası düz, iki yana doğru kabaran zemin."""
    ys = y0 + (y1 - y0) * np.linspace(0, 1, 130) ** 1.5; xs = np.linspace(-half, half, 200); g = np.random.RandomState(seed); a, b = np.meshgrid(ys, xs, indexing='ij'); q = np.zeros_like(a)
    for i in range(7): f = .22 * 1.6 ** i; t = g.uniform(0, 6.28); q += np.sin((a * math.sin(t) + b * math.cos(t)) * f + g.uniform(0, 6)) / 1.5 ** i
    q = q * h * np.clip((np.abs(b) - flat_mid) / 6, .12, 1.6); v = np.stack([b, a, z + q], -1).reshape(-1, 3); i = np.arange(130 * 200).reshape(130, 200)
    f = np.stack([i[:-1, :-1], i[:-1, 1:], i[1:, 1:], i[1:, :-1]], -1).reshape(-1, 4); me = bpy.data.meshes.new('yer'); me.from_pydata(v.tolist(), [], f.tolist()); me.shade_smooth(); me.materials.append(m); o = bpy.data.objects.new('yer', me); S.collection.objects.link(o); return o
def arch(w=.80, wall=1.15, deep=.16, top=1.2):
    u = np.where(Z > .1, np.sqrt(X * X + (Z - .1) ** 2) - w, np.abs(X) - w); return D(box((wall, deep, top), .02), u), np.maximum(np.abs(u) - .05, np.abs(Y) - deep - .05)
def flames(at, s=1, rz=0):
    """Tek dilimli, kıvrık uçlu alev."""
    global _fl
    try: _fl[0].name
    except Exception:
        def tongue(k): return smooth([(0, 1.1 * k), (.10, .55 * k), (.36, .34 * k), (.40, -.2), (.24, -.7), (-.24, -.7), (-.42, -.2), (-.26, .10 * k), (-.20, .48 * k)], 6)
        _fl = [add(slab(tongue(1), .10, .08, puff=.26), mat('#FF5A0A', .4, emit=3.2, emit_color='#FF3A00', bottom='#FFB02A')), add(slab([(x * .55, z * .55 - .28) for x, z in tongue(1)], .12, .06, at=(0, -.10, 0), puff=.24), mat('#FFE06A', .4, emit=6, emit_color='#FFC02A'))]
        for q in _fl: q.location = AWAY
    for q in _fl: copy(q, at, s, rz=rz)

def kupler():
    sky('#FFF0B0', '#8AD8F8', '#2A7AD8', .95, (.44, .56, .86)); sun((50, 0, 34), 3.2, '#FFF0C8'); eye((0, -9, 1.9), (0, 0, 2.2)); ground(flat('#4AB83A', .9, noise=('#2E8A2A', 1.6)), h=.5, seed=3)
    hills(flat('#3AA84A', .8, noise=('#2A7A34', 1)), 26, 8, 4.4, -1.4, 26, 5, .55); hills(flat('#5AC85A', .8, noise=('#3A9A3E', 1)), 17, 7, 2.6, -1.2, 18, 9, .55)
    for i, c in enumerate(('#FF3A4A', '#FF9A2A', '#FFE03A', '#4AD85A', '#3AA8FF', '#9A5AFF')):
        r = 15.5 - i * .75; me = bpy.data.curves.new('k', 'CURVE'); me.dimensions = '3D'; me.bevel_depth = .40; sp = me.splines.new('POLY'); sp.points.add(48)
        for k in range(49): a = math.pi * k / 48; sp.points[k].co = (r * math.cos(a), 30, r * math.sin(a) * .86 - 2.5, 1)
        me.materials.append(mat(c, .6, emit=.55)); S.collection.objects.link(bpy.data.objects.new('k', me))
    pot = add(D(lathe([(.30, -.78), (.62, -.66), (.84, -.28), (.80, .06), (.62, .28), (.66, .40), (.58, .40)]), lathe([(.4, .2), (.52, .5)])), mat('#2A2E3A', .25, .5, coat=.8)); g = random.Random(5); go = None
    for _ in range(34): a = g.uniform(0, 6.28); r = math.sqrt(g.random()) * .52; c = cyl(.15, .03, (r * math.cos(a), r * math.sin(a), .38 + .26 * (1 - r / .6)), rx=g.uniform(-50, 50), ry=g.uniform(-50, 50), e=.015); go = c if go is None else np.minimum(go, c)
    go = add(np.minimum(go, ball((.52, .52, .24), (0, 0, .34))), GOLD(.2)); pl = [(-4.9, 1.0, .32, 1.35, 10), (5.1, .8, .32, 1.35, -14), (-8.4, 4.5, .7, 1.7, 40), (8.8, 4.8, .7, 1.75, 70), (-4.2, -3.2, -.15, .72, 0), (4.4, -3.0, -.15, .72, 0)]
    many(pot, pl); many(go, pl); coin = add(cyl(.5, .09, e=.04), GOLD(.2)); [copy(coin, (s * g.uniform(3.2, 7.6), g.uniform(-4.4, 3), -.58), g.uniform(.22, .34), rx=g.uniform(-30, 30), ry=g.uniform(-30, 30)) for s in (-1, 1) for _ in range(20)]; coin.location = AWAY
    lf = None
    for i in range(4): a = math.pi / 4 + i * math.pi / 2; q = slab([(math.cos(a) * .42 + (px * -math.sin(a) + py * math.cos(a)) * .40, math.sin(a) * .42 + (px * math.cos(a) + py * math.sin(a)) * .40) for px, py in heart(1, 40)], .05, .04, puff=.12); lf = q if lf is None else np.minimum(lf, q)
    lf = add(lf, candy('#3AD85A', '#0E8A34')); st = add(tube(curve([(0, 0, 0), (.1, 0, -.6), (0, 0, -1.25)], 10), .05, .05), flat('#2A9A3A', .5))
    for i in range(46): s = 1 if i % 2 else -1; y = g.uniform(-4.2, 9); x = s * g.uniform(3.4 + max(0, y) * .2, 9.5 + max(0, y) * .3); k = g.uniform(.35, .8); copy(lf, (x, y, k * 1.25 - .7), k, rz=g.uniform(-30, 30)); copy(st, (x, y, k * 1.25 - .7), k)
    lf.location = st.location = AWAY; cap_ = add(D(ball((.72, .72, .60), (0, 0, .1)), box((2, 2, .5), .01, (0, 0, -.42))), candy('#E8303A')); dot = add(U(*[ball((.13, .13, .10), (.62 * math.cos(a) * r, .62 * math.sin(a) * r, .1 + .60 * math.sqrt(max(0, 1 - (r * .62 / .72) ** 2)))) for a, r in ((0, 0), (.6, .75), (2.0, .8), (3.3, .75), (4.5, .85), (5.5, .7))]), flat('#FFFFFF', .5)); leg = add(cap((0, 0, -.9), (0, 0, .1), .26, .20), flat('#FFF0D8', .6))
    for q in (cap_, dot, leg): many(q, [(-6.8, -1.2, .1, .85, 0), (7.0, -1.6, .1, .85, 60), (-7.7, -.4, -.1, .6, 30), (8.0, -.6, -.1, .6, 0)])
    c = cloud(flat('#FFFFFF', .9, sss=.3, emit=.3), 9); many(c, [(-13, 34, 13, 3.4), (12, 36, 15, 3.8), (1, 40, 19, 3)])

def noel():
    sky('#6A5AC8', '#2A3A9A', '#0A1240', .75, (.42, .54, .82)); sun((52, 0, -38), 1.7, '#B8C8FF'); eye((0, -9, 1.9), (0, 0, 2.4)); sn = flat('#EAF2FF', .75, sss=.25, noise=('#C8D8FF', .8)); ground(sn, h=.5, seed=6)
    hills(flat('#C8D8FF', .8, sss=.2), 30, 8, 5.0, -1.2, 30, 5, .6); put(add(ball(1), mat('#FFF8E0', .5, emit=6)), (9, 52, 21), 2.6); stars(120)
    tr = None; n = 5
    for i in range(n): r = .78 - .145 * i; z0 = -.80 + .36 * i; q = lathe([(r, z0), (r * .96, z0 + .06), (.05, z0 + .62)]) ; q = q + .035 * np.sin(np.arctan2(Y, X) * 11 + i); tr = q if tr is None else np.minimum(tr, q)
    leaf = add(tr, flat('#1E7A4A', .7, noise=('#10502E', 5))); top = add(np.minimum.reduce([lathe([((.78 - .145 * i) * .62, -.80 + .36 * i + .28), (.05, -.80 + .36 * i + .655), (.03, -.80 + .36 * i + .66)]) - .02 for i in range(n)]), flat('#FFFFFF', .8, sss=.2)); trunk = add(cyl(.12, .3, (0, 0, -.95)), flat('#6A3E20', .8))
    spots = [(-6.1, 1.2, 1.4, 1.9, 0), (6.3, 1.0, 1.5, 2.0, 40), (-9.4, 4, 2.0, 2.6, 70), (9.8, 4.6, 2.1, 2.7, 10), (-4.4, 9, 1.4, 2.0, 0), (4.6, 10, 1.5, 2.1, 0), (-13, 12, 2.4, 3.1, 0), (13, 13, 2.4, 3.1, 0)]
    for q in (leaf, top, trunk): many(q, spots)
    g = random.Random(3); bs = [mat(c, .15, coat=1, emit=2.6, emit_color=c) for c in ('#FF4A4A', '#FFD23B', '#4AC8FF', '#6AFF8A', '#FF8AE0')]; b = add(ball(.06), bs[0])
    for x, y, z, s, _ in spots[:4]:
        for i in range(34): t = i / 33; a = t * 6.28 * 4.6; r = (.80 - .68 * t) * s; copy(b, (x + r * math.cos(a), y + r * math.sin(a), z + (-.74 + 1.65 * t) * s), 1.1 * s ** .5, m=bs[i % 5])
        st = add(slab(star(5, .34, .15), .05, .04, puff=.16), mat('#FFE06A', .2, emit=4, emit_color='#FFC83A')); put(st, (x, y, z + 1.05 * s), s * .55)
    b.location = AWAY; wl = flat('#A8623A', .7, noise=('#7A3E20', 4)); body = add(np.maximum(np.maximum(np.abs(X) + Z * .9 - 1.0, np.abs(Y) - .8), np.maximum(-Z - .7, np.abs(X) - .72)), wl)
    rf = add(np.maximum(np.maximum(np.abs(np.abs(X) + Z * .9 - 1.10) - .12, np.abs(Y) - .95), -Z - .05) + .02 * np.sin(Y * 9), flat('#FFFFFF', .8, sss=.25)); wn = add(U(*[box((.13, .04, .17), .03, (x, -.82, -.28)) for x in (-.42, .42)], box((.13, .04, .15), .03, (0, -.82, .34))), mat('#FFD070', .3, emit=5, emit_color='#FFA83A')); dr = add(box((.17, .05, .34), .05, (0, -.80, -.38)), flat('#C8242E', .5, coat=.4))
    for q in (body, rf, wn, dr): many(q, [(-8.0, 8.5, 1.4, 2.3, 24), (8.3, 9, 1.4, 2.4, -24), (-1.9, 22, 1.2, 2.3, 6), (3.4, 25, 1.2, 2.4, -8)])
    for x in (-8.0, 8.3): lamp((x * .82, 5.4, 1.0), 160, '#FFB05A', .6)
    pk = lambda c, d: (add(box((.6, .6, .5), .07), candy(c)), add(U(box((.63, .14, .53), .03), box((.14, .63, .53), .03), torus(.18, .06, (.16, 0, .62), axis='y'), torus(.18, .06, (-.16, 0, .62), axis='y')), candy(d)))
    for (c, d), sp in zip((('#E8303A', '#FFE06A'), ('#2A8AE8', '#FFFFFF'), ('#3AC86A', '#FF6A6A'), ('#A85AF0', '#FFE06A')), ([(-4.7, -2.4, -.25, .75, 20), (5.6, -1.6, -.2, .8, -10)], [(-5.8, -1.8, -.2, .85, -12), (4.5, -2.6, -.3, .66, 30)], [(-4.0, -3.4, -.38, .5, 40), (6.8, -2.6, -.25, .8, 15)], [(-6.8, -3.0, -.25, .8, 10), (3.8, -3.7, -.4, .46, 0)])):
        for q in pk(c, d): many(q, sp)
    fl = add(ball(.5), flat('#FFFFFF', .8, emit=1)); [copy(fl, (g.uniform(-9, 9), g.uniform(-5, 14), g.uniform(-.4, 8.5)), g.uniform(.05, .13)) for _ in range(170)]; fl.location = AWAY

def arena():
    sky('#FFD890', '#F0A860', '#6A8AD8', .95, (.42, .55, .84)); sun((54, 0, -34), 3.4, '#FFE0B0'); eye((0, -9, 1.9), (0, 0, 2.4)); plane(flat('#E0B070', .9, noise=('#C08A4A', 1.2)), -.7); st = flat('#D8B888', .8, noise=('#AE8A5A', 2)); dk = flat('#6A4228', .9)
    a, r = arch(.62, 1.12, .30, 1.2); a = add(a, st); r = add(r, flat('#F0D8A8', .7)); led = add(box((1.2, .55, .09), .03), flat('#F0D8A8', .7)); back = add(box((1.1, .05, 1.1), .02), dk); R0 = 17
    for lv in range(3):
        for i in range(17):
            t = math.radians(-100 + 200 * i / 16); x = R0 * math.sin(t) * 1.02; y = 2 + R0 * math.cos(t); z = 1.9 + lv * 3.7; rz = -math.degrees(t)
            if y < -1.5: continue
            for q in (a, r): copy(q, (x, y, z), (1.66, 1.6, 1.5), rz=rz)
            copy(led, (x, y, z + 1.95), (1.75, 1.6, 1.4), rz=rz)
            if lv == 0 or i % 2: copy(back, (x * 1.045, 2 + (y - 2) * 1.045, z), (1.6, 1, 1.45), rz=rz)
    for q in (a, r, led, back): q.location = AWAY
    ban = [add(np.maximum(slab([(-.5, 1.1), (.5, 1.1), (.5, -.8), (0, -1.1), (-.5, -.8)], .05, .03) + .0 * X, -9 + 0 * X) + .02 * np.sin(Z * 7), flat(c, .7, sss=.1)) for c in ('#C8202E', '#F0B02A')]; em = add(slab(star(8, .30, .16), .05, .03, puff=.10), GOLD(.25))
    for i, x in enumerate((-9.6, -5.6, 5.6, 9.6)):
        y = 2 + math.sqrt(max(1, R0 ** 2 - x * x)) - 1.1; copy(ban[i % 2], (x, y, 5.4), (1.3, 1, 1.5)); copy(em, (x, y - .2, 5.6), 1.3)
    for q in (*ban, em): q.location = AWAY
    col = add(U(cyl(.34, 1.1, e=.04) + .02 * np.abs(np.sin(np.arctan2(Y, X) * 9)), cyl(.46, .10, (0, 0, -1.08)), cyl(.46, .10, (0, 0, 1.08))), flat('#E8D0A0', .7, noise=('#C0A06A', 3))); bowl = add(lathe([(.12, -.4), (.50, .05), (.56, .16), (.46, .16)]), mat('#8A5A2A', .3, .8))
    for x, y in ((-5.3, .4), (5.3, .4), (-7.6, 3.8), (7.6, 3.8)): copy(col, (x, y, .7), (1.15, 1.15, 1.3)); copy(bowl, (x, y, 2.55), 1.25); flames((x, y, 3.35), .85); lamp((x * .93, y - 1.0, 3.7), 170, '#FF9A3A', .4)
    col.location = bowl.location = AWAY; hd = add(U(ball(.32, (0, 0, .45)), ball((.42, .3, .5), (0, 0, -.2)), k=.05), flat('#C86A4A', .7)); ms = [flat(c, .7) for c in ('#C8503A', '#E8D8C0', '#4A6AB8', '#E8B04A', '#7A9A4A')]; g = random.Random(7)
    for i in range(210): t = math.radians(g.uniform(-60, 60)); lv = g.choice((0, 1, 2)); rr = R0 + 1.0 + g.uniform(0, .5); copy(hd, (rr * math.sin(t), 2 + rr * math.cos(t) - 1.6, .9 + lv * 3.7 + g.uniform(-.2, .25)), .8, m=ms[i % 5])
    hd.location = AWAY; sh = add(U(cyl(1, .10, axis='y', e=.05), torus(.92, .08), ball((.26, .20, .26), (0, -.12, 0))), mat('#C8802A', .25, .9)); put(sh, (-3.9, -2.6, .0), .72, rx=-18, rz=-14); sw = add(U(slab([(-.08, -.4), (.08, -.4), (.08, .8), (0, 1.1), (-.08, .8)], .03, .02), box((.30, .07, .05), .03, (0, 0, -.42)), cap((0, 0, -.45), (0, 0, -.75), .06)), mat('#D8DEE8', .2, .9)); put(sw, (4.0, -2.8, .15), .95, ry=196, rx=8)

def meksika():
    sky('#FF9A5A', '#FF5A7A', '#4A2A9A', .9, (.42, .54, .82)); sun((62, 0, 42), 2.8, '#FFC08A'); eye((0, -9, 1.9), (0, 0, 2.3)); plane(flat('#E0A060', .9, noise=('#C07A40', 1.5)), -.7); put(add(ball(1), mat('#FFE8A0', .5, emit=6)), (0, 52, 9.5), 4.2)
    hills(flat('#A8486A', .9), 34, 7, 5.6, -1, 30, 5, .5); cols = ('#F0C83A', '#E86A4A', '#3AB8B8', '#E85A9A', '#6AC85A', '#F09A3A'); k = 0; fr = flat('#FFF4E0', .7); dr = flat('#7A4422', .7, noise=('#54280E', 5)); wn = mat('#FFD070', .3, emit=3.2, emit_color='#FFA030')
    trim = add(D(box((.42, .08, .55), .05), box((.30, 1, .43), .04)), fr); pane = add(box((.32, .04, .45), .02), wn); door = add(np.maximum(np.where(Z > .3, np.sqrt(X * X + (Z - .3) ** 2) - .46, np.abs(X) - .46), np.maximum(np.abs(Y) - .06, -Z - .8)), dr); tile = add(np.maximum(np.abs(((Y * 5) % 1) - .5) * .06 + np.abs(Z + X * .35) - .07, np.maximum(np.abs(X) - .5, np.abs(Y) - 1.1)), flat('#C8502E', .7))
    for sx in (-1, 1):
        for i in range(4):
            y = 1.2 + i * 4.2; x = sx * (7.2 + i * .5); h = (1.9, 2.4, 2.1, 2.6)[(i + (sx > 0)) % 4]; m = flat(cols[k % 6], .85, noise=(cols[k % 6], 2)); k += 1; put(add(box((1, 1, 1), .06), m), (x, y, h - .75), (1.7, 2.05, h)); f = x - sx * 1.75
            copy(tile, (f - sx * .3, y, 2 * h - .6), (1.1, 1.9, 1.1), ry=0 if sx > 0 else 180); copy(door, (f, y + .8, .22), (1, 1, 1.15), rz=90)
            for zz in ((1.1, h * 1.25) if h > 2 else (1.3,)): copy(trim, (f, y - .8, zz), 1, rz=90); copy(pane, (f + sx * .02, y - .8, zz), 1, rz=90)
    for q in (trim, pane, door, tile): q.location = AWAY
    pap = [add(np.maximum(slab([(-.5, .4), (.5, .4), (.5, -.3), (.25, -.42), (0, -.3), (-.25, -.42), (-.5, -.3)], .03, .02), -U(cyl(.10, .3, (0, 0, .05), axis='y'), cyl(.07, .3, (.27, 0, .12), axis='y'), cyl(.07, .3, (-.27, 0, .12), axis='y'), cyl(.05, .3, (.2, 0, -.14), axis='y'), cyl(.05, .3, (-.2, 0, -.14), axis='y'))), flat(c, .7, emit=.12)) for c in ('#FF4A8A', '#3AD8E8', '#FFD23B', '#7AE84A', '#FF8A2A', '#B06AFF')]; rope = add(cap((-1.2, 0, 0), (1.2, 0, 0), .02), flat('#5A3A20', .9))
    for r_, (y0, y1, z0) in enumerate(((1.5, 3, 6.4), (6, 8, 7.6), (12, 13, 8.8))):
        w = 6.4 + r_ * .7
        for i in range(17): t = i / 8 - 1; copy(pap[(i + r_) % 6], (t * w, y0 + (y1 - y0) * (t + 1) / 2, z0 - 1.3 * (1 - t * t)), .72, rx=8)
        for i in range(16): t0, t1 = i / 8 - 1, (i + 1) / 8 - 1; za, zb = -1.3 * (1 - t0 * t0), -1.3 * (1 - t1 * t1); copy(rope, ((t0 + t1) / 2 * w, y0 + (y1 - y0) * ((t0 + t1) / 2 + 1) / 2, z0 + .30 + (za + zb) / 2), (w / 19, 1, 1), ry=-math.degrees(math.atan2(zb - za, w / 8)))
    for q in (*pap, rope): q.location = AWAY
    cac = add(U(cap((0, 0, -1.2), (0, 0, .8), .24), tube([(0, 0, -.3), (.55, 0, -.2), (.6, 0, .4)], .17), tube([(0, 0, 0), (-.5, 0, .1), (-.55, 0, .6)], .15), k=.06) + .025 * np.abs(np.sin(np.arctan2(Y, X) * 6)), flat('#4FA84A', .6, coat=.2)); many(cac, [(-4.7, -1.2, .7, 1.1, 0), (4.9, -.8, .8, 1.2, 160), (-5.5, 5, 1.0, 1.4, 60)])
    pt = add(D(lathe([(.42, -.7), (.62, 0), (.52, .5), (.62, .62)]), lathe([(.4, .2), (.5, .9)])) + .02 * np.sin(Z * 16), flat('#C8602E', .7)); fw = add(U(*[ball((.20, .20, .12), (.42 * math.cos(a), .42 * math.sin(a), .72 + .1 * (i % 2))) for i, a in enumerate(np.arange(7) * .9)], ball((.24, .24, .16), (0, 0, .85))), candy('#FF4A8A'))
    for q in (pt, fw): many(q, [(-3.7, -2.9, -.2, .68), (3.9, -2.7, -.2, .68), (6.0, -2.4, .0, .9), (-6.1, -2.2, .0, .9)])

def cadir():
    sky('#3A1460', '#2A0E4A', '#14062A', .55, (.42, .54, .84)); eye((0, -9, 1.9), (0, 0, 2.3)); plane(flat('#5A1E3E', .7, noise=('#8A3A2A', 1.2)), -.7); sun((58, 0, 22), .9, '#C8A0FF')
    drape = [add(np.maximum(np.abs(Y + .16 * np.sin(X * 9 + ph)) - .05, box((1.25, .4, 1.25), .02)), flat(c, .6, sss=.15, noise=(d, 2))) for c, d, ph in (('#7A2AB8', '#5A1A90', 0), ('#A82A7A', '#7A1858', 1.4))]
    for i in range(9): x = (i - 4) * 3.4; put(copy(drape[i % 2], (0, 0, 0)), (x, 9 - abs(i - 4) * 1.5, 3.6), (1.5, 1.6, 3.8), rz=-(i - 4) * 9)
    for d in drape: d.location = AWAY
    sw = [add(tube(curve([(-1.2, 0, .7), (-.6, 0, -.1), (0, 0, -.36), (.6, 0, -.1), (1.2, 0, .7)], 26), .24, .24), m) for m in (flat('#C83A9A', .5, sss=.2), flat('#6A2AC8', .5, sss=.2))]
    for i in range(5): copy(sw[i % 2], ((i - 2) * 3.7, 4.6 - abs(i - 2) * .8, 6.6), (1.6, 1.2, 1.35))
    for q in sw: q.location = AWAY
    tas = add(U(ball(.14, (0, 0, .4)), lathe([(.13, .32), (.20, -.5), (.14, -.5)])), GOLD(.25)); many(tas, [((i - 1.5) * 3.7, 4.2, 7.3, 1.1) for i in range(4)])
    lan = add(D(lathe([(.10, -.62), (.46, -.34), (.54, .02), (.36, .36), (.16, .56)]), lathe([(.05, -.5), (.40, -.28), (.48, .02), (.30, .32), (.1, .7)])), mat('#FFB05A', .2, trans=.3, emit=1.6, emit_color='#FF7A2A')); lr = add(U(torus(.55, .05, (0, 0, .02), axis='z'), torus(.17, .05, (0, 0, .56), axis='z'), ball(.08, (0, 0, -.70)), cap((0, 0, .5), (0, 0, 1.3), .02)), GOLD(.25)); sp = [(-4.6, .6, 4.9, 1.0), (4.6, .6, 4.9, 1.0), (-7.2, 4, 5.6, 1.2), (7.2, 4, 5.6, 1.2), (-2.5, 6.6, 6.0, .9), (2.5, 6.6, 6.0, .9)]
    many(lan, sp); many(lr, sp); [lamp((x, y - .8, z - .6), 95, '#FF9A5A', .5) for x, y, z, _ in sp]
    tb = add(U(cyl(1.15, .07, (0, 0, .5)), lathe([(.95, -1.2), (.86, .2), (1.10, .48)]) + .03 * np.sin(np.arctan2(Y, X) * 14)), flat('#3A1A8A', .6, sss=.1, noise=('#2A0E6A', 2))); fringe = add(torus(1.13, .05, (0, 0, .46), axis='z'), GOLD(.25)); ts = [(-5.0, -.2, .4, 1.25), (5.1, -.3, .4, 1.25)]; many(tb, ts); many(fringe, ts)
    put(add(ball(.86), mat('#B08AFF', .03, coat=1, trans=.5, ior=1.4, emit=.9, emit_color='#8A5AFF')), (-5.0, -.3, 1.95), .92); put(add(lathe([(.62, -.5), (.40, -.2), (.56, .06), (.46, .06)]), GOLD(.2)), (-5.0, -.3, 1.45), .8); lamp((-4.6, -1.8, 2.2), 90, '#A87AFF', .5)
    bk = add(box((.8, .62, .14), .04), flat('#A8243A', .5, coat=.4)); copy(bk, (5.3, -.2, 1.22), .8, rz=20); copy(bk, (5.2, -.2, 1.44), .72, rz=-14, m=flat('#2A7A6A', .5, coat=.4)); bk.location = AWAY; wx = flat('#FFF0D0', .5, sss=.4)
    cn = add(lathe([(.24, -.7), (.24, .4), (.18, .46), (.05, .40)]), wx); fm = add(ball((.10, .10, .22), (0, 0, .72)), mat('#FFE08A', .3, emit=11, emit_color='#FFB03A')); sp = [(4.6, -1.0, 1.55, .55), (5.9, -.9, 1.4, .42), (-4.1, -1.0, 1.4, .42), (-5.9, -1.0, 1.55, .55), (-3.9, -3.4, -.35, .5), (4.0, -3.5, -.35, .5), (-4.5, -3.1, -.45, .38), (4.6, -3.1, -.3, .56)]; many(cn, sp); many(fm, sp); [lamp((x, y - .3, z + .6), 26, '#FFB05A', .15) for x, y, z, _ in sp]
    st = add(slab(star(4, .5, .16), .04, .03, puff=.08), mat('#FFE08A', .3, emit=2.6, emit_color='#FFC84A')); g = random.Random(2); [copy(st, (g.uniform(-9, 9), g.uniform(1, 6), g.uniform(4.6, 8.6)), g.uniform(.12, .34), ry=g.uniform(0, 45)) for _ in range(40)]; st.location = AWAY

def akropol():
    sky('#E8F4FF', '#7AC0F8', '#1E62C8', 1.0, (.44, .56, .86)); sun((46, 0, 36), 3.4, '#FFF4DC'); eye((0, -9, 1.8), (0, 0, 2.4)); mar = flat('#F4EEE2', .35, coat=.35, noise=('#E0D6C4', 1.4)); plane(mat('#E8E0D0', .25, coat=.6, noise=('#D0C4AE', .8)), -.7); go = GOLD(.25)
    hills(flat('#8AB86A', .9, noise=('#6A984E', 1)), 34, 9, 5.2, -1.4, 32, 5, .5); a = np.arctan2(Y, X); shaft = add(cyl(.42, 1.1, e=.02) + .03 * np.abs(np.sin(a * 9)) + .02 * Z, mar); top = add(U(box((.62, .62, .10), .04, (0, 0, .2)), torus(.45, .12, (0, 0, 0), axis='z'), mirror(cyl(.17, .5, (.48, 0, .02), axis='y'))), mar); ring_ = add(torus(.44, .06, axis='z'), go)
    def column(x, y, s, h): copy(shaft, (x, y, h * 1.1 - .55), (s, s, h)); copy(top, (x, y, h * 2.2 - .45), s * 1.05); copy(top, (x, y, -.55), (s * 1.05, s * 1.05, -s)); copy(ring_, (x, y, h * 2.2 - .75), s)
    for sx in (-1, 1):
        for i in range(3): column(sx * (5.5 + i * 1.5), .4 + i * 4.4, 1.2, 2.5)
        put(copy(add(box((1.2, .8, .22), .03), mar), (0, 0, 0)), (sx * 7.0, 4.8, 6.0), (.95, 7.4, 2), rz=-sx * 18.5)
    for i in range(6): column(-4.4 + i * 1.76, 25, .8, 2.4)
    put(add(box((1.2, .5, .12), .02), mar), (0, 25, 5.4), (4.6, 2.5, 3)); put(add(np.maximum(slab([(-1.2, -.26), (1.2, -.26), (0, .26)], .4, .02), -slab([(-.86, -.18), (.86, -.18), (0, .15)], 2, .01, at=(0, -2.2, 0))), mar), (0, 25, 6.9), (4.5, 3, 3.4)); put(add(slab(star(8, .8, .42), .1, .06, puff=.2), go), (0, 23.2, 6.7), .5)
    for i in range(3): put(add(box((1.2, .6, .1), .02), mar), (0, 23 - i * .9, .5 - i * .4), (5.4 + i * .5, 3, 2.2))
    shaft.location = top.location = ring_.location = AWAY; tr = add(U(tube(curve([(0, 0, -1.25), (.16, 0, -.8), (-.08, 0, -.4), (.12, 0, 0)], 14), .17, .10), cap((-.05, 0, -.45), (-.42, 0, .0), .08, .05), k=.05), flat('#8A6A4A', .9, noise=('#5E4630', 6))); g = random.Random(4); lv = None
    for _ in range(26): t = g.uniform(0, 6.28); r = math.sqrt(g.random()); q = ball((g.uniform(.20, .32),) * 2 + (.18,), (r * .78 * math.cos(t) - .06, r * .6 * math.sin(t), .42 + g.uniform(-.24, .34) * (1.2 - r))); lv = q if lv is None else U(lv, q, k=.04)
    lv = add(lv + .03 * np.sin(X * 23) * np.sin(Y * 21) * np.sin(Z * 25), flat('#7AA85A', .8, noise=('#4E7A3E', 7))); sp = [(-4.6, -1.0, .9, 1.3, 0), (4.9, -1.3, .9, 1.3, 120), (-9, 2.0, 1.6, 1.9, 60), (9.2, 1.6, 1.6, 1.9, 200), (-6.4, 17, 1.6, 2, 0), (6.6, 18, 1.6, 2, 90)]; many(tr, sp); many(lv, sp)
    vz = add(D(lathe([(.26, -.8), (.20, -.66), (.52, .05), (.24, .5), (.34, .66)]), lathe([(.1, .3), (.24, .9)])), flat('#C8602E', .5, coat=.5)); vb = add(np.maximum(lathe([(.27, -.8), (.21, -.66), (.535, .05), (.255, .5), (.35, .66)]), np.abs(((np.arctan2(Y, X) * 2.6) % 1) - .5) - .22 + 9 * (np.abs(Z - .02) > .10)), flat('#1E1A1E', .5)); vh = add(mirror(tube(curve([(.26, 0, .48), (.56, 0, .50), (.50, 0, .12)], 14), .05, .05)), flat('#C8602E', .5, coat=.5))
    for q in (vz, vb, vh): many(q, [(-3.8, -3.2, -.02, .82), (3.9, -3.1, -.02, .82), (6.4, -2.9, .1, .95), (-6.3, -2.9, .1, .95)])
    c = cloud(flat('#FFFFFF', .9, sss=.3, emit=.3), 9); many(c, [(-14, 40, 14, 3.4), (12, 42, 17, 3.8), (2, 46, 22, 3)])

def ates():
    sky('#7A0E0A', '#3A060E', '#120208', .6, (.40, .54, .82)); eye((0, -9, 1.9), (0, 0, 2.3)); plane(mat('#4A0810', .30, coat=.35, noise=('#7A1418', 1.5)), -.7); sun((48, 0, 20), .8, '#FFB08A'); go = GOLD(.22); red = flat('#8A1420', .5, noise=('#5E0A14', 2)); put(add(box((1.2, .05, 1.2), .01), red), (0, 14, 5), (18, 1, 6))
    a, r = arch(.80); a = add(a, flat('#B81E2A', .35, coat=.6)); r = add(r, go)
    for i in range(5):
        for q in (a, r): copy(q, ((i - 2) * 5.6, 12.5, 2.8), (2.45, 2, 2.95))
    for sx in (-1, 1):
        for y_ in (1.5, 7):
            for q in (a, r): copy(q, (sx * 8.4, y_, 2.8), (2.4, 2, 2.95), rz=90)
    a.location = r.location = AWAY; g = random.Random(8)
    for i in range(24): x = (i - 11.5) * 1.25; flames((x, 11 + g.uniform(-.6, .6), g.uniform(.5, 1.6)), g.uniform(1.3, 2.7))
    [lamp((x, 8.5, 1.5), 520, '#FF6A1A', 1) for x in (-9, -3, 3, 9)]
    ped = add(U(cyl(.5, .9, e=.05), cyl(.64, .10, (0, 0, -.9)), cyl(.64, .10, (0, 0, .86))), mat('#2A0A10', .12, coat=1)); rg = add(U(torus(.62, .05, (0, 0, .96), axis='z'), torus(.62, .05, (0, 0, -.80), axis='z'), torus(.51, .03, (0, 0, .3), axis='z'), torus(.51, .03, (0, 0, -.3), axis='z')), go); bw = add(D(lathe([(.16, -.5), (.62, .02), (.74, .22), (.64, .24)]), lathe([(.1, -.3), (.55, .06), (.66, .4)])), go); sp = [(-5.3, .4, .4, 1.2), (5.3, .4, .4, 1.2), (-7.4, 4.6, .4, 1.3), (7.4, 4.6, .4, 1.3)]; many(ped, sp); many(rg, sp)
    for x, y, z, s in sp: copy(bw, (x, y, z + 1.6 * s), s); flames((x, y, z + 2.45 * s), 1.05 * s); flames((x - .38 * s, y + .1, z + 2.2 * s), .72 * s); flames((x + .40 * s, y + .1, z + 2.15 * s), .66 * s); lamp((x * .92, y - 1.3, z + 2.4 * s), 230, '#FF8A3A', .5)
    bw.location = AWAY; lf = None
    for i in range(4): t = math.pi / 4 + i * math.pi / 2; q = slab([(math.cos(t) * .42 + (px * -math.sin(t) + py * math.cos(t)) * .40, math.sin(t) * .42 + (px * math.cos(t) + py * math.sin(t)) * .40) for px, py in heart(1, 40)], .08, .05, puff=.16); lf = q if lf is None else np.minimum(lf, q)
    lf = add(lf, candy('#3AD85A', '#0E8A34')); lr = add(torus(1.12, .09), go); many(lf, [(x, 12.0, 7.1, 1.0) for x in (-11.2, -5.6, 0, 5.6, 11.2)]); many(lr, [(x, 12.0, 7.1, 1.0) for x in (-11.2, -5.6, 0, 5.6, 11.2)])
    coin = add(cyl(.5, .09, e=.04), go); [copy(coin, (s * g.uniform(3.0, 7.6), g.uniform(-4.4, 1), -.6), g.uniform(.30, .44), rx=g.uniform(-24, 24), ry=g.uniform(-24, 24)) for s in (-1, 1) for _ in range(26)]; coin.location = AWAY; em = add(ball(.05), mat('#FFC04A', .4, emit=9, emit_color='#FF8A1A')); [copy(em, (g.uniform(-9, 9), g.uniform(-3, 9), g.uniform(.5, 8)), g.uniform(.4, 1.3)) for _ in range(110)]; em.location = AWAY

def tiki():
    sky('#FFB06A', '#FF6A8A', '#4A3AA8', .9, (.43, .55, .82)); sun((60, 0, -36), 2.8, '#FFC89A'); eye((0, -9, 1.9), (0, 0, 2.2)); deniz(WATER('#1EA8B8', '#0A5A8A'), z=-.85, h=.11); put(add(ball(1), mat('#FFF0B8', .5, emit=6)), (-9, 52, 8), 3.6); sand = flat('#F0C888', .9, noise=('#D0A05E', 3)); b = add(ball(1.2), sand); many(b, [(-9, -1, -1.0, 4.4), (9.4, 0, -1.0, 4.4)]); copy(b, (-8.6, 1, -1.0), (5, 7, .85)); copy(b, (9, 1, -1.0), (5, 7, .85)); copy(b, (0, -9, -1.0), (9, 2.6, .5))
    x, y, z = P(); u = np.sqrt(x * x + y * y); an = np.arctan2(y, x); vol = np.maximum(u - .26 - .86 * np.clip(.62 - z, 0, 1.6) ** 1.3 * .56 - .035 * np.sin(an * 7 + z * 4), np.maximum(z - .56, -.9 - z)) * .7; put(add(D(vol, ball((.22, .22, .2), (0, 0, .6)), k=.02), flat('#6A4A5A', .9, noise=('#44303E', 3))), (6, 36, 3.6), 7.4); lv = mat('#FF6A1A', .4, emit=5, emit_color='#FF4A0A')
    put(add(np.maximum(vol - .02, np.minimum.reduce([np.abs(np.sin((an - q) * .5)) * u - .05 - .02 * np.sin(z * 9) for q in (-1.2, -1.9, -2.5)]) + 9 * (z < -.35)), lv), (6, 35.9, 3.6), 7.4); sm = cloud(flat('#8A6A90', .9, emit=.12), 10, 5); many(sm, [(6, 38, 12, 2.6), (7.6, 39, 15.4, 3.4), (10.4, 40, 19, 4.2)])
    t, l = agac()
    for px, py, pz, s, rz in ((-6.4, 1.2, 2.5, 2.3, 0), (-9, 3.6, 3.1, 2.9, 40), (7.0, 1.6, 2.6, 2.4, 180), (9.2, 4, 3.1, 2.9, 150)): copy(t, (px, py, pz), s, rz=rz); a = math.radians(rz); copy(l, (px + .30 * s * math.cos(a), py + .30 * s * math.sin(a), pz + .92 * s), s, rz=rz)
    t.location = l.location = AWAY
    def totem(at, s, c, d, e, rz):
        w = add(U(box((.62, .52, 1.15), .16), box((.72, .58, .12), .06, (0, 0, .62))), flat(c, .6, coat=.3, noise=(d, 4))); dk = add(U(box((.44, .08, .24), .08, (0, -.52, -.62)), mirror(ball((.17, .08, .13), (.28, -.54, .26)))), flat('#1C0E08', .8)); wt = add(U(*[box((.07, .06, .10 if i % 2 else .13), .02, (-.30 + .15 * i, -.56, -.50)) for i in range(5)], *[box((.07, .06, .09), .02, (-.30 + .15 * i, -.56, -.76)) for i in range(5)]), flat('#FFF4E0', .4)); ey = add(mirror(ball((.08, .05, .08), (.28, -.60, .26))), mat('#FFE04A', .3, emit=5, emit_color='#FFB02A')); ns = add(U(ball((.15, .18, .26), (0, -.52, .0)), mirror(cap((.08, -.56, .50), (.54, -.54, .60), .08, .06)), k=.03), flat(e, .4, coat=.5))
        for q in (w, dk, wt, ey, ns): put(q, at, s, rz=rz)
        for i, an_ in enumerate(np.linspace(-60, 60, 7)): put(add(slab(smooth([(-.11, 0), (0, .7), (.11, 0)], 5), .05, .04, puff=.16), candy(('#FF8A1E', '#FFD23B', '#3AD88A')[i % 3])), (at[0] + math.sin(math.radians(an_)) * .36 * s, at[1], at[2] + 1.08 * s), s, ry=an_)
    totem((-4.5, .0, .9), 1.25, '#C8502E', '#8A2E1A', '#2AC8B8', 14); totem((4.7, -.2, .9), 1.25, '#2A7AB8', '#164A80', '#FFB02A', -14); totem((-7.0, -2.0, .4), 1.0, '#7A9A3A', '#4E6A22', '#FF6A3A', 24); totem((7.3, -2.2, .4), 1.0, '#B87A3A', '#7A4A1E', '#E83A5A', -24)
    for px in (-3.7, 3.8): mesale((px, -1.8, .7), .95, p=170)
    fw = add(np.minimum.reduce([slab(smooth([(0, .06), (.26, .34), (.30, .72), (0, .92), (-.30, .72), (-.26, .34)], 5), .05, .04, ry=i * 72, puff=.16) for i in range(5)]), candy('#FF5A9A', '#FFC0D8')); hb = add(ball(.16, (0, -.1, 0)), candy('#FFD23B')); g = random.Random(6); sp = [(s * g.uniform(3.2, 8), g.uniform(-4.2, -1.4), g.uniform(-.35, .1), g.uniform(.26, .46), g.uniform(-30, 30)) for s in (-1, 1) for _ in range(9)]
    for q in (fw, hb): many(q, sp)

def gecit():
    sky('#C83A1A', '#5A1A3A', '#120820', .8, (.40, .54, .82)); eye((0, -9, 2.0), (0, 0, 2.4)); sun((50, 0, 30), 1.2, '#FFB89A'); rk = flat('#4A3A4E', .85, noise=('#2A1E30', 2)); lava = mat('#FF7A1A', .35, emit=2.4, emit_color='#FF4A0A', noise=('#FFD04A', 1.4)); plane(lava, -.95)
    r = rock('#5A465A', '#2E2234'); g = random.Random(11)
    for i in range(40): s = 1 if i % 2 else -1; y = g.uniform(-5, 22); x = s * g.uniform(3.0 + max(0, y) * .12, 10 + max(0, y) * .5); k = g.uniform(.6, 1.9); copy(r, (x, y, -.95), (k * 1.3, k * 1.1, k * .55), rz=g.uniform(0, 360))
    for i in range(16): t = (i + .5) / 16 * 2 - 1; k = g.uniform(3.4, 6); copy(r, (t * 34, 34 + g.uniform(-3, 3), -1), (k, k, k * g.uniform(1.2, 2.2)), rz=g.uniform(0, 360))
    for x, y, z, k in ((-6.8, 5, 5.6, 1.0), (7.4, 7, 6.4, 1.2), (-10, 12, 8, 1.5), (3.8, 15, 8.6, 1.0), (-3.4, 14, 7.6, .8)): copy(r, (x, y, z), (k, k, k * .7), rz=x * 40)
    r.location = AWAY; x, y, z = P(); u = np.sqrt(x * x + z * z); an = np.arctan2(z, x); fr = np.maximum(np.maximum(np.abs(u - .88) - .20, np.abs(y) - .24), -(np.abs(((an / math.pi * 8) % 1) - .5) * u * .35 - .016)); fr = add(fr + .02 * np.sin(x * 17) * np.sin(z * 15), flat('#6A5670', .8, noise=('#3E3046', 4))); ru = add(U(*[cap((.88 * math.cos(q) - .05, -.25, .88 * math.sin(q) - .06), (.88 * math.cos(q) + .05, -.25, .88 * math.sin(q) + .06), .026) for q in np.arange(16) * math.pi / 8 + .196]), mat('#FFC04A', .3, emit=7, emit_color='#FF9A2A'))
    def disc(c, d): q = np.sin(an * 3 + u * 9) * .5 + .5; o = add(np.maximum(np.abs(y) - .03 - .05 * q * u, u - .74), mat(c, .2, coat=1, emit=2.6, emit_color=c, noise=(d, 2))); return o
    blue = disc('#1A8AFF', '#8AF0FF'); red = disc('#FF5A1A', '#FFE04A')
    for px, py, pz, s, rz, d, c in ((-5.3, .6, 1.5, 1.85, 24, blue, '#3AA8FF'), (5.5, .8, 1.5, 1.85, -24, red, '#FF7A2A'), (0, 20, 5.6, 4.6, 0, blue, '#3AA8FF')):
        for q in (fr, ru, d): copy(q, (px, py, pz), s, rz=rz)
        lamp((px * .82, py - 2.2, pz), 260 if py < 5 else 1500, c, .8)
    for q in (fr, ru, blue, red): q.location = AWAY
    st = add(box((1.1, .7, .12), .04) + .02 * np.sin(X * 9) * np.sin(Y * 8), rk); [copy(st, (px, py - .6 * i, -.45 - .16 * i), (1.7 - .1 * i, 1.6, 1.6), rz=rz) for px, py, rz in ((-5.3, .6, 24), (5.5, .8, -24)) for i in range(2)]; st.location = AWAY
    em = add(ball(.05), mat('#FFC04A', .4, emit=9, emit_color='#FF8A1A')); [copy(em, (g.uniform(-10, 10), g.uniform(-3, 14), g.uniform(0, 9)), g.uniform(.5, 1.5)) for _ in range(130)]; em.location = AWAY
    for s in (-1, 1): [flames((s * g.uniform(3.6, 8.4), g.uniform(-3, 4), -.5), g.uniform(.3, .6)) for _ in range(9)]; lamp((s * 5, -2, .3), 150, '#FF5A1A', 1)

def delilik():
    sky('#2A6A4A', '#1E2A5A', '#0A0620', .7, (.42, .54, .82)); eye((0, -9, 1.9), (0, 0, 2.5)); sun((54, 0, 26), 1.1, '#9AFFC8'); deniz(mat('#0E3A3A', .06, coat=1, noise=('#0A1E30', .5)), z=-.85, h=.10); put(add(ball(1), mat('#C8FF9A', .5, emit=4.2, emit_color='#9AF07A')), (0, 52, 17), 4.4); stars(60, c='#C8FFE0')
    st = flat('#4A5A62', .85, noise=('#28343E', 3)); a = np.arctan2(Y, X); pil = add(np.maximum(cyl(.44, 1.2, e=.04) + .03 * np.sin(a * 6) + .02 * np.sin(Z * 13), -(np.abs(np.sin(Z * 4.2)) * .12 - .010)), st); capi = add(box((.72, .72, .16), .05), st); ey = add(ball((.24, .10, .16), (0, -.46, .3)), mat('#D8FF4A', .15, coat=1, emit=2.4, emit_color='#A8F02A')); pu = add(ball((.05, .04, .14), (0, -.56, .3)), flat('#050505', .4)); sp = [(-5.6, .8, 1.6, 0), (5.7, .6, 1.6, 0), (-8, 6, 1.9, 0), (8.2, 6.4, 1.9, 0), (-5.6, 13, 1.7, 0), (5.9, 14, 1.7, 0)]
    for x, y, h, _ in sp: copy(pil, (x, y, h * 1.2 - .7), (1.15, 1.15, h)); copy(capi, (x, y, h * 2.4 - .5), 1.15); copy(capi, (x, y, -.6), 1.2); copy(ey, (x, y, h * 1.0), 1.25); copy(pu, (x, y, h * 1.0), 1.25); lamp((x * .96, y - 1.4, h * 1.3), 55, '#B8FF4A', .3)
    for q in (pil, capi, ey, pu): q.location = AWAY
    te = flat('#3A7A5A', .3, coat=.9, noise=('#1E4A46', 3)); su = flat('#C8E8A8', .5, coat=.5, sss=.2)
    def ten(at, s, rz, seed):
        q = random.Random(seed); pts = curve([(.2, 0, -1.25), (.05 + q.uniform(-.2, .2), 0, -.6), (-.20, 0, 0), (.16, 0, .56), (.52, 0, .74), (.66, 0, .44), (.44, 0, .30)], 40); f = tube(pts, .25, .055); put(add(f, te), at, s, rz=rz); b = None
        for i in range(3, 36, 3): p = np.array(pts[i]); d = np.array(pts[i + 1]) - p; n = np.array([d[2], 0, -d[0]]); n /= np.linalg.norm(n); rr = .25 - .195 * i / 40; c = ball(max(.03, rr * .42), tuple(p + n * rr * .86 + np.array([0, -rr * .30, 0]))); b = c if b is None else np.minimum(b, c)
        put(add(b, su), at, s, rz=rz)
    for i, (at, s, rz) in enumerate((((-4.5, -.6, .7), 1.35, 0), ((4.6, -.8, .7), 1.35, 180), ((-7.0, 2.6, 1.6), 2.2, 20), ((7.4, 2.8, 1.7), 2.3, 165), ((-3.6, 9, 1.4), 2.0, 0), ((3.9, 10, 1.4), 2.0, 180), ((-9.8, -.6, .8), 1.5, 0), ((9.8, -.6, .8), 1.5, 180))): ten(at, s, rz, i)
    bk = add(U(box((.95, .7, .16), .05), box((.9, .66, .10), .02, (.04, 0, 0))), flat('#4A1E7A', .5, coat=.5)); pg = add(box((.88, .72, .11), .02, (.03, 0, 0)), flat('#F0E4C0', .8)); 
    for x, y, z, s, rz in ((-6.6, -2.6, -.35, .8, 20), (-6.5, -2.5, -.08, .7, -10), (6.7, -2.7, -.35, .8, -30), (6.6, -2.6, -.08, .7, 14), (6.8, -2.6, .16, .6, 40)): copy(bk, (x, y, z), s, rz=rz); copy(pg, (x, y, z), s, rz=rz)
    bk.location = pg.location = AWAY; r = rock('#3E4A54', '#222C36'); many(r, [(-7, -2.4, -1.1, 1.6), (7, -2.4, -1.1, 1.6), (-10, 3, -1, 2), (10, 3, -1, 2)]); mist = cloud(flat('#5AC8A0', .9, emit=.25), 9, 4); [copy(mist, (x, y, -.7), (s * 2.4, s, s * .22)) for x, y, s in ((-9, 16, 3), (8, 19, 3.4), (0, 24, 3.2), (-16, 24, 3), (17, 26, 3))]; mist.location = AWAY

def kovboy():
    sky('#5A6AD8', '#2A2E8A', '#0A0C38', .8, (.42, .54, .82)); eye((0, -9, 1.8), (0, 0, 2.3)); sun((50, 0, -36), 1.9, '#A8B8FF'); ground(flat('#9A6A5A', .9, noise=('#6E4844', 1.5)), h=.3, seed=8); put(add(ball(1), mat('#FFF8E0', .5, emit=6)), (-8, 52, 20), 3.4); stars(130)
    ms = flat('#7A4A5E', .9, noise=('#56304A', 3)); me = add(np.maximum(cyl(.8, .8, e=.06) + .05 * np.sin(np.arctan2(Y, X) * 7) + .02 * np.sin(Z * 22) + Z * .10, -Z - .9), ms); [copy(me, (x, y, s * .52 - .8), (s * 1.1, s, s * .75), rz=x * 23) for x, y, s in ((-16, 34, 6), (-3, 42, 5.4), (9, 38, 7), (19, 34, 5.6))]; me.location = AWAY
    wd = flat('#8A5230', .8, noise=('#5E3418', 4)); dk = flat('#4A2A18', .8, noise=('#301808', 4)); wn = mat('#FFD070', .3, emit=5, emit_color='#FFA030')
    for sx, nm in ((-1, 'SALOON'), (1, 'ŞERİF')):
        x = sx * 8.0; y = 4.6; put(add(box((1, 1, 1), .02) + .012 * (np.sin(Z * 32) > .7), wd), (x, y, 1.5), (2.1, 2.8, 2.2)); fx = x - sx * 2.15; put(add(slab([(-1.2, -1), (1.2, -1), (1.2, .4), (.75, .4), (.75, .85), (-.75, .85), (-.75, .4), (-1.2, .4)], .06, .02), wd), (fx, y, 3.6), (2.35, 1.4, 1.25), rz=90)
        put(add(box((1.2, .5, .05), .02), dk), (fx - sx * .9, y, 2.45), (2.35, 2.0, 1.4), rz=90, rx=0); [put(add(cyl(.07, 1.2), dk), (fx - sx * 1.7, y + d, .8), (1.3, 1.3, 1.35)) for d in (-2.5, 0, 2.5)]
        for d in (-1.7, 1.7): put(add(box((.45, .05, .55), .03), wn), (fx - sx * .02, y + d, 1.0), 1.1, rz=90); put(add(U(box((.50, .06, .035), .02), box((.035, .06, .60), .02), D(box((.52, .07, .62), .03), box((.44, 1, .54), .03))), dk), (fx - sx * .06, y + d, 1.0), 1.1, rz=90)
        lamp((fx - sx * 1.4, y - 1.6, 1.2), 160, '#FFB05A', .5)
        for o in text(nm, mat('#FFE0A0', .4, emit=.6), 'ariblk.ttf', fit=(2.9, .62), depth=.05, bevel=.02, at=(0, 0, 0)): o.rotation_euler = (math.pi / 2, 0, math.radians(-sx * 90)); o.location = (fx - sx * .20, y, 3.55)
    cac = add(U(cap((0, 0, -1.2), (0, 0, .8), .24), tube([(0, 0, -.3), (.55, 0, -.2), (.6, 0, .4)], .17), tube([(0, 0, 0), (-.5, 0, .1), (-.55, 0, .6)], .15), k=.06) + .025 * np.abs(np.sin(np.arctan2(Y, X) * 6)), flat('#3E8A5A', .6, coat=.2)); many(cac, [(-5.0, -.6, .8, 1.25, 0), (3.6, 12, 1.0, 1.4, 60), (-3.8, 15, 1.0, 1.4, 150), (9.6, -.6, .8, 1.2, 60)])
    lg = add(cap((-.9, 0, 0), (.9, 0, 0), .15), dk); [copy(lg, (5.3, -1.2, -.42), .72, rz=a) for a in (0, 60, 120)]; lg.location = AWAY; flames((5.3, -1.3, .25), .95); flames((5.0, -1.2, .08), .62); flames((5.65, -1.2, .05), .60); lamp((5.2, -2.0, .8), 420, '#FF8A3A', .4); rk = rock('#8A7A7A', '#5A4E54'); [copy(rk, (5.3 + 1.05 * math.cos(a), -1.2 + .85 * math.sin(a), -.55), .24, rz=a * 57) for a in np.arange(9) * .7]; rk.location = AWAY
    br = add(U(lathe([(.42, -.6), (.54, 0), (.42, .6)]), torus(.49, .035, (0, 0, .33), axis='z'), torus(.49, .035, (0, 0, -.33), axis='z')), wd); many(br, [(-4.1, -2.4, -.12, .92), (-5.1, -2.9, -.12, .92), (7.3, -1.4, -.1, .95), (-6.6, -2.2, -.1, 1)])
    x, y, z = P(); u = np.sqrt(x * x + z * z); an = np.arctan2(z, x); wl = add(U(torus(.9, .08), np.maximum(np.minimum.reduce([np.abs(x * math.sin(q) - z * math.cos(q)) for q in np.arange(6) * math.pi / 6]) - .045, np.maximum(u - .9, np.abs(y) - .05)), cyl(.18, .14, axis='y')), dk); put(wl, (-6.0, -.9, .25), 1.05, rx=-12, rz=16)

def zarlar():
    sky('#3A0E5A', '#5A146A', '#160428', .55, (.42, .54, .82)); eye((0, -9, 2.0), (0, 0, 2.2)); plane(mat('#4A0A6A', .16, coat=1, noise=('#7A1486', 1.2)), -.7); sun((46, 0, 26), 1.6, '#FFD8F0'); go = GOLD(.22); put(add(box((1.2, .05, 1.2), .01), flat('#3A0E5E', .7, noise=('#5A1A80', 1.4))), (0, 16, 5), (20, 1, 6))
    ne = [mat(c, .3, emit=6, emit_color=c) for c in ('#FF3AA8', '#3AE0FF', '#FFC83A')]
    for i, (x, z, s) in enumerate(((-10, 4.6, 2.6), (0, 6.0, 3.6), (10, 4.6, 2.6))):
        for k in range(3): put(add(torus(.95 - .17 * k, .035), ne[(i + k) % 3]), (x, 15.2, z), s)
    [lamp((x, 12, 4), 500, c, 1) for x, c in ((-9, '#FF4AB8'), (0, '#4AD8FF'), (9, '#FFB84A'))]
    c0 = np.maximum(cyl(.55, 1.2, e=.03), -9 + 0 * X); pil = add(c0 + .03 * np.sin(np.arctan2(Y, X) * 10), mat('#8A1E5A', .15, coat=1)); rg = add(U(torus(.62, .09, (0, 0, 1.1), axis='z'), torus(.62, .09, (0, 0, -1.1), axis='z')), go); sp = [(-8.2, 4.6, 0), (8.4, 4.8, 0), (-6.6, 11, 0), (6.8, 11, 0)]
    for x, y, _ in sp: copy(pil, (x, y, 2.6), (1.25, 1.25, 2.8)); copy(rg, (x, y, 2.6), (1.25, 1.25, 2.8))
    pil.location = rg.location = AWAY; dd = {1: [(0, 0)], 2: [(-1, 1), (1, -1)], 3: [(-1, 1), (0, 0), (1, -1)], 4: [(-1, 1), (1, 1), (-1, -1), (1, -1)], 5: [(-1, 1), (1, 1), (0, 0), (-1, -1), (1, -1)], 6: [(-1, 1), (1, 1), (-1, 0), (1, 0), (-1, -1), (1, -1)]}
    f = box((.8, .8, .8), .18); pt = None
    for n, ax, sg in ((1, 1, -1), (6, 1, 1), (2, 2, 1), (5, 2, -1), (3, 0, 1), (4, 0, -1)):
        for a, b in dd[n]:
            q = [0, 0, 0]; o = [i for i in range(3) if i != ax]; q[ax] = sg * .82; q[o[0]] = a * .42; q[o[1]] = b * .42; r = [.165] * 3; r[ax] = .12; s = ball(tuple(r), tuple(q)); pt = s if pt is None else np.minimum(pt, s)
    db = add(f, candy('#E8203A')); wb = add(f, flat('#F8F4FF', .15, coat=1, sss=.2)); wp = add(np.maximum(pt, f - .012), flat('#FFFFFF', .3, coat=.5, emit=.35)); rp = add(np.maximum(pt, f - .012), candy('#E8203A'))
    for i, (x, y, z, s, e) in enumerate(((-5.0, -.2, .75, 1.3, (12, 8, 28)), (5.2, -.4, .75, 1.3, (-10, 14, -34)), (-4.1, -3.0, -.05, .62, (0, 0, 50)), (4.3, -2.9, -.05, .62, (0, 0, 12)), (-6.8, 3.2, 4.6, 1.1, (40, 30, 20)), (6.9, 3.4, 4.9, 1.1, (30, -40, 60)), (-2.4, 11, 5.4, .8, (20, 50, 10)), (2.6, 11, 4.4, .8, (60, 10, 40)))):
        for q in ((db, wp) if i % 2 == 0 else (wb, rp)): copy(q, (x, y, z), s, rx=e[0], ry=e[1], rz=e[2])
    for q in (db, wb, wp, rp): q.location = AWAY
    an = np.arctan2(Y, X); ch = cyl(1, .16, e=.05); body = lambda c: (add(np.maximum(ch, np.abs(((an / math.pi * 4) % 1) - .5) - .32), candy(c)), add(np.maximum(ch + .004, -(np.abs(((an / math.pi * 4) % 1) - .5) - .32)), flat('#FFFFFF', .3, coat=.6)), add(torus(.62, .04, (0, 0, .16), axis='z'), go)); g = random.Random(3)
    for c, st in (('#E8303A', [(-7.3, -1.8, 7), (3.4, -4.2, 2)]), ('#2A6AE8', [(7.5, -1.9, 8), (-3.4, -4.3, 2)]), ('#1EA85A', [(-6.1, -2.9, 4), (6.9, 1.4, 11)]), ('#1A1A24', [(6.3, -3.0, 5), (-7.2, 1.6, 10)])):
        ps = body(c)
        for x, y, n in st:
            for i in range(n):
                dx, dy, rz = g.uniform(-.05, .05), g.uniform(-.05, .05), g.uniform(0, 90)
                for q in ps: copy(q, (x + dx, y + dy, -.60 + i * .19), .58, rz=rz)
        for q in ps: q.location = AWAY
    bl = add(ball(.05), mat('#FFE8B0', .4, emit=9, emit_color='#FFC86A')); [copy(bl, (g.uniform(-12, 12), g.uniform(6, 14), g.uniform(1, 9.5)), g.uniform(.6, 1.6)) for _ in range(90)]; bl.location = AWAY

JOBS = dict(b34=kupler, b35=noel, b36=arena, b37=meksika, b38=cadir, b39=akropol, b40=ates, b41=tiki, b42=gecit, b43=delilik, b44=kovboy, b45=zarlar)
for n, f in JOBS.items():
    if ONLY and n not in ONLY: continue
    R.seed(4); _fl = None
    for o in list(bpy.data.objects):
        if o.type == 'LIGHT': bpy.data.objects.remove(o, do_unlink=True)
    try: f()
    except Exception as e:
        import traceback; print('HATA', n, e); traceback.print_exc(); clear(); continue
    S.render.resolution_percentage = int(os.environ.get('YUZDE', 100)); S.render.filepath = os.path.join(OUT, n + '.jpg'); bpy.ops.render.render(write_still=True); print('ÇİZİLDİ', n); clear()
