# Mobil oyun simgeleri için modelleme takımı: numpy ile imzalı uzaklık alanı -> OpenVDB -> ağ -> Cycles.
import bpy, sys, os, math, numpy as np, openvdb as vdb
from mathutils import Vector, Euler
OUT = sys.argv[sys.argv.index('--') + 1] if '--' in sys.argv else '.'
ONLY = sys.argv[sys.argv.index('--') + 2:] if '--' in sys.argv else []
FONTS = 'C:/Windows/Fonts/'

# ---------- sahne ----------
BASE = 256
def setup(size=256, samples=96):
    global BASE; BASE = size
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene
    s.render.engine = 'CYCLES'
    p = bpy.context.preferences.addons['cycles'].preferences
    p.compute_device_type = 'OPTIX'; p.get_devices()
    for d in p.devices: d.use = d.type == 'OPTIX'
    s.cycles.device = 'GPU'; s.cycles.samples = samples; s.cycles.use_denoising = True; s.cycles.denoiser = 'OPTIX'
    s.cycles.max_bounces = 10; s.cycles.transparent_max_bounces = 12; s.cycles.caustics_reflective = False; s.cycles.caustics_refractive = False
    s.render.film_transparent = True; s.render.resolution_x = s.render.resolution_y = size; s.render.resolution_percentage = 100
    s.render.use_persistent_data = True
    s.view_settings.view_transform = 'Standard'; s.view_settings.look = 'None'
    s.render.image_settings.file_format = 'PNG'; s.render.image_settings.color_mode = 'RGBA'
    c = bpy.data.cameras.new('c'); c.type = 'ORTHO'; c.ortho_scale = 2.3
    co = bpy.data.objects.new('c', c); s.collection.objects.link(co); co.location = (0, -6, 0); co.rotation_euler = (math.pi / 2, 0, 0); s.camera = co
    w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; nt = w.node_tree; nt.nodes.clear()
    # Üstü parlak, altı koyu gökyüzü: parlak yüzeylere stüdyo yansıması verir.
    tc = nt.nodes.new('ShaderNodeTexCoord'); sep = nt.nodes.new('ShaderNodeSeparateXYZ'); ramp = nt.nodes.new('ShaderNodeValToRGB'); mp = nt.nodes.new('ShaderNodeMapRange')
    bg = nt.nodes.new('ShaderNodeBackground'); o = nt.nodes.new('ShaderNodeOutputWorld')
    mp.inputs['From Min'].default_value = -1
    nt.links.new(tc.outputs['Generated'], sep.inputs[0]); nt.links.new(sep.outputs['Z'], mp.inputs['Value']); nt.links.new(mp.outputs[0], ramp.inputs[0])
    nt.links.new(ramp.outputs[0], bg.inputs[0]); nt.links.new(bg.outputs[0], o.inputs[0])
    e = ramp.color_ramp.elements; e[0].position = .12; e[0].color = (.20, .17, .20, 1); e[1].position = .9; e[1].color = (1, 1, 1, 1)
    m = e.new(.5); m.color = (.42, .41, .46, 1); bg.inputs[1].default_value = .75
    area('ana', (-2.4, -4.2, 3.6), 2.2, 330); area('dolgu', (3.2, -4, .6), 3, 90); area('arka', (1.2, 3, 3), 2.4, 260); area('alt', (0, -2.5, -3.4), 3, 45)
    return s

def area(name, at, size, power, color=(1, 1, 1)):
    l = bpy.data.lights.new(name, 'AREA'); l.size = size; l.energy = power; l.color = color
    o = bpy.data.objects.new(name, l); bpy.context.scene.collection.objects.link(o); o.location = at
    o.rotation_euler = (Vector((0, 0, 0)) - Vector(at)).to_track_quat('-Z', 'Y').to_euler(); return o

def clear():
    for o in list(bpy.data.objects):
        if o.type not in ('CAMERA', 'LIGHT'): bpy.data.objects.remove(o, do_unlink=True)
    for coll in (bpy.data.meshes, bpy.data.curves, bpy.data.materials):
        for x in list(coll):
            if x.users == 0: coll.remove(x)

# ---------- malzeme ----------
def lin(h):
    h = h.lstrip('#'); c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c) + (1,)

def mat(color, rough=.28, metal=0, coat=0, sss=0, trans=0, ior=1.45, emit=0, emit_color=None, bottom=None, spec=.5, noise=None, aniso=0):
    m = bpy.data.materials.new('m'); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; I = b.inputs
    I['Base Color'].default_value = lin(color); I['Roughness'].default_value = rough; I['Metallic'].default_value = metal
    I['Coat Weight'].default_value = coat; I['Coat Roughness'].default_value = .05; I['IOR'].default_value = ior
    I['Specular IOR Level'].default_value = spec; I['Transmission Weight'].default_value = trans; I['Anisotropic'].default_value = aniso
    if sss: I['Subsurface Weight'].default_value = sss; I['Subsurface Radius'].default_value = (.35, .2, .15); I['Subsurface Scale'].default_value = .35
    if emit: I['Emission Color'].default_value = lin(emit_color or color); I['Emission Strength'].default_value = emit
    if bottom or noise:                                   # yukarıdan aşağı renk geçişi ya da benek
        r = nt.nodes.new('ShaderNodeValToRGB')
        if bottom:
            tc = nt.nodes.new('ShaderNodeNewGeometry'); sp = nt.nodes.new('ShaderNodeSeparateXYZ'); mp = nt.nodes.new('ShaderNodeMapRange')
            mp.inputs['From Min'].default_value = -.85; mp.inputs['From Max'].default_value = .85
            nt.links.new(tc.outputs['Position'], sp.inputs[0]); nt.links.new(sp.outputs['Z'], mp.inputs['Value']); nt.links.new(mp.outputs[0], r.inputs[0])
            r.color_ramp.elements[0].color = lin(bottom); r.color_ramp.elements[1].color = lin(color)
        else:
            tc = nt.nodes.new('ShaderNodeNewGeometry'); n = nt.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = noise[1]; n.inputs['Detail'].default_value = 6
            nt.links.new(tc.outputs['Position'], n.inputs['Vector']); nt.links.new(n.outputs[0], r.inputs[0])
            r.color_ramp.elements[0].color = lin(noise[0]); r.color_ramp.elements[0].position = noise[2] if len(noise) > 2 else .4; r.color_ramp.elements[1].color = lin(color); r.color_ramp.elements[1].position = noise[3] if len(noise) > 3 else .62
        nt.links.new(r.outputs[0], I['Base Color'])
    return m

GOLD = lambda r=.2: mat('#FFDC5E', r, .92, bottom='#F29A1C', emit=.10, emit_color='#FF9A10')
SILVER = lambda r=.2: mat('#DDE4EE', r, 1, bottom='#8E99AC')
COPPER = lambda r=.25: mat('#F08A4B', r, 1, bottom='#8C3B16')
DARK = lambda: mat('#1B1410', .35, coat=.5)
def candy(c, bottom=None): return mat(c, .16, coat=1, sss=.25, bottom=bottom)
def jelly(c, bottom=None): return mat(c, .08, coat=1, sss=.35, trans=.35, ior=1.35, bottom=bottom)
def gem(c, bottom=None): return mat(c, .02, trans=.55, ior=1.75, coat=1, emit=.28, bottom=bottom)

# ---------- uzaklık alanları ----------
N = int(os.environ.get('KITN', 132)); HALF = 1.32
_g = np.linspace(-HALF, HALF, N, dtype=np.float32)
X, Y, Z = np.meshgrid(_g, _g, _g, indexing='ij')          # X sağ, Y derinlik (eksi: bakana), Z yukarı

def rot(x, y, a): c, s = math.cos(a), math.sin(a); return x * c + y * s, -x * s + y * c
def P(at=(0, 0, 0), ry=0, rx=0, rz=0, s=1.0):
    """Yerel koordinatlar: önce taşı, sonra bakış düzleminde (ry), sonra öne arkaya (rx) ve dikey eksende (rz) döndür."""
    x, y, z = (X - at[0]) / s, (Y - at[1]) / s, (Z - at[2]) / s
    if ry: x, z = rot(x, z, math.radians(ry))
    if rx: y, z = rot(y, z, math.radians(rx))
    if rz: x, y = rot(x, y, math.radians(rz))
    return x, y, z
def ball(r, at=(0, 0, 0), **k):
    x, y, z = P(at, **k)
    if np.isscalar(r): return np.sqrt(x * x + y * y + z * z) - r
    a, b, c = r; q = np.sqrt((x / a) ** 2 + (y / b) ** 2 + (z / c) ** 2) + 1e-6; g = np.sqrt((x / a / a) ** 2 + (y / b / b) ** 2 + (z / c / c) ** 2) + 1e-6
    return q * (q - 1) / g
def box(size, r=.05, at=(0, 0, 0), **k):
    x, y, z = P(at, **k); a = np.abs(x) - size[0] + r; b = np.abs(y) - size[1] + r; c = np.abs(z) - size[2] + r
    return np.sqrt(np.maximum(a, 0) ** 2 + np.maximum(b, 0) ** 2 + np.maximum(c, 0) ** 2) + np.minimum(np.maximum(a, np.maximum(b, c)), 0) - r
def cap(a, b, r1, r2=None):
    r2 = r1 if r2 is None else r2; a = np.array(a, np.float32); b = np.array(b, np.float32); d = b - a
    t = np.clip(((X - a[0]) * d[0] + (Y - a[1]) * d[1] + (Z - a[2]) * d[2]) / max(1e-9, float(d @ d)), 0, 1)
    return np.sqrt((X - a[0] - t * d[0]) ** 2 + (Y - a[1] - t * d[1]) ** 2 + (Z - a[2] - t * d[2]) ** 2) - (r1 + (r2 - r1) * t)
def tube(points, r, r2=None):
    n = len(points) - 1; r2 = r if r2 is None else r2; f = None
    for i in range(n):
        d = cap(points[i], points[i + 1], r + (r2 - r) * i / n, r + (r2 - r) * (i + 1) / n); f = d if f is None else np.minimum(f, d)
    return f
def torus(R, r, at=(0, 0, 0), axis='y', **k):
    x, y, z = P(at, **k)
    if axis == 'y': u, v = np.sqrt(x * x + z * z), y
    elif axis == 'z': u, v = np.sqrt(x * x + y * y), z
    else: u, v = np.sqrt(y * y + z * z), x
    return np.sqrt((u - R) ** 2 + v * v) - r
def cyl(r, h, at=(0, 0, 0), axis='z', e=.03, **k):
    x, y, z = P(at, **k)
    if axis == 'z': u, v = np.sqrt(x * x + y * y), z
    elif axis == 'y': u, v = np.sqrt(x * x + z * z), y
    else: u, v = np.sqrt(y * y + z * z), x
    a = u - r + e; b = np.abs(v) - h + e
    return np.minimum(np.maximum(a, b), 0) + np.sqrt(np.maximum(a, 0) ** 2 + np.maximum(b, 0) ** 2) - e
def lathe(profile, at=(0, 0, 0), **k):
    """Dikey eksende döndürülen kesit: (yarıçap, yükseklik) noktaları aşağıdan yukarı."""
    x, y, z = P(at, **k); u = np.sqrt(x * x + y * y); pts = [(0, profile[0][1])] + list(profile) + [(0, profile[-1][1])]
    return poly2(u, z, pts)
def poly2(x, y, pts):
    p = np.array(pts, np.float32); d = np.full(x.shape, 1e9, np.float32); s = np.ones(x.shape, np.float32); n = len(p)
    for i in range(n):
        a, b = p[i], p[(i + 1) % n]; e = b - a; wx, wy = x - a[0], y - a[1]
        t = np.clip((wx * e[0] + wy * e[1]) / max(1e-12, float(e @ e)), 0, 1); d = np.minimum(d, (wx - e[0] * t) ** 2 + (wy - e[1] * t) ** 2)
        c1 = y >= a[1]; c2 = y < b[1]; c3 = e[0] * wy > e[1] * wx
        s = np.where((c1 & c2 & c3) | (~c1 & ~c2 & ~c3), -s, s)
    return s * np.sqrt(d)
def soften(f, n=14):
    """Şişirilmiş yüzeydeki orta çizgi kırığını yumuşatır."""
    for _ in range(n):
        f = .25 * np.roll(f, 1, 0) + .5 * f + .25 * np.roll(f, -1, 0); f = .25 * np.roll(f, 1, 2) + .5 * f + .25 * np.roll(f, -1, 2)
    return f
def slab(pts, depth=.2, r=.12, at=(0, 0, 0), puff=0, **k):
    """Düzlemdeki çokgeni derinlik verip kenarlarını yuvarlatır; puff göbeğini şişirir."""
    x, y, z = P(at, **k); d2 = poly2(x, z, pts); h = depth + (puff * soften(np.sqrt(np.clip(-d2, 0, None))) if puff else 0)
    a = d2 + r; b = np.abs(y) - h + r
    return np.minimum(np.maximum(a, b), 0) + np.sqrt(np.maximum(a, 0) ** 2 + np.maximum(b, 0) ** 2) - r
def U(*f, k=0):
    r = f[0]
    for g in f[1:]:
        if k: h = np.clip(.5 + .5 * (g - r) / k, 0, 1); r = g + (r - g) * h - k * h * (1 - h)
        else: r = np.minimum(r, g)
    return r
def D(a, b, k=0): return -U(-a, b, k=k)
def I(a, b, k=0): return -U(-a, -b, k=k)
def mirror(f): return np.minimum(f, f[::-1])

# ---------- biçimler ----------
def heart(s=1, n=70):
    t = np.linspace(0, 2 * np.pi, n, endpoint=False); x = 16 * np.sin(t) ** 3; y = 13 * np.cos(t) - 5 * np.cos(2 * t) - 2 * np.cos(3 * t) - np.cos(4 * t)
    return [(a / 17 * s, (b + 2.2) / 17 * s) for a, b in zip(x, y)]
def star(n=5, r1=1, r2=.5, turn=90): return [((r1 if i % 2 == 0 else r2) * math.cos(math.radians(turn + 180 * i / n)), (r1 if i % 2 == 0 else r2) * math.sin(math.radians(turn + 180 * i / n))) for i in range(2 * n)]
def ngon(n, r=1, turn=90): return [(r * math.cos(math.radians(turn + 360 * i / n)), r * math.sin(math.radians(turn + 360 * i / n))) for i in range(n)]
def ring(n, R, start=0): return [(R * math.cos(start + 2 * math.pi * i / n), R * math.sin(start + 2 * math.pi * i / n)) for i in range(n)]
def smooth(pts, n=6):
    """Kapalı noktalardan yumuşak eğri (Catmull-Rom)."""
    p = np.array(pts, float); out = []
    for i in range(len(p)):
        a, b, c, d = p[i - 1], p[i], p[(i + 1) % len(p)], p[(i + 2) % len(p)]
        for j in range(n):
            t = j / n; out.append(tuple(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)))
    return out

# ---------- ağ ----------
def curve(points, n=28):
    """Noktalardan geçen yumuşak eğri (Catmull-Rom); tube'e verilir."""
    c = np.array(points, float); c = np.vstack([2 * c[0] - c[1], c, 2 * c[-1] - c[-2]]); out = []
    for u in np.linspace(0, len(points) - 1, n):
        i = min(int(u), len(points) - 2); t = u - i; a, b, d, e = c[i:i + 4]
        out.append(tuple(.5 * (2 * b + (d - a) * t + (2 * a - 5 * b + 4 * d - e) * t * t + (3 * b - a - 3 * d + e) * t ** 3)))
    return out

def stone(outline, rings, dark, mid, light, at=(0, 0, 0), s=1):
    """Kesme taş: dış çizgiden içeri doğru halkalar (oran, derinlik); dışbükey zarf, her yüz yönüne göre ayrı ton."""
    import bmesh
    bm = bmesh.new(); tw = 0
    for k, (q, y) in enumerate(rings):
        for i, (x_, z_) in enumerate(outline):
            if k % 2: nx, nz = outline[(i + 1) % len(outline)]; x_, z_ = (x_ + nx) / 2, (z_ + nz) / 2
            bm.verts.new((at[0] + x_ * q * s, at[1] + y * s, at[2] + z_ * q * s))
    r = bmesh.ops.convex_hull(bm, input=bm.verts); inner = [e for e in r['geom_interior'] if isinstance(e, bmesh.types.BMVert)]; bmesh.ops.delete(bm, geom=inner, context='VERTS')
    bmesh.ops.dissolve_limit(bm, angle_limit=.03, verts=bm.verts, edges=bm.edges); bm.normal_update()
    me = bpy.data.meshes.new('taş'); tones = [dark, mid, light, '#FFFFFF']
    for c in tones: me.materials.append(mat(c, .04, coat=1, trans=.25, ior=1.8, emit=.35 if c != '#FFFFFF' else .5, emit_color=mid if c == '#FFFFFF' else c))
    for i, f in enumerate(bm.faces):
        n = f.normal; g = n.z * .9 - n.x * .55 + ((i * 7919) % 11 - 5) * .06; f.material_index = 3 if g > .86 else 2 if g > .25 else 1 if g > -.35 else 0; f.smooth = False
    bm.to_mesh(me); bm.free(); o = bpy.data.objects.new('taş', me); bpy.context.scene.collection.objects.link(o); return o

def add(f, material, smooth_=True):
    g = vdb.FloatGrid(background=.1); step = _g[1] - _g[0]
    g.copyFromArray(np.clip(f, -4 * step, 4 * step).astype(np.float32), tolerance=0)
    g.transform = vdb.createLinearTransform(voxelSize=float(step))
    v, q = g.convertToQuads(isovalue=0.0)
    if len(q) == 0: raise RuntimeError('boş biçim')
    v = np.asarray(v) - HALF
    me = bpy.data.meshes.new('a'); me.from_pydata(v.tolist(), [], np.asarray(q)[:, ::-1].tolist()); me.update()
    me.shade_smooth()
    me.materials.append(material); o = bpy.data.objects.new('a', me); bpy.context.scene.collection.objects.link(o); return o

def text(body, material, font='ariblk.ttf', size=1.5, depth=.16, bevel=.045, at=(0, 0, 0), fit=None, tilt=0, rim=None, rim_width=.07, shear=0, spacing=1, grow=0, soft=False):
    objs = []
    f = bpy.data.fonts.load(FONTS + font, check_existing=True)
    def make(m, offset, d, bev, y):
        c = bpy.data.curves.new('t', 'FONT'); c.body = body; c.font = f; c.size = size; c.extrude = d; c.bevel_depth = bev; c.bevel_resolution = 5; c.offset = offset; c.align_x = 'CENTER'; c.align_y = 'CENTER'; c.shear = shear; c.space_character = spacing; c.resolution_u = 16
        o = bpy.data.objects.new('t', c); bpy.context.scene.collection.objects.link(o); c.materials.append(m)
        o.rotation_euler = (math.pi / 2, math.radians(tilt), 0); o.location = (at[0], at[1] + y, at[2]); objs.append(o); return o
    o = make(material, grow, depth, bevel, 0)  # grow < 0: pah payı kadar incelir, Ü ve İ noktaları harfe yapışmaz
    if rim and not soft: make(rim, rim_width, depth * .55, bevel * .8, depth * .8)
    if soft: flat = make(material, 0, 0, 0, 0)            # yumuşak kenar: harfin çizgisinden uzaklık alanı, sivri köşe uzamaz
    bpy.context.view_layer.update()
    # Gerçek kutusuna göre ortala, istenen boya getir.
    lo = Vector((9, 9, 9)); hi = Vector((-9, -9, -9)); e = objs[-1]
    for q in objs[0].bound_box: w = objs[0].matrix_world @ Vector(q); lo = Vector(map(min, lo, w)); hi = Vector(map(max, hi, w))
    c = (lo + hi) / 2; sc = 1
    if fit: sc = min(fit[0] / (hi.x - lo.x), fit[1] / (hi.z - lo.z))
    for q in objs:
        q.location.x = at[0] + (q.location.x - c.x) * sc; q.location.z = at[2] + (q.location.z - c.z) * sc; q.location.y = at[1] + (q.location.y - at[1]) * sc; q.scale = (sc, sc, sc)
    if soft:
        bpy.context.view_layer.update(); e = flat.evaluated_get(bpy.context.evaluated_depsgraph_get()); me = e.to_mesh(); m = flat.matrix_world; v = [m @ q.co for q in me.vertices]; n = {}
        for t in me.polygons:
            for k in t.edge_keys: n[k] = n.get(k, 0) + 1
        seg = [(v[a].x, v[a].z, v[b].x, v[b].z) for (a, b), c in n.items() if c == 1]; e.to_mesh_clear(); bpy.data.objects.remove(flat); objs.pop()
        x, z = X[:, 0, :], Z[:, 0, :]; d = np.full(x.shape, 9., np.float32); inside = np.zeros(x.shape, bool)
        for ax, az, bx, bz in seg:
            dx, dz = bx - ax, bz - az; u = np.clip(((x - ax) * dx + (z - az) * dz) / max(1e-9, dx * dx + dz * dz), 0, 1); d = np.minimum(d, np.hypot(x - ax - u * dx, z - az - u * dz))
            if az != bz: inside ^= ((az > z) != (bz > z)) & (x < ax + (z - az) * dx / dz)
        w = np.where(inside, -d, d)[:, None, :] - rim_width; r = .05; y = np.abs(Y - at[1] - depth * .8 * sc) - depth * .8 * sc
        add(np.sqrt(np.maximum(w + r, 0) ** 2 + np.maximum(y + r, 0) ** 2) + np.minimum(np.maximum(w, y) + r, 0) - r, rim)
    return objs

def tilt(rx=0, rz=0, ry=0, scale=1):
    """Bütün modeli hafifçe çevirir (üçte dört görünüş)."""
    e = bpy.data.objects.new('kök', None); bpy.context.scene.collection.objects.link(e)
    for o in list(bpy.context.scene.collection.objects):
        if o.type in ('MESH', 'FONT') and o.parent is None: o.parent = e
    e.rotation_euler = (math.radians(rx), math.radians(ry), math.radians(rz)); e.scale = (scale,) * 3; return e

def shoot(name, scale=None, size=None, pad=1.07):
    s = bpy.context.scene; cam = s.camera
    if scale is None:                                     # modeli kareye ortala ve sığdır
        bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); lo = [9, 9]; hi = [-9, -9]
        for o in s.objects:
            if o.type not in ('MESH', 'FONT'): continue
            e = o.evaluated_get(dg); me = e.to_mesh(); n = len(me.vertices); a = np.empty(n * 3, np.float32); me.vertices.foreach_get('co', a); a = a.reshape(-1, 3)
            m = np.array(o.matrix_world); w = a @ m[:3, :3].T + m[:3, 3]; e.to_mesh_clear()
            lo = [min(lo[0], w[:, 0].min()), min(lo[1], w[:, 2].min())]; hi = [max(hi[0], w[:, 0].max()), max(hi[1], w[:, 2].max())]
        cam.location.x = (lo[0] + hi[0]) / 2; cam.location.z = (lo[1] + hi[1]) / 2; w, h = hi[0] - lo[0], hi[1] - lo[1]
        rx, ry = size or (1, 1); cam.data.ortho_scale = max(w, h * rx / ry) * pad if rx >= ry else max(h, w * ry / rx) * pad
    else: cam.location.x = cam.location.z = 0; cam.data.ortho_scale = scale
    s.render.resolution_x, s.render.resolution_y = size or (BASE, BASE)
    s.render.filepath = os.path.join(OUT, name + '.png'); bpy.ops.render.render(write_still=True); print('ÇİZİLDİ', name); clear()

def run(jobs, prefix):
    for name, f in jobs.items():
        if ONLY and not any(name == o or name.startswith(o + '*') for o in ONLY): continue
        try: k = f() or {}
        except Exception as e:
            import traceback; traceback.print_exc(); clear(); continue
        shoot(prefix + name, **k)
