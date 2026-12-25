# Kariyer defterinin resimleri: altı başarım dalının bronz, gümüş, altın madalyaları (r) ve on beş yetenek simgesi (yt).
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ortak import *
setup(224, 64)
U_, T_ = np.sqrt(X * X + Z * Z), np.arctan2(X, Z)
MAVI = lambda: mat('#7FD0FF', .12, coat=1, sss=.2, bottom='#1F7AE0')

# ---------- madalyalar ----------
MINE = (('#1FA86A', '#07502E'), ('#2A9AD8', '#0A3F8A'), ('#E8404A', '#7A0A1E'), ('#F0923A', '#9A3A0A'), ('#9A5AF0', '#3A1488'), ('#F0509A', '#8A0E50'))
def disk(R, h, at=0, e=.05):
    a, b = U_ - R + e, np.abs(Y - at) - h + e
    return np.minimum(np.maximum(a, b), 0) + np.sqrt(np.maximum(a, 0) ** 2 + np.maximum(b, 0) ** 2) - e
def maca(s): return [(p * s, -q * s + .10 * s) for p, q in heart(1, 50)]
def amblem(g, m):
    if g == 0:
        add(slab(maca(.36), .05, .03, at=(0, -.24, .13), puff=.16), m); add(slab([(-.05, .04), (.05, .04), (.17, -.30), (-.17, -.30)], .05, .03, at=(0, -.24, -.02), puff=.05), m)
    elif g == 1: text('$', m, 'ROCKEB.TTF', fit=(.62, .84), depth=.05, bevel=.03, at=(0, -.24, 0))
    elif g == 2: add(slab(star(5, .47, .22), .05, .03, at=(0, -.24, -.02), puff=.20), m)
    elif g == 3: add(D(U(slab([(-.46, .02), (.46, .02), (0, .44)], .06, .03, at=(0, -.24, 0), puff=.05), slab([(-.31, .04), (.31, .04), (.31, -.38), (-.31, -.38)], .06, .03, at=(0, -.24, 0)), box((.05, .05, .11), .01, (.24, -.24, .30))), slab([(-.08, -.42), (.08, -.42), (.08, -.10), (-.08, -.10)], .2, .02, at=(0, -.30, 0))), m)
    elif g == 4: add(U(slab([(-.46, -.30), (.46, -.30), (.52, .26), (.24, .02), (0, .42), (-.24, .02), (-.52, .26)], .05, .03, at=(0, -.24, 0), puff=.09), *[ball(.065, (x, -.26, z)) for x, z in ((-.52, .29), (0, .45), (.52, .29))]), m)
    else: text('7', m, 'ariblk.ttf', fit=(.70, .84), depth=.05, bevel=.03, at=(0, -.24, 0))
def madalya(g, t):
    def f():
        m = (COPPER, SILVER, GOLD)[t]; a, b = MINE[g]
        kur = mat(a, .4, coat=.4, bottom=b)
        for s in (-1, 1): add(slab([(s * .04, -.10), (s * .42, -.10), (s * .62, -1.14), (s * .40, -1.0), (s * .22, -1.16)], .035, .02, at=(0, .10 + .03 * s, 0)), kur)
        if t == 2: add(slab(star(16, .98, .80), .07, .03, at=(0, .06, 0), puff=.10), m(.16))
        elif t == 1: add(disk(.86 + .045 * np.cos(T_ * 12), .08, .05), m(.2))
        else: add(disk(.83 + .018 * np.cos(T_ * 36), .08, .05), m(.3))
        add(disk(.76, .11), m(.16)); add(D(disk(.70, .16, 0, .05), disk(.585, .3, -.12, .01), k=.01), m(.1)); add(disk(.59, .13, 0, .02), mat(a, .14, coat=1, bottom=b))
        add(U(*[ball(.030, (x, -.165, z)) for x, z in ring(28, .645)]), m(.06)); amblem(g, m(.08))
        if t == 2: add(U(*[slab(star(4, r, r * .22), .015, .008, at=p) for r, p in ((.20, (.56, -.42, .58)), (.13, (-.62, -.42, .36)))]), mat('#FFFFFF', .2, emit=1.8))
        tilt(4, 10); return dict(scale=2.36)
    return f

# ---------- yetenekler ----------
def goz():
    k = [(-.98, 0), (-.60, .40), (0, .58), (.60, .40), (.98, 0), (.60, -.40), (0, -.58), (-.60, -.40)]
    add(slab(smooth(k, 6), .10, .06, puff=.24), WHITE()); add(ball((.40, .20, .40), (0, -.26, 0)), mat('#3AC87A', .1, coat=1, bottom='#0A6A3A', emit=.15)); add(ball((.20, .12, .20), (0, -.42, 0)), INK()); add(U(ball(.075, (-.12, -.53, .14)), ball(.035, (.12, -.52, -.10))), WHITE())
    add(tube(curve([(-1.0, -.06, .06), (-.62, -.12, .47), (0, -.16, .66), (.62, -.12, .47), (1.0, -.06, .06)], 26), .075), mat('#3A1E5A', .3, coat=.8)); add(U(*[cap((x, -.14, z), (x * 1.22, -.16, z + .24), .045, .015) for x, z in ((-.62, .48), (-.32, .60), (0, .66), (.32, .60), (.62, .48))]), mat('#3A1E5A', .3)); tilt(4, 10)
def buz():
    m = mat('#BFEAFF', .08, coat=1, trans=.25, ior=1.3, bottom='#3FA0F0', emit=.2, emit_color='#5AB8FF'); f = [ball((.20, .14, .20))]
    for i in range(6):
        a = i * math.pi / 3; c, s = math.cos(a + math.pi / 2), math.sin(a + math.pi / 2); f.append(cap((0, 0, 0), (c * .92, 0, s * .92), .085, .07))
        for r, l in ((.44, .30), (.70, .22)):
            for q in (-1, 1): b = a + math.pi / 2 + q * .95; f.append(cap((c * r, 0, s * r), (c * r + math.cos(b) * l, 0, s * r + math.sin(b) * l), .060, .045))
    add(U(*f, k=.03), m); add(slab(ngon(6, .24), .10, .03, at=(0, -.12, 0), puff=.12), WHITE()); tilt(8, 16)
def yildirim():
    p = [(.10, 1.0), (-.56, -.10), (-.08, -.10), (-.26, -1.0), (.60, .22), (.10, .22), (.42, 1.0)]
    add(slab(p, .14, .06, puff=.22), mat('#FFE23A', .16, coat=1, bottom='#FF8A0A', emit=.25, emit_color='#FFB01A')); add(U(*[cap((x, .05, z), (x + l, .05, z), .05, .02) for x, z, l in ((-.98, .46, .34), (-1.05, .02, .30), (-.98, -.42, .38))]), mat('#FFF2B0', .2, emit=.8)); tilt(6, 18)
def zar(at, s, c, b, rz, yuz):
    m = mat(c, .14, coat=1, sss=.15, bottom=b); add(box((s, s, s), s * .22, at, rz=rz, rx=-18), m); k = math.radians(rz); d = []
    P3 = {1: [(0, 0)], 2: [(-.45, .45), (.45, -.45)], 3: [(-.5, .5), (0, 0), (.5, -.5)], 5: [(-.5, .5), (.5, .5), (0, 0), (-.5, -.5), (.5, -.5)], 6: [(-.45, .55), (-.45, 0), (-.45, -.55), (.45, .55), (.45, 0), (.45, -.55)]}
    rx = math.radians(-18)
    def dunya(p):                                          # box'un P dönüşünün tersi
        x, y, z = p; x, y = x * math.cos(k) - y * math.sin(k), x * math.sin(k) + y * math.cos(k); y, z = y * math.cos(rx) - z * math.sin(rx), y * math.sin(rx) + z * math.cos(rx); return (at[0] + x, at[1] + y, at[2] + z)
    for ax, n in zip(('o', 'u', 's'), yuz):
        for p, q in P3[n]: d.append(ball(s * .17, dunya({'o': (p * s, -s, q * s), 'u': (p * s, q * s, s), 's': (s if rz > 0 else -s, p * s, q * s)}[ax])))
    return U(*d)
def zarlar():
    a = zar((-.38, 0, -.30), .50, '#FF4A4A', '#A80E1E', 30, (5, 3, 1)); b = zar((.50, .30, .36), .42, '#FFFFFF', '#C8D0E0', -28, (6, 2, 3)); add(a, WHITE()); add(b, INK())
def usta():
    for i, (x, z, r, c) in enumerate(((-.50, -.10, -24, '#FFFFFF'), (0, .06, 0, '#FFFFFF'), (.50, -.10, 24, '#FFFFFF'))):
        a = math.radians(-r); y = (.14, -.16, .0)[i]; q = [(-.36, -.52), (.36, -.52), (.36, .52), (-.36, .52)]; add(slab(q, .035, .02, at=(x, y, z), ry=r), mat(c, .3, coat=.8, bottom='#DCE2EE')); s = maca(.24) if i != 1 else [(p * .24, w * .24) for p, w in heart(1, 50)]
        add(slab(s, .03, .015, at=(x, y - .05, z), ry=r, puff=.05), INK() if i != 1 else candy('#FF2A3A', '#A80A1A'))
        if i != 1: add(slab([(-.03, -.05), (.03, -.05), (.10, -.26), (-.10, -.26)], .03, .015, at=(x, y - .05, z), ry=r), INK())
    add(slab(star(5, .30, .14), .06, .02, at=(0, -.36, -.72), puff=.14), GOLD(.1)); add(U(cap((-.60, -.2, -.62), (-.26, -.3, -.76), .05), cap((.60, -.2, -.62), (.26, -.3, -.76), .05)), GOLD(.12)); tilt(4, 10)
def etiket():
    p = [(-.34, .96), (.34, .96), (.60, .62), (.60, -.94), (-.60, -.94), (-.60, .62)]; add(D(slab(p, .09, .06, ry=18), cyl(.13, 1, (.20, 0, .60), axis='y')), mat('#FFC23A', .2, coat=1, bottom='#F0780A')); add(torus(.15, .035, (.20, -.09, .60), axis='y'), SILVER(.1))
    text('%', WHITE(), 'ariblk.ttf', fit=(.76, .70), depth=.05, bevel=.02, at=(-.06, -.13, -.18), tilt=18); add(tube(curve([(.20, -.05, .62), (.46, -.12, .86), (.72, -.05, .74), (.90, 0, .98)], 18), .035), mat('#E8303A', .5)); tilt(4, 12)
def kumbara(): odunc('g56')['kumbara']()
def banka():
    w = mat('#FFF4DC', .3, coat=.7, bottom='#D8B888'); g = GOLD(.12); add(U(slab([(-.92, .28), (.92, .28), (0, .84)], .30, .05), box((.86, .30, .07), .03, (0, 0, .24)), box((.92, .36, .08), .03, (0, 0, -.68)), box((.80, .28, .06), .02, (0, 0, -.55)), box((.74, .10, .40), .02, (0, .16, -.16))), w)
    add(U(*[U(cyl(.105, .34, (x, -.18, -.16)), box((.14, .14, .04), .015, (x, -.18, .15)), box((.14, .14, .04), .015, (x, -.18, -.47))) for x in (-.60, -.20, .20, .60)]), g); add(cyl(.15, .05, (0, -.32, .47), axis='y', e=.02), g); text('$', mat('#8A4A06', .3), 'ROCKEB.TTF', fit=(.16, .20), depth=.015, bevel=.006, at=(0, -.385, .47)); tilt(6, 20)
def grafik():
    c = (('#FF6A5A', '#B81A2A'), ('#FFC23A', '#E0780A'), ('#6AD8FF', '#1A7AD8'), ('#5AE88A', '#0E8A4A'))
    for i, h in enumerate((.26, .42, .34, .62)): add(box((.17, .17, h), .05, (-.66 + i * .44, 0, -.88 + h)), mat(c[i][0], .14, coat=1, bottom=c[i][1]))
    p = [(-.86, -.22, -.10), (-.40, -.24, .30), (.02, -.24, .10), (.62, -.24, .74)]; k = mat('#2F3F78', .2, coat=1, bottom='#141C44'); add(tube(p, .062), k); add(slab([(-.20, -.12), (.20, -.12), (0, .24)], .06, .03, at=(.70, -.24, .82), ry=43), k); tilt(6, 16)
def esnaf():
    w = mat('#FFF0D8', .35, coat=.6, bottom='#E0B47A'); add(box((.78, .30, .52), .04, (0, 0, -.40)), w); add(U(box((.22, .04, .36), .02, (-.38, -.30, -.52)), ), mat('#7A4420', .4, coat=.6)); add(box((.32, .04, .24), .02, (.30, -.30, -.36)), mat('#8AD8FF', .06, coat=1, bottom='#3A9AE0', emit=.2)); add(U(torus(.02, .02, (-.24, -.36, -.52))), GOLD())
    for i in range(6):
        x = -.75 + i * .30; m = mat('#FF4A4A', .25, coat=.8, bottom='#C81A2A') if i % 2 == 0 else WHITE(); add(U(np.maximum(box((.15, .34, .19), .015, (x, -.16, .30), rx=-26), -9 + 0 * X), cyl(.15, .02, (x, -.48, .10), axis='y', e=.01)), m)
    add(box((.62, .06, .16), .05, (0, -.12, .74)), GOLD(.14)); add(slab(star(5, .13, .06), .03, .01, at=(0, -.20, .74), puff=.1), WHITE()); tilt(7, 16)
def fincan():
    w = mat('#FFFFFF', .12, coat=1, bottom='#D4DCEC'); add(D(lathe([(.22, -.62), (.40, -.56), (.58, -.10), (.62, .22), (.60, .26)]), lathe([(.30, -.40), (.50, -.06), (.55, .30)]), k=.01), w); add(cyl(.54, .03, (0, 0, .10), e=.01), mat('#5A2A10', .1, coat=1)); add(torus(.22, .062, (.70, 0, -.10), axis='y'), w); add(lathe([(.30, -.72), (.80, -.62), (.92, -.52), (.90, -.48), (.60, -.60), (.20, -.62)]), w); add(torus(.60, .02, (0, 0, .20), axis='z'), GOLD(.12))
    add(U(*[tube(curve([(x, 0, .30), (x + .12, 0, .48), (x - .10, 0, .68), (x + .06, 0, .92)], 18), .055, .02) for x in (-.24, .06, .34)]), mat('#EAF2FF', .5, emit=.5)); tilt(14, 14)
def otobus():
    m = mat('#FF5A4A', .16, coat=1, bottom='#B81A24'); add(box((.94, .34, .44), .13, (0, 0, .06)), m); add(box((.95, .35, .05), .02, (0, 0, -.12)), mat('#FFF2D8', .25, coat=.8)); g = mat('#A8E4FF', .06, coat=1, bottom='#3A90D8', emit=.2); add(U(*[box((.15, .06, .15), .04, (x, -.32, .22)) for x in (-.66, -.29, .08)], box((.13, .06, .27), .04, (.52, -.32, .10)), box((.05, .24, .16), .03, (.93, 0, .22))), g)
    add(U(*[cyl(.21, .09, (x, -.28, -.42), axis='y', e=.04) for x in (-.54, .50)]), INK()); add(U(*[cyl(.10, .04, (x, -.37, -.42), axis='y', e=.02) for x in (-.54, .50)]), SILVER(.15)); add(U(ball((.05, .07, .07), (.95, -.20, -.18)), ball((.05, .07, .07), (.95, .20, -.18))), mat('#FFF2A0', .1, emit=1.2)); add(box((.34, .05, .07), .02, (-.1, -.33, .43)), GOLD(.14)); tilt(10, 24)
def cizme():
    odunc('g52')['cizme'](); add(U(*[slab(smooth([(.10, 0), (-.18, .16), (-.62 + i * .10, .22 - i * .02), (-.30, -.04), (-.04, -.12)], 5), .04, .025, at=(.62 + i * .02, .10, .46 - i * .20), ry=180 - 14 * i, puff=.08) for i in range(3)]), WHITE())
def terazi():
    g = GOLD(.12); add(U(lathe([(.46, -.92), (.44, -.84), (.16, -.76), (.07, -.60)]), cap((0, 0, -.7), (0, 0, .70), .055), ball(.11, (0, 0, .78)), cap((-.72, 0, .50), (.72, 0, .62), .045), ball(.07, (-.72, 0, .50)), ball(.07, (.72, 0, .62))), g); add(slab(heart(.17, 40), .06, .03, at=(0, -.12, .56), puff=.12), candy('#FF3A4A', '#A80A20'))
    for x, z in ((-.72, .50), (.72, .62)):
        add(U(cap((x, 0, z), (x - .30, 0, z - .66), .014), cap((x, 0, z), (x + .30, 0, z - .66), .014), cap((x, 0, z), (x, -.28, z - .66), .014)), g); add(D(np.maximum(ball((.36, .36, .24), (x, 0, z - .66)), Z - z + .66), ball((.31, .31, .19), (x, 0, z - .65))), g); add(U(*[cyl(.13, .035, (x + q, w, z - .70 + v), e=.012) for q, w, v in ((-.10, -.08, 0), (.12, .02, 0), (0, -.04, .07))]), mat('#FFF0A0', .12, .8, coat=1, bottom='#FFB01A', emit=.15))
    tilt(6, 14)
def megafon():
    m = mat('#FF5A3A', .16, coat=1, bottom='#C01A1A'); w = WHITE(); k = dict(at=(.06, 0, .10), ry=-72); add(D(lathe([(.17, -.62), (.22, -.40), (.36, .10), (.70, .66), (.74, .70)], **k), lathe([(.02, .02), (.28, .20), (.64, .70), (.66, 1.0)], **k), k=.02), m); add(lathe([(.10, -.86), (.19, -.84), (.21, -.44), (.18, -.40)], **k), w); add(torus(.71, .045, (.06 + .68 * math.sin(math.radians(72)), 0, .10 + .68 * math.cos(math.radians(72))), axis='z', ry=-72), GOLD(.12))
    add(box((.08, .10, .30), .05, (-.20, 0, -.36), ry=-14), mat('#3A3E50', .25, coat=.8)); add(U(*[cap((.92 + .02 * i, 0, .32 + d), (1.10, 0, .32 + d * 1.6), .035, .02) for i, d in enumerate((-.34, 0, .34))]), mat('#FFE07A', .3, emit=.8)); tilt(8, 24)
MASA, CEP, YASAM = ('#3F9AE8', '#123A7A'), ('#F0B83A', '#8A4A0A'), ('#B86AE8', '#4A1470')
run({**{f'r{g}{t}': madalya(g, t) for g in range(6) for t in range(3)},
     **{f'yt{i:02d}': f for i, f in enumerate((goz, buz, yildirim, zarlar, usta, etiket, kumbara, banka, grafik, esnaf, fincan, otobus, cizme, terazi, megafon))}}, '')
