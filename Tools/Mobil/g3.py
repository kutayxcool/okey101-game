import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
setup()
BLUE = lambda: mat('#1E5BE0', .22, coat=.8, bottom='#0A2A96')
TEAL = lambda: mat('#18C8B8', .22, coat=.8, bottom='#0A7A86')
def firavun():
    x, y, z = P()
    face = U(ball((.37, .36, .50), (0, -.10, .22)), ball((.07, .10, .16), (0, -.47, .18)), k=.05); face = U(face, mirror(ball((.10, .10, .13), (.40, -.06, .24))), k=.03)
    add(face, GOLD(.18))
    hood = U(ball((.62, .42, .58), (0, .06, .38)), slab(smooth([(-.52, .5), (.52, .5), (.84, -.1), (.86, -.72), (.44, -.86), (.34, -.3), (-.34, -.3), (-.44, -.86), (-.86, -.72), (-.84, -.1)], 5), .16, .1, at=(0, -.02, 0), puff=.14), k=.06)
    hood = D(hood, ball((.40, .62, .56), (0, -.42, .16)), k=.03); s = np.sin(z * 21 + np.abs(x) * 5) * .05
    add(I(hood, s), GOLD(.2)); add(I(hood, -s), BLUE())
    add(U(cyl(.10, .30, (0, -.26, -.50), e=.05), ball(.12, (0, -.28, -.82)), k=.03), BLUE())
    add(U(mirror(ball((.10, .05, .055), (.165, -.40, .29))),), mat('#FFFFFF', .2, coat=1)); add(mirror(ball((.045, .05, .05), (.165, -.435, .29))), mat('#101018', .1, coat=1)); add(mirror(U(cap((.06, -.41, .37), (.29, -.36, .40), .03), cap((.27, -.37, .28), (.40, -.30, .26), .022))), BLUE())
    add(ball((.12, .05, .035), (0, -.43, .0)), mat('#C4662A', .3)); add(U(tube([(0, -.44, .80), (0, -.56, .95), (0, -.50, 1.10)], .06, .05), ball((.13, .06, .12), (0, -.50, 1.0))), GOLD(.14)); add(U(mirror(ball(.03, (.05, -.57, 1.03))), ball(.05, (0, -.56, .93))), gem('#FF3040', '#B00010')); tilt(4, 10)
def anubis():
    blk = mat('#2A2530', .22, coat=1, bottom='#121018')
    f = U(ball((.32, .34, .36), (.10, 0, .30)), cap((.05, 0, .20), (-.62, 0, .02), .20, .11), k=.10); f = U(f, cap((.12, .1, .5), (.22, .16, 1.12), .15, .02), cap((.20, -.12, .5), (.34, -.14, 1.12), .15, .02), k=.05); f = U(f, cap((.16, 0, .1), (.26, 0, -.6), .28, .36), k=.1)
    add(f, blk); add(U(cap((.17, -.19, .56), (.32, -.23, .96), .055, .01)), GOLD()); add(ball((.09, .05, .045), (-.10, -.30, .36), ry=12), mat('#FFFFFF', .2)); add(ball((.04, .04, .045), (-.10, -.335, .36)), GOLD()); add(ball((.07, .10, .06), (-.68, 0, .07)), mat('#0A0A10', .1, coat=1))
    c = None
    for i, z_ in enumerate((-.34, -.52, -.70)): g = lathe([(.44 + i * .09, z_ - .075), (.47 + i * .09, z_), (.42 + i * .09, z_ + .075)], at=(.24, 0, 0)); c = g if c is None else c; add(g, (GOLD(), BLUE(), GOLD())[i])
    tilt(4, 22)
def horus():
    white = mat('#F7EFE0', .35, coat=.5, bottom='#D8B98A')
    f = U(ball((.42, .40, .42), (0, 0, .42)), cap((0, 0, .2), (0, 0, -.6), .36, .5), k=.12); add(f, white)
    add(U(cap((-.28, 0, .42), (-.60, 0, .34), .14, .09), cap((-.60, 0, .34), (-.68, 0, .16), .09, .02), k=.03), GOLD(.18)); add(U(ball((.12, .06, .10), (-.10, -.38, .50))), GOLD()); add(ball((.07, .06, .07), (-.10, -.42, .50)), mat('#141018', .08, coat=1)); add(U(tube([(-.02, -.40, .42), (.06, -.42, .22), (.0, -.42, .08)], .035, .02), tube([(.0, -.40, .56), (.2, -.36, .62), (.34, -.24, .60)], .04, .03)), mat('#1B2A5A', .3))
    add(U(cyl(.26, .28, (.06, .04, .92), e=.06), cap((.2, .04, .9), (.36, .04, 1.24), .1, .06), k=.04), mat('#E0322B', .25, coat=.7, bottom='#9A0F14')); add(torus(.27, .05, (.06, .04, .66), axis='z'), GOLD())
    for i in range(3): add(lathe([(.42 + i * .08, -.42 - i * .17), (.45 + i * .08, -.34 - i * .17), (.40 + i * .08, -.27 - i * .17)]), (GOLD(), TEAL(), GOLD())[i])
    tilt(4, 18)
def skarabe():
    x, y, z = P(); body = ball((.48, .34, .62), (0, 0, -.12)); body = D(body, D(box((.018, 1, .7), .01, (0, -.3, -.3)), box((1, 1, .3), .01, (0, 0, .4)))); add(body, mat('#1FC4C9', .12, coat=1, metal=.35, bottom='#0A4FB0')); add(U(ball((.34, .28, .22), (0, -.04, .52)), ball((.24, .2, .14), (0, -.06, .74)), k=.05), mat('#2A7BF0', .15, coat=1, bottom='#0A3FB8'))
    legs = None
    for s_ in (1,):
        for a, b, c in [((.36, .22), (.72, .42), (.66, .74)), ((.44, -.12), (.84, -.04), (.92, -.34)), ((.38, -.46), (.70, -.62), (.62, -.94))]: g = tube([(a[0], 0, a[1]), (b[0], -.05, b[1]), (c[0], 0, c[1])], .07, .045); legs = g if legs is None else U(legs, g)
    add(mirror(legs), GOLD(.16)); add(U(ball(.24, (0, -.02, 1.02))), mat('#FF7A1E', .1, coat=1, emit=.5, bottom='#E02A0A')); add(torus(.27, .045, (0, 0, 1.02), axis='y'), GOLD()); add(torus(.49, .04, (0, 0, .28), axis='y', s=1), GOLD()) if False else None; tilt(10, 10)
def harf(c, a, b): 
    def f(): text(c, mat(a, .2, coat=1, bottom=b), 'ROCKB.TTF', fit=(1.62, 1.62), depth=.14, bevel=.06, rim=GOLD(.18), rim_width=.05); tilt(6, 14)
    return f
def kitap():
    add(box((.72, .22, .92), .06), mat('#8A1E1E', .35, coat=.4, noise=('#5E0F10', 9))); add(box((.68, .17, .87), .02, (.06, 0, 0)), mat('#F4E3B8', .6)); fr = D(box((.66, .245, .86), .04), box((.55, .6, .75), .03)); add(fr, GOLD(.18)); add(U(*[ball((.10, .27, .10), (sx * .60, 0, sz * .80)) for sx in (1, -1) for sz in (1, -1)]), GOLD(.18))
    add(torus(.32, .05, (0, -.23, .06), axis='y'), GOLD(.14)); add(ball((.24, .10, .24), (0, -.22, .06)), gem('#2BD8FF', '#0A5FD8')); g = None
    for i in range(12): a = i * math.pi / 6; c = cap((math.cos(a) * .37, -.22, .06 + math.sin(a) * .37), (math.cos(a) * .47, -.22, .06 + math.sin(a) * .47), .035, .015); g = c if g is None else U(g, c)
    add(g, GOLD(.14)); add(box((.14, .1, .1), .03, (.72, 0, 0)), GOLD()); tilt(8, 24, 6)
run(dict(s0=firavun, s1=anubis, s2=horus, s3=skarabe, s4=harf('A', '#FF4A3A', '#B0121A'), s5=harf('K', '#3FA2FF', '#0F4FC4'), s6=harf('Q', '#C45BFF', '#7A1CC8'), s7=harf('J', '#36D66A', '#0E8A3E'), s8=harf('10', '#FF9A2B', '#C45A0A'), s9=kitap), 'g3_')
