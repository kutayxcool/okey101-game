import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
setup(256, 64)
bpy.context.scene.render.resolution_x = 900
def logo(l1, l2, font, c1, c2, rim, back, size=(3.0, 3.0), shear=0, metal=False, h=(.62, .62)):
    def f():
        for k, (body, col) in enumerate(((l1, c1), (l2, c2))):
            z = .36 if k == 0 else -.36
            m = mat(col[0], .16, .25 if metal else 0, coat=1, bottom=None)
            if True:                                       # satırın kendi boyunca renk geçişi
                nt = m.node_tree; b = nt.nodes['Principled BSDF']; g = nt.nodes.new('ShaderNodeNewGeometry'); s = nt.nodes.new('ShaderNodeSeparateXYZ'); mp = nt.nodes.new('ShaderNodeMapRange'); r = nt.nodes.new('ShaderNodeValToRGB')
                mp.inputs['From Min'].default_value = z - .30; mp.inputs['From Max'].default_value = z + .30; nt.links.new(g.outputs['Position'], s.inputs[0]); nt.links.new(s.outputs['Z'], mp.inputs['Value']); nt.links.new(mp.outputs[0], r.inputs[0])
                r.color_ramp.elements[0].color = lin(col[1]); r.color_ramp.elements[1].color = lin(col[0]); r.color_ramp.elements[0].position = .25; r.color_ramp.elements[1].position = .75; nt.links.new(r.outputs[0], b.inputs['Base Color'])
            w = size[k]; text(body, m, font, size=1, fit=(w, h[k]), depth=.09, bevel=.026, at=(0, 0, z), shear=shear)
            bpy.context.view_layer.update()
        tilt(5, 0); return {'size': (900, 420), 'pad': 1.14}
    return f
Y = ('#FFF36A', '#FF9A0A'); W = ('#FFFFFF', '#FFC8E8')
run(dict(
    l0=logo('ŞEKER', 'YAĞMURU', 'SNAP____.TTF', ('#FF7AC8', '#E81E8A'), Y, ('#FFFFFF', '#FFE0F4'), '#7A0F6A'),
    l1=logo('JÖLE', 'PATLAMASI', 'COOPBL.TTF', ('#FFE94A', '#FF8A0A'), ('#7CFF6A', '#12A83A'), ('#FFFFFF', '#E8F4FF'), '#5A12A8'),
    l2=logo('ŞİMŞEK', 'TANRISI', 'PERTIBD.TTF', ('#FFF0A0', '#E8960A'), ('#FFF0A0', '#E8960A'), ('#3A66FF', '#1428A0'), '#0A1050', metal=True),
    l3=logo('FİRAVUNUN', 'KİTABI', 'ELEPHNT.TTF', ('#FFE98A', '#D8860A'), ('#6AF0FF', '#0A7AC8'), ('#7A3A0A', '#3A1604'), '#1E0A02', size=(3.0, 2.2)),
    l4=logo('BÜYÜK', 'OLTACI', 'SHOWG.TTF', ('#FFFFFF', '#8AD8FF'), Y, ('#0F5AD8', '#0A2A90'), '#04184A'),
    l5=logo('PATİLİ', 'MAHALLE', 'SNAP____.TTF', ('#FFD04A', '#FF7A0A'), ('#FFFFFF', '#CFE8FF'), ('#7A2AC8', '#4A1090'), '#24064A'),
    l6=logo('BİN YOL', 'MADENİ', 'ELEPHNT.TTF', ('#9AF4FF', '#1A9AE8'), ('#FFE27A', '#F08A0A'), ('#4A2A1A', '#241008'), '#120804', size=(2.8, 2.5)),
    l7=logo('ALTIN', 'KÜP', 'ELEPHNT.TTF', ('#FFF0A0', '#F0A00A'), ('#FFF0A0', '#F0A00A'), ('#B0122E', '#6A0418'), '#2E0208', metal=True, size=(2.7, 1.7)),
    l8=logo('KANUNSUZ', 'KASABA', 'ROCKEB.TTF', ('#FFE0A0', '#E8862A'), ('#FF6A4A', '#B0140A'), ('#4A2210', '#200C04'), '#120602', size=(3.0, 2.4)),
    l9=logo('ALEV', 'MEYVE', 'RAVIE.TTF', ('#FFF04A', '#FF3A0A'), ('#FFF04A', '#FF3A0A'), ('#FFFFFF', '#FFE0B0'), '#7A0404', size=(2.6, 2.9)),
    l10=logo('LOKUM', 'DİYARI', 'SNAP____.TTF', ('#FF9AC8', '#E0246A'), ('#D8F47A', '#5AA81E'), ('#FFF6E0', '#FFD8A0'), '#4A0A2A'),
    l11=logo('MEYVE', 'ŞENLİĞİ', 'SNAP____.TTF', ('#B8F44A', '#2AA81E'), ('#FFC04A', '#FF5A0A'), ('#FFFFFF', '#FFF0D0'), '#1A3A6A'),
), '')
