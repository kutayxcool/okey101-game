import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from kit import *
p=Plan(-3,-22.6,43,33.6,30,'#0b1220',78)
G,E,D='#e2b95b','#0c6b4a','#05080b'
C,S=lambda a:math.cos(math.radians(a)),lambda a:math.sin(math.radians(a))
def m(x,z,yon,ekran='#7fe9ff',g='#23262b'):   # makine: yon ekranın baktığı taraf (dx,dz), tabure o yanda
    dx,dz=yon; p.rect(x-.45,z-.45,.9,.9,g,G,2,.08); p.rect(x+dx*.18-(.12 if dx else .3),z+dz*.18-(.12 if dz else .3),.24 if dx else .6,.24 if dz else .6,ekran); p.circ(x+dx*1.05,z+dz*1.05,.27,'#efe6cf','#7d5a1c',1.5)
# dış alan
p.rect(-3,-9,46,9,'#20262e'); p.circ(20,-5.0,3.6,'#2c343d',G,3); p.circ(20,-5.0,1.9,'#d9d2c0','#8a7a52',3); p.circ(20,-5.0,1.5,'#2f86a8'); p.circ(20,-5.0,.4,'#e9f8ff',G,2)
p.rect(18.2,-1.35,3.6,1.35,E,G,2)
for x in list(range(-1,15,4))+list(range(27,43,4)): p.circ(x,-1.3,.75,'#1f5a35','#2f8a4e',3)
p.line([(-3,-7.4),(15.4,-7.4)],'#d8d2bd',3,'18 14'); p.line([(24.6,-7.4),(43,-7.4)],'#d8d2bd',3,'18 14')
# mermer zemin
p.rect(0,0,40,32,'#14181b')
for i in range(0,40,2): p.line([(i,0),(i,32)],'#2b2a22',1)
for i in range(0,32,2): p.line([(0,i),(40,i)],'#2b2a22',1)
# halı kanatlar
p.rect(.6,6.2,10.0,17.4,'#0a3f31',G,2,.3); p.rect(29.4,6.2,10.0,17.4,'#0a3f31',G,2,.3)
# rotonda
p.circ(20,14.2,9.2,'#1d2327',G,4); p.circ(20,14.2,8.5,E,G,2)
for a in range(0,360,15): p.line([(20+2.6*C(a),14.2+2.6*S(a)),(20+8.4*C(a),14.2+8.4*S(a))],'#0f7d57',3)
p.circ(20,14.2,2.7,'#14181b',G,3)
for a in range(15,375,30): p.circ(20+9.2*C(a),14.2+9.2*S(a),.42,G,'#fff3cf',2)
# büyük ikramiye kulesi
for a in range(45,405,90): p.circ(20+1.75*C(a),14.2+1.75*S(a),.5,'#7a1fa8','#ffd86b',3)
p.circ(20,14.2,1.0,'#ffd86b','#fff',3)
# masalar
kr='#efe6cf'
def oval(x,z,ad,n=6,rx=1.45,rz=.85,a0=0): p.seats(x,z,n,rx+.42,kr,a0,rz+.42); p.circ(x,z,rx,'#0b2f3f','#e2b95b',4,1,rz); p.text(x,z,ad,16,'#fff',w=700)
def yarim(x,z,ad):
    for a in (15,55,90,125,165): p.chair(x+2.0*C(a),z-1.95*S(a)+.4,a,kr)
    p.poly([(x+1.65*C(a),z+.5-1.6*S(a)) for a in range(0,181,10)],'#0b2f3f',G,4); p.text(x,z-.08,ad,16,'#fff',w=700)
x,z=20-5.55,14.2; p.seats(x,z,6,2.05,kr,0,1.35); p.rect(x-1.6,z-.8,3.2,1.6,'#0b2f3f',G,4,.35); p.circ(x-1.0,z,.5,'#5c3417',G,3); p.text(x+.55,z,'RULET',16,'#fff',w=700)
oval(20+5.55,14.2,'POKER',6,1.6,.95,0)
yarim(17.1,19.4,'YİRMİBİR'); oval(22.9,19.3,'BAKARA',7,1.55,.85)
yarim(17.1,9.3,'3 KART\nPOKER'); yarim(22.9,9.3,'KART\nSAVAŞI')
# batı kanadı
for i in range(8): m(1.35,7.6+i*1.45,(1,0),'#ff7b6b')
for i in range(4): m(5.6,8.0+i*1.45,(-1,0)); m(6.5,8.0+i*1.45,(1,0))
for i in range(4): m(5.6,16.4+i*1.45,(-1,0),'#ffd35a'); m(6.5,16.4+i*1.45,(1,0),'#ffd35a') if i<2 else m(6.5,16.4+i*1.45,(1,0),'#ffd35a')
for i in range(3): m(1.35,20.0+i*1.3,(1,0),'#b8ff9a')
# doğu kanadı
for i in range(3): m(38.65,7.6+i*1.45,(-1,0),'#9ad0ff')
for i in range(3): m(38.65,13.2+i*1.45,(-1,0),'#ffa8dd')
p.rect(38.4,18.6,.75,3.9,'#3b1d5c','#ffd86b',3); [p.circ(38.77,19.0+i*.45,.09,'#ffd86b') for i in range(8)]; p.circ(37.4,19.6,.27,kr,'#7d5a1c',1.5); p.circ(37.4,21.4,.27,kr,'#7d5a1c',1.5)
p.rect(31.6,7.2,2.6,2.6,'#5b3a10','#ffd86b',3,.3); p.rect(32.2,7.8,1.4,1.4,'#7fe9ff',G,2,.1); [p.circ(32.9+1.75*C(a),8.5+1.75*S(a),.27,kr,'#7d5a1c',1.5) for a in (0,90,180,270)]
p.rect(31.0,13.4,.5,4.2,'#101a3a','#7fe9ff',3); p.line([(31.25,13.7),(31.25,17.3)],'#ff5a5a',3,'',True); [p.circ(32.6,13.9+i*1.05,.27,kr,'#7d5a1c',1.5) for i in range(4)]
for i in range(2): m(31.4+i*1.6,21.6,(0,-1),'#ffd35a','#7a1f2a')
# kuzey: çark, sahne, çift merdiven, at yarışı
p.circ(5.6,29.2,2.1,'#2a1230',G,5)
for i in range(12):
    a=i*30; p.poly([(5.6,29.2),(5.6+1.95*C(a),29.2+1.95*S(a)),(5.6+1.95*C(a+30),29.2+1.95*S(a+30))],['#c43a3a','#e2b95b','#1f7a57','#2c5f9e'][i%4],'#111',1)
p.circ(5.6,29.2,.45,'#fff',G,3); [p.circ(3.2+i*1.2,26.2,.27,kr,'#7d5a1c',1.5) for i in range(5)]
p.circ(34.6,28.3,4.1,'#7a5a2e',G,4,1,2.3); p.circ(34.6,28.3,2.7,'#1f5a35',G,2,1,1.15)
for i,c in enumerate(['#e74c5b','#ffd35a','#7fe9ff','#c58bff','#ffffff']): a=200+i*17; p.circ(34.6+3.4*C(a),28.3+1.75*S(a),.24,c,'#222',1.5)
[p.circ(31.4+i*1.3,25.35,.27,kr,'#7d5a1c',1.5) for i in range(6)]
p.rect(16.2,26.2,7.6,3.4,'#2a1a10',G,3,.5); [p.circ(17.4+i*1.3,28.3,.27,'#fff','#222',2) for i in range(5)]; p.rect(18.6,26.6,1.5,1.0,'#0b0b0b','#777',2,.2)
p.stairs(10.4,24.2,2.8,5.4,16,E,G); p.stairs(26.8,24.2,2.8,5.4,16,E,G); p.rect(10.4,29.6,2.8,2.2,'#0f7d57',G,2); p.rect(26.8,29.6,2.8,2.2,'#0f7d57',G,2); p.line([(11.8,24.6),(11.8,30.7),(14.2,30.7)],'#7dffc0',4,'2 10',True); p.line([(28.2,24.6),(28.2,30.7),(25.8,30.7)],'#7dffc0',4,'2 10',True)
p.rect(13.3,24.2,13.4,7.6,'none','#fff',3,.2,.9,0,'10 8')
# giriş bölümü
p.rect(7.6,0,6.6,4.6,'#2a2230',G,2); p.rect(25.8,0,6.8,4.6,'#22302b',G,2); p.rect(26.4,3.6,5.6,.6,'#c9a24a','#fff3cf',2); [p.line([(8.3+i*.7,.7),(8.3+i*.7,2.2)],'#b9a9c9',3) for i in range(8)]
p.rect(18.2,0,3.6,6.0,E,G,2)
p.rect(.6,.6,5.2,.9,'#5c3417',G,3,.3); [p.circ(1.2+i*.95,2.15,.27,kr,'#7d5a1c',1.5) for i in range(5)]; p.man(3.2,.45,'#59d0ff')
p.circ(36.4,2.75,2.2,'#23262b',G,4); p.rect(34.6,2.0,3.6,1.5,'#b01c2e','#fff',2,.45,1,20); p.rect(35.6,2.15,1.5,1.2,'#1b2a38','#fff',1.5,.25,1,20)
# duvarlar
W='#cdb27a'
for a in [(-.3,-.3,18.5,.35),(21.8,-.3,18.5,.35),(-.3,-.3,.35,32.6),(39.95,-.3,.35,32.6),(-.3,31.95,40.6,.35),(14.1,0,.2,4.6),(25.7,0,.2,4.6)]: p.rect(*a,W)
p.line([(18.2,0),(18.7,-1.0)],'#fff3cf',4); p.line([(21.8,0),(21.3,-1.0)],'#fff3cf',4)
# insanlar
K,M,Q,T='#e74c5b','#ffb347','#59d0ff','#c58bff'
for a in [(17.3,-.6),(22.7,-.6),(9.9,24.0),(30.1,24.0),(25.2,.8)]: p.man(*a,K)
for a in [(14.45,15.6),(25.55,15.55),(17.1,20.3),(22.9,20.6),(17.1,10.2),(22.9,10.2),(8.6,29.0),(29.2,3.05)]: p.man(*a,Q)
for a in [(12.75,13.5),(16.1,14.9),(23.9,13.5),(27.2,14.9),(16.1,18.35),(24.5,18.7),(18.1,8.3),(2.4,9.05),(4.55,10.9),(7.55,18.0),(32.6,14.95),(37.6,14.65),(33.9,25.35),(5.6,26.2),(5.2,2.6)]: p.man(*a,M)
for a in [(11.9,18.2),(27.9,10.4)]: p.man(*a,T)
# yazılar
t=lambda x,z,v,a='middle',f='#fff',s=16: p.text(x,z,v,s,f,a,chip=D)
t(20,12.0-.35,'BÜYÜK İKRAMİYE kulesi','middle','#ffe08a')
t(3.1,5.7,'Kollu slot ×8'); t(8.0,14.35,'Video slot ×8'); t(8.0,22.6,'Video poker ×8'); t(3.0,23.25,'Meyve ×3') if 0 else t(3.6,24.15,'Meyve makinesi ×3')
t(37.2,5.7,'Keno ×3'); t(36.2,12.35,'Tombala ×3'); t(36.4,18.1,'Plinko'); t(32.9,10.85,'Jeton itici'); t(32.4,18.1,'Uçak'); t(32.3,22.7,'Kazı kazan ×2')
t(5.6,25.2,'DEV ÇARKIFELEK'); t(34.6,28.3,'MEKANİK AT YARIŞI'); t(20,25.7,'Orkestra sahnesi'); t(20,30.6,'üstü: VIP oda')
t(20,23.0,'Çift merdiven VIP odaya çıkar') ; t(10.9,3.2,'Vestiyer\n(takım elbise)'); t(29.2,1.7,'VEZNE\nnakit ↔ fiş')
t(3.2,3.45,'Bar'); t(36.4,.45,'Dönen kürsüde ödül arabası') if 0 else t(36.4,2.75,'Ödül arabası'); t(20,-8.35,'Fıskiyeli meydan, zümrüt halıdan giriş'); t(20,3.1,'Fuaye'); 
p.rect(3.2,-6.6,4.6,1.5,'#2d6f9e','#fff',2,.2); p.text(5.5,-5.85,'Otobüs durağı',16,'#fff'); p.rect(33.2,-6.6,4.6,1.5,'#d9b021','#fff',2,.2); p.text(35.5,-5.85,'Taksi (gece)',16,'#1a1a1a')
# VIP
p.rect(-3,-22.6,46,13.0,'#070b13'); oz=-19.6
p.text(-2.1,-10.5,'ÜST KAT: VIP ODA, salona bakan balkon',19,'#f6e7c8','start',w=700)
p.rect(13.3,oz,13.4,7.6,'#1a1026',G,4); p.rect(13.5,oz+1.9,13.0,5.5,'#3a1f57',G,2,.3)
p.rect(10.4,oz,2.8,5.4,'#0b3d2c','#5b6b60',1.5); p.rect(26.8,oz,2.8,5.4,'#0b3d2c','#5b6b60',1.5); p.rect(10.4,oz+5.4,2.8,2.2,'#0f7d57',G,2); p.rect(26.8,oz+5.4,2.8,2.2,'#0f7d57',G,2)
p.line([(11.4,oz+6.5),(14.3,oz+6.5)],'#7dffc0',4,'2 10',True); p.line([(28.6,oz+6.5),(25.7,oz+6.5)],'#7dffc0',4,'2 10',True)
p.text(11.8,oz+2.7,'merdiven',15,'#cfe6da'); p.text(28.2,oz+2.7,'merdiven',15,'#cfe6da')
p.line([(13.3,oz),(26.7,oz)],'#7fe9ff',6)
q=oz+4.05
p.seats(15.8,q,6,1.75,kr,0,1.2); p.rect(14.45,q-.7,2.7,1.4,'#0b2f3f',G,4,.3); p.circ(14.98,q,.4,'#5c3417',G,3); p.text(16.25,q,'RULET',15,'#fff',w=700)
p.seats(20,q,6,1.8,kr,0,1.25); p.circ(20,q,1.4,'#0b2f3f',G,4,1,.85); p.text(20,q,'POKER',15,'#fff',w=700)
for a in (15,55,90,125,165): p.chair(24.2+1.75*C(a),q-1.6*S(a)+.35,a,kr)
p.poly([(24.2+1.4*C(a),q+.45-1.3*S(a)) for a in range(0,181,10)],'#0b2f3f',G,4); p.text(24.2,q-.05,'YİRMİBİR',15,'#fff',w=700)
p.rect(17.6,oz+6.5,4.8,.65,'#5c3417',G,2,.2); t(20,oz+6.85,'Bar'); t(20,oz+.95,'Balkon: avize göz hizasında')
for a in [(15.8,q+1.35),(20,q+1.4),(24.2,q+1.15)]: p.man(*a,Q)
p.man(13.9,oz+5.6,K); p.man(26.1,oz+5.6,K)
yy=-12.2
p.text(-2.1,yy,'Tarz',17,G,'start',w=700)
for i,(c,v) in enumerate([('#14181b','Siyah mermer zemin'),(E,'Zümrüt yeşili halı'),(G,'Altın art deco çizgiler'),('#3a1f57','VIP: mor kadife'),('#cfe9f5','Cam kubbe, 6 m avize')]): p.rect(-2.1,yy-1.7-i*1.45,1,1,c,'#fff',1.5,.1); p.text(-.7,yy-1.2-i*1.45,v,16,'#fff','start',w=400)
p.text(31.2,yy,'İşaretler',17,G,'start',w=700)
for i,(c,v) in enumerate([(M,'konuk (15 kişi)'),(Q,'kurpiyer, gişeci'),(K,'koruma'),(T,'içki dağıtan garson')]): p.man(31.6,yy-1.2-i*1.45,c); p.text(32.3,yy-1.2-i*1.45,v,16,'#fff','start',w=400)
p.scale(31.4,-19.6,'#fff',10)
p.title('RISK - RICH','Salon 40 × 32 m, kubbede 12 m yüksek. 13 çeşit makine, 6 masa, üstte 3 masalı VIP. 20:00 ile 05:00 arası açık.','#f6e7c8')
p.save('3_risk_rich')
