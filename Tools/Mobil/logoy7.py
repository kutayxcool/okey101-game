import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
setup(256, 64)
bpy.context.scene.render.resolution_x = 900
def logo(l1, l2, font, c1, c2, rim, back, size=(3.0, 3.0), shear=0, metal=False, h=(.62, .62)):
    def f():
        for k, (body, col) in enumerate(((l1, c1), (l2, c2))):
            if body is None: continue
            z = 0 if l2 is None else .36 if k == 0 else -.36
            m = mat(col[0], .16, .25 if metal else 0, coat=1, bottom=None)
            if True:                                       # satırın kendi boyunca renk geçişi
                nt = m.node_tree; b = nt.nodes['Principled BSDF']; g = nt.nodes.new('ShaderNodeNewGeometry'); s = nt.nodes.new('ShaderNodeSeparateXYZ'); mp = nt.nodes.new('ShaderNodeMapRange'); r = nt.nodes.new('ShaderNodeValToRGB')
                mp.inputs['From Min'].default_value = z - h[k] / 2; mp.inputs['From Max'].default_value = z + h[k] / 2; nt.links.new(g.outputs['Position'], s.inputs[0]); nt.links.new(s.outputs['Z'], mp.inputs['Value']); nt.links.new(mp.outputs[0], r.inputs[0])
                r.color_ramp.elements[0].color = lin(col[1]); r.color_ramp.elements[1].color = lin(col[0]); r.color_ramp.elements[0].position = .25; r.color_ramp.elements[1].position = .75; nt.links.new(r.outputs[0], b.inputs['Base Color'])
            w = size[k]; text(body, m, font, size=1, fit=(w, h[k]), depth=.09, bevel=.026, at=(0, 0, z), shear=shear, grow=-.034, spacing=1.03)
            bpy.context.view_layer.update()
        tilt(5, 0); return {'size': (900, 420), 'pad': 1.14}
    return f
Y = ('#FFF36A', '#FF9A0A'); W = ('#FFFFFF', '#FFC8E8')
run(dict(
    y7=logo('KİLİTLE', 'KAZAN', 'ariblk.ttf', ('#FFFFFF', '#FFE48A'), ('#FFF6A0', '#FFA01A'), ('#C81A2A', '#7A0A14'), '#2A0408'),
    y8=logo('HARİKA', None, 'ariblk.ttf', ('#FFFFFF', '#9AFFB0'), ('#FFF6A0', '#FFA01A'), ('#1FA85A', '#0A5A3A'), '#03260E', h=(1.0, 1.0)),
), '')
