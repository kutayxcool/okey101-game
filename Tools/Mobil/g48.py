# Aztek Taşları: basamaklı altın çerçevede kesme taşlar, maske, güneş taşı, çarpan taşı.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ortak import *
setup()
R4 = [(1, .10), (.98, -.02), (.72, -.24), (.46, -.30)]
def basamak(s=1, y=0, d=.10):
    p = [(-.62, .98), (.62, .98), (.62, .80), (.80, .80), (.80, .62), (.98, .62), (.98, -.62), (.80, -.62), (.80, -.80), (.62, -.80), (.62, -.98), (-.62, -.98), (-.62, -.80), (-.80, -.80), (-.80, -.62), (-.98, -.62), (-.98, .62), (-.80, .62), (-.80, .80), (-.62, .80)]
    return slab([(a * s, b * s) for a, b in p], d, .035, at=(0, y, 0))
def tas(outline, dark, mid, light, ic='#2A1A3A'):
    def f():
        add(D(basamak(1, .14, .13), basamak(.84, 0, .9)), GOLD(.16)); add(basamak(.88, .20, .06), mat(ic, .5, coat=.5)); add(mirror(U(*[ball(.055, (.89, -.02, z_)) for z_ in (-.42, 0, .42)])), candy('#2AE0C8', '#0A8A7A')); add(U(*[ball(.055, (x_, -.02, z_)) for x_ in (-.36, 0, .36) for z_ in (-.89, .89)]), candy('#2AE0C8', '#0A8A7A'))
        stone(outline, R4, dark, mid, light, (0, .02, 0), .72); tilt(7, 14)
    return f
def maske():
    g = GOLD(.14); f = U(ball((.56, .34, .64), (0, 0, .02)), ball((.30, .24, .26), (0, -.12, -.46)), k=.12); f = D(f, mirror(ball((.15, .3, .085), (.23, -.34, .14), ry=-10)), k=.03); f = D(f, ball((.20, .3, .085), (0, -.36, -.38)), k=.03); f = U(f, slab([(-.10, .26), (.10, .26), (.16, -.12), (-.16, -.12)], .10, .05, at=(0, -.34, 0), puff=.12), mirror(ball((.24, .10, .06), (.24, -.27, .30), ry=-12)), k=.04); add(f, g)
    add(mirror(ball((.13, .06, .07), (.23, -.22, .14))), mat('#2AF0D8', .08, coat=1, emit=1.2, emit_color='#1AE0C8')); add(U(*[box((.045, .05, .05), .015, (x_, -.27, -.34)) for x_ in (-.12, 0, .12)]), WHITE()); add(mirror(U(torus(.13, .045, (.66, -.02, -.06), axis='y'), ball(.05, (.66, -.02, -.26)))), candy('#2AD0C0', '#0A7A7A'))
    for i, a in enumerate(np.linspace(-62, 62, 7)):
        q = math.radians(90 - a); c = (('#FF4A3A', '#A80E1A'), ('#2AC86A', '#0A6A3A'), ('#2A9AF0', '#0E3FA0'))[abs(i - 3) % 3]; p0 = (math.cos(q) * .52, math.sin(q) * .52 + .06); add(slab(smooth([(-.10, 0), (-.15, .34), (0, .62), (.15, .34), (.10, 0)], 5), .04, .03, at=(p0[0], .16, p0[1]), ry=a, puff=.10), mat(c[0], .35, coat=.7, bottom=c[1]))
    add(torus(.60, .06, (0, .02, .06), axis='y') * 0 + slab(smooth([(-.56, .34), (0, .60), (.56, .34), (.50, .22), (0, .44), (-.50, .22)], 5), .14, .05, at=(0, -.14, 0)), g); yazi('WILD', (0, -.46, -.74), (1.60, .44), rim='#7A1A0E'); tilt(4, 8)
def gunes():
    s_ = STONE('#E8C07A', '#A8743A'); add(cyl(.96, .11, (0, .06, 0), axis='y', e=.04), s_); add(U(torus(.90, .055, (0, -.05, 0), axis='y'), torus(.56, .045, (0, -.06, 0), axis='y')), GOLD())
    add(U(*[slab([(-.085, 0), (.085, 0), (0, .24)], .06, .025, at=(math.sin(a) * .60, -.06, math.cos(a) * .60), ry=math.degrees(a)) for a in np.linspace(0, 2 * math.pi, 12, endpoint=False)]), mat('#FF6A2A', .3, coat=.8, bottom='#D82A1A')); add(U(*[ball(.045, (math.sin(a) * .74, -.08, math.cos(a) * .74)) for a in np.linspace(math.pi / 12, 2 * math.pi + math.pi / 12, 12, endpoint=False)]), candy('#2AE0C8', '#0A8A7A'))
    f = ball((.46, .16, .46), (0, -.10, 0)); f = U(D(f, mirror(ball((.11, .2, .065), (.18, -.28, .10))), k=.02), ball((.08, .10, .14), (0, -.26, -.02)), k=.03); add(D(f, ball((.18, .2, .05), (0, -.28, -.22)), k=.02), mat('#FFD04A', .18, .7, coat=.8, bottom='#F08A1A', emit=.35, emit_color='#FFA01A')); add(mirror(ball((.075, .05, .05), (.18, -.20, .10))), mat('#FF3A1A', .1, emit=1.6)); yazi('BONUS', (0, -.36, -.72), (1.62, .42), rim='#5A2A0E'); tilt(6, 12)
def carpan():
    # Ortası boş kalır; oyun üstüne çarpanı yazar.
    add(D(basamak(1, .10, .16), basamak(.80, 0, .9)), mat('#2AC0B0', .3, coat=.9, noise=('#0E7A80', 5))); add(basamak(.86, .16, .08), mat('#4A1A6A', .25, coat=1, bottom='#1E0838')); add(D(basamak(.84, -.02, .05), basamak(.74, 0, .9)), GOLD()); add(U(*[ball(.075, (sx * .74, -.12, sz * .74)) for sx in (1, -1) for sz in (1, -1)]), candy('#FF4A3A', '#A80E1A')); tilt(6, 12)
sek = lambda n, t=90: ngon(n, 1, t)
damla = smooth([(0, 1), (.42, .42), (.70, -.18), (.50, -.76), (0, -.96), (-.50, -.76), (-.70, -.18), (-.42, .42)], 3)
run(dict(s0=tas(sek(8, 22.5), '#8A0414', '#F0142E', '#FF7A7A', '#3A0A1A'), s1=tas(sek(6, 90), '#0A2A9A', '#1E6AF8', '#8AC4FF', '#0A1440'), s2=tas([(.66, .98), (.98, .66), (.98, -.66), (.66, -.98), (-.66, -.98), (-.98, -.66), (-.98, .66), (-.66, .98)], '#04602A', '#12C85A', '#8AFFB0', '#06301E'), s3=tas(sek(3, 90) and [(0, 1), (.90, -.62), (.74, -.80), (-.74, -.80), (-.90, -.62)], '#4A0A9A', '#A03AF8', '#DCA8FF', '#220A40'),
    s4=tas(damla, '#A84A04', '#FF9A1A', '#FFDC8A', '#3E1A06'), s5=tas([(0, 1), (.80, 0), (0, -1), (-.80, 0)], '#04707A', '#1AD8E0', '#B0FFFF', '#062E3A'), s6=tas(sek(5), '#4A7A0A', '#A8E02A', '#E8FFA0', '#1E300A'), s7=maske, s8=gunes, s9=carpan), 'g48_')
