import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ortak import *
setup()
FIRE = lambda e=1.2: mat('#FF8A1E', .3, emit=e, emit_color='#FF5A0A', bottom='#FFD83B')
def kus():
    r = mat('#FF5A1E', .3, coat=.6, emit=.35, emit_color='#FF3A0A', bottom='#C8102A'); y = mat('#FFD23B', .3, coat=.6, emit=.5, emit_color='#FFA01E', bottom='#FF8A1E'); add(U(ball((.30, .28, .42), (0, 0, -.10)), ball((.20, .20, .22), (.0, -.04, .46)), cap((0, 0, .16), (0, -.02, .40), .17), k=.08), r)
    for s in (-1, 1):
        for i, (a, l) in enumerate(((104, .82), (84, .98), (64, 1.06), (44, 1.0), (26, .84))): add(slab(smooth([(0, 0), (.10, l * .4), (.03, l), (-.09, l * .5)], 5), .05, .04, at=(s * .16, .06 + .03 * i, .02), ry=-s * a, puff=.14), r if i % 2 == 0 else y)
    for i, a in enumerate((-26, 0, 26)): add(slab(smooth([(0, 0), (.09, .36), (.0, .78), (-.09, .36)], 5), .05, .04, at=(0, .08, -.36), ry=180 - a, puff=.14), y if i % 2 else r); q = math.radians(180 + a); add(ball((.07, .05, .09), (math.sin(q) * .56, -.02, -.36 + math.cos(q) * .56)), gem('#3AB8FF'))
    add(U(D(ball((.08, .20, .07), (0, -.26, .42)), box((.3, .3, .05), .01, (0, -.3, .33)))), GOLD()); add(mirror(ball((.05, .04, .055), (.085, -.205, .52))), WHITE()); add(mirror(ball((.028, .03, .034), (.08, -.24, .52))), INK()); add(U(*[slab(smooth([(-.04, 0), (0, .30), (.04, 0)], 4), .03, .025, at=(.05 * k, 0, .64), ry=-16 * k, puff=.08) for k in (-1, 0, 1)]), y); tilt(4, 0)
def goz():
    sc = mat('#8A1420', .35, coat=.8, noise=('#4A0610', 9)); x, y, z = P(); lid = D(ball((.98, .42, .72), (0, .10, 0)), slab(smooth([(-.74, 0), (-.30, .36), (.30, .36), (.74, 0), (.30, -.36), (-.30, -.36)], 6), .8, .05), k=.04); an = np.arctan2(z, x); add(lid + .022 * np.abs(np.sin(an * 11)) * (y < 0), sc); add(ball((.66, .34, .44), (0, .04, 0)), mat('#FFB81E', .04, coat=1, emit=.7, emit_color='#FF7A0A', bottom='#FF4A0A')); add(ball((.10, .06, .34), (0, -.30, 0)), INK()); add(torus(.30, .02, (0, -.27, 0), axis='y'), mat('#FF3A0A', .1, emit=1)); add(ball((.07, .03, .06), (-.18, -.32, .16)), WHITE())
    add(U(*[cap((math.cos(a) * .86, .02, math.sin(a) * .62), (math.cos(a) * 1.08, -.06, math.sin(a) * .84), .09, .022) for a in np.linspace(.35, math.pi - .35, 6)]), mat('#E8C48A', .4, coat=.4, bottom='#A87A3A')); tilt(4, 12)
def kor():
    for i, (a, at, s) in enumerate(((0, (0, 0, .06), 1), (-30, (-.42, .12, -.20), .66), (30, (.42, .12, -.22), .62), (-14, (-.22, -.22, -.40), .5), (16, (.24, -.24, -.44), .46))):
        o = [(math.sin(math.radians(a)) * q + math.cos(math.radians(a)) * p, math.cos(math.radians(a)) * q - math.sin(math.radians(a)) * p) for p, q in ((0, .96), (.24, .58), (.26, -.62), (0, -.80), (-.26, -.62), (-.24, .58))]; stone(o, [(1, 0), (.8, -.20), (.42, -.30), (.9, .2)], '#C83A0A', '#FF8A1E', '#FFE08A', at=at, s=s)
    add(np.maximum(ball((.80, .5, .30), (0, .04, -.80)), -1.02 - Z), mat('#4A3038', .8, noise=('#2A1A20', 5))); tilt(6, 10)
def tas():
    x, y, z = P(); b = ball((.84, .70, .78)); n = .05 * np.sin(x * 7 + 1) * np.sin(z * 6) + .04 * np.sin(x * 13 + z * 9); f = b + n; cr = np.abs(np.sin(x * 4.2 + 1.6 * np.sin(z * 3.1)) * .5 + np.sin(z * 4.8 + 1.3 * np.sin(x * 3.7 + 1)) * .5); add(f + .10 * (cr < .10), mat('#4A3A3E', .75, noise=('#241A1E', 6))); add(f + .055, FIRE(2.4)); tilt(6, 14)
def alv(a, b):
    def f(): alev((0, 0, -.06), 1.06, a=a, b=b); add(ball((.13, .08, .18), (0, -.44, -.42)), mat('#FFFFFF', .2, emit=1.6)); tilt(4, 10)
    return f
def kapi():
    st = mat('#6A5A64', .7, noise=('#3E323A', 5)); f = U(box((.17, .26, .62), .05, (-.62, 0, -.34)), box((.17, .26, .62), .05, (.62, 0, -.34))); x, y, z = P((0, 0, .22)); u = np.sqrt(x * x + z * z); arc = np.maximum(np.maximum(u - .82, .48 - u), np.maximum(np.abs(y) - .26, -z)); arc = np.maximum(arc, -(np.abs(((np.arctan2(z, x) / math.pi * 7) % 1) - .5) * .28 * -1 + .13) * 0 - 1); add(U(f, arc, k=.03), st); add(U(box((.86, .36, .10), .05, (0, 0, -.98)), box((.24, .30, .07), .03, (-.62, 0, .26)), box((.24, .30, .07), .03, (.62, 0, .26))), st)
    fr = FIRE(1.8); x, y, z = P(); u2 = np.where(z > .22, np.sqrt(x * x + (z - .22) ** 2), np.abs(x)); add(np.maximum(np.maximum(u2 - .47, np.abs(y - .06) - .05), -.90 - z), mat('#FF5A0A', .3, emit=1.5, emit_color='#FF3A00', bottom='#FFC83A')); alev((0, -.10, -.26), .62); add(U(*[slab(star(4, .10, .035), .03, .02, at=(math.cos(a) * .65, -.27, .22 + math.sin(a) * .65), puff=.05) for a in np.linspace(.3, math.pi - .3, 5)], *[box((.045, .03, .10), .015, (s * .62, -.27, q)) for s in (-1, 1) for q in (-.60, -.28, .04)]), fr); add(ball((.13, .10, .13), (0, -.26, .88)), gem('#FF2A1E')); tilt(8, 14)
def gecit():
    x, y, z = P(); u = np.sqrt(x * x + z * z); an = np.arctan2(z, x); add(np.sqrt((u - .80 - .04 * np.sin(an * 9)) ** 2 + y * y) - .13 - .03 * np.sin(an * 9 + 1), mat('#FF7A1E', .3, coat=.6, emit=1.1, emit_color='#FF4A0A', bottom='#FFD23B')); sw = np.sin(an * 3 + u * 9); add(np.maximum(np.maximum(u - .74, np.abs(y - .02) - .05 - .035 * sw), -1.) * .8, mat('#5A1EC8', .15, coat=1, emit=.8, emit_color='#7A2AFF', bottom='#C82AFF'))
    for k in range(3): add(tube([(math.cos(k * 2.094 + t * 2.4) * (.66 - .56 * t), -.10, math.sin(k * 2.094 + t * 2.4) * (.66 - .56 * t)) for t in np.linspace(0, 1, 12)], .05, .024), mat('#FFB8FF', .2, emit=1.6, emit_color='#E87AFF'))
    for i in range(8): a = i * math.pi / 4; alev((math.cos(a) * .92, .04, math.sin(a) * .92), .22, ry=math.degrees(a) - 90)
    yazi('WILD', (0, -.36, -.0), (1.24, .42), a='#FFFFFF', b='#FFE08A', rim='#3A0E8A'); tilt(4, 6)
run(dict(s0=kus, s1=goz, s2=kor, s3=tas, s4=alv('#8AE0FF', '#1E6AFF'), s5=alv('#C8FF8A', '#1EB83A'), s6=alv('#F0A8FF', '#8A1EE8'), s7=kapi, s8=gecit), 'g42_')
