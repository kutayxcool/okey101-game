import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from kit import *
p=Plan(-3,-4.6,21,18.4,50,'#4b4f52')
# deniz, iskele, kaldırım, yol
p.rect(-3,13.2,24,5.3,'#1d4a63')
for i in range(26):
    x=-2.6+(i*3.7)%23; z=16.2+(i*.61)%2.1; (5.2<x<12.8 and 17.1<z<18) or p.line([(x,z),(x+.5,z+.07),(x+1,z)],'#5b93ad',1.6,op=.6)
p.rect(-1,12.95,20,2.95,'#8a6239','#4a3018',2)
[p.line([(-1+i*.5,13.2),(-1+i*.5,15.9)],'#6c4a28',1) for i in range(1,40)]
p.line([(-1,15.85),(8,15.85)],'#e9dcc0',4); p.line([(10.6,15.85),(19,15.85)],'#e9dcc0',4)
p.rect(-3,-1.9,24,1.9,'#8d8a83'); [p.line([(-3+i,-1.9),(-3+i,0)],'#77746d',1) for i in range(1,24)]
p.line([(-3,-3.3),(21,-3.3)],'#d8d2bd',4,'26 22')
# zemin: ahşap
p.rect(0,0,18,13,'#a87642')
[p.line([(0,i*.36),(18,i*.36)],'#8f6135',1) for i in range(1,37)]
# ocak
p.rect(14.3,.2,3.5,3.4,'#c9b48c'); p.rect(14.3,.2,.6,3.4,'#5c3b20'); p.rect(17.1,.2,.7,3.4,'#8a8f92'); [p.circ(17.45,.8+i*.75,.2,'#c56a2b','#5b2d10',2) for i in range(4)]
# WC: kırmızı siyah karo
p.rect(0,0,4,5.5,'#1c1012')
for i in range(8):
    for j in range(11):
        if (i+j)%2: p.rect(i*.5,j*.5,.5,.5,'#8f1d22')
p.rect(.15,.15,2.9,.75,'#5a6b66','#222',1.5,.06); [p.circ(.9+i*1.35,.52,.33,'#f1e8d6','#9a8c6a',2,1,.24) for i in range(2)]
for i in range(3):
    p.rect(.05+i*1.33,3.95,1.24,1.5,'#2b1a1c' if i else '#0f3b2c','#caa45a' if not i else '#6b5a55',3 if not i else 2); p.circ(.67+i*1.33,4.85,.26,'#f1e8d6','#888',1.5,1,.34)
# gizli merdiven
p.rect(0,5.5,1.6,7.5,'#2a2522'); p.stairs(.12,5.6,1.3,4.9,16,'#6e6a66','#2a2522')
p.line([(.77,4.9),(.77,10.1)],'#7dffc0',5,'2 11',True)
# duvarlar
W='#3a2413'
for a in [(-.2,-.2,8.0,.3),(10.2,-.2,8.0,.3),(-.2,-.2,.3,13.4),(17.9,-.2,.3,13.4),(-.2,12.9,8.7,.3),(10.1,12.9,8.1,.3),(3.9,0,.2,1.0),(3.9,2.1,.2,3.5),(0,5.42,.05,.16),(1.45,5.42,2.6,.16),(1.55,5.5,.16,7.5),(14.2,2.2,.2,1.5),(14.2,3.55,3.7,.16)]: p.rect(*a,W)
for x in [2.2,4.6,7.0,11.5,13.4,15.8]: p.rect(x,12.93,1.5,.22,'#8fd0e8','#e9dcc0',2)
for x in [5.0,11.4]: p.rect(x,-.17,2.2,.22,'#8fd0e8','#e9dcc0',2)
# kapılar
p.line([(7.8,0),(8.2,1.1)],'#e9dcc0',5); p.line([(10.2,0),(9.8,1.1)],'#e9dcc0',5); p.line([(8.5,13),(8.7,13.8)],'#e9dcc0',4); p.line([(10.1,13),(9.9,13.8)],'#e9dcc0',4); p.line([(4,1),(4.9,1.35)],'#e9dcc0',4)
# masalar
def iki(x,z,ad,kare):
    p.chair(x-.85,z,0); p.chair(x+.85,z,0); p.rect(x-.5,z-.5,1,1,'#6b4021','#2c180a',2,.05)
    if kare=='tavla': p.rect(x-.4,z-.34,.8,.68,'#d9b36c','#3a2413',2); p.line([(x,z-.34),(x,z+.34)],'#3a2413',2)
    else:
        for i in range(4):
            for j in range(4): p.rect(x-.36+i*.18,z-.36+j*.18,.18,.18,'#efe2c3' if (i+j)%2 else kare)
    p.text(x,z-.93,ad,15,'#fff',chip='#1b120a')
iki(3.7,11.5,'Satranç 1','#2b2b2b'); iki(6.9,11.5,'Satranç 2','#2b2b2b'); iki(11.9,11.5,'Dama','#8f1d22'); iki(14.9,11.5,'Tavla 1','tavla'); iki(16.3,7.6,'Tavla 2','tavla')
def dort(x,z,ad,c,yuv=False):
    p.seats(x,z,4,1.05); (p.circ(x,z,.72,c,'#2c180a',3) if yuv else p.rect(x-.68,z-.68,1.36,1.36,c,'#2c180a',3,.06)); p.text(x,z,ad,15,'#fff',w=700)
dort(4.3,7.4,'Okey 1','#1f6b45'); dort(8.3,7.4,'Okey 2','#1f6b45'); dort(12.4,7.4,'Pişti','#7a2a2a')
dort(6.6,3.3,'Büyük\nZar','#28527a',True); dort(11.9,3.1,'Barbut','#28527a',True)
# çini soba, akvaryum, radyo, gazetelik
p.rect(9.9,4.7,.8,.8,'#2f7f8f','#d8f1f2',3,.08); p.circ(10.3,5.1,.2,'#ff9a3c'); p.text(10.3,4.35,'Çini soba',15,'#fff',chip='#1b120a')
p.rect(17.15,4.4,.6,1.7,'#3fa0c0','#e9dcc0',2); p.text(16.95,5.25,'Akvaryum',15,'#fff','end',chip='#1b120a')
p.rect(1.85,8.4,.5,1.3,'#5c3b20','#2c180a',2); p.text(1.95,8.05,'Gazetelik',15,'#fff','start',chip='#1b120a')
# insanlar
M='#ffb347'
for x,z in [(2.85,11.5),(4.55,11.5),(11.05,11.5),(3.25,7.4),(4.3,8.45),(5.35,7.4),(15.45,7.6),(17.15,7.6)]: p.man(x,z,M)
p.man(15.6,1.7,'#59d0ff')
# yazılar
D='#120b06'
p.text(9,17.6,'BOĞAZ  (camlardan deniz ve köprü ışıkları)',17,'#cfeaf5')
[(p.seats(x,14.6,2,.8),p.circ(x,14.6,.42,'#e9dcc0','#4a3018',2)) for x in (12.6,15.6)]; p.text(3.6,14.5,'Ahşap iskele teras',16,'#fff',chip=D); p.poly([(13.2,17.0),(13.7,16.35),(17.0,16.35),(17.7,17.0)],'#e9dcc0','#6b4021',3); p.text(15.4,16.68,'Kayık',15,'#3a2413')
p.text(16.1,2.9,'Ocak',16,'#fff',chip=D); p.text(2.55,2.0,'WC',18,'#fff',chip=D); p.text(2.9,3.2,'3 kabin',15,'#fff',chip=D)
p.text(-.35,4.75,'"ARIZALI"\nkabin',15,'#7dffc0','end',chip=D,w=700); p.text(-.35,8.3,'Gizli\nmerdiven\naşağı iner',15,'#7dffc0','end',chip=D)
p.text(9,-.75,'Ana giriş',16,'#fff',chip=D)
p.rect(-1.6,-1.7,3.6,1.2,'#2d6f9e','#fff',2,.1); p.text(.2,-1.1,'Otobüs durağı',16,'#fff')
p.scale(14.6,-2.75,'#fff'); p.text(9,-4.05,'Sahil yolu',16,'#e9e4d2')
p.man(3.2,-4.05,M); p.text(3.55,-4.05,'müşteri / müdavim',15,'#fff','start',w=400); p.man(13.2,-4.05,'#59d0ff'); p.text(13.55,-4.05,'ocakçı',15,'#fff','start',w=400)
p.title('BEYLERBEYİ KAHVEHANESİ, üst kat','18 × 13 m, tek salon, 10 masa. Eski ahşap kahve, geniş camlar denize bakar. Giriş serbest.','#f6e7c8')
p.save('1_beylerbeyi_ust')
