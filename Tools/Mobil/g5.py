import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
setup()
EYE = lambda: mat('#1A1012', .06, coat=1)
def kopek(main, light, ear, dark=None, floppy=True, mask=False, fluffy=False, collar='#E23A3F', tongue=True, patch=False):
    m = mat(main, .55, coat=.15, sss=.1); l = mat(light, .55, coat=.15, sss=.1); e = mat(ear, .55, coat=.15)
    head = U(ball((.56, .50, .52), (0, 0, .20)), mirror(ball((.24, .22, .22), (.26, -.18, -.02))), k=.12)
    if fluffy:
        for i in range(13): a = math.pi * 2 * i / 13; head = U(head, ball(.16, (math.cos(a) * .52, .02, .18 + math.sin(a) * .50)), k=.05)
        for x_ in (-.18, 0, .18): head = U(head, ball(.17, (x_, -.12, .70)), k=.05)
    add(head, m)
    muz = U(ball((.30, .30, .22), (0, -.42, -.06)), mirror(ball((.18, .18, .15), (.12, -.56, -.10))), k=.06); add(muz, mat('#3A2620', .5) if mask else l); add(U(ball((.13, .10, .09), (0, -.72, .06))), mat('#1A1012', .1, coat=1))
    if not fluffy and not mask: add(ball((.12, .10, .34), (0, -.42, .38)), l)
    add(U(tube([(0, -.72, -.02), (0, -.70, -.14)], .014), mirror(tube([(0, -.70, -.14), (.08, -.68, -.20), (.17, -.62, -.17)], .016))), mat('#2A1512', .4))
    if tongue: add(ball((.09, .06, .15), (0, -.60, -.30)), candy('#FF6F8A'))
    if floppy: add(mirror(U(ball((.17, .12, .42), (.56, 0, .02), ry=-14), ball((.16, .12, .16), (.46, 0, .46)), k=.12)), e)
    else: add(mirror(D(slab(smooth([(-.17, -.1), (.17, -.1), (.13, .2), (.05, .42), (-.05, .36), (-.14, .14)], 4), .09, .07, at=(.38, 0, .62), ry=16, puff=.1), ball((.08, .1, .15), (.40, -.18, .74)))), e)
    if patch: add(ball((.20, .16, .20), (.22, -.36, .34)), e)
    add(mirror(ball((.105, .08, .125), (.21, -.44, .30))), mat('#FFFFFF', .1, coat=1)) if not mask else None
    add(mirror(ball((.075, .07, .09), (.205, -.49 if not mask else -.45, .295))), EYE()); add(mirror(ball(.024, (.18, -.565 if not mask else -.52, .335))), mat('#FFFFFF', .1, emit=2))
    add(mirror(cap((.12, -.44, .49), (.30, -.38, .50), .032, .022)), mat(dark or ear, .5))
    add(U(ball((.44, .36, .34), (0, .06, -.62)), cap((0, .06, -.6), (0, .04, 0), .35), k=.08), m); add(torus(.40, .075, (0, .04, -.42), axis='z', rx=8), mat(collar, .25, coat=.8)); add(cyl(.12, .04, (0, -.40, -.60), axis='y', e=.02), GOLD()); tilt(2, 14)
def tasma():
    add(U(torus(.76, .11, (0, 0, .08), axis='z')), mat('#E23A3F', .3, coat=.7, bottom='#A8121C')); g = None
    for i in range(14):
        a = 2 * math.pi * i / 14
        if abs(a - 1.5 * math.pi) < .3: continue
        c = cap((math.cos(a) * .84, math.sin(a) * .84, .08), (math.cos(a) * 1.0, math.sin(a) * 1.0, .08), .07, .01); g = c if g is None else U(g, c)
    add(g, SILVER(.15)); add(torus(.09, .025, (0, -.88, -.06), axis='y'), SILVER()); b = slab(smooth([(-.30, .10), (-.36, .22), (-.22, .24), (-.16, .10), (.16, .10), (.22, .24), (.36, .22), (.30, .10), (.30, -.10), (.36, -.22), (.22, -.24), (.16, -.10), (-.16, -.10), (-.22, -.24), (-.36, -.22), (-.30, -.10)], 3), .05, .04, at=(0, -.90, -.38), puff=.06); add(b, GOLD(.14)); tilt(24, 16)
def kemik():
    f = cap((-.62, 0, -.0), (.62, 0, .0), .19)
    for s_ in (1, -1): f = U(f, ball(.27, (s_ * .72, 0, .19)), ball(.27, (s_ * .72, 0, -.19)), k=.08)
    add(f, mat('#FFF6E0', .25, coat=.8, sss=.2, bottom='#E8CF9A')); tilt(6, 14, -32)
def harf(c, a, b):
    def f(): text(c, mat(a, .2, coat=1, bottom=b), 'ariblk.ttf', fit=(1.6, 1.55), depth=.15, bevel=.07, rim=mat('#FFF3D8', .3, coat=.6), rim_width=.05); tilt(6, 14)
    return f
def kulube():
    wall = box((.68, .56, .50), .05, (0, 0, -.42)); add(D(wall, U(cyl(.30, 1, (0, -.6, -.36), axis='y'), box((.30, 1, .32), .02, (0, -.6, -.66)))), mat('#F2A23B', .45, coat=.4, noise=('#C8701A', 7))); add(box((.62, .50, .46), .03, (0, .06, -.42)), mat('#2A1410', .7)); x, y, z = P()
    for s_ in (1, -1): add(box((.58, .72, .07), .05, (s_ * .40, -.02, .40), ry=-s_ * 38), mat('#E23A3F', .3, coat=.8, bottom='#B0141E'))
    add(slab([(-.66, .02), (.66, .02), (0, .58)], .50, .03, at=(0, .02, 0)), mat('#F2A23B', .45, coat=.4)); add(torus(.31, .045, (0, -.56, -.36), axis='y'), mat('#FFF3D8', .4)); text('WILD', mat('#FFFFFF', .2, coat=1), 'ariblk.ttf', fit=(.86, .26), depth=.05, bevel=.02, at=(0, -.62, .17), rim=mat('#7A2AC8', .2, coat=1), rim_width=.06); tilt(8, 20)
def pati():
    add(U(slab(smooth([(0, .12), (.34, -.08), (.50, -.44), (.28, -.66), (0, -.56), (-.28, -.66), (-.50, -.44), (-.34, -.08)], 6), .2, .18, puff=.26), *[ball((.17, .20, .25), (x_, 0, z_), ry=r_) for x_, z_, r_ in ((-.60, .10, -24), (-.24, .46, -8), (.24, .46, 8), (.60, .10, 24))]), candy('#FF8AB8', '#E0407F')); 
    r = np.sqrt(X ** 2 + (Z + .06) ** 2); d = np.maximum(np.abs(Y - .28) - .06, r - 1.0); add(d - .02, candy('#6A2BD8', '#3A0FA0')); add(torus(1.0, .075, (0, .26, -.06), axis='y'), GOLD()); tilt(6, 12)
run(dict(s0=lambda: kopek('#E8C48A', '#FFF0D2', '#5A3A24', mask=True, floppy=True, collar='#3A2A24', tongue=False), s1=lambda: kopek('#F5B04A', '#FFE3AE', '#D98A24', collar='#2B7BFF'), s2=lambda: kopek('#4A4650', '#F2F0EE', '#2A2830', floppy=False, dark='#F2C46A', collar='#E23A3F', patch=False), s3=lambda: kopek('#FFFFFF', '#FFFFFF', '#F2E9E2', fluffy=True, dark='#C8B8B0', collar='#FF5FA8'),
    s4=tasma, s5=kemik, s6=harf('A', '#FF4A3A', '#C4121A'), s7=harf('K', '#3FA2FF', '#0F4FC4'), s8=harf('Q', '#C45BFF', '#7A1CC8'), s9=harf('J', '#36D66A', '#0E8A3E'), s10=harf('10', '#FF9A2B', '#D45A0A'), s11=kulube, s12=pati), 'g5_')
