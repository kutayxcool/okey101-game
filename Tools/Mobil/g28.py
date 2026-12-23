import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
setup()
G = lambda: GOLD(.12)
def yedi():
    text('7', mat('#FF2A4A', .06, coat=1, bottom='#C0002A', emit=.25, emit_color='#FF0A3A'), 'ariblk.ttf', fit=(1.35, 1.72), depth=.18, bevel=.07, rim=GOLD(.12), rim_width=.08, shear=.12, grow=-.02); tilt(6, 16)
def bar():
    for i, (x_, z_, r_) in enumerate(((0, -.44, 0), (-.03, .02, 0), (.03, .46, 0))): add(slab([(-.80, -.17), (-.66, .17), (.66, .17), (.80, -.17)], .28, .05, at=(x_, .06 * i, z_)), G()); [setattr(o, 'name', o.name) for o in text('BAR', mat('#7A2A04', .35, coat=.7), 'ariblk.ttf', fit=(.82, .23), depth=.03, bevel=.012, at=(x_, .06 * i - .30, z_))]
    tilt(12, 18)
oct_ = lambda n, sx=1, sz=1, st=0: [(math.cos(st + 2 * math.pi * i / n) * sx, math.sin(st + 2 * math.pi * i / n) * sz) for i in range(n)]
def set_(outline, w=.05):
    """Taşın altın yuvası: çerçeve ve tırnaklar."""
    pts = [(x_ * 1.04, .16, z_ * 1.04) for x_, z_ in outline]; add(tube(pts + [pts[0]], w), G())
def elmas():
    # Yandan pırlanta: üstte taç, altta uç; yatay halkalardan.
    import bmesh
    bm = bmesh.new()
    for q, z_, off in ((.56, .56, 0), (.80, .40, .5), (1.0, .18, 0), (1.0, .10, .5), (.52, -.40, 0), (.02, -.92, 0)):
        for i in range(12): a = 2 * math.pi * (i + off) / 12; bm.verts.new((math.cos(a) * q, math.sin(a) * q, z_))
    r = bmesh.ops.convex_hull(bm, input=bm.verts); bmesh.ops.delete(bm, geom=[e for e in r['geom_interior'] if isinstance(e, bmesh.types.BMVert)], context='VERTS'); bmesh.ops.dissolve_limit(bm, angle_limit=.03, verts=bm.verts, edges=bm.edges); bm.normal_update(); me = bpy.data.meshes.new('e')
    for c in ('#3A9AE8', '#8AD8FF', '#D8F6FF', '#FFFFFF'): me.materials.append(mat(c, .03, coat=1, trans=.25, ior=2.2, emit=.35, emit_color=c))
    for i, f in enumerate(bm.faces): g = f.normal.z * .5 - f.normal.x * .6 + ((i * 7919) % 13 - 6) * .11; f.material_index = 3 if g > .62 else 2 if g > .2 else 1 if g > -.3 else 0; f.smooth = False
    bm.to_mesh(me); bm.free(); o = bpy.data.objects.new('e', me); bpy.context.scene.collection.objects.link(o); tilt(16, 8)
CUT = [(1, .10), (1.0, -.02), (.80, -.26), (.62, -.36), (.60, -.38), (.5, .55)]
def yakut(): o = [(x_, z_) for x_, z_ in heart(.98, 26)]; stone(o, [(1, .10), (.99, -.02), (.78, -.28), (.56, -.36), (.5, .5)], '#A00024', '#F0163E', '#FF6A7E'); set_(o); tilt(6, 12)
def safir(): o = oct_(16, .84, 1.0, math.pi / 16); stone(o, CUT, '#0A2AA8', '#1E62F0', '#6AB4FF'); set_(o); tilt(6, 14)
def zumrut():
    o = [(-.50, .98), (.50, .98), (.78, .70), (.78, -.70), (.50, -.98), (-.50, -.98), (-.78, -.70), (-.78, .70)]; stone([(a, b) for a, b in o], [(1, .10), (.0, .4)], '#04703A', '#0EB85A', '#5AF09A'); stone(o, [(.99, .02)], '#04703A', '#0EB85A', '#5AF09A') if False else None
    for q, y_, c in ((.99, -.02, ('#036A34', '#0CA850', '#4AE88E')), (.80, -.16, ('#058040', '#14C860', '#7CFFB0')), (.58, -.26, ('#0A9A4C', '#2AE07A', '#B0FFD0'))):
        import bmesh
        bm = bmesh.new(); [bm.verts.new((a * k_, yy, b * (k_ + (1 - k_) * .25))) for a, b in o for k_, yy in ((q, y_), (q - .15, y_ - .14), (q, .2))]; bmesh.ops.convex_hull(bm, input=bm.verts); bmesh.ops.dissolve_limit(bm, angle_limit=.03, verts=bm.verts, edges=bm.edges); bm.normal_update(); me = bpy.data.meshes.new('z')
        for k in c + ('#E8FFF2',): me.materials.append(mat(k, .04, coat=1, trans=.2, ior=1.8, emit=.3, emit_color=k))
        for f in bm.faces: g = f.normal.z * .9 - f.normal.x * .7; f.material_index = 3 if g > .62 else 2 if g > .2 else 1 if g > -.3 else 0; f.smooth = False
        bm.to_mesh(me); bm.free(); ob = bpy.data.objects.new('z', me); bpy.context.scene.collection.objects.link(ob)
    set_(o); tilt(6, 14)
def ametist(): o = oct_(6, .98, .98, math.pi / 2); stone(o, [(1, .10), (1, -.02), (.80, -.28), (.62, -.36), (.4, .5)], '#5A0AA0', '#A03AF0', '#DCA0FF'); set_(o); tilt(6, 14)
def topaz(): o = [(math.sin(a) * .74 * (1 - .52 * max(0, math.cos(a)) ** 1.3), math.cos(a) * 1.0 - .02) for a in np.linspace(0, 2 * math.pi, 18, endpoint=False)]; stone(o, [(1, .10), (1, -.02), (.78, -.26), (.58, -.36), (.5, .5)], '#D05A00', '#FF9A14', '#FFE07A'); set_(o); tilt(6, 14)
def yildiz():
    pts = star(5, 1.06, .50); add(slab(pts, .20, .08, puff=.0), GOLD(.10)); import bmesh
    bm = bmesh.new(); c = bm.verts.new((0, -.52, 0)); vs = [bm.verts.new((x_ * .84, -.20, z_ * .84)) for x_, z_ in pts]
    for i in range(10): bm.faces.new((c, vs[i], vs[(i + 1) % 10]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.normal_update(); me = bpy.data.meshes.new('y'); ramp = ['#FF2AA0', '#FF8A1E', '#FFD21E', '#7AE82A', '#1ED89A', '#1EC0FF', '#2A6AFF', '#8A3AFF', '#D82AFF', '#FF2AD0']
    for k in ramp: me.materials.append(mat(k, .05, coat=1, emit=.45, emit_color=k))
    for i, f in enumerate(bm.faces): f.material_index = i
    bm.to_mesh(me); bm.free(); ob = bpy.data.objects.new('y', me); bpy.context.scene.collection.objects.link(ob); add(ball(.10, (0, -.50, 0)), mat('#FFFFFF', .05, coat=1, emit=2)); tilt(6, 14)
def kuyruklu():
    add(slab(star(5, .58, .28), .14, .06, at=(-.42, -.1, -.36), puff=.35, ry=-14), GOLD(.10)); cols = ('#FFE04A', '#FF8A2A', '#FF3A8A', '#A03AFF', '#2AA8FF')
    for i, c in enumerate(cols): o_ = (i - 2) * .15; add(tube(curve([(-.30 + o_ * .8, .10, -.22 - o_ * .8), (.20 + o_ * .9, .14, .30 - o_ * .9), (.92 + o_ * .5 - abs(i - 2) * .12, .16, .92 - o_ * .7 - abs(i - 2) * .12)], 16), .10, .012), mat(c, .1, coat=1, emit=.7, emit_color=c))
    add(U(*[slab(star(4, r_, r_ * .3), .02, .015, at=p) for r_, p in ((.16, (.62, -.1, .16)), (.13, (.10, -.1, .78)), (.10, (.84, -.1, .48)))]), mat('#FFFFFF', .1, emit=2)); tilt(4, 8)
run(dict(s0=yedi, s1=bar, s2=elmas, s3=yakut, s4=safir, s5=zumrut, s6=ametist, s7=topaz, s8=yildiz, s9=kuyruklu), 'g28_')
