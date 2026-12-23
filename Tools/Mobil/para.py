import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
setup(128, 64)
def para(k):
    def f():
        add(cyl(.86, .09, axis='y', e=.05), GOLD(.10)); add(torus(.80, .075, (0, -.07, 0), axis='y'), GOLD(.08)); add(torus(.80, .075, (0, .07, 0), axis='y'), GOLD(.08))
        for y in (-.13, .13): add(slab(star(5, .48, .21), .05, .03, at=(0, y, 0), puff=.12), GOLD(.05))
        tilt(0, k * 22.5); return dict(scale=1.96)
    return f
def dugme(c, b, g):
    def f(): add(cyl(.92, .16, axis='y', e=.10), mat(c, .16, coat=1, bottom=b)); add(torus(.90, .095, (0, -.10, 0), axis='y'), GOLD(.10)); g(); return dict(scale=2.06, size=(256, 256))
    return f
W = lambda: mat('#FFFFFF', .16, coat=1, bottom='#E8EEF8')
def oklar():
    a = np.linspace(math.radians(30), math.radians(165), 14)
    for s in (0, math.pi): add(tube([(.46 * math.cos(q + s), -.20, .46 * math.sin(q + s)) for q in a], .082), W()); e = a[-1] + s + .10; x, z = .46 * math.cos(e), .46 * math.sin(e); t = e + math.pi / 2; add(slab([(x + .25 * math.cos(t), z + .25 * math.sin(t)), (x + .23 * math.cos(e), z + .23 * math.sin(e)), (x - .23 * math.cos(e), z - .23 * math.sin(e))], .08, .05, at=(0, -.20, 0)), W())
def kare(): add(box((.34, .10, .34), .08, (0, -.20, 0)), W())
def simsek(): add(slab([(.10, .62), (-.38, -.06), (-.04, -.06), (-.14, -.62), (.38, .10), (.04, .10)], .09, .05, at=(0, -.20, 0), puff=.1), W())
def oto(): add(slab([(-.30, .42), (.44, 0), (-.30, -.42)], .09, .08, at=(0, -.20, 0), puff=.1), W())
run({**{f'para{k}': para(k) for k in range(8)}, 'cevir': dugme('#2FBF4A', '#0E7A2A', oklar), 'dur': dugme('#E8404A', '#9A0E1E', kare), 'hiz': dugme('#3A6AE8', '#143A9A', simsek), 'oto': dugme('#8A4AE8', '#46189A', oto)}, 'd_')
