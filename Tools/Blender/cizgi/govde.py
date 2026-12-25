"""Gövde, kıyafet, kol, el, pantolon ve ayakkabı. Kıyafetler aynı gövde biçiminin dışa doğru kaydırılmış kabuklarıdır."""
import math

import numpy as np

from alan import *
from kisi import AVUC, BILEK, DIRSEK, EL, FO, HA, OMUZ, PARMAK, THUMB, UP, el, finger

SPINE = ['Hips', 'Spine', 'Chest', 'LeftShoulder', 'RightShoulder']
KUMAS = ('noise', 620, .30)
YUN = ('noise', 380, .55)
DERI = ('cell', 95, .28)
OMUZBASI = np.array((.180, .002, 1.062))


def grey(v, dark, t):
    """Nötr kumaş tonu: rengi malzeme verir."""
    return np.repeat((.97 - (.97 - dark) * np.clip(t, 0, 1))[:, None], 3, 1) if not np.isscalar(t) else np.full((len(v), 3), .97)


class Govde:
    def __init__(s, k, ten='#E3A682', gogus=(.190, .132, .150), gobek=(.208, .188, .175), gobek_at=(-.030, .800),
                 kalca=(.182, .152, .100), omuz=(.066, .064, .058), kol=1., bacak=1., boyun=1.):
        s.k, s.skin = k, rgb(ten)
        s.gogus, s.gobek, s.gobek_at, s.kalca, s.omuz, s.kol, s.bacak, s.boyun = gogus, gobek, gobek_at, kalca, omuz, kol, bacak, boyun
        s.g = g = Alan((0, -.012, .862), (.264, .262, .302), .0027)
        E = g.E
        t = U(E((0, .008, 1.00), gogus), E((0, *gobek_at), gobek), k=.10)
        t = U(t, E((0, .000, .66), kalca), k=.07)
        s.tor = U(t, g.mir(E((.165, .004, 1.062), omuz)), k=.055)
        s.neck = g.C((0, .008, 1.08), (0, .006, 1.135), .088 * boyun, .084 * boyun)
        s.r = np.hypot(g.X, g.Y - .006)
        s.ax = np.abs(g.X)
        s.tree = None

    def torso(s, v):
        return near(v, s.k.seg, SPINE, 4, 4)

    def sleeve_w(s, v):
        return near(v, s.k.seg, ['Chest', 'LeftShoulder', 'LeftUpperArm', 'LeftLowerArm'], 5, 3)

    def add(s, f, name, key, tris, weights=None, color=None, **kw):
        o = s.g.mesh(f, name)
        return s.k.add(o, key, tris, weights or s.torso, color(co(o)) if callable(color) else color, **kw)

    def front(s, f, x, z):
        """f yüzeyinin önden bakınca (x, z) noktasındaki yeri ve yönü."""
        g = s.g
        i, k = (int(round((a - b) / g.step)) for a, b in ((x, g.at[0]), (z, g.at[2])))
        line = f[i, :, k]
        j = int(np.argmax(line < 0))
        y = g.axes[1][j] - g.step * line[j] / (line[j] - line[j - 1])
        n = np.array([f[i + 2, j, k] - f[i - 2, j, k], f[i, j + 2, k] - f[i, j - 2, k], f[i, j, k + 2] - f[i, j, k - 2]])
        return np.array((x, y, z)), n / np.linalg.norm(n)

    # ---------- gömlek ----------
    def shirt(s, seen=None, acik=.60, taban=1.050, key='Shirt', tris=1500, color=None, bump=KUMAS, hem=.655, collar=True, collar_open=.52, kanat=.058, bisiklet=False):
        """seen: gömleğin göründüğü yer (eksi içeride). acik: boyun açıklığının genişliği."""
        g, X, Y, Z = s.g, s.g.X, s.g.Y, s.g.Z
        f = s.tor + .0022 * np.sin(60 * Z + 25 * X) * np.cos(30 * X)
        f = np.maximum(f, hem - Z)
        if bisiklet:  # bisiklet yaka: boynun dibini saran düzgün kenar
            f = U(f, g.E((0, -.020, 1.040), (.124 * s.boyun ** .5, .098, .085)), k=.03)
            f = I(f, Z - 1.066 - .28 * (Y + .02), k=.005)
        else: f = U(f, s.neck, k=.03)
        if acik: f = D(f, np.maximum(np.maximum(s.ax - (Z - taban) * acik, taban - Z), Y + .02), k=.006)
        s.shirt_f = f
        if seen is not None: f = np.maximum(f, seen - .022)
        s.add(f, 'gomlek', key, tris, color=color, bump=bump)
        if collar: s.collar('yaka', key, kanat, collar_open, color, bump)

    def collar(s, name, key, kanat, collar_open, color=None, bump=KUMAS, off=.0095, thick=.0052, tris=720):
        """Boynu saran devrik yaka; uçları göğse iner."""
        X, Y, Z = s.g.X, s.g.Y, s.g.Z
        a = np.abs(np.arctan2(X, -(Y - .004)))
        low = 1.112 - kanat * np.exp(-((a - .62) / .40) ** 2) * (a > .62) - kanat * (a <= .62)
        b = U(s.tor, s.neck, k=.03)
        c = np.abs(b - off - .10 * np.clip(1.10 - Z, 0, .05)) - thick
        c = I(c, low - Z, k=.006)
        c = I(c, Z - 1.156, k=.006)
        c = I(c, np.sqrt((X / .128) ** 2 + ((Y + .010) / .150) ** 2) * .13 - .13, k=.008)
        c = I(c, np.where(Y < 0, (.008 + (1.150 - Z) * collar_open - s.ax) * .85, -1), k=.006)
        s.add(c, name, key, tris, color=color, bump=bump)

    def tie(s, low=.80, width=.030):
        X, Y, Z = s.g.X, s.g.Y, s.g.Z
        f = s.shirt_f
        w = .012 + (width - .012) * np.clip((1.055 - Z) / (1.055 - low), 0, 1)
        t = np.maximum(np.maximum(np.abs(f - .006) - .0045, s.ax - w), np.maximum(low - .02 + s.ax * .8 - Z, Z - 1.075))
        t = np.maximum(t, Y + .02)
        p, _ = s.front(f, 0, 1.066)
        knot = s.g.E(p + np.array((0, -.004, .004)), (.021, .014, .019))
        s.add(U(t, knot, k=.006), 'kravat', 'Tie', 420, color=lambda v: grey(v, .72, (np.sin((v[:, 0] + v[:, 2]) * 210) > .55).astype(float)), bump=KUMAS)

    # ---------- yelek ----------
    def vest(s, color=None, chain=True, bump=YUN, buttons=5, off=.0125, dip=.865):
        X, Y, Z = s.g.X, s.g.Y, s.g.Z
        half = .112 * np.clip((Z - dip) / .24, 0, 2) ** .9
        hole = np.maximum(np.maximum(s.ax - half, dip - Z), Y + .01)
        f = D(s.tor - off, hole, k=.006)
        f = D(f, np.maximum(s.r - .104, 1.05 - Z), k=.006)
        f = D(f, s.g.mir(s.g.E((.232, .004, 1.030), (.070, .15, .112), ry=8)), k=.008)
        f = np.maximum(f, .648 - .030 * (Y < 0) * (1 - np.clip(np.abs(s.ax - .052) / .055, 0, 1)) - Z)
        f = f - .0035 * ss(-.017, -.013, X) * (Y < -.05) * (Z < dip + .02)
        s.outer = f
        s.add(f, 'yelek', 'Jacket', 2300, color=color, bump=bump)
        for sx in (-1, 1): s.welt(f, sx, .108, .775)
        s.buttons(f, [(.002, z) for z in np.linspace(dip - .023, .665, buttons)])
        if chain: s.chain(f, (.004, .720), (.114, .772), .040)
        return hole

    def welt(s, f, sx, x, z, w=.036, h=.0055, key='Jacket', tris=70, tilt=.06):
        """Cep ağzı."""
        X, Y, Z = s.g.X, s.g.Y, s.g.Z
        d = np.maximum(np.maximum(np.abs(f - .001) - .0042, np.abs(X * sx - x) - w), np.abs(Z - z - tilt * (X * sx - x)) - h)
        s.add(np.maximum(d, Y), 'cep', key, tris, bump=KUMAS)

    def buttons(s, f, places, r=.0120, key='Metal', holes=True):
        for x, z in places:
            p, n = s.front(f, x, z)
            v, q = [], []
            seg, prof = 14, [(0, .0052), (.55, .0050), (.62, .0036), (.70, .0050), (.88, .0056), (1, .0030), (1, -.002)]
            t = Vector(n).to_track_quat('Z', 'Y').to_matrix()
            for a, h in prof:
                for i in range(seg):
                    b = 2 * math.pi * i / seg
                    v.append(p + np.array(t @ Vector((math.cos(b) * a * r, math.sin(b) * a * r, h * r / .012))))
            for i in range(len(prof) - 1):
                for j in range(seg): q.append((i * seg + j, (i + 1) * seg + j, (i + 1) * seg + (j + 1) % seg, i * seg + (j + 1) % seg))
            o = ag('dugme', v, q)
            lo = copy(o, 'dugme_lo')
            s.k.add(o, key, 0, s.torso, grey(np.array(v), .55, np.repeat([a < .6 for a, _ in prof], seg).astype(float)), lo=lo, density=.6)

    def chain(s, f, a, b, sag, links=17, key='Metal'):
        """Köstek: iki nokta arasında sarkan halkalar."""
        pts = []
        for u in np.linspace(0, 1, links + 1):
            p, n = s.front(f, a[0] + (b[0] - a[0]) * u, a[1] + (b[1] - a[1]) * u - sag * 4 * u * (1 - u))
            pts.append(p + n * .0045)
        v, q = [], []
        for k in range(links):
            d = pts[k + 1] - pts[k]
            l = np.linalg.norm(d)
            m = np.array(Vector(d).to_track_quat('X', 'Z').to_matrix() @ Matrix.Rotation(math.radians(90 * (k % 2) + 20), 3, 'X'))
            base = len(v)
            S, T = 8, 5
            for i in range(S):
                t = 2 * math.pi * i / S
                for j in range(T):
                    u = 2 * math.pi * j / T
                    rr = 1 + .30 * math.cos(u)
                    v.append((pts[k] + pts[k + 1]) / 2 + m @ np.array((math.cos(t) * l * .72 * rr, math.sin(t) * l * .46 * rr, .0022 * math.sin(u))))
            for i in range(S):
                for j in range(T): q.append((base + i * T + j, base + (i + 1) % S * T + j, base + (i + 1) % S * T + (j + 1) % T, base + i * T + (j + 1) % T))
        o = ag('zincir', v, q)
        s.k.add(o, key, 0, s.torso, None, lo=copy(o, 'zincir_lo'), density=.5)

    # ---------- ceket ----------
    def suit(s, dip=.850, off=.0165, hem=.590, lapel=.050, color=None, bump=YUN, buttons=2, square=None, lapel_key='Jacket', gap=.30, wide=.098):
        X, Y, Z = s.g.X, s.g.Y, s.g.Z
        top = 1.075
        half = wide * np.clip((Z - dip) / (top - dip), 0, 1.3) ** .85
        half = np.where(Z < dip, np.clip(dip - .035 - Z, 0, 1) * gap, half)
        hole = np.maximum(s.ax - half, Y + .01)
        base = s.tor - off
        f = D(base, hole, k=.005)
        f = D(f, np.maximum(s.r - .100, 1.052 - Z), k=.006)
        f = np.maximum(f, hem + .012 * ss(.05, .16, s.ax) * (Y < 0) - Z)
        f = f + .0016 * np.sin(46 * Z + 18 * X + 9 * Y) * ss(.98, .90, Z)
        s.outer = f
        s.add(f, 'ceket', 'Jacket', 2700, color=color, bump=bump, hide=s.deep)
        # Devrik yaka: V boyunca genişleyen kabuk, üstünde çentik.
        e = s.ax - half
        wide_ = lapel * np.clip((Z - dip) / .13, 0, 1) ** .7
        shell = np.abs(base - .0040) - .0036
        lap = np.maximum(np.maximum(shell, -.003 - e), e - wide_)
        lap = np.maximum(np.maximum(lap, Z - 1.030 - .35 * (s.ax - .09)), np.maximum(dip + .004 - Z, Y + .0))
        up = np.maximum(np.maximum(shell, -.003 - e), e - lapel * .82)
        up = np.maximum(np.maximum(up, 1.040 + .35 * (s.ax - .09) - Z), Y + .0)
        nb = U(s.tor, s.neck, k=.03)
        back = np.maximum(np.abs(nb - .0150) - .0046, np.maximum(1.070 - .25 * np.clip(Y, -.1, .05) - Z, Z - 1.128))
        back = np.maximum(back, -.004 - Y * .6 - .010)
        coll = U(up, np.maximum(back, s.r - .150), k=.012)
        s.add(U(lap, coll, k=0), 'devrik', lapel_key, 1000, color=color, bump=bump)
        if buttons: s.buttons(f, [(.006, dip - .012 - .062 * i) for i in range(buttons)], .0125)
        for sx in (-1, 1): s.welt(f, sx, .116, .705, .036, .0105)
        if square:
            q = np.maximum(np.maximum(np.abs(f - .003) - .004, np.abs(X - .098) - .020), np.abs(Z - .985 - .010 * np.cos(150 * (X - .098))) - .010)
            s.add(np.maximum(q, Y), 'mendil', 'Trim', 90, bump=KUMAS)
        return hole

    def deep(s, v):
        """Açıklığın gömleğin altında kalan iç duvarı: görünmez, dokuda da göğsün üstüne biner."""
        i = tuple(np.clip(np.rint((v[:, j] - s.g.at[j]) / s.g.step).astype(int), 0, s.tor.shape[j] - 1) for j in range(3))
        return (s.tor[i] < -.016) & (v[:, 2] > .66)

    # ---------- fermuarlı üst ----------
    def zipped(s, off=.0135, hem=.612, open_=1.030, color=None, bump=KUMAS, rib=True, stand=.074, zip_at=0., tris=2600, trim_key='Trim', slack=1., ring=True):
        X, Y, Z = s.g.X, s.g.Y, s.g.Z
        base = s.tor - off
        hole = np.maximum(np.maximum(np.abs(X - zip_at) - (Z - open_) * .55, open_ - Z), Y + .01)
        f = D(base, hole, k=.006)
        f = D(f, np.maximum(s.r - .100, 1.066 - Z), k=.006)
        if rib and ring:  # yaka ceketin içinden değil, kenarından yükselsin
            rho = np.sqrt((X / 1.04) ** 2 + (Y - .004) ** 2)
            f = D(f, np.maximum(rho - .1140 * s.boyun ** .5 - .10 * (Z - 1.05) - .0045, 1.034 + .10 * Y - Z), k=.004)
        f = f + slack * (.0030 * np.sin(44 * Z + 20 * X + 12 * Y) * ss(1.0, .92, Z) + .0040 * np.exp(-((Z - hem - .060) / .016) ** 2) * -1)
        f = np.maximum(f, hem - Z)
        s.outer = f
        s.add(f, 'mont', 'Jacket', tris, color=color, bump=bump, hide=s.deep)
        an = np.arctan2(X, Y)
        if rib and ring:  # boynu saran dik yaka
            rho = np.sqrt((X / 1.04) ** 2 + (Y - .004) ** 2)
            up = np.abs(rho - .1140 * s.boyun ** .5 - .10 * (Z - 1.05)) - .0058
            up = I(up, np.abs(Z - 1.040 - stand / 2 - .10 * Y) - stand / 2, k=.005)
            up = D(up, np.maximum(np.abs(X - zip_at) - .010 - np.clip(Z - 1.045, 0, 1) * .55, Y + .02), k=.006)
            s.add(up - .0012 * np.sin(an * 74), 'dikyaka', trim_key, 640, bump=bump)
        elif not rib:
            s.collar('devrikyaka', 'Jacket', .066, .95, color, bump, .0165, .0062, 820)
        if rib:
            b = np.maximum(np.abs(base - .001) - .0055, np.abs(Z - hem - .020) - .023) - .0016 * np.sin(an * 84)
            s.add(b, 'bel', trim_key, 760, bump=KUMAS)
        z = np.maximum(np.maximum(np.abs(f - .001) - .0042, np.abs(X - zip_at) - .0052), np.maximum(Z - open_ - .004, hem + (.005 if rib else .012) - Z))
        z = np.maximum(z + .0012 * np.sin(Z * 700), Y)
        s.add(z, 'fermuar', 'Metal', 220)
        return hole

    def patch(s, f, region, name, key, tris=160, thick=.0032, lift=.0012, color=None, bump=KUMAS):
        """Yüzeye oturan şerit ya da parça: region eksi olan yerde."""
        s.add(np.maximum(np.abs(f - lift) - thick, region), name, key, tris, color=color, bump=bump)

    # ---------- kol ----------
    def arm_grid(s):
        return Alan((.335, -.020, .890), (.215, .125, .245), .0024)

    def sleeve(s, kind='uzun', key='Jacket', cuff='Trim', color=None, bump=KUMAS, r=1., tris=1000, stripes=None, stripe_key='Trim', folds=1.):
        """kind: uzun (bileğe kadar), rulo (dirsek altında kıvrık), lastik (büzgülü bilek)."""
        g = s.arm_grid()
        X, Y, Z = g.X, g.Y, g.Z
        q = r * s.kol
        if kind == 'rulo':
            end = DIRSEK + .060 * FO
            pts, rad = [OMUZBASI, OMUZ + .11 * UP, DIRSEK, end + .03 * FO], [.066, .064, .058, .054]
        else:
            end = BILEK - .010 * FO
            pts, rad = [OMUZBASI, OMUZ + .11 * UP, DIRSEK, DIRSEK + .12 * FO, end + .03 * FO], [.067, .064, .059, .054, .049]
        rad = [a * q for a in rad]
        if kind != 'rulo': rad[-1], rad[-2] = max(rad[-1], .0440), max(rad[-2], .0460)  # el bileği kolun içinden taşmasın
        f, u = g.T(pts, rad, 30, True)
        ax = (X - OMUZBASI[0]) * .69 - (Z - OMUZBASI[2]) * .72
        f = f + folds * .0032 * np.sin(95 * ax + 14 * Y + 3 * np.sin(20 * X)) * np.clip(u * 3 - .4, 0, 1)
        along = sum(d * (c - e) for d, c, e in zip(FO, (X, Y, Z), end))
        if kind == 'lastik': f = f - .008 * np.exp(-((along + .036) / .018) ** 2)
        f = np.maximum(f, along - (.004 if kind == 'rulo' else 0))
        o = g.mesh(f, 'kol')
        s.k.add(o, key, tris, s.sleeve_w, color(co(o)) if callable(color) else color, twin=True, bump=bump)
        axis = np.sqrt(sum((c - e - along * d) ** 2 for d, c, e in zip(FO, (X, Y, Z), end)))
        if kind == 'rulo':
            c = np.maximum(axis - .0605 * q, np.abs(along - .002) - .015) - .004 + .0020 * np.sin(240 * along)
        elif kind == 'lastik':
            an = np.arctan2(Y - end[1] - along * FO[1], (X - end[0] - along * FO[0]) * .76 + (Z - end[2] - along * FO[2]) * .65)
            c = np.maximum(axis - max(.0460 * q, .0425), np.abs(along + .003) - .019) - .003 - .0014 * np.sin(an * 30)
        else:
            c = np.maximum(axis - max(.0445 * q, .0428), np.abs(along + .001) - .013) - .003
        o = g.mesh(c, 'manset')
        s.k.add(o, cuff, 330, lambda v: near(v, s.k.seg, ['LeftLowerArm', 'LeftUpperArm'], 5, 2), None if cuff != key else (color(co(o)) if callable(color) else color), twin=True, bump=bump)
        for i, a in enumerate(stripes or []):
            c = curve(pts, 30)
            t = np.clip(u, 0, 1) * 29
            i0 = np.clip(t.astype(int), 0, 28)
            fr = (t - i0)[..., None]
            m = c[i0] * (1 - fr) + c[i0 + 1] * fr
            n = (X - m[..., 0]) * .76 + (Z - m[..., 2]) * .65
            w = np.arctan2(Y - m[..., 1], n) - a
            st = np.maximum(np.maximum(np.abs(f - .0008) - .0030, np.abs(w) * .058 - .0052), np.maximum(.10 - u, along + .030) * .05)
            o = g.mesh(st, f'serit{i}')
            s.k.add(o, stripe_key, 230, s.sleeve_w, None, twin=True, bump=bump)

    # ---------- el ----------
    def hand(s, bare=False, color=None, hairy=0, ince=0, oje=None):
        """bare: ön kol açıkta (kıvrık kol). ince: el bu kadar (metre) inceltilir, eklemler yerinde kalır. oje: tırnak rengi. Parmaklar ayrı kemiklere bağlanır."""
        q = s.kol
        ends = np.array([el(x) for x in [finger(n)[2] for n in PARMAK] + [THUMB[2]]] + [DIRSEK + .035 * FO if bare else BILEK - .040 * FO])
        lo, hi = ends.min(0) - (.058 * q if bare else .044), ends.max(0) + (.058 * q if bare else .044)
        h = Alan((lo + hi) / 2, (hi - lo) / 2, .0019 if bare else .0015)
        world = h.X, h.Y, h.Z
        h.local(BILEK, EL)
        X, Y, Z = h.X, h.Y, h.Z
        f = h.B((0, 0, -.044), (.0505, .0205, .044), .0200)
        if bare:
            e1, e2 = ((np.array(p) - BILEK) @ EL for p in (DIRSEK, DIRSEK + .10 * FO))
            fore = U(h.C(e1, e2, .046 * q, .0460 * q), h.C(e2, (0, 0, .010), .0460 * q, .0370), k=.02)
            fore = np.maximum(fore, .020 - sum(d * (c - e) for d, c, e in zip(FO, world, DIRSEK)))
            f = U(f, fore, k=.026)
        f = U(f, h.C((0, 0, .034), (0, 0, -.020), .0368, .0350), k=.022)
        f = U(f, h.E((.030, -.012, -.038), (.024, .019, .032)), k=.015)
        f = U(f, h.E((-.032, -.010, -.046), (.018, .016, .032)), k=.012)
        parts = {}
        for n, r in (('Index', (.0148, .0140, .0128)), ('Middle', (.0152, .0144, .0130)), ('Ring', (.0147, .0139, .0126)), ('Pinky', (.0132, .0125, .0114))):
            a, b, c = finger(n)
            q = h.T([a, b, c], [k_ * .93 for k_ in r], 16)
            # Tırnak: uçta hafif basık yüzey.
            q = D(q, h.B((c[0], c[1] + r[2] * 1.02, c[2] + .006), (r[2] * .56, .0024, .0085), .002, rx=-10), k=.0022)
            parts[n] = q
        fingers = None
        for q in parts.values(): fingers = q if fingers is None else np.minimum(fingers, q)
        for n in PARMAK:  # boğum çukurları
            a = finger(n)[0]
            f = U(f, h.E((a[0], .010, a[2] + .004), (.0135, .0105, .0125)), k=.010)
        blend = .012 * ss(-AVUC - .016, -AVUC + .006, Z) + .0008
        hh = np.clip(.5 + .5 * (fingers - f) / blend, 0, 1)
        f = fingers + (f - fingers) * hh - blend * hh * (1 - hh)
        th = h.T(THUMB, [.0185, .0165, .0146], 16)
        th = D(th, h.B((THUMB[2][0] + .010, THUMB[2][1] + .010, THUMB[2][2] + .004), (.0030, .0075, .009), .002, rz=-38), k=.002)
        f = U(f, th, k=.012)
        o = h.mesh(f + ince if ince else f, 'el')
        v = (co(o) - BILEK) @ EL
        c = mixc(np.tile(s.skin, (len(v), 1)), s.skin * np.array((.93, .76, .72)), ss(-.075, -.165, v[:, 2]) * .45)
        for n, r in (('Index', .0128), ('Middle', .0130), ('Ring', .0126), ('Pinky', .0114)):
            t = finger(n)[2]
            d = np.sqrt(((v[:, 0] - t[0]) / (r * .66)) ** 2 + ((v[:, 2] - t[2] - .004) / .0098) ** 2)
            c = mixc(c, rgb(oje or '#F3C9B4'), (1 - ss(.80, 1.02, d)) * (v[:, 1] > t[1] + (r - ince) * .35) * .9)
        d = np.sqrt(((v[:, 1] - THUMB[2][1] - .008) / .0085) ** 2 + ((v[:, 2] - THUMB[2][2] - .003) / .0098) ** 2)
        c = mixc(c, rgb(oje or '#F3C9B4'), (1 - ss(.80, 1.02, d)) * (v[:, 0] > THUMB[2][0] + .006) * .9)

        def weights(a):
            p = (a - BILEK) @ EL  # elin yereli
            seg = {}
            for n in PARMAK: seg[n] = [np.array(q) for q in finger(n)]
            seg['Thumb'] = [np.array(q) for q in THUMB]
            dist = []
            for n, (q0, q1, q2) in seg.items():
                e = 9
                for m, l in ((q0, q1), (q1, q2)):
                    t = np.clip((p - m) @ (l - m) / ((l - m) @ (l - m)), 0, 1)
                    e = np.minimum(e, np.linalg.norm(p - m - t[:, None] * (l - m), axis=1))
                dist.append(e)
            who = np.argmin(np.stack(dist, 1), 1)
            w = {'LeftHand': np.zeros(len(a))}
            for i, (n, (q0, q1, q2)) in enumerate(seg.items()):
                d1, d2 = q1 - q0, q2 - q1
                t1 = (p - q0) @ d1 / (d1 @ d1)
                t2 = (p - q1) @ d2 / (d2 @ d2)
                root = ss(-.32, .30, t1) if n != 'Thumb' else ss(-.15, .45, t1)
                bend = ss(-.22, .22, t2)
                m = who == i
                w['LeftHand'] += np.where(m, 1 - root, 0)
                w['Left' + n + '1'] = np.where(m, root * (1 - bend), 0)
                w['Left' + n + '2'] = np.where(m, root * bend, 0)
            fore = ss(.002, .030, p[:, 2])
            w = {k_: x * (1 - fore) for k_, x in w.items()}
            up = near(a, s.k.seg, ['LeftUpperArm', 'LeftLowerArm'], 6, 2)
            w['LeftLowerArm'] = fore * up['LeftLowerArm']
            w['LeftUpperArm'] = fore * up['LeftUpperArm']
            return w
        s.k.add(o, 'Hand', 2500 if bare else 2100, weights, c, twin=True, density=1.3)

    # ---------- alt ----------
    def pants(s, color=None, bump=KUMAS, r=1., belt=True, crease=0, cuff=0, top=.695):
        g = Alan((0, 0, .388), (.232, .190, .335), .0028)
        X, Y, Z = g.X, g.Y, g.Z
        q = r * s.bacak
        a, b, c = s.kalca
        hip = g.E((0, .004, .635), (a - .008, b - .010, c - .002))
        leg = g.mir(g.T([(.088, 0, .60), (.104, -.012, .345), (.110, .008, .10)], [.100 * q, .086 * q, .080 * q], 24))
        ax = np.abs(X)
        leg = leg + .0042 * np.sin(70 * Z + 16 * ax + 9 * Y) * (np.exp(-((Z - .13) / .05) ** 2) + .8 * np.exp(-((Z - .345) / .05) ** 2))
        if crease: leg = leg - .004 * np.exp(-((ax - .106) / .006) ** 2) * (Y < 0) * ss(.60, .5, Z)
        f = np.maximum(np.maximum(U(hip, leg, k=.045), Z - top), .072 - Z)
        if cuff: f = f - .005 * (np.abs(Z - .092) < .022)
        o = g.mesh(f, 'pantolon')
        s.k.add(o, 'Pants', 2300, lambda v: near(v, s.k.seg, ['Hips', 'LeftUpperLeg', 'LeftLowerLeg', 'RightUpperLeg', 'RightLowerLeg'], 5, 3),
                color(co(o)) if callable(color) else color, bump=bump, density=.8)
        if belt:
            w = np.maximum(np.abs(g.E((0, -.006, .635), (a - .006, b - .008, c)) - .004) - .006, np.abs(Z - .665) - .017)
            o = g.mesh(w, 'kemer')
            s.k.add(o, 'Shoes', 260, 'Hips', np.ones(3) * .45, density=.6)

    def shoes(s, kind='klasik'):
        g = Alan((.116, -.045, .062), (.084, .150, .078), .0018)
        E, X, Y, Z = g.E, g.X, g.Y, g.Z
        w = lambda v: {'LeftFoot': 1 - ss(-.075, -.115, v[:, 1]), 'LeftToes': ss(-.075, -.115, v[:, 1])}
        if kind == 'klasik':
            up = U(E((.114, .010, .065), (.052, .062, .060)), E((.118, -.080, .040), (.055, .088, .044)), k=.04)
            up = D(np.maximum(up, .012 - Z), g.T([(.075, -.045, .083), (.118, -.055, .096), (.16, -.045, .083)], [.0025] * 3), k=.004)
            up = D(up, g.T([(.066, -.100, .050), (.118, -.112, .076), (.170, -.100, .050)], [.0018] * 3), k=.003)
            so = np.maximum(U(E((.114, .012, .02), (.057, .068, .05)), E((.118, -.082, .02), (.060, .095, .05)), k=.04), np.abs(Z - .011) - .011)
            tone, lace = .30, .55
        else:
            up = U(E((.114, .012, .072), (.055, .066, .064)), E((.118, -.082, .046), (.060, .092, .050)), k=.045)
            up = np.maximum(up, .024 - Z)
            up = U(up, E((.114, -.022, .108), (.032, .020, .026), rx=25), k=.012)
            so = np.maximum(U(E((.114, .014, .03), (.063, .074, .07)), E((.118, -.082, .03), (.067, .101, .07)), k=.04), np.abs(Z - .017) - .017) + .0012 * np.sin(Y * 260) * (Z < .014)
            tone, lace = .97, .97
        o = g.mesh(up, 'ayakkabi')
        c = grey(co(o), .97, 0.)
        s.k.add(o, 'Shoes', 620, w, c, twin=True, bump=('noise', 300, .15), density=.9)
        o = g.mesh(so, 'taban')
        s.k.add(o, 'Sole', 220, w, None, twin=True, density=.6)
        for i in range(4):
            y, z = -.040 - i * .017, .100 - i * .0095 - (.0 if kind == 'klasik' else -.010)
            l = g.T([(.086 + i * .002, y - .006, z - .020), (.118, y, z), (.148 - i * .002, y - .006, z - .020)], [.0032] * 3, 10)
            o = g.mesh(l, 'bag')
            s.k.add(o, 'Sole', 60, w, np.ones(3) * lace, twin=True, density=.5)
