import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
import random
setup(256, 40); S = bpy.context.scene
S.render.film_transparent = False; S.render.resolution_x, S.render.resolution_y = 1024, 576
S.render.image_settings.file_format = 'JPEG'; S.render.image_settings.color_mode = 'RGB'; S.render.image_settings.quality = 90
cam = S.camera; cam.data.type = 'PERSP'; cam.data.lens = 30; cam.data.sensor_width = 36
for o in list(bpy.data.objects):
    if o.type == 'LIGHT': bpy.data.objects.remove(o, do_unlink=True)
nt = S.world.node_tree; ramp = next(n for n in nt.nodes if n.type == 'VALTORGB').color_ramp; back = next(n for n in nt.nodes if n.type == 'BACKGROUND')
R = random.Random(4)

def sky(low, mid, high, power=1, at=(.40, .52, .74)):
    for e, c, p in zip(ramp.elements, (low, mid, high), at): e.color = lin(c); e.position = p
    back.inputs[1].default_value = power
def eye(at=(0, -9, 1.6), look=(0, 0, 1.6), lens=30):
    cam.location = at; cam.data.lens = lens; cam.rotation_euler = (Vector(look) - Vector(at)).to_track_quat('-Z', 'Y').to_euler()
def sun(rot=(50, 0, 30), power=3, color='#FFF2D8', angle=6):
    l = bpy.data.lights.new('gunes', 'SUN'); l.energy = power; l.color = lin(color)[:3]; l.angle = math.radians(angle); o = bpy.data.objects.new('gunes', l); S.collection.objects.link(o); o.rotation_euler = [math.radians(a) for a in rot]
def lamp(at, power, color, size=.3):
    l = bpy.data.lights.new('lamba', 'POINT'); l.energy = power; l.color = lin(color)[:3]; l.shadow_soft_size = size; o = bpy.data.objects.new('lamba', l); S.collection.objects.link(o); o.location = at
def put(o, at, s=1, rz=0, rx=0, ry=0):
    o.location = at; o.scale = (s,) * 3 if np.isscalar(s) else s; o.rotation_euler = (math.radians(rx), math.radians(ry), math.radians(rz)); return o
def copy(o, *a, m=None, **k):
    q = bpy.data.objects.new('k', o.data if m is None else o.data.copy()); S.collection.objects.link(q)
    if m is not None: q.data.materials[0] = m
    return put(q, *a, **k)
def plane(m, z=0, size=80, at=(0, 20)):
    me = bpy.data.meshes.new('p'); s = size / 2; me.from_pydata([(-s, -s, 0), (s, -s, 0), (s, s, 0), (-s, s, 0)], [], [(0, 1, 2, 3)]); me.materials.append(m); o = bpy.data.objects.new('p', me); S.collection.objects.link(o); o.location = (at[0], at[1], z); return o
def cloud(m, puffs=7, seed=1):
    r = random.Random(seed); f = ball((1, .5, .35), (0, 0, -.35))
    for i in range(puffs): f = U(f, ball(r.uniform(.28, .5), (r.uniform(-.75, .75), r.uniform(-.2, .2), r.uniform(-.25, .25))), k=.08)
    return add(np.maximum(f, -.55 - Z), m)
def hills(m, y, n, size, z=-1, spread=16, seed=2, tall=.7):
    r = random.Random(seed); b = add(ball(1.2), m); put(b, (0, y, z - 5), 1)
    for i in range(n): s = r.uniform(.7, 1.2) * size; copy(b, ((i + .5) / n * spread * 2 - spread + r.uniform(-1, 1), y + r.uniform(-1, 1), z), (s, s, s * tall))
def flat(c, r=.6, **k): return mat(c, r, **k)
def sides(n, x0, x1, y0, y1, seed=3):
    """Ortası oyun alanı olduğu için eşyalar iki yana dizilir."""
    r = random.Random(seed)
    for i in range(n): s = 1 if i % 2 else -1; yield s * r.uniform(x0, x1), r.uniform(y0, y1), r

def seker():
    sky('#FF9AD5', '#FFC4EC', '#7FB6FF', 1.0, (.40, .54, .80)); sun(power=2.4, color='#FFE8F4'); eye((0, -9, 1.7), (0, 0, 2.1)); plane(flat('#FF9FD0', .5, coat=.3), -.6)
    hills(flat('#FFB3E0', .5, sss=.2), 16, 7, 3.6, -.8, 17); hills(flat('#C9A2FF', .5, sss=.2), 11, 6, 2.2, -.9, 13, 5); hills(flat('#8FE8D8', .45, coat=.3), 6, 5, 1.3, -.8, 9, 8)
    lolly = []
    for a, b in (('#FF4F9A', '#FFFFFF'), ('#4FB8FF', '#FFFFFF'), ('#FFB02B', '#FFF2B0'), ('#8E5BFF', '#FFC9F2')):
        d = cyl(.78, .16, (0, 0, .35), axis='y', e=.12); x, y, z = P((0, 0, .35)); th = np.arctan2(z, x) + np.sqrt(x * x + z * z) * 4.2; s = np.sin(th * 3) * .06; lolly.append((add(I(d, s, k=.005), candy(a)), add(I(d, -s, k=.005), candy(b)), add(cap((0, 0, -1.25), (0, 0, -.35), .07), flat('#FFFFFF'))))
    for x, y, r in sides(16, 4.4, 10, 1, 12):
        l = r.choice(lolly); s = r.uniform(.7, 1.6); tz = r.uniform(-12, 12)
        for q in l: copy(q, (x, y, s * 1.05 - .6), s, ry=tz)
    for l in lolly:
        for q in l: q.location = (0, -50, 0)
    drop = add(D(ball((.8, .8, 1.0), (0, 0, -.5)), box((2, 2, .5), .01, (0, 0, -1.02))), candy('#FF6FA8'))
    for x, y, r in sides(14, 3.4, 8, -2.4, 4, 9): s = r.uniform(.35, .8); copy(drop, (x, y, s * .5 - .6), s, m=candy(r.choice(['#FF6FA8', '#6FE0FF', '#FFD24F', '#B58CFF', '#7BEFA0'])))
    drop.location = (0, -50, 0); c = cloud(flat('#FFFFFF', .9, sss=.3, emit=.25), 9)
    for i, (x, y, z, s) in enumerate([(-9, 15, 6, 2.4), (8, 17, 7, 3), (-3, 22, 8.4, 2.6), (3.5, 14, 5, 1.4), (13, 13, 4.4, 1.8), (-14, 18, 3.8, 2)]): copy(c, (x, y, z), (s * 1.5, s, s), rz=i * 40)
    c.location = (0, -60, 0)

def jole():
    sky('#6A1FB8', '#C86AF0', '#3A2AC8', 1.0, (.36, .52, .82)); sun(power=2.8, color='#FFE8FF'); eye((0, -9, 1.6), (0, 0, 2.0)); plane(candy('#8A3BF0'), -.6)
    hills(flat('#A44BF0', .5, sss=.3, coat=.4), 17, 7, 3.8, -1, 17, 3); hills(flat('#E05AD8', .5, sss=.3, coat=.4), 11, 6, 2.2, -1, 13, 6)
    dome = add(U(D(ball((1.0, 1.0, .9), (0, 0, -.35)), box((2, 2, .5), .01, (0, 0, -.9))), torus(.92, .12, (0, 0, -.36), axis='z'), k=.1), candy('#FF5AC0'))
    for x, y, r in sides(24, 3.4, 11, -1.5, 11, 6): s = r.uniform(.5, 1.5); copy(dome, (x, y, s * .4 - .6), (s, s, s * r.uniform(.9, 1.4)), m=mat(r.choice(['#FF5AC0', '#4FE0FF', '#FFC72B', '#7BEF5A', '#FF6A4A', '#FF8AE0']), .1, coat=1, sss=.4, trans=.15, emit=.12))
    dome.location = (0, -60, 0); b = add(ball(.9), candy('#FFFFFF'))
    for i in range(30): s = R.uniform(.12, .5); copy(b, (R.uniform(-11, 11), R.uniform(3, 14), R.uniform(2.5, 9)), s, m=mat(R.choice(['#FFB0F0', '#B0F0FF', '#FFF0A0', '#C8FFB0']), .05, coat=1, emit=.35))
    b.location = (0, -60, 0)

def tanri():
    sky('#1A1450', '#5A4AC0', '#0C0A38', .9, (.38, .52, .80)); sun((40, 0, 40), 2.4, '#D8D0FF'); eye((0, -9, 1.8), (0, 0, 2.4)); cl = cloud(flat('#A89CF0', .9, sss=.2, emit=.12), 10, 3)
    for i in range(26): s = R.uniform(1.4, 3.2); copy(cl, (R.uniform(-15, 15), R.uniform(0, 16), R.uniform(-2, -.4)), (s * 1.6, s, s * .8), rz=R.uniform(0, 360))
    for i in range(9): s = R.uniform(1.6, 3); copy(cl, (R.uniform(-16, 16), R.uniform(14, 22), R.uniform(7, 11)), (s * 2, s, s * .7), rz=R.uniform(0, 360), m=flat('#4A3EA0', .9, emit=.1))
    cl.location = (0, -60, 0); mar = flat('#F2EEFF', .3, coat=.4); x, y, z = P(); a = np.arctan2(y, x); shaft = add(cyl(.42, 1.1, e=.02) + .03 * np.abs(np.sin(a * 8)), mar); top = add(U(box((.62, .62, .10), .04, (0, 0, .2)), torus(.45, .12, (0, 0, 0), axis='z'), mirror(cyl(.17, .5, (.48, 0, .02), axis='y'))), GOLD())
    for sx in (1, -1):
        for y_, s in ((0, 1.25), (4.5, 1.3), (9, 1.35)): copy(shaft, (sx * (5.6 + y_ * .32), y_, 2.2), (s, s, s * 2.6)); copy(top, (sx * (5.6 + y_ * .32), y_, 5.5), s * 1.1); copy(top, (sx * (5.6 + y_ * .32), y_, -.9), (s * 1.1, s * 1.1, -s))
    shaft.location = top.location = (0, -60, 0); tp = [add(slab([(-1.1, -.2), (1.1, -.2), (0, .35)], .5, .02), GOLD()), add(box((1.05, .5, .08), .02, (0, 0, -.28)), mar)] + [add(cyl(.07, .42, (x_, -.3, -.75)), mar) for x_ in np.linspace(-.85, .85, 6)] + [add(box((1.15, .55, .08), .02, (0, 0, -1.2)), mar)]
    for q in tp: put(q, (0, 15, 5.6), 2.8)
    bolt = add(slab([(.1, 1.2), (-.35, .1), (-.02, .1), (-.2, -1.2), (.42, .28), (.08, .28), (.45, 1.2)], .03, .02), mat('#FFF6C0', .3, emit=9, emit_color='#CFE0FF'))
    put(bolt, (-7.5, 16, 6.4), 2.6, ry=8); copy(bolt, (8.5, 17, 6), 2.4, ry=-14); lamp((-7.5, 13, 5), 1800, '#A8C0FF', 1); lamp((8.5, 13, 5), 1800, '#A8C0FF', 1)

def misir():
    sky('#E8802A', '#FFB04A', '#2A1A5A', .8, (.44, .53, .80)); sun((62, 0, 60), 3.4, '#FFB060'); eye((0, -9, 1.5), (0, 0, 2.2)); sand = flat('#E0A050', .8, noise=('#C47E34', 3)); plane(sand, -.7); hills(sand, 14, 7, 4.5, -2.2, 19, 4, .55); hills(sand, 5, 5, 2.4, -1.9, 11, 7, .5)
    st = flat('#D89A50', .75, noise=('#A86A2C', 6)); py = lambda: add(np.maximum(np.maximum(np.abs(X), np.abs(Y)) * .8 + Z * .62 - .42, -.75 - Z) + .012 * (np.sin(Z * 60) > .3), st)
    p = py(); put(p, (-6, 20, 3.4), 6.5, rz=20); copy(p, (5.5, 25, 3.6), 7.5, rz=30); copy(p, (0, 30, 2.6), 5, rz=10)
    col = add(U(cyl(.36, 1.15, e=.03), torus(.4, .07, (0, 0, -.75), axis='z'), torus(.4, .07, (0, 0, .7), axis='z')), flat('#E8B468', .6, noise=('#B87A38', 5))); band = add(cyl(.385, .16, (0, 0, .35), e=.02), flat('#1F6AD8', .4)); band2 = add(cyl(.385, .10, (0, 0, -.35), e=.02), flat('#D8362A', .4)); cap_ = add(lathe([(.36, -.4), (.42, -.2), (.8, .3), (.78, .4)]), GOLD(.3))
    for sx in (1, -1):
        for y_ in (0, 5): 
            at = lambda z_: (sx * (5.7 + y_ * .35), y_, z_)
            for q, z_ in ((col, 1.8), (band, 1.8), (band2, 1.8)): copy(q, at(z_), (1.7, 1.7, 2.4))
            copy(cap_, at(4.9), 1.5)
    for q in (col, band, band2, cap_): q.location = (0, -60, 0)
    moon = add(ball(1), mat('#FFF0C8', .5, emit=2.5)); put(moon, (9, 40, 12), 2.2)
    for sx in (1, -1): fl = add(U(ball((.22, .22, .3), (0, 0, 0)), cap((0, 0, .1), (.05, 0, .75), .2, .02), k=.1), mat('#FFC04A', .5, emit=7, emit_color='#FF8A1A')); put(fl, (sx * 3.9, .5, .9), .9); put(add(lathe([(.1, -1.2), (.1, -.3), (.4, 0), (.36, .1)]), GOLD(.3)), (sx * 3.9, .5, .55), .9); lamp((sx * 3.9, 0, 1.5), 160, '#FF9A3A')

def gol():
    sky('#BFE8FF', '#DFF4FF', '#3A9CF0', 1.05, (.46, .53, .82)); sun((48, 0, -30), 3.6); eye((0, -9, 1.8), (0, 0, 1.9)); w = mat('#1C86C8', .08, coat=1, noise=('#0F62A8', 1.4)); plane(w, -.7, 160, (0, 60))
    hills(flat('#4FA868', .8, noise=('#2F7A48', 2)), 26, 9, 5, -1.4, 26, 3, .55); hills(flat('#6FC25A', .8, noise=('#3F8E3A', 2)), 18, 5, 2.4, -1.2, 18, 9, .5); c = cloud(flat('#FFFFFF', .9, emit=.3), 9)
    for x, y, z, s in [(-12, 30, 9, 3), (10, 32, 11, 3.6), (0, 38, 13, 3), (18, 30, 6.5, 2.4)]: copy(c, (x, y, z), (s * 1.7, s, s * .9))
    c.location = (0, -60, 0); wood = flat('#A86A38', .7, noise=('#6E4018', 5)); pl = add(box((1.1, .14, .05), .02), wood)
    for i in range(14): copy(pl, (-6.2, -5 + i * .62, -.15), (1.5, 1.9, 1.2), rz=R.uniform(-2, 2))
    post = add(cyl(.12, 1.1), wood)
    for i in range(5): copy(post, (-4.5, -4.6 + i * 1.9, -.2), 1); copy(post, (-7.9, -4.6 + i * 1.9, -.2), 1)
    pl.location = post.location = (0, -60, 0); reed = add(U(*[cap((x_, y_, -1.2), (x_ * 1.6, y_, .5 + R.uniform(0, .6)), .035, .01) for x_, y_ in [(R.uniform(-.5, .5), R.uniform(-.4, .4)) for _ in range(22)]]), flat('#4F9A3A', .7)); tip = add(U(*[cap((x_ * 1.5, 0, .5), (x_ * 1.5, 0, .85), .07) for x_ in (-.4, -.1, .25, .5)]), flat('#7A4A22', .8))
    for x, y, s in [(5.2, -2, 1.5), (6.6, 1, 2), (8.6, 4, 2.4), (4.6, 5, 1.6), (-9.5, 5, 2)]: copy(reed, (x, y, s * .7 - .6), s); copy(tip, (x, y, s * .7 - .6), s)
    reed.location = tip.location = (0, -60, 0); pad = add(D(cyl(.8, .03), slab([(0, 0), (1.4, .4), (1.4, -.4)], 2)) if False else cyl(.8, .03), flat('#5FC24A', .4, coat=.4)); fl = add(U(*[ball((.10, .22, .05), (math.cos(a) * .18, math.sin(a) * .18, .05), rz=math.degrees(a) - 90) for a in np.linspace(0, 6.28, 9)]), flat('#FFB0D8', .4))
    for x, y in [(3, 0), (4.4, 2.6), (2.4, 4), (-2.6, 3.4), (6, 8), (-1, 8)]: copy(pad, (x, y, -.66), .9); copy(fl, (x + .2, y, -.55), 1.1) if x > 2.5 else None
    pad.location = fl.location = (0, -60, 0)

def mahalle():
    sky('#CFEFFF', '#E8F8FF', '#4FAEFF', 1.05, (.46, .53, .82)); sun((50, 0, 30), 3.6); eye((0, -9, 1.7), (0, 0, 2.2)); plane(flat('#7FCB4A', .9, noise=('#5AA82E', 3)), -.7)
    cols = ['#FFB84A', '#FF7A6A', '#6FC8F0', '#C89AF0', '#8FDB7A', '#FFD86A', '#F09AC0']; k = 0
    for x in (-12.5, -8.6, -4.8, -1.1, 2.6, 6.4, 10.2):
        h = R.uniform(1.6, 2.4); y = 10 + abs(x) * -.12; b = add(box((1, 1, 1), .03), flat(cols[k], .6)); put(b, (x, y, h - .7), (1.65, 1.6, h)); r = add(slab([(-1.18, 0), (1.18, 0), (0, .8)], 1.1, .04), flat(['#C8483A', '#8A4AC0', '#3A6AB8'][k % 3], .6)); put(r, (x, y, 2 * h - .72), (1.6, 1.6, 1.7))
        for dx in (-.8, .8): put(add(box((.36, .06, .42), .05), flat('#FFF4D8', .3, emit=.4)), (x + dx, y - 1.62, h * 1.25 - .7), 1.05)
        put(add(box((.32, .06, .7), .05), flat('#7A4A2A', .5)), (x, y - 1.62, -.05), (1, 1, 1)); k += 1
    pk = add(slab([(-.16, -.6), (.16, -.6), (.16, .42), (0, .62), (-.16, .42)], .05, .03), flat('#FFFFFF', .5))
    for i in range(46): copy(pk, (-11.5 + i * .51, 5.2, -.1), 1)
    pk.location = (0, -60, 0); put(add(box((1, .04, .06), .02), flat('#FFFFFF', .5)), (0, 5.3, .1), (12, 1, 1)); tr = add(cap((0, 0, -1.2), (0, 0, .2), .14, .1), flat('#8A5A32', .8)); lf = add(U(ball(.62, (0, 0, .5)), ball(.45, (.45, 0, .3)), ball(.45, (-.45, .1, .32)), ball(.42, (.1, -.2, .9)), k=.08), flat('#4FB03A', .8, noise=('#2F8A2A', 4)))
    for x, y, s in [(-6.4, 2.6, 1.7), (6.6, 2.4, 1.8), (-9.4, 4.4, 2), (9.6, 4.4, 2.1)]: copy(tr, (x, y, s * 1.15 - .7), s); copy(lf, (x, y, s * 1.15 - .7), s)
    tr.location = lf.location = (0, -60, 0); c = cloud(flat('#FFFFFF', .9, emit=.3), 9)
    for x, y, z, s in [(-10, 24, 9, 2.6), (9, 26, 10, 3), (0, 30, 12, 2.4)]: copy(c, (x, y, z), (s * 1.7, s, s))
    c.location = (0, -60, 0); bo = add(U(cap((-.5, 0, 0), (.5, 0, 0), .15), ball(.22, (.58, 0, .16)), ball(.22, (.58, 0, -.16)), ball(.22, (-.58, 0, .16)), ball(.22, (-.58, 0, -.16)), k=.06), flat('#FFF6E0', .4, coat=.4)); put(bo, (-4.6, -1.6, -.4), .7, rz=30, rx=70); copy(bo, (4.8, -1.2, -.4), .7, rz=-40, rx=70)
