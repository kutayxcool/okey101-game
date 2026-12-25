# Mücevher Ustası: yedi ayrı kesim taş, ustanın yıldızı (joker), altın külçe (saçılım).
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ortak import *
setup()
KESIM = [(.55, -.40), (.80, -.34), (.98, -.10), (1, .02), (.62, .34), (.10, .50)]
def tas(biçim, koyu, orta, acik, s=.96, rx=10, rz=16):
    def f(): stone(biçim, KESIM, koyu, orta, acik, s=s); tilt(rx, rz)
    return f
def damla(): return [(math.sin(t) * .74 * (1 - .52 * max(0, math.cos(t)) ** 1.4), math.cos(t) * (.98 if math.cos(t) > 0 else .80)) for t in np.linspace(0, 2 * math.pi, 18, endpoint=False)]
def usta():
    g = GOLD(.1); add(slab(star(8, 1.0, .62), .10, .05, at=(0, .10, 0), puff=.1), g); add(D(cyl(.62, .10, (0, -.08, 0), axis='y', e=.04), cyl(.52, .2, (0, -.14, 0), axis='y')), g)
    stone(ngon(10, .52), [(.5, -.36), (.8, -.30), (1, -.12), (1, .0)], '#6A1EE0', '#C86AFF', '#FFD8FF', at=(0, -.06, 0)); add(U(*[ball(.055, (math.cos(a) * .80, -.04, math.sin(a) * .80)) for a in np.arange(8) * math.pi / 4 + math.pi / 2]), mat('#FFFFFF', .05, coat=1, emit=.6))
    yazi('JOKER', (0, -.50, -.60), (1.62, .42), a='#FFF6A0', b='#FFA01A', rim='#4A0A8A', font='BERNHC.TTF'); tilt(5, 10)
def kulce():
    g = GOLD(.1)
    def bar(at, rz): add(slab([(-.40, -.17), (.40, -.17), (.31, .17), (-.31, .17)], .27, .05, at=at, rz=rz, puff=.02), g); add(slab([(-.24, -.05), (.24, -.05), (.21, .06), (-.21, .06)], .02, .01, at=(at[0], at[1] - .285, at[2]), rz=rz), mat('#C8780A', .3, .5))
    bar((-.43, 0, -.42), 0); bar((.43, 0, -.42), 0); bar((0, -.02, -.06), 0); add(U(*[slab(star(4, r, r * .2), .02, .01, at=p) for r, p in ((.30, (.40, -.5, .34)), (.18, (-.46, -.5, .14)), (.13, (.02, -.5, .42)))]), mat('#FFFFFF', .2, emit=2.4))
    yazi('ALTIN', (0, -.60, -.74), (1.62, .40), a='#FFF6A0', b='#FFA01A', rim='#7A2A06', font='BERNHC.TTF'); tilt(12, 16)
run(dict(s0=tas(ngon(8, 1, 112.5), '#8A0014', '#F01E3A', '#FF8A9A'), s1=tas(ngon(6), '#3A0E8A', '#9A3AF0', '#D8A8FF'), s2=tas([(x, z * 1.08) for x, z in ngon(12, .92)], '#0A2A9A', '#2A7AFF', '#A8DCFF'),
    s3=tas([(-.52, .92), (.52, .92), (.76, .66), (.76, -.66), (.52, -.92), (-.52, -.92), (-.76, -.66), (-.76, .66)], '#04562A', '#1EC86A', '#A0FFC8'), s4=tas([(0, .98), (.92, .30), (.60, -.80), (-.60, -.80), (-.92, .30)], '#A83A04', '#FF8A1E', '#FFD0A0'),
    s5=tas([(0, .98), (.94, 0), (0, -.98), (-.94, 0)], '#A87A04', '#FFD02A', '#FFF6B0'), s6=tas(damla(), '#A81A5A', '#FF6AB0', '#FFD0E8'), s7=usta, s8=kulce), 'g59_')
