# Makine simgeleri: 4x4 hücre, hücre 256 px, 4 kat büyük çizilip küçültülür. Arka plan saydam değil, krem kâğıt (makara şeridi).
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import math,sys
S=1024; out=sys.argv[1]
F='C:/Windows/Fonts/'
def font(n,s): return ImageFont.truetype(F+n,s)
def cell(): 
    im=Image.new('RGBA',(S,S),(0,0,0,0)); return im,ImageDraw.Draw(im)
def grad(mask,top,bot):
    g=Image.new('RGBA',(S,S)); d=ImageDraw.Draw(g)
    bb=mask.getbbox() or (0,0,S,S)
    for y in range(S):
        t=min(1,max(0,(y-bb[1])/max(1,bb[3]-bb[1]))); d.line([(0,y),(S,y)],fill=tuple(int(a+(b-a)*t) for a,b in zip(top,bot))+(255,))
    r=Image.new('RGBA',(S,S),(0,0,0,0)); r.paste(g,(0,0),mask); return r
def mask_of(draw):
    m=Image.new('L',(S,S),0); draw(ImageDraw.Draw(m)); return m
def outline(mask,w,col):
    m=mask.filter(ImageFilter.MaxFilter(3))
    big=mask
    for _ in range(max(1,w//10)): big=big.filter(ImageFilter.MaxFilter(21))
    r=Image.new('RGBA',(S,S),col+(255,)); o=Image.new('RGBA',(S,S),(0,0,0,0)); o.paste(r,(0,0),big); return o
def shine(mask,cx,cy,rx,ry,a=150):
    m=Image.new('L',(S,S),0); ImageDraw.Draw(m).ellipse([cx-rx,cy-ry,cx+rx,cy+ry],fill=a); m=m.filter(ImageFilter.GaussianBlur(16))
    k=Image.new('L',(S,S),0); k.paste(m,(0,0),mask)
    w=Image.new('RGBA',(S,S),(255,255,255,0)); w.putalpha(k); return w
def fruit(col_top,col_bot,cx,cy,rx,ry,line=(60,20,10)):
    m=mask_of(lambda d:d.ellipse([cx-rx,cy-ry,cx+rx,cy+ry],fill=255))
    im=outline(m,20,line); im.alpha_composite(grad(m,col_top,col_bot)); im.alpha_composite(shine(m,cx-rx*.35,cy-ry*.42,rx*.34,ry*.26)); return im
def leaf(im,x,y,ang,l=190,w=80):
    p=[]
    for i in range(21):
        t=i/20; p.append((l*t, w*math.sin(math.pi*t)*.5))
    for i in range(21):
        t=1-i/20; p.append((l*t,-w*math.sin(math.pi*t)*.5))
    c,s=math.cos(math.radians(ang)),math.sin(math.radians(ang)); q=[(x+a*c-b*s,y+a*s+b*c) for a,b in p]
    m=mask_of(lambda d:d.polygon(q,fill=255)); im.alpha_composite(outline(m,10,(20,60,20))); im.alpha_composite(grad(m,(96,176,60),(38,110,38)))
    ImageDraw.Draw(im).line([(x,y),(x+l*.9*c,y+l*.9*s)],fill=(28,84,30,255),width=8)
def seven():
    p=[(190,170),(850,170),(850,330),(560,880),(330,880),(600,370),(330,370),(330,450),(190,450)]
    m=mask_of(lambda d:d.polygon(p,fill=255)).filter(ImageFilter.GaussianBlur(10)).point(lambda v:255 if v>127 else 0)
    im=outline(m,60,(94,8,10)); im.alpha_composite(outline(m,30,(250,206,86))); im.alpha_composite(grad(m,(255,72,54),(176,10,18)))
    h=mask_of(lambda d:d.polygon([(215,195),(825,195),(825,240),(215,240)],fill=120)).filter(ImageFilter.GaussianBlur(9)); w=Image.new('RGBA',(S,S),(255,255,255,0)); w.putalpha(h); im.alpha_composite(w); return im
def bars(n):
    im,_=cell(); hh=190; gap=26; total=n*hh+(n-1)*gap; y0=(S-total)//2; f=font('arialbd.ttf',168)
    for i in range(n):
        y=y0+i*(hh+gap); m=mask_of(lambda d:d.rounded_rectangle([110,y,914,y+hh],36,fill=255))
        im.alpha_composite(outline(m,20,(236,192,82))); im.alpha_composite(grad(m,(58,58,70),(12,12,18)))
        d=ImageDraw.Draw(im); d.text((512,y+hh/2-4),'BAR',font=f,fill=(255,232,160,255),anchor='mm',stroke_width=3,stroke_fill=(120,76,16,255))
    return im
def bell():
    def dr(d):
        d.pieslice([270,170,754,760],180,360,fill=255); d.polygon([(270,460),(754,460),(800,700),(860,790),(164,790),(224,700)],fill=255); d.ellipse([462,120,562,220],fill=255)
    m=mask_of(dr).filter(ImageFilter.GaussianBlur(14)).point(lambda v:255 if v>127 else 0)
    im,_=cell(); c=mask_of(lambda d:d.ellipse([430,740,594,900],fill=255)); im.alpha_composite(outline(c,20,(110,62,8))); im.alpha_composite(grad(c,(230,160,40),(150,88,14)))
    im.alpha_composite(outline(m,20,(110,62,8))); im.alpha_composite(grad(m,(255,222,96),(208,132,20))); im.alpha_composite(shine(m,400,430,60,190,170))
    ImageDraw.Draw(im).line([(236,706),(788,706)],fill=(150,90,16,255),width=16); return im
def cherry():
    im,d=cell()
    for a in ((330,640),(690,690)):
        pts=[]
        for i in range(31):
            t=i/30; x=(1-t)**2*560+2*(1-t)*t*((a[0]+560)/2+ (a[0]-512)*.2)+t*t*a[0]; y=(1-t)**2*170+2*(1-t)*t*330+t*t*(a[1]-150); pts.append((x,y))
        d.line(pts,fill=(74,110,34,255),width=26,joint='curve')
    leaf(im,560,180,-6,300,140)
    im.alpha_composite(fruit((248,60,60),(150,6,20),330,690,170,165)); im.alpha_composite(fruit((248,60,60),(150,6,20),690,740,170,165)); return im
def lemon():
    def dr(d): d.ellipse([200,300,824,740],fill=255); d.polygon([(170,520),(270,430),(270,610)],fill=255); d.polygon([(860,520),(754,430),(754,610)],fill=255)
    m=mask_of(dr).filter(ImageFilter.GaussianBlur(18)).point(lambda v:255 if v>127 else 0)
    im=outline(m,20,(130,96,6)); im.alpha_composite(grad(m,(255,240,96),(232,180,16))); im.alpha_composite(shine(m,400,410,130,50,190)); im=im.rotate(24,resample=Image.BICUBIC); leaf(im,700,290,-50,200,100); return im
def orange():
    im=fruit((255,176,56),(228,96,8),512,560,300,290,(130,56,6)); d=ImageDraw.Draw(im)
    import random; r=random.Random(4)
    for _ in range(120):
        a=r.random()*6.28; q=r.random()**.5*265; x=512+q*math.cos(a); y=560+q*math.sin(a); d.ellipse([x-5,y-5,x+5,y+5],fill=(206,92,10,120))
    d.ellipse([486,268,538,320],fill=(70,100,30,255)); leaf(im,512,290,-28,260,130); return im
def plum():
    im,d=cell(); d.line([(520,150),(500,320)],fill=(92,66,30,255),width=28); leaf(im,515,200,8,240,120)
    im.alpha_composite(fruit((160,96,210),(74,24,120),512,600,270,300,(44,12,72))); ImageDraw.Draw(im).arc([330,320,640,900],280,20,fill=(60,18,100,160),width=14); return im
def melon():
    im,_=cell()
    def half(r): return mask_of(lambda d:d.pieslice([512-r,300-r,512+r,300+r],0,180,fill=255))
    a=half(410); im.alpha_composite(outline(a,20,(18,60,20))); im.alpha_composite(grad(a,(62,150,52),(30,100,34)))
    im.alpha_composite(grad(half(362),(232,246,200),(214,236,176))); im.alpha_composite(grad(half(330),(250,92,86),(222,36,48)))
    d=ImageDraw.Draw(im)
    for r,n in ((120,3),(215,5),(295,7)):
        for i in range(n):
            t=math.pi*(i+.5)/n; x=512+r*math.cos(t); y=318+r*math.sin(t)*.92; d.ellipse([x-14,y-20,x+14,y+20],fill=(40,18,12,255))
    return im.rotate(-14,resample=Image.BICUBIC,center=(512,420))
def star():
    p=[(512+(400 if i%2==0 else 168)*math.sin(i*math.pi/5),530-(400 if i%2==0 else 168)*math.cos(i*math.pi/5)) for i in range(10)]
    m=mask_of(lambda d:d.polygon(p,fill=255)).filter(ImageFilter.GaussianBlur(12)).point(lambda v:255 if v>127 else 0)
    im=outline(m,40,(150,82,6)); im.alpha_composite(grad(m,(255,246,140),(246,160,20)))
    d=ImageDraw.Draw(im)
    for i in range(0,10,2): d.line([(512,530),p[i]],fill=(255,255,214,130),width=10)
    im.alpha_composite(shine(m,450,400,70,60,200)); return im
def gem():
    P=[(300,240),(724,240),(890,430),(512,890),(134,430)]; m=mask_of(lambda d:d.polygon(P,fill=255)); im=outline(m,20,(20,70,120)); im.alpha_composite(grad(m,(190,240,255),(38,140,214)))
    d=ImageDraw.Draw(im)
    for tri,c in (([(300,240),(400,430),(134,430)],(226,250,255)),([(300,240),(512,240),(400,430)],(158,224,250)),([(512,240),(724,240),(624,430)],(214,246,255)),([(512,240),(624,430),(400,430)],(236,252,255)),([(724,240),(890,430),(624,430)],(126,204,242)),([(134,430),(400,430),(512,890)],(110,196,240)),([(400,430),(624,430),(512,890)],(170,230,252)),([(624,430),(890,430),(512,890)],(48,134,204))): d.polygon(tri,fill=c+(255,),outline=(255,255,255,200))
    return im
def crown():
    P=[(170,330),(330,540),(512,230),(694,540),(854,330),(790,760),(234,760)]; m=mask_of(lambda d:(d.polygon(P,fill=255),d.rounded_rectangle([220,740,804,850],24,fill=255))); im=outline(m,20,(120,66,6)); im.alpha_composite(grad(m,(255,230,110),(216,138,18)))
    d=ImageDraw.Draw(im)
    for x,y in ((170,310),(512,205),(854,310)): d.ellipse([x-42,y-42,x+42,y+42],fill=(226,36,48,255),outline=(120,66,6,255),width=10)
    for x,c in ((330,(40,140,220)),(512,(226,36,48)),(694,(40,170,90))): d.ellipse([x-34,795-30,x+34,795+30],fill=c+(255,),outline=(120,66,6,255),width=8)
    return im
def shoe():
    m=mask_of(lambda d:(d.arc([220,140,804,800],140,400,fill=255,width=150),d.rounded_rectangle([190,640,380,800],20,fill=255),d.rounded_rectangle([644,640,834,800],20,fill=255)))
    im=outline(m,20,(30,54,96)); im.alpha_composite(grad(m,(150,186,226),(58,96,152))); d=ImageDraw.Draw(im)
    for a in (165,200,235,270,305,340,15):
        x=512+216*math.cos(math.radians(a)); y=470+254*math.sin(math.radians(a)); d.ellipse([x-18,y-18,x+18,y+18],fill=(24,40,70,255))
    return im
def grape():
    im,d=cell(); d.line([(512,110),(512,300)],fill=(92,66,30,255),width=26); leaf(im,512,190,-14,270,150)
    for row,(y,n) in enumerate(((350,4),(480,5),(610,4),(735,3),(850,2))):
        for i in range(n): im.alpha_composite(fruit((176,110,226),(86,30,140),512+(i-(n-1)/2)*138,y,78,78,(50,14,84)))
    return im
def none():
    im,d=cell(); d.line([(300,512),(724,512)],fill=(176,150,104,150),width=14); d.ellipse([486,486,538,538],fill=(176,150,104,190)); return im
cells=[seven(),bars(3),bars(2),bars(1),bell(),cherry(),lemon(),orange(),plum(),melon(),star(),gem(),crown(),shoe(),grape(),none()]
A=Image.new('RGB',(1024,1024),(247,240,222))
for i,c in enumerate(cells):
    bg=Image.new('RGBA',(S,S),(247,240,222,255)); sh=c.split()[3].filter(ImageFilter.GaussianBlur(20)).point(lambda v:v*70//255); k=Image.new('RGBA',(S,S),(60,30,10,0)); k.putalpha(sh)
    bg.alpha_composite(k,(0,0)) if False else bg.alpha_composite(Image.composite(k,k,sh).transform((S,S),Image.AFFINE,(1,0,-12,0,1,-18)))
    bg.alpha_composite(c); A.paste(bg.convert('RGB').resize((256,256),Image.LANCZOS),((i%4)*256,(i//4)*256))
A.save(out)
