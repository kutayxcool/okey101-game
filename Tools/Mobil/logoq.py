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
            w = size[k]; text(body, m, font, size=1, fit=(w, h[k]), depth=.09, bevel=.026, at=(0, 0, z), shear=shear)
            bpy.context.view_layer.update()
        tilt(5, 0); return {'size': (900, 420), 'pad': 1.14}
    return f
Y = ('#FFF36A', '#FF9A0A'); W = ('#FFFFFF', '#FFC8E8')
run(dict(
    l12=logo('UÇAK', None, 'ariblk.ttf', ('#FFFFFF', '#FFD0C0'), ('#FFFFFF', '#FFD0C0'), ('#FF5A3A', '#C01A1A'), '#4A0A18', h=(1.0, 1.0)),
    l13=logo('MAYIN', 'TARLASI', 'ariblk.ttf', ('#8AF8E8', '#1AB0D8'), ('#8AF8E8', '#1AB0D8'), ('#1A4AA8', '#0E2A70'), '#061438'),
    l14=logo('PLİNKO', None, 'ariblk.ttf', ('#FFB8E8', '#FF3A9A'), ('#FFB8E8', '#FF3A9A'), ('#FFFFFF', '#F0D0FF'), '#3A0A6A', h=(1.0, 1.0)),
    l15=logo('YOL GEÇEN', 'TAVUK', 'SNAP____.TTF', ('#FFFFFF', '#FFE48A'), ('#FFFFFF', '#FFE48A'), ('#E8463A', '#B01A1A'), '#3A0A0A'),
    l16=logo('KULE', None, 'PERTIBD.TTF', ('#FFE8A0', '#F0A02A'), ('#FFE8A0', '#F0A02A'), ('#5A3AB8', '#2E1A78'), '#140A3A', h=(1.0, 1.0)),
    l17=logo('YÜKSEK', 'ALÇAK', 'ELEPHNT.TTF', ('#FFFFFF', '#BFF0D0'), ('#FFFFFF', '#BFF0D0'), ('#12694A', '#0A4030'), '#04201A'),
    l18=logo('ZAR', None, 'ariblk.ttf', ('#FFFFFF', '#FFD0D8'), ('#FFFFFF', '#FFD0D8'), ('#D42A48', '#8A0E28'), '#30040E', h=(1.0, 1.0)),
    l19=logo('PENALTI', None, 'impact.ttf', ('#FFFFFF', '#C8F0B0'), ('#FFFFFF', '#C8F0B0'), ('#2F9A3A', '#146A24'), '#052A10', h=(1.0, 1.0)),
    l20=logo('KAZI', 'KAZAN', 'SNAP____.TTF', ('#FFF08A', '#FFA01A'), ('#FFF08A', '#FFA01A'), ('#B8501A', '#7A2A0A'), '#2E0E04'),
    l21=logo('ÇARKI', 'FELEK', 'ELEPHNT.TTF', ('#FFF0A0', '#FFB01A'), ('#FFF0A0', '#FFB01A'), ('#C82A8A', '#7A1260'), '#2E0428'),
    l22=logo('CANLI', 'RULET', 'ELEPHNT.TTF', ('#FFF0C0', '#E8A83A'), ('#FFF0C0', '#E8A83A'), ('#A81A2A', '#680A16'), '#240406'),
    l23=logo('CANLI', 'YİRMİBİR', 'ELEPHNT.TTF', ('#FFF0C0', '#E8A83A'), ('#FFF0C0', '#E8A83A'), ('#0F6A4A', '#0A4030'), '#041A12'),
), '')
