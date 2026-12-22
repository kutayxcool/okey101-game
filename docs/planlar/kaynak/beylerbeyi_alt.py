import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from kit import *
p=Plan(-3,-8.6,21,15.2,50,'#1a1413')
G='#d9ac54'
# salon halısı
p.rect(3,0,15,13,'#9c1017'); 
for i in range(15):
    for j in range(13):
        if (i+j)%2: p.rect(3+i,j,1,1,'#a5141c')
# çelik geçit (-3 m)
p.rect(0,0,3,13,'#33383b'); p.rect(1.45,.1,1.5,12.8,'#cfc7b2'); [p.line([(1.45,.1+i*.6),(2.95,.1+i*.6)],'#b3aa93',1) for i in range(1,22)]
p.stairs(.12,5.6,1.2,4.9,16,'#6e6a66','#26211e'); p.rect(.12,10.5,2.85,2.4,'#cfc7b2')
for i in range(4): p.rect(.7,1.0+i*1.12,.74,1.05,'#aab3b8','#5d666b',2); p.circ(1.3,1.5+i*1.12,.05,'#333')
# galeri (-3 m), merdiven
p.rect(3,0,6.2,1.9,'#7d0c12',G,3); p.stairs(7.2,0.02,2.0,1.86,7,'#8d0f16',G,False); p.rect(9.2,0,2.7,1.9,'#7d0c12',G,3); p.stairs(9.3,1.9,2.5,3.3,11,'#b5161f',G)
p.line([(9.2,1.9),(9.2,5.3)],'#ffe2a0',5); p.line([(11.9,1.9),(11.9,5.3)],'#ffe2a0',5); p.line([(3.1,1.9),(9.2,1.9)],'#ffe2a0',4)
# platformlar
for sx,cx in ((1,3),(-1,18)):
    pts=[(cx,4.3)]+[(cx+sx*2.75*math.sin(math.radians(a)),7.9-3.6*math.cos(math.radians(a))) for a in range(0,181,6)]+[(cx,11.5)]
    p.poly(pts,'#c3202a',G,4)
    for i in range(4):
        z=5.45+i*1.62; p.rect(cx+(.1 if sx>0 else -.95),z-.42,.85,.84,'#5b0f14','#ffcf5e',2,.06); p.rect(cx+(.5 if sx>0 else -.8),z-.27,.3,.54,'#67e0ff'); p.chair(cx+sx*1.45,z,0,'#f0e2c4')
# sütunlar
for x in (3.35,17.65):
    for z in (2.6,12.6): p.rect(x-.35,z-.35,.7,.7,G,'#7d5a1c',2)
for x in (6.6,14.4): 
    for z in (2.6,12.5): p.rect(x-.3,z-.3,.6,.6,G,'#7d5a1c',2)
# masalar
p.seats(10.5,7.5,6,1.0,'#f0e2c4',0,1.0) if 0 else None
for x in (9.1,10.2,11.3): p.chair(x,6.35,0,'#f0e2c4')
for x in (9.1,11.3): p.chair(x,8.75,0,'#f0e2c4')
p.rect(8.6,6.8,3.8,1.5,'#0e5a36','#2a160a',5,.4); p.circ(9.4,7.55,.52,'#5c3417',G,3); p.circ(9.4,7.55,.24,'#111',G,2); p.text(11.0,7.55,'RULET',17,'#fff',w=700)
def yarim(x,z): 
    p.poly([(x+1.25*math.cos(math.radians(a)),z-1.25*math.sin(math.radians(a))) for a in range(0,181,10)],'#0e5a36','#2a160a',5)
for a in (20,65,115,160): p.chair(7.5+1.65*math.cos(math.radians(a)),11.0-1.65*math.sin(math.radians(a)),a,'#f0e2c4')
yarim(7.5,11.0); p.text(7.5,10.55,'YİRMİBİR',15,'#fff',w=700)
p.seats(13.5,10.7,6,1.65,'#f0e2c4',30,1.12); p.circ(13.5,10.7,1.3,'#0e5a36','#2a160a',5,1,.72); p.text(13.5,10.7,'POKER',16,'#fff',w=700)
# avize
p.circ(10.5,7.5,2.55,'none','#ffe9a8',3,.9,None,'3 9'); 
# orkestra
p.rect(13.9,.3,3.7,1.75,'#5b0f14',G,3,.15); [p.circ(14.5+i*.85,1.15,.2,'#efe2c3','#222',2) for i in range(4)]
# tefeci (galerinin altı), kaçış, fişler
p.rect(4.0,.55,1.7,.7,'#4a2c14','#ffcf5e',2,.05)
# çiçekler ve korkuluk
for x in (9.3,11.7): p.circ(x,12.35,.36,'#2f6b35','#f28a5b',5)
# duvarlar
W='#e8d9b5'
for a in [(-.2,-.2,18.4,.25),(-.2,-.2,.25,13.4),(17.95,-.2,.25,13.4),(-.2,12.95,10.1,.25),(11.1,12.95,7.1,.25),(2.95,1.6,.2,11.4),(1.35,5.5,.12,5.0)]: p.rect(*a,W)
p.rect(2.92,.45,.26,1.1,'#aab3b8','#fff',2); p.circ(3.05,1.0,.12,'#67e0ff','#333',1.5)
p.line([(9.9,13),(10.15,13.9)],'#aab3b8',5)
# yol
Y='#7dffc0'
p.line([(.72,6.2),(.72,11.4),(2.2,11.4),(2.2,1.0),(3.9,1.35)],Y,4,'2 10',True); p.line([(6.0,1.55),(10.5,1.35),(10.5,5.9)],Y,4,'2 10',True)
# insanlar
K,M,Q,T='#e74c5b','#ffb347','#59d0ff','#c58bff'
for x,z in [(1.95,3.0),(2.6,3.6),(12.6,4.9),(8.2,4.9)]: p.man(x,z,K)
for x,z in [(10.2,8.75),(7.5,11.35),(13.5,11.85)]: p.man(x,z,Q)
for x,z in [(4.45,5.45),(4.45,8.69),(16.55,7.07),(16.55,10.31),(9.1,6.35),(11.3,6.35),(6.8,9.5),(12.1,10.1),(14.9,10.1),(15.0,3.2)]: p.man(x,z,M)
p.man(4.85,1.55,T) if 0 else p.man(4.85,.32,T)
D='#120b06'
p.text(-.35,8.0,'WC\'den\ninen gizli\nmerdiven',15,Y,'end',chip=D); p.text(-.35,2.6,'Çelik dolaplı\ngeçit, iki\nkoruma',15,'#fff','end',chip=D)
p.text(3.3,-.62,'Lombozlu kapı',15,'#fff','middle',chip=D); p.line([(3.05,-.35),(3.05,.4)],'#fff',2)
p.text(7.6,.3,'Galeri (üstte)',15,'#fff',chip=D); p.text(6.95,-.62,'Altında: tefeci',15,'#e3c6ff',chip=D); p.line([(5.9,-.62),(4.9,-.35),(4.9,.1)],'#e3c6ff',2)
p.text(10.55,3.6,'Kırmızı\nmerdiven',15,'#fff',chip=D); p.text(15.75,1.72,'Orkestra',15,'#fff',chip=D)
p.text(3.55,3.75,'Kollu slot ×4',15,'#fff','start',chip=D); p.text(17.6,3.75,'Meyve makinesi ×4',15,'#fff','end',chip=D)
p.text(10.5,9.55,'kristal avize',15,'#ffe9a8',chip=D); p.text(10.5,14.35,'Kaçış kapısı, kayıkhaneye çıkar (polis baskınında)',16,'#fff',chip=D)
p.scale(15.2,14.0,'#fff')
# kesit
p.rect(-3,-8.6,24,7.2,'#0f0c0b'); p.text(-2.5,-1.85,'KESİT: içeri nasıl giriliyor',17,'#f6e7c8','start',w=700)
def Y2(h): return -3.6+h*.62   # h metre
p.rect(1,Y2(0)-.12,18,.12,'#a87642'); p.rect(1,Y2(0),4,3.0*.4,'#8f1d22'); p.rect(5,Y2(0),14,3.0*.4,'#7a5230'); p.text(3,Y2(0)+.6,'WC, "arızalı" kabin',15,'#fff'); p.text(12,Y2(0)+.6,'Beylerbeyi, üst kat (0 m)',15,'#fff')
p.rect(5.1,Y2(-3)-.1,3.6,1.75,'#cfc7b2'); p.text(6.9,Y2(-3)+.75,'Çelik geçit\n(−3 m)',15,'#222'); p.poly([(1.4,Y2(0)-.12),(3.0,Y2(0)-.12),(5.1,Y2(-3)+.6),(5.1,Y2(-3)-.1),(4.3,Y2(-3)-.1)],'#6e6a66'); 
p.rect(8.8,Y2(-6)-.1,10.2,3.6,'#7d0c12',G,2); p.rect(8.8,Y2(-3)-.1,2.6,.14,G); p.poly([(11.4,Y2(-3)+.04),(15.0,Y2(-6)-.05),(13.6,Y2(-6)-.05),(11.4,Y2(-3)-.75)],'#c3202a',G,2)
p.text(16.6,Y2(-6)+.6,'Salon (−6 m)',16,'#fff'); p.line([(15.9,Y2(-6)+3.45),(15.9,Y2(-6)+2.9)],'#ffe9a8',3); p.circ(15.9,Y2(-6)+2.5,.75,'#ffe9a8','#fff',2,.9,.36); p.text(17.0,Y2(-6)+2.5,'avize',15,'#ffe9a8','start'); p.text(10.0,Y2(-3)+.32,'Galeri',15,'#fff')
p.line([(1.9,Y2(0)+.2),(2.4,Y2(0)-.2),(5.0,Y2(-3)+.35),(9.0,Y2(-3)+.0+.12)],Y,4,'2 10'); p.line([(11.2,Y2(-3)+.25),(14.9,Y2(-6)+.25)],Y,4,'2 10',True)
for i,(c,t) in enumerate([(K,'koruma'),(Q,'kurpiyer'),(M,'müşteri'),(T,'tefeci')]): p.man(1.4+i*3.2,-8.2,c); p.text(1.75+i*3.2,-8.2,t,15,'#fff','start',w=400)
p.title('BEYLERBEYİ, gizli alt kat','Salon 15 × 13 m, 6 m yüksek. Gönderdiğin fotoğrafların yeri burası. "Usta" unvanı ister, en az bahis 1.000.','#f6e7c8')
p.save('2_beylerbeyi_alt')
