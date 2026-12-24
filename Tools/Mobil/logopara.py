"""Dördüncü grubun adları (64-70). `logo` logow.py'den gelir; çerçeve: `python Tools/Mobil/logow2.py logopara 64 65 …`."""
import os
_p = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'logow.py'); _s = open(_p, encoding='utf-8').read(); exec(_s[:_s.index('Y = (')])
run(dict(
    l64=logo('PARA', 'TRENİ', 'ELEPHNT.TTF', ('#FFF6A0', '#F08A0A'), ('#FFFFFF', '#FFB0A0'), ('#A81E1E', '#5A0A10'), '#1E0406', size=(2.4, 2.8), h=(.74, .70)),
    l65=logo('KÖPEKBALIĞI', 'DALIŞI', 'ariblk.ttf', ('#FFFFFF', '#7ADCFF'), ('#FFF27A', '#FF9A1A'), ('#0E5AB8', '#062E6A'), '#021430', size=(3.6, 2.4), h=(.54, .70), shear=.08),
    l66=logo('BEYAZ', 'TAVŞAN', 'SNAP____.TTF', ('#FFFFFF', '#FFC0F0'), ('#FFE86A', '#FF7AB8'), ('#7A2AC8', '#3A0E7A'), '#160430', size=(2.5, 3.0), h=(.70, .72)),
    l67=logo('RAKUN', 'SOYGUNCU', 'BERNHC.TTF', ('#FFFBC0', '#F0A00A'), ('#D8FFC0', '#3AD86A'), ('#1E3A7A', '#0A1A42'), '#04081E', size=(2.4, 3.3), h=(.76, .64)),
    l68=logo('YILAN', 'MEYDANI', 'ELEPHNT.TTF', ('#E8FFA0', '#4AC82A'), ('#FFF6A0', '#F0980A'), ('#6A2A12', '#34100A'), '#140602', size=(2.3, 3.2), h=(.74, .62)),
    l69=logo('BANKA', 'SOYGUNU', 'ROCKEB.TTF', ('#FFF8C0', '#E89A0A'), ('#FFFFFF', '#A8C8FF'), ('#1E3278', '#0A1440'), '#03081E', size=(2.5, 3.1), h=(.74, .62)),
    l70=logo('ARI', 'KOVANI', 'COOPBL.TTF', ('#FFF27A', '#FF9A0A'), ('#FFFFFF', '#FFD86A'), ('#8A4A0E', '#4A2206'), '#1C0C02', size=(1.6, 2.9), h=(.82, .70)),
), '')
