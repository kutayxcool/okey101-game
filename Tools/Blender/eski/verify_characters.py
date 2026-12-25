"""Read final FBX files independently and check geometry, rig, and texture references."""
import json
import sys
from pathlib import Path
import bpy

repo = Path(sys.argv[sys.argv.index('--')+1]).resolve()
out = repo / 'Tools/Blender/out'
for name in ('Amca','Emekli','Genc','Abi','Hoca','Bakkal','Muhtar','Delikanli'):
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj,do_unlink=True)
    bpy.data.orphans_purge(do_recursive=True)
    folder = repo/'Assets/ThirdParty/Characters'/name
    path = folder/(name+'.fbx')
    report = json.loads((out/(name+'.json')).read_text())
    assert path.is_file() and (out/(name+'.blend')).is_file()
    preview = bpy.data.images.load(str(out/('preview_'+name+'.png')))
    assert tuple(preview.size)==(960,1120)
    bpy.ops.import_scene.fbx(filepath=str(path),use_image_search=False)
    bpy.context.view_layer.update()
    rig, = [o for o in bpy.context.scene.objects if o.type=='ARMATURE']
    meshes = [o for o in bpy.context.scene.objects if o.type=='MESH']
    assert len(rig.data.bones)==report['bones']
    verts = [o.matrix_world@v.co for o in meshes for v in o.data.vertices]
    assert abs(min(v.z for v in verts))<.005
    assert abs(max(v.z for v in verts)-report['height'])<.005
    count = sum(len(o.data.loop_triangles) for o in meshes)
    assert count==report['triangles'] and count<30000, count
    images = set()
    for o in meshes:
        assert o.find_armature()==rig and o.data.uv_layers
        ids = {g.index for g in o.vertex_groups if g.name in rig.data.bones}
        for v in o.data.vertices:
            weights = [w.weight for w in v.groups if w.group in ids and w.weight>0]
            assert 1<=len(weights)<=4 and abs(sum(weights)-1)<.002,weights
        for mat in o.data.materials:
            for node in mat.node_tree.nodes:
                if node.type=='TEX_IMAGE':
                    im = node.image
                    file = Path(bpy.path.abspath(im.filepath)).resolve()
                    assert file.is_relative_to(folder) and file.exists(),file
                    assert 0<min(im.size)<=max(im.size)<=1024
                    images.add(file)
    assert len(images)>=2
    size = sum(p.stat().st_size for p in folder.rglob('*') if p.is_file())
    assert size<15000000
    if report['source']=='procedural':
        assert count<25000 and size<5000000
        assert any('_Portrait' in o.name for o in meshes)
        for side in ('Left','Right'):
            for part in ('UpperLeg','LowerLeg','Foot','UpperArm','LowerArm','Hand'):
                assert side+part in rig.data.bones
        assert all(b in rig.data.bones for b in ('Hips','Spine','Chest','Neck','Head'))
        # Check that a pose moves the skinned hand and leaves the shoes fixed.
        graph = bpy.context.evaluated_depsgraph_get()
        rest = [o.matrix_world@v.co for o in meshes for v in o.evaluated_get(graph).data.vertices]
        error = max((a-b).length for a,b in zip(verts,rest))
        print('Bind displacement:',error)
        assert error<.001
        bone = rig.pose.bones['LeftLowerArm']
        bone.rotation_mode = 'XYZ'
        bone.rotation_euler.x += .55
        graph = bpy.context.evaluated_depsgraph_get()
        graph.update()
        posed = [o.matrix_world@v.co for o in meshes for v in o.evaluated_get(graph).data.vertices]
        delta = [(a.z,(a-b).length) for a,b in zip(rest,posed)]
        print('Pose displacement:',max(d for z,d in delta),max(d for z,d in delta if z<.15))
        assert max(d for z,d in delta)>.05 and max(d for z,d in delta if z<.15)<.001
    print('PASS',name,count,'tris',len(images),'textures',len(rig.data.bones),
          'bones',path.stat().st_size,'FBX bytes',size,'total bytes',flush=True)
