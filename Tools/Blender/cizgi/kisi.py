"""Bir çizgi film kişisi: parçaları toplar, sadeleştirir, dokuya işler, kemiğe ve yüz ifadelerine bağlar, FBX yazar."""
import json
import time
from pathlib import Path

import bpy
import numpy as np

from alan import *

SCALE = 1.14
# Kol yönleri oyundaki duruş koduyla aynıdır (SeatedFigure.Arm); uzunluklar kısadır.
UP, FO, HA = (np.array(d) / np.linalg.norm(d) for d in ((.650, -.027, -.760), (.646, -.1435, -.750), (.650, -.130, -.760)))
OMUZ = np.array((.185, 0, 1.070))
DIRSEK = OMUZ + .242 * UP
BILEK = DIRSEK + .225 * FO
# Elin yerel eksenleri: x başparmak yanı, y elin sırtı, z parmakların tersi.
EL = np.array(((-.585, -.640, -.500), (.486, -.770, .416), -HA)).T
EL /= np.linalg.norm(EL, axis=0)
PARMAK = {'Index': (.0395, .077, .10), 'Middle': (.0130, .087, .03), 'Ring': (-.0135, .081, -.04), 'Pinky': (-.0385, .064, -.13)}
AVUC = .080  # bilekten parmak köküne
KEYS = ('Kirp1', 'Kirp2', 'Cene', 'Gulus', 'Uzgun', 'KasYukari', 'KasCatik', 'BakYan', 'BakUst')


def el(p):
    """Elin yerelinden dünyaya."""
    return BILEK + EL @ np.array(p, float)


def finger(name):
    x, l, lean = PARMAK[name]
    return [(x, 0, -AVUC), (x + lean * l * .52, -.0035, -AVUC - l * .52), (x + lean * l, -.0165, -AVUC - l)]


THUMB = [(.036, -.006, -.026), (.067, -.015, -.056), (.080, -.025, -.092)]


def skeleton():
    b = {
        'Hips': ((0, 0, .620), (0, 0, .730), None), 'Spine': ((0, 0, .730), (0, 0, .900), 'Hips'),
        'Chest': ((0, 0, .900), (0, 0, 1.100), 'Spine'), 'Neck': ((0, .002, 1.100), (0, 0, 1.190), 'Chest'),
        'Head': ((0, 0, 1.190), (0, 0, 1.450), 'Neck'),
        'LeftShoulder': ((.035, 0, 1.090), OMUZ, 'Chest'), 'LeftUpperArm': (OMUZ, DIRSEK, 'LeftShoulder'),
        'LeftLowerArm': (DIRSEK, BILEK, 'LeftUpperArm'), 'LeftHand': (BILEK, BILEK + .06 * HA, 'LeftLowerArm'),
        'LeftUpperLeg': ((.092, 0, .625), (.106, -.012, .355), 'Hips'),
        'LeftLowerLeg': ((.106, -.012, .355), (.112, .008, .085), 'LeftUpperLeg'),
        'LeftFoot': ((.112, .008, .085), (.116, -.095, .035), 'LeftLowerLeg'),
        'LeftToes': ((.116, -.095, .035), (.118, -.155, .030), 'LeftFoot')}
    for n in PARMAK:
        a, c, d = (el(p) for p in finger(n))
        b['Left' + n + '1'] = (a, c, 'LeftHand')
        b['Left' + n + '2'] = (c, d, 'Left' + n + '1')
    a, c, d = (el(p) for p in THUMB)
    b['LeftThumb1'] = (a, c, 'LeftHand')
    b['LeftThumb2'] = (c, d, 'LeftThumb1')
    return segments(b)


def surface(name, bump=None):
    """Pişirme malzemesi: ağdaki 'renk' ışıma olarak, kabartma da yüzey yönü olarak okunur."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    b = nt.nodes.new('ShaderNodeBsdfPrincipled')
    nt.links.new(b.outputs[0], nt.nodes.new('ShaderNodeOutputMaterial').inputs[0])
    c = nt.nodes.new('ShaderNodeVertexColor')
    c.layer_name = 'renk'
    nt.links.new(c.outputs[0], b.inputs['Emission Color'])
    b.inputs['Emission Strength'].default_value = 1
    b.inputs['Base Color'].default_value = (0, 0, 0, 1)
    if bump:
        kind, scale, power = bump
        pos = nt.nodes.new('ShaderNodeTexCoord')
        t = nt.nodes.new({'noise': 'ShaderNodeTexNoise', 'cell': 'ShaderNodeTexVoronoi', 'wave': 'ShaderNodeTexWave'}[kind])
        t.inputs['Scale'].default_value = scale
        if kind == 'noise': t.inputs['Detail'].default_value = 3
        if kind == 'cell': t.feature = 'DISTANCE_TO_EDGE'
        u = nt.nodes.new('ShaderNodeBump')
        u.inputs['Strength'].default_value = power
        u.inputs['Distance'].default_value = .0016
        nt.links.new(pos.outputs['Object'], t.inputs['Vector'])
        nt.links.new(t.outputs[0], u.inputs['Height'])
        nt.links.new(u.outputs[0], b.inputs['Normal'])
    return m


def volume(o):
    """İşaretli hacim: yüzeyler dışa bakıyorsa artıdır."""
    me = o.data
    me.calc_loop_triangles()
    v = co(o)
    a, b, c = (v[[t.vertices[i] for t in me.loop_triangles]] - v.mean(0) for i in range(3))
    return float(np.einsum('ij,ij->i', a, np.cross(b, c)).sum())


def clashes(objs, n=1024):
    """Doku haritasında iki yüzeyin birden düştüğü alanın payı."""
    seen, twice = np.zeros((n, n), bool), 0
    for o in objs:
        me = o.data
        uv = np.empty(len(me.loops) * 2, np.float32)
        me.uv_layers[0].uv.foreach_get('vector', uv)
        for t in uv.reshape(-1, 3, 2) * n:
            lo, hi = np.maximum(np.floor(t.min(0)).astype(int), 0), np.minimum(np.ceil(t.max(0)).astype(int), n - 1)
            d = (t[1, 0] - t[0, 0]) * (t[2, 1] - t[0, 1]) - (t[2, 0] - t[0, 0]) * (t[1, 1] - t[0, 1])
            if abs(d) < 1e-6: continue
            X, Y = np.meshgrid(np.arange(lo[0], hi[0] + 1) + .5, np.arange(lo[1], hi[1] + 1) + .5)
            a = ((t[1, 0] - X) * (t[2, 1] - Y) - (t[2, 0] - X) * (t[1, 1] - Y)) / d
            b = ((t[2, 0] - X) * (t[0, 1] - Y) - (t[0, 0] - X) * (t[2, 1] - Y)) / d
            m = (a > .03) & (b > .03) & (a + b < .97)
            part = seen[lo[1]:hi[1] + 1, lo[0]:hi[0] + 1]
            twice += int((part & m).sum())
            part |= m
    return twice / max(1, seen.sum())


class Kisi:
    """key: malzeme adı. Renk verilmeyen parçalar nötr dokulanır, rengi oyundaki malzemeden alır (kıyafet rengi değişebilsin)."""

    def __init__(s, name, colors, factor=1.0):
        s.name, s.colors, s.factor = name, colors, factor
        s.seg = skeleton()
        s.parts = []
        s.t0 = time.time()

    def log(s, *a):
        print('SÜRE', round(time.time() - s.t0, 1), *a, flush=True)

    def add(s, hi, key, tris, weights, color=None, twin=False, head=False, density=1., lo=None, keys=None, bump=None, hide=None):
        n = f'{s.name}_{len(s.parts):02d}_{hi.name}'
        paint(hi, color if color is not None else np.ones(3) * .96)
        hi.data.materials.clear()
        hi.data.materials.append(surface(n, bump))
        if lo is None:
            lo = copy(hi, n + '_lo')
            lighten(lo, tris)
            if hide: prune(lo, hide)
        else:
            m = lo.modifiers.new('t', 'TRIANGULATE')
            apply(lo, m)
        assert volume(lo) > 0, n + ': yüzeyleri içe bakıyor'
        lo.data.materials.clear()
        lo.name = n + '_lo'
        s.log(n, count(hi), '->', count(lo))
        s.parts.append(dict(hi=hi, lo=lo, key=key, weights=weights, twin=twin, head=head, density=density, keys=keys))
        return lo

    # ---------- doku ----------
    def unwrap(s, parts, size):
        for p in parts:
            bpy.ops.object.select_all(action='DESELECT')
            o = p['lo']
            for l in list(o.data.uv_layers): o.data.uv_layers.remove(l)
            o.data.uv_layers.new(name='UVMap')
            o.select_set(True)
            bpy.context.view_layer.objects.active = o
            bpy.ops.object.mode_set(mode='EDIT')
            bpy.ops.mesh.select_all(action='SELECT')
            bpy.ops.uv.smart_project(angle_limit=1.25, island_margin=.004, area_weight=.4, correct_aspect=False, scale_to_bounds=False)
            bpy.ops.object.mode_set(mode='OBJECT')
        s.pick(parts)
        bpy.ops.object.mode_set(mode='EDIT')
        bpy.ops.mesh.select_all(action='SELECT')
        bpy.ops.uv.select_all(action='SELECT')
        bpy.ops.uv.average_islands_scale()
        bpy.ops.object.mode_set(mode='OBJECT')
        for p in parts:
            if p['density'] == 1: continue
            l = p['lo'].data.uv_layers[0].uv
            a = np.empty(len(l) * 2, np.float32)
            l.foreach_get('vector', a)
            l.foreach_set('vector', a * p['density'])
        bpy.ops.object.mode_set(mode='EDIT')
        bpy.ops.mesh.select_all(action='SELECT')
        bpy.ops.uv.select_all(action='SELECT')
        bpy.ops.uv.pack_islands(rotate=True, scale=True, margin_method='SCALED', margin=6 / size, shape_method='CONVEX')
        bpy.ops.object.mode_set(mode='OBJECT')
        clash = clashes([p['lo'] for p in parts])
        s.log('doku çakışması', round(clash * 100, 2), '%')
        assert clash < .006, 'doku adaları üst üste biniyor'

    def pick(s, parts, field='lo'):
        bpy.ops.object.select_all(action='DESELECT')
        for p in parts: p[field].select_set(True)
        bpy.context.view_layer.objects.active = parts[0][field]

    def bake(s, parts, label, size, ao=.55):
        sc = bpy.context.scene
        sc.render.engine = 'CYCLES'
        pr = bpy.context.preferences.addons['cycles'].preferences
        pr.compute_device_type = 'OPTIX'
        pr.get_devices()
        for d in pr.devices: d.use = d.type == 'OPTIX'
        sc.cycles.device = 'GPU'
        sc.cycles.use_denoising = False
        target = bpy.data.materials.new('hedef')
        target.use_nodes = True
        node = target.node_tree.nodes.new('ShaderNodeTexImage')
        target.node_tree.nodes.active = node
        imgs = {}
        for k in ('renk', 'yon', 'golge'):
            i = bpy.data.images.new(f'{s.name}_{label}_{k}', size, size, alpha=False, float_buffer=True)
            i.colorspace_settings.name = 'Non-Color' if k != 'renk' else 'Linear Rec.709'
            i.generated_color = (.5, .5, 1, 1) if k == 'yon' else (0, 0, 0, 1) if k == 'renk' else (1, 1, 1, 1)
            imgs[k] = i
        for p in s.parts:
            p['lo'].data.materials.clear()
            p['lo'].data.materials.append(target)
        # Parçalar birbirinden uzağa taşınıp birleştirilir: hepsi tek seferde pişer, ışınlar komşu parçaya çarpmaz.
        for o in bpy.data.objects: o.hide_render = True
        far = {}
        for f in ('hi', 'lo'):
            c = []
            for i, p in enumerate(parts):
                q = copy(p[f], f'{label}_{f}_{i}')
                setco(q, co(q) + np.array((i % 6 * 1.5, i // 6 * 1.5, 0), np.float32))
                q.hide_render = False
                c.append(q)
            bpy.ops.object.select_all(action='DESELECT')
            for q in c: q.select_set(True)
            bpy.context.view_layer.objects.active = c[0]
            bpy.ops.object.join()
            far[f] = c[0]
        for kind, img in (('EMIT', 'renk'), ('NORMAL', 'yon')):
            node.image = imgs[img]
            sc.cycles.samples = 1 if kind == 'NORMAL' else 4
            bpy.ops.object.select_all(action='DESELECT')
            for q in far.values(): q.select_set(True)
            bpy.context.view_layer.objects.active = far['lo']
            bpy.ops.object.bake(type=kind, use_selected_to_active=True, cage_extrusion=.0035, max_ray_distance=.012, margin=5, use_clear=False)
        for q in far.values(): bpy.data.objects.remove(q, do_unlink=True)
        # Gölge: bütün parçalar yerindeyken köşe bucak karartması.
        node.image = imgs['golge']
        sc.cycles.samples = 64
        w = sc.world or bpy.data.worlds.new('w')
        sc.world = w
        w.light_settings.distance = .16
        # Kol gövdeyi, gövde kolu karartmaz: kol oynayınca omuzda koyu iz kalmasın.
        arm = lambda n: any(k in n for k in ('_kol', '_manset', '_serit', '_el_', '_el.'))
        for side in (True, False):
            who = [p for p in parts if arm(p['lo'].name) == side]
            if not who: continue
            for o in bpy.data.objects: o.hide_render = not (o.name.endswith(('_lo', '_ayna')) and arm(o.name) == side)
            s.pick(who)
            bpy.ops.object.bake(type='AO', use_selected_to_active=False, margin=5, use_clear=False)
        a = {k: np.array(i.pixels[:], np.float32).reshape(size, size, 4)[..., :3] for k, i in imgs.items()}
        shade = np.clip((a['golge'][..., :1] - .12) / .80, 0, 1)
        warm = np.array((.16, .05, .03))  # gölge ılık olsun
        c = srgb(a['renk']) * (1 - ao * (1 - shade) * (1 - warm))
        return c, a['yon']

    def write(s, out, label, c, n):
        d = out / (s.name + '.fbm')
        d.mkdir(parents=True, exist_ok=True)
        for tag, a in (('', c), ('_N', n)):
            if tag:  # yön dokusu yarı boyda: gözle fark edilmez, dosya dörtte bire iner
                a = a[:a.shape[0] // 2 * 2].reshape(a.shape[0] // 2, 2, a.shape[1] // 2, 2, 3).mean((1, 3))
            size = a.shape[0]
            i = bpy.data.images.new(f'{s.name}_{label}{tag}', size, size, alpha=False)
            i.colorspace_settings.name = 'sRGB' if not tag else 'Non-Color'
            i.pixels.foreach_set(np.concatenate([np.clip(a, 0, 1), np.ones((size, size, 1))], 2).astype(np.float32).ravel())
            i.file_format = 'PNG' if tag else 'JPEG'
            i.filepath_raw = str(d / f"{s.name}_{label}{tag}.{'png' if tag else 'jpg'}")
            i.save(quality=93)

    # ---------- birleştirme ----------
    def finish(s, out, size=(2048, 2048), textures=True):
        """Dokuları pişirir, iki ağı (yüz ve gövde) kurar, FBX ve malzeme listesini yazar."""
        out = Path(out) / s.name
        twins = []
        for p in s.parts:  # aynalanan parçalar gölge için yerinde dursun
            if p['twin']: twins.append((p, flip(p['lo'], p['lo'].name + '_ayna')))
        groups = [('Bas', [p for p in s.parts if p['head']], size[0]), ('Govde', [p for p in s.parts if not p['head']], size[1])]
        for label, parts, px in groups:
            s.unwrap(parts, px)
            s.log('açıldı', label)
        baked = {}
        for label, parts, px in groups:
            if not textures:  # yalnız biçim değişti: yontma ve doku açılımı hep aynı çıkar, eski dokular geçerlidir
                assert (out / f'{s.name}.fbm' / f'{s.name}_{label}.jpg').exists(), 'eski doku yok'
                continue
            baked[label] = s.bake(parts, label, px)
            s.log('pişti', label)
        for _, t in twins: bpy.data.objects.remove(t, do_unlink=True)
        for label, (c, n) in baked.items(): s.write(out, label, c, n)

        k = SCALE * s.factor
        rig = armature(s.name, s.seg, k)
        mats = {}
        meshes = []
        for label, parts, _ in groups:
            objs = []
            deltas = []
            for p in parts:
                for o, side in ((p['lo'], 'Left'),) + (((flip(p['lo'], p['lo'].name + '_sag'), 'Right'),) if p['twin'] else ()):
                    v = co(o)
                    src = v * np.array([-1, 1, 1]) if side == 'Right' else v
                    w = p['weights'](src) if callable(p['weights']) else {p['weights']: np.ones(len(v))}
                    if side == 'Right': w = {('Right' + b[4:] if b.startswith('Left') else b): x for b, x in w.items()}
                    give(o, w)
                    d = p['keys'](src) if callable(p['keys']) else p['keys'] or {}
                    if side == 'Right': d = {a: x * np.array([-1, 1, 1]) if a != 'BakYan' else x for a, x in d.items()}
                    deltas.append(d)
                    if p['key'] not in mats:
                        m = bpy.data.materials.new(f"{s.name}_{p['key']}")
                        m.use_nodes = True
                        mats[p['key']] = m
                    o.data.materials.clear()
                    o.data.materials.append(mats[p['key']])
                    objs.append(o)
            o = s.join(objs, deltas, s.name + ('_Portrait' if label == 'Bas' else '_Clothed'), label == 'Bas', k)
            o.parent = rig
            o.modifiers.new('Skin', 'ARMATURE').object = rig
            meshes.append(o)
        s.export(out, rig, meshes)
        listing = []
        for key in mats:
            c = s.colors.get(key, {})
            listing.append(dict(name=f'{s.name}_{key}', atlas=next(l for l, ps, _ in groups if any(p['key'] == key for p in ps)),
                                color=c.get('color', 'ffffff'), smooth=c.get('smooth', .25), metal=c.get('metal', 0)))
        (out / (s.name + '.json')).write_text(json.dumps(dict(materials=listing), ensure_ascii=False, indent=1), 'utf8')
        tris = [count(o) for o in meshes]
        bytes_ = sum(p.stat().st_size for p in out.rglob('*') if p.is_file() and p.suffix != '.meta')
        print('KİŞİ', s.name, 'üçgen', tris, sum(tris), 'boy', round(max(co(o)[:, 2].max() for o in meshes), 3), 'MB', round(bytes_ / 1e6, 1), flush=True)
        assert sum(tris) < 32000 and bytes_ < 16e6
        return rig, meshes

    def join(s, objs, deltas, name, face, k):
        """Parçaları tek ağda toplar; ifadeleri biçim anahtarı olarak ekler."""
        sizes = [len(o.data.vertices) for o in objs]
        for i, o in enumerate(objs):
            a = o.data.attributes.new('sira', 'INT', 'POINT')
            a.data.foreach_set('value', np.arange(sizes[i], dtype=np.int32) + i * 1000000)
        bpy.ops.object.select_all(action='DESELECT')
        for o in objs: o.select_set(True)
        bpy.context.view_layer.objects.active = objs[0]
        bpy.ops.object.join()
        o = objs[0]
        o.name = o.data.name = name
        tag = np.empty(len(o.data.vertices), np.int32)
        o.data.attributes['sira'].data.foreach_get('value', tag)
        o.data.attributes.remove(o.data.attributes['sira'])
        for c in list(o.data.color_attributes): o.data.color_attributes.remove(c)
        v = co(o) * k
        setco(o, v)
        o.data.shade_smooth()
        if face:
            o.shape_key_add(name='Basis', from_mix=False)
            piece, idx = tag // 1000000, tag % 1000000
            for key in KEYS:
                d = np.zeros_like(v)
                for i in range(len(deltas)):
                    if key in deltas[i]:
                        m = piece == i
                        d[m] = deltas[i][key][idx[m]]
                b = o.shape_key_add(name=key, from_mix=False)
                b.value = 0  # Blender 5 yeni şekli tam açık başlatır; FBX de öyle yazar
                b.data.foreach_set('co', (v + d * k).astype(np.float32).ravel())
        return o

    def export(s, out, rig, meshes):
        bpy.ops.object.select_all(action='DESELECT')
        for o in [rig, *meshes]: o.select_set(True)
        bpy.context.view_layer.objects.active = rig
        out.mkdir(parents=True, exist_ok=True)
        bpy.ops.export_scene.fbx(filepath=str(out / (s.name + '.fbx')), use_selection=True, object_types={'MESH', 'ARMATURE'},
                                 axis_forward='-Z', axis_up='Y', apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                                 add_leaf_bones=False, bake_anim=False, path_mode='STRIP', use_mesh_modifiers=False, use_triangles=True)
