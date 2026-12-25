# Yapışkan İkili: sakız makinesi, kasetçalar, paten, oyun kolu, disko topu, gazoz, hamburger, patates, dondurma, yapışkan el (joker), balon sakız (saçılım).
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ortak import *
setup()
def sakizmak():
    k = mat('#FF2A5A', .12, coat=1, bottom='#A80A3A'); add(lathe([(.52, -.96), (.54, -.86), (.36, -.72), (.40, -.30), (.52, -.20)]), k); add(lathe([(.42, .56), (.40, .68), (.16, .78), (.10, .84)]), k); add(ball(.10, (0, 0, .90)), GOLD(.1))
    r = np.random.RandomState(5); c = ('#FFD62A', '#3AB0FF', '#5AE04A', '#FF7A1E', '#C86AFF', '#FF6AB0')
    for i in range(6): add(U(*[ball(.125, (math.cos(a) * q, math.sin(a) * q * .9 - .06, z)) for a, q, z in zip(r.uniform(3.3, 6.1, 5), r.uniform(.24, .44, 5), r.uniform(-.10, .42, 5))]), mat(c[i], .08, coat=1, sss=.2))
    add(ball((.40, .30, .40), (0, .10, .16)), mat('#FFE8F2', .4)); add(U(box((.17, .06, .13), .03, (0, -.36, -.50)), cyl(.09, .10, (0, -.40, -.42), axis='y')), SILVER(.1)); add(box((.10, .04, .05), .02, (0, -.42, -.58)), INK()); add(U(torus(.53, .04, (0, 0, -.18), axis='z'), torus(.41, .04, (0, 0, .56), axis='z')), GOLD(.1)); tilt(10, 10)
def kaset():
    k = mat('#F02A3A', .14, coat=1, bottom='#9A0A1A'); add(box((.96, .26, .54), .10, (0, 0, -.14)), k); add(U(tube(curve([(-.70, 0, .38), (-.64, 0, .74), (0, 0, .80), (.64, 0, .74), (.70, 0, .38)], 18), .055)), SILVER(.1))
    add(mirror(cyl(.33, .06, (.56, -.26, -.20), axis='y')), mat('#22222C', .4)); add(mirror(U(torus(.33, .035, (.56, -.32, -.20), axis='y'), torus(.13, .025, (.56, -.33, -.20), axis='y'))), SILVER(.08)); add(mirror(ball((.11, .06, .11), (.56, -.30, -.20))), mat('#FFD62A', .1, coat=1))
    add(box((.17, .05, .13), .03, (0, -.26, -.26)), mat('#1A2A48', .06, coat=1)); add(U(cyl(.05, .03, (-.07, -.32, -.26), axis='y', e=.01), cyl(.05, .03, (.07, -.32, -.26), axis='y', e=.01)), WHITE())
    for i, c in enumerate(('#FFD62A', '#3AE0C8', '#5AB4FF', '#FF7ACB', '#8AF04A')): add(box((.075, .04, .055), .02, (-.36 + i * .18, -.27, .24)), mat(c, .1, coat=1, emit=.3, emit_color=c))
    tilt(8, 16)
def paten():
    b = mat('#FFFFFF', .22, coat=.8, bottom='#D8E4FF'); add(U(box((.26, .25, .44), .12, (.30, 0, .36)), ball((.62, .27, .26), (-.10, 0, -.12)), box((.52, .24, .14), .08, (0, 0, -.20)), k=.12), b); p = mat('#FF3A9A', .15, coat=1, bottom='#C80A6A'); add(U(box((.29, .27, .06), .04, (.30, 0, .70)), box((.70, .26, .055), .04, (-.04, 0, -.38))), p)
    add(U(*[cap((x - .10, -.25, z), (x + .10, -.27, z + .05), .028) for x, z in ((.06, .06), (.08, .22), (.10, .38), (.12, .54))]), p); add(slab(star(5, .16, .075), .04, .02, at=(.36, -.27, .26), puff=.1), mat('#3AD8F0', .1, coat=1))
    for x in (-.48, .42):
        for y in (-.20, .20): add(cyl(.20, .10, (x, y, -.62), axis='y', e=.05), mat('#FFC81E', .15, coat=1, bottom='#FF8A0A')); add(cyl(.075, .13, (x, y, -.62), axis='y'), SILVER(.1))
    add(U(ball((.13, .16, .11), (-.74, 0, -.40))), mat('#3AD8F0', .2, coat=1)); tilt(8, 24)
def kol():
    k = mat('#8A4AF0', .14, coat=1, bottom='#4A12A8'); add(U(box((.62, .20, .34), .16, (0, 0, .06)), mirror(ball((.36, .24, .42), (.58, 0, -.12))), k=.14), k); g = mat('#22222C', .35, coat=.4); add(U(box((.20, .06, .065), .02, (-.52, -.24, .04)), box((.065, .06, .20), .02, (-.52, -.24, .04))), g)
    for (x, z), c in zip(((.52, .20), (.52, -.12), (.36, .04), (.68, .04)), ('#FFD62A', '#4AE05A', '#3AB0FF', '#FF3A5A')): add(ball((.085, .07, .085), (x, -.25, z)), mat(c, .08, coat=1, emit=.2, emit_color=c))
    add(mirror(U(cyl(.12, .07, (.20, -.22, -.18), axis='y'))), g); add(mirror(ball((.10, .06, .10), (.20, -.30, -.18))), mat('#4A4A5A', .3, coat=.6)); add(U(box((.08, .03, .03), .015, (-.10, -.20, .16)), box((.08, .03, .03), .015, (.10, -.20, .16))), WHITE()); tilt(14, 10)
def disko():
    f = ball(.80, (0, 0, -.10)); a = np.arctan2(Y, X) * 11; e = np.arccos(np.clip((Z + .10) / .82, -1, 1)) * 11; add(f - .020 * np.clip(np.minimum(np.abs(np.sin(a)), np.abs(np.sin(e))) * 4, 0, 1), mat('#D8E0FF', .04, 1, coat=1, bottom='#8A4AF0')); add(U(cyl(.12, .06, (0, 0, .72)), cap((0, 0, .74), (0, 0, 1.0), .025)), GOLD(.1))
    r = np.random.RandomState(6); c = ('#FF4AB0', '#3AE0FF', '#FFE04A')
    for i in range(3): add(U(*[ball(.062, (math.sin(t) * math.cos(p) * .79, -math.cos(t) * math.cos(p) * .79, math.sin(p) * .79 - .10)) for t, p in zip(r.uniform(-1.1, 1.1, 7), r.uniform(-.9, .9, 7))]), mat(c[i], .05, coat=1, emit=1.1, emit_color=c[i]))
    add(U(*[slab(star(4, q, q * .18), .02, .01, at=p) for q, p in ((.30, (-.40, -.9, .36)), (.18, (.46, -.9, -.30)))]), mat('#FFFFFF', .2, emit=2.6)); tilt(6, 8)
def gazoz():
    add(lathe([(.40, -.86), (.46, -.78), (.46, .56), (.40, .66), (.36, .68)]), mat('#1EB8F0', .1, .3, coat=1, bottom='#0A5AC8')); add(U(torus(.40, .035, (0, 0, .67), axis='z'), torus(.41, .03, (0, 0, -.84), axis='z'), cyl(.38, .02, (0, 0, .65), e=.01)), SILVER(.08)); add(U(slab(smooth([(-.47, -.34), (-.20, -.10), (.10, -.22), (.47, .06), (.47, .34), (.14, .06), (-.16, .20), (-.47, -.04)], 6), .50, .02)), WHITE()) if False else add(I(cyl(.472, .60, (0, 0, -.10)), np.abs(Z + .08 - .16 * np.sin(np.arctan2(X, -Y) * 2.6)) - .13), mat('#FFFFFF', .15, coat=1))
    add(tube(curve([(.12, -.05, .66), (.14, -.06, .96), (.40, -.10, 1.10)], 10), .05), mat('#FF3A6A', .15, coat=1)); add(U(*[ball(q, p) for q, p in ((.09, (-.22, -.40, .40)), (.06, (-.06, -.44, .50)), (.05, (.20, -.42, .36)), (.045, (-.28, -.37, -.56)), (.06, (.18, -.43, -.56)))]), mat('#E8FBFF', .04, coat=1)); tilt(12, 10)
def hamburger():
    e = mat('#F0A03A', .32, coat=.6, sss=.2, bottom='#C86A14'); add(np.maximum(ball((.86, .80, .62), (0, 0, .12)), .14 - Z), e); add(cyl(.80, .15, (0, 0, -.60), e=.10), e); a = np.arctan2(Y, X); add(cyl(.84, .05, (0, 0, .06), e=.04) + .05 * np.sin(a * 11) * np.clip(np.sqrt(X * X + Y * Y), 0, 1), mat('#5AD83A', .3, coat=.8, sss=.3, bottom='#2A9A1E'))
    add(cyl(.82, .12, (0, 0, -.32), e=.07), mat('#7A3E1A', .6, coat=.4, noise=('#4A220A', 7), bottom='#4A220A')); add(slab([(-.84, 0), (0, -.84), (.84, 0), (0, .84)], .03, .02, at=(0, 0, -.12), rx=90), mat('#FFC81E', .2, coat=1, sss=.2)); add(cyl(.82, .045, (0, 0, -.03), e=.03), mat('#F0282A', .1, coat=1))
    r = np.random.RandomState(8); add(U(*[ball((.045, .035, .03), (math.sin(t) * q * .86, -math.cos(t) * q * .80, .12 + .62 * math.sqrt(1 - q * q))) for t, q in zip(r.uniform(-2, 2, 24), r.uniform(.15, .85, 24))]), mat('#FFF2C8', .4)); tilt(12, 8)
def patates():
    r = np.random.RandomState(9); add(U(*[box((.065, .065, .52), .02, (x, y, .30 + r.uniform(-.12, .14)), ry=x * 22 + r.uniform(-4, 4), rx=r.uniform(-4, 4)) for y in (-.12, .10) for x in np.linspace(-.46, .46, 7)]), mat('#FFD04A', .35, coat=.5, sss=.25, bottom='#F0A01E'))
    p = [(-.60, .10), (-.46, -.92), (.46, -.92), (.60, .10), (.30, -.06), (0, -.12), (-.30, -.06)]; add(slab(p, .30, .05, puff=.05), mat('#F0203A', .2, coat=.9, bottom='#A80820')); add(slab(smooth(star(5, .25, .13), 4), .03, .02, at=(0, -.37, -.50), puff=.1), mat('#FFD62A', .15, coat=1)); tilt(8, 12)
def dondurma():
    f = lathe([(.02, -1.0), (.40, -.12), (.42, -.06)]); q = np.arctan2(Y, X) * 8; add(f - .012 * (np.abs(np.sin(q + Z * 14)) < .28) - .012 * (np.abs(np.sin(q - Z * 14)) < .28), mat('#F0B060', .5, coat=.3, bottom='#C87A2A'))
    for c, b, p, s in (('#FF8AC0', '#E84A90', (-.24, -.04, .16), .36), ('#7AE8C8', '#2AB890', (.25, -.02, .14), .35), ('#FFF2D8', '#E8C890', (0, 0, .50), .36)): add(U(ball((s, s, s * .94), p), *[ball(.09, (p[0] + math.cos(t) * s * .86, p[1] + math.sin(t) * s * .86, p[2] - s * .36)) for t in np.arange(9) * .698], k=.06), mat(c, .35, coat=.5, sss=.4, bottom=b))
    add(ball(.13, (0, -.04, .92)), mat('#F0142E', .05, coat=1)); add(tube(curve([(0, -.04, 1.02), (.06, -.04, 1.12), (.16, -.04, 1.16)], 8), .02), mat('#4A8A1E', .4)); r = np.random.RandomState(3); c = ('#3AB0FF', '#FFD62A', '#FF3A5A')
    for i in range(3): add(U(*[cap((x, -.35, z), (x + .05 * math.cos(t), -.36, z + .05 * math.sin(t)), .020) for x, z, t in zip(r.uniform(-.20, .20, 5), r.uniform(.40, .66, 5), r.uniform(0, 3, 5))]), mat(c[i], .2, coat=1))
    tilt(6, 10)
def yapis():
    m = mat('#4AF07A', .05, coat=1, sss=.35, trans=.2, bottom='#0EB84A'); add(U(ball((.42, .20, .36), (0, 0, .12)), *[U(cap((x * .6, 0, .24), (x * 1.15, -.04, z), .10, .085), ball((.135, .11, .135), (x * 1.18, -.05, z + .03)), k=.05) for x, z in ((-.52, .62), (-.20, .88), (.16, .90), (.48, .70))], cap((.26, 0, .0), (.72, -.06, .24), .11, .10), ball((.135, .11, .135), (.75, -.07, .26)), tube(curve([(0, 0, -.14), (-.10, .02, -.42), (.12, .02, -.66), (-.04, .02, -.96)], 18), .13, .09), k=.07), m)
    add(U(*[ball((.07, .03, .045), p) for p in ((-.16, -.19, .24), (-.62, -.15, .70), (-.25, -.15, .97), (.17, -.15, 1.0), (.55, -.15, .80))]), mat('#E8FFF0', .04, coat=1, emit=.5)); yazi('WILD', (0, -.46, -.52), (1.62, .46), a='#FFFFFF', b='#FFE04A', rim='#C8146A', font='SHOWG.TTF'); tilt(3, 8)
def balon():
    kadin('#F2BC94', '#3A8AE8', '#FF4A8A', '#C83A1E'); s = mat('#FF7A2A', .4, coat=.5, bottom='#C83A0A'); add(U(ball((.56, .44, .50), (0, .12, .20)), mirror(ball((.22, .22, .24), (.62, .04, .40))), mirror(ball((.17, .17, .22), (.70, .06, .10))), mirror(tube(curve([(.02, -.34, .56), (.26, -.40, .50), (.44, -.24, .24)], 10), .10, .07)), k=.07), s); add(mirror(torus(.12, .05, (.52, .02, .42), axis='x')), mat('#3AD8F0', .15, coat=1))
    add(ball(.29, (0, -.66, -.20)), mat('#FF6AB8', .04, coat=1, sss=.3, trans=.2, bottom='#F02A90')); add(ball((.06, .03, .08), (-.10, -.92, -.08), ry=30), mat('#FFFFFF', .1, emit=1)); yazi('BONUS', (0, -.80, -.74), (1.76, .46), a='#FFFFFF', b='#FFE04A', rim='#C8146A', font='SHOWG.TTF'); tilt(3, 8)
run(dict(s0=sakizmak, s1=kaset, s2=paten, s3=kol, s4=disko, s5=gazoz, s6=hamburger, s7=patates, s8=dondurma, s9=yapis, s10=balon), 'g63_')
