"""Üçüncü slot grubunun arka planları (b58 … b63). Yardımcılar bg5.py ve bg6.py'den gelir."""
import os as _o
_src = open(_o.path.join(_o.path.dirname(_o.path.abspath(__file__)), 'bg6.py'), encoding='utf-8').read(); exec(_src[:_src.index('\nJOBS = ')])
def fern(a, b): return add(np.minimum.reduce([slab(smooth([(0, 0), (.13, .30), (.10, .70), (0, 1.0), (-.10, .70), (-.13, .30)], 4), .02, .015, at=(0, 0, -.7), ry=t, rx=-22 - 12 * (i % 3), puff=.04) for i, t in enumerate(np.linspace(-74, 74, 9))]), flat(a, .6, coat=.3, bottom=b))

def merdiven():
    # Günbatımında şelaleli vadi: ortada dev basamaklar, iki yanda oymalı taş başlar.
    sky('#FFD08A', '#F08A6A', '#4A4AA0', .95, (.42, .54, .84)); sun((58, 0, -28), 3.2, '#FFD0A0'); eye((0, -9, 1.9), (0, 0, 2.9)); ground(flat('#4E8A4A', .9, noise=('#2C5C34', 1.8)), h=.35, seed=4); g = random.Random(9)
    st = flat('#D0A878', .85, noise=('#B88C5E', 2)); go = mat('#FFC83A', .2, .75, coat=.6, emit=.3, emit_color='#FF9A1A'); put(add(ball(1), mat('#FFE0A0', .5, emit=7, emit_color='#FFC070')), (-9, 58, 15), 3.4)
    for i in range(11): put(add(box((1, 1, .5), .04) + .008 * (np.sin(X * 34) > .85), st), (0, 9 + i * 1.7, -.6 + i * .78), (4.6 - i * .16, 1.2, .8)); [put(add(box((.16, .6, .22), .04), go), (s * (4.9 - i * .16), 8.6 + i * 1.7, -.1 + i * .78), 1.6) for s in (-1, 1)]
    put(add(D(box((1.1, .5, .95), .04), box((.42, 2, .62), .03, (0, 0, -.35))), st), (0, 29, 10.0), (3.4, 2.4, 2.7)); put(add(box((1.2, .6, .12), .03), mat('#2AB8A8', .5)), (0, 29, 12.9), (3.4, 2.4, 2.0)); put(add(box((.42, .02, .62), .01), mat('#FFD060', .3, emit=5, emit_color='#FF9A2A')), (0, 28.6, 9.1), 3.3)
    ka = rock('#8A6A54', '#6A4C3E'); [copy(ka, (s * g.uniform(8.5, 17), y, g.uniform(-1, 5)), (g.uniform(2.4, 4), 2.6, g.uniform(3.5, 7)), rz=g.uniform(0, 90)) for y in (9, 14, 19, 25) for s in (-1, 1) for _ in range(2)]; [copy(ka, (s * x, y, z), q, rz=30 * i) for s in (-1, 1) for i, (x, y, z, q) in enumerate(((7.4, 10.5, 2.4, (2.6, 1.7, 4.2)), (8.6, 10.2, 6.6, (3.0, 1.8, 2.4)), (5.9, 11.5, .6, (1.8, 1.5, 2.6))))]; ka.location = AWAY
    su = add(np.maximum(np.abs(Y) - .05 + .02 * np.sin(X * 19 + np.sin(Z * 3)), np.maximum(np.abs(X) - .55 - .05 * np.sin(Z * 5), np.abs(Z) - 1.15)), mat('#D8F4FF', .2, coat=1, emit=.7, emit_color='#A8E0FF', noise=('#5AB0E8', 5))); [copy(su, (s * 7.3, 7.6, 3.5), (1.35, 1, 3.9)) for s in (-1, 1)]; su.location = AWAY
    si = cloud(flat('#F0FAFF', .9, sss=.4, emit=.4), 9, 3); many(si, [(s * x, 5.8, -.6, q) for s in (-1, 1) for x, q in ((6.8, .8), (8.0, 1.0), (6.1, .5))])
    for s in (-1, 1):
        f = add(U(D(U(box((.62, .5, .80), .18), box((.74, .56, .18), .06, (0, 0, .78))), U(mirror(box((.17, .14, .11), .04, (.26, -.50, .22))), box((.36, .12, .13), .05, (0, -.50, -.44)))), box((.13, .14, .26), .06, (0, -.52, -.04)), mirror(torus(.17, .06, (.66, 0, -.10), axis='x'))), flat('#C89A68', .85, noise=('#A87C50', 2))); put(f, (s * 4.75, .9, .70), 1.35, rz=-s * 16); put(add(mirror(ball((.13, .07, .08), (.26, -.44, .22))), mat('#2AF0C8', .1, emit=5, emit_color='#1AE0B0')), (s * 4.75, .9, .70), 1.35, rz=-s * 16)
        for i in range(5): put(add(slab([(-.09, 0), (.09, 0), (.13, .5), (0, .72), (-.13, .5)], .04, .02, puff=.1), mat(('#E8402A', '#2AB8A8', '#FFC83A')[i % 3], .4, coat=.6)), (s * 4.75 + (i - 2) * .30, 1.1, 1.92), 1.25, ry=(i - 2) * 16)
        mesale((s * 3.5, 3.8, .9), 1.15, '#FF9A3A', 160)
    lv = [fern('#3AA84A', '#0E4A2A'), fern('#8AC84A', '#2A6A24'), fern('#1E8A6A', '#0A3A34')]
    for i in range(58): s = 1 if i % 2 else -1; y = g.uniform(-3.9, 7); copy(lv[i % 3], (s * g.uniform(4.6 + max(0, y) * .2, 9.6 + max(0, y) * .3), y, g.uniform(-.2, .5)), g.uniform(.9, 1.7), rz=g.uniform(-50, 50))
    for q in lv: q.location = AWAY
    many(cloud(flat('#FFD8C0', .9, sss=.3, emit=.3), 9), [(16, 46, 17, 4), (4, 50, 20, 3)])

def kristal():
    # Mücevher ustasının mağarası: iri kristaller, sarkıtlar, altın tezgâh.
    sky('#3A1A6A', '#1A0E42', '#0A0626', .55); eye((0, -9, 1.9), (0, 0, 2.6)); ground(flat('#3A2A6A', .7, coat=.3, noise=('#1E1440', 1.8)), h=.45, seed=3); g = random.Random(12); ka = rock('#4A3A82', '#221A4A')
    for i in range(26): s = 1 if i % 2 else -1; y = g.uniform(4, 22); copy(ka, (s * g.uniform(7 + y * .25, 13 + y * .4), y, g.uniform(-1, 9)), (g.uniform(2, 4), 2.4, g.uniform(2.4, 4.6)), rz=g.uniform(0, 180))
    for i in range(15): copy(ka, (g.uniform(-15, 15), g.uniform(12, 24), g.uniform(11, 14)), (g.uniform(2.4, 4.4), 2.4, g.uniform(2.0, 3.4)), rz=g.uniform(0, 180))
    put(add(ball(1), mat('#9A6AF0', .5, emit=1.1, emit_color='#5A2AD8')), (0, 34, 5), (17, 1, 10)); put(add(ball(1), mat('#E8C8FF', .5, emit=2.2, emit_color='#A07AFF')), (0, 33, 4), (8, 1, 5)); ka.location = AWAY; sr = add(lathe([(.03, -1.15), (.12, -.4), (.30, .6), (.42, 1.1)]), flat('#5A4A9A', .7, noise=('#2E2260', 3))); [copy(sr, (g.uniform(-13, 13), g.uniform(6, 18), g.uniform(8.4, 11)), (g.uniform(.8, 1.5),) * 2 + (g.uniform(1.4, 3),)) for _ in range(22)]; sr.location = AWAY
    kr = add(slab([(0, 1.15), (.32, .55), (.28, -1.0), (-.28, -1.0), (-.32, .55)], .24, .04, puff=.12), candy('#FFFFFF')); cs = ('#FF3A6A', '#8A4AFF', '#2A9AFF', '#2AE08A', '#FF9A2A', '#FFD83A', '#FF6AC8')
    for i in range(20):
        s = 1 if i % 2 else -1; y = g.uniform(-2.2, 9); x = s * g.uniform(.62, 1.0) * (9 + y) * .60; c = cs[i % 7]; m = mat(c, .05, coat=1, trans=.3, emit=.9, emit_color=c)
        for k in range(5): q = g.uniform(.5, 1.5) * (1.3 if y > 2 else .9); copy(kr, (x + g.uniform(-.7, .7), y + g.uniform(-.4, .4), q * .6 - .9), q, ry=(k - 2) * 19 + g.uniform(-6, 6), rz=g.uniform(-40, 40), m=m)
        if i < 8: lamp((x, y - 1.0, 1.0), 120, c, .5)
    for i in range(9): c = cs[(i * 3) % 7]; copy(kr, (g.uniform(-11, 11), g.uniform(9, 16), g.uniform(8, 10.5)), g.uniform(.8, 1.6), ry=180 + g.uniform(-24, 24), m=mat(c, .05, coat=1, emit=1.2, emit_color=c))
    kr.location = AWAY; go = GOLD(.16); sa = add(U(box((.92, .5, .42), .08), box((.98, .56, .09), .04, (0, 0, .30))), mat('#7A3E1A', .45, coat=.6, noise=('#4A220E', 5)))
    for s in (-1, 1): put(sa if s < 0 else add(U(box((.92, .5, .42), .08), box((.98, .56, .09), .04, (0, 0, .30))), mat('#7A3E1A', .45, coat=.6, noise=('#4A220E', 5))), (s * 4.0, -.9, -.25), 1.15, rz=s * 14); put(add(U(*[box((.05, .53, .44), .02, (x, 0, 0)) for x in (-.7, .7)], box((.14, .06, .16), .03, (0, -.52, .16))), go), (s * 4.0, -.9, -.25), 1.17, rz=s * 14); r = np.random.RandomState(5 + s); [put(add(ball(1.0), mat(cs[k % 7], .05, coat=1, trans=.3, emit=.4, emit_color=cs[k % 7])), (s * 4.0 + r.uniform(-.8, .8), -1.0 + r.uniform(-.35, .35), .29 + r.uniform(0, .22)), r.uniform(.13, .24)) for k in range(12)]
    st = add(slab(star(4, 1, .16), .03, .02), mat('#FFFFFF', .2, emit=9)); [copy(st, (g.uniform(-9, 9), g.uniform(2, 9), g.uniform(3, 8)), g.uniform(.10, .30)) for _ in range(22)]; st.location = AWAY; sun((40, 0, 20), .9, '#C8B0FF')

def ciftlik():
    # Güneşli çiftlik: solda yel değirmeni, sağda kırmızı ahır, önde havuç tarlası.
    sky('#E8F8FF', '#7AC8FF', '#2A7AE0', 1.0, (.42, .54, .84)); sun((50, 0, -34), 3.4, '#FFF4D8'); eye((0, -9, 1.9), (0, 0, 2.6)); ground(flat('#6AC83A', .9, noise=('#4A9A28', 1.6)), h=.4, seed=2); hills(flat('#5AB83E', .9, noise=('#3E8E2A', 1.2)), 24, 6, 7, z=-3.4, spread=20); hills(flat('#8AD05A', .9), 38, 5, 11, z=-5, spread=26, seed=5); g = random.Random(3)
    ki = flat('#E0342A', .6, noise=('#B01E18', 5)); be = flat('#FFF6E8', .6); ca = flat('#6A3A2A', .7, noise=('#4A2418', 5)); x, y = 7.4, 6.5
    put(add(U(box((.95, .8, .62), .02, (0, 0, -.36)), slab([(-.95, .22), (.95, .22), (.62, .82), (0, 1.14), (-.62, .82)], .8, .02)) + .010 * (np.sin(X * 44) > .7), ki), (x, y, 1.9), 2.5, rz=-14); put(add(U(*[slab([a, b, (b[0] * 1.02, b[1] + .08), (a[0] * 1.02, a[1] + .08)], .92, .02) for a, b in (((-1.06, .16), (-.63, .82)), ((-.63, .82), (0, 1.14)), ((0, 1.14), (.63, .82)), ((.63, .82), (1.06, .16)))]), ca), (x, y, 1.9), 2.5, rz=-14)
    put(add(U(D(box((.42, .05, .52), .02, (0, -.82, -.46)), box((.36, 1, .46), .01, (0, -.82, -.46))), cap((-.36, -.84, -.92), (.36, -.84, 0), .035), cap((.36, -.84, -.92), (-.36, -.84, 0), .035), D(cyl(.20, .05, (0, -.82, .50), axis='y'), cyl(.15, .3, (0, -.82, .50), axis='y'))), be), (x, y, 1.9), 2.5, rz=-14)
    x = -7.6; put(add(lathe([(.62, -1.1), (.44, .55)]) + .008 * (np.sin(Z * 40) > .6), be), (x, 7, 2.3), 2.7); put(add(lathe([(.52, 0), (.40, .24), (.06, .46)]), ki), (x, 7, 3.7), 2.7); w = add(U(*[U(cap((0, 0, 0), (math.cos(a) * 1.15, 0, math.sin(a) * 1.15), .022), slab([(math.cos(a) * r + p * -math.sin(a), math.sin(a) * r + p * math.cos(a)) for r, p in ((.28, .02), (1.12, .02), (1.12, .26), (.28, .22))], .015, .01)) for a in np.arange(4) * math.pi / 2 + .5], cyl(.09, .10, axis='y')), be); put(w, (x + .3, 5.3, 4.1), 2.5)
    ct = add(U(box((1.15, .035, .07), .02, (0, 0, .16)), box((1.15, .035, .07), .02, (0, 0, -.16)), *[slab([(q - .06, -.55), (q + .06, -.55), (q + .06, .38), (q, .46), (q - .06, .38)], .04, .02) for q in (-.8, -.27, .27, .8)]), be); many(ct, [(s * (4.2 + i * 2.2), 2.6 + i * .5, -.2, 1.0, -s * 10) for s in (-1, 1) for i in range(5)]); to = flat('#8A5230', .95, noise=('#5E3418', 5)); si = add(np.sqrt((Y * 1.6) ** 2 + Z * Z) - .24 + .02 * np.sin(X * 14) + np.maximum(np.abs(X) - 1.1, 0), to)
    ha = add(lathe([(.02, -1.0), (.14, -.6), (.26, .10), (.18, .34)]), mat('#FF8A1E', .3, coat=.8, sss=.2)); ya = add(np.minimum.reduce([tube(curve([(0, 0, .2), (math.cos(a) * .22, math.sin(a) * .22, .72), (math.cos(a) * .52, math.sin(a) * .52, .98)], 8), .05, .025) for a in np.arange(7) * .9]), flat('#3AB83A', .6, coat=.3, bottom='#1E7A24'))
    for s in (-1, 1):
        for r in range(3):
            copy(si, (s * 5.4, -2.6 + r * 1.5, -.72), (2.4, 1.1, .9))
            for i in range(6): x_ = s * (3.1 + i * .85); q = g.uniform(.62, .82); copy(ha, (x_, -2.7 + r * 1.5, -.30), q); copy(ya, (x_, -2.7 + r * 1.5, -.22), q, rz=g.uniform(0, 90))
    for q in (si, ha, ya): q.location = AWAY
    ay = [add(U(*[slab(smooth([(0, .30), (.12, .55), (0, .92), (-.12, .55)], 5), .03, .02, ry=i * 24, puff=.08) for i in range(15)]), flat('#FFC81E', .5, sss=.2, bottom='#FF9A0A')), add(ball((.38, .14, .38)), flat('#6A3A18', .8, noise=('#3E200C', 9))), add(U(cap((0, .06, -1.2), (0, .06, -.1), .05), slab(smooth([(0, 0), (.24, .12), (.5, .02), (.24, -.12)], 5), .02, .015, at=(0, .06, -.7), puff=.05)), flat('#3A9A2E', .7))]
    for i in range(12): s = 1 if i % 2 else -1; x_, y_, z_, q = s * g.uniform(5.6, 8.6), g.uniform(1.6, 4), g.uniform(.5, 1.2), g.uniform(.7, 1.0); [copy(k, (x_, y_, z_), q, rz=-s * 14) for k in ay]
    for q in ay: q.location = AWAY
    c = cloud(flat('#FFFFFF', .9, sss=.3, emit=.35), 9); many(c, [(-15, 44, 14, 4), (13, 46, 16, 4.6), (-3, 50, 19, 3.4), (22, 42, 11, 3)])

def altin_saray():
    # Kral Midas'ın sarayı: altın sütunlar, mor perdeler, günbatımına açılan kemer, altın yığınları.
    sky('#FFD89A', '#FF9A6A', '#8A3A8A', .9, (.42, .53, .80)); eye((0, -9, 1.9), (0, 0, 2.7)); sun((50, 0, 12), 2.2, '#FFE0B0'); plane(mat('#F4E0B8', .10, coat=1, noise=('#E8CC98', 1)), -.7); go = GOLD(.14); mr = mat('#FFF6E6', .3, coat=.7, noise=('#F4E4C4', 1.5)); ki = add(box((1.2, 1.2, .5), .04), mr); g = random.Random(8)
    a = np.arctan2(Y, X); fl = add(cyl(.42, 1.1, e=.02) + .028 * np.abs(np.sin(a * 9)), go); ba = add(U(box((.62, .62, .10), .04, (0, 0, .2)), torus(.45, .12, (0, 0, 0), axis='z'), mirror(torus(.16, .075, (.46, 0, .02), axis='y'))), mr)
    for s in (-1, 1):
        for i in range(4): x, y = s * (5.9 + i * .5), 1.0 + i * 4.6; copy(fl, (x, y, 2.6), (1.35, 1.35, 3.0)); copy(ba, (x, y, 6.0), 1.45); copy(ba, (x, y, -.55), (1.45, 1.45, -1.45)); copy(ki, (x, y + 2, 7.4), (1.0, 2.6, 1.6))
    fl.location = ba.location = ki.location = AWAY; u, v = arch(.86, 1.2, .16, 1.2); ar = add(u, mr); ri = add(v, go); [(copy(ar, (x, 21, 3.4), (3.0, 2, 3.6)), copy(ri, (x, 21, 3.4), (3.0, 2, 3.6))) for x in (-7.1, 0, 7.1)]; ar.location = ri.location = AWAY; put(add(ball(1), mat('#FFF0B0', .5, emit=9, emit_color='#FFC860')), (3, 58, 8), 4.4); hills(flat('#B86A6A', .9), 44, 6, 9, z=-5, spread=30, seed=4)
    pe = mat('#7A1EB8', .55, sss=.15, coat=.3, bottom='#3E0A6A'); per = add(np.abs(Y - .10 * np.sin(X * 15 + Z * 1.4) * (.6 + .4 * np.abs(Z))) - .035 + np.maximum(0, np.maximum(np.abs(X + .28 * np.clip(-Z, 0, 1)) - .55, np.abs(Z) - 1.15)), pe)
    for s in (-1, 1): put(per if s < 0 else add(np.abs(Y - .10 * np.sin(X * 15 + Z * 1.4) * (.6 + .4 * np.abs(Z))) - .035 + np.maximum(0, np.maximum(np.abs(X - .28 * np.clip(-Z, 0, 1)) - .55, np.abs(Z) - 1.15)), pe), (s * 8.6, 3.2, 3.2), (1.9, 1.6, 3.6)); put(add(torus(.5, .10, axis='z'), go), (s * 8.6 + s * .3, 3.0, 1.6), (1.5, 1.0, 1.3))
    ca = add(slab([(-1, -1.2), (1, -1.2), (1, 1.2), (-1, 1.2)], .02, .02), mat('#A81E3A', .8, noise=('#7A0E24', 4))); put(ca, (0, 5, -.68), (1.9, 1, 9), rx=90); put(add(slab([(-1, -1.2), (1, -1.2), (1, 1.2), (-1, 1.2)], .02, .02), GOLD(.35)), (0, 5, -.70), (2.15, 1, 9.3), rx=90); pa = [add(cyl(.5, .09, e=.03), go) for _ in (0,)][0]
    for s in (-1, 1):
        put(add(ball((1.1, .9, .55), (0, 0, -.2)) + .05 * np.sin(X * 17) * np.sin(Y * 15) * np.sin(Z * 13), go), (s * 4.5, -.9, -.55), 1.35); [copy(pa, (s * 4.5 + g.gauss(0, .80), -1.2 + g.gauss(0, .5), .25 + g.uniform(-.7, .15)), .42, rx=g.uniform(-50, 50), ry=g.uniform(-50, 50)) for _ in range(46)]
        put(add(D(lathe([(.34, -1), (.12, -.8), (.10, -.5), (.44, -.1), (.56, .5), (.50, .56)]), lathe([(.02, 0), (.38, .1), (.50, .6)])), go), (s * 3.4, -1.8, -.05), .62, ry=s * 8); put(add(lathe([(.34, -1.1), (.50, -.5), (.58, 0), (.34, .5), (.22, .72), (.36, 1.0)]) + .02 * np.sin(a * 12), go), (s * 5.2, -.2, .9), 1.15)
        for c, p in (('#FF2A4A', (3.9, -1.9, -.1)), ('#2AD86A', (4.6, -2.0, .05)), ('#2A8AFF', (4.2, -1.7, .3)), ('#C85AFF', (5.0, -1.5, .30))): put(add(ball(1) + 0, mat(c, .04, coat=1, trans=.3, emit=.5, emit_color=c)), (s * p[0], p[1], p[2]), .20)
        lamp((s * 5.4, -1.2, 3.2), 260, '#FFC070', .6)
    pa.location = AWAY; ca.location.z = -.68; st = add(slab(star(4, 1, .16), .03, .02), mat('#FFFFFF', .2, emit=9, emit_color='#FFF0B0')); [copy(st, ((1 if i % 2 else -1) * g.uniform(3.8, 8), g.uniform(-3.4, 1), g.uniform(-.2, 4.5)), g.uniform(.08, .22)) for i in range(20)]; st.location = AWAY

def meyve_diyari():
    # Yumuşak tepeler arasında ev boyunda meyveler.
    sky('#FFF0C8', '#FFB0D8', '#5AA8FF', 1.0, (.41, .54, .84)); sun((50, 0, -32), 3.0, '#FFF4E0'); eye((0, -9, 1.9), (0, 0, 2.6)); ground(flat('#7AD85A', .9, noise=('#54B03E', 1.5)), h=.4, seed=7); hills(flat('#5AC86A', .9), 26, 6, 7, z=-3.4, spread=20); hills(flat('#9AE08A', .9), 40, 5, 12, z=-5, spread=28, seed=6); g = random.Random(6); yy = mat('#4AC83A', .35, coat=.6, bottom='#1A7A1E')
    def cil(at, s, rz=0, ry=0): put(add(lathe(smooth([(.02, -.98), (.40, -.52), (.74, .06), (.68, .42), (.34, .60), (.04, .58)], 5)[:26]), mat('#FF2A3E', .1, coat=1, sss=.2, bottom='#D00A24')), at, s, rz=rz, ry=ry); put(add(U(*[ball((.03, .024, .045), (math.sin(a) * r, -math.cos(a) * r - .005, z)) for z, r, n, o in ((.30, .70, 11, 0), (.02, .735, 11, .3), (-.30, .575, 9, 0), (-.56, .39, 7, .3)) for a in (np.arange(n) * 2 * math.pi / n + o)]), mat('#FFE07A', .3)), at, s, rz=rz, ry=ry); put(add(U(*[slab(smooth([(0, 0), (.17, .22), (0, .70), (-.17, .22)], 5), .05, .03, at=(0, 0, .56), ry=v, rx=-20, puff=.1) for v in (-80, -40, 0, 40, 80)], cap((0, 0, .5), (.05, 0, .95), .06)), yy), at, s, rz=rz, ry=ry)
    def por(at, s, c='#FF9A1E', d='#F0620A'): put(add(ball((1, 1, .96)) + .006 * np.sin(X * 60) * np.sin(Y * 57) * np.sin(Z * 59), mat(c, .2, coat=1, sss=.2, bottom=d)), at, s); put(add(U(cap((0, 0, .90), (.04, 0, 1.15), .06), slab(smooth([(0, 0), (.24, .14), (.66, .06), (.30, -.16)], 5), .03, .02, at=(.02, -.02, 1.0), puff=.08)), yy), at, s)
    def kar(at, s, rz=0): f = lambda r, d: slab([(-r, .36), (r, .36)] + [(math.cos(a) * r, .36 + math.sin(a) * r) for a in np.linspace(0, -math.pi, 26)[1:-1]], d, .04); [put(add(q, m), at, s, rz=rz) for q, m in ((f(1.12, .26), mat('#2FB83A', .15, coat=1, bottom='#0E6A1E')), (f(1.02, .275), mat('#F0FFC8', .3, coat=.8)), (f(.94, .29), mat('#FF3A4E', .12, coat=1, sss=.2, bottom='#E01430')), (U(*[ball((.04, .03, .07), (x, -.29, z)) for x, z in ((-.60, .14), (-.2, .10), (.2, .10), (.60, .14), (-.4, -.16), (0, -.2), (.4, -.16), (-.18, -.42), (.18, -.42))]), INKM()))]
    def uzu(at, s): r = np.random.RandomState(4); put(add(U(*[ball(.27, (math.cos(a) * q * (.72 - .5 * k / 5), math.sin(a) * q * (.72 - .5 * k / 5), .62 - k * .30)) for k in range(6) for a, q in [(t, 1) for t in np.arange(max(1, 7 - k)) * 6.283 / max(1, 7 - k) + k]] + [ball((.5, .5, .5), (0, 0, .2))]), mat('#9A3AF0', .08, coat=1, sss=.3, bottom='#5A0EB0')), at, s); put(add(U(cap((0, 0, .7), (.06, 0, 1.15), .06), slab(smooth([(0, 0), (.30, .26), (.62, .10), (.70, -.24), (.30, -.24)], 5), .03, .02, at=(.05, -.05, .95), puff=.1)), yy), at, s)
    def kir(at, s): m = mat('#F0142E', .06, coat=1, sss=.2, bottom='#9A0418'); put(add(U(ball(.52, (-.52, 0, -.55)), ball(.52, (.52, 0, -.62))), m), at, s); put(add(U(tube(curve([(-.5, 0, -.1), (-.3, 0, .5), (.1, 0, 1.05)], 12), .045), tube(curve([(.5, 0, -.15), (.42, 0, .45), (.1, 0, 1.05)], 12), .045), slab(smooth([(0, 0), (.30, .18), (.72, .04), (.34, -.2)], 5), .03, .02, at=(.1, 0, 1.0), puff=.08)), yy), at, s)
    cil((-4.9, .8, 1.1), 1.55, rz=10, ry=-6); por((5.0, 1.0, .75), 1.5); kar((-7.6, 5.5, 2.4), 2.3, rz=16); uzu((7.6, 6.0, 2.6), 2.3); kir((-3.5, -2.2, -.05), .58); por((3.4, -2.2, -.2), .52, '#FFE22E', '#F0A80A'); cil((4.3, -1.5, .0), .72, ry=12); por((-4.4, -1.6, -.15), .58, '#6A4AF8', '#3A12B8'); kir((10.6, 11, 2.8), 2.8); por((-11.5, 13, 2.0), 3.0, '#A8E03A', '#5AA81A'); cil((3.4, 24, 4.6), 3.2); uzu((-4.2, 26, 5.2), 3.2)
    ci = [add(U(*[ball((.20, .07, .20), (math.cos(a) * .28, 0, math.sin(a) * .28)) for a in np.arange(5) * 1.2566]), flat(c, .5, sss=.3)) for c in ('#FFFFFF', '#FF8AC8', '#FFE05A')]; [copy(ci[i % 3], ((1 if i % 2 else -1) * g.uniform(2.6, 8), g.uniform(-3.8, 4), -.35), g.uniform(.35, .7), rx=-50) for i in range(60)]
    for q in ci: q.location = AWAY
    ot = add(np.minimum.reduce([cap((x * .3, 0, -.6), (x, .1, .5 - abs(x) * .5), .06, .01) for x in np.linspace(-.6, .6, 7)]), flat('#4AB03A', .8)); [copy(ot, ((1 if i % 2 else -1) * g.uniform(2.6, 8), g.uniform(-3.9, 4), -.3), g.uniform(.4, .8), rz=g.uniform(0, 180)) for i in range(60)]; ot.location = AWAY; many(cloud(flat('#FFFFFF', .9, sss=.3, emit=.4), 9), [(-15, 44, 15, 4), (13, 46, 17, 4.6), (0, 50, 20, 3.4)])
    ke = [add(torus(1.0, .035, axis='y'), mat(c, .4, emit=.7, emit_color=c)) for c in ('#FF6A8A', '#FFC85A', '#8AE88A', '#6AB8FF', '#B88AFF')]; [put(q, (0, 48, 1.0), (19 - i * .7, 19, 19 - i * .7)) for i, q in enumerate(ke)]

def neon():
    # Seksenlerin neon şehri: çizgili güneş, ışıklı ızgara, atari makineleri ve palmiyeler.
    sky('#FF5AB8', '#7A1EB8', '#14063E', .8, (.42, .55, .82)); eye((0, -9, 1.9), (0, 0, 2.6)); plane(mat('#1A0A3E', .12, coat=1), -.72); cz = add(box((1.2, .02, .012), .004), mat('#FF4AE0', .3, emit=5, emit_color='#FF2AD0')); g = random.Random(7)
    [copy(cz, (0, -4 + i ** 1.35 * .62, -.69), (40, 1.4, 1.6)) for i in range(26)]; cb = add(box((.012, 1.2, .012), .004), mat('#3AE8FF', .3, emit=5, emit_color='#1AC8FF')); [copy(cb, (x * 1.25, 22, -.69), (2.0, 26, 1.6)) for x in range(-22, 23)]; cz.location = cb.location = AWAY
    gu = add(np.maximum(cyl(1.0, .05, axis='y'), -np.minimum.reduce([np.maximum(np.abs(Z + .12 + i * .17) - .018 - i * .011, np.abs(X) - 2) for i in range(6)])), mat('#FF3A9A', .5, emit=2.6, emit_color='#FF2A7A', bottom='#FFD83A')); gu.data.materials[0] = mat('#FFB03A', .5, emit=2.2, emit_color='#FF6A4A'); put(gu, (0, 52, 9.5), 10); stars(90, z0=16, c='#FFE0FF')
    da = add(slab([(-1.2, -.6), (-.95, -.1), (-.78, -.25), (-.5, .45), (-.3, .1), (-.05, .62), (.22, .05), (.42, .30), (.70, -.2), (.90, .1), (1.2, -.6)], .1, .01), mat('#2A0E5A', .6)); de = add(U(*[cap((a[0], -.12, a[1]), (b[0], -.12, b[1]), .012) for a, b in zip([(-1.2, -.6), (-.95, -.1), (-.78, -.25), (-.5, .45), (-.3, .1), (-.05, .62), (.22, .05), (.42, .30), (.70, -.2), (.90, .1)], [(-.95, -.1), (-.78, -.25), (-.5, .45), (-.3, .1), (-.05, .62), (.22, .05), (.42, .30), (.70, -.2), (.90, .1), (1.2, -.6)])]), mat('#5AE8FF', .3, emit=5, emit_color='#3AD0FF'))
    for x, s in ((-15, 9), (15, 9.5)): copy(da, (x, 44, 4.2), s); copy(de, (x, 44, 4.2), s)
    da.location = de.location = AWAY; ev = add(box((1, 1, 1), .01), mat('#1E0E4A', .5, coat=.6)); pn = add(box((.09, .02, .12), .01), mat('#FFE07A', .3, emit=4)); pc = ('#FF6AD0', '#5AE8FF', '#FFE05A')
    for i in range(14):
        s = 1 if i % 2 else -1; x, y, w, h = s * (8 + (i // 2) * 1.9), 16 + g.uniform(-3, 6), g.uniform(.9, 1.4), g.uniform(3, 6.5); copy(ev, (x, y, h * .8), (w, 1.4, h))
        for a in range(3):
            for b in range(int(h * 1.6)):
                if g.random() < .55: copy(pn, (x + (a - 1) * w * .58, y - 1.72, b * 1.0), 1.7, m=mat(pc[(a + b + i) % 3], .3, emit=3.4, emit_color=pc[(a + b + i) % 3]))
    ev.location = pn.location = AWAY; t, y0 = agac('#5A2A7A'); y0.location = AWAY; y_ = add(np.minimum.reduce([tube(curve([(0, 0, 0), (math.cos(a) * .5, math.sin(a) * .5, .24), (math.cos(a) * 1.08, math.sin(a) * 1.08, -.26)], 12), .13, .02) for a in np.linspace(0, 6.28, 10)[:-1]]), mat('#2AF0C0', .4, coat=.4, emit=.4, emit_color='#1AD8A8', bottom='#0A6A8A'))
    for x, y, z, s, r in ((-6.9, 6, 2.4, 2.6, 0), (7.1, 6.5, 2.5, 2.7, 160), (-10.5, 3, 2.0, 2.3, 40), (10.8, 3, 2.1, 2.4, 200)): copy(t, (x, y, z), s, rz=r); copy(y_, (x + .30 * s * math.cos(math.radians(r)), y + .30 * s * math.sin(math.radians(r)), z + .9 * s), s, rz=r)
    t.location = y_.location = AWAY
    for s, c, c2 in ((-1, '#FF3A9A', '#3AE8FF'), (1, '#3A8AFF', '#FFE05A')):
        x, y, q, r = s * 4.45, .2, 1.40, -s * 22; pr = [(-.52, -1.1), (.50, -1.1), (.50, 1.1), (-.46, 1.1), (-.50, .80), (-.24, .70), (-.16, .08), (-.62, -.10), (-.52, -.30)]; pts = [(-a, b) for a, b in pr]
        o = add(slab([(a, b) for a, b in pr], .55, .03, rz=0), mat(c, .15, coat=1, bottom='#2A0A5A')); put(o, (x, y, .82), q, rz=r + 90); k = add(U(*[tube([(a, d, b) for a, b in pr + pr[:1]], .022) for d in (-.56, .56)]), mat(c2, .3, emit=6, emit_color=c2)); put(k, (x, y, .82), q, rz=r + 90)
        d = add(box((.02, .44, .27), .01, (-.255, 0, .40), ry=0), mat('#1AF0C8', .2, emit=2.8, emit_color='#1AE0E0', noise=('#3A1AE0', 6))); put(d, (x, y, .82), q, rz=r + 90); b = add(U(*[ball(.05, (-.42, w, -.01)) for w in (.12, .24, .36)]), mat('#FF3A4A', .1, emit=1.5)); put(b, (x, y, .82), q, rz=r + 90); put(add(U(cap((-.42, -.24, -.02), (-.44, -.24, .16), .02), ball(.055, (-.44, -.24, .18))), mat('#FFE03A', .1, coat=1, emit=.8)), (x, y, .82), q, rz=r + 90); put(add(box((.02, .46, .11), .01, (-.49, 0, .95)), mat('#FFE05A', .2, emit=4, emit_color='#FFC02A')), (x, y, .82), q, rz=r + 90)
        lamp((s * 4.4, -2.4, 2.2), 260, c2, .5); lamp((s * 7.4, 1.6, 3.6), 260, c, .6)
    sun((40, 0, 0), .8, '#FFB0E8')

JOBS = dict(b58=merdiven, b59=kristal, b60=ciftlik, b61=altin_saray, b62=meyve_diyari, b63=neon)
for n, f in JOBS.items():
    if ONLY and n not in ONLY: continue
    for o in list(bpy.data.objects):
        if o.type == 'LIGHT': bpy.data.objects.remove(o, do_unlink=True)
    try: f()
    except Exception as e:
        import traceback; print('HATA', n, e); traceback.print_exc(); clear(); continue
    S.render.resolution_percentage = int(os.environ.get('YUZDE', 100)); S.render.filepath = os.path.join(OUT, n + '.jpg'); bpy.ops.render.render(write_still=True); print('ÇİZİLDİ', n); clear()
