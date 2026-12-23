"""Dördüncü paketin adları (46-51). `logo` logow.py'den gelir; çerçeve: `python Tools/Mobil/logow2.py logov 46 47 …`."""
import os
_p = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'logow.py'); _s = open(_p, encoding='utf-8').read(); exec(_s[:_s.index('Y = (')])
run(dict(
    l46=logo('KURT', 'GECESİ', 'BOD_PSTC.TTF', ('#FFFFFF', '#9AC0FF'), ('#FFE8A8', '#F0A83A'), ('#24409A', '#0C1A4E'), '#040820', size=(2.5, 2.9), h=(.72, .68), grow=-.020, spacing=1.12),
    l47=logo('YİRMİ SÜPER', 'MEYVE', 'ariblk.ttf', ('#FFF27A', '#FF7A0A'), ('#FFFFFF', '#FF9A8A'), ('#D8141E', '#7A0610'), '#260206', size=(3.2, 2.6), h=(.54, .72), shear=.10),
    l48=logo('AZTEK', 'TAŞLARI', 'SNAP____.TTF', ('#FFF07A', '#F0981A'), ('#9AFFE8', '#14B8A0'), ('#0E6A5A', '#043A34'), '#011A18', size=(2.7, 3.0), h=(.70, .64)),
    l49=logo('GÜNEŞ', 'KİTABI', 'PERTIBD.TTF', ('#FFF6B0', '#F0A01A'), ('#FFFFFF', '#FFD08A'), ('#1E5AA8', '#0C2A5E'), '#1A0A02', size=(2.7, 2.8), h=(.68, .66)),
    l50=logo('YILDIZ', 'PRENSESİ', ('ELEPHNTI.TTF', 'comicbd.ttf'), ('#FFFFFF', '#FFB0EC'), ('#FFF6A8', '#FFB03A'), ('#A84AE8', '#5A1EA8'), '#240A4E', size=(2.6, 3.1), h=(.72, .66)),
    l51=logo('VAHŞİ ALTIN', 'KASABASI', 'PERTIBD.TTF', ('#FFF0A0', '#F0941A'), ('#FFFFFF', '#FFC08A'), ('#8A2A12', '#4A1006'), '#1A0402', size=(3.2, 2.9), h=(.60, .62)),
), '')
