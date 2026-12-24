# On iki yeni oyunun simgelerinde ortak kullanılan parçalar.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
INK = lambda: mat('#101014', .06, coat=1)
WHITE = lambda: mat('#FFFFFF', .14, coat=1)
WOOD = lambda a='#B8703A', b='#6A3412': mat(a, .45, coat=.5, noise=(b, 5))
IRON = lambda: mat('#4A5060', .22, .8, coat=.6, bottom='#1A1E28')
STONE = lambda a='#B8B2A6', b='#7E786C': mat(a, .8, noise=(b, 4))
def odunc(name):
    """Başka bir oyunun simge betiğinden modelleri alır; betiğin sonundaki çizim satırı çalışmaz."""
    src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), name + '.py'), encoding='utf8').read()
    ns = {'__file__': os.path.abspath(__file__), '__name__': name}
    exec(compile(src[:src.rindex('\nrun(')].replace('\nsetup()', '\n'), name, 'exec'), ns); return ns
RENK = (('#FF4A3A', '#A80E1A'), ('#3FA8FF', '#0E3FA8'), ('#C86AFF', '#6A18B0'), ('#4AD87A', '#0E7A3E'), ('#FFA82B', '#C8560A'))
def harf(c, k, font='SHOWG.TTF', rim='#8A5228', rim2='#4A220A', metal=0, tones=None):
    a, b = (tones or RENK)[k]
    def f():
        text(c, mat(a, .22, coat=.9, bottom=b, metal=metal), font, fit=(1.62, 1.6), depth=.15, bevel=.045, rim=mat(rim, .4, metal, coat=.5, bottom=rim2), rim_width=.085, grow=-.01, soft=True); tilt(6, 14)
    return f
def harfler(first, names='A K Q J 10', **k): return {f's{first + i}': harf(c, i, **k) for i, c in enumerate(names.split())}
def yazi(body, at=(0, -.40, -.74), fit=(1.7, .5), a='#FFE05A', b='#FF8A0A', rim='#7A0E16', font='ALGER.TTF'):
    text(body, mat(a, .2, coat=1, bottom=b), font, fit=fit, depth=.10, bevel=.04, at=at, rim=mat(rim, .3, coat=.8), rim_width=.06, soft=True)
def leaf_heart(ang, r, s): return [(math.cos(ang) * r + (px * -math.sin(ang) + py * math.cos(ang)) * s, math.sin(ang) * r + (px * math.cos(ang) + py * math.sin(ang)) * s) for px, py in heart(1, 40)]
def yonca(s=1, at=(0, 0, 0), leaves=4, m=None, y=0, stem=True):
    m = m or candy('#38D85A', '#0E8A34'); vein = mat('#9AF0A8', .3, coat=.6)
    for i in range(leaves):
        a = math.pi / 4 + i * math.pi * 2 / leaves if leaves == 4 else math.pi / 2 + i * math.pi * 2 / leaves
        add(slab([(p * s, q * s) for p, q in leaf_heart(a, .42, .44)], max(.045, .08 * s), .04, at=(at[0], at[1] + y, at[2]), puff=.16), m)
        add(cap((at[0] + math.cos(a) * .10 * s, at[1] + y - .20 * s, at[2] + math.sin(a) * .10 * s), (at[0] + math.cos(a) * .52 * s, at[1] + y - .235 * s, at[2] + math.sin(a) * .52 * s), max(.022, .022 * s), .021), vein)
    if stem: add(tube(curve([(at[0], at[1] + y + .03, at[2]), (at[0] + .10 * s, at[1] + y + .04, at[2] - .5 * s), (at[0] + .30 * s, at[1] + y, at[2] - .92 * s)], 10), .055 * s, .035 * s), m)
def sikke(m=None, s=1, at=(0, 0, 0), rim=None):
    m = m or GOLD(); a, b, c = at
    add(D(cyl(.92 * s, .13 * s, at, axis='y', e=.05 * s), cyl(.74 * s, .10 * s, (a, b - .12 * s, c), axis='y', e=.02), k=.02), m); add(torus(.83 * s, .045 * s, (a, b - .12 * s, c), axis='y'), rim or m)
def kupun(body, trim=None, coin=True, seed=3):
    """Üç ayaklı kazan, ağzına kadar altın dolu."""
    trim = trim or GOLD(); f = lathe([(.30, -.78), (.62, -.66), (.80, -.30), (.78, .02), (.62, .24), (.58, .30)]); f = D(f, lathe([(.50, .02), (.52, .24), (.50, .5)]), k=.02); add(f, body); add(U(torus(.62, .085, (0, 0, .30), axis='z')), trim)
    add(U(*[cap((x_, y_, -.62), (x_ * 1.15, y_ * 1.15, -.92), .10, .075) for x_, y_ in ((-.42, -.22), (.42, -.22), (0, .45))]), body); add(mirror(torus(.16, .045, (.84, 0, .02), axis='y')), trim)
    if not coin: return
    r = np.random.RandomState(seed); g = [ball((.52, .52, .30), (0, 0, .32))]
    for _ in range(30):
        a = r.uniform(0, 6.28); q = math.sqrt(r.uniform(0, 1)) * .50; g.append(cyl(.15, .03, (math.cos(a) * q, math.sin(a) * q, .34 + .30 * (1 - (q / .55) ** 2) + r.uniform(-.03, .05)), rx=r.uniform(-50, 50), ry=r.uniform(-50, 50), e=.015))
    g += [cyl(.13, .03, (p, q, -.88), rx=-12, ry=v, e=.015) for p, q, v in ((-.74, -.30, 8), (.72, -.32, -10))]
    add(U(*g), GOLD())
def gozler(x, y, z, r, iris='#5A2A10', d=.3):
    add(mirror(ball((r, r * .8, r * 1.08), (x, y, z))), WHITE()); add(mirror(ball((r * .55, r * .4, r * .6), (x - r * .1, y - r * .62, z - r * .03))), mat(iris, .1, coat=1)); add(mirror(ball((r * .32, r * .3, r * .34), (x - r * .1, y - r * .88, z - r * .03))), INK()); add(U(ball(max(r * .14, .026), (x - r * .3, y - r * 1.12, z + r * .2)), ball(max(r * .14, .026), (-x - r * .1, y - r * 1.12, z + r * .2))), WHITE())
def alev(at=(0, 0, 0), s=1, a='#FFD23B', b='#FF3A0A', m=None, ry=0):
    pts = smooth([(0, 1.0), (.10, .62), (.34, .40), (.30, .66), (.56, .20), (.60, -.20), (.38, -.62), (0, -.76), (-.38, -.62), (-.60, -.18), (-.46, .24), (-.30, .10), (-.26, .46)], 6)
    add(slab([(p * s, q * s) for p, q in pts], .10 * s, .08 * s, at=at, puff=.32, ry=ry), m or mat(b, .3, coat=.6, emit=.9, emit_color=b, bottom=a))
    add(slab([(p * s * .55, q * s * .55 - .24 * s) for p, q in pts], .10 * s, .06 * s, at=(at[0], at[1] - .20 * s, at[2]), puff=.26, ry=ry), mat(a, .3, emit=1.4, emit_color=a, bottom='#FFF6C0'))
def kadin(ten='#F2BC94', iris='#2AA86A', dudak='#E0203C', kas='#2A1420'):
    # Kadın yüzü: iri gözlü, güler yüzlü çizgi film başı; saç, giysi ve başlık çağırandan gelir.
    skin = mat(ten, .42, sss=.25); add(U(ball((.50, .44, .50), (0, 0, .10)), ball((.33, .36, .30), (0, -.06, -.22)), ball((.05, .075, .045), (0, -.44, -.03)), cap((0, .06, -.38), (0, .08, -.68), .16), k=.09), skin)
    for s in (-1, 1):
        add(ball((.140, .07, .125), (s * .19, -.375, .11)), WHITE()); add(ball((.080, .05, .092), (s * .18, -.422, .11)), mat(iris, .1, coat=1)); add(ball((.046, .04, .056), (s * .177, -.458, .11)), INK()); add(ball((.026, .024, .028), (s * .177 - .035, -.485, .150)), WHITE())
        add(tube(curve([(s * .055, -.420, .16), (s * .19, -.440, .243), (s * .33, -.375, .185), (s * .41, -.325, .235)], 14), .027, .019), INK()); add(tube(curve([(s * .08, -.435, .315), (s * .21, -.425, .375), (s * .36, -.335, .315)], 10), .026, .019), mat(kas, .5)); add(ball((.095, .035, .06), (s * .30, -.325, -.07)), mat('#F58A7A', .5, sss=.3))
    lip = mat(dudak, .22, coat=1); add(U(tube(curve([(-.150, -.372, -.205), (-.06, -.420, -.225), (0, -.424, -.238), (.06, -.420, -.225), (.150, -.372, -.205)], 16), .027), tube(curve([(-.125, -.380, -.225), (0, -.432, -.292), (.125, -.380, -.225)], 16), .036), k=.008), lip); add(tube(curve([(-.13, -.398, -.216), (0, -.462, -.258), (.13, -.398, -.216)], 14), .020), mat('#6A0A1A', .5))
def boya(ns, renkler):
    """Ödünç alınan modelin renklerini değiştirir: {eski: yeni}."""
    asil = ns['mat']; r = lambda v: renkler.get(v, v) if isinstance(v, str) else v
    ns['mat'] = lambda c, *a, **k: asil(r(c), *a, **{q: r(v) for q, v in k.items()}); ns['candy'] = lambda c, bottom=None: ns['mat'](c, .16, coat=1, sss=.25, bottom=bottom); return ns
def ek(ns, f):
    """Ödünç modelin eğilmesinden hemen önce parça ekler."""
    asil = ns['tilt']; ns['tilt'] = lambda *a, **k: (f(), asil(*a, **k)); return ns
def erkek(ten='#E8B088', iris='#3A6A9A', kas='#3A2012', dudak='#A8503E', sert=False):
    # Erkek yüzü: iri çeneli çizgi film başı; ağız çenenin önünde durur. Saç, sakal ve giysi çağırandan gelir.
    skin = mat(ten, .45, sss=.22); add(U(ball((.44, .40, .46), (0, 0, .08)), ball((.36, .37, .25), (0, -.05, -.26)), ball((.085, .13, .09), (0, -.41, .02)), mirror(ball((.08, .07, .11), (.44, .02, .04))), cap((0, .06, -.36), (0, .08, -.68), .22), k=.06), skin)
    add(mirror(ball((.105, .06, .085), (.175, -.365, .15))), WHITE()); add(mirror(ball((.056, .04, .060), (.165, -.410, .145))), mat(iris, .1, coat=1)); add(mirror(ball((.030, .03, .034), (.162, -.440, .145))), INK()); add(U(ball(.016, (.142, -.462, .172)), ball(.016, (-.182, -.462, .172))), WHITE())
    q = (.05, .235) if sert else (.07, .275); add(mirror(cap((.055, -.42, q[0] + .20), (.30, -.31, q[1] + (.06 if sert else 0)), .045, .026)), mat(kas, .55)); add(tube(curve([(-.13, -.372, -.21), (0, -.420, -.235 if not sert else -.215), (.13, -.372, -.21)], 12), .026), mat(dudak, .4))
