import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ortak import *
setup()
BRZ = lambda: mat('#E8A848', .24, .9, bottom='#8A4A12')
def migfer():
    g = GOLD(); f = D(ball((.56, .60, .66), (0, 0, .10)), ball((.48, .52, .58), (0, 0, .06)), k=.02); f = np.maximum(f, -.62 - Z); vis = U(box((.40, .5, .085), .04, (0, -.5, .06)), box((.10, .5, .5), .04, (0, -.5, -.30)), k=.05); add(U(D(f, vis, k=.02), mirror(slab(smooth([(.12, -.02), (.50, .02), (.54, -.60), (.30, -.86), (.14, -.60)], 4), .06, .05, at=(0, -.46, 0), puff=.1)), k=.02), g); add(np.maximum(ball((.44, .48, .54), (0, .02, .06)), -.6 - Z), INK())
    add(U(torus(.565, .05, (0, 0, .24), axis='z'), slab([(-.07, .24), (.07, .24), (.04, -.24), (-.04, -.24)], .06, .04, at=(0, -.60, 0))), g); r = mat('#F02A34', .5, bottom='#9A0A18'); x, y, z = P(); u = np.sqrt(y * y + (z - .16) ** 2); add(np.maximum(np.maximum(np.abs(x) - .10 - .02 * np.sin(np.arctan2(z - .16, y) * 40), np.abs(u - .82) - .20), -.05 - z) * .8, r); add(np.maximum(np.maximum(np.abs(x) - .13, np.abs(u - .62) - .06), -.0 - z), g); tilt(6, 30)
def goril():
    f = mat('#3A3440', .6, coat=.2, noise=('#1E1A24', 10)); s = mat('#7A6A70', .5, coat=.3, bottom='#4A3C44'); add(U(ball((.62, .50, .60), (0, .06, .14)), ball((.40, .36, .34), (0, 0, .62)), ball((.72, .44, .40), (0, .12, -.42)), k=.12), f); add(U(ball((.46, .24, .22), (0, -.36, .16)), ball((.44, .34, .34), (0, -.34, -.32)), k=.08), s); add(U(cap((-.36, -.52, .32), (.36, -.52, .32), .12), k=.02), s)
    add(U(mirror(torus(.075, .04, (.115, -.66, -.14), axis='y'))), s); add(mirror(ball((.07, .05, .055), (.115, -.655, -.15))), INK()); gozler(.20, -.50, .14, .085, '#E0501A'); x, y, z = P(); m = ball((.32, .16, .17), (0, -.60, -.44)); add(m, mat('#5A0E16', .4)); add(U(*[box((.045, .05, .05), .02, (q, -.70, -.35)) for q in np.linspace(-.20, .20, 5)], *[box((.042, .05, .045), .02, (q, -.70, -.53)) for q in np.linspace(-.16, .16, 4)], mirror(cap((.25, -.69, -.31), (.24, -.72, -.46), .045, .015))), WHITE()); add(mirror(ball((.13, .08, .18), (.62, .06, .10))), s); tilt(4, 12)
def kilic():
    st = mat('#E8F0FA', .12, 1, bottom='#8A98B0'); x, y, z = P(); w = .17 + .035 * np.cos((z - .3) * 4.2); w = np.where(z > .62, np.minimum(w, (1.12 - z) * .42), w); b = np.maximum(np.maximum(np.abs(x) + np.abs(y) * 2.2 - w, np.abs(z - .36) - .78), -.30 - z) * .6; add(b, st); add(np.maximum(b - .008, np.abs(x) - .025), mat('#9AA8C0', .2, 1)); g = GOLD(); add(U(box((.36, .11, .075), .05, (0, 0, -.36)), ball(.10, (-.36, 0, -.36)), ball(.10, (.36, 0, -.36)), ball(.16, (0, 0, -1.02))), g); add(U(cap((0, 0, -.42), (0, 0, -.90), .085), *[torus(.085, .026, (0, 0, q), axis='z') for q in np.linspace(-.50, -.86, 6)]), mat('#8A1E1E', .5, coat=.4)); add(ball(.07, (0, -.13, -.36)), gem('#FF2A3A')); e = tilt(4, 0, 38)
def kalkan():
    r = mat('#D8283A', .3, coat=.8, bottom='#7A0A1A'); add(D(ball((.92, .34, .92), (0, .08, 0)), box((2, .3, 2), .01, (0, .36, 0))), r); g = GOLD(); add(U(torus(.88, .085, (0, .04, 0), axis='y'), ball((.24, .22, .24), (0, -.22, 0)), torus(.32, .03, (0, -.22, 0), axis='y')), g); add(U(*[slab([(-.045, .34), (0, .80), (.045, .34)], .05, .02, at=(0, -.16, 0), ry=a) for a in np.arange(8) * 45]), g); add(U(*[ball(.045, (math.cos(a) * .88, -.05, math.sin(a) * .88)) for a in np.arange(16) * math.pi / 8]), BRZ()); tilt(8, 24)
def muz():
    y = mat('#FFDE2A', .32, coat=.6, bottom='#F0A00A'); t = mat('#6A4A1A', .6)
    for i, a in enumerate((-34, -8, 18)):
        c = np.array([.0, -.10 + .10 * i, .72]); pts = []
        for q in np.linspace(0, 1, 14): th = math.radians(a) + q * 1.25 - .55; pts.append((c[0] + math.sin(th) * 1.36 * q * .95, c[1] - .18 * q * (1 - i * .4), c[2] - math.cos(th) * 1.5 * q))
        f = None
        for k in range(13):
            r0, r1 = [.075 + .13 * math.sin(math.pi * min(1, (j / 13) * 1.02)) ** .7 for j in (k, k + 1)]; d = cap(pts[k], pts[k + 1], r0, r1); f = d if f is None else np.minimum(f, d)
        add(soften(f, 1), y); add(ball(.055, pts[-1]), t)
    add(U(cap((0, 0, .66), (.04, 0, .98), .12, .09)), t); tilt(6, 8, 6)
def wild():
    g = GOLD()
    for s in (-1, 1):
        for i in range(8):
            a = math.radians(-68 + i * 21); q = (s * math.cos(a) * .74, 0, .18 + math.sin(a) * .74); add(slab(smooth([(0, -.20), (.10, 0), (0, .24), (-.10, 0)], 5), .035, .03, at=q, ry=s * (math.degrees(a) - 100) * 1.0, puff=.12), g)
        add(tube([(s * math.cos(a) * .66, .03, .18 + math.sin(a) * .66) for a in np.linspace(-1.3, 1.4, 14)], .03), g)
    add(slab(star(5, .40, .18), .07, .05, at=(0, -.04, .26), puff=.22), mat('#FF3A3A', .2, coat=1, bottom='#B00A1E')); yazi('WILD', (0, -.24, -.46), (1.7, .56), rim='#6A0A14'); tilt(4, 8)
def kolezyum():
    st = mat('#F0D8A8', .7, noise=('#C09A60', 4)); d = mat('#5A3A20', .8); x, y, z = P(); f = None
    for i, (r, lo, hi) in enumerate(((1.0, -.62, -.16), (.95, -.14, .28), (.90, .30, .62))):
        u = np.sqrt(x * x + (y / .62) ** 2) * .8; q = np.maximum(np.maximum(u - r * .8, r * .8 - .15 - u), np.abs(z - (lo + hi) / 2) - (hi - lo) / 2)
        if i == 2: q = np.maximum(q, z - .30 - .36 * np.clip(.5 + x * .9 + .3 * np.sin(x * 9), .0, 1))
        an = np.arctan2(y / .62, x); k = np.abs(((an / (2 * math.pi) * 22) % 1) - .5) * .28 * r; arch = np.maximum(k - .075, np.maximum(z - hi + .13, lo + .03 - z)); arch = np.minimum(arch, np.sqrt(k ** 2 + np.maximum(z - hi + .16, 0) ** 2 + np.where(z < lo + .03, 1, 0)) - .075); q = np.maximum(q, -arch); f = q if f is None else np.minimum(f, q)
        f = np.minimum(f, np.maximum(np.maximum(u - r * .8 - .03, r * .8 - .14 - u), np.maximum(np.abs(z - hi - .0) - .03, z - .30 - .36 * np.clip(.5 + x * .9 + .3 * np.sin(x * 9), 0, 1) if i == 2 else -1)))
    add(f, st); add(np.maximum(np.sqrt(x * x + (y / .62) ** 2) * .8 - .69, np.abs(z + .30) - .30), d); add(np.maximum((np.sqrt(x * x + (y / .7) ** 2) - 1.12) * .7, np.abs(z + .68) - .07), mat('#D8B070', .8)); fl = GOLD(); add(cap((.52, .3, .5), (.52, .3, 1.08), .028), fl); add(slab([(0, .14), (.36, .02), (0, -.12)], .03, .02, at=(.54, .3, .94)), candy('#FF2A3A')); tilt(24, 16)
def vs():
    f = mat('#FF7A1E', .3, emit=.8, emit_color='#FF4A0A', bottom='#FFD23B'); add(slab(star(12, 1.06, .74, 97), .06, .05, puff=.12), f); add(slab(star(12, .88, .62, 82), .06, .05, at=(0, -.10, 0), puff=.08), mat('#8A0A14', .3, coat=.8)); text('VS', mat('#FFFFFF', .18, coat=1, bottom='#FFD84A'), 'ariblk.ttf', fit=(1.36, .94), depth=.13, bevel=.045, at=(0, -.34, 0), rim=mat('#1A0A10', .3, coat=.8), rim_width=.08, shear=.12, soft=True); tilt(4, 10)
run(dict(s0=migfer, s1=goril, s2=kilic, s3=kalkan, s4=muz, **harfler(5, font='ALGER.TTF', rim='#E8B85A', rim2='#7A4A12', metal=.0), s10=wild, s11=kolezyum, s12=vs), 'g36_')
