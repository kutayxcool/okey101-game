"""Baş: kafatası, burun, göz, kapak, ağız, kulak ve bunların ifadeleri. Ölçüler Yuz.VARSAYILAN'dan değiştirilir."""
import math

import numpy as np

from alan import *

VARSAYILAN = dict(
    ten='#E3A682', kizil='#C9705A',
    kafa=(.132, .146, .132), kafa_z=1.385,             # kafatası
    yuz=(.126, .126, .112), yuz_z=1.268,               # alt yüz
    yanak=(.054, .046, .046), yanak_at=(.070, -.092, 1.278),
    cene=(.058, .042, .040), cene_at=(-.108, 1.188), cene_yarik=0,
    tumsek=.034,                                       # ağız çevresinin yanaklardan ne kadar önde durduğu; çene ve dudak onunla gelir
    gerdan=(.085, .085, .035),                         # çene altı
    burun=(1., 1., 1.), burun_at=(-.206, 1.292), kemer=0, kok=.018,
    goz=(.052, 1.343), goz_r=.0400, bakis=(0, 0),
    ust=30, alt=-24, aci=0,                            # kapakların açıklığı ve dış köşenin eğimi (derece)
    iris='#5A3A1E', iris_r=22,
    kas_kemik=1., cukur=1., torba=1., kirisik=1., gulus_cizgi=1.,
    agiz_z=1.219, agiz_w=.046, egri=2.0, aralik=.0018, dudak=.011, dudak_renk='#B5614F', agiz_y=0, boyun=1., yarik=.95,
    kulak=(.017, .034, .049), kulak_z=1.318, kulak_ac=22,
    golge='#8D7A72', golge_k=0., allik=.75, cil=0, ben=None,
    goz_y=-.112, goz_k=.010,                           # göz yuvasının derinliği ve yanağa kaynaşması
    ince=None, adim=.0021, ucgen=5200,                 # ince: (üst, alt, kabarıklık) yontulmuş ince dudak
)


def lid_grid(c, r, lo, hi, seg, rows, tilt, thick=.0028):
    """Göz küresinin önünde dönen kapak. lo, hi: alt ve üst kenarın yüksekliği (derece). Son iki halka kenar kalınlığıdır."""
    v, f, a = [], [], []
    beta = np.radians(np.linspace(-84, 84, seg + 1))
    levels = [(1 - t) * lo + t * hi for t in np.linspace(0, 1, rows + 1)][::-1]
    rings = [(math.radians(e), r) for e in levels] + [(math.radians(lo - 1.5), r - thick * .5), (math.radians(lo), r - thick)]
    ct, st = math.cos(math.radians(tilt)), math.sin(math.radians(tilt))
    s = 1 if c[0] > 0 else -1
    for e, q in rings:
        for b in beta:
            x, y, z = q * math.sin(b), -q * math.cos(b) * math.cos(e), q * math.cos(b) * math.sin(e)
            # Dış köşe geriye ve istenen açıda yukarı döner.
            x, y = x * math.cos(.22) - y * math.sin(.22) * s, x * math.sin(.22) * s + y * math.cos(.22)
            x, z = x * ct - z * st * s, x * st * s + z * ct
            v.append((c[0] + x, c[1] + y, c[2] + z))
    n = seg + 1
    for i in range(len(rings) - 1):
        for j in range(seg):
            f.append((i * n + j, (i + 1) * n + j, (i + 1) * n + j + 1, i * n + j + 1))
    return np.array(v), f, np.repeat(np.arange(len(rings)), n)


class Yuz:
    def __init__(s, k, **p):
        s.k = k
        bad = set(p) - set(VARSAYILAN)
        assert not bad, bad
        s.p = q = {**VARSAYILAN, **p}
        s.skin, s.red = rgb(q['ten']), rgb(q['kizil'])
        s.eye = np.array((q['goz'][0], q['goz_y'], q['goz'][1]))
        s.lip_y = -.142 + q['agiz_y'] - (q['tumsek'] - .012 if q['tumsek'] else 0)

    # ---------- ağız eğrisi ve ifadeler ----------
    def mouth(s, x):
        z = s.p['agiz_z'] + s.p['egri'] * np.minimum(np.abs(x), s.p['agiz_w'] * 1.15) ** 2
        return z - .0010 * np.exp(-(x / .0065) ** 2) if s.p['ince'] else z

    def lips(s, x, z):
        """İnce dudak: yüzün üstünde yumuşak bir kabartı. Döner: kabarıklık (m) ve boya payı (0-1)."""
        up, low, puff = s.p['ince']
        mw = s.p['agiz_w']
        ax = np.abs(x)
        u = np.clip(ax / mw, 0, 1)
        dz = z - s.mouth(x)
        # Üst dudak iki tepeli, ortası çentikli; alt dudak dolgun tek kavis.
        hu = up * (1 - u ** 1.7) ** .9 * (1 + .16 * np.exp(-((ax - .0085) / .0050) ** 2) - .20 * np.exp(-(x / .0042) ** 2)) + 1e-5
        hl = low * (1 - u ** 2.4) ** .8 + 1e-5
        t = np.where(dz > 0, dz / hu, -dz / hl)
        t = np.clip(t, 0, 3)
        side = np.sqrt(np.clip(1 - u ** 2, 0, 1))
        roll = np.where(t < 1, np.sin(math.pi * np.minimum(t, 1) ** .62), 0)
        d = puff * side * roll * np.where(dz > 0, .85, 1.1)
        d -= .0016 * side * np.exp(-((t - 1.55) / .40) ** 2) * (dz < 0)  # alt dudağın altındaki gölge
        d -= .0012 * np.exp(-(x / .0042) ** 2) * ss(1.0, 1.4, t) * ss(3.0, 2.2, t) * (dz > 0)  # burun altı oluğu
        return d, ss(1.06, .92, t) * (ax < mw * 1.01)

    def fields(s, v, hold=False, neck=False):
        """Yüzdeki her nokta için ifade kaymaları. hold: ağzın üstünde duran parça (bıyık, burun) çeneyle inmez. neck: boynun ve göğsün ten yüzeyi yerinde kalır."""
        q = s.p
        x, y, z = v.T
        ax, mw, zm = np.abs(x), q['agiz_w'], q['agiz_z']
        side = np.sign(x)
        dz = z - s.mouth(x)
        # Ağız badem biçiminde açılır: dudak çizgisi köşede hiç, ortada tam iner; çeneye doğru hepsi birlikte iner.
        almond = np.clip(1 - (ax / (mw * q['yarik'])) ** 2, 0, 1) ** .55
        deep = ss(0, .036, -dz)
        jaw = np.where(dz < 0, almond + (1 - almond) * deep, 0.)
        jaw *= 1 - ss(-.02, .05, y)
        jaw *= np.clip(ss(1.095, 1.150, z) + ss(-.075, -.100, y) * (ss(1.112, 1.145, z) if neck else 1), 0, 1)
        if hold: jaw *= .12
        ang = -math.radians(13)
        py, pz = y - .010, z - 1.285
        down = np.zeros_like(v)
        down[:, 1] = jaw * (py * math.cos(ang) - pz * math.sin(ang) - py)
        down[:, 2] = jaw * (py * math.sin(ang) + pz * math.cos(ang) - pz)
        down[:, 2] = np.where(down[:, 2] > 0, -down[:, 2], down[:, 2])
        front = 1 - ss(-.08, -.03, y)
        zc = float(s.mouth(np.array(mw)))
        corner = np.exp(-((ax - mw) / .026) ** 2 - ((z - zc) / .024) ** 2) * front
        cheek = np.exp(-((ax - .078) / .034) ** 2 - ((z - 1.280) / .030) ** 2) * front
        under = np.exp(-((ax - s.eye[0]) / .034) ** 2 - ((z - (s.eye[2] - .030)) / .014) ** 2) * front
        smile = np.stack([side * (corner * .010 + cheek * .005), corner * .004 - cheek * .004, corner * .015 + cheek * .009 + under * .006], 1)
        mid = np.exp(-(x / .022) ** 2 - ((z - zm + .012) / .012) ** 2) * front
        sad = np.stack([side * corner * -.003, corner * .002, corner * -.012 + mid * .005], 1)
        brow = np.exp(-((ax - .058) / .050) ** 2 - ((z - 1.400) / .024) ** 2) * front
        inner = np.exp(-((ax - .022) / .024) ** 2 - ((z - 1.398) / .022) ** 2) * front
        up = np.stack([0 * x, 0 * x, brow * .012], 1)
        angry = np.stack([-side * inner * .006, 0 * x, -inner * .012], 1)
        sad[:, 2] += inner * .008 - np.exp(-((ax - .098) / .024) ** 2 - ((z - 1.385) / .022) ** 2) * front * .007
        return dict(Cene=down, Gulus=smile, Uzgun=sad, KasYukari=up, KasCatik=angry)

    # ---------- baş ----------
    def grid(s, step=None):
        return Alan((0, -.03, 1.280), (.192, .240, .280), step or s.p['adim'])

    def skull(s, g):
        """Saç ve şapka da bu biçimden türer."""
        q, E = s.p, g.E
        h = U(E((0, .008, q['kafa_z']), q['kafa']), E((0, -.012, q['yuz_z']), q['yuz']), k=.07)
        h = U(h, g.mir(E(q['yanak_at'], q['yanak'])), k=.045)
        c, t = q['cene_at'], q['tumsek']
        h = U(h, E((0, c[0] - .42 * t, c[1]), q['cene']), k=.05)
        h = U(h, E((0, -.03, 1.175), q['gerdan']), k=.05)
        # Burnun altından alt dudağa inen tümsek: ağız yanakların gerisinde kalmaz, bıyık yüze oturur.
        if t:
            h = U(h, E((0, -.082 - t, q['agiz_z'] + .010), (.036 + q['agiz_w'], .060, .050)), k=.030)
            w, nz = q['burun'][0], q['burun_at'][1]
            h = U(h, g.C((0, -.120 - t, nz - .010), (0, -.108 - t, q['agiz_z'] + .024), .030 * w + .006, .046), k=.022)  # üst dudak burnun dibine bağlanır
        return h

    def head(s):
        q = s.p
        g = s.grid()
        E, C, T, mir = g.E, g.C, g.T, g.mir
        X, Y, Z = g.X, g.Y, g.Z
        ex, ey, ez = s.eye
        h = s.skull(g)
        # Kaş kemeri ve göz çukuru
        kz = 1.396 + ez - 1.343
        if q['kas_kemik']: h = U(h, mir(T([(.015, -.140, kz - .004), (.055, -.139, kz + .004), (.100 * q['kafa'][0] / .132, -.088, kz - .016)], [.015 * q['kas_kemik'], .019 * q['kas_kemik'], .009 * q['kas_kemik']])), k=.035)
        h = D(h, mir(E((ex, -.160, ez + .002), (.040, .030 * q['cukur'], .030))), k=.024)
        s.alin = (g, h)
        # Burun
        w, l, t = q['burun']
        ny, nz = q['burun_at']
        n = C((0, -.126, ez + .030), (0, ny + .016, nz + .008), q['kok'] * w, .034 * w)
        if q['kemer']: n = U(n, E((0, (ny - .126) / 2 - .016, (nz + ez + .03) / 2), (.017 * w, .016 + q['kemer'], .026)), k=.02)
        h = U(h, n, k=.028)
        tip = U(E((0, ny, nz), (.043 * w, .040 * l, .038 * t)), mir(E((.036 * w, ny + .022, nz - .011), (.023 * w, .026 * l, .021 * t))), k=.014)
        h = U(h, tip, k=.012)
        h = D(h, mir(E((.0185 * w, ny - .002, nz - .036 * t), (.0095, .012, .0085))), k=.008)
        # Burundan ağız kenarına inen çizgi, alın kırışığı, kaz ayağı
        if q['gulus_cizgi']:
            r = q['gulus_cizgi']
            h = D(h, mir(T([(.047 * w, ny + .032, nz), (.072, -.158, 1.262), (.078, -.140, 1.222)], [.0035 * r, .0058 * r, .002])), k=.016)
        if q['kirisik']:
            r = q['kirisik']
            for a, b in ((.098, 1.350), (.099, 1.338)):
                h = D(h, mir(T([(a, -.112, b), (.119, -.088, b + (.006 if b > 1.345 else -.006))], [.003 * r, .0012])), k=.006)
            for zz in (1.420, 1.438, 1.455):
                h = D(h, T([(-.062, -.126, zz - .005), (0, -.146, zz), (.062, -.126, zz - .005)], [.001, .0034 * r, .001]), k=.010)
        if q['torba']: h = U(h, mir(E((ex, -.130, ez - .037), (.034, .018 * q['torba'], .0095), rx=20)), k=.014)
        # Kulak
        a, b, c = q['kulak']
        kz, kx = q['kulak_z'], .130 + a
        ac = q['kulak_ac']
        ear = E((kx, .012, kz), (a, b, c), rz=-ac, rx=-8)
        ear = D(ear, E((kx + .014, .000, kz + .004), (a * .78, b * .66, c * .70), rz=-ac, rx=-8), k=.010)
        ear = U(ear, E((kx + .002, .000, kz - c * .25), (.009, .010, .014)), k=.010)
        h = U(h, mir(ear), k=.012)
        # Kapakların durağan kısmı: göz küresini saran kabuk, ortası badem biçiminde açık
        R = q['goz_r']
        ball = E((ex, ey, ez), R + .0036)
        dx, dy, dz = X - ex, -(Y - ey), Z - ez
        tl = math.radians(q['aci'])
        dx, dz = dx * math.cos(tl) + dz * math.sin(tl), -dx * math.sin(tl) + dz * math.cos(tl)
        bb = np.degrees(np.arctan2(dx, np.maximum(dy, 1e-4))) - 7
        aa = np.degrees(np.arctan2(dz, np.maximum(np.hypot(dx, dy), 1e-4)))
        top, low = 60, q['alt']
        m = (top + low) / 2
        hole = np.sqrt((bb / 62) ** 2 + ((aa - m) / ((top - low) / 2)) ** 2)
        hole = np.where(dy > 0, hole, 9)
        shell = np.maximum(ball, (1 - hole) * R * .72)
        h = U(h, mir(shell), k=q['goz_k'])
        h = D(h, mir(np.maximum(E((ex, ey, ez), R * .965 + .0011), -.002 - dy)), k=.002)
        # Dudak, ağız yarığı ve ağız içi
        mz = s.mouth(X)
        my, mw = s.lip_y, q['agiz_w']
        zz = Z - (mz - q['agiz_z'])  # dudaklar ağız eğrisiyle birlikte kıvrılır

        def bent(c, r):
            a, b, c_ = X, Y - c[0], zz - c[1]
            k0 = np.sqrt((a / r[0]) ** 2 + (b / r[1]) ** 2 + (c_ / r[2]) ** 2)
            return k0 * (k0 - 1) / np.maximum(np.sqrt((a / r[0] ** 2) ** 2 + (b / r[1] ** 2) ** 2 + (c_ / r[2] ** 2) ** 2), 1e-6)
        if q['ince']:
            face = Y < -.085
            d, paint = s.lips(X[:, 0, :], Z[:, 0, :])
            h = h - d[:, None, :].astype(np.float32) * face
        else: lip = np.minimum(bent((my, q['agiz_z'] - .0075), (mw * .95, .020, q['dudak'] * .9)), bent((my - .001, q['agiz_z'] + .0075), (mw * .93, .019, q['dudak'] * .72)))
        if not q['ince']: h = U(h, lip, k=.010)
        outer = h
        gap = np.maximum(np.maximum(np.abs(Z - mz) - (q['aralik'] * (1 - np.clip(np.abs(X) / mw, 0, 1) ** 2) + (.0014 if q['ince'] else .0011)), np.abs(X) - mw * q['yarik']), Y + .105)
        cave = bent((my + .034, q['agiz_z'] - .001), (mw * .84, .034, .020))
        cave = I(cave, outer + .0075, k=.004)  # ağız içi yanağa delik açmasın
        h = D(h, U(gap, cave, k=.002), k=.0016 if q['ince'] else .003)
        # Boyun
        bo = q['boyun']
        neck = C((0, .012, 1.05), (0, .004, 1.20), .080 * bo, .080 * bo)
        neck = U(neck, E((0, -.028, 1.050), (.110 * bo ** .5, .083, .085)), k=.03)
        h = U(h, neck, k=.035)
        o = g.mesh(np.maximum(h, 1.004 - Z), 'bas')
        # ---------- renk
        v = co(o)
        x, y, z = v.T
        ax = np.abs(x)
        at = lambda f: f[tuple(np.clip(np.rint((v[:, i] - g.at[i]) / g.step).astype(int), 0, f.shape[i] - 1) for i in range(3))]
        front = 1 - ss(-.08, -.04, y)
        red = np.exp(-((ax - .078) ** 2 + (z - 1.280) ** 2) / .0011) * front * q['allik']
        red += np.exp(-((x / .046) ** 2 + ((z - nz) / .040) ** 2)) * ss(ny + .05, ny + .01, y) * q['allik'] * (.40 if q['ince'] else .95)
        red += ss(.136, .150, ax) * .45
        c = mixc(np.tile(s.skin, (len(v), 1)), s.red, red)
        if q['golge_k']:
            jaw = ss(1.272, 1.232, z - .10 * ax) * ss(1.140, 1.170, z) * ss(-.01, -.05, y)
            burn = np.exp(-((ax - .115) / .02) ** 2) * ss(1.33, 1.28, z) * ss(1.20, 1.24, z) * ss(.0, -.03, y)
            grain = .85 + .15 * np.sin(v @ np.array((913., 1171., 1009.)) + 3 * np.sin(v @ np.array((411., 733., 577.))))
            c = mixc(c, rgb(q['golge']), np.clip(jaw + burn * .6, 0, 1) * q['golge_k'] * grain)
        c = mixc(c, s.skin * .55 + s.red * .35, np.exp(-((ax - ex) / .036) ** 2 - ((z - (ez - .036)) / .010) ** 2) * front * .30 * q['torba'])
        lm = s.lips(x, z)[1] * (y < -.10) if q['ince'] else ss(.0045, .0005, at(lip)) * (y < -.12)
        c = mixc(c, rgb(q['dudak_renk']), lm * .85)
        if q['ince']:  # dudakların birleştiği çizgi köşeye kadar boyanır
            c = mixc(c, rgb('#5A1626'), np.exp(-((z - s.mouth(x)) / .0011) ** 2) * ss(mw * 1.06, mw * .96, ax) * (y < -.10) * .85)
        inside = ss(*((-.0050, -.0095) if q['ince'] else (-.0025, -.0060)), at(outer)) * (y < -.05) * (ax < mw * 1.1) * (np.abs(z - s.mouth(x)) < .030)
        c = mixc(c, rgb('#3A0F0E'), inside)
        if q['cil']:
            rng = np.random.default_rng(7)
            for _ in range(34):
                f = np.array((rng.uniform(.018, .095) * rng.choice((-1, 1)), rng.uniform(1.268, 1.312)))
                c = mixc(c, rgb('#A8623E'), np.exp(-((x - f[0]) ** 2 + (z - f[1]) ** 2) / rng.uniform(1.6e-6, 4.5e-6)) * front * q['cil'])
        if q['ben']: c = mixc(c, rgb('#5A3020'), np.exp(-(((x - q['ben'][0]) ** 2 + (z - q['ben'][1]) ** 2) / 1.1e-5) ** 2) * front)

        def weights(a):
            r = np.hypot(a[:, 0], a[:, 1] - .005)
            t = np.maximum(ss(1.120, 1.180, a[:, 2]), ss(.090, .105, r) * (a[:, 2] > 1.13))
            low = 1 - ss(1.070, 1.120, a[:, 2])
            return {'Head': t, 'Neck': (1 - t) * (1 - low), 'Chest': (1 - t) * low}

        r2 = q['goz_r'] * .965 + .004

        def hidden(a):
            m_ = np.zeros(len(a), bool)
            for sx in (1, -1):
                d = a - s.eye * np.array((sx, 1, 1))
                m_ |= (np.linalg.norm(d, axis=1) < r2) & (d[:, 1] > -.004)
            return m_
        s.k.add(o, 'Skin', q['ucgen'], weights, c, head=True, density=1.15, keys=lambda a: s.fields(a, neck=True), hide=hidden)

    def front(s, x, z):
        """Alnın o noktadaki yüzeyi (y)."""
        g, h = s.alin
        i, k = (int(round((c - a) / g.step)) for c, a in ((x, g.at[0]), (z, g.at[2])))
        return g.at[1] + g.step * int(np.argmax(h[i, :, k] < 0))

    # ---------- göz ve kapak ----------
    def eyes(s):
        q = s.p
        R = q['goz_r'] * .965
        for sx in (1, -1):
            at = s.eye * np.array((sx, 1, 1))
            look = Vector((math.sin(math.radians(q['bakis'][0])) - .05 * sx, -1, math.sin(math.radians(q['bakis'][1])))).normalized().to_track_quat('Z', 'Y').to_matrix()
            hi, lo = s.ball(at, R, look, 72, np.concatenate([np.linspace(0, 40, 60), np.linspace(41, 125, 24)])), s.ball(at, R, look, 18, [0, 10, q['iris_r'], 34, 48, 66, 88, 112])
            v = (co(hi) - at) @ np.array(look) / R
            an = np.degrees(np.arccos(np.clip(v[:, 2], -1, 1)))
            th = np.arctan2(v[:, 1], v[:, 0])
            c = np.tile(rgb('#F7F2E8'), (len(v), 1))
            c = mixc(c, rgb('#E2B7A6'), ss(38, 80, an) * .55)
            ir, ri = rgb(q['iris']), q['iris_r']
            tone = np.clip(1.22 - .62 * np.sin(th) + .16 * np.sin(23 * th) * ss(8, 16, an), .5, 1.9)
            c = np.where((an < ri)[:, None], np.clip(ir * tone[:, None], 0, 1), c)
            c = mixc(c, ir * .28, np.exp(-((an - ri + .6) / 1.7) ** 2))
            c = mixc(c, rgb('#0B0706'), 1 - ss(ri * .50, ri * .56, an))
            # Boyalı parıltı: her ışıkta canlı baksın.
            hx, hz = v[:, 0] + .13, v[:, 1] - .17
            c = mixc(c, np.ones(3), 1 - ss(.065, .085, np.hypot(hx, hz)))
            hx, hz = v[:, 0] - .12, v[:, 1] + .15
            c = mixc(c, np.ones(3), (1 - ss(.028, .042, np.hypot(hx, hz))) * .75)

            def turn(yaw, pitch, a=at):
                m = np.array(Matrix.Rotation(math.radians(yaw), 3, 'Z') @ Matrix.Rotation(math.radians(pitch), 3, 'X'))
                return lambda w: (w - a) @ (m.T - np.eye(3))
            yan, ust = turn(20, 0), turn(0, -14)
            s.k.add(hi, 'Eye', 0, 'Head', c, head=True, density=1.9, lo=lo, keys=lambda w, f=yan, h=ust: dict(BakYan=f(w), BakUst=h(w)))

            lids = []
            for seg, rows in ((40, 26), (12, 7)):
                v0, f, ring = lid_grid(at, q['goz_r'] + .0016, q['ust'], 96, seg, rows, q['aci'])
                lids.append((v0, f, ring))
            o = ag(f'kapak{sx}', lids[0][0], lids[0][1])
            ring = lids[0][2]
            edge = ss(ring.max() - 5.5, ring.max() - 1.5, ring.astype(float))
            c = mixc(np.tile(s.skin * .97, (len(ring), 1)), s.red, .22)
            c = mixc(c, rgb('#3B231B'), edge * .85)
            low = ag(f'kapak{sx}_lo', lids[1][0], lids[1][1])
            half = lid_grid(at, q['goz_r'] + .0020, (q['ust'] + q['alt'] - 3) / 2, 96, 12, 7, q['aci'])[0]
            shut = lid_grid(at, q['goz_r'] + .0020, q['alt'] - 3, 96, 12, 7, q['aci'])[0]
            wide = lid_grid(at, q['goz_r'] + .0016, min(56, q['ust'] + 13), 96, 12, 7, q['aci'])[0]
            hard = lid_grid(at, q['goz_r'] + .0016, q['ust'] - 14, 96, 12, 7, q['aci'])[0]
            b = lids[1][0]
            s.k.add(o, 'Skin', 0, 'Head', c, head=True, lo=low,
                    keys=dict(Kirp1=half - b, Kirp2=shut - b, KasYukari=wide - b, KasCatik=hard - b, BakUst=(wide - b) * .7, Gulus=(half - b) * .35))

    def ball(s, at, r, turn, seg, rings):
        v, f = [], []
        for a in np.radians(rings):
            for i in range(seg):
                t = 2 * math.pi * i / seg
                p = turn @ Vector((math.sin(a) * math.cos(t), math.sin(a) * math.sin(t), math.cos(a)))
                v.append((at[0] + p.x * r, at[1] + p.y * r, at[2] + p.z * r))
        for i in range(len(rings) - 1):
            for j in range(seg):
                f.append((i * seg + j, (i + 1) * seg + j, (i + 1) * seg + (j + 1) % seg, i * seg + (j + 1) % seg)[::1])
        return ag('goz', v, f)

    def teeth(s, height=.011, tongue=True):
        """Üst dişler ve dil; ağız açılınca görünür."""
        q = s.p
        g = Alan((0, -.110 - q['tumsek'], q['agiz_z']), (.050, .045, .030), .0012)
        w = q['agiz_w'] * .66
        # Dişler dudağın hemen arkasında: yüzün oradaki gerçek yüzeyinden ölçülür.
        ix, iz = (int(round((c - a) / g.step)) for c, a in ((0, g.at[0]), (q['agiz_z'], g.at[2])))
        line = s.skull(g)[ix, :, iz]
        front = g.at[1] + g.step * np.argmax(line < 0) if (line < 0).any() else -.1
        my = max(s.lip_y, front + .0045)
        arc = np.sqrt((g.X / w) ** 2 + ((g.Y - my - .034) / .030) ** 2) * .030 - .030
        zt = s.mouth(g.X)
        band = np.maximum(np.maximum(np.abs(arc) - .0032, g.Y - my - .026), np.abs(g.Z - zt - .0015 - height * .5) - height * .5)
        for x in (-.0195, -.0095, 0, .0095, .0195): band = np.maximum(band, .0007 - np.abs(g.X - x))
        o = g.mesh(np.maximum(band - .0008, s.skull(g) + .0045), 'dis')
        s.k.add(o, 'Skin', 260, 'Head', rgb('#FBF5E6'), head=True, density=.7)
        if tongue:
            t = g.E((0, my + .036, q['agiz_z'] - .0135), (w * .72, .024, .0070))
            o = g.mesh(np.maximum(t, s.skull(g) + .0045), 'dil')
            s.k.add(o, 'Skin', 120, 'Head', rgb('#C4585A'), head=True, density=.5, keys=lambda v: dict(Cene=s.fields(v)['Cene']))

    # ---------- kıl ----------
    def tuft(s, name, pts, radii, dark, light, fr=430, sweep=-.45, amp=.0014, tris=500, tilt=0, keys=None, half=True, flat=1.):
        """Oluklu kıl demeti (bıyık, kaş). Noktalar sol yana verilir, sağa aynalanır."""
        p = np.array(pts)
        c, r = (p.min(0) + p.max(0)) / 2, (p.max(0) - p.min(0)) / 2 + max(radii) + .012
        hx = max(abs(p[:, 0]).max() + max(radii) + .012, .02)
        g = Alan((0, c[1], c[2]), (hx, r[1], r[2]), .0014)
        f = g.T(pts, radii, 36)
        ph = (g.Z + sweep * np.abs(g.X) + tilt * np.abs(g.X) ** 2) * fr
        f = f + amp * np.sin(ph) + amp * .5 * np.sin(1.9 * ph + 40 * g.Y)
        if half: f = g.mir(np.where(g.X >= -.003, f, .05))
        o = g.mesh(f, name)
        a = co(o)
        ph = (a[:, 2] + sweep * np.abs(a[:, 0]) + tilt * np.abs(a[:, 0]) ** 2) * fr
        t = np.clip(.5 - .5 * np.sin(ph) - .3 * np.sin(2.3 * ph), 0, 1)
        s.k.add(o, 'Hair', tris, 'Head', mixc(np.tile(rgb(dark), (len(a), 1)), rgb(light), t), head=True, density=1.1,
                keys=keys or (lambda v: s.fields(v, hold=True)))
        return o

    def brows(s, pts, radii, dark, light, tris=420, amp=.0011):
        """Kaşlar ifadeyle birlikte bütün olarak kayar."""
        def move(v):
            x, z = v[:, 0], v[:, 2]
            ax, side = np.abs(x), np.sign(x)
            inner = 1 - ss(.02, .085, ax)
            zero = 0 * x
            return dict(KasYukari=np.stack([zero, zero, .013 + .004 * np.exp(-((ax - .06) / .03) ** 2)], 1),
                        KasCatik=np.stack([-side * inner * .008, -inner * .002, -.004 - inner * .012], 1),
                        Uzgun=np.stack([zero, zero, inner * .012 - (1 - inner) * .006], 1),
                        Gulus=np.stack([zero, zero, zero + .003], 1))
        return s.tuft('kas', pts, radii, dark, light, 560, .8, amp, tris, keys=move)
