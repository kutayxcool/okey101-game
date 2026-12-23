# Telefon haritası: koyu tema şehir planı; mahalle ızgarası, caddeler, park, Boğaz, köprü ve vapur hatları.
from PIL import Image, ImageDraw, ImageFilter
import numpy as np, math, random, sys
random.seed(7)
W,H,S=884,1200,2
w,h=W*S,H*S
def C(x): return tuple(int(x[i:i+2],16) for i in (0,2,4))
im=Image.new('RGB',(w,h),C('1B2436')); d=ImageDraw.Draw(im)
def spline(p,n=24):
    p=[np.array(q,float)*S for q in p]; p=[2*p[0]-p[1]]+p+[2*p[-1]-p[-2]]; o=[]
    for i in range(1,len(p)-2):
        for k in range(n):
            t=k/n; o.append(.5*((2*p[i])+(-p[i-1]+p[i+1])*t+(2*p[i-1]-5*p[i]+4*p[i+1]-p[i+2])*t*t+(-p[i-1]+3*p[i]-3*p[i+1]+p[i+2])*t**3))
    o.append(p[-2]); return [tuple(q) for q in o]
def line(pts,width,col):
    d.line(pts,fill=col,width=int(width*S),joint='curve'); r=width*S/2
    for q in (pts[0],pts[-1]): d.ellipse((q[0]-r,q[1]-r,q[0]+r,q[1]+r),fill=col)
# yapı adaları: iki ayrı eğimde ızgara
def quarter(cx,cy,ang,cols,rows,bw,bh,gap,tone):
    c,s=math.cos(ang),math.sin(ang)
    T=lambda x,y:((cx+x*c-y*s)*S,(cy+x*s+y*c)*S)
    for i in range(-cols,cols+1):
        for j in range(-rows,rows+1):
            x0,y0=i*(bw+gap)-bw/2,j*(bh+gap)-bh/2
            d.polygon([T(x0,y0),T(x0+bw,y0),T(x0+bw,y0+bh),T(x0,y0+bh)],fill=C('232E44'))
            # binalar
            x=x0+4
            while x<x0+bw-12:
                bwid=random.uniform(10,20); 
                if x+bwid>x0+bw-3: break
                for (a,b) in ((y0+4,y0+bh*.42),(y0+bh*.58,y0+bh-4)):
                    if random.random()<.1: continue
                    e=random.uniform(0,4); k=random.choice(tone)
                    d.polygon([T(x,a+e),T(x+bwid,a+e),T(x+bwid,b-e/2),T(x,b-e/2)],fill=C(k))
                x+=bwid+2.5
tone=['2C3A55','30405E','28354E','344565']
quarter(300,640,-.28,9,16,78,46,12,tone)
# park
for pts,col in (([(80,470),(210,430),(290,480),(270,580),(150,610),(70,560)],'1F4B3E'),([(300,940),(400,900),(470,960),(420,1040),(320,1030)],'1F4B3E')):
    poly=spline(pts+[pts[0]]); d.polygon(poly,fill=C(col)); line(poly,2.5,C('2C6A55'))
    xs=[p[0] for p in pts]; ys=[p[1] for p in pts]
    m=Image.new('L',(w,h),0); ImageDraw.Draw(m).polygon(poly,fill=255); mp=m.load()
    for _ in range(150):
        x,y=random.uniform(min(xs),max(xs))*S,random.uniform(min(ys),max(ys))*S
        if mp[int(x),int(y)]:
            r=random.uniform(4,8)*S/1.4; d.ellipse((x-r,y-r,x+r,y+r),fill=C(random.choice(['2A6450','2F7058','255845'])))
# caddeler
main=[[(-20,1010),(150,950),(330,850),(470,720),(560,560),(600,380),(650,190),(720,-20)],[(-20,330),(160,350),(360,400),(594,390)],[(120,1220),(170,1050),(210,900),(230,700),(330,560),(480,480),(582,442)],[(-20,760),(130,740),(240,720),(400,770),(470,722)],[(330,-20),(360,160),(420,280),(560,330),(612,330)],[(528,640),(560,672),(620,692)]]
for m in main: line(spline(m),23,C('141B2A'))
for m in main: line(spline(m),17,C('4A5D80'))
for m in main: line(spline(m),1.6,C('8296BC'))
# Boğaz
shore=[(1000,-60),(800,-60),(770,60),(742,200),(700,330),(690,450),(650,580),(600,720),(540,850),(500,980),(510,1100),(470,1260)]
poly=spline(shore)+[(w+80,h+80),(w+80,-80)]
mask=Image.new('L',(w,h),0); ImageDraw.Draw(mask).polygon(poly,fill=255)
yy,xx=np.mgrid[0:h,0:w]; 
soft=np.asarray(mask.resize((w//8,h//8)).filter(ImageFilter.GaussianBlur(26)).resize((w,h),Image.BICUBIC)).astype(float)/255
a=np.asarray(im).astype(float); deep=np.array(C('0E3A63'),float); shal=np.array(C('2C7FAE'),float)
k=np.clip((soft-.5)*2,0,1)[...,None]**.55; water=shal*(1-k)+deep*k
water+= (np.sin(yy/9.0+np.sin(xx/37.0)*3)*2.2)[...,None]
mm=np.asarray(mask.filter(ImageFilter.GaussianBlur(1.2))).astype(float)[...,None]/255
im=Image.fromarray(np.clip(a*(1-mm)+water*mm,0,255).astype('uint8')); d=ImageDraw.Draw(im)
line(spline(shore),4,C('7FA9C4'))
# karşı kıyı
opp=[(960,560),(860,640),(800,780),(770,930),(780,1060),(740,1240)]
poly2=spline(opp)+[(w+80,h+80)]
d.polygon(poly2,fill=C('1D273A')); line(spline(opp),4,C('7FA9C4'))
for _ in range(240):
    x=random.uniform(800,890); y=random.uniform(690,1200)
    q=np.interp(y,[560,640,780,930,1060,1240],[960,860,800,770,780,740])
    if x<q+14: continue
    a_=.35; s_=random.uniform(7,13); c,s=math.cos(a_)*s_*S,math.sin(a_)*s_*S; X,Y=x*S,y*S
    d.polygon([(X-c/2,Y-s/2),(X+c/2,Y+s/2),(X+c/2-s*.7,Y+s/2+c*.7),(X-c/2-s*.7,Y-s/2+c*.7)],fill=C(random.choice(tone)))
# köprü
A,B=(612*S,690*S),(836*S,742*S)
d.line([A,B],fill=C('0B1420'),width=17*S); d.line([A,B],fill=C('C9566A'),width=12*S); d.line([A,B],fill=C('F6D3DA'),width=2*S)
for t in (.2,.8):
    x,y=A[0]+(B[0]-A[0])*t,A[1]+(B[1]-A[1])*t; d.line([(x+3*S,y-13*S),(x-3*S,y+13*S)],fill=C('F2B8C2'),width=5*S)
# vapur hatları
def dash(pts):
    q=spline(pts,40)
    for i in range(0,len(q)-4,8): d.line(q[i:i+5],fill=C('9FD0EA'),width=int(2.4*S))
dash([(700,430),(760,480),(850,500),(900,520)]); dash([(520,960),(620,1000),(700,960),(770,940)])
im=im.resize((W,H),Image.LANCZOS)
# hafif iç gölge
v=np.asarray(im).astype(float); yy,xx=np.mgrid[0:H,0:W]; r=((xx/W-.5)**2+(yy/H-.5)**2); v*=(1.04-.42*r)[...,None]
Image.fromarray(np.clip(v,0,255).astype('uint8')).save(sys.argv[1],quality=93)
