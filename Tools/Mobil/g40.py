import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ortak import *
setup()
G = odunc('g9')
def ates(f, **k):
    def g(): return f()
    return g
def yedi():
    text('7', mat('#FF3A2A', .10, coat=1, bottom='#B00A1A'), 'ariblk.ttf', fit=(1.15, 1.45), depth=.20, bevel=.06, at=(.08, -.10, -.04), rim=GOLD(), rim_width=.09, soft=True)
    for x_, z_, s, r in ((-.52, .30, .46, 10), (-.30, .72, .40, 0), (.20, .88, .44, 0), (.62, .62, .38, -14), (-.62, -.24, .36, 14), (.66, .0, .36, -10)): alev((x_, .34, z_), s, ry=r)
    tilt(6, 14)
def wild():
    yonca(1.0, (0, 0, .16), m=candy('#4AF06A', '#0A8A2E'))
    for x_, z_, s, r in ((-.72, .52, .40, 14), (-.34, .98, .36, 4), (.36, .98, .36, -4), (.74, .50, .40, -14), (0, .86, .44, 0)): alev((x_, .30, z_), s, ry=r)
    yazi('WILD', (0, -.42, -.62), rim='#0A4A1A'); tilt(4, 8)
def yildiz():
    add(slab(star(5, 1.04, .50), .13, .08, puff=.42), GOLD(.12)); add(slab(star(5, .62, .30), .10, .05, at=(0, -.24, 0), puff=.34), mat('#FFF0A0', .12, coat=1, emit=.5, emit_color='#FFC83A')); tilt(6, 14)
run(dict(s0=yedi, s1=G['can'], s2=G['karpuz'], s3=G['uzum'], s4=G['erik'], s5=G['portakal'], s6=G['limon'], s7=G['kiraz'], s8=wild, s9=yildiz), 'g40_')
