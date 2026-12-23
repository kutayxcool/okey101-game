import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
setup()
LEATHER = lambda c='#8A4A1E', b='#4E240C': mat(c, .5, coat=.35, bottom=b)
def kovboy(hat, band, skin='#E8A878', beard=None, scarf='#D42A33', mean=False, badge=False):
    s_ = mat(skin, .5, sss=.2); add(U(ball((.36, .33, .42), (0, 0, .06)), ball((.08, .12, .09), (0, -.34, .06)), ball((.26, .2, .18), (0, -.06, -.28)), k=.06), s_); h = LEATHER(hat, '#2A140A')
    brim = lathe([(.30, .36), (.80, .40), (.86, .44), (.80, .46), (.40, .42)]); x, y, z = P(); z2 = z - .22 * np.clip(np.abs(x) - .25, 0, 1) ** 1.3 * 1.6; u = np.sqrt(x * x + (y * 1.25) ** 2); br = np.maximum(np.abs(z2 - .36) - .035, u - .90) * .8
    crown = D(U(ball((.40, .36, .46), (0, .02, .56)), k=0), ball((.14, .5, .16), (0, 0, 1.06)), k=.12); add(U(br, np.maximum(crown, .36 - Z), k=.05), h); add(np.maximum(np.maximum(ball((.425, .385, .50), (0, .02, .54)), np.abs(Z - .47) - .07), -99), mat(band, .3, coat=.7))
    add(mirror(ball((.055, .04, .06), (.14, -.31, .16))), mat('#FFFFFF', .1, coat=1)); add(mirror(ball((.032, .035, .04), (.135, -.34, .155))), mat('#120C0A', .06, coat=1)); hair = mat(beard or '#3A2012', .6)
    add(mirror(cap((.05, -.33, .235 if mean else .27), (.25, -.27, .30 if mean else .27), .034, .02)), hair)
    if mean: add(U(mirror(tube([(.02, -.36, -.06), (.16, -.34, -.08), (.28, -.26, -.18)], .06, .02)), ball((.14, .1, .16), (0, -.24, -.34)), k=.03), hair)
    else: add(mirror(tube([(.02, -.37, -.05), (.18, -.34, -.10), (.34, -.24, .02)], .075, .025)), hair)
    add(U(ball((.62, .38, .34), (0, .06, -.86)), mirror(ball(.22, (.46, .04, -.74))), k=.08), mat('#3A4A7A' if badge else '#2A2226', .6)); add(U(torus(.30, .11, (0, 0, -.46), axis='z', rx=10), slab([(-.28, .1), (.28, .1), (0, -.34)], .08, .06, at=(0, -.30, -.58), puff=.1), k=.04), mat(scarf, .4, coat=.3))
    if badge: add(slab(star(5, .17, .075), .04, .03, at=(.36, -.34, -.80), puff=.1), GOLD(.12))
    tilt(3, 12)
def tabanca():
    st = SILVER(.18); add(U(box((.52, .10, .09), .04, (-.42, 0, .42)), box((.22, .09, .05), .03, (.12, 0, .52)), box((.24, .11, .16), .05, (.18, 0, .26)), box((.03, .02, .06), .01, (-.88, 0, .54)), k=.02), st); c = cyl(.20, .20, (.08, 0, .36), axis='x', e=.03)
    for i in range(6): a = i * math.pi / 3; c = D(c, cap((-.2, math.cos(a) * .22, .36 + math.sin(a) * .22), (.3, math.cos(a) * .22, .36 + math.sin(a) * .22), .055), k=.02)
    add(c, mat('#C2CAD6', .12, 1, bottom='#5E6A7E')); add(U(tube([(.30, 0, .30), (.52, 0, -.04), (.66, 0, -.50), (.62, 0, -.74)], .15, .19), k=0), mat('#A8602A', .3, coat=.9, bottom='#5E2A0C')); add(U(tube([(.02, 0, .10), (-.02, 0, -.10), (.14, 0, -.20), (.32, 0, -.10)], .035), cap((.12, 0, .1), (.10, 0, -.06), .03), cap((.38, 0, .46), (.56, 0, .60), .05, .035)), st); add(U(ball(.05, (.54, -.17, -.3)), box((.09, .19, .02), .01, (.62, 0, -.88))), GOLD()); tilt(8, 16, -16)
def sapka():
    x, y, z = P(); u = np.sqrt((x / 1.05) ** 2 + (y / .78) ** 2); z2 = z + .30 - .42 * np.clip(np.abs(x) - .3, 0, 1) ** 1.6; br = np.maximum(np.abs(z2) - .04, (u - 1) * .8) * .8; crown = D(ball((.52, .46, .72), (0, 0, .02)), ball((.16, .7, .24), (0, 0, .80)), k=.16); crown = np.maximum(crown, -.32 - z); add(U(br, crown, k=.06), LEATHER('#B8743A', '#7A3E14')); add(np.maximum(ball((.55, .49, .75), (0, 0, .02)), np.abs(z + .16) - .09), LEATHER('#3A1C0E', '#1E0E06')); add(slab(star(5, .13, .06), .04, .03, at=(0, -.50, -.16), puff=.1), GOLD()); tilt(12, 14)
def cizme():
    add(U(tube([(.20, 0, .72), (.16, 0, .1), (.14, 0, -.52)], .33, .24), ball((.52, .24, .22), (-.24, 0, -.66)), ball((.28, .24, .24), (.14, 0, -.60)), k=.14), LEATHER('#A4521E', '#5A240A')); add(D(cyl(.36, .10, (.20, 0, .80), e=.04), cyl(.27, .3, (.20, 0, .95))), LEATHER('#E0A050', '#B06A20')); add(U(box((.60, .25, .05), .04, (-.18, 0, -.88)), box((.17, .22, .13), .03, (.22, 0, -.98))), mat('#2A140A', .4)); add(U(torus(.245, .035, (.14, 0, -.50), axis='z'), cap((.36, 0, -.52), (.62, 0, -.46), .03), slab(star(8, .16, .08), .02, .015, at=(.70, 0, -.45))), SILVER()); add(slab(star(5, .15, .07), .03, .02, at=(.16, -.31, .42), puff=.1), GOLD()); tilt(6, 14)
def harf(c, a, b):
    def f(): text(c, mat(a, .5, coat=.3, noise=(b, 7)), 'PLAYBILL.TTF' if False else 'ROCKB.TTF', fit=(1.6, 1.6), depth=.14, bevel=.05, rim=mat('#FFE0A8', .5, coat=.2, bottom='#C48A44'), rim_width=.045); tilt(6, 14)
    return f
def tahta():
    for i, x_ in enumerate((-.52, 0, .52)): add(box((.25, .08, .98), .04, (x_, .02 * (i % 2), 0)), mat('#A8642C', .6, noise=('#6A3410', 5)))
    text('WILD', mat('#FFD23B', .2, coat=1, bottom='#FF8A0A'), 'ROCKEB.TTF', fit=(1.5, .5), depth=.1, bevel=.045, at=(0, -.2, 0), rim=mat('#5A1010', .3, coat=.6), rim_width=.05); add(U(*[ball(.05, (x_, -.09, z_)) for x_ in (-.52, 0, .52) for z_ in (.82, -.82)]), SILVER()); tilt(6, 14)
def aranan():
    x, y, z = P(); add(box((.72, .035, .96), .03), mat('#F0D8A0', .8, noise=('#C49A54', 4))); text('ARANIYOR', mat('#4A1E0A', .7), 'ROCKEB.TTF', fit=(1.2, .22), depth=.015, bevel=.004, at=(0, -.06, .72)); text('ÖDÜL', mat('#8A1A10', .7), 'ROCKEB.TTF', fit=(.8, .24), depth=.015, bevel=.004, at=(0, -.06, -.72)); add(box((.50, .02, .48), .02, (0, -.04, .06)), mat('#C08A4A', .8)); dark = mat('#3A1A0C', .7); u = np.sqrt((x / .46) ** 2 + ((z - .22) / .07) ** 2)
    add(U(ball((.42, .05, .06), (0, -.07, .24)), ball((.21, .06, .19), (0, -.07, .33)), ball((.19, .06, .22), (0, -.07, .06)), ball((.36, .06, .18), (0, -.07, -.28)), k=.02), dark); add(ball(.07, (0, -.1, .90)), candy('#E8303A')); tilt(4, 14, -5)
def duello():
    f = lambda s_: U(box((.46, .07, .07), .03, (s_ * -.36, 0, .30)), box((.17, .09, .13), .04, (s_ * .10, 0, .18)), k=.02)
    for s_, col in ((1, '#D42A33'), (-1, '#2A5AD4')):
        y_ = -.12 if s_ > 0 else .12; a = lambda p, q, r1, r2=None: cap((s_ * p[0], y_, p[1]), (s_ * q[0], y_, q[1]), r1, r2)
        add(U(a((.30, -.28), (-.78, .70), .085, .075), a((.34, -.36), (.10, -.10), .15, .13), a((-.70, .74), (-.72, .80), .03)), SILVER(.15)); add(U(a((.36, -.36), (.62, -.88), .13, .17)), mat('#A8602A', .3, coat=.9, bottom='#5E2A0C'))
    add(slab(star(8, .50, .32), .10, .06, at=(0, -.36, 0), puff=.15), mat('#FF3B2A', .2, coat=1, bottom='#B00A10')); add(D(slab(star(8, .60, .39), .08, .05, at=(0, -.33, 0)), slab(star(8, .49, .31), .5, .02, at=(0, -.33, 0))), GOLD()); text('VS', mat('#FFFFFF', .2, coat=1, bottom='#FFD23B'), 'ariblk.ttf', fit=(.58, .36), depth=.07, bevel=.03, at=(0, -.56, 0), shear=.2); tilt(4, 0)
run(dict(s0=lambda: kovboy('#C8904A', '#3A1C0E', scarf='#D42A33', badge=True, beard='#8A5A2A'), s1=lambda: kovboy('#2E2428', '#D42A33', scarf='#2A2A30', mean=True, beard='#1E1210', skin='#D89868'), s2=tabanca, s3=sapka, s4=cizme, s5=harf('A', '#E8402E', '#A8180E'), s6=harf('K', '#3F8FE8', '#1A4EA0'), s7=harf('Q', '#B45AE0', '#6A2298'), s8=harf('J', '#3FBE5A', '#1A7A34'), s9=harf('10', '#FFA02B', '#C8600E'), s10=tahta, s11=aranan, s12=duello), 'g8_')
