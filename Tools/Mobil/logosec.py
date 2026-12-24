"""Seçmeli oyunların adları (52-57). `logo` logow.py'den gelir; çerçeve: `python Tools/Mobil/logow2.py logosec 52 53 …`."""
import os
_p = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'logow.py'); _s = open(_p, encoding='utf-8').read(); exec(_s[:_s.index('Y = (')])
run(dict(
    l52=logo('ÖLÜ YA DA', 'DİRİ', 'BOD_PSTC.TTF', ('#FFFFFF', '#B8B0C8'), ('#FFD86A', '#E8501A'), ('#7A1E1A', '#3A0A0E'), '#140404', size=(3.0, 2.2), h=(.56, .92), grow=-.018, spacing=1.12),
    l53=logo('GECE', 'KONAĞI', 'ELEPHNTI.TTF', ('#FFFFFF', '#D0B0FF'), ('#FF8A9A', '#D0102E'), ('#4A1E8A', '#220A4A'), '#0C0420', size=(2.2, 3.0), h=(.70, .70)),
    l54=logo('GÖK İLE', 'YERALTI', 'PERTIBD.TTF', ('#FFFFFF', '#5AC8FF'), ('#FFE05A', '#FF3A0A'), ('#2A3A9A', '#6A0E14'), '#100618', size=(2.7, 3.1), h=(.68, .68)),
    l55=logo('BEŞ', 'ASLAN', 'SNAP____.TTF', ('#FFFFFF', '#FFC86A'), ('#FFF07A', '#F08A0A'), ('#C8141E', '#6A0410'), '#240206', size=(1.8, 3.0), h=(.66, .82)),
    l56=logo('ZENGİN', 'DOMUZCUK', 'ariblk.ttf', ('#FFF07A', '#FFA01A'), ('#FFFFFF', '#FF9AC0'), ('#8A1E9A', '#4A0A5E'), '#1E0428', size=(2.8, 3.4), h=(.66, .60), shear=.08),
    l57=logo('GERGEDAN', 'OVASI', ('ariblk.ttf', 'SNAP____.TTF'), ('#FFF6C0', '#FF9A1A'), ('#FFFFFF', '#C8E86A'), ('#7A3A14', '#3E1A08'), '#180802', size=(3.3, 2.6), h=(.60, .70)),
), '')
