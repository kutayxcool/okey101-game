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
            w = size[k]; text(body, m, font if isinstance(font, str) else font[k], size=1, fit=(w, h[k]), depth=.09, bevel=.026, at=(0, 0, z), shear=shear)
            bpy.context.view_layer.update()
        tilt(5, 0); return {'size': (900, 420), 'pad': 1.14}
    return f
Y = ('#FFF36A', '#FF9A0A'); W = ('#FFFFFF', '#FFC8E8')
run(dict(
    l24=logo('OLTACI', 'AÇIK DENİZDE', ('SHOWG.TTF', 'ariblk.ttf'), ('#FFF36A', '#FF9A0A'), ('#FFFFFF', '#8AE8FF'), ('#0F7AD8', '#0A3A90'), '#04184A', size=(2.5, 3.1), h=(.72, .56)),
    l25=logo('KORSAN', 'KOYU', 'ALGER.TTF', ('#FFE89A', '#E8902A'), ('#FF7A5A', '#C01428'), ('#5A2A14', '#2A1008'), '#120604', size=(3.0, 2.3)),
    l26=logo('VİKİNG', 'BALTASI', 'PERTIBD.TTF', ('#FFFFFF', '#8AC0E8'), ('#FFD88A', '#E07A1A'), ('#24406A', '#0E1E3A'), '#060C1C', size=(2.8, 2.9)),
    l27=logo('BOZKIR', 'SÜRÜSÜ', 'ROCKEB.TTF', ('#FFE88A', '#F08A1A'), ('#FFE88A', '#F08A1A'), ('#A83A1A', '#5E160A'), '#260804', size=(2.9, 2.9)),
    l28=logo('ELMAS', 'YILDIZI', 'ariblk.ttf', ('#FFFFFF', '#8AE0FF'), ('#FFF27A', '#FFA01A'), ('#C82AE8', '#6A0EA8'), '#22044A', size=(2.8, 2.9), shear=.12),
    l29=logo('UZAY', 'MADENCİSİ', 'ariblk.ttf', ('#8AF8FF', '#1A9AF0'), ('#F0B0FF', '#B03AF0'), ('#2A1A6A', '#120A3A'), '#08041E', size=(2.6, 3.1), h=(.74, .54)),
    l30=logo('ZÜMRÜT', 'EJDER', 'ELEPHNT.TTF', ('#B0FFD0', '#14B86A'), ('#FFF0A0', '#F0A00A'), ('#A8141E', '#5E0610'), '#240206', size=(3.0, 2.6)),
    l31=logo('KENO', None, 'ariblk.ttf', ('#FFF27A', '#FFA01A'), ('#FFF27A', '#FFA01A'), ('#2A6AF0', '#1232A0'), '#06104A', h=(1.0, 1.0)),
    l32=logo('BARDAK', 'ALTI', 'COOPBL.TTF', ('#FFFFFF', '#FFD0A0'), ('#FFD85A', '#FF7A1A'), ('#C8283A', '#7A0E20'), '#30040C', size=(2.9, 2.0)),
    l33=logo('AT', 'YARIŞI', 'PERTIBD.TTF', ('#FFFFFF', '#D0F0B0'), ('#FFF08A', '#FFA81A'), ('#1E7A3A', '#0C4A20'), '#042010', size=(1.6, 2.9), h=(.66, .62)),
), '')
