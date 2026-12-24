# Aztek Merdiveni: yedi oymalı taş maske, soru taşı (joker), altın mühür (saçılım).
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ortak import *
setup()
def tas(a, b, ic=None):
    """Kenarı oyuk çerçeveli kare taş blok; yüzü bakana dönük, öndeki düzlem y = -.30."""
    m = mat(a, .42, coat=.6, bottom=b); f = box((.92, .30, .92), .15)
    f = D(f, D(box((.80, .10, .80), .11, (0, -.34, 0)), box((.70, .30, .70), .09, (0, -.34, 0))), k=.02); add(f, m)
    add(box((.69, .03, .69), .03, (0, -.29, 0)) + .010 * np.sin(X * 9 + np.sin(Z * 11)) * np.sin(Z * 10 + np.sin(X * 8)), mat(ic or b, .5, coat=.3, bottom=b))
def oyma(f, a='#F6C14A', b='#A86A10', **k): add(f, mat(a, .22, .55, coat=.7, bottom=b, **k))
def goz(x, z, r=.11, iris='#2AD8C8', y=-.44):
    add(mirror(ball((r * 1.25, r * .7, r), (x, y, z))), WHITE()); add(mirror(ball((r * .62, r * .5, r * .66), (x, y - r * .5, z))), mat(iris, .08, coat=1, emit=.5, emit_color=iris)); add(mirror(ball((r * .26, r * .3, r * .4), (x, y - r * .85, z))), INK())
def dis(xs, z, h=.10, w=.055, y=-.44): add(U(*[slab([(-w, 0), (w, 0), (w * .5, -h), (-w * .5, -h)], .04, .015, at=(x, y, z), puff=.03) for x in xs]), WHITE())
def gunes():
    tas('#3A7AE0', '#143A94', '#0E2E78'); oyma(U(*[slab([(-.085, .44), (.085, .44), (0, .70)], .05, .02, at=(0, -.36, 0), ry=v, puff=.08) for v in range(0, 360, 30)]))
    oyma(ball((.47, .20, .47), (0, -.36, 0)), '#FFD65A', '#D8860E'); oyma(D(cyl(.50, .06, (0, -.34, 0), axis='y', e=.03), cyl(.42, .2, (0, -.34, 0), axis='y')), '#FF7A2A', '#B8340A'); goz(.18, .10, .11, '#2A8AF0', -.52)
    oyma(U(cap((0, -.56, .10), (0, -.60, -.06), .045, .075), mirror(tube(curve([(.05, -.55, .26), (.20, -.55, .31), (.34, -.48, .22)], 8), .035))), '#E88A1A', '#A84A08'); add(tube(curve([(-.20, -.52, -.18), (0, -.56, -.27), (.20, -.52, -.18)], 10), .045), mat('#C8281E', .25, coat=.8)); tilt(4, 10)
def jaguar():
    tas('#F09A2A', '#A04A0A', '#7A2E08'); m = mat('#FFB83E', .35, coat=.6, bottom='#D86A10'); add(U(ball((.46, .24, .42), (0, -.34, .02)), mirror(ball((.15, .12, .17), (.38, -.32, .42))), mirror(ball((.20, .14, .15), (.14, -.50, -.20))), k=.06), m)
    add(mirror(ball((.08, .07, .09), (.38, -.42, .42))), mat('#7A2E14', .5)); add(U(*[ball((.06, .04, .045), (x, y, z)) for x, y, z in ((-.30, -.50, .26), (.30, -.50, .26), (-.12, -.555, .30), (.12, -.555, .30), (0, -.565, .20), (-.40, -.42, .04), (.40, -.42, .04))]), mat('#5A2008', .5)); goz(.19, .10, .105, '#3AE05A', -.53)
    add(slab(smooth([(-.10, .06), (.10, .06), (.05, -.05), (0, -.08), (-.05, -.05)], 5), .05, .03, at=(0, -.64, -.10), puff=.1), INK()); add(ball((.17, .06, .07), (0, -.56, -.36)), mat('#A81E1E', .3)); dis((-.10, .10), -.30, .13, .04, -.62); tilt(4, 10)
def kartal():
    tas('#D83A3A', '#7A0E16', '#5A0810'); w = mat('#FFF2DC', .4, coat=.5, bottom='#D8B48A'); add(U(ball((.40, .24, .42), (0, -.34, .06)), *[slab(smooth([(0, .30), (.09, .05), (0, -.12), (-.09, .05)], 5), .05, .03, at=(math.sin(a) * .42, -.32, .06 + math.cos(a) * .40), ry=math.degrees(a), puff=.1) for a in np.linspace(-2.1, 2.1, 11)], k=.02), w)
    goz(.19, .14, .10, '#FFB81E', -.53); add(mirror(cap((.06, -.56, .20), (.34, -.50, .33), .045, .03)), mat('#8A1A14', .5)); oyma(U(slab(smooth([(-.16, .10), (.16, .10), (.12, -.10), (.02, -.40), (-.06, -.34), (-.13, -.10)], 6), .10, .06, at=(0, -.56, -.02), puff=.3)), '#FFB01E', '#C85A08'); tilt(4, 10)
def yilan():
    tas('#2FB86A', '#0C5A34', '#084024'); m = mat('#5AE88A', .22, coat=.9, bottom='#148A48'); p = curve([(.44, -.36, -.42), (.10, -.38, -.52), (-.36, -.38, -.40), (-.42, -.38, -.05), (-.05, -.40, .06), (.34, -.40, .18), (.30, -.42, .46), (0, -.46, .46)], 34); add(tube(p, .09, .135), m)
    add(ball((.25, .17, .17), (-.14, -.54, .42)), m); add(U(*[ball((.045, .035, .045), (q[0], q[1] - .115, q[2])) for q in p[3:-4:3]]), mat('#F6D24A', .25, .4)); add(U(ball(.055, (-.20, -.68, .49)), ball(.055, (-.02, -.69, .50))), mat('#FFE05A', .08, coat=1, emit=.5)); add(U(ball(.026, (-.215, -.725, .49)), ball(.026, (-.02, -.735, .50))), INK())
    add(U(tube([(-.36, -.58, .36), (-.50, -.60, .34)], .018), tube([(-.50, -.60, .34), (-.60, -.60, .40)], .015), tube([(-.50, -.60, .34), (-.60, -.60, .28)], .015)), mat('#FF2A3A', .3)); tilt(4, 10)
def kurbaga():
    tas('#8A5AE0', '#40208A', '#2E1468'); m = mat('#7AE04A', .18, coat=1, bottom='#2A9A1E'); add(U(ball((.46, .24, .33), (0, -.36, -.06)), mirror(ball((.17, .16, .17), (.25, -.42, .27))), k=.05), m); goz(.25, .29, .115, '#FFB81E', -.56)
    add(tube(curve([(-.34, -.52, -.08), (0, -.60, -.20), (.34, -.52, -.08)], 14), .03), mat('#1E5A12', .4)); add(mirror(ball((.10, .05, .06), (.32, -.53, -.20))), mat('#FF7A8A', .4)); add(U(*[ball((.045, .03, .045), q) for q in ((-.10, -.585, .10), (.10, -.585, .10), (0, -.58, .20))]), mat('#C8FF7A', .3)); tilt(4, 10)
def balik():
    tas('#2AB4C8', '#0A5468', '#083C4C'); m = mat('#FFA03A', .22, coat=.9, bottom='#E0501A'); add(U(slab(smooth([(-.44, 0), (-.20, .25), (.14, .20), (.32, 0), (.14, -.20), (-.20, -.25)], 7), .12, .08, at=(-.04, -.40, 0), puff=.4), slab(smooth([(0, 0), (.26, .28), (.20, 0), (.26, -.28)], 6), .07, .04, at=(.26, -.40, 0), puff=.15), slab(smooth([(-.16, 0), (.16, 0), (.10, .20), (-.06, .16)], 6), .05, .03, at=(-.02, -.40, .20), puff=.1), k=.02), m)
    add(U(*[tube(curve([(x, -.60, .15), (x + .05, -.62, 0), (x, -.60, -.15)], 8), .022) for x in (-.10, .06)]), mat('#FFE8C0', .3)); add(ball((.075, .05, .075), (-.27, -.585, .07)), WHITE()); add(ball(.042, (-.275, -.625, .07)), INK()); add(U(*[ball(r, q) for r, q in ((.05, (-.44, -.42, .34)), (.035, (-.34, -.42, .47)))]), mat('#C8F8FF', .05, coat=1)); tilt(4, 10)
def ay():
    tas('#8A94A8', '#444C60', '#30384A'); a = np.linspace(-2.2, 2.2, 22); out = [(.46 * math.cos(math.pi + t), .46 * math.sin(math.pi + t)) for t in a]; ic = [(.14 + .40 * math.cos(math.pi + t * .86), .40 * math.sin(math.pi + t * .86)) for t in a[::-1]]
    add(slab(out + ic, .10, .05, at=(.06, -.38, 0), puff=.35), mat('#EAF2FF', .2, .2, coat=.9, bottom='#8AA8E0')); add(U(slab(star(5, .15, .065), .06, .03, at=(.20, -.42, .10), puff=.2), slab(star(5, .09, .04), .05, .02, at=(.34, -.42, -.22), puff=.2)), GOLD(.12)); add(ball((.035, .03, .06), (-.20, -.565, .06)), INK()); tilt(4, 10)
def soru():
    tas('#E0D8C4', '#8A7E68', '#6A5A48'); text('?', mat('#FFE46A', .14, .6, coat=1, bottom='#F08A0A', emit=.25, emit_color='#FFB01A'), 'BERNHC.TTF', fit=(.90, 1.06), depth=.12, bevel=.05, at=(0, -.50, 0), rim=mat('#5A1E0A', .4, coat=.6), rim_width=.06, soft=True)
    add(U(*[cyl(.075, .05, (x, -.36, z), axis='y', e=.03) for x in (-.62, .62) for z in (-.62, .62)]), GOLD(.14)); tilt(4, 10)
def muhur():
    g = GOLD(.14); sikke(g, 1.02); add(U(*[slab([(-.05, .66), (.05, .66), (0, .74)], .03, .01, at=(0, -.16, 0), ry=v, puff=.03) for v in range(0, 360, 20)]), g); m = mat('#FFD04A', .18, .7, coat=.8, bottom='#C87A0A')
    add(U(box((.36, .10, .40), .10, (0, -.18, -.02)), *[cap((x, -.18, .34), (x * 1.5, -.18, .58), .07, .045) for x in (-.28, -.14, 0, .14, .28)], mirror(ball((.10, .08, .14), (.42, -.16, 0))), k=.02), m); add(mirror(box((.11, .05, .06), .02, (.15, -.30, .10))), mat('#18C8B4', .08, coat=1, emit=.5)); add(U(cap((0, -.30, .10), (0, -.33, -.06), .035, .06), box((.20, .05, .06), .02, (0, -.29, -.22))), mat('#8A3A0A', .4)); dis((-.12, -.04, .04, .12), -.18, .07, .03, -.35); tilt(8, 14)
run(dict(s0=gunes, s1=jaguar, s2=kartal, s3=yilan, s4=kurbaga, s5=balik, s6=ay, s7=soru, s8=muhur), 'g58_')
