import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
setup(256, 64)
bpy.context.scene.render.resolution_x = 900
def logo(l1, l2, font, c1, c2, rim, back, size=(3.0, 3.0), shear=0, metal=False, h=(.62, .62), grow=0, spacing=1):
    def f():
        for k, (body, col) in enumerate(((l1, c1), (l2, c2))):
            if body is None: continue
            z = 0 if l2 is None else .36 if k == 0 else -.36
            m = mat(col[0], .16, .25 if metal else 0, coat=1, bottom=None)
            if True:                                       # satırın kendi boyunca renk geçişi
                nt = m.node_tree; b = nt.nodes['Principled BSDF']; g = nt.nodes.new('ShaderNodeNewGeometry'); s = nt.nodes.new('ShaderNodeSeparateXYZ'); mp = nt.nodes.new('ShaderNodeMapRange'); r = nt.nodes.new('ShaderNodeValToRGB')
                mp.inputs['From Min'].default_value = z - h[k] / 2; mp.inputs['From Max'].default_value = z + h[k] / 2; nt.links.new(g.outputs['Position'], s.inputs[0]); nt.links.new(s.outputs['Z'], mp.inputs['Value']); nt.links.new(mp.outputs[0], r.inputs[0])
                r.color_ramp.elements[0].color = lin(col[1]); r.color_ramp.elements[1].color = lin(col[0]); r.color_ramp.elements[0].position = .25; r.color_ramp.elements[1].position = .75; nt.links.new(r.outputs[0], b.inputs['Base Color'])
            w = size[k]; text(body, m, font if isinstance(font, str) else font[k], size=1, fit=(w, h[k]), depth=.09, bevel=.026, at=(0, 0, z), shear=shear, grow=grow, spacing=spacing)
            bpy.context.view_layer.update()
        tilt(5, 0); return {'size': (900, 420), 'pad': 1.14}
    return f
Y = ('#FFF36A', '#FF9A0A'); W = ('#FFFFFF', '#FFC8E8')
run(dict(
    l34=logo('DÖRT KÜP', 'ALTIN', 'COOPBL.TTF', ('#FFF6A0', '#FFA81A'), ('#C8FFB0', '#2AC85A'), ('#0E7A3A', '#064A20'), '#021E0C', size=(3.1, 2.3)),
    l35=logo('YILBAŞI', 'HEDİYESİ', 'ELEPHNTI.TTF', ('#FFFFFF', '#9AD8FF'), ('#FFE48A', '#FFA01A'), ('#D8202E', '#8A0A18'), '#30040A', size=(2.9, 3.0)),
    l36=logo('GLADYATÖR', 'VE GORİL', 'PERTIBD.TTF', ('#FFF0A0', '#E89A1A'), ('#FFFFFF', '#FFB08A'), ('#8A1E14', '#4A0A08'), '#1E0402', size=(3.2, 2.6), h=(.60, .60)),
    l37=logo('ACI BİBER', 'FİESTA', 'HATTEN.TTF', ('#FFF27A', '#FF9A0A'), ('#C8FF6A', '#2AB82A'), ('#E0202A', '#8A0818'), '#2A0408', size=(3.0, 2.4), h=(.70, .66), grow=-.024, spacing=1.16),
    l38=logo('FALCI', 'BACI', 'ALGER.TTF', ('#FFE8FF', '#E07AFF'), ('#FFF0A0', '#F0A01A'), ('#6A1EB8', '#34086E'), '#12022E', size=(2.6, 2.2), h=(.70, .70)),
    l39=logo('BİLGE', 'TANRIÇA', 'BOOKOSB.TTF', ('#FFFFFF', '#A8D8FF'), ('#FFF0A0', '#E8A01A'), ('#1E5AC8', '#0E2E80'), '#040E30', size=(2.3, 3.0), h=(.66, .66)),
    l40=logo('KIRK ATEŞ', 'YONCA', 'ariblk.ttf', ('#FFF27A', '#FF7A0A'), ('#D0FFB0', '#2AC83A'), ('#C8141E', '#6A0610'), '#220206', size=(3.1, 2.4), shear=.12),
    l41=logo('TİKİ', 'ADASI', 'SNAP____.TTF', ('#FFF07A', '#FF8A1A'), ('#8AFFE0', '#12B8A8'), ('#7A3A12', '#3E1A06'), '#180802', size=(2.2, 2.6), h=(.70, .66)),
    l42=logo('ATEŞ', 'GEÇİDİ', 'impact.ttf', ('#FFF6A0', '#FF5A0A'), ('#B0F4FF', '#1A8AF8'), ('#3A1A5A', '#16082E'), '#080214', size=(2.2, 2.6), h=(.72, .68), shear=.08, grow=-.026, spacing=1.12),
    l43=logo('DELİLİK', 'KİTABI', 'ELEPHNT.TTF', ('#D8FF8A', '#4AC82A'), ('#E8C8FF', '#9A4AF0'), ('#2A1450', '#100624'), '#050110', size=(2.9, 2.5)),
    l44=logo('KOVBOY', 'TİLKİ', 'BOD_PSTC.TTF', ('#FFE8A0', '#F0902A'), ('#FFC08A', '#F0501A'), ('#6A2E12', '#321206'), '#140602', size=(3.0, 2.4), h=(.72, .70), grow=-.022, spacing=1.14),
    l45=logo('YUVARLANAN', 'ZARLAR', 'BROADW.TTF', ('#FFFFFF', '#E0B8FF'), ('#FFF27A', '#FFA01A'), ('#C81A4A', '#6A0830'), '#240014', size=(3.2, 2.5), h=(.52, .66)),
), '')
