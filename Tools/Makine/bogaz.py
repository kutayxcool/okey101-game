# Risk - Rich video slotunun ve ekranlarının simgeleri: 4x4 hücre, hücre 256 px, saydam zemin.
# Kullanım: python bogaz.py Assets/Resources/Makine/bogaz.png
import sys,os,math
src=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'simgeler.py'),encoding='utf-8').read().split('\ndef seven')[0]
exec(src)
P=lambda pts:mask_of(lambda d:d.polygon(pts,fill=255))
R=lambda x0,y0,x1,y1,r=0:mask_of(lambda d:d.rounded_rectangle([x0,y0,x1,y1],r,fill=255))
E=lambda cx,cy,rx,ry=None:mask_of(lambda d:d.ellipse([cx-rx,cy-(ry or rx),cx+rx,cy+(ry or rx)],fill=255))
def soft(m,b=10): return m.filter(ImageFilter.GaussianBlur(b)).point(lambda v:255 if v>127 else 0)
def lay(im,m,top,bot,line=None,w=20):
    if line: im.alpha_composite(outline(m,w,line))
    im.alpha_composite(grad(m,top,bot))
G1,G2,GL=(255,228,120),(204,132,24),(104,62,8)
def joker():
    im,_=cell(); lay(im,E(512,512,410),G1,G2,GL); lay(im,E(512,512,350),(58,16,96),(24,4,52),GL,10)
    st=[(512+(300 if i%2==0 else 128)*math.sin(i*math.pi/5),470-(300 if i%2==0 else 128)*math.cos(i*math.pi/5)) for i in range(10)]
    lay(im,P(st),(255,240,150),(240,150,30),(120,60,8)); lay(im,R(86,600,938,800,40),(214,30,44),(130,6,20),G1)
    ImageDraw.Draw(im).text((512,696),'JOKER',font=font('arialbd.ttf',190),fill=(255,240,190,255),anchor='mm',stroke_width=8,stroke_fill=(80,4,10,255)); return im
def ferry():
    im,_=cell()
    lay(im,R(452,130,572,360,14),(250,190,50),(214,130,20),(60,40,20)); lay(im,R(452,170,572,215),(30,30,36),(20,20,24))
    for i,(x,y,r) in enumerate([(610,120,46),(690,84,60),(790,60,44)]): lay(im,E(x,y,r,r*.7),(240,240,244),(200,204,214))
    lay(im,R(300,330,760,440,20),(252,250,242),(214,208,196),(50,50,60)); lay(im,R(190,430,850,590,24),(255,253,246),(222,216,204),(50,50,60))
    d=ImageDraw.Draw(im)
    for i in range(8): d.rounded_rectangle([232+i*74,470,280+i*74,540],10,fill=(40,92,140,255))
    for i in range(5): d.rounded_rectangle([336+i*80,360,384+i*80,410],10,fill=(40,92,140,255))
    lay(im,soft(P([(80,580),(944,580),(850,770),(190,770)])),(34,44,66),(14,18,32),(8,10,18)); ImageDraw.Draw(im).line([(118,640),(908,640)],fill=(226,60,48,255),width=22)
    for k,c in ((0,(60,160,200)),(1,(24,104,160))):
        pts=[(60,900)]+[(60+i*18.1,770+k*46+22*math.sin(i*.42+k*2)) for i in range(51)]+[(965,900)]; lay(im,P(pts),c,tuple(int(v*.7) for v in c))
    return im
def tulip():
    im,d=cell(); d.line([(512,520),(520,930)],fill=(44,120,50,255),width=34)
    for a,x,y in ((-128,512,900),(-58,520,880)): leaf(im,x,y,a,430,150)
    for pts,t,b in (([(300,180),(250,420),(330,600),(512,640),(420,330)],(236,60,74),(150,8,34)),([(724,180),(774,420),(694,600),(512,640),(604,330)],(236,60,74),(150,8,34)),([(512,110),(380,330),(372,540),(512,660),(652,540),(644,330)],(255,110,104),(190,20,44))):
        lay(im,soft(P(pts),26),t,b,(92,4,20),14)
    im.alpha_composite(shine(E(512,400,300,300),450,330,40,120,130)); return im
def eye():
    im,_=cell(); lay(im,E(512,512,400),(60,110,230),(12,30,130),(6,14,70)); lay(im,E(512,512,270),(255,255,255),(222,232,246)); lay(im,E(512,512,176),(120,206,250),(40,140,220)); lay(im,E(512,512,92),(20,24,60),(4,6,20)); im.alpha_composite(shine(E(512,512,400),390,250,150,70,200)); return im
def nar():
    im,_=cell(); lay(im,soft(P([(420,110),(470,220),(512,120),(556,220),(606,110),(620,300),(404,300)]),6),(220,60,40),(150,14,20),(90,6,12))
    im.alpha_composite(fruit((240,60,60),(140,6,26),512,590,340,320,(84,4,16))); lay(im,soft(P([(520,360),(760,430),(790,640),(660,800),(500,700),(470,520)]),20),(255,214,190),(240,160,140),(90,6,12),10)
    import random; r=random.Random(3)
    for i in range(5):
        for j in range(5):
            x,y=520+i*56+j%2*28,440+j*66
            if 500<x<745 and (x-640)**2/170**2+(y-590)**2/210**2<1: lay(im,E(x,y,27,32),(255,70,90),(170,6,40),(120,4,24),8)
    im.alpha_composite(shine(E(512,590,340,320),330,450,70,110,170)); return im
def letter(ch,top,bot,line):
    im,_=cell(); f=font('georgiab.ttf',820); m=Image.new('L',(S,S),0); ImageDraw.Draw(m).text((512,512),ch,font=f,fill=255,anchor='mm')
    im.alpha_composite(outline(m,50,line)); im.alpha_composite(outline(m,24,(255,226,140))); im.alpha_composite(grad(m,top,bot)); return im
def tower():
    im,_=cell(); lay(im,E(512,900,420,80),(40,120,170),(16,70,120))
    lay(im,soft(P([(250,890),(320,800),(710,800),(780,890)])),(150,130,110),(96,80,66),(50,40,34)); lay(im,R(330,560,690,812,8),(252,240,214),(214,190,150),(80,60,44))
    lay(im,R(420,330,604,570,8),(255,246,222),(222,200,160),(80,60,44)); lay(im,R(396,310,628,350,6),(90,80,84),(60,52,58),(40,32,34)); lay(im,soft(P([(430,312),(512,130),(594,312)]),4),(70,90,120),(30,42,66),(20,26,40))
    ImageDraw.Draw(im).line([(512,140),(512,60)],fill=(214,160,50,255),width=14)
    g=Image.new('RGBA',(S,S),(0,0,0,0)); d=ImageDraw.Draw(g)
    for s in (-1,1): d.polygon([(512,436),(512+s*500,300),(512+s*500,560)],fill=(255,226,120,120))
    im.alpha_composite(g.filter(ImageFilter.GaussianBlur(12))); d=ImageDraw.Draw(im); d.ellipse([468,392,556,480],fill=(255,240,170,255),outline=(150,96,20,255),width=10)
    for x in (380,480,580): d.rounded_rectangle([x,620,x+62,730],28,fill=(70,90,120,255),outline=(60,46,36,255),width=6)
    return im
def plane():
    im,_=cell(); red=((250,74,64),(160,12,20),(80,4,10))
    lay(im,P([(110,360),(210,350),(300,520),(200,540)]),*red); lay(im,soft(P([(130,540),(420,420),(760,400),(900,480),(890,560),(700,640),(300,630)]),30),(255,250,244),(206,206,214),(60,60,74))
    lay(im,soft(P([(420,560),(640,560),(430,850),(330,850)]),8),*red); lay(im,soft(P([(470,440),(600,430),(440,240),(370,250)]),8),*red)
    d=ImageDraw.Draw(im); d.polygon([(730,420),(860,480),(740,500)],fill=(60,120,170,255))
    for i in range(6): d.ellipse([360+i*58,490,392+i*58,522],fill=(60,120,170,255))
    d.line([(150,585),(700,590)],fill=(220,40,40,255),width=16); return im.rotate(18,resample=Image.BICUBIC)
def coin():
    im,_=cell(); lay(im,E(512,512,400),G1,G2,GL); lay(im,E(512,512,320),(236,170,50),(255,222,110),GL,10)
    f=font('georgiab.ttf',420); m=Image.new('L',(S,S),0); ImageDraw.Draw(m).text((512,506),'R',font=f,fill=255,anchor='mm'); lay(im,m,(150,90,10),(110,62,6)); im.alpha_composite(shine(E(512,512,400),380,280,130,70,190)); return im
def horse():
    im,_=cell(); pts=[(250,900),(300,640),(250,560),(170,600),(120,520),(200,380),(330,250),(360,130),(430,220),(560,230),(700,330),(790,520),(800,900)]
    lay(im,soft(P(pts),14),(176,110,60),(104,56,24),(46,22,8)); lay(im,soft(P([(430,190),(600,190),(760,330),(850,560),(850,900),(740,900),(720,560),(600,340)]),16),(60,34,20),(30,16,8),(20,10,4)); d=ImageDraw.Draw(im); d.ellipse([318,340,366,392],fill=(16,10,8,255)); d.ellipse([150,520,176,548],fill=(40,20,10,255)); return im
def mono():
    im,_=cell(); f=font('georgiab.ttf',620); m=Image.new('L',(S,S),0); d=ImageDraw.Draw(m); d.text((360,512),'R',font=f,fill=255,anchor='mm'); d.text((690,512),'R',font=f,fill=255,anchor='mm'); lay(im,m,G1,G2,(60,34,4)); return im
def burst():
    im,_=cell(); g=Image.new('L',(S,S),0); d=ImageDraw.Draw(g)
    for i in range(24):
        a=i*math.pi/12; b=.055; d.polygon([(512,512),(512+500*math.cos(a-b),512+500*math.sin(a-b)),(512+500*math.cos(a+b),512+500*math.sin(a+b))],fill=230)
    fade=Image.new('L',(S,S),0); fd=ImageDraw.Draw(fade)
    for r in range(500,0,-4): fd.ellipse([512-r,512-r,512+r,512+r],fill=int(255*(1-r/500)))
    from PIL import ImageChops; w=Image.new('RGBA',(S,S),(255,226,130,0)); w.putalpha(ImageChops.multiply(g,fade)); return w
def ball():
    im,_=cell(); lay(im,E(512,512,410),(255,255,255),(196,200,212),(90,94,110)); im.alpha_composite(shine(E(512,512,410),370,270,150,80,230)); return im
A=[joker,ferry,tulip,eye, nar,lambda:letter('A',(255,90,80),(170,10,24),(74,4,10)),lambda:letter('Q',(226,120,250),(120,24,160),(50,4,74)),lambda:letter('J',(110,200,255),(20,90,190),(6,30,80)),
   lambda:letter('K',(120,226,140),(16,120,60),(4,52,26)),tower,plane,coin, horse,mono,burst,ball]
sheet=Image.new('RGBA',(1024,1024),(0,0,0,0))
for i,f in enumerate(A):
    c=f(); sh=Image.new('RGBA',(S,S),(0,0,0,0)); sh.paste((0,0,0,110),(14,20),c.getchannel('A')); sh=sh.filter(ImageFilter.GaussianBlur(14)) if f not in (burst,) else Image.new('RGBA',(S,S),(0,0,0,0)); sh.alpha_composite(c)
    sheet.paste(sh.resize((236,236),Image.LANCZOS),(i%4*256+10,i//4*256+10))
sheet.save(out)
