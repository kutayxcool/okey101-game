import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ortak import *
setup()
def usta():
    skin = mat('#F2B48A', .45, sss=.2); add(U(ball((.40, .34, .38), (0, 0, .06)), ball((.12, .15, .11), (0, -.36, .02)), mirror(ball((.09, .06, .14), (.42, 0, .06), ry=-20)), k=.05), skin)
    br = mat('#FF7A1E', .5, noise=('#D0480A', 12)); g = [ball((.46, .30, .44), (0, .02, -.28))]
    for i in range(11): a = math.pi * (1 + i / 10); g.append(ball((.15, .16, .18), (math.cos(a) * .42, -.10, -.10 + math.sin(a) * .56)))
    g += [mirror(cap((.05, -.42, -.10), (.28, -.36, -.12), .085, .04))]; add(U(*g, k=.05), br); add(mirror(cap((.10, -.34, .28), (.30, -.28, .30), .05, .03)), br)
    add(ball((.13, .05, .05), (0, -.36, -.22)), mat('#8A1420', .3)); gozler(.15, -.29, .14, .085, '#2A9A3A')
    grn = mat('#2EC24A', .4, coat=.5, bottom='#0E7A2C'); add(U(cyl(.74, .05, (0, 0, .42), e=.04), lathe([(.46, .42), (.42, .80), (.48, 1.10)]), k=.03), grn); add(np.maximum(lathe([(.49, .46), (.455, .66), (.47, .665)]), -(Z - .47)), INK()); add(D(box((.17, .06, .14), .03, (0, -.47, .56)), box((.10, .2, .07), .01, (0, -.47, .56))), GOLD())
    yonca(.26, (.36, -.42, .86), y=0, stem=False); coat = mat('#1E9A3C', .45, coat=.4, bottom='#0A5A20'); add(np.maximum(ball((.70, .40, .46), (0, .10, -.92)), -Z - 1.12), coat); tilt(4, 12)
def gokkusagi():
    cs = ('#FF3A3A', '#FF9A1E', '#FFE02B', '#3AD85A', '#3AA0FF', '#A04AF0')
    for i, c in enumerate(cs): x, y, z = P((0, 0, -.42)); u = np.sqrt(x * x + z * z); add(np.maximum(np.sqrt((np.maximum(np.abs(u - (1.06 - .115 * i)) - .035, 0)) ** 2 + np.maximum(np.abs(y) - .07, 0) ** 2) - .022, -z), candy(c))
    for sx in (-1, 1): add(U(*[ball(r, (sx * p, -.10, q)) for p, q, r in ((.62, -.46, .24), (.88, -.40, .24), (1.02, -.54, .17), (.44, -.56, .17))], k=.05), mat('#FFFFFF', .5, sss=.2, bottom='#B8D8F8'))
    r = np.random.RandomState(2); add(U(ball((.34, .2, .16), (0, -.05, -.58)), *[cyl(.13, .03, (r.uniform(-.28, .28), -.12 + r.uniform(-.1, .1), -.52 + r.uniform(-.1, .12)), rx=r.uniform(-60, 60), ry=r.uniform(-50, 50), e=.015) for _ in range(16)]), GOLD()); tilt(6, 10)
def nal():
    a = np.linspace(-.62, math.pi + .62, 26); pts = [(math.cos(t) * .66, 0, .10 + math.sin(t) * .74) for t in a]; pts = [(-.40, 0, -.86)] + pts[::-1] + [(.40, 0, -.86)]
    x, y, z = P(); f = tube(pts, .20); f = np.maximum(f, np.abs(y) - .12) ; add(f, GOLD()); add(U(*[box((.05, .06, .085), .02, (math.cos(t) * .66, -.12, .10 + math.sin(t) * .74), ry=0) for t in np.linspace(-.35, math.pi + .35, 7)]), mat('#7A4206', .4)); add(mirror(ball((.27, .15, .13), (.40, 0, -.92))), GOLD()); yonca(.42, (0, -.10, .06), y=-.10); tilt(6, 16)
def sapka():
    g = mat('#2EC24A', .6, coat=.15, bottom='#0C7A2A'); x, y, z = P(); br = np.maximum(np.abs(z + .52 - .16 * (x / .98) ** 2) - .05, (np.sqrt((x / 1.0) ** 2 + (y / .72) ** 2) - 1) * .7); add(U(br, lathe([(.62, -.50), (.55, .20), (.64, .72), (.60, .76)]), k=.04), g); add(lathe([(.66, -.46), (.62, -.10), (.60, -.09)]), mat('#1A1410', .3, coat=.7)); add(D(box((.25, .07, .20), .04, (0, -.63, -.27)), box((.15, .3, .10), .02, (0, -.63, -.27))), GOLD()); yonca(.34, (.34, -.62, .24), y=-.06, stem=False); tilt(14, 12, 8)
def arp():
    g = GOLD(); neck = curve([(-.62, 0, .52), (-.38, 0, .88), (.02, 0, .70), (.40, 0, .86), (.66, 0, .72)], 20); add(U(tube([(-.62, 0, .52), (-.40, 0, -.94)], .10, .13), tube(neck, .11, .09), tube(curve([(.66, 0, .72), (.54, 0, .20), (.10, 0, -.60), (-.36, 0, -.94)], 16), .10, .16), torus(.13, .05, (.74, 0, .80), axis='y'), ball(.16, (-.40, 0, -.92)), k=.04), g)
    for i in range(7):
        q = (i + 1) / 8; top_ = neck[int(q * 17) + 1]; bz = np.interp(top_[0], (-.36, .10, .54, .66), (-.90, -.56, .20, .60)); add(cap((top_[0], 0, top_[2]), (top_[0], 0, bz), .023), mat('#FFF8E0', .2, .3))
    yonca(.34, (-.42, -.12, -.40), y=-.08, stem=False); add(box((.42, .24, .07), .04, (-.20, 0, -1.04)), g); tilt(6, 14)
def wild():
    yonca(1.02, (0, 0, .14)); yazi('WILD', (0, -.42, -.62), rim='#0A5A20'); tilt(4, 8)
def altin(): sikke(); yonca(.60, (.0, -.12, .04), y=-.06, stem=False); tilt(8, 16)
def kup(c, b, sign):
    def f():
        kupun(mat(c, .16, .35, coat=1, bottom=b)); w = mat('#FFF6D0', .2, coat=1, emit=.35)
        if sign == '?': text('?', w, fit=(.5, .56), depth=.05, bevel=.025, at=(0, -.84, -.24))
        elif sign == 'x': text('x2', w, fit=(.72, .46), depth=.05, bevel=.025, at=(0, -.84, -.24))
        elif sign == '+': text('+', w, fit=(.52, .52), depth=.05, bevel=.025, at=(0, -.84, -.24))
        else: yonca(.32, (0, -.80, -.22), y=-.04, stem=False, m=mat('#FFF6D0', .2, coat=1, emit=.3))
        tilt(16, 0)
    return f
run(dict(s0=usta, s1=gokkusagi, s2=nal, s3=sapka, s4=arp, **harfler(5, rim='#FFD45A', rim2='#B8700E', metal=.0), s10=wild, s11=altin, s12=kup('#A84AF0', '#4A0E90', 'x'), s13=kup('#2A8AFF', '#0A2E9A', '+'), s14=kup('#FF3A4A', '#8A0A1A', '?'), s15=kup('#FFC83A', '#C87A0A', '*')), 'g34_')
