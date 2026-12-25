exec(open(__import__('os').path.join(__import__('os').path.dirname(__import__('os').path.abspath(__file__)), 'bg.py'), encoding='utf-8').read())
def maden():
    sky('#120A10', '#1A1018', '#0A0608', .35); eye((0, -9, 1.7), (0, 0, 1.9)); rock = flat('#5A4238', .9, noise=('#2E201C', 1.6)); plane(rock, -.7); r = np.sin(X * 5 + 1) * np.sin(Y * 4) * np.sin(Z * 5) * .10 + np.sin(X * 11) * np.sin(Z * 13 + Y * 9) * .04; b = add(ball(1.0) + r, rock)
    for i in range(46):
        a = R.uniform(-.1, math.pi + .1); y = R.uniform(-3, 16); q = 7.4 + y * .1; s = R.uniform(1.4, 2.8); copy(b, (math.cos(a) * q, y, math.sin(a) * q * .85 - .2), s, rz=R.uniform(0, 360), rx=R.uniform(0, 360))
    for i in range(10): copy(b, (R.uniform(-9, 9), 18, R.uniform(-1, 7)), R.uniform(2.4, 3.6), rz=R.uniform(0, 360), rx=R.uniform(0, 360))
    b.location = (0, -60, 0); w = flat('#9A6430', .8, noise=('#5E3814', 4)); bm = add(box((.16, .16, 1.15), .03), w)
    for y in (0, 5.5, 11):
        for sx in (1, -1): copy(bm, (sx * (4.9 + y * .05), y, 1.8), (1.6, 1.6, 2.4), ry=sx * -4)
        copy(bm, (0, y, 4.4), (1.7, 1.7, 5), ry=90)
    bm.location = (0, -60, 0); cr = add(np.maximum.reduce([np.maximum(np.abs(X * math.cos(a) + Y * math.sin(a)) - .26, (np.abs(X * math.cos(a) + Y * math.sin(a)) * 1.3 + Z - 1.0) * .6) for a in (0, 1.05, 2.1)] + [-.9 - Z]), gem('#4FD8FF')); cr.data.shade_flat()
    for x, y, rr in sides(30, 3.2, 6.6, -1, 13, 5):
        c = rr.choice(['#3FD8FF', '#FF5AB0', '#8E5BFF', '#4FE88A', '#FFC72B']); s = rr.uniform(.5, 1.2); m = mat(c, .05, trans=.3, ior=1.6, coat=1, emit=1.1)
        for k in range(3): copy(cr, (x + rr.uniform(-.4, .4), y + rr.uniform(-.3, .3), s * .5 - .7), (s * rr.uniform(.5, .9),) * 2 + (s * rr.uniform(.7, 1.3),), ry=rr.uniform(-32, 32), rx=rr.uniform(-20, 20), m=m)
        if rr.random() < .3: lamp((x * .9, y - .5, .6), 45, c, .5)
    cr.location = (0, -60, 0); ln = add(box((.2, .2, .3), .05), mat('#FFD88A', .3, emit=9, emit_color='#FFB040')); lc = add(U(box((.26, .26, .05), .02, (0, 0, .34)), box((.26, .26, .05), .02, (0, 0, -.34)), torus(.12, .03, (0, 0, .5))), DARK())
    for x, y in ((-3.4, 0), (3.4, 0), (-2.2, 5.5), (2.2, 5.5)): copy(ln, (x, y, 3.5), 1); copy(lc, (x, y, 3.5), 1); lamp((x, y - .6, 3.2), 260, '#FFB050')
    ln.location = lc.location = (0, -60, 0); rl = add(box((.05, 1.2, .05), .01), SILVER(.4)); sl = add(box((1, .14, .05), .02), w)
    for sx in (-.8, .8): copy(rl, (sx, 4, -.6), (1, 12, 1))
    for i in range(18): copy(sl, (0, -5 + i * 1.1, -.67), (1.2, 1, 1))
    rl.location = sl.location = (0, -60, 0); lamp((0, 13, 3), 600, '#FF9A4A', 1)

def saray():
    sky('#3A0A14', '#7A1A24', '#2A0610', .5); eye((0, -9, 1.9), (0, 0, 2.3)); fl = mat('#8A1424', .25, coat=.8, noise=('#5A0A16', 3)); plane(fl, -.7); wall = flat('#A81E34', .55, noise=('#7E1024', 2)); put(add(box((1.2, .05, 1.2), .01), wall), (0, 12, 4), (14, 1, 6))
    x, y, z = P(); u = np.sqrt(x * x + np.maximum(z, 0) ** 2); arch = add(I(D(box((1.15, .16, 1.2), .02), np.where(z > 0, u - .82, np.abs(x) - .82)), z + 1.15 if False else -1e3 * np.ones_like(x)) if False else D(box((1.15, .16, 1.2), .02), np.where(z > .1, np.sqrt(x * x + (z - .1) ** 2) - .82, np.abs(x) - .82)), flat('#F2E2C0', .4, coat=.3)); rim = add(np.maximum(np.abs(np.where(z > .1, np.sqrt(x * x + (z - .1) ** 2) - .84, np.abs(x) - .84)) - .05, np.abs(y) - .22), GOLD())
    for i in range(5): 
        for q in (arch, rim): copy(q, ((i - 2) * 5.4, 11, 2.6), (2.35, 2, 2.75))
    for sx in (1, -1):
        for y_ in (0, 5):
            for q in (arch, rim): copy(q, (sx * 7.6, y_, 2.6), (2.2, 2, 2.75), rz=90)
    arch.location = rim.location = (0, -60, 0); win = mat('#2A1A4A', .5, emit=.35, emit_color='#5A3A9A'); put(add(box((1.2, .02, 1.2), .01), win), (0, 11.8, 3), (11, 1, 3))
    lale = [(x_, z_) for x_, z_ in smooth([(0, -.5), (.34, -.34), (.46, .08), (.40, .62), (.20, .22), (0, .72), (-.20, .22), (-.40, .62), (-.46, .08), (-.34, -.34)], 5)]; t = add(slab(lale, .05, .03, puff=.08), GOLD(.2))
    for i in range(-3, 4): copy(t, (i * 2.7 , 10.6, 6.6), .8)
    t.location = (0, -60, 0); gl = add(D(lathe([(.1, -.55), (.42, -.35), (.52, 0), (.34, .3), (.40, .5)]), lathe([(.05, -.45), (.36, -.28), (.46, 0), (.28, .3), (.34, .7)])), mat('#FFD890', .2, trans=.3, emit=1.1, emit_color='#FFA840')); ch = add(cap((0, 0, .5), (0, 0, 1.3), .015), GOLD()); ri = add(U(torus(.41, .05, (0, 0, .5), axis='z'), ball(.08, (0, 0, -.6))), GOLD())
    for xx, yy, zz, s in [(-4.4, 1, 5, 1.1), (4.4, 1, 5, 1.1), (-6, 6, 5.4, 1.2), (6, 6, 5.4, 1.2), (0, 7, 6.2, 1.4), (-2.6, 9, 5.6, 1), (2.6, 9, 5.6, 1)]:
        for q in (gl, ch, ri): copy(q, (xx, yy, zz), s if q is not ch else (s, s, s * 3) if False else s)
        lamp((xx, yy - .6, zz - .5), 70, '#FFC080', .5)
    gl.location = ch.location = ri.location = (0, -60, 0); sun((35, 0, 10), 1.6, '#FFE0C0'); car = add(slab([(-1, -1.2), (1, -1.2), (1, 1.2), (-1, 1.2)], .02, .02), mat('#24489A', .8)); put(car, (0, 2, -.68), (2.6, 1, 6), rx=90); put(add(slab([(-1, -1.2), (1, -1.2), (1, 1.2), (-1, 1.2)], .02, .02), GOLD(.4)), (0, 2, -.70), (2.8, 1, 6.2), rx=90)

def kasaba():
    sky('#E8602A', '#FFB45A', '#6A3A9A', .9, (.44, .53, .82)); sun((66, 0, -58), 3.6, '#FFB070'); eye((0, -9, 1.6), (0, 0, 2.2)); plane(flat('#D89A5A', .9, noise=('#B4743A', 2)), -.7); ms = flat('#C8623A', .8, noise=('#8E3A20', 3)); me = add(np.maximum(cyl(.8, .8, e=.06) + .05 * np.sin(np.arctan2(Y, X) * 7) + (Z * .10), -Z - .9), ms)
    for x, y, s in [(-10, 30, 6), (-2, 38, 5), (9, 32, 7), (17, 36, 6)]: copy(me, (x, y, s * .55 - .8), (s, s, s * .75), rz=x * 20)
    me.location = (0, -60, 0); wd = lambda c, d: flat(c, .8, noise=(d, 4)); cols = [('#A8683A', '#74421C'), ('#8E5A3A', '#5E3418'), ('#B88A4A', '#84581E'), ('#9A4A34', '#6A2A18')]; k = 0
    for sx in (1, -1):
        for i in range(4):
            y = -.5 + i * 4.4; x = sx * (6.6 + i * .15); h = R.uniform(1.7, 2.2); m = wd(*cols[k % 4]); k += 1; put(add(box((1, 1, 1), .02) + .012 * (np.sin(Z * 32) > .7), m), (x, y, h - .7), (1.6, 2, h)); put(add(slab([(-1, -1), (1, -1), (1, .5), (.55, .5), (.55, .9), (-.55, .9), (-.55, .5), (-1, .5)], .06, .02), m), (x - sx * 1.6, y, 2 * h - .1), (2, 1, .8), rz=90)
            put(add(box((.9, 1, .06), .02), wd('#7A4A2A', '#4E2A12')), (x - sx * 2.3, y, 1.75), (1, 2, 1), ry=sx * 10)
            for dy in (-1.7, 1.7): put(add(cyl(.07, 1.2), wd('#6A3E20', '#44240E')), (x - sx * 3, y + dy, .5), 1)
            put(add(box((.05, .42, .5), .03), mat('#FFD070', .4, emit=2.2, emit_color='#FFA030')), (x - sx * 1.62, y - .9, .75), 1); put(add(box((.05, .4, .75), .03), wd('#5A3018', '#38190A')), (x - sx * 1.62, y + .8, .1), 1)
    cac = add(U(cap((0, 0, -1.2), (0, 0, .8), .22), tube([(0, 0, -.3), (.55, 0, -.2), (.6, 0, .4)], .15), tube([(0, 0, 0), (-.5, 0, .1), (-.55, 0, .6)], .14), k=.06) + .02 * np.abs(np.sin(np.arctan2(Y, X) * 6)), flat('#4F8A3A', .7)); put(cac, (-3.7, 2, .6), 1.1); copy(cac, (3.9, 4, .8), 1.25, rz=30); copy(cac, (1.6, 14, .8), 1.3); brl = add(U(lathe([(.42, -.6), (.52, 0), (.42, .6)]), torus(.47, .03, (0, 0, .35), axis='z'), torus(.47, .03, (0, 0, -.35), axis='z')), wd('#9A5E2C', '#643610')); put(brl, (-3.6, -1.8, -.15), .9); copy(brl, (3.7, -2.2, -.15), .9); s_ = add(ball(1), mat('#FFE8B0', .5, emit=5)); put(s_, (2, 60, 6), 3.4)

def alev():
    sky('#3A0400', '#7A0E00', '#120000', .6, (.42, .52, .78)); eye((0, -9, 1.7), (0, 0, 2)); plane(mat('#2A0604', .12, coat=1), -.7)
    def flame(seed):
        r = random.Random(seed); f = ball((.34, .3, .36), (0, 0, -.7))
        for i in range(4): x0 = r.uniform(-.25, .25); f = U(f, tube([(x0, 0, -.7), (x0 + r.uniform(-.25, .25), 0, -.1), (x0 + r.uniform(-.3, .3), 0, r.uniform(.3, 1.05))], .26, .02), k=.12)
        return f
    fs = [flame(i) for i in range(4)]; outs = [add(f, mat('#FF3A0A', .6, emit=2.2, emit_color='#FF2A00')) for f in fs]; ins = [add(np.maximum(f + .10, Z - .3), mat('#FFC020', .6, emit=5, emit_color='#FFA010')) for f in fs]
    for i in range(46):
        s = 1 if i % 2 else -1; y = R.uniform(-2, 13); x = s * R.uniform(3.6, 9) if y < 7 else R.uniform(-10, 10); k = i % 4; sc = R.uniform(1, 2.2); a = (x, y, sc * .8 - .7); rz = R.uniform(-30, 30); h = R.uniform(1, 1.7); copy(outs[k], a, (sc, sc, sc * h), rz=rz); copy(ins[k], (x, y - .35 * sc, sc * .7 - .7), (sc * .8, sc * .8, sc * h * .8), rz=rz)
    for q in outs + ins: q.location = (0, -60, 0)
    e = add(ball(.5), mat('#FFB030', .5, emit=8, emit_color='#FF8010'))
    for i in range(70): copy(e, (R.uniform(-10, 10), R.uniform(0, 12), R.uniform(0, 8)), R.uniform(.02, .09))
    e.location = (0, -60, 0); lamp((0, -3, 6), 500, '#FF7A30', 1)

def lokum():
    sky('#FFA8C8', '#FFD0C8', '#4FB8D0', .9, (.44, .54, .82)); sun((46, 0, 34), 1.9, '#FFF0E0'); eye((0, -9, 1.7), (0, 0, 2.2)); plane(flat('#F6C2D4', .8), -.7); hills(flat('#F0B4CC', .7, sss=.2), 24, 7, 4.5, -1.4, 22, 5, .6); hills(flat('#D8F0C8', .7, sss=.2), 15, 6, 2.6, -1.2, 15, 7, .6)
    dome = add(np.maximum(U(ball((.9, .9, .8), (0, 0, -.2)), cap((0, 0, .5), (0, 0, 1.0), .05, .02), k=.05), -.35 - Z), mat('#E8709E', .3, coat=.6)); body = add(box((.95, .95, .6), .08), flat('#F2DCC8', .5)); mina = add(U(cyl(.14, 1.2), cyl(.22, .05, (0, 0, .4))), flat('#FFF6EC', .5)); cone = add(lathe([(.18, 0), (.02, .7)]), mat('#7AB8C8', .3, coat=.6))
    for x, y, s in [(0, 21, 3.2), (-7, 19, 2.2), (7.5, 19, 2.3), (-13, 23, 2.4), (13.5, 22, 2.4)]:
        copy(body, (x, y, .4 * s), s); copy(dome, (x, y, 1.35 * s), s)
        for dx in (-1.35, 1.35): copy(mina, (x + dx * s, y, 1.3 * s), (s * .8, s * .8, s * 1.25)); copy(cone, (x + dx * s, y, 2.75 * s), s * .8)
    for q in (dome, body, mina, cone): q.location = (0, -60, 0)
    cube = add(box((.8, .8, .62), .16), mat('#FF7FB0', .2, sss=.4, coat=.5)); su = add(U(*[ball((R.uniform(.1, .2),) * 2 + (.05,), (R.uniform(-.55, .55), R.uniform(-.55, .55), .61)) for _ in range(26)], k=.04), flat('#FFFFFF', .9, emit=.2))
    for x, y, r in sides(26, 3.5, 9.5, -2, 9, 11):
        s = r.uniform(.5, 1.1); rz = r.uniform(0, 90); m = mat(r.choice(['#FF7FB0', '#A8DB5A', '#FFD04A', '#FFFFFF', '#6AD8C8', '#FF9A6A']), .2, sss=.4, coat=.5); copy(cube, (x, y, s * .62 - .7), s, rz=rz, m=m); copy(su, (x, y, s * .62 - .7), s, rz=rz)
        if r.random() < .5: s2 = s * .75; copy(cube, (x + .1, y, s * 1.24 + s2 * .62 - .7), s2, rz=rz + 30, m=mat(r.choice(['#FFB0CC', '#C8F08A', '#FFE48A']), .2, sss=.4, coat=.5)); copy(su, (x + .1, y, s * 1.24 + s2 * .62 - .7), s2, rz=rz + 30)
    cube.location = su.location = (0, -60, 0); c = cloud(flat('#FFFFFF', .9, emit=.3), 9)
    for x, y, z, s in [(-11, 30, 11, 2.8), (10, 32, 12, 3.2)]: copy(c, (x, y, z), (s * 1.7, s, s))
    c.location = (0, -60, 0)

def senlik():
    sky('#FFE48A', '#FFF4C0', '#4FC0FF', 1.05, (.46, .54, .84)); sun((46, 0, 34), 3.4); eye((0, -9, 1.7), (0, 0, 2.2)); plane(flat('#8FD84A', .9, noise=('#6AB82E', 3)), -.7); hills(flat('#A8E05A', .8), 24, 7, 4.5, -1.6, 22, 5, .6); hills(flat('#7FCB4A', .8), 15, 6, 2.8, -1.4, 15, 7, .6)
    tr = add(cap((0, 0, -1.2), (0, 0, .2), .16, .11), flat('#9A6236', .8)); lf = add(U(ball(.66, (0, 0, .5)), ball(.5, (.5, 0, .3)), ball(.5, (-.5, .1, .32)), ball(.44, (.1, -.2, .95)), k=.08), flat('#3FA83A', .8, noise=('#2A8A2E', 4))); fr = add(ball(.12), candy('#FF4A2A'))
    for x, y, s in [(-6, 1.6, 1.8), (6.2, 1.4, 1.9), (-9, 5, 2.2), (9.4, 5, 2.3), (-5.4, 8, 2), (5.6, 8.4, 2)]:
        copy(tr, (x, y, s * 1.15 - .7), s); copy(lf, (x, y, s * 1.15 - .7), s); m = candy(R.choice(['#FF4A2A', '#FF9A1A', '#FFE02B', '#B84BFF']))
        for i in range(9): a, b = R.uniform(-1.5, 1.5), R.uniform(-.7, .9); copy(fr, (x + math.sin(a) * .62 * s, y - math.cos(a) * .62 * s, s * (1.15 + .5 + b * .55) - .7), s * 1.1, m=m)
    tr.location = lf.location = fr.location = (0, -60, 0); fl = add(slab([(-.3, .3), (.3, .3), (0, -.45)], .02, .01), flat('#FF5A5A', .5)); cs = ['#FF5A7A', '#FFC72B', '#4FB8FF', '#7BE05A', '#B06BFF']
    for row, (y, z) in enumerate(((3, 6), (7, 7.4))):
        pts = [(-9 + i * .9, z - 1.3 * (1 - ((i % 10) / 5 - 1) ** 2)) for i in range(21)]
        for i, (x, z_) in enumerate(pts): copy(fl, (x, y, z_), .85, m=flat(cs[i % 5], .5))
        for (a, b), (c_, d) in zip(pts, pts[1:]): o = add(cap((-1, 0, 0), (1, 0, 0), .03), flat('#FFFFFF', .6)); L = math.hypot(c_ - a, d - b); put(o, ((a + c_) / 2, y, (b + d) / 2 + .25), (L / 2, .6, .6), ry=-math.degrees(math.atan2(d - b, c_ - a)))
    fl.location = (0, -60, 0)
    ba = add(U(ball((.42, .42, .52)), cap((0, 0, -.5), (0, 0, -.62), .05, .08)), candy('#FF4A7A'))
    for i in range(12): copy(ba, (R.choice([-1, 1]) * R.uniform(3.6, 10), R.uniform(3, 12), R.uniform(3.6, 7.4)), R.uniform(.7, 1.1), m=candy(R.choice(cs)))
    ba.location = (0, -60, 0)

def gok():
    sky('#FF8A5A', '#FFC48A', '#1F3A9A', 1.0, (.42, .52, .84)); sun((66, 0, 40), 2.6, '#FFC090'); eye((0, -9, 3), (0, 0, 3.8), 26); c = cloud(flat('#FFE8E0', .9, sss=.2, emit=.18), 11)
    for i in range(30): s = R.uniform(1, 2.8); y = R.uniform(4, 30); copy(c, (R.uniform(-20, 20), y, R.uniform(-2.6, 0) - y * .02), (s * 1.8, s, s * .8), rz=R.uniform(0, 360))
    for i in range(9): s = R.uniform(1, 2.2); copy(c, (R.uniform(-20, 20), R.uniform(22, 34), R.uniform(7, 15)), (s * 2.4, s, s * .5), rz=R.uniform(-10, 10))
    c.location = (0, -60, 0)

def kale():
    sky('#3A2A7A', '#7A5AC0', '#0E0A38', .8, (.42, .52, .82)); sun((44, 0, 40), 1.8, '#C8C0FF'); eye((0, -9, 1.8), (0, 0, 2.8)); plane(flat('#3A6A4A', .9, noise=('#245236', 2)), -.7); hills(flat('#3A4A8A', .9), 26, 8, 5, -1.6, 24, 5, .7); hills(flat('#2F5A5A', .9), 15, 6, 3, -1.6, 15, 7, .6); st = flat('#8A84A8', .8, noise=('#5E5880', 5)); x, y, z = P(); br = .02 * (np.sin(Z * 38) > .86) + .02 * (np.sin(np.arctan2(Y, X) * 14 + np.floor(Z * 6) * 1.6) > .92); tw = add(U(cyl(.5, 1.15, e=.02) + br, cyl(.6, .14, (0, 0, 1.05), e=.02)), st); cn = add(lathe([(.72, -.5), (.62, -.45), (.03, .9)]), flat('#C8384A', .6, noise=('#8E1E30', 5))); w = add(slab([(-.12, -.25), (.12, -.25), (.12, .1), (0, .25), (-.12, .1)], .05, .02), mat('#FFD070', .4, emit=4, emit_color='#FFA030'))
    for x_, y_, s, h in [(-6.2, 2, 1.7, 1.5), (6.4, 2, 1.7, 1.6), (-9, 7, 2, 2.2), (9.4, 7, 2, 2.1), (-4.6, 12, 1.8, 2.2), (4.8, 12, 1.8, 2.4)]:
        copy(tw, (x_, y_, 1.15 * s * h - .7), (s, s, s * h)); copy(cn, (x_, y_, 2.3 * s * h - .7 + .62 * s), s)
        for k in range(2): copy(w, (x_ + (-.2 if x_ > 0 else .2) * s, y_ - .5 * s, (.9 + k * .8) * s * h - .7), s)
    for q in (tw, cn, w): q.location = (0, -60, 0)
    mo = add(ball(1), mat('#F0E8FF', .5, emit=2.2)); put(mo, (6, 60, 22), 4)

def saha():
    sky('#0A1430', '#16285A', '#050A1C', .7, (.42, .52, .8)); eye((0, -9, 1.5), (0, 0, 1.75), 32); x, y, z = P(); g1 = flat('#3FAE3F', .9, noise=('#379A38', 9)); g2 = flat('#2F9634', .9, noise=('#298A30', 9))
    for i in range(12): p = plane(g1 if i % 2 else g2, -.7, 1, (0, -8 + i * 2)); p.scale = (60, 2, 1)
    wh = flat('#FFFFFF', .7, emit=.3)
    for a in [((0, 2.2, -.69), (40, .10)), ((0, -3.6, -.69), (13, .09)), ((-6.5, -.7, -.69), (.09, 5.8)), ((6.5, -.7, -.69), (.09, 5.8))]: p = plane(wh, a[0][2], 1, a[0][:2]); p.scale = (a[1][0], a[1][1], 1)
    post = add(cap((0, 0, -1.2), (0, 0, 1.2), .06), mat('#FFFFFF', .3, coat=.6, emit=.25))
    for sx in (-1, 1): copy(post, (sx * 3.9, 2.2, .75), (1.4, 1.4, 1.21))
    copy(post, (0, 2.2, 2.2), (1.4, 1.4, 3.25), ry=90); post.location = (0, -60, 0); net = mat('#E8F0FF', .6, emit=.15); n1 = add(cap((0, 0, -1.2), (0, 0, 1.2), .04), net)
    for i in range(27): u = -3.9 + i * .3; copy(n1, (u, 3.9, .7), (.3, .3, 1.16)); copy(n1, (u, 3.05, 2.18), (.3, .3, .72), rx=90)
    for j in range(10): copy(n1, (0, 3.9, -.6 + j * .3), (.3, .3, 3.25), ry=90)
    for sx in (-1, 1):
        for j in range(10): copy(n1, (sx * 3.9, 3.05, -.6 + j * .3), (.3, .3, .72), rx=90)
        for j in range(6): copy(n1, (sx * 3.9, 2.4 + j * .3, .7), (.3, .3, 1.16))
    n1.location = (0, -60, 0); hd = add(U(ball(.32, (0, 0, .45)), ball((.42, .3, .5), (0, 0, -.2)), k=.05), flat('#FFFFFF')); ms = [flat(c, .8) for c in ('#E23A3F', '#FFFFFF', '#2A4A8A', '#FFC72B', '#E8A878', '#D42A33')]; hs = []
    for m in ms: hs.append(copy(hd, (0, -60, 0), m=m))
    hd.location = (0, -60, 0)
    for r in range(9):
        for i in range(62): q = bpy.data.objects.new('t', R.choice(hs).data); S.collection.objects.link(q); q.location = (-19 + i * .62 + (r % 2) * .3, 12 + r * .9, .9 + r * .62); q.scale = (.62,) * 3
    put(add(box((1, .05, .5), .02), flat('#1A2A5A', .5)), (0, 10.6, -.1), (22, 1, 1.4)); lm = mat('#FFFFFF', .3, emit=14)
    for sx in (-1, 1):
        put(add(cyl(.08, 1.2), DARK()), (sx * 10.5, 13, 5.5), (2, 2, 4)); 
        for i in range(4):
            for j in range(3): put(add(ball(.3), lm), (sx * 10.5 + (i - 1.5) * .8, 12.6, 9.2 + j * .7), 1)
        l = bpy.data.lights.new('s', 'AREA'); l.size = 4; l.energy = 2600; o = bpy.data.objects.new('s', l); S.collection.objects.link(o); o.location = (sx * 9, 2, 10); o.rotation_euler = (Vector((0, 1, 0)) - Vector(o.location)).to_track_quat('-Z', 'Y').to_euler()
    lamp((0, -8, 5), 500, '#FFFFFF', 2)
S.render.resolution_x, S.render.resolution_y = 512, 1024
def tall(f, **k):
    def g(): f(); eye(**k)
    return g
def bogaz():
    sky('#FF8A5A', '#FFB87A', '#3A3A8A', 1.0, (.43, .53, .80)); sun((70, 0, 60), 2.4, '#FFB080'); w = mat('#2A4A8A', .10, coat=1, noise=('#1A2A5A', 1.2)); plane(w, -.7, 200, (0, 80)); hills(flat('#3A3A6A', .9), 60, 12, 9, -3, 60, 3, .5); hills(flat('#2A2A50', .9), 44, 7, 5, -2.4, 44, 5, .5); dk = flat('#2A2440', .8); re = flat('#8A2A3A', .7)
    for sx in (-9, 9):
        for q in (-.7, .7): put(add(box((.16, .2, 1.2), .03), re), (sx + q, 34, 4.2), (1.4, 1.4, 4.4))
        for z_ in (3, 6, 8.4): put(add(box((.8, .15, .12), .03), re), (sx, 34, z_), (1.3, 1.3, 1.6))
    put(add(box((1.2, .2, .07), .02), re), (0, 34, 2.4), (30, 2, 2)); pts = [(-9, 8.8), (-6, 5.6), (-3, 3.7), (0, 3.0), (3, 3.7), (6, 5.6), (9, 8.8)]
    f = add(cap((-1, 0, 0), (1, 0, 0), .05), re); all_ = pts + [(9, 8.8), (24, 2.4)]
    for a, b in list(zip(pts, pts[1:])) + [((9, 8.8), (26, 2.4)), ((-26, 2.4), (-9, 8.8))]: L = math.hypot(b[0] - a[0], b[1] - a[1]); copy(f, ((a[0] + b[0]) / 2, 34, (a[1] + b[1]) / 2), (L / 2, 1.6, 1.6), ry=-math.degrees(math.atan2(b[1] - a[1], b[0] - a[0])))
    for x in np.arange(-8, 8.1, 1): z1 = 3.0 + 5.8 * (abs(x) / 9) ** 2; copy(f, (x, 34, (2.4 + z1) / 2), ((z1 - 2.4) / 2, .8, .8), ry=90)
    f.location = (0, -60, 0); ku = add(U(cyl(.5, .5, (0, 0, -.5)), lathe([(.62, 0), (.5, .1), (.03, .95)])), flat('#F0D8C0', .6)); put(ku, (3.4, 12, .7), 1.5); put(add(box((1, .8, .3), .1), dk), (3.4, 12, -.5), (2.6, 2, 1)); s_ = add(ball(1), mat('#FFE0A0', .5, emit=5)); put(s_, (-5, 70, 7), 3)
    b = add(U(ball((1, .3, .22), (0, 0, -.2)), box((.5, .2, .16), .04, (0, 0, .08)), cyl(.09, .2, (.1, 0, .3))), flat('#F4F0EC', .5)); put(b, (-2.6, 14, -.3), 1.3); eye((0, -9, 3.2), (0, 0, 4.6), 26)
def laleler():
    sky('#BFE8FF', '#E8F8FF', '#4FAEFF', 1.05, (.46, .53, .82)); sun((50, 0, 30), 3.4); plane(flat('#5AA83A', .9, noise=('#3F8A2A', 3)), -.7); hills(flat('#7FCB5A', .8), 40, 9, 6, -2, 36, 3, .5); pet = add(U(slab(smooth([(0, -.55), (.26, -.30), (.30, .15), (.08, .72), (-.10, .72), (-.26, .15), (-.22, -.30)], 6), .12, .1, at=(.24, .06, .42), ry=12, puff=.24), slab(smooth([(0, -.55), (.22, -.30), (.26, .15), (.10, .72), (-.08, .72), (-.30, .15), (-.26, -.30)], 6), .12, .1, at=(-.24, .06, .42), ry=-12, puff=.24), slab(smooth([(0, -.58), (.30, -.32), (.32, .10), (0, .78), (-.32, .10), (-.30, -.32)], 6), .12, .1, at=(0, -.16, .38), puff=.28)), candy('#FF2F5E')); st = add(U(cap((0, 0, -.1), (.04, 0, -1.2), .06), slab(smooth([(0, -.6), (.16, -.2), (.42, .56), (.02, .22), (-.10, -.2)], 6), .06, .05, at=(.16, -.02, -.5), puff=.16)), candy('#4FC23A')); ms = [candy(c) for c in ('#FF2F5E', '#FFC72B', '#FF7AB8', '#8E4BF0', '#FFFFFF', '#FF6A2A')]
    for r in range(22):
        y = -5.4 + r * 1.25; m = ms[(r // 2) % 6]
        for i in range(17): x = (i - 8) * (.8 + r * .06) + R.uniform(-.15, .15); s = R.uniform(.62, .8); copy(pet, (x, y, .32), s, rz=R.uniform(-20, 20), m=m); copy(st, (x, y, .32), s, rz=R.uniform(0, 360))
    pet.location = st.location = (0, -60, 0); c = cloud(flat('#FFFFFF', .9, emit=.3), 9)
    for x, y, z, s in [(-6, 40, 14, 3), (6, 42, 20, 3.4), (-2, 44, 26, 3)]: copy(c, (x, y, z), (s * 1.7, s, s))
    c.location = (0, -60, 0); eye((0, -9, 2.6), (0, 0, 3.0), 30)
JOBS = dict(w0=bogaz, w2=tall(seker, at=(0, -9, 1.7), look=(0, 0, 3.4), lens=24), w5=laleler)
for n, f in JOBS.items():
    if ONLY and n not in ONLY: continue
    R.seed(4)
    for o in list(bpy.data.objects):
        if o.type == 'LIGHT': bpy.data.objects.remove(o, do_unlink=True)
    f(); S.render.filepath = os.path.join(OUT, n + '.jpg'); bpy.ops.render.render(write_still=True); print('ÇİZİLDİ', n); clear()
