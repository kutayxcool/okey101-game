# Beş Aslan: altın aslan, davul, altın balık, yeşim kaplumbağa, nilüfer, aslan dansı maskesi, kızıl fener.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ortak import *
setup()
KIZIL = lambda: mat('#F0282E', .2, coat=1, bottom='#A00A1A')
def aslan():
    odunc('g53')['aslan'](GOLD(.12), mat('#FFB02A', .28, .45, coat=1, bottom='#E8401A', emit=.18, emit_color='#FF6A10'), '#2AE88A', True, (0, 0, .06), 2); add(slab(smooth([(0, .20), (.16, 0), (0, -.20), (-.16, 0)], 3), .05, .03, at=(0, -.40, .44), puff=.14), gem('#FF2A3A', '#B00014')); add(torus(.19, .03, (0, -.36, .44), axis='y'), GOLD(.1)); add(U(ball((.13, .11, .13), (0, -.44, -.80)), torus(.05, .02, (0, -.44, -.64), axis='y')), KIZIL()); tilt(4, 10)
def davul():
    g = GOLD(.14); add(np.maximum(lathe([(.62, -.52), (.76, -.10), (.76, .12), (.62, .52)]), -99), KIZIL()); add(cyl(.60, .54, e=.03), mat('#FFF0D0', .5, coat=.3)); add(U(torus(.63, .055, (0, 0, .50), axis='z'), torus(.63, .055, (0, 0, -.50), axis='z')), g); n = np.linspace(0, 2 * math.pi, 20, endpoint=False); add(U(*[ball(.042, (math.cos(a) * .69, math.sin(a) * .69, z_)) for a in n for z_ in (.38, -.38)]), g)
    add(torus(.24, .035, (0, -.76, 0), axis='y'), g); y = curve([(math.cos(t) * (.05 + .018 * i), -.79, math.sin(t) * (.05 + .018 * i)) for i, t in enumerate(np.linspace(0, 7, 8))], 24); add(tube(y, .035, .02), g); add(mirror(U(ball(.10, (.80, -.14, .02)), torus(.10, .025, (.84, -.16, -.12), axis='y'))), g)
    for sx in (1, -1): add(cap((sx * .82, -.40, .78), (sx * .12, -.16, .66), .045, .05), mat('#C8803A', .4, coat=.7)); add(ball(.115, (sx * .10, -.14, .67)), KIZIL())
    add(np.maximum(np.abs(np.sqrt(X * X + Y * Y) - .30) - .03, np.abs(Z - .545) - .012), KIZIL()); add(U(*[tube(curve([(math.cos(a) * .10, math.sin(a) * .10, .55), (math.cos(a + .5) * .22, math.sin(a + .5) * .22, .55)], 5), .03, .02) for a in np.linspace(0, 6.28, 4)[:-1]]), KIZIL()); tilt(26, 12)
def balik():
    boya(odunc('g30'), {'#FFFFFF': '#FFF0B0', '#FFE4D0': '#FFB83A', '#FF6A1E': '#FFC21E', '#F0300A': '#F08A0A', '#FFB05A': '#FF8A5A', '#FF5A1E': '#F0302A', '#6AD8FF': '#8AF0D8', '#1A8AE8': '#1AB89A'})['koi']()
def kaplumbaga():
    boya(odunc('g30'), {'#9AE070': '#5AE0B0', '#3E9A3A': '#0E8A6A'})['kaplumbaga']()
def nilufer():
    boya(odunc('g30'), {'#FF8AC0': '#B06AFF', '#FFFFFF': '#FFE0FF', '#2EB85A': '#1EA87A', '#0E6A3A': '#0A5A4A'})['nilufer']()
def maske():
    # Aslan dansı başı: kırmızı kürk, beyaz tutamlar, pörtlek gözler, altın boynuz.
    r = KIZIL(); w = mat('#FFFFFF', .5, coat=.4, sss=.2, bottom='#FFD8A8'); g = GOLD(.12); add(U(ball((.62, .46, .52), (0, .04, .16)), ball((.52, .44, .24), (0, -.14, -.20)), k=.08), r); t = None
    for i in range(17): a = math.radians(-34 + i * 248 / 16); c = tube(curve([(math.cos(a) * .52, .10, .14 + math.sin(a) * .44), (math.cos(a) * .78, .06, .14 + math.sin(a) * .70), (math.cos(a + .14) * .94, .02, .10 + math.sin(a + .14) * .88)], 6), .13, .03); t = c if t is None else U(t, c, k=.02)
    add(t, w); add(D(ball((.44, .40, .17), (0, -.30, -.30)), ball(.01, (9, 9, 9))), mat('#5A0410', .5)); add(U(ball((.48, .40, .10), (0, -.20, -.44)), ball((.44, .38, .09), (0, -.24, -.16)), k=.02), g); add(U(*[box((.045, .05, .06), .02, (x_, -.60 + x_ * x_ * .7, -.25)) for x_ in np.linspace(-.30, .30, 7)], *[box((.04, .05, .05), .02, (x_, -.55 + x_ * x_ * .7, -.38)) for x_ in np.linspace(-.24, .24, 6)]), WHITE()); add(ball((.17, .20, .035), (0, -.42, -.34)), mat('#FF6A7A', .3, coat=.8, sss=.3))
    add(mirror(torus(.185, .06, (.25, -.36, .22), axis='y', rz=16)), w); add(mirror(ball((.165, .13, .165), (.25, -.36, .22))), WHITE()); add(mirror(ball((.10, .07, .10), (.235, -.46, .21))), mat('#1EA88A', .1, coat=1)); add(mirror(ball((.052, .04, .058), (.230, -.515, .21))), INK()); add(U(ball(.024, (.19, -.545, .25)), ball(.024, (-.27, -.545, .25))), WHITE())
    add(U(ball((.13, .12, .10), (0, -.48, -.02)), mirror(ball((.08, .08, .07), (.10, -.46, -.05))), k=.02), candy('#2AC87A', '#0E7A4A')); add(mirror(tube(curve([(.14, -.10, .58), (.24, -.12, .80), (.14, -.14, .98)], 10), .085, .03)), g); add(cyl(.12, .05, (0, -.38, .52), axis='y', e=.03), mat('#FFFFFF', .02, metal=1)); add(torus(.13, .035, (0, -.38, .52), axis='y'), g); add(mirror(ball(.10, (.44, -.16, .62))), candy('#FFC23A', '#F07A0A')); add(mirror(tube(curve([(.10, -.50, .40), (.28, -.46, .46), (.44, -.34, .38)], 8), .05, .025)), g)
    yazi('WILD', (0, -.70, -.72), (1.74, .50), a='#FFF6A0', b='#FFA01A', rim='#6A0410', font='SHOWG.TTF'); tilt(4, 8)
def fener():
    f = ek(odunc('g30'), lambda: yazi('BONUS', (0, -.72, -.34), (1.80, .48), a='#FFF6A0', b='#FFA01A', rim='#5A0410', font='SHOWG.TTF'))['fener']; f()
T = (('#FF5A4A', '#B00E1E'), ('#3AB0F0', '#0E4AA8'), ('#D07AF0', '#7A1AA0'), ('#3AD890', '#0A8250'), ('#FFB83A', '#E06A0A'))
run(dict(s0=aslan, s1=davul, s2=balik, s3=kaplumbaga, s4=nilufer, **harfler(5, font='CHLORINR.TTF' if os.path.exists(FONTS + 'CHLORINR.TTF') else 'SHOWG.TTF', rim='#FFD86A', rim2='#C87A1A', metal=.6, tones=T), s10=maske, s11=fener), 'g55_')
