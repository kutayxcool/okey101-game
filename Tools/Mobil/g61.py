# Altın Dokunuş: kral, taç, kadeh, lir, yüzük, harfler, altın el (joker), hazine kapısı (saçılım).
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ortak import *
setup()
def tac(at=(0, 0, 0), s=1):
    a, b, c = at; g = GOLD(.1); R = .62 * s; add(D(cyl(R, .15 * s, at, e=.04), cyl(R - .07 * s, .3 * s, at)), g)
    for i in range(8):
        t = i * math.pi / 4 - math.pi / 2; h = (.62 if i % 2 == 0 else .42) * s; x, y = a + math.cos(t) * R * .95, b + math.sin(t) * R * .95
        add(U(cap((x, y, c + .08 * s), (a + math.cos(t) * R * 1.08, b + math.sin(t) * R * 1.08, c + h), .15 * s, .045 * s), ball(.085 * s, (a + math.cos(t) * R * 1.10, b + math.sin(t) * R * 1.10, c + h + .07 * s)), k=.03), g)
        if math.sin(t) < .3: add(ball((.075 * s, .075 * s, .085 * s), (a + math.cos(t) * R * 1.03, b + math.sin(t) * R * 1.03, c)), gem(('#FF2A4A', '#2A8AFF')[i % 2]))
def kral():
    erkek('#F0C08A', '#B8780A', '#D8D8E0'); s = mat('#F4F0E8', .6, sss=.2, noise=('#C8C2B8', 6), bottom='#C8C4C0'); add(U(ball((.36, .22, .34), (0, -.20, -.50)), mirror(ball((.17, .22, .34), (.34, -.08, -.26))), mirror(ball((.17, .08, .07), (.11, -.42, -.115), ry=18)), mirror(ball((.13, .30, .36), (.44, .10, -.04))), k=.06), s)
    add(tube(curve([(-.12, -.435, -.225), (0, -.455, -.245), (.12, -.435, -.225)], 8), .022), mat('#A8503E', .4)); tac((0, .04, .52), .72); add(ball((.70, .40, .28), (0, .10, -.94)), mat('#8A1EC8', .4, coat=.6, bottom='#4A0A78')); add(U(*[ball(.05, (math.sin(a) * .50, .02 - .40 * math.cos(a), -.76)) for a in np.linspace(-1.2, 1.2, 9)]), GOLD(.12)); tilt(3, 10)
def tacs(): tac((0, 0, -.22), 1.25); add(ball((.66, .66, .42), (0, 0, -.14)), mat('#C81E3A', .6, sss=.2, bottom='#7A0A1E')); tilt(16, 12)
def kadeh():
    g = GOLD(.08); add(D(lathe([(.50, -.90), (.46, -.82), (.14, -.70), (.09, -.50), (.13, -.40), (.08, -.30), (.20, -.18), (.48, .08), (.56, .46), (.60, .66)]), lathe([(.02, -.10), (.40, .10), (.50, .46), (.55, .8)]), k=.02), g); add(cyl(.51, .03, (0, 0, .50), e=.02), mat('#A8102E', .03, coat=1, bottom='#5A0416'))
    add(U(*[ball((.085, .085, .11), (math.sin(a) * .545, -.545 * math.cos(a), .26)) for a in (-1.1, -.37, .37, 1.1)]), gem('#2AD86A', '#0A7A34')); add(U(torus(.565, .03, (0, 0, .44), axis='z'), torus(.50, .028, (0, 0, .10), axis='z')), g); tilt(16, 10)
def lir():
    g = GOLD(.1); add(U(mirror(tube(curve([(.14, 0, -.60), (.50, 0, -.42), (.58, 0, .06), (.38, 0, .44), (.52, 0, .84), (.74, 0, .80)], 26), .12, .06)), box((.30, .13, .16), .07, (0, 0, -.66)), cap((-.52, 0, .52), (.52, 0, .52), .065), k=.05), g); add(U(*[cap((x, -.03, -.56), (x, -.03, .52), .014) for x in (-.21, -.105, 0, .105, .21)]), mat('#FFF8E0', .2, .3, emit=.3)); add(slab(star(5, .15, .07), .05, .03, at=(0, -.16, -.66), puff=.2), gem('#FF2A4A', '#A80A20')); tilt(4, 18)
def yuzuk():
    add(torus(.60, .105, (0, 0, -.34), axis='y'), GOLD(.08)); add(U(cyl(.36, .10, (0, 0, .30), e=.04), *[cap((math.cos(t) * .30, math.sin(t) * .30, .34), (math.cos(t) * .30, math.sin(t) * .30, .54), .05, .035) for t in np.arange(6) * math.pi / 3]), GOLD(.08)); stone(ngon(8, .42, 112.5), [(.6, -.34), (.86, -.28), (1, -.06), (.8, .24), (.2, .36)], '#046A34', '#1EE07A', '#B8FFD8', at=(0, -.08, .56), s=.95); tilt(12, 18)
def el():
    g = mat('#FFC72E', .10, .72, coat=1, bottom='#D07A06'); avuc = ball((.40, .19, .44), (0, 0, -.16)); par = [cap((x, -.02, .10), (x * 1.42, -.05, z), .115, .088) for x, z in ((-.29, .62), (-.10, .82), (.10, .80), (.28, .60))]
    add(U(avuc, *par, tube(curve([(.28, -.02, -.32), (.56, -.10, -.10), (.66, -.14, .16)], 10), .135, .10), cap((0, .02, -.44), (0, .04, -.86), .27, .30), k=.05), g); add(U(torus(.31, .07, (0, .03, -.66), axis='z'), *[ball(.06, (math.sin(a) * .34, .03 - math.cos(a) * .34, -.66)) for a in np.linspace(-1.4, 1.4, 6)]), mat('#C81E3A', .15, coat=1, emit=.2))
    add(U(*[slab(star(4, r, r * .2), .02, .01, at=p) for r, p in ((.30, (-.50, -.4, .80)), (.20, (.58, -.4, .62)), (.14, (-.62, -.4, .30)), (.16, (.14, -.4, 1.02)))]), mat('#FFFBE0', .2, emit=2.6, emit_color='#FFE88A')); yazi('WILD', (0, -.46, -.62), (1.62, .46), a='#FFFBE0', b='#FFC02A', rim='#7A1030', font='ALGER.TTF'); tilt(2, 6)
def kapi():
    t = STONE('#D8C8A0', '#A08A5A'); f = U(box((.80, .20, .80), .05, (0, .06, -.06)), slab([(-.94, .66), (.94, .66), (0, 1.08)], .28, .04)); add(D(f, U(box((.46, .5, .56), .02, (0, 0, -.32)), cyl(.46, .5, (0, 0, .22), axis='y'))), t); add(U(*[cyl(.10, .66, (x, -.18, -.10), e=.02) for x in (-.66, .66)], *[box((.15, .15, .06), .03, (x, -.18, z)) for x in (-.66, .66) for z in (.58, -.78)]), GOLD(.14))
    add(box((.46, .02, .72), .01, (0, .20, -.14)), mat('#FFE88A', .4, emit=2.2, emit_color='#FFC83A')); r = np.random.RandomState(3); add(U(ball((.44, .24, .34), (0, -.04, -.76)), *[cyl(.095, .02, (r.uniform(-.40, .40), r.uniform(-.34, -.10), -.60 + r.uniform(-.10, .16)), rx=r.uniform(-60, 60), ry=r.uniform(-60, 60), e=.01) for _ in range(26)]), GOLD(.1))
    yazi('BONUS', (0, -.56, -.74), (1.76, .46), a='#FFFBE0', b='#FFC02A', rim='#7A1030', font='ALGER.TTF'); tilt(5, 12)
T = (('#FF5A5A', '#A80E22'), ('#5AB4FF', '#1448B8'), ('#D07AFF', '#6A18B0'), ('#5AE09A', '#0E8A4A'), ('#FFB84A', '#D06A0A'))
run(dict(s0=kral, s1=tacs, s2=kadeh, s3=lir, s4=yuzuk, **harfler(5, font='ALGER.TTF', rim='#FFD86A', rim2='#B8741A', metal=.7, tones=T), s10=el, s11=kapi), 'g61_')
