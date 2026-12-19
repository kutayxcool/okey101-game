"""Run in Blender 5.2. See README.md for command line and output layout."""
import argparse
import importlib
import json
import sys
from pathlib import Path

import addon_utils
import bpy
import numpy as np
from mathutils import Vector

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).parent))
from tailoring import tailor

PROFILES = {
    # age, weight, muscle, height, proportions, skin, clothes, tint, hair
    'Amca': (.79, .69, .47, .46, .46, 'middleage_caucasian_male',
             'male_worksuit01', '423939', None),
    'Emekli': (.89, .94, .22, .42, .42, 'old_caucasian_male',
               'toigo_male_suit_3', '384659', 'short03'),
    'Genc': (.48, .33, .53, .57, .58, 'young_caucasian_male',
             'male_casualsuit04', '154740', 'short02'),
    'Abi': (.64, .72, .73, .50, .45, 'middleage_caucasian_male',
            'male_casualsuit01', '302420', None)
}
# Türetilmiş karakterler (tailoring.VARIANTS) MPFB yolunda tabanlarının profilini kullanır.
from tailoring import VARIANTS
for _name, (_base, _colors, _shape) in VARIANTS.items():
    PROFILES[_name] = PROFILES[_base]


def linear(rgb):
    return np.array([(int(rgb[i:i+2], 16) / 255.) ** 2.2 for i in (0, 2, 4)])


class Palette:
    def __init__(self, name, out):
        self.name = name
        self.overrides = VARIANTS.get(name, (None, {}, {}))[1]
        self.out = out
        self.materials = {}
        self.rng = np.random.default_rng(35)

    def __call__(self, label, rgb, rough=.65, weave='', image=None, alpha=False):
        if label in self.materials:
            return self.materials[label]
        rgb = self.overrides.get(label, rgb)
        tag = self.name + '_' + label
        mat = bpy.data.materials.new(tag)
        self.materials[label] = mat
        mat.use_nodes = True
        nt = mat.node_tree
        bs = next((n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'), None) or nt.nodes.new('ShaderNodeBsdfPrincipled')
        bs.inputs['Roughness'].default_value = rough
        base = linear(rgb)
        bs.inputs['Base Color'].default_value = (*base, 1.)
        mat.diffuse_color = (*base, 1.)
        if weave or image:
            if image:
                w, h = image.size
                limit = {'Skin': 1024, 'Outfit': 768, 'Hair': 512}.get(label,256)
                factor = min(1., limit / max(w, h))
                if factor < 1:
                    image.scale(round(w*factor), round(h*factor))
                w, h = image.size
                px = np.empty(w*h*4, dtype='f')
                image.pixels.foreach_get(px)
                px = px.reshape(h, w, 4)
                if weave == 'tint':
                    lum = px[:, :, :3].mean(2)
                    px[:, :, :3] = (lum / max(.03, lum.mean()))[:, :, None] * base
                elif weave == 'warm':
                    px[:, :, :3] *= [1.06, .89, .75]
            else:
                w = h = 256
                px = np.ones((h, w, 4), dtype='f')
                y, x = np.mgrid[:h, :w]
                noise = self.rng.normal(0, 1, (h, w))
                t = 1 + noise * .065
                if weave == 'cloth':
                    t += .10*np.cos((x+y)*np.pi/2) + .06*np.cos(x*np.pi)
                if weave == 'check':
                    t += .16*np.cos((x+y)*np.pi/2) - .32*((x%32 < 3) | (y%32 < 3))
                if weave == 'skin':
                    t += .032*np.sin(x*.18)*np.cos(y*.14)
                if weave == 'stubble':
                    # The head UV seam runs down the centre of the face.
                    side = np.minimum(x,w-x)/w
                    lip = np.exp(-(side/.065)**4-((y/h-.205)/.076)**4)
                    jaw = np.clip((.24 + .88*side - y/h)*15,0,1)
                    mask = jaw*(1-lip)*np.clip((.31-side)*12,0,1)
                    t -= (.21+.52*(noise < -.68))*mask
                px[:, :, :3] = t[:, :, None] * base
            im = bpy.data.images.new(tag, width=w, height=h, alpha=alpha, float_buffer=True)
            im.pixels.foreach_set(np.clip(px, 0, 1).ravel())
            path = self.out / (tag + '.png')
            im.file_format = 'PNG'
            im.filepath_raw = str(path)
            im.save()
            bpy.data.images.remove(im)
            tex = nt.nodes.new('ShaderNodeTexImage')
            tex.image = bpy.data.images.load(str(path))
            tex.location = (-580, 300)
            bs.inputs['Base Color'].default_value = (1.,1.,1.,1.)
            nt.links.new(tex.outputs['Color'], bs.inputs['Base Color'])
            if alpha:
                nt.links.new(tex.outputs['Alpha'], bs.inputs['Alpha'])
                mat.surface_render_method = 'DITHERED'
        return mat


def select(objects):
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objects:
        obj.hide_set(False)
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]


def clean():
    if bpy.context.object and bpy.context.object.mode != 'OBJECT':
        bpy.ops.object.mode_set(mode='OBJECT')
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    bpy.data.orphans_purge(do_recursive=True)


def studio(out, name, height, render):
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE'
    scene.eevee.taa_render_samples = 12
    scene.render.resolution_x = 960
    scene.render.resolution_y = 1120
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_depth = '8'
    scene.render.film_transparent = False
    scene.render.filepath = str(out / ('preview_' + name + '.png'))
    scene.world = bpy.data.worlds.new('Studio')
    scene.world.use_nodes = True
    nodes = scene.world.node_tree.nodes
    bg = next((n for n in nodes if n.type == 'BACKGROUND'), None)
    if bg is None:
        bg = nodes.new('ShaderNodeBackground')
        out_node = next((n for n in nodes if n.type == 'OUTPUT_WORLD'), None) or nodes.new('ShaderNodeOutputWorld')
        scene.world.node_tree.links.new(bg.outputs[0], out_node.inputs['Surface'])
    bg.inputs[0].default_value = (.24, .29, .34, 1)
    scene.view_settings.view_transform = 'AgX'
    scene.view_settings.look = 'AgX - Medium High Contrast'
    def aim(obj, z):
        obj.rotation_euler = (Vector((0, 0, z)) - obj.location).to_track_quat('-Z','Y').to_euler()
    bpy.ops.object.camera_add(location=(0, -5.5, height*.91))
    cam = scene.camera = bpy.context.object
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = max(height*1.10, 2.06)
    aim(cam, height*.5)
    for pos, energy, color, size in [
            ((-2, -2.4, 3.4), 220, (1, .85, .68), 2.1),
            ((2, -2, 2), 110, (.76, .86, 1), 1.9),
            ((.9, 1.2, 2.9), 285, (1, .86, .66), 1.4)]:
        bpy.ops.object.light_add(type='AREA', location=pos)
        light = bpy.context.object
        light.data.energy, light.data.color, light.data.size = energy, color, size
        aim(light, height*.67)
    bpy.ops.mesh.primitive_plane_add(size=50, location=(0,0,-.002))
    floor = bpy.context.object
    floor.name = 'Studio floor'
    m = bpy.data.materials.new('Slate')
    m.diffuse_color = (.14,.18,.21,1)
    floor.data.materials.append(m)
    if render:
        bpy.ops.render.render(write_still=True)


def triangles(parts):
    return sum(len(o.data.loop_triangles) for o in parts)


def produce(args, name, mpfb):
    clean()
    out = args.repo / 'Tools/Blender/out'
    dest = args.repo / 'Assets/ThirdParty/Characters' / name
    for directory in (out, dest):
        directory.mkdir(parents=True, exist_ok=True)
    palette = Palette(name, out)
    scene = bpy.context.scene
    scene.unit_settings.system = 'METRIC'
    scene.unit_settings.scale_length = 1.
    scene.frame_set(1)
    if mpfb:
        rig, meshes = dressed_mpfb(name, palette, *mpfb)
    else:
        rig, meshes = tailor(name, palette)
    bpy.context.view_layer.update()
    z = [(o.matrix_world @ v.co).z for o in meshes for v in o.data.vertices]
    height = max(z)-min(z)
    rig.location.z -= min(z)
    bpy.context.view_layer.update()
    assert 1.35 < height < 2.25, height
    count = triangles(meshes)
    assert 0 < count < (30000 if mpfb else 25000), count
    for o in meshes:
        assert not o.data.shape_keys and o.find_armature() == rig, o.name
        valid = {g.index for g in o.vertex_groups if g.name in rig.data.bones}
        assert all(any(g.group in valid and g.weight > 0 for g in v.groups)
                   for v in o.data.vertices), o.name
    select([rig] + meshes)
    fbx = dest / (name+'.fbx')
    bpy.ops.export_scene.fbx(filepath=str(fbx), use_selection=True,
        object_types={'MESH','ARMATURE'}, axis_forward='-Z', axis_up='Y',
        apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', add_leaf_bones=False,
        bake_anim=False, path_mode='COPY', use_mesh_modifiers=False, use_triangles=True)
    for mat in {mat for o in meshes for mat in o.data.materials}:
        for n in mat.node_tree.nodes:
            if n.type == 'TEX_IMAGE':
                path = dest / (name+'.fbm') / Path(n.image.filepath).name
                assert path.exists(), path
                n.image.filepath = str(path)
    size = sum(p.stat().st_size for p in dest.rglob('*') if p.is_file())
    assert size < (15000000 if mpfb else 5000000), size
    report = dict(name=name, source='MPFB2' if mpfb else 'procedural',
                  triangles=count, height=round(height,3), bones=len(rig.data.bones),
                  fbx_bytes=fbx.stat().st_size, total_bytes=size)
    print('EXPORT', report, flush=True)
    studio(out, name, height, not args.no_render)
    select([rig])
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(out/(name+'.blend')), relative_remap=True)
    (out/(name+'.json')).write_text(json.dumps(report, indent=2))
    if not args.no_render:
        assert (out/('preview_'+name+'.png')).stat().st_size > 5000

def find_asset(data, folder, choices, extensions=('.mhclo',)):
    def key(s):
        return ''.join(c for c in s.lower() if c.isalnum())
    paths = sorted(p for p in (data/folder).rglob('*') if p.suffix.lower() in extensions)
    for choice in choices:
        for exact in (True,False):
            for p in paths:
                if (key(choice) == key(p.stem) if exact else
                        key(choice) in key(p.stem) or key(choice) == key(p.parent.name)):
                    return p
    raise FileNotFoundError(f'{folder}: {choices} in {data}')


def diffuse(source, obj):
    # Read the asset's own diffuse map before replacing any MakeSkin nodes.
    def field(path,key):
        for line in path.read_text(encoding='utf-8-sig',errors='replace').splitlines():
            parts = line.split(maxsplit=1)
            if len(parts)==2 and parts[0].lower()==key:
                return path.parent / parts[1].strip()
    material = source if source.suffix == '.mhmat' else field(source,'material')
    if material and material.is_file():
        path = field(material,'diffusetexture')
        if path and path.is_file():
            return bpy.data.images.load(str(path),check_existing=False)
    for m in obj.data.materials:
        if m and m.node_tree:
            for n in m.node_tree.nodes:
                if n.type=='TEX_IMAGE' and n.image and n.image.colorspace_settings.name=='sRGB':
                    return n.image.copy()


def freeze(obj, rig):
    # Capture the evaluated rest mesh with masks and macro shape keys baked in.
    # Object vertex-group indices must survive replacing the mesh datablock.
    for mod in obj.modifiers:
        if mod.type in {'SUBSURF','ARMATURE'}:
            mod.show_viewport = False
    graph = bpy.context.evaluated_depsgraph_get()
    graph.update()
    world = obj.matrix_world.copy()
    data = bpy.data.meshes.new_from_object(obj.evaluated_get(graph),
                                           preserve_all_data_layers=True, depsgraph=graph)
    obj.modifiers.clear()
    obj.data = data
    obj.parent = rig
    obj.matrix_world = world
    obj.modifiers.new('Skin','ARMATURE').object = rig
    obj.hide_render = False
    obj.hide_set(False)


def bind(obj, rig, rigid=None):
    from mathutils.kdtree import KDTree
    usable = {b.name for b in rig.data.bones if b.use_deform}
    for g in list(obj.vertex_groups)[::-1]:
        if rigid or g.name not in usable:
            obj.vertex_groups.remove(g)
    if rigid:
        obj.vertex_groups.new(name=rigid).add(range(len(obj.data.vertices)),1.,'REPLACE')
        return
    tree = KDTree(len(obj.data.vertices))
    orphan = []
    for v in obj.data.vertices:
        if any(g.weight>0 for g in v.groups):
            tree.insert(v.co,v.index)
        else:
            orphan.append(v.index)
    if len(orphan)==len(obj.data.vertices):
        raise RuntimeError('Missing MPFB skin weights on '+obj.name)
    tree.balance()
    for index in orphan:
        _,i,_ = tree.find(obj.data.vertices[index].co)
        for g in obj.data.vertices[i].groups:
            obj.vertex_groups[g.group].add([index],g.weight,'REPLACE')
    select([obj])
    bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL',limit=4)
    bpy.ops.object.vertex_group_normalize_all(lock_active=False)


def dressed_mpfb(name,pal,data,human,target):
    from tailoring import Mesh, moustache
    age,weight,muscle,height,prop,skin,outfit,tint,hair = PROFILES[name]
    macro = target.get_default_macro_info_dict()
    macro.update(gender=1.,age=age,weight=weight,muscle=muscle,height=height,
                 proportions=prop,race=dict(caucasian=.87,asian=.09,african=.04))
    base = human.create_human(scale=.1,feet_on_ground=True,macro_detail_dict=macro)
    try:
        rig = human.add_builtin_rig(base,'game_engine')
    except FileNotFoundError:
        rig = human.add_builtin_rig(base,'default')
    rig.name = name
    head = next(b.name for b in rig.data.bones if b.name.lower().split(':')[-1]=='head')
    parts = {}
    sources = {}
    def add(label,folder,*choices):
        proxy = folder=='proxymeshes'
        path = find_asset(data,folder,choices,('.proxy','.mhclo') if proxy else ('.mhclo',))
        print(label,path,flush=True)
        sources[label] = path
        obj = human.add_mhclo_asset(str(path),base,asset_type=folder.capitalize(),
              subdiv_levels=0,material_type='NONE' if proxy else 'MAKESKIN',
              import_subrig=False,set_up_rigging=True,interpolate_weights=True)
        parts[label] = obj
        return obj
    body = add('Skin','proxymeshes','male_generic','proxy741')
    sources['Skin'] = find_asset(data,'skins',[skin],('.mhmat',))
    human.set_character_skin(str(sources['Skin']),base,bodyproxy=body,skin_type='MAKESKIN')
    eyes = add('Eyes','eyes','low-poly','lowpoly','high-poly','')
    add('Brows','eyebrows','eyebrow007','eyebrow002','')
    add('Lashes','eyelashes','eyelashes01','')
    if hair:
        add('Hair','hair',hair,'short01')
    add('Outfit','clothes',outfit,'male_elegantsuit01' if name=='Emekli' else 'male_casualsuit02')
    add('Shoes','clothes','shoes02' if name=='Genc' else 'shoes01','shoes03')
    if name=='Amca':
        add('Cap','clothes','jujube_newsboy_cap')
    if name=='Emekli':
        add('Glasses','clothes','kwnet_at_optical_glasses','frankyaye_glasses_library_male')
    bpy.context.view_layer.update()
    for label,obj in parts.items():
        img = diffuse(sources[label],obj)
        if not img and label in {'Skin','Eyes','Brows'}:
            raise RuntimeError('Missing diffuse for '+str(sources[label]))
        freeze(obj,rig)
        obj.name = name+'_'+label
        rgb = {'Skin':'cf936f','Outfit':tint,'Hair':'b6b3ac' if name=='Emekli' else '2c211d',
               'Brows':'79736b' if name=='Emekli' else '352622','Lashes':'2c211d',
               'Glasses':'322921','Shoes':'362820','Cap':'51423a'}.get(label,'ffffff')
        style = {'Skin':'warm','Outfit':'tint','Hair':'tint','Brows':'tint'}.get(label,'')
        alpha = label in {'Eyes','Hair','Brows','Lashes','Glasses'}
        mat = pal(label,rgb,.36 if label=='Outfit' and name=='Abi' else .64,
                  style if img else 'cloth',img,alpha)
        obj.data.materials.clear()
        obj.data.materials.append(mat)
        for f in obj.data.polygons:
            f.material_index=0
            f.use_smooth=True
    bpy.data.objects.remove(base,do_unlink=True)
    bpy.context.view_layer.update()
    def world(obj):
        return [obj.matrix_world@v.co for v in obj.data.vertices]
    eye_z = np.mean([p.z for p in world(eyes)])
    clothes = parts['Outfit']
    if name in ('Amca','Genc'):
        clothes.data.materials.append(pal('Ivory','f5efe2',.74,'cloth'))
        for poly in clothes.data.polygons:
            x,y,z = clothes.matrix_world@poly.center
            if name=='Amca':
                white = z>eye_z*.56 and (abs(x)>.205 or
                         (y<0 and abs(x)<max(0,z-eye_z*.73)*.34))
            else:
                white = abs(x)>.24 and abs(y+.05)<.013
            poly.material_index = int(white)
    if name in ('Genc','Abi'):
        body.data.materials.append(pal('Stubble','926348' if name=='Abi' else 'a17259',.75,'cloth'))
        for poly in body.data.polygons:
            x,y,z = body.matrix_world@poly.center
            if y<-.042 and .035<eye_z-z<.109 and (abs(x)>.032 or eye_z-z>.082):
                poly.material_index=1
    if name=='Amca':
        z = eye_z-.051
        face = [p for p in world(body) if abs(p.z-z)<.008 and abs(p.x)<.024]
        y = min(p.y for p in face)
        mesh = Mesh()
        mesh.bone = head
        moustache(mesh,(0,1000*y-2,1000*z),pal('Moustache','382e29'),pal('Grey','66594c'))
        parts['Moustache'] = mesh.build(name+'_Moustache',rig)
    meshes = list(parts.values())
    # Spend the decimation budget on large meshes first, preserving facial details.
    for obj in sorted(meshes,key=lambda o:-triangles([o])):
        extra = triangles(meshes)-28500
        n = triangles([obj])
        if extra<=0:
            break
        if n>1200:
            mod = obj.modifiers.new('Budget','DECIMATE')
            mod.ratio = max(.23,1-extra/n)
            freeze(obj,rig)
    for label,obj in parts.items():
        bind(obj,rig,head if label not in ('Outfit','Shoes','Skin') else None)
    return rig,meshes


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('repo',type=Path)
    parser.add_argument('--source',choices=['auto','mpfb','procedural'],default='auto')
    parser.add_argument('--only',choices=list(PROFILES))
    parser.add_argument('--no-render',action='store_true')
    args = parser.parse_args(sys.argv[sys.argv.index('--')+1:])
    args.repo = args.repo.resolve()
    mpfb = None
    if args.source != 'procedural':
        package = 'bl_ext.user_default.mpfb'
        data = Path(bpy.utils.user_resource('EXTENSIONS'))/'.user/user_default/mpfb/data'
        if addon_utils.enable(package) and (data/'clothes').is_dir():
            mpfb = (data, importlib.import_module(package+'.services.humanservice').HumanService,
                    importlib.import_module(package+'.services.targetservice').TargetService)
        elif args.source == 'mpfb':
            raise RuntimeError(f'MPFB2 and its data library must be readable at {data}')
        else:
            print('MPFB2 unavailable. Using original procedural models.',flush=True)
    for name in ([args.only] if args.only else PROFILES):
        produce(args,name,mpfb)


if __name__ == '__main__':
    main()
