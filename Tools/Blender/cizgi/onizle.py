"""Üretilen kişiyi kendi dokularıyla çizer (oyuna girmeden göz kontrolü)."""
import math
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

from alan import linear, rgb


def dress(name, folder, listing):
    for m in listing:
        mat = bpy.data.materials[m['name']]
        nt = mat.node_tree
        nt.nodes.clear()
        L = nt.links.new
        b = nt.nodes.new('ShaderNodeBsdfPrincipled')
        L(b.outputs[0], nt.nodes.new('ShaderNodeOutputMaterial').inputs[0])
        def tex(tag, raw):
            t = nt.nodes.new('ShaderNodeTexImage')
            t.image = bpy.data.images.load(str(Path(folder) / f"{name}_{m['atlas']}{tag}.{'png' if raw else 'jpg'}"), check_existing=True)
            if raw: t.image.colorspace_settings.name = 'Non-Color'
            return t
        c = nt.nodes.new('ShaderNodeMix')
        c.data_type = 'RGBA'
        c.blend_type = 'MULTIPLY'
        c.inputs[0].default_value = 1
        c.inputs[7].default_value = (*linear(rgb(m['color'])), 1)
        L(tex('', False).outputs[0], c.inputs[6])
        L(c.outputs[2], b.inputs['Base Color'])
        n = nt.nodes.new('ShaderNodeNormalMap')
        L(tex('_N', True).outputs[0], n.inputs['Color'])
        L(n.outputs[0], b.inputs['Normal'])
        b.inputs['Roughness'].default_value = 1 - m['smooth']
        b.inputs['Metallic'].default_value = m['metal']


def turn(rig, bone, to):
    bpy.context.view_layer.update()
    p = rig.pose.bones[bone]
    m = rig.matrix_world @ p.matrix
    d = (m.to_3x3() @ Vector((0, 1, 0))).normalized()
    h = m.translation.copy()
    p.matrix = rig.matrix_world.inverted() @ Matrix.Translation(h) @ d.rotation_difference(Vector(to).normalized()).to_matrix().to_4x4() @ Matrix.Translation(-h) @ m
    bpy.context.view_layer.update()


def render(name, rig, meshes, out, views=('yuz', 'boy'), keys=None, samples=40):
    s = bpy.context.scene
    for o in bpy.data.objects:
        if o.type == 'MESH': o.hide_render = o not in meshes
    s.render.engine = 'CYCLES'
    s.cycles.device = 'GPU'
    s.cycles.samples = samples
    s.cycles.use_denoising = True
    s.cycles.denoiser = 'OPTIX'
    s.view_settings.view_transform = 'Standard'
    w = s.world = s.world or bpy.data.worlds.new('w')
    w.use_nodes = True
    pr = bpy.context.preferences.addons['cycles'].preferences
    pr.compute_device_type = 'OPTIX'
    pr.get_devices()
    for d in pr.devices: d.use = d.type == 'OPTIX'
    bg = next((n for n in w.node_tree.nodes if n.type == 'BACKGROUND'), None)
    if not bg:
        bg = w.node_tree.nodes.new('ShaderNodeBackground')
        w.node_tree.links.new(bg.outputs[0], w.node_tree.nodes.new('ShaderNodeOutputWorld').inputs[0])
    bg.inputs[0].default_value = (.16, .15, .15, 1)
    if not bpy.data.objects.get('isik0'):
        for i, (at, size, power, col) in enumerate((((-1.7, -2.6, 2.9), 1.4, 95, (1, .92, .82)), ((2.4, -2., 1.7), 2., 34, (.8, .88, 1)), ((1., 2.2, 2.7), 1.2, 130, (1, .92, .82)), ((-1.8, 1.8, 2.2), 1.2, 50, (.8, .9, 1)))):
            l = bpy.data.lights.new(f'isik{i}', 'AREA')
            l.size, l.energy, l.color = size, power, col
            o = bpy.data.objects.new(f'isik{i}', l)
            s.collection.objects.link(o)
            o.location = at
            o.rotation_euler = (Vector((0, 0, 1.2)) - Vector(at)).to_track_quat('-Z', 'Y').to_euler()
        c = bpy.data.objects.new('Kam', bpy.data.cameras.new('Kam'))
        s.collection.objects.link(c)
        s.camera = c
    for side, x in (('Left', 1), ('Right', -1)):
        turn(rig, side + 'UpperArm', (x * .44, .02, -1))
        turn(rig, side + 'LowerArm', (x * .15, -.32, -1))
        turn(rig, side + 'Hand', (x * .02, -.2, -1))
    face = next(m for m in meshes if m.data.shape_keys)
    for b in face.data.shape_keys.key_blocks[1:]: b.value = (keys or {}).get(b.name, 0)
    head = rig.data.bones['Head'].head_local.z
    spots = dict(yuz=((.62, -1.95, head + .20), (0, -.04, head + .15), 82, (760, 760)), yan=((-1.55, -1.25, head + .22), (0, -.02, head + .14), 82, (620, 760)),
                 boy=((1.2, -4.6, 1.35), (0, 0, .92), 72, (560, 1000)), on=((0, -4.7, 1.2), (0, 0, .92), 72, (560, 1000)), sirt=((-1.2, 4.6, 1.5), (0, 0, .92), 72, (560, 1000)),
                 el=((.95, -1.1, 1.2), (.36, -.12, .80), 85, (620, 620)))
    paths = []
    for v in views:
        at, aim, lens, size = spots[v]
        c = s.camera
        c.location = at
        c.rotation_euler = (Vector(aim) - Vector(at)).to_track_quat('-Z', 'Y').to_euler()
        c.data.lens = lens
        s.render.resolution_x, s.render.resolution_y = size
        s.render.resolution_percentage = 100
        s.render.image_settings.file_format = 'PNG'
        p = str(Path(out) / f'{name}_{v}.png')
        s.render.filepath = p
        bpy.ops.render.render(write_still=True)
        paths.append(p)
    return paths
